using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>12/31 [DRAFT - Claude, PROTOTYPE numbers]: the infected street (quest q_main_sc_4_04, encounter enc_4_04), and Hessa's last duel.
/// A dark street of six houses. The grey comes up through three drains; the core is at the far end, and Hessa stands beside it with her horn.
///
/// The firm rules:
///   The grey    lies on a stretch for as long as that stretch's drain is open. It pulls at the two houses there, and at no others.
///   The lines   a Warden leads each one. He calls at a door the grey pulls at, the people come out and walk behind him, and what walks into
///               the core doesn't come back. The line follows him: stop him, by a blow or by standing in his way, and everybody runs.
///               Strike a hunter at the side and only the hunter turns.
///   The drains  a stone cover goes over each. It grinds, and the hunters close by hear it. Ice stops a drain without a sound, for a while.
///   The horn    Hessa has three calls. A hunter climbs out of every drain that is open. Then she drops the horn and fights alone.
///               While she has the horn she doesn't stay close to a blade: she leaps for the drain farthest from it, and is still for a moment first.
///   A child     is never touched. The Law is older than the pull.
/// How a clever player uses it: shut the drains, and the hunters lose the pull and leave, the doors stay shut, and she calls to nobody.
///
/// The answer before it (Stance): Cleanse: people stay in their houses. Clear: every door can be knocked at, and once the houses are empty the
/// street can be lit from the fire basket, which burns the drains shut and whoever walks there. Burn: it is burning already, and nobody is left to save.
/// A pocket place (Story/CampaignInfected.cs). Local axes: the canal end at +z, the core at -z. Numbers: Constants Sick*. Tests: tag infected.</summary>
public partial class InfectedStreet : Node3D
{
    public enum Stance { Cleanse, Clear, Burn }
    public enum Do { Wait, Go, Call, March, Loose, Gone }
    public enum Pw { Line, Run, Safe, Taken }
    public sealed class Drain { public Vector3 At; public bool Shut; public float Ice, Slide, Grey = 1f; public Node3D Cover, Frost; public MeshInstance3D Grime; public bool Open => !Shut && Ice <= 0f && Slide <= 0f; }
    public sealed class House { public int Stretch, People; public Vector3 Door; public MeshInstance3D Slit; public OmniLight3D Glow; public Node3D Leaf; public float Swing; public bool Ajar, Taken; public Vector3 Step => Door with { X = Mathf.Sign(Door.X) * (Half - 1.8f) }; }
    public sealed class Walker { public Node3D Node; public Pw S; public Line On; }
    public sealed class Line { public EnemyAI Lead; public readonly List<EnemyAI> Side = new(); public Do S; public float T; public House At; public readonly List<Walker> People = new(); public bool LeadLoose; }

    public const float Half = 6f, Near = 16f, Far = -42f;
    public static readonly Vector3 StartAt = new(0f, 0f, 11f), CoreAt = new(0f, 0f, -38f), HessaAt = new(3.4f, 0f, -33.5f), BasketAt = new(-3.6f, 0f, 9.4f), ChildAt = new(5.1f, 0f, -12f);
    static readonly float[] Mid = { 1f, -12f, -25f };

    public Stance How { get; private set; }
    public readonly List<Drain> Drains = new();
    public readonly List<House> Houses = new();
    public readonly List<Line> Lines = new();
    public readonly List<Walker> Out = new();
    public readonly List<EnemyAI> Called = new();
    public EnemyAI Hessa { get; private set; }
    public CaptainDuel Captain { get; private set; }
    public bool Live { get; private set; }
    public bool Won { get; private set; }
    public bool Duel { get; private set; }
    public bool Burning { get; private set; }
    public int Total { get; private set; }
    public int Lost { get; private set; }
    public int Broken { get; private set; }
    public int Freed { get; private set; }
    public int Answered { get; private set; }
    public int Left { get; private set; }
    public float Seconds { get; private set; }
    public int ShutCount => Drains.Count(d => d.Shut);
    public int Inside => Houses.Sum(h => h.People);
    public Func<string, Vector3, string, EnemyAI> SpawnFoe;
    public Action<string> Tell, Prompt;
    public bool DebugUse;

    PlayerController _p; bool _useWas, _hooked; float _fire = Near, _roar; readonly HashSet<string> _told = new(); readonly HashSet<EnemyAI> _burnt = new(); readonly List<(Node3D node, float z)> _flames = new(); int _faces;

    public static InfectedStreet Raise(Node parent, Vector3 at, PlayerController p)
    {
        var r = new InfectedStreet { Name = "InfectedStreet", _p = p };
        parent.AddChild(r); r.GlobalPosition = at; r.Build();
        return r;
    }
    public Vector3 W(Vector3 l) => ToGlobal(l);
    public Vector3 L(Node3D n) => ToLocal(n.GlobalPosition);
    Vector3 Me => L(_p);
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    static bool Up(EnemyAI e) => e != null && IsInstanceValid(e) && !e.Health.IsDead;
    void Once(string line) { if (_told.Add(line)) Tell?.Invoke(line); }
    /// <summary>Lines whose Warden still stands.</summary>
    public IEnumerable<Line> Leading => Lines.Where(l => Up(l.Lead));
    public IEnumerable<EnemyAI> Foes => Lines.SelectMany(l => l.Side.Prepend(l.Lead)).Concat(Called).Append(Hessa).Where(Up);
    /// <summary>The houses the grey pulls at, the ones by the core first.</summary>
    public IEnumerable<House> Pulled => Houses.Where(h => h.People > 0 && !h.Taken && Drains[h.Stretch].Open).OrderBy(h => h.Door.Z);

    // ------------------------------------------------------------------ building
    StaticBody3D Solid(string name, Vector3 size, Vector3 at, Material m, Vector3 rot = default)
    {
        var b = new StaticBody3D { Name = name, Position = at, RotationDegrees = rot }; AddChild(b);
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } }); b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = m } });
        return b;
    }
    static MeshInstance3D Dress(Node3D on, Mesh mesh, Vector3 at, Material m, Vector3 rot = default) { var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Position = at, RotationDegrees = rot }; on.AddChild(n); return n; }
    static BoxMesh Cube(float x, float y, float z) => new() { Size = new(x, y, z) };
    static CylinderMesh Disc(float r, float h, int n = 20) => new() { TopRadius = r, BottomRadius = r, Height = h, RadialSegments = n };
    static StandardMaterial3D Plain(string c, float rough = 0.9f, float metal = 0f) => new() { AlbedoColor = new Color(c), Roughness = rough, Metallic = metal };
    static StandardMaterial3D Glow(string c, string e, float power) => new() { AlbedoColor = new Color(c), EmissionEnabled = true, Emission = new Color(e), EmissionEnergyMultiplier = power };

    void Build()
    {
        var pave = BreakIn.Rough("#6E6A64", "#524F4A"); var dark = BreakIn.Rough("#4A4743", "#35332F"); var plaster = BreakIn.Rough("#8A8074", "#6B6358"); var plaster2 = BreakIn.Rough("#75786F", "#5A5D56"); var wood = BreakIn.Rough("#5A4230", "#3E2D20"); var roof = BreakIn.Rough("#4A3A38", "#352A29"); var iron = Plain("#36363A", 0.5f, 0.6f);
        float len = Near - Far, mid = (Near + Far) * 0.5f;
        Solid("Street", new(Half * 2f + 14f, 1f, len + 4f), new(0f, -0.5f, mid), pave);
        foreach (float s in new[] { -1f, 1f })
        {
            Dress(this, Cube(0.55f, 0.03f, len), new(s * 3.7f, 0.005f, mid), dark);   // the gutters
            Dress(this, Cube(1.5f, 0.12f, len), new(s * 5.3f, 0.03f, mid), dark);
            Solid("Row", new(1f, 9f, len + 4f), new(s * (Half + 0.5f), 4.5f, mid), s < 0f ? plaster : plaster2);
        }
        Solid("CanalEnd", new(Half * 2f, 1f, 0.6f), new(0f, 0.5f, Near + 0.3f), dark); Solid("CanalAir", new(Half * 2f, 6f, 0.4f), new(0f, 3f, Near + 0.7f), dark).GetChild<MeshInstance3D>(1).Visible = false;
        Dress(this, Cube(40f, 0.05f, 12f), new(0f, -0.9f, Near + 8f), Plain("#1E2A33", 0.08f));
        Solid("End", new(Half * 2f + 2f, 10f, 1f), new(0f, 5f, Far - 0.5f), dark);
        for (int i = 0; i < Mid.Length; i++)
        {
            float z = Mid[i], ds = i % 2 == 0 ? 1f : -1f; var at = new Vector3(ds * 3.3f, 0f, z);
            var d = new Drain { At = at }; Drains.Add(d);
            Dress(this, Disc(0.72f, 0.04f), at + Vector3.Up * 0.03f, Plain("#0C0D0C", 0.3f)); for (int k = -2; k <= 2; k++) Dress(this, Cube(0.07f, 0.06f, 1.3f - Mathf.Abs(k) * 0.18f), at + new Vector3(k * 0.24f, 0.06f, 0f), iron);
            AddChild(d.Cover = new Node3D { Name = "Cover", Position = at + new Vector3(ds * 1.45f, 0f, 0f) }); Dress(d.Cover, Disc(0.86f, 0.18f, 10), new(0f, 0.16f, 0f), BreakIn.Rough("#A39A8A", "#7E766A")); Dress(d.Cover, Cube(0.5f, 0.1f, 0.12f), new(0f, 0.29f, 0f), iron);
            AddChild(d.Frost = new Node3D { Name = "Frost", Position = at, Visible = false }); Dress(d.Frost, new SphereMesh { Radius = 0.95f, Height = 0.7f, RadialSegments = 10, Rings = 5 }, new(0f, 0.1f, 0f), new StandardMaterial3D { AlbedoColor = new Color("#BFE4F2"), Roughness = 0.15f, EmissionEnabled = true, Emission = new Color("#6FB2CC"), EmissionEnergyMultiplier = 0.35f });
            var sludge = new StandardMaterial3D { AlbedoColor = new Color("#24262A"), Roughness = 0.12f, Metallic = 0.25f, EmissionEnabled = true, Emission = new Color("#3C4A44"), EmissionEnergyMultiplier = 0.45f };
            var rng = new RandomNumberGenerator { Seed = (ulong)(404 + i) }; d.Grime = Dress(this, Cube(1.1f, 0.05f, 11.6f), new(ds * 3.6f, 0.035f, z), sludge); Dress(d.Grime, Cube(0.9f, 0.05f, 11.2f), new(-ds * 7.2f, 0f, 0f), sludge);
            for (int k = 0; k < 9; k++) Dress(d.Grime, Disc(rng.RandfRange(0.5f, 1.3f), 0.04f, 12), new(-ds * 3.6f + rng.RandfRange(-4.6f, 4.6f), rng.RandfRange(-0.012f, 0.004f), rng.RandfRange(-5.4f, 5.4f)), sludge, new(0f, rng.RandfRange(0f, 180f), 0f));
            foreach (float s in new[] { -1f, 1f }) Dwelling(i, s, z + s * 2.6f, wood, roof, s < 0f ? plaster : plaster2);
        }
        Core();
        AddChild(new OmniLight3D { Name = "Moon", Position = new(-9f, 20f, -6f), LightColor = new Color("#93A6D8"), LightEnergy = 3.4f, OmniRange = 60f, OmniAttenuation = 0.55f, ShadowEnabled = true });
        AddChild(new OmniLight3D { Name = "Moon2", Position = new(7f, 17f, -30f), LightColor = new Color("#8C9CC8"), LightEnergy = 2.2f, OmniRange = 40f, OmniAttenuation = 0.6f });
        // the fire basket at the canal end
        Solid("Basket", new(0.8f, 1f, 0.8f), BasketAt + Vector3.Up * 0.5f, iron); for (int k = 0; k < 3; k++) Dress(this, new PrismMesh { Size = new(0.55f - k * 0.1f, 0.7f, 0.3f) }, BasketAt + new Vector3((k - 1) * 0.16f, 1.3f, 0f), Glow("#FFC070", "#FF9A3A", 3f), new(0f, k * 55f, 0f));
        AddChild(new OmniLight3D { Position = BasketAt + Vector3.Up * 1.9f, LightColor = new Color("#FFB060"), LightEnergy = 2.4f, OmniRange = 12f });
        // somebody's child, on the step
        var child = Person("Child", ChildAt + Vector3.Up * 0.05f, Vector3.Left, new HumanRig.Look { Shirt = new Color("#8A5A4A"), Pants = new Color("#4A4438"), Hair = new Color("#5A3E28") }, 1.12f);
        if (child.GetChildren().OfType<HumanRig>().FirstOrDefault() is { } rig) rig.PoseOverlay = (r, _) =>
        {
            for (int j = 0; j < HumanRig.Joint.Count; j++) r.SetTarget(j, 0f);
            r.SetTarget(HumanRig.Joint.ThLX, 1.6f); r.SetTarget(HumanRig.Joint.ThRX, 1.6f); r.SetTarget(HumanRig.Joint.KnL, -1.7f); r.SetTarget(HumanRig.Joint.KnR, -1.7f); r.SetTarget(HumanRig.Joint.ShLX, 1f); r.SetTarget(HumanRig.Joint.ShRX, 1f);
            r.SetRoot(Vector3.Down * 0.32f, Vector3.Zero); return true;
        };
        Dress(this, Cube(0.9f, 0.3f, 1.1f), ChildAt + new Vector3(0.45f, 0.15f, 0f), dark);
    }
    void Dwelling(int stretch, float s, float z, Material wood, Material roof, Material wall)
    {
        var h = new House { Stretch = stretch, People = Constants.SickPerHouse, Door = new(s * Half, 0f, z) }; Houses.Add(h);
        Dress(this, new PrismMesh { Size = new(9.6f, 3.4f, 11.8f) }, new(s * (Half + 3.6f), 10.6f, z), roof, new(0f, 90f, 0f));
        Dress(this, Cube(0.35f, 9f, 0.35f), new(s * (Half - 0.05f), 4.5f, z + 6.3f), wood); Dress(this, Cube(0.3f, 0.3f, 12.4f), new(s * (Half - 0.05f), 4.2f, z), wood);
        Dress(this, Cube(0.24f, 2.9f, 2f), new(s * (Half - 0.02f), 1.45f, z), wood); Dress(this, Cube(0.3f, 2.4f, 1.3f), new(s * (Half - 0.02f), 1.2f, z), Plain("#0E0D0D"));
        AddChild(h.Leaf = new Node3D { Position = new(s * (Half - 0.2f), 0f, z - 0.62f) }); Dress(h.Leaf, Cube(0.1f, 2.36f, 1.24f), new(0f, 1.18f, 0.62f), wood); Dress(h.Leaf, Cube(0.14f, 0.1f, 1.1f), new(0f, 1.9f, 0.62f), Plain("#36363A", 0.5f, 0.6f)); Dress(h.Leaf, Cube(0.14f, 0.1f, 1.1f), new(0f, 0.5f, 0.62f), Plain("#36363A", 0.5f, 0.6f));
        Dress(this, Cube(0.7f, 0.2f, 1.9f), new(s * (Half - 0.4f), 0.1f, z), BreakIn.Rough("#5E5A54", "#46433E"));
        foreach (float o in new[] { -2.4f, 2.4f }) foreach (float y in new[] { 1.8f, 6f })
        {   // shutters: the light behind them says that somebody is in
            Dress(this, Cube(0.14f, 1.4f, 1.3f), new(s * (Half - 0.02f), y, z + o), wood);
            var slit = Dress(this, Cube(0.16f, 1.1f, 0.07f), new(s * (Half - 0.03f), y, z + o), Glow("#FFC870", "#FFB45A", 2.6f)); if (h.Slit == null) h.Slit = slit; else h.Slit.GetParent().RemoveChild(slit); if (slit != h.Slit) { h.Slit.AddChild(slit); slit.Position = new Vector3(s * (Half - 0.03f), y, z + o) - h.Slit.Position; }
        }
        AddChild(h.Glow = new OmniLight3D { Position = new(s * (Half - 1f), 1.9f, z), LightColor = new Color("#FFC070"), LightEnergy = 0.9f, OmniRange = 5f });
    }
    void Core()
    {
        var c = new StaticBody3D { Name = "Core", Position = CoreAt }; AddChild(c); c.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 2.1f, Height = 1.4f }, Position = Vector3.Up * 0.7f });
        var m = new StandardMaterial3D { AlbedoColor = new Color("#1D1F22"), Roughness = 0.1f, Metallic = 0.3f, EmissionEnabled = true, Emission = new Color("#4E7A5E"), EmissionEnergyMultiplier = 0.5f };
        Dress(c, new TorusMesh { InnerRadius = 1.5f, OuterRadius = 2.5f, Rings = 20, RingSegments = 8 }, new(0f, 0.25f, 0f), m); Dress(c, Disc(1.7f, 0.1f), new(0f, 0.3f, 0f), Glow("#0B0F0C", "#5C9A74", 0.7f));
        for (int i = 0; i < 9; i++) { float a = i * Mathf.Tau / 9f; float h = 1.4f + i * 7 % 5 * 0.5f; Dress(c, new CylinderMesh { TopRadius = 0.04f, BottomRadius = 0.32f, Height = h, RadialSegments = 6 }, new(Mathf.Sin(a) * 2.2f, h * 0.45f, Mathf.Cos(a) * 2.2f), m, new(Mathf.Cos(a) * 20f, 0f, -Mathf.Sin(a) * 20f)); }
        AddChild(new OmniLight3D { Name = "CoreLight", Position = CoreAt + Vector3.Up * 1.6f, LightColor = new Color("#7FC49A"), LightEnergy = 2f, OmniRange = 13f });
    }
    Node3D Person(string who, Vector3 at, Vector3 face, HumanRig.Look look, float tall)
    {
        var n = new Node3D { Name = who.Replace(" ", "") + "Body", Position = at, Rotation = new(0f, Mathf.Atan2(-face.X, -face.Z), 0f) }; n.SetMeta("who", who); AddChild(n);
        HumanRig.MakeNpc(n, tall, look); return n;
    }

    // ------------------------------------------------------------------ the beginning
    public sealed class Kept { public bool[] Shut; public int[] People; public int Lost, Wardens, Total, Freed, Broken, Answered; public bool Burnt; }
    /// <summary>What a lost duel leaves standing for the next try.</summary>
    public Kept Keep() => new() { Shut = Drains.Select(d => d.Shut).ToArray(), People = Houses.Select(h => h.People).ToArray(), Lost = Lost, Wardens = Leading.Count(), Total = Total, Freed = Freed + Out.Count(w => w.S == Pw.Line), Broken = Broken, Answered = 0, Burnt = Burning };
    public void Begin(Stance how, Kept from = null)
    {
        How = how; Total = Inside;
        if (from != null)
        {
            for (int i = 0; i < Drains.Count; i++) if (from.Shut[i]) Cover(Drains[i]);
            for (int i = 0; i < Houses.Count; i++) Houses[i].People = from.People[i];
            Lost = from.Lost; Total = from.Total; Freed = from.Freed; Broken = from.Broken;
        }
        else if (how == Stance.Burn) { Lost = Total; foreach (var h in Houses) h.People = 0; }
        Hessa = Foe("thrall_herald", HessaAt); Hessa.WardenId = "hessa"; Hessa.SetMeta("captain", "hessa"); Hessa.SetMeta("kind", "thrall_herald"); Hessa.SetMeta("boss", "true"); CaptainDuel.Dress?.Invoke(Hessa); Still(Hessa); Hessa.SetYawForTest(Mathf.Pi);
        Hessa.Health.OnDamaged += (a, _) => { if (a > 0f && !Duel) StartDuel(); };
        Hessa.Health.OnDeath += _ => Tell?.Invoke(StoryDraft.SickHessaDown);
        if (how == Stance.Burn || from is { Burnt: true })
        {
            Burning = true; _fire = Far; foreach (var d in Drains) Cover(d); Flames();
            if (from == null) for (int i = 0; i < Constants.SickSide; i++) { var e = Foe("thrall_pack", new((i % 2 == 0 ? -1f : 1f) * 2.4f, 0f, -14f - i * 2f)); Called.Add(e); Wake(e); }
        }
        int n = how == Stance.Burn ? 0 : from?.Wardens ?? Constants.SickLines;
        for (int i = 0; i < n; i++)
        {
            float z = i == 0 ? -21f : -29f, x = i == 0 ? -1.2f : 1.2f; var l = new Line { S = Do.Wait, T = 0.5f + i * Constants.SickStagger }; Lines.Add(l);
            l.Lead = Foe("thrall_warden", new(x, 0f, z)); Hook(l, l.Lead, true); for (int k = 0; k < Constants.SickSide; k++) { var h = Foe("thrall_pack", new(x + (k == 0 ? -1.7f : 1.7f), 0f, z - 1.6f)); h.Lead = l.Lead; l.Side.Add(h); Hook(l, h, false); }
        }
        Live = true; Tell?.Invoke(how switch { Stance.Burn => StoryDraft.SickBeginBurn, Stance.Clear => StoryDraft.SickBeginClear, _ => StoryDraft.SickBegin });
        if (from != null || how == Stance.Burn) StartDuel();
    }
    EnemyAI Foe(string def, Vector3 at) => SpawnFoe != null ? SpawnFoe(def, W(at + Vector3.Up * 0.05f), "infected") : EnemyAI.Spawn(this, def, W(at + Vector3.Up * 0.05f), Mathf.Pi, null, "infected");
    static void Still(EnemyAI e) { e.DropErrand(); if (e.State != AiState.Idle) e.Enter(AiState.Idle); e.Sense.Reset(); e.Blind = true; e.Freeze_(true); e.SteerAdd = Vector3.Zero; }
    void Wake(EnemyAI e) { e.SteerAdd = Vector3.Zero; e.Freeze_(false); e.Blind = false; e.Target = _p; e.Sense.Awareness = 1f; e.Sense.LastKnown = _p.GlobalPosition; e.Sense.HasLastKnown = true; e.Sense.SinceSeen = 0f; if (e.State is AiState.Idle or AiState.Patrol or AiState.Search or AiState.GiveUp) e.Enter(AiState.Chase); }
    void Hook(Line l, EnemyAI e, bool lead)
    {
        Still(e); e.SetYawForTest(Mathf.Pi); e.BlowScale = Constants.SickBlow; e.AddToGroup("sick_line");
        if (lead) e.Health.Rescale(e.Health.MaxHealth * Constants.SickWarden);
        e.Health.OnDamaged += (a, _) => { if (a <= 0f) return; if (lead) Stop(l, false); else Turn(e); };
    }
    static bool Walks(EnemyAI e) => Up(e) && e.FrozenByDirector;
    void Turn(EnemyAI e) { if (Walks(e)) Wake(e); }

    // ------------------------------------------------------------------ the lines
    /// <summary>The one in front has stopped. Everybody behind him runs, and he has something else to look at.</summary>
    public void Stop(Line l, bool stood)
    {
        if (l.LeadLoose) return;
        l.LeadLoose = true; l.S = Do.Loose; int n = 0;
        foreach (var w in l.People.Where(w => w.S == Pw.Line)) { w.S = Pw.Run; n++; }
        if (l.At != null) { l.At.Taken = false; l.At = null; }
        if (n > 0) { Freed += n; Broken++; if (stood) CaptainDuel.StoodForWeak("hessa"); Tell?.Invoke(stood ? StoryDraft.SickStood : StoryDraft.SickBroke); }
        Turn(l.Lead); foreach (var e in l.Side) Turn(e);
    }
    void LineTick(Line l, float d)
    {
        if (!Up(l.Lead) && !l.LeadLoose) Stop(l, false);
        if (l.LeadLoose) return;
        var at = L(l.Lead); var fwd = l.Lead.Forward; var to = (Me - at) with { Y = 0f };
        if (l.S != Do.Wait && to.Length() < Constants.SickInWay && (to.Length() < 1f || (GlobalBasis.Inverse() * fwd).Dot(to.Normalized()) > 0.45f)) { Stop(l, true); return; }
        Vector3? go = null; float pace = Constants.SickPace;
        switch (l.S)
        {
            case Do.Wait: if ((l.T -= d) <= 0f) Next(l); break;
            case Do.Go:
                if (!Drains[l.At.Stretch].Open || l.At.People == 0) { l.At.Taken = false; l.At = null; Next(l); break; }   // the pull has let go of that door
                go = l.At.Step; pace = Constants.SickPaceOut; if (Flat(l.At.Step - at) < 0.35f) { l.S = Do.Call; l.T = Constants.SickCall; Remiris.Audio.AudioHooks.Play("door_knock", W(l.At.Door)); }
                break;
            case Do.Call:
                Face(l.Lead, l.At.Door - at, d); l.T -= d; if (l.T < Constants.SickCall * 0.5f) l.At.Ajar = true;
                if (l.T <= 0f) { ComeOut(l); l.S = Do.March; }
                break;
            case Do.March:
                go = CoreAt + new Vector3(0f, 0f, 1.2f);
                foreach (var w in l.People.Where(w => w.S == Pw.Line && Flat(w.Node.Position - CoreAt) < 3.4f).ToList()) { w.S = Pw.Taken; Lost++; w.Node.Visible = false; Remiris.Audio.AudioHooks.Play("stone_crack", W(CoreAt)); Once(StoryDraft.SickLost); }
                if (!l.People.Any(w => w.S == Pw.Line)) { l.People.Clear(); l.At = null; l.S = Do.Wait; l.T = Constants.SickRest; }
                break;
        }
        Steer(l.Lead, go, pace, d, l.S == Do.March ? 3.6f : 0.1f);
        for (int i = 0; i < l.Side.Count; i++)
        {   // one on each side of whoever walks
            if (!Walks(l.Side[i])) continue;
            var b = GlobalBasis.Inverse() * l.Lead.GlobalBasis; float back = l.People.Count(w => w.S == Pw.Line) > 0 ? 2.2f : 1.2f; Steer(l.Side[i], at + b * new Vector3(i == 0 ? -1.6f : 1.6f, 0f, back), pace * 1.6f, d, 0.3f);
        }
    }
    void Next(Line l)
    {
        if (Pulled.FirstOrDefault() is { } h) { l.At = h; h.Taken = true; l.S = Do.Go; return; }
        if (Drains.Any(x => x.Ice > 0f || x.Slide > 0f) && Inside > 0 && Drains.Where(x => x.Ice > 0f).Any()) { l.S = Do.Wait; l.T = 1f; return; }   // ice melts: he waits for it
        if (Houses.Any(x => x.People > 0 && x.Taken && Drains[x.Stretch].Open)) { l.S = Do.Wait; l.T = 1f; return; }
        // nothing pulls any more. The hunters leave; a Warden never does.
        l.LeadLoose = true; l.S = Do.Gone; Once(StoryDraft.SickNoPull);
        foreach (var e in l.Side) if (Walks(e)) { Left++; e.RemoveFromGroup("enemy"); e.Health.GodMode = true; e.CollisionLayer = 0; e.Visible = false; e.Freeze_(true); }
        if (Up(l.Lead)) Wake(l.Lead);
    }
    void Steer(EnemyAI e, Vector3? to, float pace, float d, float near)
    {
        if (!Up(e)) return; if (e.State != AiState.Idle) e.Enter(AiState.Idle); e.Sense.Reset();
        var go = to is { } t ? (t - L(e)) with { Y = 0f } : Vector3.Zero; if (go.Length() < near) { e.SteerAdd = Vector3.Zero; return; }
        e.SteerAdd = GlobalBasis * go.Normalized() * Mathf.Min(pace, go.Length() * 4f); Face(e, go, d);
    }
    static void Face(EnemyAI e, Vector3 go, float d) { if (go.Length() > 0.1f) e.SetYawForTest(Mathf.LerpAngle(e.Rotation.Y, Mathf.Atan2(-go.X, -go.Z), Mathf.Min(1f, d * 6f))); }
    static readonly string[] Shirts = { "#7A6A52", "#5C6A72", "#80604A", "#6A7058", "#6E5A70" }, Hairs = { "#3A2A1E", "#8A6A44", "#2A2422", "#8E8A84" };
    List<Walker> Empty(House h, Pw s)
    {
        var list = new List<Walker>();
        for (int i = 0; i < h.People; i++)
        {
            int k = _faces++; var look = new HumanRig.Look { Shirt = new Color(Shirts[k % 5]), Pants = new Color("#3E3832"), Hair = new Color(Hairs[k % 4]) };
            var w = new Walker { S = s, Node = Person("Neighbour", h.Door with { X = h.Door.X - Mathf.Sign(h.Door.X) * (0.7f + i * 0.5f), Z = h.Door.Z + i * 0.5f }, new(-Mathf.Sign(h.Door.X), 0f, 0f), look, 1.62f + k % 4 * 0.05f) }; Out.Add(w); list.Add(w);
        }
        h.People = 0; h.Ajar = true; h.Taken = false; return list;
    }
    void ComeOut(Line l) { var h = l.At; l.People.AddRange(Empty(h, Pw.Line)); foreach (var w in l.People) w.On = l; Once(StoryDraft.SickOut); }
    void WalkerTick(Walker w, float d)
    {
        if (w.S is Pw.Taken or Pw.Safe) return;
        var at = w.Node.Position; Vector3 to; float pace, near;
        if (w.S == Pw.Line)
        {   // behind the one in front, at arm's length
            int i = w.On.People.IndexOf(w); var before = i == 0 ? L(w.On.Lead) : w.On.People[i - 1].Node.Position; to = before with { Y = 0f }; near = i == 0 ? 1.5f : 1.1f; pace = Constants.SickPace * 1.35f;
            if (Flat(at - CoreAt) < 8f) { to = CoreAt; near = 0.1f; pace = Constants.SickPace; }   // they see it now, and nothing else
        }
        else { to = new(Mathf.Clamp(at.X, -3f, 3f), 0f, Near - 2.2f); near = 0.4f; pace = Constants.SickRun; if (at.Z > Near - 3.4f) { w.S = Pw.Safe; w.Node.Visible = false; return; } }
        var go = (to - at) with { Y = 0f }; if (go.Length() <= near) return;
        w.Node.Position += go.Normalized() * Mathf.Min(go.Length(), d * pace); w.Node.Rotation = new(0f, Mathf.LerpAngle(w.Node.Rotation.Y, Mathf.Atan2(-go.X, -go.Z), Mathf.Min(1f, d * 8f)), 0f);
    }

    // ------------------------------------------------------------------ the drains, the doors, the fire
    void Cover(Drain d) { d.Shut = true; d.Ice = 0f; d.Slide = 0f; d.Frost.Visible = false; d.Cover.Position = d.At; }
    /// <summary>The stone goes over. Whoever of the hunters walks close by hears it.</summary>
    public bool ShutDrain(Drain d)
    {
        if (d.Shut || d.Slide > 0f) return false;
        d.Slide = Constants.SickSlide; d.Ice = 0f; d.Frost.Visible = false; Remiris.Audio.AudioHooks.Play("hulk_scrape", W(d.At)); bool heard = false;
        foreach (var e in Lines.SelectMany(l => l.Side)) if (Walks(e) && Flat(L(e) - d.At) < Constants.SickHear) { Turn(e); heard = true; }
        Tell?.Invoke(heard ? StoryDraft.SickHeard : StoryDraft.SickShut); return true;
    }
    public bool Freeze(Drain d) { if (d.Shut || d.Slide > 0f) return false; d.Ice = Constants.SickIce; d.Frost.Visible = true; Once(StoryDraft.SickIced); return true; }
    public bool Knock(House h)
    {
        if (How != Stance.Clear || h.People == 0 || Burning) return false;
        Remiris.Audio.AudioHooks.Play("door_knock", W(h.Door)); if (Lines.FirstOrDefault(l => l.At == h && !l.LeadLoose) is { } l) { l.At = null; l.S = Do.Wait; l.T = 0.6f; }
        Freed += h.People; Empty(h, Pw.Run); if (Inside == 0) Tell?.Invoke(StoryDraft.SickEmpty); return true;
    }
    /// <summary>Everybody is out of the houses and off the street.</summary>
    public bool CanLight => How == Stance.Clear && !Burning && Inside == 0 && !Out.Any(w => w.S == Pw.Line);
    public bool Light()
    {
        if (!CanLight) return false;
        Burning = true; _fire = Near - 6f; Flames(); Tell?.Invoke(StoryDraft.SickLit); Remiris.Audio.AudioHooks.Play("fire_burst", W(BasketAt)); return true;
    }
    void Flames()
    {
        if (_flames.Count > 0) return; var hot = Glow("#FFB45A", "#FF7A2A", 3.2f); var red = Glow("#E0582A", "#D8401A", 2.2f);
        foreach (float s in new[] { -1f, 1f }) for (float z = Near - 8f; z > Far + 3f; z -= 1.3f)
        {
            var n = new Node3D { Position = new(s * (z % 3f > 1f ? 3.7f : 5.4f), 0f, z + s * 0.6f), Visible = false }; AddChild(n); float h = 0.7f + Mathf.PosMod(z * 7.3f, 1.1f);
            Dress(n, new PrismMesh { Size = new(0.55f, h, 0.4f) }, new(0f, h * 0.5f, 0f), red); Dress(n, new PrismMesh { Size = new(0.3f, h * 0.65f, 0.45f) }, new(0f, h * 0.33f, 0f), hot); _flames.Add((n, z));
        }
        for (int i = 0; i < 4; i++) { var o = new OmniLight3D { Position = new(i % 2 == 0 ? -4f : 4f, 3f, 4f - i * 11f), LightColor = new Color("#FF8A3A"), LightEnergy = 2.6f, OmniRange = 15f, Visible = false }; AddChild(o); _flames.Add((o, o.Position.Z)); }
    }
    void FireTick(float d)
    {
        if (!Burning) return;
        if (_fire > Far)
        {
            _fire -= Constants.SickFire * d; foreach (var x in Drains) if (!x.Shut && x.At.Z > _fire) Cover(x);
            foreach (var e in Foes.Where(e => e != Hessa).ToList()) if (L(e).Z > _fire && L(e).Z < _fire + 4f && _burnt.Add(e)) { e.Health.Damage(e.Health.MaxHealth * (e.Def.Id == "thrall_warden" ? Constants.SickBurnLead : Constants.SickBurn), null); }
            if (_fire <= Far) Once(StoryDraft.SickBurnt);
        }
        float t = Time.GetTicksMsec() * 0.001f; foreach (var (n, z) in _flames) { n.Visible = z > _fire; if (n is not OmniLight3D) n.Scale = new(1f, 0.85f + 0.25f * Mathf.Sin(t * 9f + z * 3f), 1f); }
    }
    void OnCast(Polarity pol, Vector3 end)
    {
        if (!Live) return; var l = ToLocal(end);
        if (pol == Polarity.Kinetic && Drains.OrderBy(d => Flat(d.At - l)).First() is { } d && Flat(d.At - l) < Constants.SickCastReach) Freeze(d);
        else if (pol == Polarity.Thermal && l.Y < 3f && Mathf.Abs(l.X) > 2.6f) Light();
    }
    public void Cast(Polarity pol, Vector3 end) => OnCast(pol, end);

    // ------------------------------------------------------------------ Hessa
    void StartDuel()
    {
        if (Duel || !Up(Hessa)) return;
        Duel = true; if (Houses.Count > 0 && Lost * 2 < Total && Freed > 0) CaptainDuel.StoodForWeak("hessa");
        Hessa.BlowScale = Constants.SickHessaBlow; Hessa.Health.Rescale(Hessa.Health.MaxHealth * Constants.SickHessa);
        Captain = CaptainDuel.Attach(Hessa, "hessa", true); Captain.Talk = Constants.SickTalk; Captain.Waves = Answer; Wake(Hessa);
        Hessa.Health.LethalGuard = (_, _) => { if (Captain.HornDropped) return false; Hessa.WavesLeft = 0; return true; };   // she always gets to fight alone
    }
    public int Leaps { get; private set; }
    float _leapRest = 2f, _leapT; Vector3 _leapTo;
    void LeapTick(float d)
    {
        var at = L(Hessa); var go = (_leapTo - at) with { Y = 0f };
        if (_leapT > 0f)
        {
            _leapT -= d; Hessa.SteerAdd = _leapT < Constants.SickLeapTime - 0.25f && go.Length() > 0.8f ? GlobalBasis * go.Normalized() * Constants.SickLeapPace : Vector3.Zero; if (go.Length() > 0.3f) Hessa.SetYawForTest(Mathf.Atan2(-go.X, -go.Z));
            if (_leapT <= 0f || go.Length() < 0.8f) { _leapT = 0f; Wake(Hessa); }
            return;
        }
        _leapRest -= d; if (Captain.HornDropped || Hessa.Talking || Hessa.Sounding || _leapRest > 0f || Flat(Me - at) > 3f || Hessa.State is AiState.Stunned or AiState.Staggered or AiState.Strike || Hessa.PostureBroken) return;
        _leapTo = Drains.Select(x => x.At with { X = x.At.X * 0.6f }).OrderByDescending(x => Flat(x - Me)).First(); _leapRest = Constants.SickLeapRest; _leapT = Constants.SickLeapTime; Leaps++;
        if (Hessa.HasToken) AttackToken.Release(Hessa); Hessa.Enter(AiState.Idle); Hessa.Freeze_(true); Remiris.Audio.AudioHooks.Play("dodge", Hessa.GlobalPosition);
    }
    /// <summary>Who answers her horn: one from every drain that is open. With none open, nobody.</summary>
    IEnumerable<EnemyAI> Answer(EnemyAI h, int n)
    {
        var list = new List<EnemyAI>();
        foreach (var d in Drains.Where(d => d.Open)) { var e = Foe("thrall_pack", d.At); e.BlowScale = Constants.SickBlow; Wake(e); list.Add(e); Called.Add(e); Answered++; }
        Tell?.Invoke(list.Count > 0 ? StoryDraft.SickHorn : StoryDraft.SickNobody); return list;
    }
    public void DebugBreak() { foreach (var l in Lines) { Stop(l, false); foreach (var e in l.Side.Append(l.Lead)) if (Up(e)) e.Health.Damage(1e6f, null); } if (!Duel) StartDuel(); }
    public void DebugEnd() { if (Up(Hessa)) Hessa.Health.LethalGuard = null; foreach (var e in Foes.ToList()) e.Health.Damage(1e6f, null); }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        foreach (var x in Drains)
        {
            if (x.Slide > 0f) { x.Slide -= d; x.Cover.Position = x.At.Lerp(x.At + new Vector3(Mathf.Sign(x.At.X) * 1.45f, 0f, 0f), Mathf.Clamp(x.Slide / Constants.SickSlide, 0f, 1f)); if (x.Slide <= 0f) Cover(x); }
            if (x.Ice > 0f && (x.Ice -= d) <= 0f) x.Frost.Visible = false;
            x.Grey = Mathf.MoveToward(x.Grey, x.Open ? 1f : 0f, d * 0.35f); x.Grime.Visible = x.Grey > 0.02f; x.Grime.Scale = new(Mathf.Max(0.05f, x.Grey), 1f, Mathf.Max(0.05f, x.Grey));
        }
        foreach (var h in Houses)
        {
            h.Slit.Visible = h.Glow.Visible = h.People > 0; h.Swing = Mathf.MoveToward(h.Swing, h.Ajar ? 1f : 0f, d * 2f); h.Leaf.Rotation = new(0f, -Mathf.Sign(h.Door.X) * h.Swing * 1.7f, 0f);
        }
        foreach (var w in Out) WalkerTick(w, d);
        FireTick(d);
        if (_p == null || !IsInstanceValid(_p) || !Live || _p.CutsceneLock) return;
        if (!_hooked && _p.Caster is { } caster) { _hooked = true; caster.HearCasts(this, (pol, _, end, _, hit) => { if (hit) OnCast(pol, end); }); }
        Seconds += d; bool use = DebugUse || Input.IsActionPressed(InputActions.Use), pressed = use && !_useWas; _useWas = use; DebugUse = false;
        Hands(pressed);
        foreach (var l in Lines) LineTick(l, d);
        if (Flat(Me - ChildAt) < 4.5f && Lines.Any(l => l.S == Do.March || l.People.Count > 0)) Once(StoryDraft.SickChild);
        if (!Duel && Up(Hessa) && (Flat(Me - HessaAt) < Constants.SickDuelNear || !Leading.Any() && !Foes.Any(e => e != Hessa && Flat(L(e) - Me) < 14f))) StartDuel();
        if (Duel && Up(Hessa) && !Captain.HornDropped && Hessa.WavesLeft != 0 && Hessa.Health.Current < Hessa.Health.MaxHealth * Constants.SickHornsUntil) Hessa.WavesLeft = 0;   // hurt enough, she stops calling
        if (Up(Hessa)) { var at = L(Hessa); var keep = new Vector3(Mathf.Clamp(at.X, -4.8f, 4.8f), at.Y, Mathf.Clamp(at.Z, CoreAt.Z + 5f, Near - 4f)); if (Flat(keep - at) > 0.01f) Hessa.GlobalPosition = W(keep); if (Duel) LeapTick(d); }
        if (Duel && !Up(Hessa) && !Leading.Any()) { Won = true; Live = false; Prompt?.Invoke(""); }
    }
    void Hands(bool pressed)
    {
        string key = Remiris.UI.Keys.Bracket(InputActions.Use), prompt = "";
        if (Drains.FirstOrDefault(d => !d.Shut && d.Slide <= 0f && Flat(d.At - Me) < 2f) is { } dr) { prompt = $"{key} {StoryDraft.SickCover}"; if (pressed) ShutDrain(dr); }
        else if (How == Stance.Clear && !Burning && Houses.FirstOrDefault(h => h.People > 0 && Flat(h.Door - Me) < 2.6f) is { } ho) { prompt = $"{key} {StoryDraft.SickKnock}"; if (pressed) Knock(ho); }
        else if (How == Stance.Clear && !Burning && Flat(BasketAt - Me) < 2.1f)
        {
            if (CanLight) { prompt = $"{key} {StoryDraft.SickLight}"; if (pressed) Light(); } else prompt = StoryDraft.SickNotYet;
        }
        Prompt?.Invoke(prompt);
    }
}
