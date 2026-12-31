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

/// <summary>12/31 [DRAFT - Claude, PROTOTYPE numbers]: the Guard's drill yard on the Crown Terraces (quest q_main_sc_3_11 "The Lattice",
/// encounter enc_3_11, "Warrior or Soldier"). A walled stone floor with a wet ditch down its east side, a bench, and a captain with a whistle.
///
/// The firm rule: THE LINE DOES WHAT IT IS TOLD, TO THE LETTER.
///   Loose    each fights as they like.
///   Hold     they fall in shoulder to shoulder, facing where the player was, shields up. From the front nothing gets through, and they
///            don't turn round. From behind every blow counts for more.
///   March    straight on, the way they face, until told otherwise. Whoever stands there is shoved. A ditch is not an order to stop.
/// How a clever player uses it: walk round a line that holds; stand with the ditch behind them when it falls in, and step aside; take the
/// whistle off the captain's belt from behind and give the calls. In a drill, powers are a foul: the calls stop and all come at once.
/// Nobody dies here. A soldier who has had enough walks to the bench.
///
/// The second bout is not a drill. The captain wants the coat off a cadet who can't pay for it, and the line falls in facing the cadet.
/// A pocket place (Story/CampaignDrill.cs). Local axes: the captain at -z, the bench at +z, the ditch at +x, the cadet by the wall at -x.
/// Numbers: Constants Drill*. Tests: tag drill.</summary>
public partial class DrillYard : Node3D
{
    public enum Call { Loose, Hold, March }
    public const float West = -13f, Edge = 9f, East = 13f, HalfZ = 10f, DitchDeep = 1.3f, High = 4.4f;
    public static readonly Vector3 StartAt = new(-2f, 0f, 6.2f), CaptainAt = new(-2f, 0f, -6.8f), CadetAt = new(-11.2f, 0f, 1f), LineAt = new(-2f, 0f, -1.5f);
    public const string CaptainWho = "Yard captain", CadetWho = "Cadet";

    public readonly List<EnemyAI> Line = new();
    public readonly List<Node3D> Friends = new();
    public Node3D Captain, Cadet;
    public Call Now { get; private set; } = Call.Loose;
    public Vector3 Facing { get; private set; } = Vector3.Back;
    public bool Live { get; private set; }
    public bool Won { get; private set; }
    /// <summary>The player has had enough of it: the bout is tried again.</summary>
    public bool Lost { get; private set; }
    /// <summary>The bout for the cadet's coat: no drill, and no rule about powers.</summary>
    public bool Mutiny { get; private set; }
    public bool Whistle { get; private set; }
    public bool CoatTaken { get; private set; }
    public float Seconds { get; private set; }
    public int Calls { get; private set; }
    public int Blown { get; private set; }
    public int Ditched { get; private set; }
    public int Fouls { get; private set; }
    public int Blocked { get; private set; }
    public int Shoved { get; private set; }
    public Func<string, Vector3, string, EnemyAI> SpawnFoe;
    public Action<string> Tell, Prompt;
    public bool DebugUse, Still;

    readonly HashSet<ulong> _out = new(); readonly Dictionary<ulong, Vector3> _seat = new(); readonly HashSet<ulong> _shoved = new();
    PlayerController _p; bool _hooked, _useWas, _formed, _toldFront, _toldDitch; float _t, _standFrom, _rest, _foul, _capYaw = Mathf.Pi, _coat; Node3D _whistle, _coatLook;

    public static DrillYard Raise(Node parent, Vector3 at, PlayerController p)
    {
        var r = new DrillYard { Name = "DrillYard", _p = p };
        parent.AddChild(r); r.GlobalPosition = at; r.Build();
        return r;
    }
    public Vector3 W(Vector3 l) => ToGlobal(l);
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    static bool Up(EnemyAI e) => e != null && IsInstanceValid(e) && !e.Health.IsDead;
    Vector3 L(Node3D n) => ToLocal(n.GlobalPosition);
    Vector3 Me => _p != null && IsInstanceValid(_p) ? L(_p) : Vector3.Zero;
    public bool IsOut(EnemyAI e) => _out.Contains(e.GetInstanceId());
    /// <summary>Those still in the bout.</summary>
    public IEnumerable<EnemyAI> Standing() => Line.Where(e => Up(e) && !IsOut(e));
    /// <summary>In the bout for the coat they are no parade: once two are in the ditch the others stop at its edge.</summary>
    bool Wary(EnemyAI e)
    {
        if (!Mutiny || Facing.X <= 0f || L(e).X < Edge - 1.6f || _over.Contains(e.GetInstanceId())) return false;
        if (_over.Count >= Constants.DrillWary) { if (!_toldWary) { _toldWary = true; Tell?.Invoke(StoryDraft.DrillWary); } return true; }
        _over.Add(e.GetInstanceId()); return false;
    }
    readonly HashSet<ulong> _over = new(); bool _toldWary;
    public static bool InDitch(Vector3 l) => l.X > Edge && l.Y < -0.6f;
    public bool Formed => _formed && Now == Call.Hold;
    /// <summary>Seconds left of the call that runs now.</summary>
    public float CallLeft => _t;

    // ------------------------------------------------------------------ building
    void Solid(string name, Vector3 size, Vector3 at, Material m, Vector3 rot = default)
    {
        var b = new StaticBody3D { Name = name, Position = at, RotationDegrees = rot }; AddChild(b);
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } }); b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = m } });
    }
    static MeshInstance3D Dress(Node3D on, Mesh mesh, Vector3 at, Material m, Vector3 rot = default) { var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Position = at, RotationDegrees = rot }; on.AddChild(n); return n; }

    void Build()
    {
        var floor = BreakIn.Rough("#A08E70", "#84745A"); var wall = BreakIn.Rough("#A39A86", "#7C7564"); var cap = BreakIn.Rough("#6A6356", "#4E483E"); var wood = BreakIn.Rough("#6B4F35", "#4E3A28"); var mud = BreakIn.Rough("#4A3D2C", "#352B1F");
        var red = BreakIn.Rough("#7A2E2A", "#5C2320"); var brass = new StandardMaterial3D { AlbedoColor = new Color("#C79A45"), Roughness = 0.35f, Metallic = 0.7f }; var paint = new StandardMaterial3D { AlbedoColor = new Color("#CFC6B0"), Roughness = 0.95f };
        float midX = (West + Edge) * 0.5f, wide = Edge - West;
        Solid("Floor", new(wide, 3f, HalfZ * 2f), new(midX, -1.5f, 0f), floor);
        Solid("DitchFloor", new(East - Edge, 1f, HalfZ * 2f), new((Edge + East) * 0.5f, -DitchDeep - 0.5f, 0f), mud);
        Dress(this, new BoxMesh { Size = new(East - Edge - 0.1f, 0.03f, HalfZ * 2f - 0.1f) }, new((Edge + East) * 0.5f, -DitchDeep + 0.12f, 0f), new StandardMaterial3D { AlbedoColor = new Color("#2C2A22"), Roughness = 0.08f, Metallic = 0.2f });
        for (int i = 0; i < 3; i++) Solid("DitchStep", new(1.1f, DitchDeep * (3 - i) / 4f, 1.6f), new(Edge + 0.55f + i * 1.1f, -DitchDeep + DitchDeep * (3 - i) / 8f, HalfZ - 0.8f), cap);
        float cx = (West + East) * 0.5f, all = East - West;
        foreach (float s in new[] { -1f, 1f })
        {
            Solid("Wall", new(all + 2f, High + 2f, 1f), new(cx, High * 0.5f - 1f, s * (HalfZ + 0.5f)), wall); Dress(this, new BoxMesh { Size = new(all + 2.4f, 0.3f, 1.4f) }, new(cx, High + 0.1f, s * (HalfZ + 0.5f)), cap);
            float x = s < 0f ? West - 0.5f : East + 0.5f; Solid("EndWall", new(1f, High + 2f, HalfZ * 2f), new(x, High * 0.5f - 1f, 0f), wall); Dress(this, new BoxMesh { Size = new(1.4f, 0.3f, HalfZ * 2f) }, new(x, High + 0.1f, 0f), cap);
        }
        // chalk: the line's mark, and the edge
        Dress(this, new BoxMesh { Size = new(0.12f, 0.02f, HalfZ * 2f) }, new(Edge - 0.35f, 0.01f, 0f), paint);
        foreach (float z in new[] { -1.5f, 3.5f }) Dress(this, new BoxMesh { Size = new(9f, 0.02f, 0.1f) }, new(LineAt.X, 0.01f, z), paint);
        Solid("Bench", new(11f, 0.5f, 0.7f), new(-4.5f, 0.25f, HalfZ - 0.5f), wood);
        foreach (float s in new[] { -1f, 1f }) Dress(this, new BoxMesh { Size = new(1.5f, 2.6f, 0.06f) }, new(-2f + s * 4.4f, 2.9f, -HalfZ + 0.06f), red);
        // a rack of practice shields and poles along the captain's wall
        for (int i = 0; i < 5; i++) { Dress(this, new CylinderMesh { TopRadius = 0.42f, BottomRadius = 0.42f, Height = 0.08f, RadialSegments = 14 }, new(3.6f + i * 0.95f, 1.5f, -HalfZ + 0.1f), i % 2 == 0 ? wood : red, new(90f, 0f, 0f)); Dress(this, new CylinderMesh { TopRadius = 0.03f, BottomRadius = 0.03f, Height = 2.2f, RadialSegments = 6 }, new(-11.6f + i * 0.3f, 1.2f, -HalfZ + 0.35f), wood, new(8f, 0f, 0f)); }
        AddChild(new Label3D { Text = "DO AS YOU ARE TOLD", FontSize = 96, PixelSize = 0.006f, Modulate = new Color("#3E382E"), DoubleSided = false, Position = new(-2f, 3.3f, -HalfZ + 0.08f) });
        AddChild(new Label3D { Text = "The ditch is not part of the yard.", FontSize = 48, PixelSize = 0.005f, Modulate = new Color("#3E382E"), DoubleSided = false, Position = new(East - 0.05f, 1.6f, 0f), RotationDegrees = new(0f, -90f, 0f) });
        foreach (float s in new[] { -1f, 1f }) AddChild(new OmniLight3D { Position = new(-2f + s * 7f, 6.5f, 0f), LightColor = new Color("#FFF0D8"), LightEnergy = 0.5f, OmniRange = 16f });
        AddChild(new OmniLight3D { Name = "AfternoonSun", Position = new(-15f, 19f, 13f), LightColor = new Color("#FFDCA8"), LightEnergy = 5f, OmniRange = 60f, OmniAttenuation = 0.5f, ShadowEnabled = true });   // the yard is lit from over the wall

        Captain = Person(CaptainWho, CaptainAt, new(0f, 0f, 1f), new HumanRig.Look { Shirt = new Color("#6E2A28"), Coat = new Color("#4A1F1E"), Pants = new Color("#2E2A28"), Hair = new Color("#5A5550") }, 1.84f);
        _whistle = Dress(Captain, new CylinderMesh { TopRadius = 0.04f, BottomRadius = 0.05f, Height = 0.16f, RadialSegments = 10 }, new(0f, 0.98f, 0.24f), brass, new(0f, 0f, 90f));
        Cadet = Person(CadetWho, CadetAt, new(1f, 0f, 0f), new HumanRig.Look { Shirt = new Color("#8A8270"), Coat = new Color("#38506E"), Pants = new Color("#4A463E"), Hair = new Color("#7A4E2A") }, 1.62f);
        AddChild(_coatLook = new Node3D { Position = new(-6.5f, 0.06f, 2f), Visible = false }); Dress(_coatLook, new BoxMesh { Size = new(0.9f, 0.1f, 0.6f) }, Vector3.Zero, new StandardMaterial3D { AlbedoColor = new Color("#38506E"), Roughness = 0.9f }, new(0f, 25f, 0f));
    }
    Node3D Person(string who, Vector3 at, Vector3 face, HumanRig.Look look, float tall)
    {
        var n = new Node3D { Name = who.Replace(" ", "") + "Body", Position = at, Rotation = new(0f, Mathf.Atan2(-face.X, -face.Z), 0f) }; n.SetMeta("who", who); AddChild(n);
        HumanRig.MakeNpc(n, tall, look); return n;
    }

    // ------------------------------------------------------------------ a bout
    /// <param name="mutiny">The bout for the coat: nobody calls it a drill.</param>
    /// <param name="friends">Soldiers who stepped out of the line and stand by the cadet.</param>
    public void Begin(int soldiers, bool mutiny = false, int friends = 0)
    {
        foreach (var e in Line) if (IsInstanceValid(e)) e.QueueFree();
        Line.Clear(); _out.Clear(); _seat.Clear(); foreach (var f in Friends) f.QueueFree(); Friends.Clear();
        _over.Clear(); _toldWary = false; Ditched = Blown = Fouls = Blocked = Shoved = 0; Live = true; Won = Lost = Whistle = false; Mutiny = mutiny; Seconds = 0f; _foul = 0f; _coat = 0f; _whistle.Visible = true; _toldFront = false;
        for (int i = 0; i < friends; i++) Friends.Add(Person("Soldier", CadetAt + new Vector3(0.9f, 0f, i % 2 == 0 ? -1.4f : 1.4f), new(1f, 0f, 0f), new HumanRig.Look { Shirt = new Color("#8E959C"), Coat = new Color("#7A2E2A"), Pants = new Color("#3A3A3E"), Hair = new Color("#3A2C20") }, 1.76f));
        if (!Still) for (int i = 0; i < soldiers; i++) Soldier(LineAt + Vector3.Right * (i - (soldiers - 1) * 0.5f) * Constants.DrillGap);
        if (!_hooked && _p?.Caster is { } caster) { _hooked = true; caster.HearCasts(this, OnCast); }
        Order(Call.Hold, false); _formed = Line.Count > 0; if (_formed) _t = _standFrom; foreach (var e in Line) Stiff(e);   // it begins as every drill does, already in line
        Tell?.Invoke(mutiny ? StoryDraft.DrillMutiny : StoryDraft.DrillBegin);
    }
    public EnemyAI Soldier(Vector3 at)
    {
        var e = SpawnFoe != null ? SpawnFoe("cultist", W(at), "yard") : EnemyAI.Spawn(this, "cultist", W(at), Mathf.Pi, null, "yard");
        if (e == null) return null;
        e.Target = _p; e.BlowScale = Constants.DrillBlow; e.SetMeta("role_name", "Soldier"); e.Health.Rescale(e.Health.MaxHealth * Constants.DrillHealth); e.Health.HitCap = e.Health.MaxHealth * Constants.DrillHitCap;
        var was = e.Health.SourceMultiplier;
        e.Health.SourceMultiplier = src =>
        {
            float k = Guard(e, src); if (e.Health.HitCap > 0f) e.Health.HitCap = e.Health.MaxHealth * Constants.DrillHitCap * (k > 1f ? 1f : Constants.DrillHitFront);   // however strong the arm, it takes a few
            return (was?.Invoke(src) ?? 1f) * k;
        };
        e.Health.LethalGuard = (_, _) => { Bench(e); return true; };   // nobody dies in the yard
        var board = Remiris.Art.ProxyArt.Mark(new Node3D { Name = "Board" });   // (marked, or the model swap hides it with the greybox body)
        Dress(board, new CylinderMesh { TopRadius = 0.48f, BottomRadius = 0.48f, Height = 0.06f, RadialSegments = 18 }, Vector3.Zero, BreakIn.Rough("#B08A4A", "#8A6A36"), new(90f, 0f, 0f)); Dress(board, new SphereMesh { Radius = 0.13f, Height = 0.2f, RadialSegments = 10, Rings = 5 }, new(0f, 0f, -0.04f), new StandardMaterial3D { AlbedoColor = new Color("#C79A45"), Roughness = 0.35f, Metallic = 0.7f });
        foreach (var n in board.GetChildren()) Remiris.Art.ProxyArt.Mark(n); e.AddChild(board); Shield(board, 1f, false);
        foreach (var o in Line) if (IsInstanceValid(o)) e.AddCollisionExceptionWith(o);   // they've done this often enough not to walk into each other
        Line.Add(e); return e;
    }
    /// <summary>Up in front under orders, down at the left arm otherwise.</summary>
    static void Shield(Node3D board, float k, bool up)
    {
        board.Position = board.Position.Lerp(up ? new(-0.08f, 1.16f, -0.52f) : new(-0.44f, 0.86f, -0.1f), k); board.Rotation = board.Rotation with { Y = Mathf.LerpAngle(board.Rotation.Y, up ? 0f : Mathf.Pi * 0.45f, k) };
    }
    /// <summary>What a blow counts for against a line under orders: nothing from in front, more from behind.</summary>
    public float Guard(EnemyAI e, Node src)
    {
        if (IsOut(e)) return 0f;
        if (Now == Call.Loose || src is not Node3D n || !_formed && Now == Call.Hold) return 1f;
        var from = (n.GlobalPosition - e.GlobalPosition) with { Y = 0f }; if (from.Length() < 0.05f) return 1f;
        float front = from.Normalized().Dot(Facing);
        if (front < Constants.DrillFront) return front < -0.2f ? Constants.DrillBack : 1f;
        Blocked++; if (!_toldFront) { _toldFront = true; Tell?.Invoke(StoryDraft.DrillFront); }
        return 0f;
    }
    /// <summary>Had enough: off to the bench.</summary>
    public void Bench(EnemyAI e, bool ditch = false)
    {
        if (!_out.Add(e.GetInstanceId())) return;
        int seat = _out.Count - 1;
        if (ditch) { Ditched++; if (!_toldDitch) { _toldDitch = true; Tell?.Invoke(StoryDraft.DrillDitch); } }
        e.SteerAdd = Vector3.Zero; e.Freeze_(false); e.Blind = true; e.Health.GodMode = true; e.RemoveFromGroup("enemy"); e.Sense.Reset(); e.CollisionLayer = 0;
        if (_p != null) e.AddCollisionExceptionWith(_p);
        if (ditch) { e.Freeze_(true); e.Enter(AiState.Idle); }   // sits there and thinks about it
        else { e.Enter(AiState.Idle); e.ErrandPace = 0.55f; _seat[e.GetInstanceId()] = W(new(-9f + seat * 1.5f, 0f, HalfZ - 1.5f)); }
    }

    void OnCast(Polarity pol, float charge, Vector3 end, Vector3 normal, bool hit) { if (IsInstanceValid(this) && Live) Cast(); }
    /// <summary>Powers in a drill are a foul: no more calls for a while, and everybody comes.</summary>
    public void Cast()
    {
        if (Mutiny || _foul > 0f) return;
        Fouls++; _foul = Constants.DrillFoul; Order(Call.Loose, false); _t = _foul; Tell?.Invoke(StoryDraft.DrillFoul);
    }

    // ------------------------------------------------------------------ the calls
    /// <summary>A call, from whoever has the whistle.</summary>
    public void Order(Call c, bool player)
    {
        Now = c; Calls++; _formed = false; _shoved.Clear();
        _t = c switch { Call.Loose => Constants.DrillLoose, Call.Hold => Constants.DrillFallIn + (player ? Constants.DrillHoldYours : Constants.DrillHold), _ => Constants.DrillMarch };
        _standFrom = _t - Constants.DrillFallIn;
        var up = Standing().ToList();
        if (c == Call.Hold && up.Count > 0)
        {   // they fall in where they are, facing the one the whistle points them at
            var mid = up.Aggregate(Vector3.Zero, (a, e) => a + L(e)) / up.Count; mid.Y = 0f; mid.X = Mathf.Clamp(mid.X, West + 3f, Edge - 2.4f); mid.Z = Mathf.Clamp(mid.Z, -4.5f, 6f);
            var to = ((Mutiny && !player && !CoatTaken ? CadetAt : Me) - mid) with { Y = 0f }; if (to.Length() > 0.5f) Facing = to.Normalized();
            var side = Facing.Cross(Vector3.Up).Normalized(); int i = 0;
            foreach (var e in up.OrderBy(e => (L(e) - mid).Dot(side)))
            {
                var slot = mid + side * (i++ - (up.Count - 1) * 0.5f) * Constants.DrillGap; slot.X = Mathf.Clamp(slot.X, West + 0.8f, Edge - 1f); slot.Z = Mathf.Clamp(slot.Z, -HalfZ + 0.8f, HalfZ - 1.6f);
                e.Freeze_(false); e.SteerAdd = Vector3.Zero; e.Blind = true; e.ErrandPace = 1.2f; e.RunTo(W(slot), Facing);
            }
        }
        foreach (var e in up)
        {
            if (c == Call.Loose) { e.SteerAdd = Vector3.Zero; e.Freeze_(false); e.DropErrand(); e.Blind = false; Know(e); }
            else if (c == Call.March) Stiff(e);
        }
    }
    void Stiff(EnemyAI e)
    {
        e.DropErrand(); if (e.State != AiState.Idle) e.Enter(AiState.Idle); e.Freeze_(true); e.SteerAdd = Vector3.Zero; e.SetYawForTest(Mathf.Atan2(-Facing.X, -Facing.Z));
    }
    void Know(EnemyAI e) { e.Sense.Awareness = 1f; e.Sense.LastKnown = _p.GlobalPosition; e.Sense.HasLastKnown = true; e.Sense.SinceSeen = 0f; if (e.State is not (AiState.Stunned or AiState.Staggered)) e.Enter(AiState.Chase); }
    /// <summary>One breath on a stolen whistle: a loose line falls in, a line that stands marches.</summary>
    public bool Blow()
    {
        if (!Whistle || _rest > 0f || !Live) return false;
        _rest = Constants.DrillBreath; Blown++; var next = Now == Call.Hold ? Call.March : Call.Hold; Order(next, true); Tell?.Invoke(next == Call.Hold ? StoryDraft.DrillYourHold : StoryDraft.DrillYourMarch);
        return true;
    }
    /// <summary>Close behind the captain, who only has eyes for the line.</summary>
    public bool BehindCaptain => Captain != null && Flat(Me - L(Captain)) < Constants.DrillReach && (Me - L(Captain)).Slide(Vector3.Up).Normalized().Dot(-Captain.Basis.Z) < 0.1f;

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        foreach (var e in Line) if (Up(e) && e.Errand == null && _seat.TryGetValue(e.GetInstanceId(), out var seat)) e.RunTo(seat, Vector3.Forward);   // (the blow that sent it off drops an errand)
        foreach (var e in Line) if (Up(e) && e.GetNodeOrNull<Node3D>("Board") is { } board) Shield(board, Mathf.Min(1f, d * 9f), Now != Call.Loose && !IsOut(e) && Live);
        if (_p == null || !IsInstanceValid(_p) || !Live || _p.CutsceneLock) return;
        Seconds += d; _rest -= d; _foul -= d;
        bool use = DebugUse || Input.IsActionPressed(InputActions.Use), pressed = use && !_useWas; _useWas = use; DebugUse = false;
        CaptainTick(d); Hands(pressed);
        var up = Standing().ToList();
        if (!Still || up.Count > 0) CallTick(up, d);
        foreach (var e in Line.Where(e => Up(e) && !IsOut(e) && InDitch(L(e))).ToList()) Bench(e, true);
        if (_p.Health.Current < _p.Health.MaxHealth * Constants.EncounterSparLoseAt) { _p.Health.SetCurrent(_p.Health.MaxHealth * Constants.EncounterSparLoseAt); Lost = true; End(StoryDraft.DrillLost); return; }
        if (Line.Count > 0 && !Standing().Any()) { Won = true; End(Mutiny ? StoryDraft.DrillMutinyWon : StoryDraft.DrillWon); }
    }
    void End(string words)
    {
        Live = false; Prompt?.Invoke(""); Tell?.Invoke(words);
        foreach (var e in Standing()) { e.SteerAdd = Vector3.Zero; e.Blind = true; e.DropErrand(); e.Enter(AiState.Idle); e.Freeze_(true); }
    }

    void CaptainTick(float d)
    {
        var up = Standing().ToList(); if (up.Count == 0) return;
        var to = (up.Aggregate(Vector3.Zero, (a, e) => a + L(e)) / up.Count - L(Captain)) with { Y = 0f }; if (to.Length() < 0.3f) return;
        float want = Mathf.Atan2(-to.X, -to.Z); _capYaw += Mathf.Clamp(Mathf.Wrap(want - _capYaw, -Mathf.Pi, Mathf.Pi), -1.2f * d, 1.2f * d); Captain.Rotation = new(0f, _capYaw, 0f);
    }
    void Hands(bool pressed)
    {
        string key = Remiris.UI.Keys.Bracket(InputActions.Use), prompt = "";
        if (!Whistle && BehindCaptain)
        {
            prompt = $"{key} {StoryDraft.DrillTake}";
            if (pressed) { Whistle = true; _whistle.Visible = false; _rest = 0.4f; Tell?.Invoke(StoryDraft.DrillTaken); }
        }
        else if (Whistle && _rest <= 0f) { prompt = $"{key} {(Now == Call.Hold ? StoryDraft.DrillCallMarch : StoryDraft.DrillCallHold)}"; if (pressed) Blow(); }
        Prompt?.Invoke(prompt);
    }

    void CallTick(List<EnemyAI> up, float d)
    {
        _t -= d;
        if (Now == Call.Hold && !_formed)
        {
            bool there = up.Count > 0 && up.All(e => e.Errand is { } at && Flat(at - e.GlobalPosition) < 0.75f);
            if (there || _t <= _standFrom) { _formed = true; foreach (var e in up) Stiff(e); }
        }
        if (Now == Call.March)
            foreach (var e in up)
            {
                bool dazed = e.State is AiState.Stunned or AiState.Staggered; e.SteerAdd = dazed || InDitch(L(e)) || Wary(e) ? Vector3.Zero : Facing * Constants.DrillPace;
                var gap = Me - L(e); float ahead = gap.Slide(Vector3.Up).Dot(Facing);
                if (!dazed && ahead is > 0f and < 1.25f && Flat(gap - Facing * ahead) < 0.8f && Mathf.Abs(gap.Y) < 1f && _shoved.Add(e.GetInstanceId())) { Shoved++; _p.TakeHit(Constants.DrillShove, Facing * 6f + Vector3.Up * 1.5f, e); }
            }
        if (Mutiny && !CoatTaken && up.Any(e => Now == Call.March && Flat(L(e) - CadetAt) < 1.9f || Now == Call.Hold && _formed && Flat(L(e) - CadetAt) < 1.5f) && (_coat += d) > 0.3f)
        {
            CoatTaken = true; _coatLook.Visible = true; Tell?.Invoke(StoryDraft.DrillCoat);
        }
        if (_t > 0f) return;
        // the next call. With the whistle gone the captain can shout all he likes: they wait for the whistle, then fend for themselves
        if (Whistle || _foul > 0f) { if (Now != Call.Loose) { Order(Now == Call.March ? Call.Hold : Call.Loose, Whistle); if (Whistle && Now == Call.Loose) Tell?.Invoke(StoryDraft.DrillNoCall); } else _t = 1f; return; }
        var next = Now switch { Call.Loose => Call.Hold, Call.Hold => Call.March, _ => Call.Loose };
        Order(next, false); Tell?.Invoke(next == Call.Loose ? StoryDraft.DrillCallLoose : next == Call.Hold ? Mutiny && !CoatTaken ? StoryDraft.DrillCallCoat : StoryDraft.DrillCalledHold : StoryDraft.DrillCalledMarch);
    }

    /// <summary>Story skip: the bout is over, and the player had the better of it.</summary>
    public void DebugSettle() { foreach (var e in Standing().ToList()) Bench(e); Won = true; Live = false; Prompt?.Invoke(""); }
    public override void _ExitTree() { if (_hooked && _p != null && IsInstanceValid(_p) && _p.Caster is { } caster) caster.OnCast -= OnCast; }
}
