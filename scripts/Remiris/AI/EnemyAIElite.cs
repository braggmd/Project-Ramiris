using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>
/// Oriid 12/03-04: Wardens act as proud squad leaders ("leaders, honour, sees humans like elites do"; card: Wardens keep a
/// mind, the thralls they lead stay mindless puppets) [DRAFT - Claude, PROTOTYPE numbers in Constants]. Against the grown
/// player (the child's Prologue Warden is unchanged):
///   Leader     on first sight it calls its pack in (rally) and challenges the player; slipping its Hulk's chain is a rally too.
///   Contempt   it mocks a player who is down or under a quarter health.
///   Honour     two parries in a row, or its guard broken, earn its respect: it calls the pack off and duels the player
///              alone for a while (the pack circles and waits).
///   Rage       under half health (once a fight) it ends any duel, sets the pack loose, slips its Hulk, and goes berserk:
///              a roaring rush (a perilous thrust) and faster, harder blows for the rest of the fight.
/// Its pack breaking when it falls is the Morale link (thralls never flee).
/// </summary>
public partial class EnemyAI
{
    public bool EliteOn => Kind == ThrallKind.Warden && Target?.Body is Remiris.Player.PlayerController p && !p.ChildMode;
    public bool Dueling => _duelT > 0f && !Health.IsDead;
    public bool Raging { get; private set; }
    public int Challenges { get; private set; }
    public int Duels { get; private set; }
    public int RageRushes { get; private set; }
    public int RageRushHits { get; private set; }
    float _duelT, _contemptCd, _rushT, _rushWind;
    int _parryStreak, _parrySeen, _hitsSeen, _breaksSeenElite;
    bool _challenged, _eliteHooked;
    Vector3 _rushDir;
    bool _rushHit;

    /// <summary>The Warden's pack: thralls linked to it (Morale) or trailing it, alive.</summary>
    public IEnumerable<EnemyAI> Pack() => Morale.All.Where(m => m.Warden == this && m.Owner != null && IsInstanceValid(m.Owner) && !m.Owner.Health.IsDead).Select(m => m.Owner)
        .Concat(GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>().Where(e => e != this && IsInstanceValid(e) && e.Lead == this && !e.Health.IsDead)).Distinct();

    /// <summary>Its pack waits while it duels (the thrall's attack gate asks this).</summary>
    bool HeldByDuel => Lead is EnemyAI w && IsInstanceValid(w) && w.Dueling && w.Target == Target
        || Morale.Of(this).Warden is EnemyAI mw && IsInstanceValid(mw) && mw.Dueling && mw.Target == Target;

    void EliteHook()
    {
        if (_eliteHooked) return;
        _eliteHooked = true;
        Health.OnDamaged += (amt, src) =>
        {
            if (!EliteOn || amt <= 0f || Health.IsDead) return;
            if (_duelT > 0f && src is EnemyAI) return;
            if (_duelT > 0f && src != null && src != Target?.Body) EndDuel();   // a second fighter breaks the duel
            if (!Raging && Health.Current < Health.MaxHealth * Constants.WardenRageAt) Rage();
        };
    }

    void Rally()
    {
        foreach (var e in Pack())
        {
            e.Target ??= Target;
            e.Sense.Awareness = 1f; e.Sense.LastKnown = Target.Body.GlobalPosition; e.Sense.HasLastKnown = true;
            if (e.State is AiState.Idle or AiState.Patrol or AiState.Suspicious or AiState.Search or AiState.GiveUp) e.Enter(AiState.Chase);
        }
    }

    void StartDuel()
    {
        if (Raging || _duelT > 0f) return;
        _duelT = Constants.WardenDuelSeconds; Duels++;
        Remiris.Feedback.DamageNumber.SpawnText(GetParent(), GlobalPosition + Vector3.Up * (Def.Height + 1.1f), "The pack holds: a duel", new Color("#E8D9C0"));
    }

    void EndDuel() => _duelT = 0f;

    void Rage()
    {
        Raging = true; EndDuel();
        Remiris.Story.CombatBarks.Foe(this, "wounded_rage");
        Rally();
        foreach (var h in GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>().Where(h => h.Kind == ThrallKind.Hulk && h.ChainedTo == this && !h.Health.IsDead).ToList())
        {   // it slips its Hulk's chain: the brute fights free (not the masterless rampage)
            h.ChainedTo = null; h.Lead = null; h.Target = Target; h.Sense.Awareness = 1f; h.Enter(AiState.Chase);
        }
        if (State is not (AiState.Stunned or AiState.Staggered or AiState.Dead) && !PostureBroken) { _rushWind = Constants.WardenRushWindup; RageRushes++; }
    }

    /// <summary>True when the elite layer handled the frame (the berserk rush).</summary>
    bool EliteTick(float d, float sf)
    {
        if (Kind != ThrallKind.Warden) return false;
        if (!EliteOn || Health.IsDead) { if (BossPeril != Peril.None && Kind == ThrallKind.Warden) { BossPeril = Peril.None; BossTellLeft = 0f; BossUnblockable = false; } return false; }
        EliteHook();
        bool fighting = State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover;
        // ---- leader: first sight calls the pack and throws down a challenge
        if (fighting && !_challenged)
        {
            _challenged = true; Challenges++;
            Rally();
            Remiris.Story.CombatBarks.Foe(this, Pack().Any() ? "rally" : "challenge");
        }
        // ---- honour: two parries in a row, or its guard broken, earn respect and a duel
        if (Hits > _hitsSeen) { _hitsSeen = Hits; _parryStreak = 0; }
        if (ParriedCount > _parrySeen) { _parryStreak += ParriedCount - _parrySeen; _parrySeen = ParriedCount; }
        if (_parryStreak >= 2 || PostureBreaks > _breaksSeenElite)
        {
            _parryStreak = 0; _breaksSeenElite = PostureBreaks;
            Remiris.Story.CombatBarks.Foe(this, "respect");
            StartDuel();
        }
        if (_duelT > 0f) _duelT -= d;
        // ---- contempt: a fallen or failing player
        _contemptCd -= d;
        if (_contemptCd <= 0f && Target.Body is Remiris.Player.PlayerController pl && (pl.Health.IsDead || pl.Health.Current < pl.Health.MaxHealth * 0.25f))
        { _contemptCd = Constants.WardenContemptGap; Remiris.Story.CombatBarks.Foe(this, "contempt"); }

        // ---- rage: the berserk rush (wind with a perilous tell, then a straight run that hits once)
        if (_rushWind > 0f)
        {
            _drive = true; _desired = Vector3.Zero;
            FaceTo(Target.Body.GlobalPosition, d);
            _rushWind -= d;
            BossTellLeft = Mathf.Max(0.001f, _rushWind); BossTellTotal = Constants.WardenRushWindup; BossUnblockable = true; BossPeril = Peril.Thrust;
            if (_rushWind <= 0f) { _rushT = Constants.WardenRushSeconds; _rushDir = Forward; _rushHit = false; BossTellLeft = 0f; }
            return true;
        }
        if (_rushT > 0f)
        {
            _drive = true; _rushT -= d;
            AccelOverride = Constants.WardenRushAccel;
            _desired = _rushDir * Constants.WardenRushSpeed;
            var to = Flat(Target.Body.GlobalPosition - GlobalPosition);
            if (!_rushHit && to.Length() <= Def.Radius + 1.0f && _rushDir.Dot(to.Normalized()) > 0.2f)
            {
                _rushHit = true; RageRushHits++;
                Target.TakeHit(Constants.WardenRushDamage, _rushDir * 10f + Vector3.Up * 2.5f, this);
            }
            if (_rushT <= 0f) { AccelOverride = 0f; BossPeril = Peril.None; BossUnblockable = false; _desired = Vector3.Zero; }
            return true;
        }
        return false;
    }

    /// <summary>The Warden's own blow against the grown player (a thrall's lunge does no damage to him otherwise).</summary>
    float EliteStrikeDamage => EliteOn ? Constants.WardenEliteDamage * (Raging ? Constants.WardenRageDamageMult : 1f) : 0f;
}
