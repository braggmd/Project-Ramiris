using Godot;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>v9 co-op C2: a foe picks its target once and keeps it. With two players in, a foe that is not mid-swing
/// re-checks every 1.5 s and turns to the other player when that one is clearly closer, so player 2 draws foes too.</summary>
public partial class EnemyAI
{
    float _retargetT;
    public int Retargets { get; private set; }
    /// <summary>Times its player dropped out and it turned to whoever was left.</summary>
    public int LostTargets { get; private set; }

    void CoopRetarget(float d)
    {
        // v9 co-op QA: a player who dropped out is gone at once, even mid-swing; turn to whoever is left
        if (Target is Remiris.Coop.IPlayableActor && (Target.Body == null || !IsInstanceValid(Target.Body)) && Remiris.Coop.PlayableRoster.Nearest(GlobalPosition) is { } left)
        { Target = left; LostTargets++; if (State is AiState.Windup or AiState.Strike) Enter(AiState.Recover); return; }
        if (Target == null || Remiris.Coop.PlayableRoster.All.Count < 2) return;
        if (ThreatTick(d)) return;   // AI r8: the one who hurt it most, or the one kneeling to revive (EnemyAICoopThreat, CoopAi)
        _retargetT -= d;
        if (_retargetT > 0f) return;
        _retargetT = Constants.CoopRetargetEvery;
        if (State is AiState.Windup or AiState.Strike or AiState.Dead || Health.IsDead) return;
        var near = Remiris.Coop.PlayableRoster.Nearest(GlobalPosition);
        if (near == null || near.Body == null || Target.Body == null || !IsInstanceValid(Target.Body)) return;
        if (near == Target) { Spread(GlobalPosition.DistanceTo(Target.Body.GlobalPosition)); return; }
        float now = GlobalPosition.DistanceTo(Target.Body.GlobalPosition), other = GlobalPosition.DistanceTo(near.Body.GlobalPosition);
        if (!Target.ValidTargetSafe()) { Target = near; Retargets++; return; }
        // v9 co-op round 2: the nearer player wins unless that would pile one more foe onto an already crowded player
        if (other + Constants.CoopRetargetMargin < now && ThreatOf(Target.Body) < CoopAi.ThreatFloor && Crowd(near.Body) - Crowd(Target.Body) < Remiris.Coop.CoopTuning.PackSpreadExcess) { Target = near; Retargets++; }
        else Spread(now);
    }

    public int Spreads { get; private set; }

    /// <summary>v9 co-op round 2 (OPTION, PROTOTYPE numbers): a pack spreads over both players. A foe on a player who has
    /// CoopTuning.PackSpreadExcess more other foes on them than the other has turns to the other one, if that one is no more than
    /// CoopTuning.PackSpreadSlack metres farther. Once spread, the counts no longer differ enough to turn it back.</summary>
    void Spread(float now)
    {
        var mine = Target?.Body;
        if (mine == null) return;
        int onMine = Crowd(mine);
        Remiris.Coop.IPlayableActor best = null; int bestCrowd = int.MaxValue;
        foreach (var a in Remiris.Coop.PlayableRoster.All)
        {
            if (a?.Body == null || a.Body == mine || !IsInstanceValid(a.Body) || !a.ValidTarget) continue;
            if (GlobalPosition.DistanceTo(a.Body.GlobalPosition) > now + Remiris.Coop.CoopTuning.PackSpreadSlack) continue;
            int c = Crowd(a.Body);
            if (onMine - c >= Remiris.Coop.CoopTuning.PackSpreadExcess && c < bestCrowd) { best = a; bestCrowd = c; }
        }
        if (best == null) return;
        Target = best; Retargets++; Spreads++;
    }

    /// <summary>Other living foes on this body (not counting this one).</summary>
    int Crowd(Node3D body)
    {
        if (body == null || !IsInsideTree()) return 0;
        int n = 0;
        foreach (var e in GetTree().GetNodesInGroup("enemy"))
            if (e is EnemyAI ai && ai != this && IsInstanceValid(ai) && ai.Health != null && !ai.Health.IsDead && ai.Target?.Body == body) n++;
        return n;
    }
}

static class StealthTargetExt
{
    public static bool ValidTargetSafe(this IStealthTarget t) => t is Remiris.Coop.IPlayableActor p ? p.ValidTarget : t?.Body != null;
}
