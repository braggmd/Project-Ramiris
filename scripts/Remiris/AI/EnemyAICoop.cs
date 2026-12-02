using Godot;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>v9 co-op C2: a foe picks its target once and keeps it. With two players in, a foe that is not mid-swing
/// re-checks every 1.5 s and turns to the other player when that one is clearly closer, so player 2 draws foes too.</summary>
public partial class EnemyAI
{
    float _retargetT;
    public int Retargets { get; private set; }

    void CoopRetarget(float d)
    {
        if (Target == null || Remiris.Coop.PlayableRoster.All.Count < 2) return;
        _retargetT -= d;
        if (_retargetT > 0f) return;
        _retargetT = Constants.CoopRetargetEvery;
        if (State is AiState.Windup or AiState.Strike or AiState.Dead || Health.IsDead) return;
        var near = Remiris.Coop.PlayableRoster.Nearest(GlobalPosition);
        if (near == null || near == Target || near.Body == null || Target.Body == null || !IsInstanceValid(Target.Body)) return;
        float now = GlobalPosition.DistanceTo(Target.Body.GlobalPosition), other = GlobalPosition.DistanceTo(near.Body.GlobalPosition);
        if (other + Constants.CoopRetargetMargin < now || !Target.ValidTargetSafe()) { Target = near; Retargets++; }
    }
}

static class StealthTargetExt
{
    public static bool ValidTargetSafe(this IStealthTarget t) => t is Remiris.Coop.IPlayableActor p ? p.ValidTarget : t?.Body != null;
}
