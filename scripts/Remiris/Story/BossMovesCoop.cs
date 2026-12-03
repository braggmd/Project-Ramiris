using Godot;
using Remiris.Coop;
using Remiris.Player;

namespace Remiris.Story;

/// <summary>v9 co-op (OPTION, [DRAFT - Claude], PROTOTYPE numbers): a Keeper fights both players. Between moves it looks
/// again every CoopTuning.KeeperRetargetEvery seconds and turns to the other player when that player is nearer by more than
/// CoopTuning.KeeperRetargetMargin metres, or when its player is down. Strings it watched (the Rime Bride's echo) start over
/// on a switch. Solo nothing changes.</summary>
public partial class BossMoves
{
    float _retargetT;
    public int Switches { get; private set; }
    public PlayerController Target => _p;

    /// <summary>Turn to this player (tests, and the co-op pick).</summary>
    public void SetTarget(PlayerController p)
    {
        if (p == null || p == _p || !IsInstanceValid(p)) return;
        _p = p;
        if (Now != Step.Idle) { Now = Step.Idle; Current = null; Body?.Freeze_(false); }   // only when its player left mid-move
        Switches++;
        _swingsSeen = -1;   // the new player's swing count is its own
        _open.Clear();
    }

    void CoopPick(float d)
    {
        if (!IsInsideTree()) return;
        bool lost = _p == null || !IsInstanceValid(_p) || _p.Health == null || _p.Health.IsDead;
        if (!lost && !CoopWorld.TwoIn(GetTree())) return;
        _retargetT -= d;
        if (!lost && _retargetT > 0f) return;
        _retargetT = CoopTuning.KeeperRetargetEvery;
        var at = Body.GlobalPosition;
        var near = CoopWorld.Nearest(GetTree(), at, lost ? null : _p);
        if (near == null || near == _p) return;
        if (lost || at.DistanceTo(near.GlobalPosition) + CoopTuning.KeeperRetargetMargin < at.DistanceTo(_p.GlobalPosition)) SetTarget(near);
    }
}

/// <summary>v9 co-op split-screen polish: a Keeper fight in progress is findable (group keeper_fight) so the co-op view can
/// frame its arena and a player can drop in between its moves.</summary>
public partial class BossMoves
{
    public const string FightGroup = "keeper_fight";
    /// <summary>How far its arena reaches round it (m), for the co-op view.</summary>
    public float ArenaReach = CoopTuning.KeeperArenaRadius;
    public override void _EnterTree() => AddToGroup(FightGroup);
    public bool FightOn => Body != null && IsInstanceValid(Body) && Body.Health != null && !Body.Health.IsDead;
}
