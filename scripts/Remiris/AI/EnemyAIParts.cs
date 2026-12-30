using Godot;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>Combat overhaul (Oriid playtest 12/10) [DRAFT - Claude]: a foe's wounded parts. A hobbled foe moves slower; a
/// weakened weapon arm hits softer; a rocked head jerks the body back for a beat. Timers only, read by SpeedFactor and the
/// strike's damage. See <see cref="PartEffects"/>.</summary>
public partial class EnemyAI
{
    public float HobbleT { get; private set; }
    public float ArmWeakT { get; private set; }
    public int HeadRocks { get; private set; }
    public bool Hobbled => HobbleT > 0f;
    public bool ArmWeak => ArmWeakT > 0f;

    public void Hobble(float seconds) => HobbleT = Mathf.Max(HobbleT, seconds);
    public void WeakenArm(float seconds) => ArmWeakT = Mathf.Max(ArmWeakT, seconds);

    /// <summary>A blow to the head of a duelling foe: a short rock back (not a break, not out of a windup unless it is fodder).</summary>
    public void RockHead()
    {
        HeadRocks++;
        if (State is AiState.Strike or AiState.Dead or AiState.Stunned || DuelSteady) return;
        React("head_rocked", Constants.PartHeadRock);
    }

    /// <summary>Stops a swing that is winding up (a strike at the hand). True when it stopped one.</summary>
    public bool InterruptSwing()
    {
        if (State != AiState.Windup) return false;
        Flinches++;
        React("disarmed", Remiris.Tuning.LiveTuning.Get("combat.flinch_stagger", Constants.FlinchStagger));
        return true;
    }

    /// <summary>Move choice with a wound: hobbled legs rarely lunge or close gaps; a weakened weapon arm rarely throws a
    /// perilous blow (it pokes and waits instead).</summary>
    public float WoundWeight(FoeMove m)
    {
        float w = 1f;
        if (HobbleT > 0f && (m.Lunge > 0.8f || m.MinRange > 0f)) w *= Constants.WoundLungeWeight;
        if (ArmWeakT > 0f && m.Peril != Peril.None) w *= Constants.WoundPerilWeight;
        return w;
    }

    /// <summary>A weakened arm waits longer between attacks.</summary>
    float WoundSpacing => ArmWeakT > 0f ? Constants.WoundArmSpacing : 1f;

    float PartSpeedMult => HobbleT > 0f ? Constants.PartHobbleSpeed : 1f;
    float PartDamageMult => ArmWeakT > 0f ? Constants.PartArmWeakDamage : 1f;

    void PartTick(float d)
    {
        if (HobbleT > 0f) HobbleT = Mathf.Max(0f, HobbleT - d);
        if (ArmWeakT > 0f) ArmWeakT = Mathf.Max(0f, ArmWeakT - d);
    }
}
