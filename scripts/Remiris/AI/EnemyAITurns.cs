using System.Linq;
using Godot;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>v9 M1 (audit Phase A): turn-taking for Cult fights. Thralls already share one attack token. Cultists,
/// beasts and escorts circle and then come in on their own timers, which let a whole ring swing at once. A foe marked
/// TakesTurns asks before it leaves the circle: if enough others are already coming in or swinging at the same target,
/// it keeps circling a moment longer. A boss never waits, and its own attack counts as one of the turns.</summary>
public partial class EnemyAI
{
    /// <summary>Set by the campaign on the foes it spawns. Off everywhere else, so older fights keep their feel.</summary>
    public bool TakesTurns;
    public int TurnWaits { get; private set; }
    /// <summary>Most turn-taking foes seen coming in or swinging at one target at once, for tests.</summary>
    public static int TurnPeak { get; private set; }
    public static void ResetTurns() => TurnPeak = 0;

    public bool Attacking => State is AiState.Approach or AiState.Windup or AiState.Strike;

    /// <summary>Circle -> Approach gate. True = go in now.</summary>
    bool TurnFree()
    {
        if (!TakesTurns || Target?.Body == null || !IsInsideTree()) return true;
        int busy = 0;
        foreach (var n in GetTree().GetNodesInGroup("enemy"))
            if (n is EnemyAI e && e != this && IsInstanceValid(e) && e.Target == Target && e.Attacking) busy++;
        if (!AttackTickets.TryTake(this))   // v9 AI 12/04: weighted tickets per target (AI/AttackTickets.cs)
        {
            TurnWaits++;
            _cooldown = _rng.RandfRange(Constants.CultFightWaitMin, Constants.CultFightWaitMax);
            return false;
        }
        if (busy + 1 > TurnPeak) TurnPeak = busy + 1;
        return true;
    }

    /// <summary>Tests: put this foe at the end of its circle so its next tick asks for a turn.</summary>
    public void DebugCircleReady() { Enter(AiState.Circle); _cooldown = 0f; }
}
