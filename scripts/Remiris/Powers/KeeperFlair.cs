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

    /// <summary>Round 6: every Keeper and its trial twin wears the power it guards; Cassius wears the Shadow (Dawnlight's
    /// dark twin, his stolen Celestial mantle); the Celestial's three bodies wear the false moon's gold.
    /// (power, dark). [GUESS] Cassius's and the Celestial's looks are Claude's minor call.</summary>
    public static readonly System.Collections.Generic.Dictionary<string, (Polarity p, bool dark)> Looks = new()
    {
        ["keeper_cinder_warden"] = (Polarity.Thermal, false), ["trial_pyre"] = (Polarity.Thermal, false),
        ["keeper_rime_bride"] = (Polarity.Kinetic, false), ["trial_hoarfrost"] = (Polarity.Kinetic, false),
        ["keeper_linesman"] = (Polarity.Electrostatic, false), ["trial_volt"] = (Polarity.Electrostatic, false),
        ["keeper_drowned_mercy"] = (Polarity.Aqua, false), ["trial_aqua"] = (Polarity.Aqua, false),
        ["keeper_bellwright"] = (Polarity.Resonant, false), ["trial_thrum"] = (Polarity.Resonant, false),
        ["trial_draw"] = (Polarity.Gravitational, false),
        ["keeper_kings_shadow"] = (Polarity.Luminous, true), ["trial_dawnlight"] = (Polarity.Luminous, false),
        ["archon_cassius"] = (Polarity.Luminous, true),
        ["celestial_puppet"] = (Polarity.Luminous, false), ["celestial_sky"] = (Polarity.Luminous, false), ["celestial_land"] = (Polarity.Luminous, false),
    };
    public bool Dark { get; private set; }
    public bool Celestial { get; private set; }

    public static bool Wants(BossData d) => d?.Id != null && Looks.ContainsKey(d.Id);

    public static KeeperFlair Create(BossRunner r)
    {
        var (p, dark) = Looks[r.Data.Id];
        var f = new KeeperFlair { Name = "KeeperFlair", Runner = r, Body = r.Body, Power = p, Dark = dark, Celestial = r.Data.Id.StartsWith("celestial") };
        Built++;
        return f;
    }

    Color Tone => Celestial ? new Color("#F2D27A") : PowerFlair.Tint(Power, Dark);

    public override void _Ready()
    {
        Body.GetNodeOrNull<FoeFlair>("FoeFlair")?.QueueFree();
        _reformsSeen = Runner.Ward?.Reforms ?? 0;
    }

    BossMoves Moves => Runner?.Moves;
    int MaxStage => Mathf.Max(1, Runner.Data.MaxStage);
    float LevelFor(int stage) => Celestial ? 1f : Mathf.Lerp(0.4f, 1f, Mathf.Clamp((float)stage / MaxStage, 0f, 1f));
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
            Aura = BodyAura.Create(Power, LevelFor(stage), Dark);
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
        PowerFlair.Release(World, Chest, Vector3.Up, Power, k, Dark);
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
                default: WindupTell(id, Moves.Current.Kind ?? "", f); break;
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
                default: ActiveTell(id, Moves.Current.Kind ?? "", f); break;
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

    void StartDrink(float radius = -1f, string fx = "drink")
    {
        // fire runs from the burning ring along the ground into the Warden's body
        float r = radius > 0f ? radius : Constants.BossDrinkRadius;
        _drink = PowerFlair.Emitter(Power == Polarity.Thermal && !Celestial ? new Color(1f, 0.55f, 0.18f, 1f) : Tone, 120, 1.1f, 0.07f, add: true, oneShot: false, local: true);
        _drink.Name = "DrinkFire";
        var pm = (ParticleProcessMaterial)_drink.ProcessMaterial;
        pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring; pm.EmissionRingAxis = Vector3.Up;
        pm.EmissionRingRadius = r; pm.EmissionRingInnerRadius = r * 0.35f; pm.EmissionRingHeight = 0.1f;
        pm.RadialAccelMin = -r * 1.9f; pm.RadialAccelMax = -r * 1.5f; pm.Gravity = Vector3.Up * 1.2f; pm.InitialVelocityMax = 0.2f;
        pm.TangentialAccelMin = 1f; pm.TangentialAccelMax = 2f;
        _drink.Position = Vector3.Up * 0.15f;
        _drink.VisibilityAabb = new Aabb(new Vector3(-r - 1, -1, -r - 1), new Vector3(2 * r + 2, 5, 2 * r + 2));
        AddChild(_drink);
        LastFx = fx; MoveFx++;
    }

    void StartRing(float range, string fx = "veil_wind")
    {
        _ring = PowerLook.GroundRing(2f, Power == Polarity.Kinetic ? new Color("#CDE6F5") : Tone, 0.5f, out _ringMat);
        _ring.Name = fx == "veil_wind" ? "FrostRing" : "TellRing"; _ring.Position = Vector3.Up * 0.05f;
        AddChild(_ring);
        LastFx = fx; MoveFx++;
    }

    void StartLine(Vector3 f, float range, string fx = "lance_wind")
    {
        _lineMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(Power == Polarity.Kinetic ? new Color("#D8ECF7") : Tone, 0.2f), AlbedoTexture = PowerFlair.CrackTexture(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        _line = new MeshInstance3D { Name = "LanceLine", Mesh = new PlaneMesh { Size = new Vector2(0.7f, range) }, MaterialOverride = _lineMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, TopLevel = true };
        AddChild(_line);
        var me = Body.GlobalPosition;
        _line.GlobalPosition = me + f * (range * 0.5f) + Vector3.Up * 0.04f;
        _line.GlobalBasis = Basis.LookingAt(f, Vector3.Up) * new Basis(Vector3.Right, Mathf.Pi);   // the plane's length along the lance
        LastFx = fx; MoveFx++;
    }

    // ---- round 6: every other move reads by its kind (a move's own id wins above)
    static bool Is(string k, params string[] any) => any.Contains(k);
    const string Areas = "area wave surge toll double_toll sore silence eclipse arena sin_storm seal hand_of_five stampede crown pattern well horizon_fold paper_ground terrain finale";

    void WindupTell(string id, string kind, Vector3 f)
    {
        float range = Mathf.Max(1.5f, Moves.Current.Range);
        if (Is(kind, "pull", "grab", "drink_fire", "pull_down") || Is(id, "undertow", "drown_hold", "pull_down", "seal_pull", "light_drink", "grasp"))
            StartDrink(Mathf.Clamp(range, 3f, 9f), "pull_wind");                 // the world runs in toward it
        else if (Is(kind, "ranged", "beam", "lance", "whip", "bolt", "sky_tear", "projectiles", "sin_orbs", "spray", "debt_chain"))
            StartLine(f, Mathf.Clamp(range, 4f, 24f), "line_wind");              // its line marked on the floor
        else if (Areas.Split(' ').Contains(kind) || Moves.Current.Unblockable)
            StartRing(range, "ring_wind");                                         // its reach grows round its feet
        else
        {
            // a blow: a glint where the weapon will come from (the same idea as the foes' telegraph)
            if (World != null) PowerFlair.Release(World, Chest + f * 0.6f + Vector3.Up * 0.3f, f, Power, 0.3f, Dark);
            LastFx = "glint"; MoveFx++;
        }
    }

    void ActiveTell(string id, string kind, Vector3 f)
    {
        var me = Body.GlobalPosition;
        if (Is(kind, "gap_close", "rush", "stampede", "charge") || Is(id, "thrust_step", "strung_lunge", "charge"))
        {
            _trail = PowerFlair.Trail(Power, 0.8f);
            _trail.Position = Vector3.Up * 1.0f;
            Body.AddChild(_trail);
            LastFx = "trail"; MoveFx++;
        }
        else if (Is(kind, "teleport", "shadow_step", "mirror", "mirror_flight", "copy", "copy_cast", "buff", "heal", "summon", "mend", "crown") )
        {
            PowerFlair.Release(World, Chest, f, Power, 0.7f, Dark);
            LastFx = "flash"; MoveFx++;
        }
        else if (_ring != null || Areas.Split(' ').Contains(kind))
        {
            PowerFlair.Release(World, me + Vector3.Up * 0.2f, Vector3.Up, Power, 1f, Dark);
            if (Power == Polarity.Kinetic) PowerFlair.FrostCrack(World, me + Vector3.Up * 0.05f, 8);
            else if (Power == Polarity.Thermal) PowerFlair.Catch(World, me + f * 1.5f);
            LastFx = "burst"; MoveFx++;
        }
        else if (_line != null)
        {
            PowerFlair.Release(World, Chest + f * 0.8f, f, Power, 0.8f, Dark);
            LastFx = "loose"; MoveFx++;
        }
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
