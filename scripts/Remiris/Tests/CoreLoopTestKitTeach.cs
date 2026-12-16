using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>The full fight kit taught in stages (Oriid's card 12/16: keep every move, teach slower). Tag: kitteach.</summary>
public partial class CoreLoopTest
{
    async Task KitTeachTests()
    {
        const string T = "kitteach";
        _ = CombatPrompts.Text.Count; MoveList.Ensure();
        var flagsWas = StoryFlags.All.ToList();
        bool mutedWas = CombatPrompts.Muted, forceWas = KitTeaching.ForceOn, stagedWas = KitTeaching.Staged;
        int overWas = KitTeaching.StageOverride;
        CombatPrompts.Muted = true;
        StoryFlags.ClearPrefix("prompt."); StoryFlags.ClearPrefix("kit.stage."); StoryFlags.ClearPrefix("moves."); StoryFlags.ClearPrefix("tandem.seen.");

        // ---- the data: every staged card and row exists, nothing in the kit was cut
        var noCard = KitTeaching.CardStage.Keys.Concat(KitTeaching.After.Keys).Concat(KitTeaching.After.Values).Concat(KitTeaching.RowCard.Values).Where(c => !CombatPrompts.Has(c)).Distinct().ToList();
        var noRow = KitTeaching.RowCard.Keys.Where(r => MoveList.Rows.All(x => x.Id != r)).ToList();
        var backwards = KitTeaching.After.Where(kv => KitTeaching.StageOf(kv.Value) > KitTeaching.StageOf(kv.Key)).Select(kv => kv.Key).ToList();
        int[] per = Enumerable.Range(1, KitTeaching.Stages).Select(s => KitTeaching.CardsIn(s).Count()).ToArray();
        Check(noCard.Count == 0 && noRow.Count == 0 && backwards.Count == 0 && CombatPrompts.Text.Count == 51 && MoveList.Rows.Count == 64 && per[0] + per[1] <= 12 && per[0] <= 4,
            "Kit teaching: every staged card and moves row exists, no move was cut (51 cards, 64 rows), and at most 12 fight cards can show before the Awakening",
            $"missing cards={string.Join(",", noCard)} rows={string.Join(",", noRow)} backwards={string.Join(",", backwards)} per stage={string.Join("/", per)}", T);

        // ---- off outside a campaign: a test room shows every card at once, as before
        KitTeaching.ForceOn = false; KitTeaching.StageOverride = 0;
        bool campaign = Campaign.Instance != null;
        bool freeA = campaign || (CombatPrompts.Show(P, "tp_peril_grab") && CombatPrompts.Show(P, "pp_weave"));
        Check(freeA, "Kit teaching: outside a campaign nothing is held back (two late cards show back to back)", $"campaign={campaign} held={KitTeaching.Held}", T);
        StoryFlags.ClearPrefix("prompt.");

        // ---- stages: a card ahead of the story is kept back and NOT marked seen, so it comes up again later
        KitTeaching.ForceOn = true; KitTeaching.StageOverride = 1; KitTeaching.ResetPace(); KitTeaching.Clock = 1000;
        bool early = CombatPrompts.Show(P, "tp_parry"), earlySeen = CombatPrompts.Seen("tp_parry");
        bool lockFirst = CombatPrompts.Show(P, "tp_lock");                      // waits for the first swing card
        bool swing = CombatPrompts.Show(P, "tp_string");
        bool tooSoon = CombatPrompts.Show(P, "tp_dodge");                       // a card just showed
        KitTeaching.Clock += Constants.KitCardGapSeconds + 1;
        bool dodge = CombatPrompts.Show(P, "tp_dodge");
        KitTeaching.Clock += Constants.KitCardGapSeconds + 1;
        bool lockNow = CombatPrompts.Show(P, "tp_lock");
        Check(!early && !earlySeen && !lockFirst && swing && !tooSoon && !CombatPrompts.Seen("tp_lock") == false && dodge && lockNow && KitTeaching.Held >= 3,
            "Kit teaching: a card waits for its stage, for the card it builds on and for a gap after the last card; a held card stays unseen",
            $"parry early={early} seen={earlySeen} lock before swing={lockFirst} swing={swing} dodge at once={tooSoon} after gap={dodge} lock later={lockNow} held={KitTeaching.Held}", T);

        // ---- the MOVES page at stage 1: taught rows, NEW rows, and the rest named under "Comes later"
        var (c1, b1) = MoveList.Page(P);
        bool page1 = b1.Contains("[b]Swing[/b]") && !b1.Contains("NEW[/color] [b]Swing") && b1.Contains("NEW[/color] [b]Block") && !b1.Contains("[b]Parry[/b]")
            && b1.Contains("Comes later") && b1.Contains("Reading a blow (after your first street fight): ") && b1.Contains("Parry") && b1.Contains("Perilous grab")
            && !b1.Contains("Ice anchor") && c1.Contains("First blade") && c1.Contains("new");
        Check(page1, "Kit teaching: the MOVES page shows taught moves in full, marks ones not met in play yet as NEW, and names later ones with when they open",
            $"count='{c1}' swing={b1.Contains("[b]Swing[/b]")} newBlock={b1.Contains("NEW[/color] [b]Block")} later={b1.Contains("Comes later")} parryFull={b1.Contains("[b]Parry[/b]")}", T);

        // ---- a later stage opens its rows and cards; the notice shows once
        KitTeaching.StageOverride = 3; KitTeaching.Clock += Constants.KitCardGapSeconds + 1;
        string note = KitTeaching.StageNotice(), again = KitTeaching.StageNotice();
        KitTeaching.Clock += Constants.KitCardGapSeconds + 1;
        bool fin3 = !CombatPrompts.Show(P, "tp_finish");                        // still waits for the break card
        bool brk = CombatPrompts.Show(P, "tp_break");
        bool peril = CombatPrompts.Show(P, "tp_peril_sweep");
        var (c3, b3) = MoveList.Page(P);
        Check(note.Contains(KitTeaching.StageNames[3]) && again.Length == 0 && fin3 && brk && !peril && b3.Contains("[b]Parry[/b]") && b3.Contains("[b]Break bar[/b]") && !b3.Contains("[b]Perilous sweep[/b]") && c3.Contains(KitTeaching.StageNames[3]),
            "Kit teaching: when the story reaches a stage its moves open on the page with one notice, and later stages stay closed",
            $"note='{note}' again='{again}' break={brk} peril={peril} count='{c3}'", T);

        // ---- the story drives the stage: teen job fight, the Awakening, then the first trial or five stage-3 cards
        KitTeaching.StageOverride = 0;
        StoryFlags.Clear("campaign.awakened"); StoryFlags.ClearPrefix("ch1.teen_fight."); StoryFlags.ClearPrefix("prompt.");
        int s1 = KitTeaching.Stage;
        StoryFlags.Set(Campaign.TeenFightDone); int s1b = KitTeaching.Stage;
        StoryFlags.Set("ch1.teen_fight.won"); int s2 = KitTeaching.Stage;
        StoryFlags.Set("campaign.awakened"); int s3 = KitTeaching.Stage;
        bool trial = Labyrinths.ClearedCount >= 1;
        foreach (var id in KitTeaching.CardsIn(3).Take(Constants.KitStageSeenToAdvance)) StoryFlags.Set("prompt." + id);
        int s4 = KitTeaching.Stage;
        Check(s1 == 1 && s1b == 1 && s2 == 2 && s3 == (trial ? 4 : 3) && s4 == 4,
            "Kit teaching: the stage follows the story (first street fight, the Awakening, the first trial or most of the power cards seen)",
            $"start={s1} during the job fight={s1b} after the job fight={s2} awake={s3} later={s4} trial already cleared={trial}", T);

        // ---- every move works whatever the stage: nothing is locked
        KitTeaching.StageOverride = 1;
        int before = P.Combat?.SwingsStarted ?? 0;
        bool child = P.ChildMode;
        P.Combat?.TryAttack();
        await Frames(3);
        bool dodgeRow = MoveList.Rows.Any(r => r.Id == "ml_peril_grab");
        Check(dodgeRow && (child || P.Combat == null || P.Combat.SwingsStarted > before || P.Combat.Phase != CombatPhase.Idle),
            "Kit teaching: staging only holds cards back, it never locks a move",
            $"swings {before}->{P.Combat?.SwingsStarted} child={child}", T);

        P.GetNodeOrNull<CombatPromptWatch>("CombatPromptWatch")?.ClearCards();
        KitTeaching.ForceOn = forceWas; KitTeaching.Staged = stagedWas; KitTeaching.StageOverride = overWas; KitTeaching.ResetPace();
        CombatPrompts.Muted = mutedWas;
        foreach (var f in StoryFlags.All.Where(f => !flagsWas.Contains(f)).ToList()) StoryFlags.Clear(f);
        foreach (var f in flagsWas.Where(f => !StoryFlags.Has(f))) StoryFlags.Set(f);
        await Frames(2);
    }
}
