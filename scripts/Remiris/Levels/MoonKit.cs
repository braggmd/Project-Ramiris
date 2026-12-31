using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9.0 M5: the moon prison's first two halls (moon_prison_blockout.json).
///   h1 the far wall (door_light_held): Dawnlight held on it for 3 s draws a doorway in light and the stone folds back
///      (opens h1_far_wall). Any other power leaves a mark that fades. After 45 s in the hall a hint: "The stone is waiting
///      for the light you came in with."
///   h2 sludge: two pools (radius 3) slow the player by half and drain stamina while they stand in them; Aqua cleanses a
///      pool for good. The crack down the wall cannot be cleansed: its seep at the foot of the wall slows the same, and Aqua
///      only pushes it back for 10 s. The slow goes through Ground.Slows, so foes walking the sludge slow too.
/// The lighter gravity (g_gravity, jump x1.3) is Ground.GravityScale, which the player controller applies.</summary>
public partial class MoonKit : SiteKit
{
    public EndingSpots Endings { get; private set; }
    public CelestialStart Starter { get; private set; }
    public const string Hint = "The stone is waiting for the light you came in with.";
    public float LightHeld { get; private set; }
    public bool WallOpen { get; private set; }
    public int Marks { get; private set; }
    public float InHall { get; private set; }
    public bool HintShown { get; private set; }
    readonly List<(CsgBox3D node, float left)> _marks = new();
    float _lumen; CsgBox3D _door;   // the doorway drawing itself as the light is held

    public sealed class Pool
    {
        public string Id = "";
        public Vector3 At;
        public bool Cleansed, Crack;
        public float PushedBack;
        /// <summary>World chemistry: seconds the pool's sludge is burnt off (LevelChemistry keeps it topped up while
        /// the ground there burns or lies in ash).</summary>
        public float BurntOff;
        public CsgCylinder3D Node;
        public bool Active => !Cleansed && PushedBack <= 0f && BurntOff <= 0f;
    }
    public readonly List<Pool> Pools = new();
    Func<Vector3, float> _slow;

    protected override void Build()
    {
        if (Obj("h1_far_wall") != null)
        {
            var wall = ObjAt("h1_far_wall", new Vector3(0, 2f, -0.3f));
            Add("h1_far_wall", "door_light_held", wall, 4f, (pol, at) => OnWall(pol, at)).Held = true;
            _door = Block("WallLight", ObjAt("h1_far_wall", new Vector3(0f, 0f, -0.55f)), new Vector3(2.4f, 0.05f, 0.08f), Mat("#E6EEFF", 1.1f), false); _door.Visible = false;
        }
        foreach (var id in new[] { "h2_sludge_a", "h2_sludge_b", "h2_sludge_crack" })
        {
            var o = Obj(id);
            if (o == null) continue;
            bool crack = o.Kind == "sludge_seep";
            // the crack runs down the wall; its seep pools on the floor at the wall's foot
            var at = crack ? ObjAt(id, new Vector3(0, -o.Pos.Y, 0)) : ObjAt(id);
            var c = new CsgCylinder3D { Name = "Sludge_" + id, Radius = crack ? LevelTuning.SludgeRadius * 0.7f : o.Num("radius", LevelTuning.SludgeRadius), Height = 0.06f, Material = Sludge, UseCollision = false };
            AddChild(c);
            c.GlobalPosition = at + Vector3.Up * 0.04f;
            if (crack) Block("Crack_" + id, ObjAt(id, new Vector3(0, -o.Pos.Y, 0)), new Vector3(0.6f, o.Pos.Y + 8f, 0.2f), Sludge, false);
            var pool = new Pool { Id = id, At = at, Crack = crack, Node = c };
            Pools.Add(pool);
            Add(id, crack ? "sludge_seep" : "sludge_pool", at, c.Radius + 0.5f, (pol, _) => { if (pol == Polarity.Aqua) Cleanse(pool); });
        }
        _slow = p => InSludge(p) ? LevelTuning.SludgeSlow : 1f;
        Ground.Slows.Add(_slow);
        // the window room's five ending places, playable
        if (Level.Data.AllRooms.Any(r => r.Objects.Any(o => o.Kind == "ending_place"))) { Endings = Attach<EndingSpots>(Level); Starter = CelestialStart.Attach(Endings); }   // integration glue: the window room starts the Celestial fight
        // g_gravity: from the gate on, gravity is lighter (jump height x1.3). Nothing says why.
        if (Obj("g_gravity") != null) Ground.GravityScale = 1f / LevelTuning.MoonJump;
        PlaceBuild();   // 12/31: the look (MoonKitPlace.cs)
    }

    public override void _ExitTree()
    {
        if (_slow != null) Ground.Slows.Remove(_slow);
        Ground.GravityScale = 1f;
        if (Place != null) Remiris.World.SkyDriver.OffWorld = false;
    }

    /// <summary>True when a point stands in live sludge.</summary>
    public bool InSludge(Vector3 world) => Pools.Any(p => p.Active && (p.At with { Y = 0 }).DistanceTo(world with { Y = 0 }) <= p.Node.Radius && Mathf.Abs(world.Y - p.At.Y) < 1.2f);

    /// <summary>A pool washed clean for good (world chemistry calls this when the ground there runs clear).</summary>
    public event Action<Pool> PoolCleansed;
    public bool ShadowOpened { get; private set; }

    /// <summary>The far wall's second power (alsoPower: "shadow"): a Shadow's held darkness opens it too.</summary>
    public bool WallTakesShadow => Obj("h1_far_wall")?.Str("alsoPower") == "shadow";

    public void Cleanse(Pool p)
    {
        if (p.Cleansed) return;
        if (p.Crack)
        {
            bool first = p.PushedBack <= 0f;
            p.PushedBack = LevelTuning.CrackPushSeconds;
            p.Node.Visible = false;
            if (first) Say("The seep draws back up the crack. It will come again.");
            return;
        }
        p.Cleansed = true;
        p.Node.Visible = false;
        Level.SetState(p.Id + ".cleansed");
        PoolCleansed?.Invoke(p);
        Say("The water takes the black out of the stone. The floor is pale again.");
    }

    void OnWall(Polarity pol, Vector3 at)
    {
        if (WallOpen) return;
        // a Shadow casts held darkness through the same slot; the wall takes it only where the level says so
        bool shadow = StoryFlags.Has("power.shadow");
        if (pol == Polarity.Luminous && (!shadow || WallTakesShadow)) { _lumen = LevelTuning.HoldWindow; return; }
        Marks++;
        var m = Block("Mark", at with { Y = Mathf.Max(at.Y, ObjAt("h1_far_wall").Y + 0.5f) }, new Vector3(0.8f, 0.8f, 0.05f), Mat(ElementHex(pol), 1f), false);
        _marks.Add((m, LevelTuning.MarkFadeSeconds));
    }

    static string ElementHex(Polarity p) => p switch
    {
        Polarity.Thermal => "#FF7A3A",
        Polarity.Kinetic => "#BFE8FF",
        Polarity.Electrostatic => "#9AB8FF",
        Polarity.Aqua => "#4AC0D0",
        Polarity.Resonant => "#C8A0FF",
        Polarity.Gravitational => "#8A7AB0",
        _ => "#FFFFFF",
    };

    protected override void Tick(float d)
    {
        LookTick(d);
        // h1
        bool inHall1 = Room("moon_hall1") is { } h1 && Level.RoomAt(Level.ToLocal(PlayerAt)) == h1.Id;
        if (inHall1 && !WallOpen) InHall += d;
        if (!HintShown && !WallOpen && InHall >= LevelTuning.FarWallHintSeconds) { HintShown = true; Say(Hint); }
        _lumen -= d;
        if (!WallOpen)
        {
            if (_lumen > 0f) LightHeld += d;
            else LightHeld = 0f;
            if (_door != null) { float up = 3.4f * Mathf.Min(1f, LightHeld / LevelTuning.LightHeldSeconds); _door.Visible = up > 0.05f; if (_door.Visible && Mathf.Abs(_door.Size.Y - up) > 0.15f) { float foot = _door.GlobalPosition.Y - _door.Size.Y * 0.5f; _door.Size = _door.Size with { Y = up }; _door.GlobalPosition = _door.GlobalPosition with { Y = foot + up * 0.5f }; } }
            if (LightHeld >= LevelTuning.LightHeldSeconds) OpenWall();
        }
        for (int i = _marks.Count - 1; i >= 0; i--)
        {
            var (node, left) = _marks[i];
            left -= d;
            if (left <= 0f) { if (IsInstanceValid(node)) node.QueueFree(); _marks.RemoveAt(i); }
            else { _marks[i] = (node, left); if (IsInstanceValid(node)) node.Scale = Vector3.One * (left / LevelTuning.MarkFadeSeconds); }
        }
        // h2
        foreach (var p in Pools.Where(p => p.Crack && p.PushedBack > 0f))
            if ((p.PushedBack -= d) <= 0f) p.Node.Visible = true;
        foreach (var p in Pools.Where(p => p.BurntOff > 0f))
            if ((p.BurntOff -= d) <= 0f && !p.Cleansed && p.PushedBack <= 0f) p.Node.Visible = true;
        if (InSludge(PlayerAt) && P != null && IsInstanceValid(P) && P.Stamina != null) P.Stamina.Drain(LevelTuning.SludgeDrain * d);
    }

    /// <summary>12/31: a player put down past the first hall (a save, a skip) finds its wall already open.</summary>
    public void LeaveOpen() { if (WallOpen) return; WallOpen = true; Level.SetState("h1_far_wall.open"); Level.OpenDoor("h1_far_wall"); }

    void OpenWall()
    {
        WallOpen = true;
        if (_door != null) _door.Visible = false;
        ShadowOpened = StoryFlags.Has("power.shadow");
        Level.SetState("h1_far_wall.open");
        Level.OpenDoor("h1_far_wall");
        Say(ShadowOpened ? "A doorway draws itself in darkness, and the stone folds back." : "A doorway draws itself in light, and the stone folds back.");
    }
}
