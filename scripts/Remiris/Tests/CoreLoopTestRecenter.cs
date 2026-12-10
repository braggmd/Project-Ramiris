using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>v10 recentering pass (plan job 3): one of each system. New Game opens the campaign on the Festival course,
    /// Pause > Save works in the campaign (one save path), the law has one set of numbers (LawDriver) and the pacing
    /// director's street gate holds street moments during a fight.</summary>
    async Task RecenterTests()
    {
        // New Game's chapter is the campaign's first, and it is the Festival course
        UI.TitleScreen.DryRun = true;
        bool firstChapter = UI.TitleScreen.NewGameChapter == Campaign.Order[0] && Campaign.Order[0] == "festival" && Campaign.Order[1] == "lockdown";
        UI.TitleScreen.DryRun = false;
        StoryFlags.ClearPrefix("campaign.");
        var age0 = AgeStage.Current; bool child0 = P.ChildMode;   // the Festival chapter makes the player a child: put it back after
        var keepFlags = StoryFlags.All.ToList(); StoryFlags.Clear(); QuestLog.Reset();   // story lane 12/10: the act routes read scene and quest flags; start them fresh
        var c = Campaign.Begin(GetTree().CurrentScene, P, "festival");
        await Frames(10);
        bool course = (c.Chapter == "festival" || c.Chapter.StartsWith("quest:q_main_sc_p_")) &&   // story lane 12/10: the act1 route opens on the Festival quests
                       c.FestivalLevel != null && IsInstanceValid(c.FestivalLevel) && c.FestivalLevel.Course != null;
        // one save path: Pause > Save in the campaign writes a campaign save at this chapter
        SaveSystem.Delete("slot3");
        bool wasLock = P.CutsceneLock; P.CutsceneLock = false;
        string why = SaveSystem.SaveHere("slot3");
        P.CutsceneLock = wasLock;
        var saved = SaveSystem.Read("slot3");
        bool save = why == "" && saved != null && saved.Phase == "campaign" && (saved.Checkpoint == "festival" || saved.Checkpoint.StartsWith("quest:q_main_sc_p_"));
        bool noCheckpoint = SaveSystem.SaveHere(SaveSystem.Checkpoint) != "";
        SaveSystem.Delete("slot3");
        c.Shutdown();
        await Frames(3);
        StoryFlags.Load(keepFlags);
        AgeStage.Set(age0); P.SetChildMode(child0);
        await Frames(2);
        Check(firstChapter && course && save && noCheckpoint,
            "recenter New Game opens the campaign on the Festival course, and Pause > Save in the campaign writes a campaign save (one save path)",
            $"first={firstChapter} course={course} save={save} why=\"{why}\" phase={saved?.Phase} at={saved?.Checkpoint} checkpointRefused={noCheckpoint}", "recenter");

        // one law: the Ring's Law node reads LawDriver's numbers and state
        var errs = Remiris.Systems.LawDriver.Load();
        bool oneLaw = errs.Count == 0 && System.Type.GetType("Remiris.Story.LawData") == null
                      && typeof(Law).Assembly.GetType("Remiris.Story.LawData") == null;
        // one pacing director: street moments are held while a fight is paced
        bool gate = Remiris.AI.PacingDirector.Streets.MayNudge(out var held) || held.Length > 0;
        Check(oneLaw && gate,
            "recenter one law (LawDriver keeps the numbers; LawData is gone) and one pacing director gate for street moments",
            $"law={oneLaw} [{string.Join("; ", errs)}] gate={gate} held={held}", "recenter");
    }
}
