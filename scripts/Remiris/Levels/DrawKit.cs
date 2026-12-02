using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>v9.0 M5 (OPTION): the Draw labyrinth's Walk (draw_blockout.json), the gravity rooms.
///   r1 The Fall: the floor gives way DrawFloorSeconds after the player stands on it. In the shaft the fall is slowed and
///      bends toward the east wall. A held pull toward the glowing seam (a Draw cast near it, or Use held, since the
///      player does not hold Draw yet [GUESS]) lands them soft on the seam's ledge: power.draw. A miss lands them in moss
///      at the bottom, the seam glows brighter, and they climb back to the top for the retry. Never a death.
///   r2 crawl only: a cast inside the tunnel bumps the head and stops the player for 1 s.
///   r3 the fork: the left way is a loop that brings the player back to the fork (a 90 s walk in the finished level; the
///      block-out puts them straight back). The guide points right when asked (Use near her).
///   r4 Bent Hall: a Draw cast pulls the player to the face it lands on, in the order floor, east, ceiling, west, far.
///      The block-out has no wall walking, so each face is a ledge on that face; FaceChanged(face, up) is the hook for the
///      real gravity turn (game thread / player controller). The six loose stones fall to each new floor (the room's tell).
///   r5 The Dark: three side drops; stepping in one drops the player into spoil and they climb back (never a death). The
///      Listener walks ahead (a marker the audio thread can hang footfalls on); without a guide, drip markers instead.
///   r6 The Weight: eight stones lift (one Draw cast each) into a stair halfway up; the great stone needs two pullers (the
///      player's held cast plus the Listener, the room's echo, or a co-op second player). It opens r6_exit.
/// Guide: WorldState ws.rf.draw_route in welcome / escort / sentenced walks her in; other routes play without her.</summary>
public partial class DrawKit : SiteKit
{
    public enum Fall { Standing, Falling, OnSeam, InMoss }
    public static readonly string[] FaceOrder = { "floor", "east", "ceiling", "west", "far" };
    public event Action<string, Vector3> FaceChanged;

    // r1
    public Fall FallState { get; private set; } = Fall.Standing;
    public int Misses { get; private set; }
    public bool FloorGone { get; private set; }
    float _stood, _pull;
    CsgBox3D _floor, _seam;
    // r2
    public int Bumps { get; private set; }
    public float BumpLeft { get; private set; }
    // r3
    public int Loops { get; private set; }
    public bool AskedWay { get; private set; }
    // r4
    public int Face { get; private set; }
    public string FaceName => FaceOrder[Face];
    readonly List<CsgBox3D> _stones = new();
    readonly Dictionary<string, Vector3> _ledge = new();
    // r5
    public int Drops { get; private set; }
    public Node3D Listener { get; private set; }
    readonly List<Vector3> _drops = new();
    // r6
    public int StonesLifted { get; private set; }
    public bool GreatStoneUp { get; private set; }
    public float GreatHold { get; private set; }
    /// <summary>The second puller: the Listener on a guide route, the room's echo without one, or a co-op player.</summary>
    public bool SecondPuller = true;
    readonly List<CsgBox3D> _stair = new();
    CsgBox3D _great;

    public bool HasGuide
    {
        get
        {
            var route = WorldState.Get("ws.rf.draw_route");
            return string.IsNullOrEmpty(route) || route is "welcome" or "escort" or "sentenced" or "warren";
        }
    }

    protected override void Build()
    {
        BuildFall();
        BuildCrawl();
        BuildFork();
        BuildCube();
        BuildDark();
        BuildWeight();
    }

    // ------------------------------------------------------------------ r1 The Fall
    void BuildFall()
    {
        var r = Room("draw_r1");
        if (r == null) return;
        _floor = Level.Geometry.GetNodeOrNull<CsgBox3D>("Room_draw_r1/Floor_0");
        float w = r.W, l = r.L, depth = LevelTuning.DrawShaftDepth;
        // the shaft below the floor: four walls down to the moss, a gap in the east wall where the crawl tunnel leaves
        Block("ShaftWest", At("draw_r1", new Vector3(-w * 0.5f - 0.25f, -depth - 1f, l * 0.5f)), new Vector3(0.5f, depth + 0.5f, l + 1f), Dead);
        Block("ShaftBack", At("draw_r1", new Vector3(0, -depth - 1f, -0.25f)), new Vector3(w + 1f, depth + 0.5f, 0.5f), Dead);
        Block("ShaftEastLow", At("draw_r1", new Vector3(w * 0.5f + 0.25f, -depth - 1f, l * 0.5f)), new Vector3(0.5f, depth - 20.5f, l + 1f), Dead);
        Block("ShaftEastHigh", At("draw_r1", new Vector3(w * 0.5f + 0.25f, -18.5f, l * 0.5f)), new Vector3(0.5f, 18f, l + 1f), Dead);
        Block("ShaftFrontLow", At("draw_r1", new Vector3(0, -depth - 1f, l + 0.25f)), new Vector3(w + 1f, depth - 20.5f, 0.5f), Dead);
        Block("ShaftFrontHigh", At("draw_r1", new Vector3(0, -18.5f, l + 0.25f)), new Vector3(w + 1f, 18f, 0.5f), Dead);
        Block("ShaftFrontWest", At("draw_r1", new Vector3(-1f, -21.5f, l + 0.25f)), new Vector3(w - 2.5f, 3f, 0.5f), Dead);
        // the only way on is down: the loader's corridor from the top door is plugged
        Block("FallOnly", At("draw_r1", new Vector3(0, 0, l + 0.25f)), new Vector3(Level.Data.CorridorW + 0.4f, Level.Data.CorridorH, 0.6f), Dead);
        Block("Moss", At("draw_r1", new Vector3(0, -depth - 0.5f, l * 0.5f)), new Vector3(w, 0.5f, l), Mat("#4F6B3A"));
        // the seam: a glowing line on the east wall and a ledge under it that runs to the crawl tunnel
        _seam = Block("Seam", At("draw_r1", new Vector3(w * 0.5f - 0.05f, -20f, 4f)), new Vector3(0.1f, 3f, 0.4f), Glow, false);
        Block("SeamLedge", At("draw_r1", new Vector3(w * 0.5f - 1f, -20.5f, (4f + l) * 0.5f)), new Vector3(2f, 0.5f, l - 2f), Dead);
        _ledge["seam"] = At("draw_r1", new Vector3(w * 0.5f - 1f, -20f, 4.5f));
        _ledge["moss"] = At("draw_r1", new Vector3(0, -depth, l * 0.5f));
        _ledge["top"] = At("draw_r1", new Vector3(0, 0, 1f));
        Add("r1_seam", "seam", At("draw_r1", new Vector3(w * 0.5f, -20f, 4f)), 5f, (pol, _) => { if (pol == Polarity.Gravitational) _pull = LevelTuning.HoldWindow; });
    }

    bool InRoom(string id, Vector3 world, float below = 0f, float above = 6f)
    {
        var r = Room(id);
        if (r == null) return false;
        var local = Level.ToLocal(world) - r.At;
        return Mathf.Abs(local.X) <= r.W * 0.5f + 0.3f && local.Z >= -0.3f && local.Z <= r.L + 0.3f && local.Y >= below && local.Y <= above;
    }

    void TickFall(float d)
    {
        var r = Room("draw_r1");
        if (r == null) return;
        var local = Level.ToLocal(PlayerAt) - r.At;
        switch (FallState)
        {
            case Fall.Standing:
                if (FloorGone || !InRoom("draw_r1", PlayerAt, -0.5f, 2.5f) || local.Z < 1.5f) { _stood = 0f; return; }
                _stood += d;
                if (_stood >= LevelTuning.DrawFloorSeconds) DropFloor();
                break;
            case Fall.Falling:
                if (UseHeld) _pull = LevelTuning.HoldWindow;
                _pull -= d;
                // the bend: the fall leans toward the east wall, slow enough to aim
                if (P != null && IsInstanceValid(P))
                {
                    P.Velocity = P.Velocity with { Y = Mathf.Max(P.Velocity.Y, -LevelTuning.DrawFallSpeed) };
                    if (local.Y < -4f && Feet == null) P.GlobalPosition += Level.GlobalBasis.X * LevelTuning.DrawBend * d;
                }
                if (_pull > 0f && local.Y <= -12f && local.Y >= -24f) Land(true);
                else if (local.Y <= -LevelTuning.DrawShaftDepth + 1.5f) Land(false);
                break;
            case Fall.InMoss:
                _stood += d;
                if (_stood >= LevelTuning.DrawMossSeconds) Retry();
                break;
        }
    }

    /// <summary>The floor goes (tests call it).</summary>
    public void DropFloor()
    {
        if (FloorGone) return;
        FloorGone = true;
        FallState = Fall.Falling;
        _pull = 0f;
        if (_floor != null && IsInstanceValid(_floor)) { _floor.UseCollision = false; _floor.Visible = false; }
        Say("The floor gives. You fall, and the fall leans east, toward a seam of light.");
    }

    void Land(bool seam)
    {
        FallState = seam ? Fall.OnSeam : Fall.InMoss;
        _stood = 0f;
        Move(_ledge[seam ? "seam" : "moss"]);
        if (seam)
        {
            StoryFlags.Set("power.draw");
            Level.SetState("r1_seam.landed");
            Say("The pull answers you. You land soft on the seam, and the weight of things is yours to move.");
        }
        else
        {
            Misses++;
            if (_seam != null) _seam.Material = Mat("#DFF4FF", 1f + Misses);
            Say("Moss, deep and soft. Above you the seam glows brighter.");
        }
    }

    void Retry()
    {
        FallState = Fall.Standing;
        FloorGone = false;
        _stood = 0f;
        if (_floor != null && IsInstanceValid(_floor)) { _floor.UseCollision = true; _floor.Visible = true; }
        Move(_ledge["top"]);
        Say("You climb the roots back to the top. The floor has knit itself again.");
    }

    void Move(Vector3 world)
    {
        if (Feet != null) Feet = world;
        else if (P != null && IsInstanceValid(P)) { P.Velocity = Vector3.Zero; P.TeleportTo(world, P.GlobalRotation.Y); }
    }

    // ------------------------------------------------------------------ r2 crawl only
    void BuildCrawl()
    {
        var r = Room("draw_r2");
        if (r == null) return;
        for (int i = 0; i < 6; i++)   // the hand marks at crawl height
            Block($"HandMark_{i}", At("draw_r2", new Vector3(r.W * 0.5f - 0.05f, 0.4f, 3f + i * 4.5f)), new Vector3(0.05f, 0.15f, 0.12f), Coral, false);
    }

    /// <summary>A cast went off: inside the crawl tunnel it bumps the head (the caster hook; tests call it).</summary>
    public void CastFrom(Vector3 feet)
    {
        if (!InRoom("draw_r2", feet, -0.5f, 1.5f)) return;
        Bumps++;
        BumpLeft = LevelTuning.DrawBumpSeconds;
        if (P != null && IsInstanceValid(P)) P.CutsceneLock = true;
        Say("Your head knocks the roof. No room for that here.");
    }

    // ------------------------------------------------------------------ r3 the fork
    void BuildFork()
    {
        var r = Room("draw_r3");
        if (r == null) return;
        Block("ForkSplit", At("draw_r3", new Vector3(0, 0, 10f)), new Vector3(2f, r.H, 4f), Dead);
        Block("LeftMouth", At("draw_r3", new Vector3(-r.W * 0.5f + 1.5f, 0, r.L - 0.6f)), new Vector3(3f, 2.4f, 0.2f), Sludge, false);
        if (!HasGuide)
            Block("ListenerStatue", At("draw_r3", new Vector3(0, 0, 6f)), new Vector3(0.8f, 1.2f, 0.8f), Mat("#8C8A80"));
    }

    void TickFork()
    {
        var r = Room("draw_r3");
        if (r == null) return;
        var local = Level.ToLocal(PlayerAt) - r.At;
        if (UsePressed && Near(At("draw_r3", new Vector3(0, 0, 6f)), 2.5f) && !AskedWay)
        {
            AskedWay = true;
            Level.SetState("r3_fork.asked");
            Say(HasGuide ? "She points right without looking up." : "The seated Listener's stone hand points right.");
        }
        if (local.Y > -1f && local.Y < 3f && local.X < -r.W * 0.5f + 3f && local.Z > r.L - 1.5f && local.Z < r.L + 0.5f) TakeLeft();
    }

    /// <summary>The left way: a loop back to the fork (tests call it).</summary>
    public void TakeLeft()
    {
        Loops++;
        Move(At("draw_r3", new Vector3(-2f, 0, 2f)));
        Say(Loops == 1 ? "A long way round in the roots, and here is the fork again." : "The fork again. The roots only go round.");
    }

    // ------------------------------------------------------------------ r4 Bent Hall
    void BuildCube()
    {
        var r = Room("draw_r4");
        if (r == null) return;
        float s = r.W, h = 0.3f;
        // a ledge on each face that is a floor in turn (the block-out stand-in for walking on it), and the ceiling
        Block("FaceEast", At("draw_r4", new Vector3(s * 0.5f - 1.25f, 5f, s * 0.5f)), new Vector3(2.5f, h, 3f), Copper);
        Block("FaceCeiling", At("draw_r4", new Vector3(0, 9.4f, s * 0.5f)), new Vector3(3f, h, 3f), Copper);
        Block("Ceiling", At("draw_r4", new Vector3(0, r.H, s * 0.5f)), new Vector3(s, 0.4f, s), Dead);
        Block("FaceWest", At("draw_r4", new Vector3(-s * 0.5f + 1.25f, 5f, s * 0.5f)), new Vector3(2.5f, h, 3f), Copper);
        _ledge["floor"] = At("draw_r4", new Vector3(0, 0, 2f));
        _ledge["east"] = At("draw_r4", new Vector3(s * 0.5f - 1.25f, 5.3f, s * 0.5f));
        _ledge["ceiling"] = At("draw_r4", new Vector3(0, 9.7f, s * 0.5f));
        _ledge["west"] = At("draw_r4", new Vector3(-s * 0.5f + 1.25f, 5.3f, s * 0.5f));
        _ledge["far"] = At("draw_r4", new Vector3(0, Level.ExitY("draw_r4"), r.L - 1.25f));
        Add("r4_east", "face", At("draw_r4", new Vector3(s * 0.5f, 6f, s * 0.5f)), 6f, (pol, _) => Pull(pol, "east"));
        Add("r4_west", "face", At("draw_r4", new Vector3(-s * 0.5f, 6f, s * 0.5f)), 6f, (pol, _) => Pull(pol, "west"));
        Add("r4_ceiling", "face", At("draw_r4", new Vector3(0, r.H - 1f, s * 0.5f)), 5f, (pol, _) => Pull(pol, "ceiling"));
        Add("r4_far", "face", At("draw_r4", new Vector3(0, 6f, r.L)), 5f, (pol, _) => Pull(pol, "far"));
        for (int i = 0; i < 6; i++)
            _stones.Add(Block($"LooseStone_{i}", At("draw_r4", new Vector3(-3f + (i % 3) * 3f, 0, 4f + (i / 3) * 4f)), new Vector3(0.6f, 0.5f, 0.6f), Mat("#7A6A58"), false));
    }

    /// <summary>A Draw cast landed on a face (Hit routes here; tests call it with the face's name).</summary>
    public bool Pull(Polarity pol, string face)
    {
        if (pol != Polarity.Gravitational || Face >= FaceOrder.Length - 1) return false;
        // the nearest face piece can catch a cast meant for another; the far face only counts last, the rest in order
        if (FaceOrder[Face + 1] != face) { if (face != FaceName) Say("The pull slides off. That face isn't ready to be a floor yet."); return false; }
        Face++;
        Move(_ledge[face]);
        var up = face switch { "east" => -Level.GlobalBasis.X, "west" => Level.GlobalBasis.X, "ceiling" => -Level.GlobalBasis.Y, "far" => -Level.GlobalBasis.Z, _ => Level.GlobalBasis.Y };
        FaceChanged?.Invoke(face, up);
        var r = Room("draw_r4");
        foreach (var (st, i) in _stones.Select((st, i) => (st, i)))
        {
            var off = new Vector3(-3f + (i % 3) * 3f, 0, 4f + (i / 3) * 4f);
            var local = face switch
            {
                "east" => new Vector3(r.W * 0.5f - 0.3f, 2f + (i % 3) * 3f, off.Z),
                "ceiling" => off with { Y = r.H - 0.5f },
                "west" => new Vector3(-r.W * 0.5f + 0.3f, 2f + (i % 3) * 3f, off.Z),
                "far" => new Vector3(off.X, 2f + (i / 3) * 4f, r.L - 0.3f),
                _ => off,
            };
            st.GlobalPosition = At("draw_r4", local);
        }
        Level.SetState($"r4_faces.{face}");
        if (face == "far") { Level.SetState("r4_faces.done"); Say("The far face is down. The way on is under your feet."); }
        else Say($"The {face} is the floor now.");
        return true;
    }

    // ------------------------------------------------------------------ r5 The Dark
    void BuildDark()
    {
        var r = Room("draw_r5");
        if (r == null) return;
        for (int i = 0; i < 3; i++)
        {
            float z = r.L * (i + 1) / 4f;
            var at = At("draw_r5", new Vector3(r.W * 0.5f - 0.5f, 0.02f, z));
            _drops.Add(at);
            Block($"SideDrop_{i}", at, new Vector3(1f, 0.04f, 1.6f), Sludge, false);
            Block($"DropLadder_{i}", At("draw_r5", new Vector3(r.W * 0.5f - 0.1f, 0, z + 0.9f)), new Vector3(0.1f, 1.2f, 0.5f), Bark, false);
        }
        Listener = new Node3D { Name = HasGuide ? "Listener" : "Drips" };
        AddChild(Listener);
        Listener.GlobalPosition = At("draw_r5", new Vector3(0, 0, 2f));
        if (HasGuide) Listener.AddChild(new CsgBox3D { Name = "Shape", Size = new Vector3(0.5f, 1.1f, 0.5f), Position = Vector3.Up * 0.55f, Material = Mat("#A08A70"), UseCollision = false });
        else
            for (int i = 0; i < 8; i++)
                Block($"Drip_{i}", At("draw_r5", new Vector3(0, 0.02f, 4f + i * 7f)), new Vector3(0.3f, 0.04f, 0.3f), Water, false);
    }

    void TickDark(float d)
    {
        var r = Room("draw_r5");
        if (r == null) return;
        if (Listener != null && InRoom("draw_r5", PlayerAt, -1f, 3f))
        {
            var local = Level.ToLocal(PlayerAt) - r.At;
            float z = Mathf.Clamp(local.Z + LevelTuning.ListenerLead, 2f, r.L - 1f);
            var want = At("draw_r5", new Vector3(0, 0, z));
            Listener.GlobalPosition = Listener.GlobalPosition.MoveToward(want, LevelTuning.EchoWalkSpeed * 2f * d);
        }
        for (int i = 0; i < _drops.Count; i++)
            if ((PlayerAt with { Y = 0 }).DistanceTo(_drops[i] with { Y = 0 }) < 0.7f && Mathf.Abs(PlayerAt.Y - _drops[i].Y) < 1f) StepInDrop(i);
    }

    /// <summary>A side drop: 3 m into soft spoil and the ladder back up (tests call it).</summary>
    public void StepInDrop(int i)
    {
        Drops++;
        Move(At("draw_r5", new Vector3(0, 0, Room("draw_r5").L * (i + 1) / 4f - 1.5f)));
        Say("You drop three metres into soft spoil, and climb the ladder back. Follow the footfalls.");
    }

    // ------------------------------------------------------------------ r6 The Weight
    void BuildWeight()
    {
        var r = Room("draw_r6");
        if (r == null) return;
        for (int i = 0; i < LevelTuning.WeightStones; i++)
        {
            int n = i;
            var loose = At("draw_r6", new Vector3(-5f + (i % 4) * 3.3f, 0, 2.5f + (i / 4) * 2f));
            var stone = Block($"Weight_{i}", loose, new Vector3(1.4f, 0.75f, 1.4f), Mat("#7A6A58"));
            _stair.Add(stone);
            Add($"r6_small_{i}", "liftable", loose, 1.2f, (pol, _) => { if (pol == Polarity.Gravitational) Lift(n); });
        }
        _great = Block("GreatStone", At("draw_r6", new Vector3(4f, 0, 6f)), new Vector3(3f, 2.5f, 3f), Mat("#5E5348"));
        Add("r6_big", "great_stone", At("draw_r6", new Vector3(4f, 1f, 6f)), 2.5f, (pol, _) => { if (pol == Polarity.Gravitational) _greatHeld = LevelTuning.HoldWindow; });
    }
    float _greatHeld;
    readonly HashSet<int> _lifted = new();

    /// <summary>The stair step this stone goes to: up toward the exit, the eighth halfway up.</summary>
    Vector3 StepFor(int i) => At("draw_r6", new Vector3(-4f, (i + 1) * LevelTuning.WeightStep - 0.75f, 5f + i * 1.1f));

    public bool Lift(int i)
    {
        if (i < 0 || i >= _stair.Count || !_lifted.Add(i)) return false;
        StonesLifted++;
        _stair[i].GlobalPosition = StepFor(i) + Vector3.Up * 0.375f;
        Pieces.RemoveAll(p => p.Id == $"r6_small_{i}");
        if (StonesLifted == LevelTuning.WeightStones) { Level.SetState("r6_small.stair"); Say("The stair stands halfway up. The last step is the great stone."); }
        return true;
    }

    void TickWeight(float d)
    {
        if (GreatStoneUp || _great == null) return;
        _greatHeld -= d;
        bool pulling = _greatHeld > 0f && StonesLifted >= LevelTuning.WeightStones;
        if (pulling && SecondPuller) GreatHold += d;
        else if (pulling && GreatHold == 0f && Log.LastOrDefault() != Alone) Say(Alone);
        else if (!pulling) GreatHold = Mathf.Max(0f, GreatHold - d);
        if (GreatHold >= LevelTuning.GreatStoneSeconds) RaiseGreat();
    }
    const string Alone = "It doesn't move for one. It needs two.";

    void RaiseGreat()
    {
        GreatStoneUp = true;
        var r = Room("draw_r6");
        _great.GlobalPosition = At("draw_r6", new Vector3(-4f, LevelTuning.WeightStones * LevelTuning.WeightStep, 5f + LevelTuning.WeightStones * 1.1f + 1.5f));
        _great.Size = new Vector3(3f, 0.6f, 3f);
        // and the last climb: a ledge from the great stone to the exit at y 12
        Block("TopLedge", At("draw_r6", new Vector3(-4f, 11.7f, r.L - 2f)), new Vector3(3f, 0.3f, 5f), Dead);
        Level.SetState("r6_big.up");
        Level.OpenDoor("r6_exit");
        Say(HasGuide ? "You and the Listener pull together, and the great stone rises." : "A pale figure pulls beside you. You were never doing it alone. The great stone rises.");
    }

    // ------------------------------------------------------------------
    public override void _Ready()
    {
        base._Ready();
        var caster = P != null && IsInstanceValid(P) ? P.FindChildren("*", "", true, false).OfType<Remiris.Field.PolarityCaster>().FirstOrDefault() : null;
        if (caster != null) caster.OnCast += (_, _, _, _, _) => CastFrom(PlayerAt);
    }

    protected override void Tick(float d)
    {
        if (BumpLeft > 0f && (BumpLeft -= d) <= 0f && P != null && IsInstanceValid(P)) P.CutsceneLock = false;
        TickFall(d);
        TickFork();
        TickDark(d);
        TickWeight(d);
    }
}
