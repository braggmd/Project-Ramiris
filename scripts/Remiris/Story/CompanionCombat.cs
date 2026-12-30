using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Audio;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Story;

/// <summary>v9 combat round 4 [DRAFT - Claude]: the five companions fight by role (story thread, Companions in combat v1,
/// vault Claude/story/Companions_in_combat_v1_OPTION.md; lines in data/text/companion_combat.json).
///  * Saiya, the knife: circles to the target's back (double damage from behind), never trades hits, finishes broken
///    foes first, throws a salt flask when the player is low. Mark: opened up (her flank cuts).
///  * Rhen, the rider's blade: mid range, the string's last swing hits two foes, Volt charges the strongest foe.
///  * Kaelin, the breaker: goes for the fullest break bar, every third blow an overhead; Thrum rattles the player's foe.
///  * Lirael, the reach and the mend: the spear's far reach, Aqua soaks the biggest group, mends the player once a fight.
///  * Wade, the wall: steps between the player and the strongest foe, holds it in his guard, parries a string aimed at the
///    player. Silent: his callouts are gestures.
/// Tandem: each companion leaves a mark on a foe; the player's next weave art on that foe sets it off.
/// "Nearest player" targets go through <see cref="PlayerNear"/> so co-op can point it at either player.</summary>
public partial class CompanionCombat : Node
{
    public sealed record Role(float Reach, float SwingEvery, float Damage, float Posture, float PowerEvery, string Mark, float MarkSeconds);

    /// <summary>PROTOTYPE [GUESS] rows; power timers and mark lengths from the story thread's notes.</summary>
    public static readonly Dictionary<string, Role> Roles = new()
    {
        ["saiya"] = new(1.2f, 0.75f, 7f, 6f, 0f, "opened", 6f),   // kits review 12/04: was 0.6 s / 8, felled a cultist alone in 4.5 s
        ["rhen"] = new(2.4f, 0.95f, 12f, 10f, 12f, "charged", 8f),
        ["kaelin"] = new(2.1f, 1.3f, 10f, 22f, 14f, "rattled", 4f),
        ["lirael"] = new(3.0f, 1.05f, 10f, 8f, 12f, "wet", 10f),
        ["wade"] = new(1.8f, 1.15f, 15f, 14f, 8f, "held", 3f),
    };

    public sealed class MarkInfo { public string Kind = ""; public double Until; public string By = ""; }
    /// <summary>Marks on foes, by foe. A mark ends at Until (game seconds) or when the player's weave art sets it off.</summary>
    public static readonly Dictionary<EnemyAI, MarkInfo> Marks = new();
    public static double Clock => Time.GetTicksMsec() / 1000.0;
    public static System.Func<double> ClockOverride;
    static double Now => ClockOverride?.Invoke() ?? Clock;

    /// <summary>Co-op hook: the player a companion fights for. Defaults to P1.</summary>
    public static System.Func<Node3D, PlayerController> PlayerNear;
    /// <summary>Co-op hook: true while a second player is in (Lirael does not mend then).</summary>
    public static System.Func<bool> CoopOn;

    public Companion Me;
    public string Who => Me?.Who ?? Companion.Id;
    public Role R => Roles.TryGetValue(Who, out var r) ? r : Roles["kaelin"];
    PlayerController _p;
    public EnemyAI Target { get; private set; }
    float _swing, _power = 3f, _parryCd, _guardCd;
    int _swingN;
    bool _mended, _salted, _wasFighting, _lowSaid, _selfLowSaid;
    public int Strikes { get; private set; }
    public int BackStabs { get; private set; }
    public int Powers { get; private set; }
    public int Parries { get; private set; }
    public int MarksSet { get; private set; }
    public static int TandemsDone { get; private set; }
    public int Mends { get; private set; }
    public int Dodges { get; private set; }
    public string LastCallout { get; private set; } = "";

    public static CompanionCombat Attach(Companion c, PlayerController p)
    {
        var cc = new CompanionCombat { Name = "CompanionCombat", Me = c, _p = p };
        c.AddChild(cc);
        return cc;
    }

    public override void _Ready()
    {
        if (_p?.Combat != null) _p.Combat.OnHitDetail += OnPlayerHit;
        AudioHooks.Played += OnSfx;   // callouts v2: the AI director's ai.sfx cues
    }

    public override void _ExitTree()
    {
        if (_p != null && IsInstanceValid(_p) && _p.Combat != null) _p.Combat.OnHitDetail -= OnPlayerHit;
        AudioHooks.Played -= OnSfx;
    }

    PlayerController Player => PlayerNear?.Invoke(Me) ?? _p;
    static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);
    static bool Live(EnemyAI e) => e != null && IsInstanceValid(e) && e.State != AiState.Dead && !e.Dormant && e.Health != null && !e.Health.IsDead;

    /// <summary>Foes in the fight near the player.</summary>
    public IEnumerable<EnemyAI> Foes()
    {
        var p = Player;
        bool sneak = Sneaking(p) || Campaign.Instance is { Unseen: true };   // 12/29: nor does she start a fight nobody has noticed yet
        // r7: while the player sneaks she holds back from foes that have not seen them (CompanionLife)
        foreach (var n in GetTree().GetNodesInGroup("enemy"))
            if (n is EnemyAI e && Live(e) && e.Target != null && !Excluded(e) && (!sneak || e.State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover) && Flat(e.GlobalPosition - p.GlobalPosition).Length() <= Constants.CompanionSight) yield return e;   // v9 AI: honour, the spared and the routed are left alone
    }

    /// <summary>The foe this companion goes for, by role.</summary>
    public EnemyAI PickTarget() => RolePick(Foes().ToList());

    /// <summary>The role's pick among <paramref name="foes"/> (CompanionTactics holds it and lets threats come first).</summary>
    public EnemyAI RolePick(List<EnemyAI> foes)
    {
        if (foes.Count == 0) return null;
        var p = Player.GlobalPosition;
        EnemyAI nearP() => foes.OrderBy(e => e.GlobalPosition.DistanceTo(p)).First();
        switch (Who)
        {
            case "saiya": return foes.Where(e => e.PostureBroken).OrderBy(e => e.GlobalPosition.DistanceTo(p)).FirstOrDefault() ?? nearP();
            case "kaelin": return foes.OrderByDescending(e => e.Posture / Mathf.Max(1f, e.PostureMax)).ThenBy(e => e.GlobalPosition.DistanceTo(p)).First();
            case "rhen": return foes.Where(e => StatusHost.FindOn(e)?.Has(StatusIds.Wet) ?? false).OrderBy(e => e.GlobalPosition.DistanceTo(p)).FirstOrDefault() ?? nearP();
            case "wade": return foes.OrderByDescending(e => e.Health.MaxHealth).ThenBy(e => e.GlobalPosition.DistanceTo(p)).First();
            default: return nearP();
        }
    }

    /// <summary>One frame of fighting. False when there is nothing to fight (the body follows the player then).</summary>
    public bool Drive(float d)
    {
        var p = Player;
        if (p == null || !IsInstanceValid(p)) return false;
        _flinchCd -= d; _swing -= d; _power -= d; _parryCd -= d; _guardCd -= d;
        PruneMarks();
        Target = ChooseTarget(p, d);   // v9 AI: held role pick, threats first (CompanionTactics)
        if (Target == null)
        {
            if (_wasFighting && DuelNear(p) == null) { _wasFighting = false; Say("fight_won"); _mended = false; _salted = false; ResetFightCallouts(); }
            if (StandOffTick(p, d)) return true;   // an honour duel: stand off, never fall back on the nearest foe
            FieldTick(d);   // out of combat: region and weather lines (CompanionField.cs)
            return false;
        }
        StandingOff = false;
        _wasFighting = true;
        Watch(p);
        WatchV2(p, d);   // callouts v2 (CompanionCombatCallouts.cs)
        TandemCallTick();
        if (StepInTick(p, d)) return true;
        var me = Me.GlobalPosition;
        var t = Target;
        // where to stand
        Vector3 goal;
        var away = Flat(me - t.GlobalPosition); if (away.LengthSquared() < 0.01f) away = Vector3.Back;
        bool dodging = Who == "saiya" && t.State == AiState.Windup && Flat(t.GlobalPosition - me).Length() < 2.6f;
        if (dodging) { goal = t.GlobalPosition + away.Normalized() * 3.2f; Dodges++; }
        else if (Who == "saiya") { var back = Flat(t.GlobalBasis.Z); goal = t.GlobalPosition + (back.LengthSquared() > 0.01f ? back.Normalized() : away.Normalized()) * R.Reach; }
        else if (Who == "wade") { var toP = Flat(p.GlobalPosition - t.GlobalPosition); goal = t.GlobalPosition + (toP.LengthSquared() > 0.01f ? toP.Normalized() : away.Normalized()) * R.Reach; }
        else goal = t.GlobalPosition + away.Normalized() * R.Reach;
        goal = PlaceGoal(goal, p);   // v9 AI: out of the player's swing, off hazards, on the leash
        MoveToward(goal, d, Who == "saiya" ? 1.25f : 1f);
        var face = Flat(t.GlobalPosition - Me.GlobalPosition);
        if (face.LengthSquared() > 0.01f) Me.LookAt(Me.GlobalPosition + face.Normalized(), Vector3.Up);
        if (Who == "wade") WadeGuard(p);
        SetupTick(p, d);   // v9 AI: the world's set-ups (CompanionTactics)
        if (_power <= 0f && R.PowerEvery > 0f) UsePower(p);
        float dist = Flat(t.GlobalPosition - Me.GlobalPosition).Length();
        if (!dodging && dist <= R.Reach + 0.5f && _swing <= 0f) Strike(t);
        return true;
    }

    float _flinchCd;
    /// <summary>12/30: may this blow stop a foe, in its windup or mid-swing? The player's always may. A companion's plain blow may once
    /// every CompanionFlinchEvery seconds: at every blow the player took a third of the damage, for a tenth of the damage dealt
    /// (party bot). Her blow still hurts and still fills the break bar.</summary>
    public static bool MayFlinch(Node3D source)
    {
        if (source is not Companion { Combat: { } cc }) return true;
        if (cc._flinchCd > 0f) return false;
        cc._flinchCd = Constants.CompanionFlinchEvery;
        return true;
    }

    void Strike(EnemyAI t)
    {
        _swing = R.SwingEvery; _swingN++; Strikes++; Me.CountStrike();
        float dmg = R.Damage * (1f + Remiris.Systems.FruitTree.Bonus("companion_damage")), post = R.Posture;   // 12/29: Captain's Voice
        bool broken = t.PostureBroken;
        if (Who == "saiya")
        {
            var rel = Flat(Me.GlobalPosition - t.GlobalPosition);
            bool behind = rel.LengthSquared() > 0.01f && rel.Normalized().Dot(Flat(t.GlobalBasis.Z).Normalized()) > 0.3f;
            if (behind) { dmg *= 2f; BackStabs++; if (BackStabs % 2 == 0) SetMark(t); }
        }
        if (Who == "kaelin" && _swingN % 3 == 0) post = t.PostureMax * Constants.KaelinOverheadPosture;
        if (t.HasPosture) post *= Constants.CompanionElitePosture;
        if (MarkOf(t) == "rattled") post *= Constants.RattledPostureMult;
        if (MarkOf(t) == "opened") post *= Constants.OpenedPostureMult;
        if (broken && Who is "saiya" or "wade") dmg *= EnemyAI.BrokenDamageMult(t, true);
        t.Health.Damage(dmg, Me);
        EnemyAI.TakePosture(t, post, Me, false, Vector3.Zero);
        if (!broken && t.PostureBroken) Say("foe_broken_by_companion");
        if (Who == "rhen" && _swingN % 3 == 0)
        {   // the Slash string's last swing: a wide arc
            var second = Foes().Where(e => e != t && e.GlobalPosition.DistanceTo(t.GlobalPosition) <= Constants.RhenArc).OrderBy(e => e.GlobalPosition.DistanceTo(t.GlobalPosition)).FirstOrDefault();
            if (second != null) { second.Health.Damage(dmg, Me); EnemyAI.TakePosture(second, post, Me, false, Vector3.Zero); }
        }
        // foes are busy with the player, but one that is struck swings back now and then (never at Saiya: she does not trade)
        if (Who != "saiya" && GD.Randf() < Constants.CompanionHitBackChance) Me.TakeHit(t.Def.AttackDamage * Constants.CompanionHitBackShare, Vector3.Zero, t);
    }

    void UsePower(PlayerController p)
    {
        _power = R.PowerEvery;
        var foes = Foes().ToList();
        if (foes.Count == 0) return;
        switch (Who)
        {
            case "rhen":
            {
                var big = foes.OrderByDescending(e => e.Health.MaxHealth).First();
                StatusHost.FindOn(big)?.SetTimed(StatusIds.Charged, 1, R.MarkSeconds);
                SetMark(big); Powers++;
                break;
            }
            case "kaelin":
            {
                var t = PlayerFocusOr(p, foes.OrderBy(e => e.GlobalPosition.DistanceTo(p.GlobalPosition)).First());   // v9 AI: the player's lock first
                SetMark(t); Powers++;
                break;
            }
            case "lirael":
            {
                var hub = foes.OrderByDescending(e => foes.Count(o => o.GlobalPosition.DistanceTo(e.GlobalPosition) <= Constants.LiraelSoakRadius)).First();
                ElementWorld.ApplyElementAt(hub.GlobalPosition, Polarity.Aqua, 1f, Constants.LiraelSoakRadius, Me);
                foreach (var e in foes.Where(o => o.GlobalPosition.DistanceTo(hub.GlobalPosition) <= Constants.LiraelSoakRadius))
                {
                    StatusHost.FindOn(e)?.SetTimed(StatusIds.Wet, 1, R.MarkSeconds);
                    SetMark(e);
                }
                if (ElementWorld.Grid.In(p.GlobalPosition, 3f).Any(c => c.Burning)) ElementWorld.ApplyElementAt(p.GlobalPosition, Polarity.Aqua, 1f, 3f, Me);
                Powers++;
                break;
            }
            case "wade": break;
        }
    }

    /// <summary>Wade holds the strongest foe in his guard, and parries a string aimed at the player.</summary>
    void WadeGuard(PlayerController p)
    {
        if (_guardCd <= 0f && Target != null && Flat(Target.GlobalPosition - Me.GlobalPosition).Length() <= R.Reach + 0.6f)
        {
            _guardCd = Constants.WadeGuardEvery;
            StatusHost.FindOn(Target)?.SetTimed(StatusIds.Stunned, 1, R.MarkSeconds);
            SetMark(Target);
        }
        if (_parryCd > 0f) return;
        foreach (var e in Foes())
        {
            if (e.State != AiState.Windup || e.Target != (Node)p) continue;
            if (Flat(e.GlobalPosition - Me.GlobalPosition).Length() > Constants.WadeParryReach) continue;
            _parryCd = Constants.WadeParryEvery;
            Parries++;
            e.Enter(AiState.Recover);
            EnemyAI.TakePosture(e, e.PostureMax * 0.3f, Me, false, Vector3.Zero);
            break;
        }
    }

    /// <summary>The callouts that watch the fight rather than the companion's own blows.</summary>
    void Watch(PlayerController p)
    {
        float hp = p.Health.Current / Mathf.Max(1f, p.Health.MaxHealth);
        if (hp < 0.25f && !_lowSaid) { _lowSaid = true; Say("player_low"); }
        if (hp > 0.5f) _lowSaid = false;
        if (Who == "lirael" && !_mended && hp < Constants.LiraelMendBelow && !(CoopOn?.Invoke() ?? false))
        {
            _mended = true; Mends++;
            p.Health.Heal(p.Health.MaxHealth * Constants.LiraelMendShare);
        }
        if (Who == "saiya" && !_salted && hp < 0.25f)
        {
            _salted = true;
            var near = Foes().OrderBy(e => e.GlobalPosition.DistanceTo(p.GlobalPosition)).FirstOrDefault();
            if (near != null) { StatusHost.FindOn(near)?.SetTimed(StatusIds.Dazzled, 1, Constants.SaiyaSaltSeconds); Powers++; }
        }
        float mine = Me.Health / Mathf.Max(1f, Me.MaxHealth);
        if (mine < 0.25f && !_selfLowSaid) { _selfLowSaid = true; Say("self_low"); }
        foreach (var e in Foes())
        {
            if (e.State != AiState.Windup || e.Target != (Node)p) continue;
            var rel = Flat(e.GlobalPosition - p.GlobalPosition);
            if (rel.Length() > 6f) continue;
            if (e.CurrentPeril != Peril.None) { SayPeril(e.CurrentPeril); break; }
            var fwd = Flat(-p.GlobalBasis.Z);
            if (rel.Length() < 4f && fwd.LengthSquared() > 0.01f && rel.Normalized().Dot(fwd.Normalized()) < -0.3f) { Say("behind_you"); break; }
        }
    }

    // ------------------------------------------------------------------ marks and tandem
    public static string MarkOf(EnemyAI e) => e != null && Marks.TryGetValue(e, out var m) && m.Until > Now ? m.Kind : "";

    void SetMark(EnemyAI e)
    {
        if (!Live(e)) return;
        bool had = MarkOf(e).Length > 0;
        Marks[e] = new MarkInfo { Kind = R.Mark, Until = Now + R.MarkSeconds, By = Who };
        MarksSet++;
        if (!had) _tandemCall = e;   // v9 AI: "tandem ready" waits for the player's weave window (TandemCallTick)
        TandemCallTick();
    }

    EnemyAI _tandemCall;
    public int TandemCalls { get; private set; }

    /// <summary>v9 AI: call "tandem ready" once per new mark, at the moment the player could weave into it: their string's
    /// weave window is open (combat's StanceCombat.WeaveOpen) and they have the energy. A mark that runs out uncalled is dropped.</summary>
    void TandemCallTick()
    {
        if (_tandemCall == null) return;
        if (!Live(_tandemCall) || MarkOf(_tandemCall).Length == 0) { _tandemCall = null; return; }
        if (!PlayerCanWeave(Player)) return;
        _tandemCall = null;
        TandemCalls++;
        Say("tandem_ready");
    }

    static void PruneMarks()
    {
        foreach (var k in Marks.Keys.ToList()) if (!IsInstanceValid(k) || Marks[k].Until <= Now) Marks.Remove(k);
    }

    /// <summary>The player's melee hit: a weave art on a marked foe sets the mark off.</summary>
    void OnPlayerHit(Node target, float dmg, Vector3 point, Vector3 dir)
    {
        if (_p?.Combat?.CurrentWeave == null) return;
        var e = target as EnemyAI ?? target?.GetParentOrNull<EnemyAI>();
        if (!Live(e) || !Marks.TryGetValue(e, out var m) || m.Until <= Now || m.By != Who) return;
        SetOff(e, m.Kind);
    }

    /// <summary>What each mark becomes under a weave art (story thread's tandem rows, folded into one rule per mark).</summary>
    public void SetOff(EnemyAI e, string kind)
    {
        Marks.Remove(e);
        TandemsDone++;
        switch (kind)
        {
            case "charged":   // a burst that stuns everything within 3 m
                foreach (var o in Foes().Where(o => o.GlobalPosition.DistanceTo(e.GlobalPosition) <= Constants.TandemBurstRadius))
                    StatusHost.FindOn(o)?.SetTimed(StatusIds.Stunned, 1, Constants.TandemStunSeconds);
                break;
            case "wet":       // frozen solid: a free crushing blow
                StatusHost.FindOn(e)?.SetTimed(StatusIds.Frozen, 1, Constants.TandemStunSeconds);
                break;
        }
        // opened, rattled and held fill the rest of the break bar; charged and wet break it as well
        EnemyAI.TakePosture(e, e.PostureMax * 2f, _p, false, Vector3.Zero);
        Say("tandem_done");
    }

    // ------------------------------------------------------------------ trust 30: steps in when you're down
    public int StepIns { get; private set; }
    public EnemyAI StepInFoe { get; private set; }
    float _stepInCd, _stepInT;
    /// <summary>Progression's trust-30 payoff (flag companion.&lt;id&gt;.payoff30): when the player is down (stunned, held,
    /// knocked flat, or under a quarter health with a foe winding up at them), the companion rushes in between, breaks
    /// that foe's swing and frees the player from a hold. Once every CompanionStepInCooldown.</summary>
    public bool PlayerDown(PlayerController p) => p.Stunned || p.Grabbed || p.StaggerT >= Constants.CompanionStepInStagger
        || p.Health.Current < p.Health.MaxHealth * 0.25f && Foes().Any(e => e.State == AiState.Windup && e.Target?.Body == p);

    bool StepInTick(PlayerController p, float d)
    {
        _stepInCd -= d;
        if (!StoryFlags.Has($"companion.{Who}.payoff30")) return false;
        if (_stepInT <= 0f)
        {
            if (_stepInCd > 0f || !PlayerDown(p)) return false;
            // the foe on the player: one winding up at them first, else the nearest
            StepInFoe = Foes().Where(e => e.Target?.Body == p).OrderByDescending(e => e.State == AiState.Windup).ThenBy(e => e.GlobalPosition.DistanceTo(p.GlobalPosition)).FirstOrDefault();
            if (StepInFoe == null) return false;
            _stepInT = Constants.CompanionStepInSeconds; _stepInCd = Constants.CompanionStepInCooldown; StepIns++;
            Say("revived_player");
        }
        _stepInT -= d;
        var foe = StepInFoe;
        if (!Live(foe)) { _stepInT = 0f; return false; }
        // rush to the spot between the foe and the player
        var between = foe.GlobalPosition + Flat(p.GlobalPosition - foe.GlobalPosition).Normalized() * Mathf.Min(1.4f, Flat(p.GlobalPosition - foe.GlobalPosition).Length() * 0.5f);
        var me = Me.GlobalPosition;
        var to = Flat(between - me);
        if (to.Length() > 0.3f)
        {
            var step = to.Normalized() * Mathf.Min(to.Length(), Constants.CompanionSpeed * Constants.CompanionStepInRush * d);
            Me.GlobalPosition = new Vector3(me.X + step.X, me.Y, me.Z + step.Z);
            var face = Flat(foe.GlobalPosition - Me.GlobalPosition);
            if (face.LengthSquared() > 0.01f) Me.LookAt(Me.GlobalPosition + face.Normalized(), Vector3.Up);
            return true;
        }
        // there: break its swing, free the player, take its eye for a moment
        if (_stepInT > 0f && !_stepHit)
        {
            _stepHit = true;
            if (foe.State is AiState.Windup or AiState.Strike) foe.Parried(Constants.CompanionStepInStaggerFoe);
            EnemyAI.TakePosture(foe, foe.PostureMax * Constants.CompanionStepInPosture, Me, false, Vector3.Zero);
            if (p.Grabbed || p.Stunned) p.Steadied();
            StepInsLanded++;
        }
        if (_stepInT <= 0f) _stepHit = false;
        return _stepInT > 0f;
    }
    bool _stepHit;
    public int StepInsLanded { get; private set; }

    void Say(string ev)
    {
        if (CombatBarks.Callout(Who, ev, Me)) LastCallout = ev;
    }
}
