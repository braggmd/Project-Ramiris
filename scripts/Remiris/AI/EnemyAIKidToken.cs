using System;
using Godot;
using Remiris.Audio;

namespace Remiris.AI;

/// <summary>The kid's attack token (from v5.6): only ONE Thrall attacks the kid at a time (Windup -> Strike -> Recover holds the token). A Pack
/// Hunter's bite-and-hold is exempt (it never needs the token). Others close to the kid wait at AttackTokenWaitRadius.</summary>
public static class AttackToken
{
    public static bool Enabled = true;
    public static EnemyAI Holder { get; private set; }
    public static int Taken { get; private set; }
    public static int Refused { get; private set; }
    public static int ExemptBites { get; private set; }
    /// <summary>Most Thralls seen in Windup / Strike at once against the kid (token-holders only; bites excluded) - for tests.</summary>
    public static int MaxConcurrent { get; internal set; }
    static bool Busy(EnemyAI e) => e != null && GodotObject.IsInstanceValid(e) && e.IsInsideTree() && e.State is AiState.Windup or AiState.Strike or AiState.Recover;
    public static bool Free => !Busy(Holder);
    public static bool TryTake(EnemyAI e)
    {
        if (!Enabled) return true;
        if (e?.Target?.Body != null)
        {
            bool kid = e.Target is Remiris.Player.PlayerController p && p.ChildMode;
            bool ok = TokenGrid.TryTake(e, (ulong)e.Target.Body.GetInstanceId(), kid);
            if (ok) { if (Holder != e) Taken++; Holder = e; }
            else Refused++;
            return ok;
        }
        if (Holder == e || !Busy(Holder)) { if (Holder != e) Taken++; Holder = e; return true; }
        Refused++; return false;
    }
    public static void Release(EnemyAI e) { TokenGrid.Release(e); if (Holder == e) Holder = null; }
    internal static void NoteBite() => ExemptBites++;
    public static void Reset() { Holder = null; MaxConcurrent = 0; TokenGrid.Reset(); }
}

public partial class EnemyAI
{
    /// <summary>v5.6 threat audio: fired when this enemy starts a Search (for the "searched" sting).</summary>
    public static event Action<EnemyAI> SearchStarted;
    public int TokenWaits { get; private set; }
    public bool HasToken => TokenGrid.Holds(this) || AttackToken.Holder == this;
    /// <summary>Tests: put this Thrall into its attack windup (holding the token).</summary>
    public void DebugForceWindup() => Enter(AiState.Windup);
    /// <summary>True when the next attack on the kid would be a Pack Hunter bite-and-hold (exempt from the token).</summary>
    bool BiteExempt => Kind == ThrallKind.PackHunter && Target != null && !Target.Stunned && (GrabRules.ForceBite ?? !Target.IsHeld);

    /// <summary>Chase -> Windup gate: take the token (or be exempt). False = another Thrall is attacking - wait.</summary>
    bool TakeAttackToken()
    {
        if (!Def.IsThrall) return true;
        if (Kind == ThrallKind.Warden && EliteOn && LawHolds) { TokenWaits++; return false; }   // the Pack Law: no back, no fallen
        if (HeldByDuel) { TokenWaits++; return false; }   // its Warden is dueling: the pack waits
        if (BiteExempt) { AttackToken.NoteBite(); return true; }
        if (AttackToken.TryTake(this)) return true;
        TokenWaits++;
        return false;
    }

    void OnEnterV56(AiState from, AiState s)
    {
        if (s is not (AiState.Windup or AiState.Strike or AiState.Recover)) AttackToken.Release(this);
        if (s == AiState.Search && Def.IsThrall) SearchStarted?.Invoke(this);
    }

    public override void _ExitTree() { AttackToken.Release(this); LiveBrain.Forget(this); if (EngagedGuard != null) EngagedGuard = null; }

    // ---------------------------------------------------------------- v5.6 attack crowd: guard duty
    /// <summary>A King's Guard this enemy is fighting (AttackCrowd). While set it ignores the kid, walks to the guard and
    /// trades blows; when the guard falls it goes back to its loop.</summary>
    public AttackGuard EngagedGuard { get; set; }
    public bool OnGuardDuty => EngagedGuard != null && GodotObject.IsInstanceValid(EngagedGuard) && !EngagedGuard.Fallen;
    public float GuardSwingT { get; set; }
    public int GuardBlows { get; set; }

    bool GuardDutyTick(float d, float sf)
    {
        if (EngagedGuard == null) return false;
        if (!OnGuardDuty)
        {   // the guard fell (or was removed): back to its duty
            EngagedGuard = null; Blind = false; Sense.Reset(); Enter(AiState.GiveUp);
            return false;
        }
        Blind = true;
        if (GuardSwingT > 0f) GuardSwingT -= d;
        var gp = EngagedGuard.GlobalPosition;
        var to = Flat(gp - GlobalPosition);
        if (to.Length() > StealthTuning.GuardDuelGap + 0.2f) MoveTo(gp - to.Normalized() * StealthTuning.GuardDuelGap, Def.ChaseSpeed * 0.8f * sf);
        FaceTo(gp, d);
        return true;
    }
}
