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
/// Story hooks (vault Act1_Warden_scenes_v1, Warden_rivals_v1 Pack Law; Oriid 12/04: Wardens never turn or surrender):
///   WardenId     a named Warden ("west_road", "cascade", "ysgar", "hessa", "korrund") writes warden.&lt;id&gt;.* flags:
///                met, spoke, dueled, struck_first, spared, spared_player, killed, dead.
///   Talk         BeginTalk(s): it speaks before the duel; the pack stands off. A player who strikes while it talks gets
///                no duel: the whole pack attacks (struck_first).
///   Honour duel  BeginTalk ends in a duel with no clock; the pack joins only if the player brings help or struck first.
///   One mercy    a Warden that would kill the player spares them once instead (1 health, "Stay down"), and leaves
///                with its pack; the second time is a normal death (warden.&lt;id&gt;.spared_player remembers).
///   No back, no fallen  it and its pack (while it lives) never strike a downed player or a turned back.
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
    /// <summary>The berserk rush is winding up or running.</summary>
    public bool Rushing => _rushWind > 0f || _rushT > 0f;
    public void DebugRush() { _rushWind = Constants.WardenRushWindup; }
    /// <summary>A named Warden's story id (flags warden.&lt;id&gt;.*), or null.</summary>
    public string WardenId;
    /// <summary>combat 12/04: a captain's last duel is to the death, so its one mercy is spent (Warden_rivals_v1).</summary>
    public bool LastDuel;
    public bool Talking => _talkT > 0f;
    /// <summary>Children a Warden seized by the collar (the Pack Law: it never strikes a child).</summary>
    public int Captures { get; private set; }
    public bool HonourDuel { get; private set; }
    public bool StruckFirst { get; private set; }
    public bool Leaving { get; private set; }
    public int Spares { get; private set; }
    public int HeldBackFromFallen { get; private set; }
    float _talkT, _leaveT;
    bool _deathHooked;

    /// <summary>12/16 (design audit job 17: a captain duel in Chapters 2 and 3). A captain met before its last duel is a
    /// recurring rival, so a blow that would kill it in an early meeting is caught: the player has won the honour duel, and it
    /// says so, calls its pack off and walks away with it (as after its one mercy). It does not kneel or run; its last duel
    /// (LastDuel) stays to the death. Set by EncounterStage for duel captains.</summary>
    public bool Bested { get; private set; }
    public void HoldForLastDuel()
    {
        Health.LethalGuard = (_, _) =>
        {
            if (LastDuel || Bested || Health.IsDead) return false;
            Bested = true; Leaving = true; _leaveT = Constants.WardenLeaveSeconds; EndDuel();
            Flag("bested"); Flag("dueled");
            foreach (var e in Pack()) { if (e.HasToken) AttackToken.Release(e); }
            return true;
        };
        Health.Invulnerable = () => Bested;
    }

    void Flag(string what) { if (!string.IsNullOrEmpty(WardenId)) Remiris.Core.StoryFlags.Set($"warden.{WardenId}.{what}"); }
    bool HasFlag(string what) => !string.IsNullOrEmpty(WardenId) && Remiris.Core.StoryFlags.Has($"warden.{WardenId}.{what}");

    /// <summary>The scene's honour challenge: it talks for a while (the pack stands off), then duels.</summary>
    public void BeginTalk(float seconds)
    {
        _talkT = seconds; Flag("spoke"); Flag("met");
        if (HasFlag("struck_first")) { StruckFirst = true; return; }   // "No challenge for you. Only the pack."
        HonourDuel = true; _duelT = float.MaxValue;
    }

    /// <summary>The player is down (dead, stunned flat, held): the Law says no blow lands on the fallen.</summary>
    public static bool PlayerDown(IStealthTarget t) => t == null || t.Stunned || t.Body is Remiris.Player.PlayerController p && (p.Health.IsDead || p.Grabbed);
    /// <summary>The player's back is turned to this body (the Law: no back).</summary>
    bool BackTurnedTo(Node3D from)
    {
        if (Target?.Body is not Remiris.Player.PlayerController p) return false;
        var toMe = Flat(from.GlobalPosition - p.GlobalPosition);
        return toMe.LengthSquared() > 0.01f && p.FacingForward.Dot(toMe.Normalized()) < -0.5f;
    }

    /// <summary>The Pack Law gate on a Warden's blow, and its pack's while it lives.</summary>
    bool LawHolds
    {
        get
        {
            var w = Kind == ThrallKind.Warden ? this : Lead is EnemyAI l && l.Kind == ThrallKind.Warden ? l : Morale.Of(this).Warden;
            if (w == null || !IsInstanceValid(w) || w.Health.IsDead || !w.EliteOn) return false;
            if (w.Leaving) return true;
            if (PlayerDown(Target) || BackTurnedTo(this)) { HeldBackFromFallen++; return true; }
            return false;
        }
    }

    /// <summary>The one mercy: called before a Warden (or its pack) lands a blow that would kill the player.</summary>
    float MercyDamage(float dmg)
    {
        var w = Kind == ThrallKind.Warden ? this : Lead is EnemyAI l && l.Kind == ThrallKind.Warden ? l : Morale.Of(this).Warden;
        if (w == null || !IsInstanceValid(w) || !w.EliteOn || w.Spares > 0 || w.HasFlag("spared_player") || w.LastDuel) return dmg;
        if (Target?.Body is not Remiris.Player.PlayerController p || p.Health.Current - dmg > 0f) return dmg;
        w.Spare(p);
        return Mathf.Max(0f, p.Health.Current - 1f);
    }

    void Spare(Remiris.Player.PlayerController p)
    {
        Spares++; Leaving = true; _leaveT = Constants.WardenLeaveSeconds; EndDuel();
        Flag("spared"); Flag("spared_player");
        Remiris.Story.CombatBarks.ResetSpeakerGap(this);
        Remiris.Story.CombatBarks.Foe(this, "foe_finishes_string");   // "Stay down. You've earned the rest."
        p.Stagger(Constants.WardenSpareDown, Vector3.Zero);
        foreach (var e in Pack()) { if (e.HasToken) AttackToken.Release(e); }
    }
    int _parryStreak, _parrySeen, _hitsSeen, _breaksSeenElite;
    bool _challenged, _eliteHooked;
    Vector3 _rushDir;
    bool _rushHit;

    /// <summary>The Warden's pack: thralls linked to it (Morale) or trailing it, alive.</summary>
    public IEnumerable<EnemyAI> Pack() => Morale.All.Where(m => m.Warden == this && m.Owner != null && IsInstanceValid(m.Owner) && !m.Owner.Health.IsDead).Select(m => m.Owner)
        .Concat(GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>().Where(e => e != this && IsInstanceValid(e) && e.Lead == this && !e.Health.IsDead)).Distinct();

    /// <summary>Its pack waits while it duels (the thrall's attack gate asks this).</summary>
    internal bool HeldByDuel => Lead is EnemyAI w && IsInstanceValid(w) && (w.Dueling || w.Talking) && w.Target == Target
        || Morale.Of(this).Warden is EnemyAI mw && IsInstanceValid(mw) && (mw.Dueling || mw.Talking) && mw.Target == Target
        || LawHolds;

    void EliteHook()
    {
        if (_eliteHooked) return;
        _eliteHooked = true;
        Health.OnDeath += _ => { Flag("killed"); Flag("dead"); };
        Health.OnDamaged += (amt, src) =>
        {
            if (!EliteOn || amt <= 0f || Health.IsDead) return;
            if (_talkT > 0f && src == Target?.Body)
            {   // struck while it talks: no duel, the whole pack
                _talkT = 0f; StruckFirst = true; HonourDuel = false; EndDuel(); Flag("struck_first");
                Remiris.Story.CombatBarks.ResetSpeakerGap(this);
                Remiris.Story.CombatBarks.Foe(this, "rally");
                Rally();
                return;
            }
            if (HonourDuel && _duelT > 0f && src is Remiris.Story.Companion) { HonourDuel = false; EndDuel(); Rally(); }   // the player brought help
            if (_duelT > 0f && src is EnemyAI) return;
            if (_duelT > 0f && src != null && src != Target?.Body) EndDuel();   // a second fighter breaks the duel
            if (!Raging && Health.Current > 0f && !Health.IsDead && Health.Current < Health.MaxHealth * Constants.WardenRageAt) Rage();   // a killing blow is no rage: its death unchains the Hulk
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
        if (Raging || _duelT > 0f || StruckFirst) return;
        _duelT = Constants.WardenDuelSeconds; Duels++;
        Remiris.Feedback.DamageNumber.SpawnText(GetParent(), GlobalPosition + Vector3.Up * (Def.Height + 1.1f), "The pack holds: a duel", new Color("#E8D9C0"));
    }

    void EndDuel() => _duelT = 0f;

    /// <summary>Tests and screenshots: the Warden's Rage now.</summary>
    public void DebugRage() { if (!Raging) Rage(); }

    void Rage()
    {
        Raging = true;
        if (!HonourDuel) EndDuel();   // an honour duel stays one blade to the end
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
        if (Leaving)
        {   // it spared the player: it walks off with its pack, and is gone
            _leaveT -= d; _drive = true;
            var away = Flat(GlobalPosition - Target.Body.GlobalPosition); if (away.LengthSquared() < 0.01f) away = -Forward;
            _desired = away.Normalized() * Def.PatrolSpeed; FaceTo(GlobalPosition + away, d);
            foreach (var e in Pack()) e.MoveAway(Target.Body.GlobalPosition);
            if (_leaveT <= 0f) { foreach (var e in Pack().ToList()) e.QueueFree(); QueueFree(); }
            return true;
        }
        if (_talkT > 0f)
        {   // it speaks: it stands and faces the player, no blows
            _talkT -= d; _drive = true; _desired = Vector3.Zero; FaceTo(Target.Body.GlobalPosition, d);
            if (_talkT <= 0f && HonourDuel) { Duels++; Flag("dueled"); }
            return true;
        }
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
        if (_duelT > 0f && !HonourDuel) _duelT -= d;
        // ---- contempt: a fallen or failing player
        _contemptCd -= d;
        if (_contemptCd <= 0f && Target.Body is Remiris.Player.PlayerController pl && (pl.Health.IsDead || pl.Health.Current < pl.Health.MaxHealth * 0.25f))
        { _contemptCd = Constants.WardenContemptGap; Remiris.Story.CombatBarks.Foe(this, "contempt"); }

        // ---- rage: the berserk rush (wind with a perilous tell, then a straight run that hits once)
        if (Rushing && (State is AiState.Stunned || PostureBroken))
        {   // 01/01: a broken ward, a broken guard or a stun ends it; the Cinder Warden still ran the player down while it reeled
            _rushWind = _rushT = 0f; AccelOverride = 0f; BossTellLeft = 0f; BossPeril = Peril.None; BossUnblockable = false; _desired = Vector3.Zero;
        }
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
                Target.TakeHit(Constants.WardenRushDamage * BlowScale, _rushDir * 10f + Vector3.Up * 2.5f, this);
            }
            if (_rushT <= 0f) { AccelOverride = 0f; BossPeril = Peril.None; BossUnblockable = false; _desired = Vector3.Zero; }
            return true;
        }
        return RankTick(d, sf);   // the Paviser's post and orders, the Herald's horn (EnemyAIRanks.cs)
    }

    /// <summary>A pack member walking off with its Warden.</summary>
    void MoveAway(Vector3 from)
    {
        var away = Flat(GlobalPosition - from); if (away.LengthSquared() < 0.01f) away = -Forward;
        _drive = true; _desired = away.Normalized() * Def.PatrolSpeed;
        if (State is AiState.Windup or AiState.Strike or AiState.Chase or AiState.Approach or AiState.Circle) Enter(AiState.Recover);
    }

    /// <summary>The Warden's own blow against the grown player (a thrall's lunge does no damage to him otherwise).</summary>
    float EliteStrikeDamage => EliteOn ? Constants.WardenEliteDamage * (Raging ? Constants.WardenRageDamageMult : 1f) : 0f;
}
