using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>12/31 [DRAFT - Claude, PROTOTYPE numbers]: the first bell of the count (quest q_main_sc_4_01, encounter enc_4_01), in the Old Castle's yard,
/// where the Veiled Flame stand in the open for the first time. Three ways in (the gate, the breach, the cistern stair) and two standards.
///
/// The firm rules:
///   The standards  three knights stand where a standard is planted. Planted in a way in, it is shut to hunters, and the knights cut them down there.
///                  Anywhere else they strike whatever comes within reach. They go where it goes, and only one can be carried.
///                  Hunters who can't get in anywhere go round, once, to a way that is open. Three ways and two standards: the player is the third.
///   The fires      two burn at every way in. They sink and go green before something comes through that one.
///   The way back   hunters who are in and find the way they came by shut behind them stop and look for it.
///   The Warden     comes last, and by a way that nobody holds. If the ways are held behind him it is all one to him. He walks to whichever standard
///                  he can reach when the player keeps out of his sight, and throws it down.
/// How a clever player uses it: two standards leave one way open, so the player picks where the Warden comes.
///
/// A pocket place (Story/CampaignCastleYard.cs). Local axes: the keep's steps at +z, the gate at -z, the breach at -x, the cistern stair at +x.
/// Numbers: Constants Yard*. Tests: tag castleyard.</summary>
public partial class CastleYard : Node3D
{
    public sealed class Way { public string Name; public Vector3 At, Out; public float Warn; public readonly List<OmniLight3D> Fires = new(); public readonly List<MeshInstance3D> Flames = new(); public Vector3 In => At - Out * 2.4f; }
    public sealed class Knight { public Node3D Node; public HumanRig Rig; public Standard Of; public int Slot; public float Swing, Rest; }
    public sealed class Standard { public Node3D Node; public Vector3 At; public bool Carried, Fallen; public float Down; public Way Holds; public int No; }
    public sealed class Foe { public EnemyAI E; public Way By; public bool In, Cut, Boss, Round; public float T; }

    public const float Half = 13f, Deep = 8f, Gap = 2.6f, Tall = 6f;
    public static readonly Vector3 StartAt = new(0f, 0f, 6f), ValeAt = new(2.6f, 0.6f, 11.2f);
    static readonly int[][] Rushes = { new[] { 3, 0, 0 }, new[] { 0, 2, 2 }, new[] { 2, 1, 2 } };   // hunters by way: the gate, the breach, the cistern

    public readonly List<Way> Ways = new();
    public readonly List<Standard> Standards = new();
    public readonly List<Knight> Knights = new();
    public readonly List<Foe> Foes = new();
    public Foe Boss => Foes.FirstOrDefault(f => f.Boss);
    public bool Live { get; private set; }
    public bool Won { get; private set; }
    public int Rush { get; private set; }
    public int GotIn { get; private set; }
    public int AtTheWall { get; private set; }
    public int CutOff { get; private set; }
    public int Thrown { get; private set; }
    public float Seconds { get; private set; }
    public Standard Carried => Standards.FirstOrDefault(s => s.Carried);
    public Func<string, Vector3, string, EnemyAI> SpawnFoe;
    public Action<string> Tell, Prompt;
    public bool DebugUse;

    PlayerController _p; bool _useWas, _coming, _hard; float _rest; readonly HashSet<string> _told = new();

    public static CastleYard Raise(Node parent, Vector3 at, PlayerController p)
    {
        var r = new CastleYard { Name = "CastleYard", _p = p }; parent.AddChild(r); r.GlobalPosition = at; r.Build(); return r;
    }
    public Vector3 W(Vector3 l) => ToGlobal(l);
    public Vector3 L(Node3D n) => ToLocal(n.GlobalPosition);
    Vector3 Me => L(_p);
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    static bool Up(EnemyAI e) => e != null && IsInstanceValid(e) && !e.Health.IsDead;
    public IEnumerable<Foe> Standing => Foes.Where(f => Up(f.E));
    void Once(string line) { if (_told.Add(line)) Tell?.Invoke(line); }
    /// <summary>A standard stands in it with its knights in place.</summary>
    public bool Held(Way w) => Standards.Any(s => s.Holds == w && !s.Carried && !s.Fallen && Knights.Count(k => k.Of == s && Flat(k.Node.Position - Slot(k)) < 1.2f) >= 2);

    // ------------------------------------------------------------------ building
    StaticBody3D Solid(string name, Vector3 size, Vector3 at, Material m, Vector3 rot = default)
    {
        var b = new StaticBody3D { Name = name, Position = at, RotationDegrees = rot }; AddChild(b);
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } }); b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = m } }); return b;
    }
    static MeshInstance3D Dress(Node3D on, Mesh mesh, Vector3 at, Material m, Vector3 rot = default) { var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Position = at, RotationDegrees = rot }; on.AddChild(n); return n; }
    static BoxMesh Cube(float x, float y, float z) => new() { Size = new(x, y, z) };
    static StandardMaterial3D Plain(string c, float rough = 0.9f, float metal = 0f) => new() { AlbedoColor = new Color(c), Roughness = rough, Metallic = metal };
    static StandardMaterial3D Glow(string c, float power) => new() { AlbedoColor = new Color(c), EmissionEnabled = true, Emission = new Color(c), EmissionEnergyMultiplier = power };

    void Build()
    {
        var ground = BreakIn.Rough("#7C776C", "#605C52"); var stone = BreakIn.Rough("#8C8980", "#69665F"); var dark = BreakIn.Rough("#5A5852", "#423F3A"); var moss = BreakIn.Rough("#5E6A4E", "#465039"); var wood = BreakIn.Rough("#6A4A2E", "#4A3320"); var iron = Plain("#3A3A3E", 0.5f, 0.6f);
        float reach = Half + Deep; Solid("Ground", new(reach * 2f, 1f, reach * 2f), new(0f, -0.5f, 0f), ground);
        foreach (var (name, o) in new[] { ("the gate", Vector3.Forward), ("the breach", Vector3.Left), ("the cistern stair", Vector3.Right) })
        {
            var w = new Way { Name = name, At = o * Half, Out = o }; Ways.Add(w); var side = o.Cross(Vector3.Up); float len = Half - Gap; bool gate = o == Vector3.Forward, breach = o == Vector3.Left;
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 Sz(float along, float h, float thick) => Mathf.Abs(side.X) > 0.5f ? new(along, h, thick) : new(thick, h, along);
                Solid("Wall", Sz(len, Tall, 1.4f), w.At + side * s * (Gap + len * 0.5f) + o * 0.7f + Vector3.Up * Tall * 0.5f, stone);
                for (int i = 0; i < 5; i++) Dress(this, new BoxMesh { Size = Sz(1.1f, 0.9f, 1.4f) }, w.At + side * s * (Gap + 1f + i * 2.1f) + o * 0.7f + Vector3.Up * (Tall + 0.45f), stone);
                Solid("Passage", Mathf.Abs(side.X) > 0.5f ? new(1f, Tall, Deep) : new(Deep, Tall, 1f), w.At + side * s * (Gap + 0.5f) + o * (Deep * 0.5f + 1.4f) + Vector3.Up * Tall * 0.5f, dark);
                // a fire at each side of the way in
                var at = w.At + side * s * (Gap + 0.9f) - o * 0.9f; Solid("Brazier", new(0.7f, 1f, 0.7f), at + Vector3.Up * 0.5f, iron); var f = Dress(this, new PrismMesh { Size = new(0.55f, 0.9f, 0.4f) }, at + Vector3.Up * 1.4f, Glow("#FF9A3A", 0.9f)); w.Flames.Add(f);
                var lamp = new OmniLight3D { Position = at + Vector3.Up * 1.9f, LightColor = new Color("#FFB45A"), LightEnergy = 1.6f, OmniRange = 7f }; AddChild(lamp); w.Fires.Add(lamp);
            }
            var end = w.At + o * (Deep + 1.4f) + Vector3.Up * Tall * 0.5f; Solid("PassageEnd", Mathf.Abs(side.X) > 0.5f ? new(Gap * 2f + 2f, Tall, 1f) : new(1f, Tall, Gap * 2f + 2f), end, Plain("#0C0D0F"));
            if (gate) { Dress(this, Cube(Gap * 2f + 1.6f, 1.8f, 1.8f), w.At + o * 0.7f + Vector3.Up * (Tall - 0.6f), dark); for (int i = -2; i <= 2; i++) Dress(this, Cube(0.14f, 1.1f, 0.14f), w.At + o * 0.4f + new Vector3(i * 1f, Tall - 2f, 0f), iron); }
            else if (breach) for (int i = 0; i < 9; i++) Dress(this, Cube(0.7f + i % 3 * 0.4f, 0.4f + i % 2 * 0.4f, 0.8f), w.At + o * (0.6f + i % 4 * 0.9f) + side * ((i % 2 == 0 ? -1f : 1f) * (Gap - 0.3f)) + Vector3.Up * 0.2f, stone, new(i * 13f, i * 41f, i * 9f));
            else { Dress(this, Cube(1.2f, 1.4f, Gap * 2f + 1.6f), w.At + o * 0.7f + Vector3.Up * (Tall - 1.2f), dark); for (int i = 0; i < 4; i++) Dress(this, Cube(0.7f, 0.06f, Gap * 2f), w.At + o * (1f + i * 0.9f) + Vector3.Up * 0.03f, dark); Dress(this, Cube(3f, 0.05f, 2.4f), w.At + o * 3f + Vector3.Up * 0.04f, Plain("#1E2A2C", 0.08f)); }
        }
        // the keep behind: steps, the map table, ivy, old arrow slits
        Solid("Keep", new(Half * 2f + 2f, 11f, 2f), new(0f, 5.5f, Half + 1f), stone); Solid("Steps", new(9f, 0.6f, 3.4f), new(1.4f, 0.3f, Half - 1.7f), dark); Solid("Step", new(10f, 0.3f, 1f), new(1.4f, 0.15f, Half - 3.9f), dark); Solid("Table", new(2.2f, 0.9f, 1.1f), new(-0.4f, 1.05f, Half - 1.6f), wood); Dress(this, Cube(1.7f, 0.03f, 0.8f), new(-0.4f, 1.52f, Half - 1.6f), Plain("#C8B88E"));
        for (int i = 0; i < 6; i++) { Dress(this, Cube(0.35f, 1.6f, 0.2f), new(-10f + i * 4f, 6.4f, Half - 0.02f), Plain("#101114")); Dress(this, Cube(1.4f + i % 3 * 0.6f, 2.4f + i % 2 * 2f, 0.12f), new(-11f + i * 4.3f, 1.4f + i % 2, Half - 0.05f), moss); }
        foreach (float s in new[] { -1f, 1f }) { Solid("Tower", new(4f, 13f, 4f), new(s * (Half + 1.4f), 6.5f, -Half - 1.4f), dark); Dress(this, new CylinderMesh { TopRadius = 0f, BottomRadius = 3.4f, Height = 3.6f, RadialSegments = 8 }, new(s * (Half + 1.4f), 14.8f, -Half - 1.4f), BreakIn.Rough("#4A4448", "#36313A")); }
        // the grass between the stones, a dead fountain
        var rng = new RandomNumberGenerator { Seed = 401 }; for (int i = 0; i < 26; i++) Dress(this, Cube(rng.RandfRange(0.5f, 1.8f), 0.03f, rng.RandfRange(0.4f, 1.4f)), new(rng.RandfRange(-12f, 12f), 0.01f, rng.RandfRange(-12f, 9f)), i % 3 == 0 ? moss : dark, new(0f, rng.RandfRange(0f, 90f), 0f));
        AddChild(new OmniLight3D { Name = "Morning", Position = new(-10f, 19f, 6f), LightColor = new Color("#D8DCE4"), LightEnergy = 2.5f, OmniRange = 52f, OmniAttenuation = 0.5f, ShadowEnabled = true }); AddChild(new OmniLight3D { Position = new(10f, 15f, -8f), LightColor = new Color("#C6B8B4"), LightEnergy = 1.1f, OmniRange = 40f, OmniAttenuation = 0.6f });
        Person("Dame Ysra Vale", ValeAt, Vector3.Forward, HumanRig.FlameLook("vale", 2), 1.78f);
        for (int i = 0; i < 2; i++)
        {
            var s = new Standard { No = i, At = new(i == 0 ? -2.6f : 2.6f, 0f, 3f) }; AddChild(s.Node = new Node3D { Name = "Standard", Position = s.At }); Standards.Add(s);
            Dress(s.Node, new CylinderMesh { TopRadius = 0.035f, BottomRadius = 0.05f, Height = 3.4f, RadialSegments = 8 }, new(0f, 1.7f, 0f), wood); Dress(s.Node, Cube(0.9f, 1.3f, 0.04f), new(0.48f, 2.55f, 0f), Plain("#8E8C94", 0.4f, 0.5f)); Dress(s.Node, new PrismMesh { Size = new(0.4f, 0.65f, 0.06f) }, new(0.48f, 2.6f, 0f), Glow("#4FD0C0", 1.8f)); Dress(s.Node, Cube(0.9f, 0.05f, 0.05f), new(0.45f, 3.22f, 0f), iron);
            s.Node.AddChild(new OmniLight3D { Position = new(0.4f, 2.6f, 0.4f), LightColor = new Color("#6FE0D0"), LightEnergy = 1.1f, OmniRange = 6f });
            for (int k = 0; k < Constants.YardKnights; k++)
            {
                var n = Person("Veiled knight", s.At + new Vector3((k - 1) * 1.1f, 0f, 1.3f), Vector3.Forward, HumanRig.FlameLook(new[] { "bulwark", "scout", "bulwark" }[k % 3], 2, k == 1), 1.74f + k % 3 * 0.05f);
                Knights.Add(new Knight { Node = n, Rig = n.GetChildren().OfType<HumanRig>().FirstOrDefault(), Of = s, Slot = k });
            }
        }
    }
    Node3D Person(string who, Vector3 at, Vector3 face, HumanRig.Look look, float tall)
    {
        var n = new Node3D { Name = who.Replace(" ", "") + "Body", Position = at, Rotation = new(0f, Mathf.Atan2(-face.X, -face.Z), 0f) }; n.SetMeta("who", who); AddChild(n); HumanRig.MakeNpc(n, tall, look); return n;
    }

    // ------------------------------------------------------------------ the beginning
    /// <param name="hard">The player asked for the worst street: one hunter more in every rush.</param>
    /// <param name="from">The rush to begin at (after a defeat).</param>
    public void Begin(bool hard, int from = 0) { _hard = hard; Rush = from; _rest = Constants.YardFirst; Live = true; Tell?.Invoke(StoryDraft.YardBegin); }
    EnemyAI Spawn(string def, Vector3 at) => SpawnFoe != null ? SpawnFoe(def, W(at + Vector3.Up * 0.05f), "castleyard") : EnemyAI.Spawn(this, def, W(at + Vector3.Up * 0.05f), 0f, null, "castleyard");
    void Wake(EnemyAI e) { e.SteerAdd = Vector3.Zero; e.Freeze_(false); e.Blind = false; e.Target = _p; e.Sense.Awareness = 1f; e.Sense.LastKnown = _p.GlobalPosition; e.Sense.HasLastKnown = true; e.Sense.SinceSeen = 0f; if (e.State is AiState.Idle or AiState.Patrol or AiState.Search or AiState.GiveUp) e.Enter(AiState.Chase); }
    int[] Coming => Rushes[Mathf.Min(Rush, Rushes.Length - 1)];
    public bool Last => Rush >= Rushes.Length - 1;
    /// <summary>The way the Warden will take: one that nobody holds.</summary>
    public Way Open => Ways.OrderBy(w => Held(w) || Standards.Any(s => s.Holds == w && !s.Carried && !s.Fallen)).ThenBy(w => Ways.IndexOf(w)).First();
    Way _bossWay;

    void Warn()
    {
        _coming = true; _rest = Constants.YardWarn; for (int i = 0; i < 3; i++) if (Coming[i] > 0) Ways[i].Warn = Constants.YardWarn;
        Remiris.Audio.AudioHooks.Play("bell_toll", W(Vector3.Zero)); Tell?.Invoke(Rush == 0 ? StoryDraft.YardFirst : Last ? StoryDraft.YardLast : StoryDraft.YardNext);
    }
    void Come()
    {
        _coming = false;
        for (int i = 0; i < 3; i++) for (int k = 0; k < (Coming[i] > 0 ? Coming[i] + (_hard && i == Array.FindIndex(Coming, c => c > 0) ? 1 : 0) : 0); k++) Add("thrall_pack", Ways[i], k, false);
        Rush++; _rest = Constants.YardRest; if (Rush >= Rushes.Length) { _bossWay = null; _rest = Constants.YardBossAfter; }
    }
    Foe Add(string def, Way w, int k, bool boss)
    {
        var side = w.Out.Cross(Vector3.Up); var e = Spawn(def, w.At + w.Out * (Deep - 1.4f - k / 3 * 1.4f) + side * ((k % 3 - 1) * 1.5f)); var f = new Foe { E = e, By = w, Boss = boss }; Foes.Add(f);
        e.DropErrand(); e.Sense.Reset(); e.Blind = true; e.Freeze_(true); e.BlowScale = Constants.YardBlow; e.Health.OnDamaged += (a, src) => { if (a > 0f && src is PlayerController && !f.In) Through(f); };
        if (boss) { e.SetMeta("boss", "true"); e.Health.Rescale(e.Health.MaxHealth * Constants.YardWarden); }
        return f;
    }
    void Through(Foe f) { if (f.In) return; f.In = true; if (!f.Boss) GotIn++; Wake(f.E); }

    // ------------------------------------------------------------------ the standards
    Vector3 Slot(Knight k)
    {
        var s = k.Of; if (s.Fallen) return s.At + new Vector3((k.Slot - 1) * 1.4f, 0f, 1.6f);
        if (s.Carried) { var b = GlobalBasis.Inverse() * _p.GlobalBasis; return (Me + b * new Vector3((k.Slot - 1) * 1.3f, 0f, 1.9f)) with { Y = 0f }; }
        if (s.Holds is { } w) return w.At + w.Out.Cross(Vector3.Up) * ((k.Slot - 1) * 1.55f) - w.Out * 0.1f;
        float a = k.Slot * Mathf.Tau / Constants.YardKnights; return s.At + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 1.3f;
    }
    public bool Take(Standard s) { if (Carried != null || s.Carried) return false; s.Carried = true; s.Fallen = false; s.Holds = null; return true; }
    public bool Plant()
    {
        if (Carried is not { } s) return false;
        s.Carried = false; s.At = Me with { Y = 0f }; s.Holds = Ways.Where(w => Flat(s.At - w.At) < Constants.YardNear && !Standards.Any(o => o != s && o.Holds == w)).OrderBy(w => Flat(s.At - w.At)).FirstOrDefault();
        if (s.Holds is { } way) { s.At = way.At - way.Out * 1.3f + way.Out.Cross(Vector3.Up) * 0.6f; Once(StoryDraft.YardHeld); }
        Remiris.Audio.AudioHooks.Play("rock_impact", W(s.At)); return true;
    }
    /// <summary>The Warden throws it down. Its knights are slow to get up.</summary>
    public void Throw(Standard s) { if (s.Fallen || s.Carried) return; s.Fallen = true; s.Holds = null; s.Down = Constants.YardDown; Thrown++; Remiris.Audio.AudioHooks.Play("rock_impact", W(s.At)); Tell?.Invoke(StoryDraft.YardThrown); }

    void KnightTick(Knight k, float d)
    {
        k.Rest -= d; if (k.Swing > 0f) { k.Swing += d / 0.7f; if (k.Swing >= 1f) k.Swing = 0f; } if (k.Rig != null) k.Rig.NpcSwing = k.Swing;
        if (k.Of.Down > 0f) { k.Node.Rotation = k.Node.Rotation with { X = -1.3f }; k.Node.Position = k.Node.Position with { Y = 0.15f }; return; }
        k.Node.Rotation = k.Node.Rotation with { X = 0f }; var at = k.Node.Position with { Y = 0f }; var to = Slot(k); var go = (to - at) with { Y = 0f };
        if (go.Length() > 0.12f) { at += go.Normalized() * Mathf.Min(go.Length(), d * Constants.YardPace); k.Node.Position = at; }
        var near = Standing.Where(f => Flat(L(f.E) - at) < Constants.YardArm).OrderBy(f => Flat(L(f.E) - at)).FirstOrDefault();
        var face = near != null ? L(near.E) - at : go.Length() > 0.4f ? go : k.Of.Holds is { } w ? w.Out : Vector3.Forward; k.Node.Rotation = new(0f, Mathf.LerpAngle(k.Node.Rotation.Y, Mathf.Atan2(-face.X, -face.Z), Mathf.Min(1f, d * 9f)), 0f);
        if (near == null || k.Of.Carried || k.Rest > 0f || go.Length() > 1f) return;
        k.Rest = Constants.YardSwing + k.Slot * 0.17f; k.Swing = 0.01f; near.E.Health.Damage(Constants.YardCut, k.Node); Remiris.Audio.AudioHooks.Play("hit_light", W(at)); if (!Up(near.E) && !near.In) AtTheWall++;
    }

    // ------------------------------------------------------------------ the foes
    public int WentRound { get; private set; }
    /// <summary>Back out, along the wall outside, and in by another way. Its fires tell of it.</summary>
    void Go(Foe f, Way to)
    {
        f.Round = true; f.T = 0f; f.By = to; WentRound++; to.Warn = Mathf.Max(to.Warn, 3f); var side = to.Out.Cross(Vector3.Up); f.E.SteerAdd = Vector3.Zero; Once(StoryDraft.YardRound);
        f.E.GlobalPosition = W(to.At + to.Out * (Deep - 0.8f) + side * ((WentRound % 3 - 1) * 1.5f) + Vector3.Up * 0.05f);
    }
    void FoeTick(Foe f, float d)
    {
        var e = f.E; var at = L(e); var w = f.By; float past = (w.At - at).Dot(w.Out);   // > 0: inside the yard
        if (!f.In)
        {
            if (e.State != AiState.Idle) e.Enter(AiState.Idle); e.Sense.Reset(); e.SetYawForTest(Mathf.Atan2(w.Out.X, w.Out.Z));
            bool shut = !f.Boss && Held(w); if (shut && past > -1.3f) { e.SteerAdd = Vector3.Zero; if (past > -1.05f) e.SteerAdd = GlobalBasis * w.Out * 3f; Once(StoryDraft.YardShut); if ((f.T += d) > Constants.YardTry && !f.Round && Ways.Where(o => !Held(o)).OrderBy(o => Flat(o.At - at)).FirstOrDefault() is { } o2) Go(f, o2); return; }
            if (past > 1.2f) { Through(f); return; }
            if (f.Boss && Held(w)) { f.T += d; if (past > -1.5f) { e.SteerAdd = Vector3.Zero; if (f.T > Constants.YardBreak && Standards.FirstOrDefault(s => s.Holds == w) is { } s2) { Throw(s2); Through(f); } return; } }   // both the others were left: he breaks this one
            e.SteerAdd = GlobalBasis * -w.Out * Mathf.Min(f.Boss ? 2.2f : 6f, 6f); return;
        }
        if (!f.Boss && !f.Cut && past > 2.5f && Held(w)) { f.Cut = true; CutOff++; e.StunFor(Constants.YardLook); Once(StoryDraft.YardCutOff); }
        if (f.Boss && Standards.Where(s => !s.Carried && !s.Fallen).OrderBy(s => Flat(s.At - at)).FirstOrDefault() is { } st)
        {   // he has eyes for whoever stands up to him, and a hand for a pole that is in his reach
            if (Flat(st.At - at) < 1.9f && (f.T += d) > Constants.YardBreak) { f.T = 0f; Throw(st); }
            else if (!e.Sense.Sees && Flat(Me - at) > 6f && e.State is not (AiState.Windup or AiState.Strike or AiState.Stunned or AiState.Staggered)) e.RunTo(W(st.At));
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        foreach (var s in Standards)
        {
            if (s.Down > 0f) s.Down -= d;
            if (s.Carried && _p != null && IsInstanceValid(_p)) { var b = GlobalBasis.Inverse() * _p.GlobalBasis; s.Node.Position = Me + b * new Vector3(0.32f, 0.25f, 0.38f); s.Node.Rotation = new(-0.22f, _p.Rotation.Y - GlobalRotation.Y, 0f); }
            else { s.Node.Position = s.Node.Position.Lerp(s.At, Mathf.Min(1f, d * 12f)); s.Node.Rotation = new(s.Fallen ? -1.45f : 0f, 0.3f, 0f); }
        }
        foreach (var k in Knights) KnightTick(k, d);
        float t = Time.GetTicksMsec() * 0.001f;
        foreach (var w in Ways)
        {
            if (w.Warn > 0f) w.Warn -= d; bool on = w.Warn > 0f || Standing.Any(f => f.By == w && !f.In); var c = new Color(on ? "#2FB07A" : "#FF9A3A");
            foreach (var f in w.Fires) { f.LightColor = c; f.LightEnergy = on ? 0.7f : 1.6f; } foreach (var f in w.Flames) { f.Scale = new(1f, on ? 0.45f : 1f + 0.12f * Mathf.Sin(t * 8f + f.Position.X), 1f); if (f.MaterialOverride is StandardMaterial3D m) { m.AlbedoColor = c; m.Emission = c; } }
        }
        if (_p == null || !IsInstanceValid(_p) || !Live || _p.CutsceneLock) return;
        Seconds += d; bool use = DebugUse || Input.IsActionPressed(InputActions.Use), pressed = use && !_useWas; _useWas = use; DebugUse = false; Hands(pressed);
        foreach (var f in Foes) if (Up(f.E)) FoeTick(f, d);
        bool quiet = !Standing.Any();
        if (Rush < Rushes.Length) { if (_coming) { if ((_rest -= d) <= 0f) Come(); } else if ((Rush == 0 || quiet) && (_rest -= d) <= 0f) Warn(); }
        else if (Boss == null)
        {
            _rest -= d; if (_bossWay == null && _rest <= Constants.YardWarn && Standing.Count() <= 1) { _bossWay = Open; _bossWay.Warn = Constants.YardWarn; _rest = Constants.YardWarn; Tell?.Invoke(StoryDraft.YardWarden); Remiris.Audio.AudioHooks.Play("bell_toll", W(Vector3.Zero)); }
            if (_bossWay != null && _rest <= 0f) Add("thrall_warden", _bossWay, 1, true);
        }
        else if (quiet) { Won = true; Live = false; Prompt?.Invoke(""); }
    }
    void Hands(bool pressed)
    {
        string key = Remiris.UI.Keys.Bracket(InputActions.Use), prompt = "";
        if (Carried != null) { bool way = Ways.Any(w => Flat(Me - w.At) < Constants.YardNear && !Standards.Any(o => o.Holds == w)); prompt = $"{key} {(way ? StoryDraft.YardPlantWay : StoryDraft.YardPlant)}"; if (pressed) Plant(); }
        else if (Standards.Where(s => Flat(s.At - Me) < 1.9f).OrderBy(s => Flat(s.At - Me)).FirstOrDefault() is { } s) { prompt = $"{key} {StoryDraft.YardTake}"; if (pressed) Take(s); }
        Prompt?.Invoke(prompt);
    }
    public void DebugEnd() { foreach (var f in Standing.ToList()) f.E.Health.Damage(1e6f, null); if (Boss == null) { Rush = Rushes.Length; _bossWay = Ways[0]; _rest = 0f; } }
}
