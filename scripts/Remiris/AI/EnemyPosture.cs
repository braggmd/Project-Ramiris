using Godot;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.AI;

/// <summary>
/// v9 combat pass [DRAFT - Claude, PROTOTYPE numbers]: every foe has a posture meter. Weapon hits fill it (Blunt and
/// finishers most, Jab least, backstabs double), a parry fills a big share, and it drains after a short rest. Full =
/// broken: the foe reels for PostureBreakTime and takes x1.5 weapon damage; a finisher or charged heavy on a broken foe
/// is a crushing blow (x2.5) that ends the break. A hit strong enough for the foe's poise interrupts its windup (a
/// flinch). Hulks never flinch. Bars show over the head while the meter is not empty.
/// v10 RAM-12 (12/09): only elites have the meter (HasPosture: Wardens and ranks, Hulks, bosses, big bodies). Fodder has no
/// bar and never breaks; any landed blow interrupts its windup, and the grown player's weapon hits it x FodderDamageMult.
/// A scripted full-bar blow (a full PostureMax or more: Holm's shove, a tandem crush) still reels anyone.
/// </summary>
public partial class EnemyAI
{
    public float Posture { get; private set; }
    public float BrokenT { get; private set; }
    public bool PostureBroken => BrokenT > 0f;
    public int PostureBreaks { get; private set; }
    public int Flinches { get; private set; }
    public int Crushes { get; private set; }
    float _postureIdle;
    MeshInstance3D _postureBack, _postureFill;
    StandardMaterial3D _postureFillMat;

    /// <summary>Its full health: the def, or a boss file's health when a BossRunner drives it (the Cinder Warden's 1500 on a Warden body).</summary>
    /// v10 polish: an encounter's boss (scaled health, meta "boss") counts its scaled health too, so a light body standing as
    /// a fight's boss doesn't break in one string.
    float PostureHealthBase => GetNodeOrNull("BossRunner") != null || HasMeta("boss") ? Mathf.Max(Def.MaxHealth, Health?.MaxHealth ?? 0f) : Def.MaxHealth;
    public bool HeavyBody => Kind == ThrallKind.Hulk || PostureHealthBase >= 1000f;

    /// <summary>RAM-12: set per body to force the posture bar on or off (Holm's yard knight duels; null = the def's flag).</summary>
    public bool? PostureOverride;
    /// <summary>RAM-12: this foe duels (has a posture bar). Otherwise it is beat-down fodder.</summary>
    public bool HasPosture => PostureOverride ?? (Def.Posture || HeavyBody || HasMeta("boss") || GetNodeOrNull("BossRunner") != null);

    /// <summary>RAM-12: the grown player's weapon damage on this target: x FodderDamageMult on fodder, x1 on elites (a Warden
    /// x WardenGrownDamageMult),
    /// on anything that is not a foe, and for the child's Prologue.</summary>
    /// <summary>Audit 12/16: powers and foci get the same fodder bonus as weapons (never the Warden's lighter-hit factor).</summary>
    public static float FodderPowerMult(Node target, Node source) => Mathf.Max(1f, FodderDamageMult(target, source));

    public static float FodderDamageMult(Node target, Node source)
    {
        if (source is not Remiris.Player.PlayerController p || p.ChildMode) return 1f;
        if (FindAI(target) is not { } e) return 1f;
        // v10 (12/10): the grown player's blade on a Warden (not a boss body): the fight bot felled one in ~5 s at any skill;
        // its health stays (the child's Prologue counters are Oriid's numbers), the grown hit is lighter
        if (e.HasPosture) return e.Kind == ThrallKind.Warden && e.GetNodeOrNull("BossRunner") == null ? Constants.WardenGrownDamageMult : 1f;
        return LiveTuning.Get("combat.fodder_damage_mult", Constants.FodderDamageMult);
    }

    /// <summary>Posture a foe can take before it breaks (PROTOTYPE: a third of its health, kept between 40 and 400).</summary>
    public float PostureMax => Mathf.Clamp(PostureHealthBase * 0.3f, HasPosture ? Constants.ElitePostureMin : 40f, 400f) * (HeavyBody ? 1.5f : 1f);   // v10 polish: an elite's bar takes more than one string

    /// <summary>The hit size it takes to flinch this foe out of a windup (its poise). Hulks and boss-size foes: never.</summary>
    /// <summary>12/16: a scripted fight can set this body's poise (the Festival stair's Pack Hunter: a child's blade never
    /// knocks it out of a bite, only a parry or a dodge answers one) and how much break bar a blow fills.</summary>
    public float? PoiseOverride;
    public float PostureTakenMult = 1f;
    public float Poise => PoiseOverride ?? (HeavyBody ? float.MaxValue : Kind switch
    {
        ThrallKind.PackHunter => 4f,
        ThrallKind.Warden => Constants.WardenPoise,
        ThrallKind.Basic => 8f,
        _ => 9f,
    });

    /// <summary>A weapon hit's posture damage. Called by StanceCombat for every landed hit.</summary>
    public static void TakePosture(Node target, float amount, Node3D source, bool finisher, Vector3 push)
    {
        if (FindAI(target) is not { } e) return;
        e.AddPosture(amount, source, finisher, push);
    }

    /// <summary>Weapon damage multiplier on this target: broken x1.5, a finisher or heavy on a broken foe x2.5 (and the
    /// break ends).</summary>
    public static float BrokenDamageMult(Node target, bool finisher)
    {
        if (FindAI(target) is not { } e || !e.PostureBroken) return 1f;
        if (!finisher) return LiveTuning.Get("combat.posture_broken_mult", Constants.PostureBrokenDamageMult);
        e.Crushes++; e.BrokenT = 0.01f;   // the crushing blow spends the break
        if (!Remiris.Story.CombatBarks.Foe(e, "crushing_blow")) Remiris.Story.CombatBarks.Companion("crushing_blow");
        Remiris.Audio.AudioHooks.Play("finisher_crush", e.GlobalPosition);   // sound pass 12/10: the crush's own sound (was the heavy layer)
        return LiveTuning.Get("combat.posture_crush_mult", Constants.PostureCrushMult);
    }

    static EnemyAI FindAI(Node n)
    {
        for (var c = n; c != null; c = c.GetParent()) if (c is EnemyAI e) return e;
        return null;
    }

    public void AddPosture(float amount, Node3D source, bool finisher = false, Vector3 push = default)
    {
        if (State == AiState.Dead || amount <= 0f) return;
        _postureIdle = 0f;
        if (push.LengthSquared() > 0.01f && !HeavyBody) ApplyCentralImpulse(push * Mass / 75f);
        if (PostureBroken) return;
        if (!HasPosture)
        {   // fodder: no meter. A full-bar scripted blow still reels it; any landed blow knocks it out of a windup.
            if (amount >= PostureMax) { if (source is Remiris.Player.PlayerController) Remiris.Systems.Achievements.Note("guard_break"); BreakPosture(); return; }
            if (source != null && BeastTribe.Of(this)?.FrostHolds(source) == true) return;   // 12/30: a frosted Rimeback is stopped from behind
            if (source != null && !Remiris.Story.CompanionCombat.MayFlinch(source)) return;   // 12/30: a companion's plain blows stop it only now and then
            if (State == AiState.Windup && source != null) { Flinches++; React("flinch", LiveTuning.Get("combat.flinch_stagger", Constants.FlinchStagger)); }
            else if (source != null) Reel();   // fightfeel 12/16: every landed blow stops fodder for a beat
            return;
        }
        if (GuardUp && source is Remiris.Player.PlayerController gp && Fronts(gp)) amount *= Constants.DuelGuardPosture;   // 12/30: a blade on a raised guard
        float mult = Kind == ThrallKind.Warden && Stance == WardenStance.Defense ? 0.7f : 1f;   // a braced Warden soaks some
        mult *= BrutePostureMult(source) * PostureTakenMult;
        bool frost = source != null && BeastTribe.Of(this)?.FrostHolds(source) == true;
        if (frost) mult *= Constants.RimebackFrostPosture;
        mult *= RankPostureMult(source);   // a Paviser's pavise keeps its break bar from the front   // a Hulk's armoured front shrugs it off; its back and a winded Hulk take more
        if (source is Remiris.Player.PlayerController) mult *= Remiris.Systems.DifficultyRows.PostureDealtMult;   // 12/04: Easier breaks guards sooner
        Posture = Mathf.Min(PostureMax, Posture + amount * mult);
        if (Posture < PostureMax && amount * mult >= PostureMax * 0.25f) Remiris.Audio.AudioHooks.Play("posture_hit", GlobalPosition);   // sound pass 12/10: a big posture gain has its own knock
        if (Posture >= PostureMax)
        {
            if (source is Remiris.Player.PlayerController) Remiris.Systems.Achievements.Note("guard_break");   // v9 round 5
            BreakPosture(); return;
        }
        // v10 (12/10): a posture elite (not a boss) is flinched only by a hit past its poise, and not again for a while, so
        // a mashed string can't hold it in its windup for good (the fight bot never let a Warden swing)
        bool elite = GetNodeOrNull("BossRunner") == null;
        if (State == AiState.Windup && !frost && !DuelSteady && (!elite || _flinchCd <= 0f) && (amount >= Poise || finisher && !HeavyBody && !elite) && Remiris.Story.CompanionCombat.MayFlinch(source))
        {
            Flinches++;
            if (elite) _flinchCd = Constants.EliteFlinchCooldown;
            React("flinch", LiveTuning.Get("combat.flinch_stagger", Constants.FlinchStagger));
        }
    }

    /// <summary>12/29 perks: any foe's guard broke.</summary>
    public static event System.Action<EnemyAI> GuardBroke;
    void BreakPosture()
    {
        PostureBreaks++;
        float t = ReelOverride > 0f ? ReelOverride : LiveTuning.Get("combat.posture_break_time", Constants.PostureBreakTime)
            * Remiris.Systems.DifficultyRows.Current.BreakTime / Constants.PostureBreakTime;   // v9 round 5: Easier 2.6 s (difficulty.json breakTime)
        BrokenT = t;
        if (Kind != ThrallKind.Hulk) CounterOpenT = Mathf.Max(CounterOpenT, t);
        if (Kind == ThrallKind.Warden) GuardBrokenT = Mathf.Max(GuardBrokenT, t);
        React("posture broken", t);
        GuardBroke?.Invoke(this);
        Remiris.Audio.AudioHooks.Play("posture_break", GlobalPosition);   // audio thread: its own break sound
        if (!Remiris.Story.CombatBarks.Foe(this, "foe_broken")) Remiris.Story.CombatBarks.Companion("foe_broken");   // v9 combat voice
    }

    /// <summary>12/30: how far off this foe keeps while it waits its turn (0 = its def's circle). Rank-and-file casters use it.</summary>
    public float StandOff;
    float EngageNow => StandOff > 0f ? StandOff + 2.5f : Def.EngageRange;
    bool StandsCasting => StandOff > 0f && GetNodeOrNull<EnemyCaster>("EnemyCaster") is { Rooted: true };

    float _flinchCd;
    void PostureTick(float d)
    {
        if (_flinchCd > 0f) _flinchCd -= d;
        if (!HasPosture && !PostureBroken) { Posture = 0f; PostureBarTick(); return; }
        if (BrokenT > 0f)
        {
            BrokenT -= d;
            if (BrokenT <= 0f) { BrokenT = 0f; Posture = 0f; }
        }
        else if (Posture > 0f)
        {
            _postureIdle += d;
            if (_postureIdle >= Constants.PostureRegenDelay)
                Posture = Mathf.Max(0f, Posture - PostureMax * Constants.PostureRegenPerSec * PostureRegenMult * d);
        }
        PostureBarTick();
    }

    void PostureBarTick()
    {
        bool show = State != AiState.Dead && HasPosture && (Posture > 0.5f || PostureBroken);
        if (_postureBack == null)
        {
            if (!show) return;
            var back = new StandardMaterial3D { AlbedoColor = new Color(0f, 0f, 0f, 0.55f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true };
            _postureFillMat = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.78f, 0.25f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, RenderPriority = 1 };
            // v9 UI art pass: the Workshop posture plate (brass caps, centre notch) and a banded fill the colour tints
            if (Remiris.UI.UiKit.PostureBack is { } pb) { back.AlbedoTexture = pb; back.AlbedoColor = Colors.White; }
            if (Remiris.UI.UiKit.PostureFill is { } pf) _postureFillMat.AlbedoTexture = pf;
            float y = Def.Height + 0.35f;
            _postureBack = new MeshInstance3D { Name = "PostureBack", Mesh = new QuadMesh { Size = back.AlbedoTexture != null ? new Vector2(0.94f, 0.1175f) : new Vector2(0.9f, 0.09f) }, MaterialOverride = back, Position = new Vector3(0, y, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _postureFill = new MeshInstance3D { Name = "PostureFill", Mesh = new QuadMesh { Size = new Vector2(0.86f, 0.06f) }, MaterialOverride = _postureFillMat, Position = new Vector3(0, y, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(_postureBack); AddChild(_postureFill);
        }
        _postureBack.Visible = show; _postureFill.Visible = show;
        if (!show) return;
        float k = PostureBroken ? 1f : Mathf.Clamp(Posture / PostureMax, 0f, 1f);
        _postureFill.Scale = new Vector3(Mathf.Max(0.01f, k), 1f, 1f);   // shrinks toward the middle, Sekiro-style
        _postureFillMat.AlbedoColor = PostureBroken ? new Color(1f, 0.2f, 0.1f) : new Color(1f, 0.85f - 0.5f * k, 0.25f - 0.15f * k);
    }

    /// <summary>Tests: turn the foe to face a yaw (it keeps it while frozen).</summary>
    /// <summary>Takes posture off (a boss drinking fire); never below 0, and not while broken.</summary>
    /// <summary>v9 combat round 4: a boss's own reel length (Cassius 2.2 s, under his mantle 1.2 s); 0 = the usual.</summary>
    public float ReelOverride;
    /// <summary>v9 combat round 4: how fast the bar drains back when left alone (Cassius's long guard refills fast).</summary>
    public float PostureRegenMult = 1f;
    /// <summary>Breaks the bar now (a boss's scripted reel: three parries, a parried charge).</summary>
    public void ForceBreak(float reel) { if (State == AiState.Dead || PostureBroken) return; float keep = ReelOverride; ReelOverride = reel; Posture = PostureMax; BreakPosture(); ReelOverride = keep; }
    public void HealPosture(float amount) { if (!PostureBroken) Posture = Mathf.Max(0f, Posture - amount); }
    public void DebugSetPosture(float v) => Posture = Mathf.Clamp(v, 0f, PostureMax);

    public void DebugFaceYaw(float yaw) { _yaw = yaw; UpdateLook(); }

    public bool PostureBarVisible => _postureFill != null && _postureFill.Visible;
}
