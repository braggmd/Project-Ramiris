using Godot;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>Boss fight lines v2 for the priests and Cassius (story thread 12/04) [DRAFT - Claude]. Events from the
/// fight: start (retry from the second try), phase_2..phase_4 on stages 1..3, parried and broken (through
/// CombatBarks.Foe), player_down, player_heals, last_quarter, withdraw, act4_start, killed (Act 4 hunts and Cassius),
/// Cassius's pattern_&lt;priest&gt;, and the quiet taunt slot once a stage. Overtime's ot_* come from the Overtime race.
/// The companion's reaction follows start, each stage, the withdraw, and the caught talk's end (killed or let_go).</summary>
public partial class BossMoves
{
    bool _bvStarted, _bvQuarter, _bvKilled, _bvDown, _bvTaunted;
    int _bvStage, _bvParries;
    float _bvHp = -1f, _bvStageT;
    string _bvCraft = "";

    public static string PriestOf(string id) => id.StartsWith("hunt_") ? id[5..] : "";
    static bool IsPriest(BossData d) => d.Kind == "priest";
    public static bool ActFour => Campaign.Instance is { } c && GodotObject.IsInstanceValid(c) && Campaign.ActOf(c.Chapter) == "4";
    /// <summary>Cassius's palm crafts → the priest whose pattern it is.</summary>
    public static string CraftPriest(string craft) => craft switch
    {
        "binding_crook" => "shepherd", "sludge_tide" => "mender", "stolen_clause" => "reader", "dimmed_arena" => "chandler", "hostage_ring" => "almoner", _ => "",
    };

    void BossVoiceTick(string id, float d)
    {
        var runner = Body.GetNodeOrNull<BossRunner>("BossRunner");
        if (!_bvStarted)
        {
            _bvStarted = true; _bvParries = _p?.Parries ?? 0;
            bool act4 = IsPriest(Data) && ActFour && CombatBarks.HasBoss(id, "act4_start");
            string ev = act4 ? "act4_start" : (runner?.Tries ?? 1) >= 2 && CombatBarks.HasBoss(id, "retry") ? "retry" : "start";
            CombatBarks.Boss(id, ev, Body, runner);
            CombatBarks.BossCompanion(id, "start");
        }
        if (Stage > _bvStage && Stage <= 3)
        {
            _bvStage = Stage; _bvStageT = 0f; _bvTaunted = false;
            CombatBarks.Boss(id, "phase_" + (Stage + 1), Body, runner);
            CombatBarks.BossCompanion(id, "phase");
        }
        _bvStageT += d;
        if (!_bvTaunted && _bvStageT >= Constants.BossTauntAfter && CombatBarks.ClockNow - CombatBarks.LastSpokeAt >= Constants.BossTauntSilence)
        {
            _bvTaunted = true;
            CombatBarks.Boss(id, "taunt", Body, runner);
        }
        if (_p != null && IsInstanceValid(_p))
        {
            if (_p.Parries > _bvParries) { if (runner != null) runner.Parries += _p.Parries - _bvParries; _bvParries = _p.Parries; }
            bool down = _p.Health.IsDead || _p.Stunned || _p.Grabbed;   // playtest r5: a real knock-down only, not every heavy stagger
            if (down && !_bvDown) { if (runner != null) runner.PlayerDowns++; CombatBarks.Boss(id, "player_down", Body, runner); }
            _bvDown = down;
            float hp = _p.Health.Current;
            if (_bvHp >= 0f && hp > _bvHp + _p.Health.MaxHealth * Constants.BossSeesHealShare && !_p.Health.IsDead
                && Body.GlobalPosition.DistanceTo(_p.GlobalPosition) <= Constants.CompanionSight) CombatBarks.Boss(id, "player_heals", Body, runner);
            _bvHp = hp;
        }
        if (!_bvQuarter && Body.Health.Current < Body.Health.MaxHealth * 0.25f) _bvQuarter = CombatBarks.Boss(id, "last_quarter", Body, runner) || _bvQuarter;
        if (LastCraft != _bvCraft)
        {
            _bvCraft = LastCraft;
            var pr = CraftPriest(LastCraft);
            if (pr.Length > 0) CombatBarks.Boss(id, "pattern_" + pr, Body, runner);
        }
    }

    /// <summary>The boss is down: Act 4 hunts and Cassius speak their death line (Act 3 kills are in the caught talk).</summary>
    void BossVoiceDeath(string id)
    {
        if (_bvKilled) return;
        _bvKilled = true;
        if (Data.Kind == "archon" || IsPriest(Data) && ActFour) { CombatBarks.Boss(id, "killed", Body); CombatBarks.BossCompanion(id, "killed"); }
    }

    void BossVoiceWithdraw()
    {
        if (CombatBarks.BossOf(Body) is not string id) return;
        CombatBarks.ResetSpeakerGap(null);
        CombatBarks.Boss(id, "withdraw", Body);
        CombatBarks.BossCompanion(id, "withdraw");
    }

    /// <summary>The caught talk (bs_hunt_&lt;priest&gt;_caught) ended: the companion reacts to the kill or the letting go.</summary>
    public static void OnTalkEnded(string talk)
    {
        if (!talk.StartsWith("bs_hunt_") || !talk.EndsWith("_caught")) return;
        var priest = talk["bs_hunt_".Length..^"_caught".Length];
        bool dead = StoryFlags.Has(Campaign.FlagPriestDead + priest);
        CombatBarks.BossCompanion("hunt_" + priest, dead ? "killed" : "let_go");
    }
}
