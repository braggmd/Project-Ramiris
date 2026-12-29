using System;
using System.Linq;
using Godot;
using Remiris.Audio;

namespace Remiris.AI;

/// <summary>Hearing and searching (from v5.5): world-noise reactions (thrown rocks), hide-spot inspection, spotted event and placeholder
/// growl / footstep sounds. Every number is in StealthTuning.</summary>
public partial class EnemyAI
{
    /// <summary>Fired when a Thrall (or handler) starts chasing the kid it can sense (the director plays the spotted sting).</summary>
    public static event Action<EnemyAI> Spotted;
    public int NoiseInvestigations { get; private set; }
    public int NoiseIgnored { get; private set; }
    public Vector3? LastNoiseHeard { get; private set; }
    public HideSpot InspectTarget { get; private set; }
    public bool InspectLooking { get; private set; }
    public float InspectT { get; private set; }
    public int InspectionsPicked { get; private set; }
    public int InspectionsCleared { get; private set; }
    public int InspectFinds { get; private set; }
    public int Growls { get; private set; }
    public int Steps { get; private set; }
    public static int TotalSteps { get; private set; }
    Vector3 _inspectStand;
    float _inspectCd, _growlCd, _stepT;

    /// <summary>A world noise (rock impact). Oriid (v5.5): the enemy travels to the noise point, searches ~4 s looking back
    /// and forth round it, then returns to its task. Applies to every Thrall type AND the cult handlers; a leashed Hulk only
    /// goes if the point is inside its leash. Busy (chasing / attacking / staggered) = no.</summary>
    public bool HearNoise(Vector3 at, float radius, string kind)
    {
        if (Def == null || (!Def.IsThrall && !IsHandler && !HearsAsGrown) || State == AiState.Dead || Dormant || _frozenByDirector || Blind || Holding) return false;
        if (Flat(at - GlobalPosition).Length() > radius * Def.HearingMult) return false;
        if (Kind == ThrallKind.Hulk && Leashed && Flat(at - ChainedTo.GlobalPosition).Length() > StealthTuning.HulkLeashRadius) { NoiseIgnored++; return false; }
        if (State is AiState.Chase or AiState.Windup or AiState.Strike or AiState.Recover or AiState.Stunned or AiState.Staggered or AiState.Circle or AiState.Approach) return false;
        Sense.LastKnown = at; Sense.HasLastKnown = true;
        Sense.Awareness = Mathf.Clamp(Mathf.Max(Sense.Awareness, Def.SuspiciousAt + 0.05f), 0f, 0.95f);
        if (Def.IsThrall) { Enter(AiState.Search); _moveTarget = at; }
        NoiseActive = true; NoisePhase = 0; NoiseT = 0f; _noiseTravel = 0f; _noiseAt = at;
        NoiseInvestigations++; LastNoiseHeard = at;
        return true;
    }

    /// <summary>Noise investigation in progress (travel = phase 0, look round = phase 1).</summary>
    public bool NoiseActive { get; private set; }
    public int NoisePhase { get; private set; }
    public float NoiseT { get; private set; }
    public int NoiseSearchesDone { get; private set; }
    public float NoiseYawSpread { get; private set; }
    Vector3 _noiseAt; float _noiseTravel, _noiseYaw0, _noiseYawMin, _noiseYawMax;

    /// <summary>True = handled the frame. Ends early (returns false) when the Thrall sees the kid / starts a pull-out.</summary>
    bool NoiseTick(float d, float sf)
    {
        if (!NoiseActive) return false;
        if (Def.IsThrall && State != AiState.Search) { NoiseActive = false; return false; }
        if (Sense.Awareness >= 1f && Sense.Sees || PullingOut) { NoiseActive = false; return false; }
        if (InspectTarget != null && InspectTick(d, sf)) return true;
        if (Def.IsThrall && State != AiState.Search) { NoiseActive = false; return true; }   // the inspection found the kid -> chase
        if (NoisePhase == 0)
        {
            if (Flat(_noiseAt - GlobalPosition).Length() > 1.0f && _noiseTravel < 12f)
            {
                _noiseTravel += d;
                MoveTo(_noiseAt, Def.SearchSpeed * sf);
                return true;
            }
            NoisePhase = 1; NoiseT = 0f; _noiseYaw0 = _yaw; _noiseYawMin = _noiseYawMax = _yaw;
        }
        NoiseT += d;
        _yaw = _noiseYaw0 + Mathf.Sin(NoiseT * StealthTuning.NoiseLookRate) * StealthTuning.NoiseLookArc;   // looks back and forth
        _noiseYawMin = Mathf.Min(_noiseYawMin, _yaw); _noiseYawMax = Mathf.Max(_noiseYawMax, _yaw);
        NoiseYawSpread = _noiseYawMax - _noiseYawMin;
        if (NoiseT >= StealthTuning.RockSearchTime)
        {   // back to its task: followers re-join their lead, loopers walk back to the loop, posts return to the post
            NoiseActive = false; NoiseSearchesDone++;
            Sense.Awareness = 0f;
            if (Def.IsThrall)
            {
                if (Lead != null && IsInstanceValid(Lead)) Enter(AiState.Patrol);
                else if (Loop.Count > 0) Enter(AiState.GiveUp);
                else Enter(AiState.Idle);
            }
        }
        return true;
    }

    /// <summary>On entering Search: maybe check the hide spot nearest the noise (InspectChance; ForceInspect overrides).</summary>
    void PickInspect(Vector3 heardAt)
    {
        if (Def == null || !Def.IsThrall || IsHandler || _inspectCd > 0f || InspectTarget != null) return;
        if (!StealthTuning.AllThrallsInspect && Kind == ThrallKind.Hulk) return;
        var others = GetTree()?.GetNodesInGroup("enemy").OfType<EnemyAI>().Where(e => e != this && IsInstanceValid(e)).Select(e => e.InspectTarget).ToHashSet();
        var h = HideSpot.All.Where(x => IsInstanceValid(x) && x.IsInsideTree() && Flat(x.GlobalPosition - heardAt).Length() <= StealthTuning.InspectNoiseRadius && (others == null || !others.Contains(x)))
            .OrderBy(x => Flat(x.GlobalPosition - heardAt).Length()).FirstOrDefault();
        if (h == null) return;
        bool roll = StealthTuning.ForceInspect ?? (_rng.Randf() < StealthTuning.InspectChance);
        if (!roll) { _inspectCd = StealthTuning.InspectCooldown * 0.5f; return; }
        InspectTarget = h; InspectLooking = false; InspectT = 0f; InspectionsPicked++;
        var away = Flat(GlobalPosition - h.GlobalPosition);
        if (away.LengthSquared() < 0.01f) away = Vector3.Back;
        _inspectStand = h.GlobalPosition + away.Normalized() * StealthTuning.InspectStandOff;
    }

    void EndInspect(bool cooldown = true)
    {
        if (InspectTarget != null && cooldown) _inspectCd = StealthTuning.InspectCooldown;
        InspectTarget = null; InspectLooking = false; InspectT = 0f;
    }

    /// <summary>Search-state inspection. True = it handled the frame. v5.5.1: tension only - it never finds a hidden kid
    /// (was: found: the Thrall treats it as a seen hide (pull-out lunge = a hit).</summary>
    bool InspectTick(float d, float sf)
    {
        if (InspectTarget == null) return false;
        if (!IsInstanceValid(InspectTarget) || !InspectTarget.IsInsideTree()) { EndInspect(false); return false; }
        var hp = InspectTarget.GlobalPosition;
        if (!InspectLooking)
        {
            if (Flat(_inspectStand - GlobalPosition).Length() > 0.55f && StateTime < 12f) { MoveTo(_inspectStand, Def.SearchSpeed * sf); return true; }
            InspectLooking = true; InspectT = 0f;
            AudioHooks.Play("thrall_sniff", GlobalPosition);
        }
        FaceTo(hp, d);
        InspectT += d;
        // v5.5.1 canon: a noise-driven check never finds the hidden kid (only a Thrall that SAW the kid hide pulls them out,
        // through Sense.SawHide). InspectFinds stays 0 - kept for the tests / debug.
        if (InspectT >= StealthTuning.InspectTime) { InspectionsCleared++; EndInspect(); }
        return true;
    }

    void OnEnterV55(AiState from, AiState s)
    {
        if (s != AiState.Search) { EndInspect(false); if (Def != null && Def.IsThrall) NoiseActive = false; }
        // inspect only a Search that started from a sound (a rock, the kid's noise); a Search after losing sight in a chase
        // relies on "saw you hide" memory instead
        if (s == AiState.Search && from is not (AiState.Chase or AiState.Windup or AiState.Strike or AiState.Recover or AiState.Circle or AiState.Approach))
            PickInspect(_moveTarget);
        if (s == AiState.Chase && from is not (AiState.Chase or AiState.Windup or AiState.Strike or AiState.Recover or AiState.Circle or AiState.Approach or AiState.Staggered or AiState.Stunned))
        {
            if (Def.IsThrall && _growlCd <= 0f) { Growls++; _growlCd = StealthTuning.ThrallGrowlCooldown; AudioHooks.Play(Kind == ThrallKind.Hulk ? "hulk_roar" : "thrall_growl", GlobalPosition); }
            Spotted?.Invoke(this);
        }
        if (s == AiState.Windup && Def.IsThrall) AudioHooks.Play(Kind == ThrallKind.Hulk ? "hulk_roar" : "thrall_snarl", GlobalPosition);
    }

    /// <summary>v5.5.1: seconds left in which a blade hit is a counter-kill (after a parry).</summary>
    public float CounterOpenT { get; set; }
    void TickV55(float d)
    {
        if (CounterOpenT > 0f) CounterOpenT -= d;
        BlockFlashTick(d);
        if (_inspectCd > 0f) _inspectCd -= d;
        if (_growlCd > 0f) _growlCd -= d;
        if (Def == null || !Def.IsThrall || Dormant || State == AiState.Dead) return;
        float sp = Flat(LinearVelocity).Length();
        if (sp < 0.8f || Target == null || !IsInstanceValid(Target.Body)) { _stepT = 0f; return; }
        if (Flat(Target.Body.GlobalPosition - GlobalPosition).Length() > StealthTuning.ThrallSoundRange) return;
        _stepT -= d * Mathf.Clamp(sp / 3f, 0.6f, 2.2f);
        if (_stepT <= 0f)
        {
            _stepT = StealthTuning.ThrallStepInterval;
            Steps++; TotalSteps++;
            AudioHooks.Play(Kind == ThrallKind.Hulk ? "hulk_step" : "thrall_step", GlobalPosition);
        }
    }
}

public partial class EnemyAI
{
    public int BladeStruckCount { get; private set; }
    bool _lostSight;
    public int LostSightSearches { get; private set; }
    public Vector3 SearchTarget => _moveTarget;
    public int ParriedCount { get; private set; }
    public int SpellBlocks { get; private set; }
    public float BlockFlashT { get; private set; }
    MeshInstance3D _blockFlash;
    /// <summary>v5.5 (Oriid): a Warden in Defense negates low-level spells (cast below WardenSpellBlockCharge = quick casts,
    /// with a block flash); charged casts get through at WardenChargedSpellMult. Melee in Defense: WardenDefenseDamageMult.</summary>
    float WardenIncoming()
    {
        if (Stance != WardenStance.Defense || GuardBrokenT > 0f) return 1f;   // v5.6: Defense is broken for the parry stun
        var ch = Remiris.Field.PolarityCaster.SpellCharge;
        if (ch == null) return StealthTuning.WardenDefenseDamageMult;
        if (ch.Value < StealthTuning.WardenSpellBlockCharge) { SpellBlocks++; FlashBlock(); return 0f; }
        return StealthTuning.WardenChargedSpellMult;
    }
    void FlashBlock()
    {
        BlockFlashT = 0.25f;
        AudioHooks.Play("spell_block", GlobalPosition);
        if (_blockFlash == null)
        {
            _blockFlash = new MeshInstance3D
            {
                Name = "SpellBlockFlash",
                Mesh = new SphereMesh { Radius = 0.9f, Height = 1.8f },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color(0.75f, 0.9f, 1f, 0.4f),
                    EmissionEnabled = true,
                    Emission = new Color(0.7f, 0.9f, 1f),
                    EmissionEnergyMultiplier = 1.2f,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
                }
            };
            _blockFlash.Position = new Vector3(0, 1.0f, -0.3f);
            AddChild(_blockFlash);
        }
        _blockFlash.Visible = true;
    }
    /// <summary>Screenshots: keep the block flash up for a while.</summary>
    public void DebugHoldBlockFlash(float t) { FlashBlock(); BlockFlashT = t; }
    public bool BlockFlashVisible => _blockFlash != null && _blockFlash.Visible;
    void BlockFlashTick(float d)
    {
        if (BlockFlashT <= 0f) return;
        BlockFlashT -= d;
        if (BlockFlashT <= 0f && _blockFlash != null) _blockFlash.Visible = false;
    }

    /// <summary>12/29: thrown through the air by a pull (Gather In), off its feet for a moment.</summary>
    public void Hauled(Vector3 velocity, float seconds)
    {
        if (State == AiState.Dead) return;
        React("hauled", seconds);
        Sleeping = false; LinearVelocity = velocity;
    }

    /// <summary>12/16: a plain blade cut neither staggers nor shoves this body (a parry and its counter still do).</summary>
    public bool BladeProof;
    /// <summary>v5.5: hit by the kid's short blade - a short stagger and a shove back (not called for Hulks).</summary>
    public void BladeStruck(Vector3 push, float stagger)
    {
        if (State == AiState.Dead) return;
        BladeStruckCount++;
        if (BladeProof) { LastReaction = "blade"; return; }   // 12/16: the stair's Pack Hunter shrugs off a child's plain cut
        React("blade", stagger);
        LinearVelocity = new Vector3(push.X, 1f, push.Z);
    }
    /// <summary>v5.5: the kid parried this Thrall's lunge - a long stagger (open to blade hits).</summary>
    public void Parried(float stagger)
    {
        if (State == AiState.Dead) return;
        ParriedCount++;
        AddPosture(PostureMax * Remiris.Shared.Constants.PostureParryShare, null);   // v9 combat pass: a parry rocks the foe's posture
        if (State == AiState.Dead || PostureBroken) return;
        if (Kind == ThrallKind.Warden) { GuardBrokenT = StealthTuning.WardenGuardBreakTime; if (Stance != WardenStance.Offense) { Stance = WardenStance.Offense; UpdateLook(); } }   // v5.6: the parry breaks Defense for the stun
        if (Kind != ThrallKind.Hulk) CounterOpenT = stagger;   // v5.5.1: open to the counter-kill while stunned   // v5.5.1: a parry breaks its guard
        if (Def.Id == "cultist") { stagger *= Remiris.Shared.Constants.CultistParryReel; CounterOpenT = stagger; CultistReels++; }   // 12/04 counters pass: the Cultist's counter is the parry
        React("parried", stagger);
    }
    public int CultistReels { get; private set; }
    /// <summary>v5.5 tutorial: driven off - turns away and is removed shortly after.</summary>
    public void DrivenOff()
    {
        Blind = true; Sense.Reset();
        React("driven off", 1.2f);
    }
}
