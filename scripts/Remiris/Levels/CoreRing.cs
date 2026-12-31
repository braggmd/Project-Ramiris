using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>12/31 [DRAFT - Claude, PROTOTYPE numbers]: where the priests who still live have gone to ground (quest q_main_sc_4_03, encounter enc_4_03).
/// A round gallery about the shaft that goes down to the core. Behind five doors in its outer wall a light burns for each living priest, and
/// a line of it runs over the rail and down the shaft. Two Hulks walk round and round.
///
/// The firm rules:
///   The Hulks    walk the ring one way and see only what is in front of them. Nothing they hear turns them round but a line that is cut.
///   The crystal  grows in clusters by the rail. Struck, or touched by Volt, it hums for a moment and bursts, once. A Hulk is hurt by it and dazed.
///   The lines    are cut at the doors. Cutting one wakes the ring; the priest comes out when the Hulks are down.
///   The stair    is open all the time. Whoever is left behind a door goes on feeding the core.
/// How a clever player uses it: walk behind a Hulk, and let the crystal go off as it passes. Or leave, and pay for it later.
/// A pocket place (Story/CampaignCoreRing.cs). Local axes: the stair at +z. Numbers: Constants CRing*. Tests: tag corering.</summary>
public partial class CoreRing : Node3D
{
    public sealed class Door { public int No; public string Priest = ""; public Vector3 At, In; public bool Cut; public Node3D Line; public OmniLight3D Lamp; public bool Feeds => Priest.Length > 0 && !Cut; }
    public sealed class Crystal { public Vector3 At; public float Hum; public bool Spent; public Node3D Node; public StandardMaterial3D Mat; public OmniLight3D Lamp; }
    public sealed class Walker { public EnemyAI E; public bool Awake; }

    public const float Inner = 6.5f, Outer = 14.5f, Path = 11.6f, Tall = 7f;
    public static readonly Vector3 StairAt = new(0f, 0f, 13f);

    public readonly List<Door> Doors = new();
    public readonly List<Crystal> Crystals = new();
    public readonly List<Walker> Hulks = new();
    public bool Live { get; private set; }
    /// <summary>The player has gone up the stair.</summary>
    public bool Out { get; private set; }
    /// <summary>A line was cut and its priest is ready to come out.</summary>
    public Door Called { get; private set; }
    public int Bursts { get; private set; }
    public int Hit { get; private set; }
    public float Seconds { get; private set; }
    public Func<string, Vector3, string, EnemyAI> SpawnFoe;
    public Action<string> Tell, Prompt;
    public bool DebugUse;

    PlayerController _p; bool _useWas, _hooked, _left; readonly HashSet<string> _told = new(); Door _waiting;

    public static CoreRing Raise(Node parent, Vector3 at, PlayerController p, IEnumerable<string> priests)
    {
        var r = new CoreRing { Name = "CoreRing", _p = p }; parent.AddChild(r); r.GlobalPosition = at; r.Build(priests.ToList()); return r;
    }
    public Vector3 W(Vector3 l) => ToGlobal(l);
    public Vector3 L(Node3D n) => ToLocal(n.GlobalPosition);
    Vector3 Me => L(_p);
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    static bool Up(EnemyAI e) => e != null && IsInstanceValid(e) && !e.Health.IsDead;
    public static Vector3 Round(float a, float r) => new(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
    public IEnumerable<Walker> Standing => Hulks.Where(h => Up(h.E));
    public IEnumerable<Door> Feeding => Doors.Where(d => d.Feeds);
    void Once(string line) { if (_told.Add(line)) Tell?.Invoke(line); }

    // ------------------------------------------------------------------ building
    StaticBody3D Solid(string name, Vector3 size, Vector3 at, Material m, float yaw = 0f)
    {
        var b = new StaticBody3D { Name = name, Position = at, Rotation = new(0f, yaw, 0f) }; AddChild(b);
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } }); b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = m } }); return b;
    }
    static MeshInstance3D Dress(Node3D on, Mesh mesh, Vector3 at, Material m, Vector3 rot = default) { var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Position = at, RotationDegrees = rot }; on.AddChild(n); return n; }
    static BoxMesh Cube(float x, float y, float z) => new() { Size = new(x, y, z) };
    static StandardMaterial3D Plain(string c, float rough = 0.9f, float metal = 0f) => new() { AlbedoColor = new Color(c), Roughness = rough, Metallic = metal };
    static StandardMaterial3D Glow(string c, float power) => new() { AlbedoColor = new Color(c), EmissionEnabled = true, Emission = new Color(c), EmissionEnergyMultiplier = power };

    void Build(List<string> priests)
    {
        var floor = BreakIn.Rough("#6E6A72", "#4E4B54"); var wall = BreakIn.Rough("#7A7480", "#56515C"); var dark = BreakIn.Rough("#46424C", "#312E36"); var iron = Plain("#36363A", 0.45f, 0.7f);
        const int n = 30; float step = Mathf.Tau / n, wide = 2f * (Outer + 0.6f) * Mathf.Tan(step * 0.5f) + 0.05f;
        // the shaft is shut to feet and open to light: the floor is one disc, the hole in it is painted, the rail holds
        var f = new StaticBody3D { Name = "Floor" }; AddChild(f); f.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = Outer + 2f, Height = 1f }, Position = Vector3.Down * 0.5f });
        Dress(f, new CylinderMesh { TopRadius = Outer + 2f, BottomRadius = Outer + 2f, Height = 1f, RadialSegments = n }, Vector3.Down * 0.5f, floor); Dress(f, new CylinderMesh { TopRadius = Inner - 0.5f, BottomRadius = Inner - 0.5f, Height = 0.04f, RadialSegments = n }, new(0f, 0.015f, 0f), Plain("#070809", 1f)); for (int i = 0; i < 3; i++) Dress(f, new TorusMesh { InnerRadius = 4.6f - i * 1.5f, OuterRadius = 4.72f - i * 1.5f, Rings = 40, RingSegments = 5 }, new(0f, 0.04f, 0f), Glow(i == 0 ? "#2E5A46" : i == 1 ? "#3F8060" : "#6FC49A", 0.5f + i * 0.7f));
        for (int i = 0; i < n; i++)
        {
            float a = i * step; bool door = i % 6 == 3 || i == 0; var o = Round(a, 1f); if (!door) Solid("Wall", new(wide, Tall, 1.2f), Round(a, Outer + 0.6f) + Vector3.Up * Tall * 0.5f, wall, a); else { Solid("Lintel", new(wide, Tall - 3.4f, 1.2f), Round(a, Outer + 0.6f) + Vector3.Up * (3.4f + (Tall - 3.4f) * 0.5f), dark, a); Solid("Jamb", new(wide * 1.7f, 3.6f, 0.6f), Round(a, Outer + 1.9f) + Vector3.Up * 1.7f, Plain("#141318"), a); }
            if (i % 3 == 0 && !door || i % 6 == 2 || i % 6 == 4) Dress(this, new CylinderMesh { TopRadius = 0.32f, BottomRadius = 0.42f, Height = Tall, RadialSegments = 8 }, Round(a + (i % 6 == 2 ? 0.5f : i % 6 == 4 ? -0.5f : 0f) * step, Outer - 0.1f) + Vector3.Up * Tall * 0.5f, dark);
            Dress(this, new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.05f, Height = 1.1f, RadialSegments = 6 }, Round(a, Inner) + Vector3.Up * 0.55f, iron); Dress(this, Cube(2f * Inner * Mathf.Tan(step * 0.5f) + 0.04f, 0.08f, 0.08f), Round(a, Inner) + Vector3.Up * 1.1f, iron, new(0f, Mathf.RadToDeg(a), 0f));
        }
        var rail = new StaticBody3D { Name = "Rail" }; AddChild(rail); rail.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = Inner, Height = 2.4f }, Position = Vector3.Up * 1.2f });
        Dress(this, new TorusMesh { InnerRadius = Outer - 1.2f, OuterRadius = Outer + 1.4f, Rings = 40, RingSegments = 6 }, new(0f, Tall + 0.2f, 0f), dark); Dress(this, new CylinderMesh { TopRadius = 2f, BottomRadius = Outer + 1.4f, Height = 5f, RadialSegments = n, CapTop = false, CapBottom = false }, new(0f, Tall + 2.6f, 0f), new StandardMaterial3D { AlbedoColor = new Color("#3A3640"), Roughness = 1f, CullMode = BaseMaterial3D.CullModeEnum.Disabled });
        for (int i = 0; i < 5; i++) Dress(this, Cube(2.6f, 0.3f, 0.7f), Round(0f, Outer + 0.2f + i * 0.45f) + Vector3.Up * (0.15f + i * 0.3f), floor);   // the stair up
        AddChild(new OmniLight3D { Position = Round(0f, Outer - 0.6f) + Vector3.Up * 3.4f, LightColor = new Color("#FFD0A0"), LightEnergy = 1.6f, OmniRange = 8f });
        for (int i = 0; i < 5; i++)
        {
            float a = (3 + i * 6) * step; var d = new Door { No = i, At = Round(a, Outer - 0.4f), In = Round(a, Outer - 2.4f), Priest = i < priests.Count ? priests[i] : "" }; Doors.Add(d); var o = Round(a, 1f);
            Dress(this, Cube(1.7f, 2.9f, 0.16f), Round(a, Outer + 1.5f) + Vector3.Up * 1.45f, BreakIn.Rough("#4E382A", "#33251C"), new(0f, Mathf.RadToDeg(a), 0f)); Dress(this, Cube(0.5f, 0.5f, 0.1f), Round(a, Outer + 1.38f) + Vector3.Up * 2f, Plain("#B08A3A", 0.35f, 0.7f), new(0f, Mathf.RadToDeg(a), 45f));
            if (d.Priest.Length == 0) continue;
            AddChild(d.Line = new Node3D { Name = "Line" }); var c = new Color("#9FE8C0"); void Seg(Vector3 p, Vector3 q) { var v = q - p; var m = Dress(d.Line, Cube(0.09f, 0.09f, v.Length()), (p + q) * 0.5f, Glow("#5FB48A", 0.7f)); m.LookAtFromPosition(d.Line.ToGlobal((p + q) * 0.5f), d.Line.ToGlobal(q), Mathf.Abs(v.Normalized().Y) > 0.9f ? Vector3.Right : Vector3.Up); }
            Seg(Round(a, Outer + 1.4f) + Vector3.Up * 2.7f, Round(a, Outer - 0.2f) + Vector3.Up * 2.9f); Seg(Round(a, Outer - 0.2f) + Vector3.Up * 2.9f, Round(a, Inner) + Vector3.Up * 3.1f); Seg(Round(a, Inner) + Vector3.Up * 3.1f, new(0f, 0.2f, 0f));
            d.Lamp = new OmniLight3D { Position = Round(a, Outer - 0.8f) + Vector3.Up * 2.4f, LightColor = c, LightEnergy = 1.8f, OmniRange = 7f }; AddChild(d.Lamp);
        }
        for (int i = 0; i < Constants.CRingCrystals; i++)
        {
            float a = i * Mathf.Tau / Constants.CRingCrystals; if (i == 0) a += 0.35f; var at = Round(a, Inner + 0.95f); var m = new StandardMaterial3D { AlbedoColor = new Color("#8FA8E0"), Roughness = 0.12f, EmissionEnabled = true, Emission = new Color("#5F80D8"), EmissionEnergyMultiplier = 0.7f };
            var c = new Crystal { At = at, Mat = m }; Crystals.Add(c); AddChild(c.Node = new Node3D { Name = "Crystal", Position = at });
            for (int k = 0; k < 6; k++) { float h = 0.8f + k * 5 % 4 * 0.35f; Dress(c.Node, new PrismMesh { Size = new(0.32f, h, 0.32f) }, new(Mathf.Sin(k * 1.9f) * 0.3f, h * 0.45f, Mathf.Cos(k * 2.3f) * 0.3f), m, new(Mathf.Cos(k * 2f) * 18f, k * 50f, Mathf.Sin(k * 3f) * 18f)); }
            c.Node.AddChild(c.Lamp = new OmniLight3D { Position = Vector3.Up, LightColor = new Color("#8FB0FF"), LightEnergy = 0.9f, OmniRange = 5f });
        }
        AddChild(new OmniLight3D { Name = "Shaft", Position = Vector3.Up * 1.5f, LightColor = new Color("#7FC8A0"), LightEnergy = 2.2f, OmniRange = 17f, OmniAttenuation = 0.8f }); AddChild(new OmniLight3D { Name = "Vault", Position = Vector3.Up * 6.4f, LightColor = new Color("#8C8AB0"), LightEnergy = 1.7f, OmniRange = 24f, OmniAttenuation = 0.7f });
    }

    // ------------------------------------------------------------------ the ring
    /// <param name="hulks">False after a priest's fight was lost or won: the Hulks stay dead.</param>
    public void Begin(bool hulks = true)
    {
        if (hulks) for (int i = 0; i < 2; i++)
        {
            var at = Round(i == 0 ? Mathf.Pi * 0.75f : Mathf.Pi * 1.75f - 0.6f, Path); var e = SpawnFoe != null ? SpawnFoe(i == 0 ? "thrall_hulk_claw" : "thrall_hulk_shield", W(at + Vector3.Up * 0.05f), "corering") : EnemyAI.Spawn(this, i == 0 ? "thrall_hulk_claw" : "thrall_hulk_shield", W(at + Vector3.Up * 0.05f), 0f, null, "corering");
            var h = new Walker { E = e }; Hulks.Add(h); e.DropErrand(); e.Sense.Reset(); e.Blind = true; e.Freeze_(true); e.BlowScale = Constants.CRingBlow; e.Health.Rescale(e.Health.MaxHealth * Constants.CRingHulk); e.Health.OnDamaged += (a, _) => { if (a > 0f && !_bursting) Rouse(h); };
        }
        Live = true; Tell?.Invoke(!hulks ? StoryDraft.CRingBack : Feeding.Any() ? StoryDraft.CRingBegin : StoryDraft.CRingEmpty);
    }
    bool _bursting;
    void Rouse(Walker h) { if (h.Awake || !Up(h.E)) return; h.Awake = true; var e = h.E; e.SteerAdd = Vector3.Zero; e.Freeze_(false); e.Blind = false; e.Target = _p; e.Sense.Awareness = 1f; e.Sense.LastKnown = _p.GlobalPosition; e.Sense.HasLastKnown = true; e.Sense.SinceSeen = 0f; if (e.State is AiState.Idle or AiState.Patrol or AiState.Search or AiState.GiveUp) e.Enter(AiState.Chase); }
    void HulkTick(Walker h, float d)
    {
        var e = h.E; if (h.Awake) return; if (e.State != AiState.Idle && e.State != AiState.Stunned) e.Enter(AiState.Idle); e.Sense.Reset(); var at = L(e); float a = Mathf.Atan2(at.X, at.Z); var to = Round(a + 0.22f, Path) - at; to.Y = 0f;
        if (e.State == AiState.Stunned) { e.SteerAdd = Vector3.Zero; return; }
        var dir = to.Normalized(); e.SteerAdd = GlobalBasis * dir * Constants.CRingPace; e.SetYawForTest(Mathf.LerpAngle(e.Rotation.Y, Mathf.Atan2(-dir.X, -dir.Z), Mathf.Min(1f, d * 4f)));
        var me = (Me - at) with { Y = 0f }; float see = _p.Movement.IsCrouching ? Constants.CRingSee * 0.55f : Constants.CRingSee; if (me.Length() < see && me.Normalized().Dot(dir) > 0.45f) { Once(StoryDraft.CRingSeen); Rouse(h); }
    }
    public bool Strike(Crystal c) { if (c.Spent || c.Hum > 0f) return false; c.Hum = Constants.CRingHum; Remiris.Audio.AudioHooks.Play("stone_crack", W(c.At)); return true; }
    void Burst(Crystal c)
    {
        c.Spent = true; c.Hum = 0f; Bursts++; c.Node.Scale = new(1f, 0.25f, 1f); c.Mat.EmissionEnergyMultiplier = 0.05f; c.Lamp.LightEnergy = 0.1f; Remiris.Audio.AudioHooks.Play("rock_impact", W(c.At)); _bursting = true;
        foreach (var h in Standing.Where(h => Flat(L(h.E) - c.At) < Constants.CRingBurst).ToList()) { Hit++; h.E.Health.Damage(h.E.Health.MaxHealth * Constants.CRingHurt, null); if (Up(h.E)) h.E.StunFor(Constants.CRingDaze); Once(StoryDraft.CRingBurst); }
        _bursting = false; if (Flat(Me - c.At) < Constants.CRingBurst * 0.7f) _p.TakeHit(Constants.CRingSelf, (Me - c.At).Normalized() * 5f + Vector3.Up * 2f, this);
    }
    public bool Cut(Door d)
    {
        if (!d.Feeds || _waiting != null) return false;
        d.Cut = true; d.Line.Visible = false; d.Lamp.LightEnergy = 0.2f; _waiting = d; Remiris.Audio.AudioHooks.Play("stone_crack", W(d.At)); Tell?.Invoke(Standing.Any() ? StoryDraft.CRingCutHulks : StoryDraft.CRingCut); foreach (var h in Standing) Rouse(h); return true;
    }
    /// <summary>The story has seen to the priest who was called.</summary>
    public void Answered(bool down) { if (Called == null) return; if (!down) { Called.Cut = false; Called.Line.Visible = true; Called.Lamp.LightEnergy = 1.8f; } Called = null; _useWas = true; }
    public void Hush(bool on) => Live = !on;
    public void DebugClear() { foreach (var h in Standing.ToList()) h.E.Health.Damage(1e6f, null); }
    public void Leave() { Out = true; Live = false; Prompt?.Invoke(""); }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta, t = Time.GetTicksMsec() * 0.001f;
        foreach (var c in Crystals) if (c.Hum > 0f) { c.Mat.EmissionEnergyMultiplier = 1.5f + 1.5f * Mathf.Abs(Mathf.Sin(t * 14f)); c.Lamp.LightEnergy = 3f; if ((c.Hum -= d) <= 0f) Burst(c); }
        KeepIn();
        if (_p == null || !IsInstanceValid(_p) || !Live || _p.CutsceneLock) return;
        if (!_hooked && _p.Caster is { } caster) { _hooked = true; caster.HearCasts(this, (pol, _, end, _, hit) => { if (hit) Cast(pol, end); }); }
        Seconds += d; bool use = DebugUse || Input.IsActionPressed(InputActions.Use), pressed = use && !_useWas; _useWas = use; DebugUse = false; Hands(pressed);
        foreach (var h in Hulks) if (Up(h.E)) HulkTick(h, d);
        if (_waiting != null && !Standing.Any()) { Called = _waiting; _waiting = null; }
    }
    /// <summary>Nobody leaves over the wall: a Binder can carry the player up and out, and a priest's own people are set down beside the door.</summary>
    void KeepIn()
    {
        bool Outside(Vector3 l) => l.Y < -1.5f || Flat(l) > Outer + 1.7f && Flat(l) < Outer + 40f || Flat(l) > Outer - 0.2f && l.Y > 3f; Vector3 Back(Vector3 l) => W(Round(Mathf.Atan2(l.X, l.Z), Outer - 2.4f) + Vector3.Up * 0.06f);
        if (_p != null && IsInstanceValid(_p) && Mathf.Abs(Me.Y) < 60f && Flat(Me) < Outer + 40f && Outside(Me)) { _p.TeleportTo(Back(Me), _p.Rotation.Y); _p.Velocity = Vector3.Zero; }
        foreach (var n in GetTree().GetNodesInGroup("enemy")) if (n is EnemyAI e && Up(e)) { var l = L(e); if (Mathf.Abs(l.Y) < 60f && Flat(l) < Outer + 40f && Outside(l)) { e.GlobalPosition = Back(l); } }
    }
    public void Cast(Polarity pol, Vector3 end) { if (!Live || pol != Polarity.Electrostatic) return; var l = ToLocal(end); if (Crystals.Where(c => !c.Spent).OrderBy(c => Flat(c.At - l)).FirstOrDefault() is { } c && Flat(c.At - l) < 2f) Strike(c); }
    void Hands(bool pressed)
    {
        string key = Remiris.UI.Keys.Bracket(InputActions.Use), prompt = ""; if (Flat(Me - StairAt) > 6f) _left = true;
        if (Doors.FirstOrDefault(x => x.Feeds && Flat(x.At - Me) < 3.4f) is { } door && _waiting == null) { prompt = $"{key} {string.Format(StoryDraft.CRingUseLine, StoryDraft.Priests.FirstOrDefault(p => p.Id == door.Priest).Name)}"; if (pressed) Cut(door); }
        else if (Crystals.FirstOrDefault(x => !x.Spent && x.Hum <= 0f && Flat(x.At - Me) < 1.9f) is { } c) { prompt = $"{key} {StoryDraft.CRingUseCrystal}"; if (pressed) Strike(c); }
        else if (Flat(Me - StairAt) < 2f && _left && _waiting == null) { int n = Feeding.Count(); prompt = $"{key} {(n == 0 ? StoryDraft.CRingLeave : string.Format(StoryDraft.CRingLeaveSome, n))}"; if (pressed) { Leave(); return; } }
        Prompt?.Invoke(prompt);
    }
}
