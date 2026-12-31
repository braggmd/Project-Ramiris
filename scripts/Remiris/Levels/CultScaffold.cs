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

/// <summary>12/31 [DRAFT - Claude, PROTOTYPE numbers]: the Cult's scaffold, the second hall behind the final gate (quest q_main_sc_5_04, encounter
/// enc_5_04). Pale seamless stone with black iron and timber built up against it, and a door at the top that nobody has got open.
///
/// The firm rules:
///   The levels   everybody minds their own: four thralls on the floor, a Warden on the first deck, two Skirlers and a Binder on the second. They
///                come when the player is on their level, or strikes them.
///   The decks    hang by the near edge from one lashing each. Cut it (by hand or with Draw) and that edge comes down a level: whoever stood on the deck is hurt and
///                slides to its foot, whoever stood under it is hurt worse, and the deck that hung there is a slope to walk up.
///   The door     opens for whoever stands at it with nobody at their heels. Nobody has to be killed.
/// How a clever player uses it: call the thralls in under the deck, and then bring the Warden down on them.
/// A pocket place (Story/CampaignScaffold.cs). Local axes: in at +z, the door at -z, up is up. Numbers: Constants Scaf*. Tests: tag scaffold.</summary>
public partial class CultScaffold : Node3D
{
    public sealed class Deck { public int No; public float Y, Near, FarZ, Low; public Vector3 Lash; public bool Down; public float Tilt; public AnimatableBody3D Body; public Node3D Ropes; public bool Holds(Vector3 l) => l.Z < Near + 0.2f && l.Z > FarZ - 0.2f; }
    public sealed class Foe { public EnemyAI E; public int Level; public bool Awake; }

    public const float Half = 10f, In = 16f, End = -22f, Step = 3.2f;   // Step: the height of a level
    public static readonly Vector3 StartAt = new(0f, 0f, 12f), DoorAt = new(0f, 2f * Step, -20.6f);
    const float LedgeA = -9f, LedgeB = -12f;

    public readonly List<Deck> Decks = new();
    public readonly List<Foe> Foes = new();
    public bool Live { get; private set; }
    public bool Won { get; private set; }
    public int Slid { get; private set; }
    public int Crushed { get; private set; }
    public float Seconds { get; private set; }
    public Func<string, Vector3, string, EnemyAI> SpawnFoe;
    public Action<string> Tell, Prompt;
    public bool DebugUse;

    PlayerController _p; bool _useWas, _hooked; float _open; Node3D _door; readonly HashSet<string> _told = new();

    public static CultScaffold Raise(Node parent, Vector3 at, PlayerController p) { var r = new CultScaffold { Name = "CultScaffold", _p = p }; parent.AddChild(r); r.GlobalPosition = at; r.Build(); return r; }
    public Vector3 W(Vector3 l) => ToGlobal(l);
    public Vector3 L(Node3D n) => ToLocal(n.GlobalPosition);
    Vector3 Me => L(_p);
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    static bool Up(EnemyAI e) => e != null && IsInstanceValid(e) && !e.Health.IsDead;
    public IEnumerable<Foe> Standing => Foes.Where(f => Up(f.E));
    void Once(string line) { if (_told.Add(line)) Tell?.Invoke(line); }
    /// <summary>0 the floor, 1 the first deck and the ledge behind it, 2 the second and the door.</summary>
    public int LevelOf(Vector3 l) => l.Y > Step * 1.6f ? 2 : l.Y > Step * 0.55f ? 1 : 0;

    // ------------------------------------------------------------------ building
    StaticBody3D Solid(string name, Vector3 size, Vector3 at, Material m, Vector3 rot = default)
    {
        var b = new StaticBody3D { Name = name, Position = at, RotationDegrees = rot }; AddChild(b);
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } }); b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = m } }); return b;
    }
    void Ramp(string name, Vector3 top, Vector3 low, float wide, Material m)
    {
        var run = low - top; var b = Solid(name, new(wide, 0.3f, run.Length() + 0.3f), Vector3.Zero, m); var z = run.Normalized(); var x = Vector3.Up.Cross(z).Normalized(); var y = z.Cross(x); b.Transform = new Transform3D(new Basis(x, y, z), (top + low) * 0.5f - y * 0.15f);
    }
    static MeshInstance3D Dress(Node3D on, Mesh mesh, Vector3 at, Material m, Vector3 rot = default) { var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Position = at, RotationDegrees = rot }; on.AddChild(n); return n; }
    static BoxMesh Cube(float x, float y, float z) => new() { Size = new(x, y, z) };
    static CylinderMesh Pole(float r, float h) => new() { TopRadius = r, BottomRadius = r, Height = h, RadialSegments = 8 };
    static StandardMaterial3D Plain(string c, float rough = 0.9f, float metal = 0f) => new() { AlbedoColor = new Color(c), Roughness = rough, Metallic = metal };
    static StandardMaterial3D Glow(string c, float power) => new() { AlbedoColor = new Color(c), EmissionEnabled = true, Emission = new Color(c), EmissionEnergyMultiplier = power };

    void Build()
    {
        var pale = BreakIn.Rough("#A8A49A", "#8C8880"); var pale2 = BreakIn.Rough("#98948C", "#7C7870"); var iron = Plain("#3A3A40", 0.6f, 0.25f); var wood = BreakIn.Rough("#5A4230", "#3E2D20"); var rope = Plain("#A08C60"); var sludge = new StandardMaterial3D { AlbedoColor = new Color("#2C3034"), Roughness = 0.25f, Metallic = 0f };
        float len = In - End, mid = (In + End) * 0.5f; Solid("Floor", new(Half * 2f + 2f, 1f, len + 2f), new(0f, -0.5f, mid), pale);
        foreach (float s in new[] { -1f, 1f }) Solid("Wall", new(1f, 15f, len + 2f), new(s * (Half + 0.5f), 7.5f, mid), pale2); Solid("Back", new(Half * 2f, 15f, 1f), new(0f, 7.5f, In + 0.5f), pale2); Solid("Front", new(Half * 2f, 15f, 1f), new(0f, 7.5f, End - 0.5f), pale2); Dress(this, Cube(Half * 2f + 2f, 1f, len + 2f), new(0f, 15.4f, mid), pale2);
        // the ledge behind the first deck, and the stair along it to the second level; the landing before the door
        Solid("Ledge", new(Half * 2f, Step, LedgeA - LedgeB), new(0f, Step * 0.5f, (LedgeA + LedgeB) * 0.5f), pale); Solid("Landing", new(Half * 2f, Step * 2f, 3f), new(0f, Step, End + 1.5f), pale); Solid("Stone", new(Half * 2f, Step, 7f), new(0f, Step * 0.5f, -15.5f), pale2);
        Ramp("Stair2", new(8.4f, Step * 2f, -11.2f), new(-4.6f, Step, -11.2f), 1.5f, wood); Solid("StairTop", new(1.8f, 0.3f, 2f), new(9.1f, Step * 2f - 0.15f, -11.6f), wood);
        Ramp("Stair1", new(-9f, Step, -9f), new(-9f, 0f, 0.6f), 1.8f, wood); foreach (float x in new[] { -8f }) Dress(this, Cube(0.08f, 0.08f, 9.4f), new(x, 2.6f, -3.9f), iron, new(19.6f, 0f, 0f));
        for (int i = 0; i < 2; i++)
        {
            var d = new Deck { No = i, Y = Step * (i + 1), Near = i == 0 ? -2f : LedgeB, FarZ = i == 0 ? LedgeA : -19f, Low = Step * i }; float depth = d.Near - d.FarZ, x0 = i == 0 ? -7.9f : -Half, x1 = Half, wide = x1 - x0, cx = (x0 + x1) * 0.5f; Decks.Add(d); d.Lash = i == 0 ? new(8.4f, 0f, -0.4f) : new(-8.6f, Step, -10.4f);
            AddChild(d.Body = new AnimatableBody3D { Name = "Deck", SyncToPhysics = false, Position = new(cx, d.Y, d.FarZ) }); d.Body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(wide, 0.24f, depth) }, Position = new(0f, -0.12f, depth * 0.5f) });
            for (float z = 0.35f; z < depth; z += 0.7f) Dress(d.Body, Cube(wide, 0.14f, 0.62f), new(0f, -0.07f, z), wood); foreach (float x in new[] { -wide * 0.5f + 0.2f, 0f, wide * 0.5f - 0.2f }) Dress(d.Body, Cube(0.16f, 0.2f, depth), new(x, -0.22f, depth * 0.5f), iron); for (float x = -wide * 0.5f + 0.3f; x < wide * 0.5f; x += 1.9f) Dress(d.Body, Pole(0.03f, 0.9f), new(x, 0.45f, depth - 0.05f), iron); Dress(d.Body, Cube(wide, 0.05f, 0.05f), new(0f, 0.9f, depth - 0.05f), iron);
            AddChild(d.Ropes = new Node3D { Name = "Ropes" }); foreach (float x in new[] { x0 + 0.5f, cx, x1 - 0.5f }) { Dress(d.Ropes, Pole(0.045f, 12.6f - d.Y), new(x, d.Y + (12.6f - d.Y) * 0.5f, d.Near - 0.1f), rope); }
            Dress(this, Cube(Half * 2f, 0.24f, 0.24f), new(0f, 12.7f, d.Near - 0.1f), iron); Dress(this, Pole(0.12f, 1.2f), d.Lash + Vector3.Up * 0.6f, iron); Dress(d.Ropes, new TorusMesh { InnerRadius = 0.12f, OuterRadius = 0.24f, Rings = 14, RingSegments = 6 }, d.Lash + Vector3.Up * 0.95f, rope); var top = new Vector3(Mathf.Sign(d.Lash.X) * 9.6f, 12.5f, d.Near); var v = top - (d.Lash + Vector3.Up); var line = Dress(d.Ropes, Cube(0.06f, 0.06f, v.Length()), d.Lash + Vector3.Up + v * 0.5f, rope); line.LookAtFromPosition(d.Ropes.ToGlobal(d.Lash + Vector3.Up + v * 0.5f), d.Ropes.ToGlobal(top), Vector3.Right);
        }
        foreach (float s in new[] { -1f, 1f }) foreach (float z in new[] { -2.2f, -8.6f, -12.4f, -18.6f }) Dress(this, Pole(0.1f, 12.6f), new(s * 9.8f, 6.3f, z), iron);
        // the door, with the marks of everything they have tried on it
        Dress(this, Cube(5f, 6.4f, 0.3f), new(0f, Step * 2f + 3.2f, End + 0.12f), pale); _door = Dress(this, Cube(2.6f, 4.2f, 0.2f), new(0f, Step * 2f + 2.1f, End + 0.3f), Glow("#9AA6B8", 0.25f)); foreach (float s in new[] { -1f, 1f }) Dress(this, Cube(0.35f, 4.6f, 0.5f), new(s * 1.5f, Step * 2f + 2.3f, End + 0.3f), pale2); var rng = new RandomNumberGenerator { Seed = 504 };
        for (int i = 0; i < 14; i++) Dress(this, Cube(0.05f, rng.RandfRange(0.3f, 0.9f), 0.03f), new(rng.RandfRange(-1.1f, 1.1f), Step * 2f + rng.RandfRange(0.6f, 3.4f), End + 0.42f), iron, new(0f, 0f, rng.RandfRange(-50f, 50f)));
        // sludge that ran down from it, vats, tools worn to the handle
        for (int i = 0; i < 11; i++) Dress(this, new CylinderMesh { TopRadius = rng.RandfRange(0.5f, 1.7f), BottomRadius = 1.4f, Height = 0.03f, RadialSegments = 14 }, new(rng.RandfRange(-8f, 8f), 0.015f, rng.RandfRange(-1f, 11f)), sludge); foreach (var at in new[] { new Vector3(7.6f, 0f, 5f), new(-7.4f, 0f, 7.4f), new(8.2f, 0f, 8.6f) }) { Solid("Vat", new(1.5f, 1.2f, 1.5f), at + Vector3.Up * 0.6f, iron); Dress(this, new CylinderMesh { TopRadius = 0.62f, BottomRadius = 0.62f, Height = 0.05f, RadialSegments = 14 }, at + Vector3.Up * 1.22f, sludge); }
        for (int i = 0; i < 5; i++) Dress(this, Pole(0.035f, 1.1f), new(-3f + i * 0.35f, Step + 0.5f, LedgeB + 0.35f), wood, new(12f, 0f, i * 4f - 8f));
        for (int i = 0; i < 30; i++) Dress(this, Cube(0.5f + i % 4 * 0.12f, 0.035f, 0.02f), new(-9.4f + 0.4f + i % 3 * 0.9f, Step + 0.5f + i / 3 * 0.16f, LedgeB + 0.06f), iron);   // names, one under another
        foreach (var (at, c, e, r) in new[] { (new Vector3(0f, 12f, 8f), "#D8DEEA", 0.95f, 30f), (new(0f, 12.6f, -12f), "#E6EAF2", 0.75f, 26f), (new(0f, Step * 2f + 2.4f, End + 2.4f), "#DDE6F2", 0.7f, 9f) }) AddChild(new OmniLight3D { Position = at, LightColor = new Color(c), LightEnergy = e, OmniRange = r, OmniAttenuation = 0.6f, ShadowEnabled = r > 27f });
        foreach (var at in new[] { new Vector3(-6f, 0f, 2.4f), new(2.5f, 0f, -6.6f), new(5f, Step, -9.6f), new(-6f, Step * 2f, -13f) }) { Dress(this, Pole(0.05f, 1.7f), at + Vector3.Up * 0.85f, iron); Dress(this, new SphereMesh { Radius = 0.15f, Height = 0.3f }, at + Vector3.Up * 1.8f, Glow("#B65A4A", 2f)); AddChild(new OmniLight3D { Position = at + Vector3.Up * 2f, LightColor = new Color("#E08A70"), LightEnergy = 1.1f, OmniRange = 7f }); }
    }

    // ------------------------------------------------------------------ the fight
    /// <param name="cleared">Levels already won before a defeat.</param>
    public void Begin(int cleared = 0)
    {
        if (cleared < 1) foreach (var at in new[] { new Vector3(-3f, 0f, 3f), new(3f, 0f, 2f), new(-1f, 0f, -4.6f), new(4.4f, 0f, -5f) }) Add("thrall", at, 0);
        if (cleared < 2) { var w = Add("thrall_warden", new(2f, Step, -5.4f), 1); if (EnemyWard.Enabled && EnemyWard.Answerable(Polarity.Gravitational, Labyrinths.Holds) is Polarity ward) EnemyWard.Attach(w.E, ward, 2); w.E.Health.Rescale(w.E.Health.MaxHealth * Constants.ScafWarden); }
        Add("skirler", new(-4f, Step * 2f, -15f), 2); Add("skirler", new(4f, Step * 2f, -16f), 2); Add("binder", new(0f, Step * 2f, -17f), 2);
        Live = true; Tell?.Invoke(StoryDraft.ScafBegin);
    }
    public int Cleared => Standing.Any(f => f.Level == 0) ? 0 : Standing.Any(f => f.Level == 1) ? 1 : 2;
    Foe Add(string def, Vector3 at, int level)
    {
        var e = SpawnFoe != null ? SpawnFoe(def, W(at + Vector3.Up * 0.08f), "scaffold") : EnemyAI.Spawn(this, def, W(at + Vector3.Up * 0.08f), Mathf.Pi, null, "scaffold"); var f = new Foe { E = e, Level = level }; Foes.Add(f); Sleep(f);
        e.SetYawForTest(Mathf.Pi); e.BlowScale = Constants.ScafBlow; e.Health.OnDamaged += (a, _) => { if (a > 0f) Wake(f); }; return f;
    }
    static void Sleep(Foe f) { f.Awake = false; var e = f.E; e.DropErrand(); if (e.State != AiState.Idle) e.Enter(AiState.Idle); e.Sense.Reset(); e.Blind = true; e.Freeze_(true); e.SteerAdd = Vector3.Zero; }
    void Wake(Foe f) { if (f.Awake || !Up(f.E)) return; f.Awake = true; var e = f.E; e.SteerAdd = Vector3.Zero; e.Freeze_(false); e.Blind = false; e.Target = _p; e.Sense.Awareness = 1f; e.Sense.LastKnown = _p.GlobalPosition; e.Sense.HasLastKnown = true; e.Sense.SinceSeen = 0f; if (e.State is AiState.Idle or AiState.Patrol or AiState.Search or AiState.GiveUp) e.Enter(AiState.Chase); }
    void FoeTick(Foe f)
    {
        var at = L(f.E); int mine = LevelOf(Me); if (at.Y < -3f) { f.E.GlobalPosition = W(new(0f, 0.1f, 3f)); f.E.LinearVelocity = Vector3.Zero; f.Level = 0; return; }
        f.Level = LevelOf(at); if (!f.Awake) { if (mine == f.Level && (f.Level > 0 || Flat(Me - at) < Constants.ScafSee)) Wake(f); return; }
        if (mine == f.Level || f.E.State is AiState.Stunned or AiState.Staggered) return;
        // a level away: it stops at the edge under or over the player and waits, where a deck can find it
        float z = mine > f.Level ? f.Level == 0 ? -5f : -10.6f : f.Level == 1 ? -3f : -13f; var to = new Vector3(Mathf.Clamp(Me.X, f.Level == 0 ? -6f : -7f, 8f), at.Y, z); var e = f.E; if (e.State is AiState.Windup or AiState.Strike) return;
        if (f.Level == 1 && Decks[0].Down || f.Level == 2 && Decks[1].Down || f.Level == 0 && Decks[0].Down) return;   // there is a slope: it comes by itself
        e.RunTo(W(to));
    }

    // ------------------------------------------------------------------ the decks
    public bool Drop(Deck d)
    {
        if (d.Down || !Live) return false;
        d.Down = true; d.Ropes.Visible = false; Remiris.Audio.AudioHooks.Play("rock_impact", W(d.Lash)); int n = 0;
        foreach (var f in Standing.ToList())
        {
            var at = L(f.E); if (!d.Holds(at)) continue;
            bool on = at.Y > d.Y - 0.6f && at.Y < d.Y + 2f, under = at.Y < d.Y - 0.6f && at.Y > d.Low - 0.5f; if (!on && !under || under && d.No == 1) continue;   // (stone under the second deck)
            n++; float share = f.E.Def.Id == "thrall_warden" ? on ? Constants.ScafFallLead : Constants.ScafCrushLead : on ? Constants.ScafFall : Constants.ScafCrush;
            if (on) { Slid++; f.E.GlobalPosition = W(new(at.X, d.Low + 0.1f, d.Near + 1.6f + n % 2 * 0.9f)); } else { Crushed++; f.E.GlobalPosition = W(new(at.X, d.Low + 0.1f, d.Near + 1f + n % 2 * 0.7f)); }
            f.E.LinearVelocity = Vector3.Zero; f.E.Health.Damage(f.E.Health.MaxHealth * share, null); if (Up(f.E)) { Wake(f); f.E.StunFor(Constants.ScafDaze); }
        }
        var me = Me; if (d.Holds(me)) { bool on = me.Y > d.Y - 0.6f && me.Y < d.Y + 2f, under = d.No == 0 && me.Y < d.Y - 0.6f; if (on || under) { _p.TakeHit(on ? Constants.ScafSelfOn : Constants.ScafSelfUnder, Vector3.Up * 2f, this); _p.TeleportTo(W(new(me.X, d.Low + 0.1f, d.Near + 1.8f)), _p.Rotation.Y); } }
        Tell?.Invoke(n > 0 ? StoryDraft.ScafFell : StoryDraft.ScafFellEmpty); return true;
    }
    public void Cast(Polarity pol, Vector3 end) { if (!Live || pol != Polarity.Gravitational) return; var l = ToLocal(end); if (Decks.FirstOrDefault(d => !d.Down && (l.DistanceTo(d.Lash + Vector3.Up * 0.6f) < 2f || Mathf.Abs(l.Z - d.Near) < 0.7f && l.Y > d.Y - 0.7f)) is { } d) Drop(d); }
    public bool DoorFree => !Standing.Any(f => f.Awake && L(f.E).DistanceTo(DoorAt) < Constants.ScafHeels);
    public void DebugClear() { foreach (var f in Standing.ToList()) f.E.Health.Damage(1e6f, null); }
    public void DebugDoor() { _open = Mathf.Max(_open, 1f); }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        foreach (var k in Decks) if (k.Down && k.Tilt < 1f) { k.Tilt = Mathf.Min(1f, k.Tilt + d * 3.2f); float depth = k.Near - k.FarZ; k.Body.Rotation = new(Mathf.Asin(Mathf.Clamp(Step / depth, 0f, 0.9f)) * k.Tilt * k.Tilt, 0f, 0f); }
        if (_p != null && IsInstanceValid(_p) && Me.Y is < -2f and > -60f && Mathf.Abs(Me.X) < 60f && Mathf.Abs(Me.Z) < 60f) { _p.TeleportTo(W(StartAt + Vector3.Up * 0.06f), 0f); _p.Velocity = Vector3.Zero; }   // carried out over the wall
        if (_p == null || !IsInstanceValid(_p) || !Live || _p.CutsceneLock) return;
        if (!_hooked && _p.Caster is { } caster) { _hooked = true; caster.HearCasts(this, (pol, _, end, _, hit) => { if (hit) Cast(pol, end); }); }
        Seconds += d; bool use = DebugUse || Input.IsActionPressed(InputActions.Use), pressed = use && !_useWas; _useWas = use; DebugUse = false; Hands(pressed);
        foreach (var f in Foes) if (Up(f.E)) FoeTick(f);
        if (Flat(Me - new Vector3(-8.2f, 0f, LedgeB)) < 3f && LevelOf(Me) == 1) Once(StoryDraft.ScafNames);
        if (_open > 0f) { _open += d; _door.Position = _door.Position with { Y = Step * 2f + 2.1f + Mathf.Min(1f, _open / 1.4f) * 4f }; if (_open > 1.6f) { Won = true; Live = false; Prompt?.Invoke(""); } }
    }
    void Hands(bool pressed)
    {
        string key = Remiris.UI.Keys.Bracket(InputActions.Use), prompt = ""; if (_open > 0f) { Prompt?.Invoke(""); return; }
        if (Decks.FirstOrDefault(d => !d.Down && Me.DistanceTo(d.Lash) < 1.9f) is { } k) { prompt = $"{key} {StoryDraft.ScafCut}"; if (pressed) Drop(k); }
        else if (Me.DistanceTo(DoorAt) < 2.2f) { prompt = DoorFree ? $"{key} {StoryDraft.ScafOpen}" : StoryDraft.ScafHeels; if (pressed && DoorFree) { _open = 0.01f; Tell?.Invoke(StoryDraft.ScafDoor); Remiris.Audio.AudioHooks.Play("hulk_scrape", W(DoorAt)); } }
        Prompt?.Invoke(prompt);
    }
}
