using System;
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

/// <summary>12/31 [DRAFT - Claude, PROTOTYPE numbers]: the causeway across the Old Castle's pond (quest q_main_sc_3_12 "Wade's thread",
/// encounter enc_3_12). A stone road to a gatehouse on an island, an old timber span in the middle of it, a sluice wheel on the near bank.
/// A Paviser keeps the gate and gives a shield Hulk its orders.
///
/// The firm rules:
///   The span      carries a Hulk that walks. It does not carry one that runs. One beam of it always stays, wide enough for a person.
///   The Paviser   sends the Hulk running only at somebody on his side of the span. He watches the road and he hears a splash. He sees
///                 nothing that happens down on the pond's bed, and he looks back at the road when he has lost you.
///                 When the span goes he lowers his shield for a few seconds to look at the hole.
///   The water     holds a Hulk that is in it, and carries Volt to everything that stands in it, the player too.
///   The wheel     three turns empty the pond, three more fill it. With no water to hold him the Hulk walks out.
/// How a clever player uses it: get past the Hulk and let him be sent back over the span; or empty the pond and come up behind the pavise.
/// Wade is not here (fight pass: "Wade is never in this fight"). What is here is where he sits.
/// A pocket place (Story/CampaignCauseway.cs). Local axes: the near bank at +z, the gate at -z. Numbers: Constants Cause*. Tests: tag causeway.</summary>
public partial class Causeway : Node3D
{
    public const float Half = 2f, Bank = 14f, Isle = -12f, Bed = -2.2f, SpanZ = 2f, SpanHalf = 2.2f, WideX = 14f, IsleX = 6f;
    public static readonly Vector3 StartAt = new(0f, 0f, 19f), PostAt = new(0f, 0f, -9f), HulkAt = new(0f, 0f, -4.4f), WheelAt = new(9.5f, 0f, 17.5f), SeatAt = new(3.6f, 0f, -15.4f), DoorAt = new(0f, 0f, -20.4f);

    public EnemyAI Paviser { get; private set; }
    public EnemyAI Hulk { get; private set; }
    public bool Live { get; private set; }
    public bool Won { get; private set; }
    public bool Seen { get; private set; }
    public bool SpanDown { get; private set; }
    /// <summary>The Hulk is down in the pond, and the water holds him.</summary>
    public bool InPond { get; private set; }
    public bool HulkHeld => InPond && Water > 0.05f;
    /// <summary>1 full, 0 empty.</summary>
    public float Water { get; private set; } = 1f;
    public int Turns { get; private set; } = 3;
    /// <summary>The Paviser knows where the player is.</summary>
    public bool Aware { get; private set; }
    /// <summary>He has let the shield down to look at the hole where the span was.</summary>
    public bool Gaping => _gape > 0f;
    public int Orders { get; private set; }
    public int Behind { get; private set; }
    public int Shocks { get; private set; }
    public float Seconds { get; private set; }
    public Func<string, Vector3, string, EnemyAI> SpawnFoe;
    public Action<string> Tell, Prompt;
    public bool DebugUse;

    readonly System.Collections.Generic.List<StaticBody3D> _posts = new();
    PlayerController _p; StaticBody3D _span; MeshInstance3D _water; Node3D _wheel; bool _useWas, _hooked, _emptying = true, _toldSpan, _toldLost, _toldHeld, _toldFront, _hulkKnows, _atRamp; float _gape, _runYaw, _order, _lost, _hurt, _rest;

    public static Causeway Raise(Node parent, Vector3 at, PlayerController p)
    {
        var r = new Causeway { Name = "Causeway", _p = p };
        parent.AddChild(r); r.GlobalPosition = at; r.Build();
        return r;
    }
    public Vector3 W(Vector3 l) => ToGlobal(l);
    public Vector3 L(Node3D n) => ToLocal(n.GlobalPosition);
    Vector3 Me => L(_p);
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    static bool Up(EnemyAI e) => e != null && IsInstanceValid(e) && !e.Health.IsDead;
    public bool PaviserUp => Up(Paviser);
    public bool HulkUp => Up(Hulk);
    static bool OverPond(Vector3 l) => l.Z < Bank && l.Z > -24f && !(l.Z < Isle && Mathf.Abs(l.X) < IsleX);
    public static bool Down(Vector3 l) => l.Y < -0.7f && OverPond(l);
    float Surface => Mathf.Lerp(Bed - 0.1f, -0.45f, Water);
    /// <summary>In water deep enough to hear, and to carry Volt.</summary>
    public bool Wet(Vector3 l) => OverPond(l) && l.Y < Surface - 0.25f;

    // ------------------------------------------------------------------ building
    StaticBody3D Solid(string name, Vector3 size, Vector3 at, Material m, Vector3 rot = default)
    {
        var b = new StaticBody3D { Name = name, Position = at, RotationDegrees = rot }; AddChild(b);
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } }); b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = m } });
        return b;
    }
    /// <summary>A walkable slope between two points on its surface.</summary>
    void Ramp(string name, Vector3 top, Vector3 low, float wide, Material m)
    {
        var run = low - top; var b = Solid(name, new(wide, 0.4f, run.Length() + 0.3f), Vector3.Zero, m);
        var z = run.Normalized(); var x = Vector3.Up.Cross(z).Normalized(); var y = z.Cross(x); b.Transform = new Transform3D(new Basis(x, y, z), (top + low) * 0.5f - y * 0.2f);
    }
    static MeshInstance3D Dress(Node3D on, Mesh mesh, Vector3 at, Material m, Vector3 rot = default) { var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Position = at, RotationDegrees = rot }; on.AddChild(n); return n; }
    static StandardMaterial3D Plain(string c, float rough = 0.9f, float metal = 0f) => new() { AlbedoColor = new Color(c), Roughness = rough, Metallic = metal };

    void Build()
    {
        var stone = BreakIn.Rough("#8B877C", "#6C685E"); var dark = BreakIn.Rough("#5F5C56", "#46433E"); var mud = BreakIn.Rough("#4B4234", "#372F25"); var wood = BreakIn.Rough("#6B4F35", "#4E3A28"); var iron = Plain("#3A3A3E", 0.5f, 0.6f); var grass = BreakIn.Rough("#5E6446", "#474C36");
        Solid("Bank", new(WideX * 2f, 4f, 9f), new(0f, -2f, Bank + 4.5f), grass);
        Solid("Bed", new(WideX * 2f, 1f, Bank + 24f), new(0f, Bed - 0.5f, (Bank - 24f) * 0.5f), mud);
        Solid("Isle", new(IsleX * 2f, 4f, 12f), new(0f, -2f, Isle - 6f), stone);
        // the road, in two halves, and the span between them
        float a = SpanZ + SpanHalf, b = SpanZ - SpanHalf;
        Solid("RoadNear", new(Half * 2f, 3f, Bank - a), new(0f, -1.5f, (Bank + a) * 0.5f), stone); Solid("RoadFar", new(Half * 2f, 3f, b - Isle), new(0f, -1.5f, (b + Isle) * 0.5f), stone);
        _span = new StaticBody3D { Name = "Span", Position = new(0f, 0f, SpanZ) }; AddChild(_span);
        _span.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(Half * 2f, 0.24f, SpanHalf * 2f + 0.02f) }, Position = new(0f, -0.12f, 0f) });
        for (int i = 0; i < 9; i++) Dress(_span, new BoxMesh { Size = new(Half * 2f, 0.14f, 0.44f) }, new(0f, -0.07f, -SpanHalf + 0.26f + i * 0.485f), wood, new(0f, i % 3 - 1f, 0f));
        Solid("Beam", new(0.8f, 0.3f, SpanHalf * 2f + 0.4f), new(1.4f, -0.17f, SpanZ), wood);   // what always stays
        foreach (float s in new[] { -1f, 1f })
        {
            for (int i = 0; i < 5; i++) { float z = new[] { 12.5f, 8.8f, 5.2f, -2f, -6f }[i]; _posts.Add(Solid("ChainPost", new(0.24f, 0.8f, 0.24f), new(s * (Half - 0.12f), 0.4f, z), iron)); }
            Ramp("BankRamp", new(s * 6f, 0f, Bank), new(s * 6f, Bed, Bank - 8f), 3f, dark); Ramp("IsleRamp", new(s * IsleX, 0f, -16.5f), new(s * (IsleX + 7f), Bed, -16.5f), 3f, dark);
            Solid("Edge", new(1f, 9f, Bank + 34f), new(s * (WideX + 0.5f), 0.5f, -1f), dark);
            Solid("GateWall", new(IsleX - Half - 0.1f, 4.2f, 0.9f), new(s * (IsleX + Half + 0.1f) * 0.5f, 2.1f, Isle - 0.45f), stone); Dress(this, new BoxMesh { Size = new(0.9f, 1.3f, 1.1f) }, new(s * 3f, 4.8f, Isle - 0.45f), stone); Dress(this, new BoxMesh { Size = new(0.9f, 1.3f, 1.1f) }, new(s * 5.4f, 4.8f, Isle - 0.45f), stone);
            Solid("IsleRail", new(0.3f, 0.7f, 2.4f), new(s * (IsleX - 0.15f), 0.35f, -13.6f), dark);
        }
        Dress(this, new BoxMesh { Size = new(Half * 2f + 0.4f, 0.9f, 0.9f) }, new(0f, 3.75f, Isle - 0.45f), stone);
        for (int i = 0; i < 7; i++) Dress(this, new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.05f, Height = 1f, RadialSegments = 6 }, new(-1.8f + i * 0.6f, 3.1f, Isle - 0.45f), iron);   // the grate, drawn up
        Solid("BankWall", new(WideX * 2f, 5f, 1f), new(0f, 1.5f, Bank + 9.4f), dark); Solid("Back", new(WideX * 2f + 2f, 10f, 1f), new(0f, 1f, -24.5f), dark);
        // the ring tower, and a door with no handle on this side
        Solid("Tower", new(8f, 26f, 5f), new(0f, 13f, -23.4f), BreakIn.Rough("#6E6B66", "#514E4A")); foreach (float s in new[] { -1f, 1f }) Dress(this, new BoxMesh { Size = new(1.2f, 28f, 1.2f) }, new(s * 4f, 14f, -21.3f), stone);
        Dress(this, new BoxMesh { Size = new(2f, 3.2f, 0.12f) }, new(0f, 1.6f, -20.86f), Plain("#2B2622", 0.7f)); foreach (float y in new[] { 0.7f, 1.7f, 2.7f }) Dress(this, new BoxMesh { Size = new(2.02f, 0.12f, 0.14f) }, new(0f, y, -20.84f), iron);
        // where he sits: a block worn hollow, half a roll in a cloth, and the gate's list on the wall over it
        Solid("Seat", new(1.3f, 0.5f, 0.8f), SeatAt + new Vector3(0f, 0.25f, 0f), stone); Dress(this, new CylinderMesh { TopRadius = 0.36f, BottomRadius = 0.36f, Height = 0.02f, RadialSegments = 16 }, SeatAt + new Vector3(-0.2f, 0.505f, 0f), Plain("#A9A598", 0.35f));
        Dress(this, new BoxMesh { Size = new(0.4f, 0.02f, 0.34f) }, SeatAt + new Vector3(0.42f, 0.51f, 0.05f), Plain("#CFC6B0"), new(0f, 20f, 0f)); Dress(this, new SphereMesh { Radius = 0.12f, Height = 0.15f, RadialSegments = 10, Rings = 5, IsHemisphere = true }, SeatAt + new Vector3(0.42f, 0.52f, 0.05f), Plain("#B07A3E"));
        Dress(this, new BoxMesh { Size = new(0.7f, 0.95f, 0.04f) }, new(SeatAt.X, 1.75f, Isle - 0.93f), Plain("#CFC6B0")); for (int i = 0; i < 6; i++) Dress(this, new BoxMesh { Size = new(0.5f - i % 3 * 0.08f, 0.02f, 0.01f) }, new(SeatAt.X, 2.08f - i * 0.12f, Isle - 0.96f), Plain(i == 4 ? "#7A2E2A" : "#3E382E"));
        // the sluice
        Solid("SluicePost", new(0.5f, 1.3f, 0.5f), WheelAt + new Vector3(0f, 0.65f, 0f), dark);
        AddChild(_wheel = new Node3D { Position = WheelAt + new Vector3(0f, 1.25f, 0.36f) }); Dress(_wheel, new TorusMesh { InnerRadius = 0.46f, OuterRadius = 0.56f, Rings = 20, RingSegments = 6 }, Vector3.Zero, iron, new(90f, 0f, 0f)); for (int i = 0; i < 3; i++) Dress(_wheel, new BoxMesh { Size = new(1f, 0.07f, 0.07f) }, Vector3.Zero, iron, new(0f, 0f, i * 60f));
        for (int i = 0; i < 14; i++) { float z = -10f + i * 1.6f, x = (i % 2 == 0 ? -1f : 1f) * (5f + i * 37 % 8); Dress(this, new SphereMesh { Radius = 0.5f + i % 3 * 0.25f, Height = 0.7f, RadialSegments = 8, Rings = 4 }, new(x, Bed, z), dark); }
        _water = Dress(this, new BoxMesh { Size = new(WideX * 2f, 0.02f, Bank + 24f) }, new(0f, Surface, (Bank - 24f) * 0.5f), new StandardMaterial3D { AlbedoColor = new Color(0.13f, 0.17f, 0.13f, 0.86f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.16f });
        Around();
        AddChild(new OmniLight3D { Name = "Dusk", Position = new(-13f, 20f, 16f), LightColor = new Color("#FFCF9A"), LightEnergy = 4.5f, OmniRange = 64f, OmniAttenuation = 0.5f, ShadowEnabled = true });
        foreach (float s in new[] { -1f, 1f }) { Dress(this, new SphereMesh { Radius = 0.14f, Height = 0.28f }, new(s * 2.5f, 2.7f, Isle + 0.12f), new StandardMaterial3D { AlbedoColor = new Color("#BFE3E8"), EmissionEnabled = true, Emission = new Color("#9FD8E4"), EmissionEnergyMultiplier = 2.5f }); AddChild(new OmniLight3D { Position = new(s * 2.5f, 2.7f, Isle + 0.5f), LightColor = new Color("#BFE3E8"), LightEnergy = 1.2f, OmniRange = 7f }); }
    }

    /// <summary>What stands round the pond: the Old Castle's back over the wall, reeds along the edges, stones fallen from the parapet.</summary>
    void Around()
    {
        var far = BreakIn.Rough("#5A5854", "#403E3B"); var stone = BreakIn.Rough("#7C786E", "#5F5B52"); var reed = Plain("#6E6A3A"); var roof = BreakIn.Rough("#3E3A40", "#2C2A30");
        foreach (var (x, z, w, h) in new[] { (-19f, -34f, 9f, 24f), (-9.5f, -37f, 12f, 17f), (11f, -37f, 14f, 19f), (21f, -33f, 8f, 28f), (-20f, -8f, 7f, 15f), (20.5f, -2f, 8f, 13f) })
        {
            Dress(this, new BoxMesh { Size = new(w, h, 7f) }, new(x, h * 0.5f - 2f, z), far); int n = Mathf.RoundToInt(w / 2.2f); for (int i = 0; i < n; i++) Dress(this, new BoxMesh { Size = new(1.1f, 1.2f, 7.2f) }, new(x - w * 0.5f + (i + 0.5f) * w / n, h - 1.5f, z), far);
            if (h > 20f) Dress(this, new CylinderMesh { TopRadius = 0f, BottomRadius = w * 0.62f, Height = 8f, RadialSegments = 4 }, new(x, h + 2.4f, z), roof, new(0f, 45f, 0f));
            for (int i = 0; i < 3; i++) Dress(this, new BoxMesh { Size = new(0.5f, 1.6f, 7.1f) }, new(x + (i - 1) * w * 0.27f, h * 0.62f, z), Plain("#1E1C1E"));
        }
        foreach (float s in new[] { -1f, 1f }) { for (int i = 0; i < 9; i++) Dress(this, new BoxMesh { Size = new(1.3f, 0.9f, 1.8f) }, new(s * (WideX + 0.4f), 5.4f, Bank + 6f - i * 4f), stone); for (int i = 0; i < 3; i++) Dress(this, new BoxMesh { Size = new(1.6f, 6.5f, 1.4f) }, new(s * (WideX - 0.2f), 1f, 9f - i * 11f), stone, new(0f, 0f, s * 4f)); }
        var blade = new CylinderMesh { TopRadius = 0.01f, BottomRadius = 0.035f, Height = 2.6f, RadialSegments = 4, Material = reed };
        var many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = blade, InstanceCount = 220 }; var rng = new RandomNumberGenerator { Seed = 312 };
        for (int i = 0; i < 220; i++)
        {   // in clumps, along the walls and under the bank, clear of the ramps
            int k = i / 11; float s = k % 2 == 0 ? -1f : 1f; var at = k < 12 ? new Vector3(s * 13f, 0f, 9f - k * 1.9f) : new Vector3(s * (k < 16 ? 10.5f : 3.4f), 0f, 13.1f);
            many.SetInstanceTransform(i, new Transform3D(Basis.FromEuler(new(rng.RandfRange(-0.18f, 0.18f), rng.Randf() * 6f, rng.RandfRange(-0.18f, 0.18f))).Scaled(Vector3.One * rng.RandfRange(0.7f, 1.2f)), at + new Vector3(rng.RandfRange(-0.6f, 0.6f), Bed + 1.2f, rng.RandfRange(-0.6f, 0.6f))));
        }
        AddChild(new MultiMeshInstance3D { Multimesh = many });
        for (int i = 0; i < 6; i++) Dress(this, new BoxMesh { Size = new(0.9f, 0.6f, 0.7f) }, new((i % 2 == 0 ? -1f : 1f) * (3.4f + i * 0.9f), Bed + 0.2f, -8f + i * 1.4f), stone, new(i * 17f, i * 40f, 8f));
    }

    // ------------------------------------------------------------------ the fight
    public void Begin()
    {
        EnemyAI Foe(string def, Vector3 at) => SpawnFoe != null ? SpawnFoe(def, W(at), "causeway") : EnemyAI.Spawn(this, def, W(at), Mathf.Pi, null, "causeway");
        Hulk = Foe("thrall_hulk_shield", HulkAt + Vector3.Up * 0.05f); Paviser = Foe("thrall_paviser", PostAt + Vector3.Up * 0.05f);
        foreach (var e in new[] { Hulk, Paviser }) { e.Target = _p; e.SetYawForTest(Mathf.Pi); }
        foreach (var post in _posts) { Hulk.AddCollisionExceptionWith(post); Paviser.AddCollisionExceptionWith(post); }   // a chain post is no reason to stop
        Paviser.Post = W(PostAt); Paviser.AddCollisionExceptionWith(Hulk); Paviser.BlowScale = Constants.CauseBlow;
        Paviser.Health.Rescale(Paviser.Health.MaxHealth * Constants.CausePaviserHealth);
        Paviser.Health.OnDamaged += (amt, _) => { if (amt > 0f) _hurt = Constants.CauseHurt; };
        Live = true; Seconds = 0f; _order = Constants.CauseOrderFirst; Know(false); Tell?.Invoke(StoryDraft.CauseBegin);
        if (!_hooked && _p.Caster is { } caster) { _hooked = true; caster.HearCasts(this, (pol, _, end, _, hit) => { if (hit) Cast(pol, end); }); }
    }
    void Know(bool aware)
    {
        Aware = aware; if (!PaviserUp) return;
        if (aware) { Paviser.Health.HitCap = 0f; Paviser.Freeze_(false); Paviser.Blind = false; Wake(Paviser); if (BackMult != null && Paviser.Health.SourceMultiplier == BackMult) Paviser.Health.SourceMultiplier = _pavise; }
        else
        {   // eyes on the road again
            Paviser.Health.HitCap = Paviser.Health.MaxHealth * Constants.CauseBack; Paviser.Enter(AiState.Idle); Paviser.Sense.Reset(); Paviser.Blind = true; Paviser.Freeze_(true); Paviser.SetYawForTest(Mathf.Pi);
            if (Paviser.Health.SourceMultiplier != BackMult || BackMult == null) { _pavise = Paviser.Health.SourceMultiplier; Paviser.Health.SourceMultiplier = BackMult = Unwary; }
        }
    }
    Func<Node, float> BackMult, _pavise;
    /// <summary>A blow against the pavise while its bearer only has eyes for the road: a wall in front, wide open behind.</summary>
    float Unwary(Node src)
    {
        if (src is not Node3D n) return 1f;
        if (ToLocal(n.GlobalPosition).Z > L(Paviser).Z + 0.3f) { if (!_toldFront) { _toldFront = true; Tell?.Invoke(StoryDraft.CauseFront); } return Constants.PaviseFrontMult; }
        Behind++; return 100f;   // (the cap below says how much of him it takes)
    }
    void Wake(EnemyAI e) { e.Sense.Awareness = 1f; e.Sense.LastKnown = _p.GlobalPosition; e.Sense.HasLastKnown = true; e.Sense.SinceSeen = 0f; if (e.State is not (AiState.Chase or AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover or AiState.Stunned or AiState.Staggered or AiState.Dead)) e.Enter(AiState.Chase); }

    /// <summary>What a power does to the pond: Volt runs through the water.</summary>
    public void Cast(Polarity pol, Vector3 end)
    {
        if (!Live || pol != Polarity.Electrostatic || Water < 0.05f) return;
        var l = ToLocal(end); bool atHulk = HulkHeld && HulkUp && end.DistanceTo(Hulk.GlobalPosition + Vector3.Up) < 2.4f;
        if (!atHulk && !(OverPond(l) && l.Y < Surface + 0.2f)) return;
        Shocks++; Tell?.Invoke(StoryDraft.CauseVolt);
        if (HulkHeld && HulkUp) Hulk.Health.Damage(1e5f, _p);
        if (Wet(Me)) _p.TakeHit(Constants.CauseShock, Vector3.Up * 4f, this);
    }

    /// <summary>One turn of the sluice wheel. Three empty the pond, three more fill it.</summary>
    public bool Turn()
    {
        if (_rest > 0f) return false;
        _rest = Constants.CauseTurnRest; Turns += _emptying ? -1 : 1;
        if (Turns == 0) { _emptying = false; Tell?.Invoke(StoryDraft.CauseEmpty); } else if (Turns == 3) { _emptying = true; Tell?.Invoke(StoryDraft.CauseFull); }
        return true;
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        Water = Mathf.MoveToward(Water, Turns / 3f, d * Constants.CauseDrain); _water.Position = _water.Position with { Y = Surface }; _water.Visible = Water > 0.02f;
        _wheel.Rotation = new(0f, 0f, Mathf.LerpAngle(_wheel.Rotation.Z, (3 - Turns) * 1.9f, Mathf.Min(1f, d * 4f)));
        if (_p == null || !IsInstanceValid(_p) || !Live || _p.CutsceneLock) return;
        Seconds += d; _rest -= d; _hurt -= d;
        bool use = DebugUse || Input.IsActionPressed(InputActions.Use), pressed = use && !_useWas; _useWas = use; DebugUse = false;
        Hands(pressed);
        if (Won) return;
        if (PaviserUp) PaviserTick(d);
        if (HulkUp) HulkTick(d);
        if (!PaviserUp && (!HulkUp || InPond || SpanDown && (L(Hulk).Z > SpanZ) != (Me.Z > SpanZ)))
        {   // the gate is the player's. A Hulk with nobody to send it, down in the pond or across the gap, stays where it is
            if (HulkUp) HoldHulk(); Won = true; Tell?.Invoke(StoryDraft.CauseWon);
        }
    }

    // ------------------------------------------------------------------ the glimpse (12/31, Oriid's card "Glimpse him")
    /// <summary>Wade on his seat, for as long as the shot lasts. He never speaks. What he looks at [DRAFT - Claude]: his own open hand, the one
    /// that held the player's on the stair. He lets it sink, and lifts his head to the tower's door.</summary>
    public Node3D Sitting { get; private set; }
    Camera3D _shot; float _shotT;
    public bool Glimpsing => Sitting != null;
    public void GlimpseBegin()
    {
        if (Glimpsing) return;
        _shotT = 0f; AddChild(Sitting = new Node3D { Name = "WadeSeated", Position = SeatAt + new Vector3(-0.15f, 0.03f, -0.12f) }); Sitting.SetMeta("who", "Wade Merrick");   // a body looks down -Z: at the tower, the gate's wall behind him
        HumanRig.MakeNpc(Sitting, HumanRig.CastHeight("Wade Merrick", 1.86f), HumanRig.CastLook("Wade Merrick") ?? new HumanRig.Look());
        if (Sitting.GetChildren().OfType<HumanRig>().FirstOrDefault() is { } rig) rig.PoseOverlay = (r, _) =>
        {
            float up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((_shotT - Constants.GlimpseHand) / 0.9f, 0f, 1f));   // the hand sinks, the head comes up
            for (int j = 0; j < HumanRig.Joint.Count; j++) r.SetTarget(j, 0f);
            r.SetTarget(HumanRig.Joint.ThLX, 1.5f); r.SetTarget(HumanRig.Joint.ThRX, 1.42f); r.SetTarget(HumanRig.Joint.KnL, -1.45f); r.SetTarget(HumanRig.Joint.KnR, -1.35f); r.SetTarget(HumanRig.Joint.ThLZ, -0.12f); r.SetTarget(HumanRig.Joint.ThRZ, 0.12f);
            r.SetTarget(HumanRig.Joint.SpineX, -0.2f + up * 0.12f); r.SetTarget(HumanRig.Joint.HeadX, -0.5f + up * 0.5f);
            r.SetTarget(HumanRig.Joint.ShRX, 0.62f - up * 0.25f); r.SetTarget(HumanRig.Joint.ElR, 1.25f - up * 0.45f); r.SetTarget(HumanRig.Joint.ShLX, 0.45f); r.SetTarget(HumanRig.Joint.ElL, 0.75f);
            r.SetRoot(Vector3.Down * Constants.GlimpseSit, Vector3.Zero); return true;
        };
        AddChild(_shot = new Camera3D { Name = "Glimpse", Fov = 27f, Position = new(0.7f, 1.35f, -19.3f) }); _shot.LookAt(W(SeatAt + new Vector3(-0.15f, 0.95f, 0f)), Vector3.Up); _shot.MakeCurrent();
    }
    /// <summary>True while it still runs.</summary>
    public bool GlimpseTick(float d)
    {
        if (!Glimpsing) return false;
        _shotT += d; if (_shot != null) _shot.Position = new(0.7f - _shotT * 0.05f, 1.35f, -19.3f + _shotT * 0.09f);
        return _shotT < Constants.GlimpseSeconds;
    }
    public void GlimpseEnd() { if (Sitting != null) Sitting.QueueFree(); Sitting = null; if (_shot != null) _shot.QueueFree(); _shot = null; if (_p?.Cam?.Camera != null) _p.Cam.Camera.MakeCurrent(); }

    void Hands(bool pressed)
    {
        string key = Remiris.UI.Keys.Bracket(InputActions.Use), prompt = "";
        if (Flat(Me - WheelAt) < 2f && Me.Y > -0.5f) { prompt = $"{key} {(_emptying ? StoryDraft.CauseTurnOut : StoryDraft.CauseTurnIn)}"; if (pressed) Turn(); }
        else if (Won && !Seen && Flat(Me - SeatAt) < 2f) { prompt = $"{key} {StoryDraft.CauseLook}"; if (pressed) { Seen = true; prompt = ""; } }
        Prompt?.Invoke(prompt);
    }

    void PaviserTick(float d)
    {
        if (_gape > 0f)
        {   // he stands there with the shield down and looks at the hole in his road
            if ((_gape -= d) > 0f) { Paviser.SteerAdd = Vector3.Zero; return; }
            Paviser.Health.SourceMultiplier = _pavise; Know(true);
        }
        var me = Me; var at = L(Paviser);
        bool sees = !Down(me) && (me.Z > at.Z + 0.4f || Aware && Flat(me - at) < 7f), hears = Wet(me);
        if (sees || hears || _hurt > 0f) { _lost = 0f; if (!Aware) Know(true); }
        else if (Aware && (_lost += d) > Constants.CauseLose) { Know(false); if (!_toldLost) { _toldLost = true; Tell?.Invoke(StoryDraft.CauseLostYou); } }
        // he keeps the road: nothing shoves him off it
        var keep = new Vector3(Mathf.Clamp(at.X, -1.1f, 1.1f), at.Y, Mathf.Clamp(at.Z, -13.4f, SpanZ - SpanHalf - 1.2f)); if (Flat(keep - at) > 0.01f) Paviser.GlobalPosition = W(keep);
        if (!Aware) { Paviser.SetYawForTest(Mathf.Pi); if (Flat(at - PostAt) > 0.6f) Paviser.SteerAdd = ((PostAt - at) with { Y = 0f }).Normalized() * 2f; else Paviser.SteerAdd = Vector3.Zero; return; }
        Paviser.SteerAdd = Vector3.Zero; if (_lost <= 0f) Wake(Paviser);
        _order -= d;
        if (_order > 0f || !HulkUp || InPond || !OnRoad(me) || me.Z > SpanZ - SpanHalf) return;
        var to = (me - L(Hulk)) with { Y = 0f }; if (!OnRoad(L(Hulk)) || to.Length() > Constants.CauseOrderReach || Hulk.Forward.Dot(to.Normalized()) < 0.8f || !Hulk.OrderCharge()) return;   // he waits until the Hulk has turned round and is near enough
        Orders++; _order = Constants.PaviserOrderGap; _runYaw = to.Z < 0f ? 0f : Mathf.Pi; Tell?.Invoke(StoryDraft.CauseOrder); CombatBarks.Foe(Paviser, "rally");
    }
    static bool OnRoad(Vector3 l) => l.Y > -0.6f && l.Z < Bank + 1.5f && l.Z > Isle && Mathf.Abs(l.X) < Half + 0.3f;

    void HulkTick(float d)
    {
        var at = L(Hulk); var me = Me;
        if (InPond)
        {
            if (Water > 0.05f) { _atRamp = false; HoldHulk(); return; }
            // the water is gone: he walks to the near ramp and up it
            float side = at.X >= 0f ? 6f : -6f; if (Flat(at - new Vector3(side, 0f, 4.4f)) < 0.6f) _atRamp = true;
            if (at.Y < -0.4f || at.Z < Bank + 0.6f)
            {   // dead straight, as mindless things go: to the foot of the ramp, then up it
                var to = ((_atRamp ? new Vector3(side, 0f, Bank + 2f) : new(side, 0f, 4.4f)) - at) with { Y = 0f }; to = to.Normalized(); Hulk.Freeze_(true); Hulk.SteerAdd = to * Constants.CauseWade; Hulk.SetYawForTest(Mathf.Atan2(-to.X, -to.Z));
            }
            else { InPond = _atRamp = false; _toldHeld = false; Hulk.SteerAdd = Vector3.Zero; Hulk.Freeze_(false); Hulk.Blind = false; Wake(Hulk); Tell?.Invoke(StoryDraft.CauseOut); }
            return;
        }
        bool runs = Hulk.Brute == EnemyAI.BrutePhase.Charge;
        if (!SpanDown && runs && Mathf.Abs(at.Z - SpanZ) < SpanHalf - 0.3f) { BreakSpan(); return; }
        if (Down(at) || at.Y < -0.6f) { Fall(); return; }   // shoved off the edge: the pond does the rest
        Hulk.DebugChargeCooldown(9f);   // he runs when he is told to
        if (runs || Hulk.Brute == EnemyAI.BrutePhase.ChargeWind)
        {   // once he's sent he goes, straight along the road, whatever the player does next
            if (!runs) Hulk.SetYawForTest(_runYaw); if (Mathf.Abs(at.X) > 1.1f && at.Z < Bank) Hulk.GlobalPosition = W(at with { X = Mathf.Clamp(at.X, -1.1f, 1.1f) });
            Hulk.SteerAdd = Vector3.Zero; return;
        }
        bool knows = !Down(me) && (!SpanDown || me.Z > SpanZ == at.Z > SpanZ);
        if (knows != _hulkKnows || !knows && !Hulk.Blind)
        {
            _hulkKnows = knows; Hulk.Blind = !knows;
            if (knows) { Hulk.DropErrand(); Wake(Hulk); } else { Hulk.Enter(AiState.Idle); if (at.Z < Bank) Hulk.RunTo(W(at.Z > SpanZ ? new(0f, 0f, 9f) : HulkAt), Vector3.Back); }
        }
        if (knows) Wake(Hulk);
        if (Hulk.State is AiState.Stunned or AiState.Staggered) return;   // whoever knocks him over the edge has earned it
        var keep = at;
        if (at.Z < Bank + 1f && Mathf.Abs(at.X) > 1.3f) { if (at.Z > Bank - 0.5f) keep.Z = Bank + 1f; else keep.X = Mathf.Sign(at.X) * 1.3f; }
        if (Mathf.Abs(at.X) < 2.6f && at.Z < Bank) keep.X = Mathf.Clamp(at.X, -1.1f, 1.1f);
        keep.Z = Mathf.Max(keep.Z, PostAt.Z - 0.5f); if (SpanDown) keep.Z = at.Z > SpanZ ? Mathf.Max(keep.Z, SpanZ + SpanHalf + 1f) : Mathf.Min(keep.Z, SpanZ - SpanHalf - 1f);
        if (Flat(keep - at) > 0.01f) Hulk.GlobalPosition = W(keep);
        Hulk.SteerAdd = knows && !runs && at.Z > Bank && me.Z < Bank && Mathf.Abs(at.X) > 0.5f ? new(-Mathf.Sign(at.X) * 2.6f, 0f, 0f) : Vector3.Zero;   // round to the head of the road
    }

    void BreakSpan()
    {
        SpanDown = true; _span.GetChild<CollisionShape3D>(0).SetDeferred("disabled", true);
        foreach (var c in _span.GetChildren()) if (c is MeshInstance3D m) { var t = CreateTween().SetParallel(); int i = m.GetIndex(); t.TweenProperty(m, "position", new Vector3((i % 3 - 1) * 1.3f, Bed + 0.25f, m.Position.Z * 1.5f), 0.55f).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad); t.TweenProperty(m, "rotation", new Vector3(0.2f * (i % 3), i * 0.7f, 0.3f * (i % 2)), 0.55f); }
        Remiris.Audio.AudioHooks.Play("hulk_roar", Hulk.GlobalPosition); Tell?.Invoke(StoryDraft.CauseSpan); _toldSpan = true; Fall();
        if (!PaviserUp || !Aware) return;
        _gape = Constants.CauseGape; _pavise = Paviser.Health.SourceMultiplier; Paviser.Health.SourceMultiplier = _ => 1f; Paviser.Enter(AiState.Idle); Paviser.Freeze_(true);
    }
    void Fall()
    {
        InPond = true; HoldHulk(); if (SpanDown) Hulk.GlobalPosition = W(L(Hulk) with { X = -0.5f, Z = SpanZ });   // clear of both broken ends
         Hulk.Health.Damage(Hulk.Health.MaxHealth * Constants.CauseFall, null);
        if (!_toldSpan && !_toldHeld) { _toldHeld = true; Tell?.Invoke(StoryDraft.CauseHeld); }
    }
    void HoldHulk() { Hulk.DropErrand(); Hulk.SteerAdd = Vector3.Zero; Hulk.Enter(AiState.Idle); Hulk.Blind = true; Hulk.Freeze_(true); Hulk.LinearVelocity = Hulk.LinearVelocity with { X = 0f, Z = 0f }; }

    /// <summary>Story skip: the gate is open and the seat has been seen.</summary>
    public void DebugSettle() { foreach (var e in new[] { Hulk, Paviser }) if (Up(e)) e.QueueFree(); Won = Seen = true; Prompt?.Invoke(""); }
}
