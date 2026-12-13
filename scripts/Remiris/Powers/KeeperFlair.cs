using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Field;

/// <summary>
/// 12/13 power flair, round 5: the labyrinth Keepers wear the power they guard, and their big moves read. Pyre's Cinder
/// Warden and Hoarfrost's Rime Bride first (the rest fall back to nothing new). A child of the boss body, driven by its
/// <see cref="BossMoves"/> (stage and move steps) and <see cref="BossRunner"/> (ward re-forms):
///   Aura     the power's body aura (<see cref="BodyAura"/>), one depth deeper with each fight stage (Spill .. Brim), and a
///            peak flash at the chest when the stage turns or the ward re-forms
///   Cinder Warden  drink_fire: fire runs along the ground from the burning ring into its body; lamp_slam: a burst where it
///            lands; cinder_rush: a fire trail streams behind it and is left burning out; brazier_relight: a flare at
///            every brazier it relights
///   Rime Bride  frost_veil: a frost ring gathers round her feet and cracks out; ice_lance: a cold line runs out along the
///            lance, then the floor cracks along it; mirror_step / copy_cast: a cold flash as her double moves
/// The boss body's ordinary FoeFlair is replaced by this (no crimson thrall embers on the Rime Bride).
/// Budget: the aura (at most 4 draws) plus one move effect at a time (1-3 draws, short); no lights except the shared
/// release flash (none on Deck). Sizes PROTOTYPE [GUESS], by eye.
/// </summary>
public partial class KeeperFlair : Node3D
{
    public static int Built { get; private set; }
    public static int MoveFx { get; private set; }
    public BossRunner Runner { get; private set; }
    public EnemyAI Body { get; private set; }
    public Polarity Power { get; private set; }
    public BodyAura Aura { get; private set; }
    public int StageShown { get; private set; } = -1;
    public string LastFx { get; private set; } = "";
    public Node3D Trail => _trail;

    BossMoves.Step _was = BossMoves.Step.Idle;
    string _wasMove = "";
    GpuParticles3D _drink;
    MeshInstance3D _ring, _line;
    StandardMaterial3D _ringMat, _lineMat;
    Node3D _trail;
    float _stepT;
    int _reformsSeen;

    public static bool Wants(BossData d) => d?.Id is "keeper_cinder_warden" or "keeper_rime_bride";

    public static KeeperFlair Create(BossRunner r)
    {
        var f = new KeeperFlair { Name = "KeeperFlair", Runner = r, Body = r.Body, Power = r.Data.Id == "keeper_rime_bride" ? Polarity.Kinetic : Polarity.Thermal };
        Built++;
        return f;
    }

    public override void _Ready()
    {
        Body.GetNodeOrNull<FoeFlair>("FoeFlair")?.QueueFree();
        _reformsSeen = Runner.Ward?.Reforms ?? 0;
    }

    BossMoves Moves => Runner?.Moves;
    int MaxStage => Mathf.Max(1, Runner.Data.MaxStage);
    float LevelFor(int stage) => Mathf.Lerp(0.4f, 1f, Mathf.Clamp((float)stage / MaxStage, 0f, 1f));
    Vector3 Chest => Body.GlobalPosition + Vector3.Up * 1.4f;
    Node World => Body.GetParent();

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        if (Body == null || !IsInstanceValid(Body) || Runner == null || !IsInstanceValid(Runner)) { QueueFree(); return; }
        bool dead = Body.State == AiState.Dead || (Body.Health?.IsDead ?? false);
        if (dead) { Aura?.FadeOut(1.2f); Aura = null; StopMove(); SetProcess(false); return; }

        // the aura deepens with each stage; the turn of a stage (and a ward re-forming) peaks with a flash
        int stage = Moves?.Stage ?? 0;
        if (stage != StageShown)
        {
            bool first = StageShown < 0;
            StageShown = stage;
            Aura?.FadeOut(0.4f);
            Aura = BodyAura.Create(Power, LevelFor(stage));
            Body.AddChild(Aura);
            if (!first) Peak(1f);
        }
        int reforms = Runner.Ward?.Reforms ?? 0;
        if (reforms > _reformsSeen) { _reformsSeen = reforms; Peak(0.7f); }

        // move steps
        var now = Moves?.Now ?? BossMoves.Step.Idle;
        string id = Moves?.Current?.Id ?? "";
        if (now != _was || id != _wasMove)
        {
            OnStep(_was, _wasMove, now, id);
            _was = now; _wasMove = id; _stepT = 0f;
        }
        _stepT += dt;
        Tick(now, id, dt);
    }

    void Peak(float k)
    {
        if (World == null) return;
        PowerFlair.Release(World, Chest, Vector3.Up, Power, k);
        LastFx = "peak"; MoveFx++;
    }

    void OnStep(BossMoves.Step was, string wasId, BossMoves.Step now, string id)
    {
        // leaving a move: let go of what it made
        if (now == BossMoves.Step.Idle || id != wasId || now == BossMoves.Step.Recover) StopMove();
        var f = Body.Forward; f.Y = 0f; f = f.LengthSquared() > 0.01f ? f.Normalized() : Vector3.Forward;
        var me = Body.GlobalPosition;
        if (now == BossMoves.Step.Windup)
        {
            switch (id)
            {
                case "drink_fire": StartDrink(); break;
                case "frost_veil": StartRing(Moves.Current.Range); break;
                case "ice_lance": StartLine(f, Moves.Current.Range); break;
            }
        }
        else if (now == BossMoves.Step.Active)
        {
            switch (id)
            {
                case "lamp_slam":
                    {
                        var at = me + f * Mathf.Min(2f, Moves.Current.Range * 0.6f) + Vector3.Up * 0.1f;
                        PowerFlair.Release(World, at, Vector3.Up, Polarity.Thermal, 1f);
                        PowerFlair.Catch(World, at);
                        LastFx = "slam"; MoveFx++;
                        break;
                    }
                case "cinder_rush":
                    _trail = PowerFlair.Trail(Polarity.Thermal, 0.9f);
                    _trail.Position = Vector3.Up * 1.0f;
                    Body.AddChild(_trail);
                    LastFx = "rush"; MoveFx++;
                    break;
                case "brazier_relight":
                    foreach (var b in Runner.Braziers.Where(b => IsInstanceValid(b))) PowerFlair.Catch(World, b.GlobalPosition + Vector3.Up * 0.8f);
                    LastFx = "relight"; MoveFx++;
                    break;
                case "frost_veil":
                    PowerFlair.FrostCrack(World, me + Vector3.Up * 0.05f, 10);
                    LastFx = "veil"; MoveFx++;
                    break;
                case "ice_lance":
                    for (int i = 1; i <= 3; i++) PowerFlair.FrostCrack(World, me + f * (Moves.Current.Range * i / 3.2f) + Vector3.Up * 0.05f, 4);
                    LastFx = "lance"; MoveFx++;
                    break;
                case "mirror_step":
                case "copy_cast":
                    PowerFlair.Release(World, Chest, f, Polarity.Kinetic, 0.6f);
                    LastFx = "double"; MoveFx++;
                    break;
            }
        }
    }

    void Tick(BossMoves.Step now, string id, float dt)
    {
        float wind = Moves?.Current?.Windup ?? 1f;
        float k = now == BossMoves.Step.Windup ? Mathf.Clamp(_stepT / Mathf.Max(0.1f, wind), 0f, 1f) : now == BossMoves.Step.Active ? 1f : 0f;
        if (Aura != null && IsInstanceValid(Aura) && !Aura.Fading)
            Aura.Strength = now == BossMoves.Step.Windup ? 1f + 0.3f * k : 1f;   // the aura swells into a big move
        if (_ring != null)
        {
            float r = Mathf.Lerp(0.6f, Moves?.Current?.Range ?? 3f, Mathf.SmoothStep(0f, 1f, k));
            _ring.Scale = new Vector3(r, 1f, r);
            _ringMat.AlbedoColor = new Color(_ringMat.AlbedoColor, 0.65f * Mathf.Max(k, 0.2f));
        }
        if (_line != null) _lineMat.AlbedoColor = new Color(_lineMat.AlbedoColor, 0.6f * Mathf.Max(k, 0.15f));
    }

    void StartDrink()
    {
        // fire runs from the burning ring along the ground into the Warden's body
        float r = Constants.BossDrinkRadius;
        _drink = PowerFlair.Emitter(new Color(1f, 0.55f, 0.18f, 1f), 120, 1.1f, 0.07f, add: true, oneShot: false, local: true);
        _drink.Name = "DrinkFire";
        var pm = (ParticleProcessMaterial)_drink.ProcessMaterial;
        pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring; pm.EmissionRingAxis = Vector3.Up;
        pm.EmissionRingRadius = r; pm.EmissionRingInnerRadius = r * 0.35f; pm.EmissionRingHeight = 0.1f;
        pm.RadialAccelMin = -r * 1.9f; pm.RadialAccelMax = -r * 1.5f; pm.Gravity = Vector3.Up * 1.2f; pm.InitialVelocityMax = 0.2f;
        pm.TangentialAccelMin = 1f; pm.TangentialAccelMax = 2f;
        _drink.Position = Vector3.Up * 0.15f;
        _drink.VisibilityAabb = new Aabb(new Vector3(-r - 1, -1, -r - 1), new Vector3(2 * r + 2, 5, 2 * r + 2));
        AddChild(_drink);
        LastFx = "drink"; MoveFx++;
    }

    void StartRing(float range)
    {
        _ring = PowerLook.GroundRing(2f, new Color("#CDE6F5"), 0.5f, out _ringMat);
        _ring.Name = "FrostRing"; _ring.Position = Vector3.Up * 0.05f;
        AddChild(_ring);
        LastFx = "veil_wind"; MoveFx++;
    }

    void StartLine(Vector3 f, float range)
    {
        _lineMat = new StandardMaterial3D
        {
            AlbedoColor = new Color("#D8ECF7", 0.2f), AlbedoTexture = PowerFlair.CrackTexture(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        _line = new MeshInstance3D { Name = "LanceLine", Mesh = new PlaneMesh { Size = new Vector2(0.7f, range) }, MaterialOverride = _lineMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, TopLevel = true };
        AddChild(_line);
        var me = Body.GlobalPosition;
        _line.GlobalPosition = me + f * (range * 0.5f) + Vector3.Up * 0.04f;
        _line.GlobalBasis = Basis.LookingAt(f, Vector3.Up) * new Basis(Vector3.Right, Mathf.Pi);   // the plane's length along the lance
        LastFx = "lance_wind"; MoveFx++;
    }

    void StopMove()
    {
        if (_drink != null && IsInstanceValid(_drink)) { _drink.Emitting = false; var d = _drink; GetTree().CreateTimer(1.2f).Timeout += () => { if (IsInstanceValid(d)) d.QueueFree(); }; }
        _drink = null;
        if (_ring != null && IsInstanceValid(_ring)) _ring.QueueFree();
        _ring = null;
        if (_line != null && IsInstanceValid(_line)) _line.QueueFree();
        _line = null;
        if (_trail != null && IsInstanceValid(_trail)) PowerFlair.Leave(_trail);   // the rush's fire is left burning out behind it
        _trail = null;
    }
}
