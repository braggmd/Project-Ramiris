using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>v10 job 5 (12/10): defeat turns the body to stone, the quick nearby restart, the companion pull-up once per
/// fight, and the first death by origin in the Prologue (spoiler-free). Tag: stone.</summary>
public partial class CoreLoopTest
{
    async Task StoneTests()
    {
        ReleaseAll();
        bool wasChild = P.ChildMode;
        P.SetChildMode(false);
        await Place(new Vector3(-50f, 0.05f, 50f), 0f, 10);
        P.SetReturnPoint(P.GlobalPosition, 0f);

        // 1. defeat: stone (marble, frozen animation), then flesh again at the nearby point in about 3 s
        var mesh = P.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().FirstOrDefault(m => !P.Cam.IsAncestorOf(m));
        var before = mesh?.MaterialOverride;
        DefeatRules.NewFight();
        P.Health.Damage(99999f);
        await Frames((int)(Constants.StoneJerkSeconds * 60f) + 6);
        bool stone = P.IsStone && Petrify.StoneMeshes(P) > 0 && !P.LastStoneInstant;
        bool frozen = P.FindChildren("*", "AnimationMixer", true, false).All(a => a.ProcessMode == Node.ProcessModeEnum.Disabled);
        bool stillStone = true;
        for (int i = 0; i < (int)(Constants.DefeatRestartSeconds * 60f) - 30; i++) { await Frames(1); stillStone &= P.IsStone || !P.Health.IsDead; }
        await Frames(60);
        bool back = !P.Health.IsDead && !P.IsStone && Petrify.StoneMeshes(P) == 0 && (mesh == null || mesh.MaterialOverride == before);
        Check(stone && frozen && stillStone && back,
            "stone a defeat turns the body to rough white marble in its pose, and the player wakes nearby in about 3 s with the body as it was",
            $"stone={stone} frozenAnims={frozen} stoneUntilRestart={stillStone} back={back} dead={P.Health.IsDead} isStone={P.IsStone} marble={Petrify.StoneMeshes(P)} meshBack={mesh == null || mesh.MaterialOverride == before} instant={P.LastStoneInstant}", "stone");

        // 2. a neck blow (held by a grab) stones at once, with no jerk
        P.Grabbed = true;
        P.Health.Damage(99999f);
        bool instant = P.IsStone && P.LastStoneInstant && Petrify.StoneMeshes(P) > 0;
        P.Grabbed = false;
        P.RespawnAt(P.GlobalPosition, 0f);
        await Frames(2);
        Check(instant && !P.IsStone, "stone a killing blow to the neck (a grab or a bite) stones the body at once; a respawn undoes it",
            $"instant={instant} after={P.IsStone}", "stone");

        // 3. the companion catches one killing blow a fight: downed at 1, pulled up; the next one is a defeat
        StoryFlags.Set(Companion.FlagRecruited);
        StoryFlags.ClearPrefix(Companion.FlagDead); StoryFlags.ClearPrefix(Companion.FlagSoul);
        if (Companion.Instance != null && IsInstanceValid(Companion.Instance)) { Companion.Instance.QueueFree(); await Frames(2); }
        var c = Companion.SpawnBeside(_main, P);
        await Frames(3);
        DefeatRules.ForceInFight = true; DefeatRules.NewFight();
        int pulls0 = DefeatRules.PullUps;
        P.Health.Damage(99999f);
        bool downed = !P.Health.IsDead && P.Downed && Mathf.IsEqualApprox(P.Health.Current, 1f) && !P.IsStone;
        P.Health.Damage(50f);
        bool shielded = !P.Health.IsDead;   // no hits land while on the ground
        await Frames((int)(Constants.CompanionPullUpSeconds * 60f) + 6);
        bool up = !P.Downed && P.Health.Current >= P.Health.MaxHealth * Constants.CompanionPullUpShare * 0.9f;
        await Frames(40);   // the downed i-frames run out
        P.Health.Damage(99999f);
        bool secondDies = P.Health.IsDead && DefeatRules.PullUps == pulls0 + 1;
        P.RespawnAt(P.GlobalPosition, 0f);
        DefeatRules.ForceInFight = false;
        if (IsInstanceValid(c)) c.QueueFree();
        StoryFlags.ClearPrefix("companion.");
        await Frames(3);
        Check(c != null && downed && shielded && up && secondDies,
            "stone the companion catches one killing blow a fight: the player drops to 1, is pulled up, and the next killing blow is a defeat",
            $"companion={c != null} downed={downed} shielded={shielded} up={up} hp={P.Health.Current:0} secondDies={secondDies}", "stone");

        // 4. the first death by origin: interception, white flash (stone behind it), the light's few lines, the wake
        var root = GetTree().CurrentScene;
        bool talksOk = true, stoneHidden = true, woke = true; string why = "";
        foreach (var origin in new[] { "family", "orphan", "escaped" })
        {
            StoryFlags.Clear(); QuestLog.Reset();
            WorldState.Set("origin", origin);
            Campaign.QuestRoute = "slice_v1"; Campaign.QuestSkipTo = "";
            var run = Campaign.Begin(root, P, "1.1");
            for (int i = 0; i < 40 && run.FestivalLevel == null; i++) await Frames(1);
            for (int i = 0; i < 6000 && !run.FirstDeathTalks.Contains("pro_first_wake_" + origin) && run.FestivalLevel != null; i++)
            {
                if (run.Ui != null && run.Ui.CardOpen) run.Ui.Choice = 0;
                else if (i % 10 == 9 && run.FirstDeathTalks.Count == 0) run.DebugComplete();
                await Frames(1);
            }
            for (int i = 0; i < 120 && P.CutsceneLock; i++) { if (run.Ui != null && run.Ui.CardOpen) run.Ui.Choice = 0; await Frames(1); }
            string light = origin == "escaped" ? "pro_first_light_escaped" : "pro_first_light";
            var want = new[] { "pro_first_death_" + origin, light, "pro_first_wake_" + origin };
            bool order = run.FirstDeathTalks.SequenceEqual(want) && StoryFlags.Has("cutscene.cs_p_first_" + origin) && run.LockedPressesHeld > 0;
            talksOk &= order; stoneHidden &= run.FirstDeathWasStone; woke &= !P.IsStone && StoryFlags.Has(Campaign.FlagFirstDeath);
            why += $"{origin}: scene={StoryFlags.Has("cutscene.cs_p_first_" + origin)} held={run.LockedPressesHeld} talks=[{string.Join(",", run.FirstDeathTalks)}] stone={run.FirstDeathWasStone} wokeFlesh={!P.IsStone} ";
            Campaign.QuestRoute = ""; Remiris.Systems.QuestCampaign.Stop(); run.Shutdown();
            await Frames(2);
        }
        StoryFlags.Clear(); QuestLog.Reset();
        Check(talksOk && stoneHidden && woke,
            "stone the first death plays by origin after the attack: the interception, the stone behind a white flash, the light's lines, and the wake in flesh",
            why, "stone");

        // 4b. story lane 12/10: the three origin scenes are locked on a first playthrough, open in New Game+
        {
            var errs = new System.Collections.Generic.List<string>();
            bool locked = new[] { "family", "orphan", "escaped" }.All(o => Cutscene.Load("cs_p_first_" + o, errs) is { LockedFirstView: true });
            bool talkLocked = Campaign.TalkLocked("pro_first_light");
            StoryFlags.Set("ngplus.seen.festival");
            bool ngOpen = !Campaign.TalkLocked("pro_first_light");
            StoryFlags.Clear("ngplus.seen.festival");
            Check(locked && talkLocked && ngOpen && errs.Count == 0,
                "stone the first death's origin scenes and talks can't be skipped on a first playthrough; New Game+ can",
                $"scenes={locked} talk={talkLocked} ngplus={ngOpen} errors={string.Join(";", errs)}", "stone");
        }

        // 5. spoiler guard: no first-hour line names her or says the child came back
        var bad = new System.Text.RegularExpressions.Regex(@"\b(Ramiris|Ramiri|angel|regress\w*|again|cycle|reborn|return\w*)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        string hits = "";
        foreach (var id in new[] { "pro_first_death_family", "pro_first_death_orphan", "pro_first_death_escaped", "pro_first_light", "pro_first_light_escaped", "pro_first_wake_family", "pro_first_wake_orphan", "pro_first_wake_escaped" })
        {
            string text = FileAccess.GetFileAsString(Dialogue.Folder + id + ".json");
            foreach (System.Text.RegularExpressions.Match m in bad.Matches(string.Join("\n", text.Split('\n').Where(l => l.Contains("\"line\"")))))
                hits += id + ":" + m.Value + " ";
            if (text.Length == 0) hits += id + ":missing ";
        }
        Check(hits.Length == 0, "stone the first death's lines never name the light or say the child came back (spoiler rule)", hits.Length == 0 ? "clean" : hits, "stone");

        P.SetChildMode(wasChild);
        await Frames(2);
    }
}
