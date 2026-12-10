using Godot;
using Remiris.Characters;
using Remiris.Shared;

namespace Remiris.Player;

/// <summary>v10 job 5 (12/10, Claude DRAFT): the player's side of defeat (Story/DefeatRules). Stone on death, flesh again
/// on any respawn, and the downed state the companion pulls the player out of.</summary>
public partial class PlayerController
{
    Node _lastHitBy;
    float _downedT = -1f;
    Remiris.Story.Companion _puller;

    /// <summary>Downed and waiting for the companion's hand (Story/DefeatRules): on the ground, no input, no hits.</summary>
    public bool Downed => _downedT >= 0f;
    /// <summary>The last defeat stoned at once (a neck blow) rather than with the jerk.</summary>
    public bool LastStoneInstant { get; private set; }
    public bool IsStone => Petrify.IsStone(this);

    void WireDefeat()
    {
        Health.OnDamaged += (_, src) => _lastHitBy = src;
        Health.LethalGuard = (_, _) => Remiris.Story.DefeatRules.CatchLethal(this);
        Health.SourceMultiplier = Remiris.Story.BossRunner.OutgoingMult;   // v10 job 7: Keeper blows by the tuned multiplier
    }

    /// <summary>Death is confirmed: the body turns to stone (Oriid 12/06). A standing body jerks first; a neck blow is instant.</summary>
    void StoneOnDeath()
    {
        LastStoneInstant = Remiris.Story.DefeatRules.NeckBlow(this, _lastHitBy);
        Petrify.Stone(this, LastStoneInstant, IsOnFloor() && !LastStoneInstant ? Rig : null, Cam);
    }

    void UnStone()
    {
        Petrify.Restore(this, Rig);
        EndDowned(false);
    }

    /// <summary>The companion caught a killing blow: drop, then be pulled up.</summary>
    public void BeginDowned(Remiris.Story.Companion who)
    {
        _puller = who; _downedT = 0f;
        IFrameT = Mathf.Max(IFrameT, Constants.CompanionPullUpSeconds + 0.5f);
        Grabbed = false; StunT = 0f;
        Lock?.Release("downed");
        if (Rig != null) Rig.RotationDegrees = Rig.RotationDegrees with { X = -70f };   // on the ground
        Post("");
    }

    /// <summary>Each frame while downed: the companion comes to the player's side, then pulls them up.</summary>
    void DownedTick(float d)
    {
        if (_downedT < 0f) return;
        _downedT += d;
        IFrameT = Mathf.Max(IFrameT, 0.2f);
        Velocity = Vector3.Zero;
        if (_puller != null && IsInstanceValid(_puller))
        {
            var side = GlobalPosition + GlobalTransform.Basis.X * 0.9f;
            _puller.GlobalPosition = _puller.GlobalPosition.Lerp(side with { Y = _puller.GlobalPosition.Y }, Mathf.Min(1f, d * 6f));
        }
        if (_downedT >= Constants.CompanionPullUpSeconds) EndDowned(true);
    }

    void EndDowned(bool pulled)
    {
        if (_downedT < 0f) return;
        _downedT = -1f;
        IFrameT = Mathf.Min(IFrameT, Constants.CompanionPullUpGrace);   // a breath to get your feet, then hits land again
        if (Rig != null) Rig.RotationDegrees = Rig.RotationDegrees with { X = 0f };
        if (pulled && !Health.IsDead)
        {
            Health.Heal(Health.MaxHealth * Constants.CompanionPullUpShare);
            if (_puller != null && IsInstanceValid(_puller)) Remiris.Story.CombatBarks.Callout(_puller.Who, "pull_up", _puller);
        }
        _puller = null;
    }
}
