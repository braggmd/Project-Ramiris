using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>Oriid's card 12/16 (option A): New Game asks where the player wakes on the morning of the Festival, after the
    /// difficulty and the weapon hand. The pick is the origin the Festival starts from, and the story's own origin card does
    /// not ask again. Tag: originpick.</summary>
    async Task OriginPickTests()
    {
        const string tag = "originpick";
        var saved = StoryFlags.All.ToList();
        var hand0 = GameSettings.Handedness; var prim0 = GameSettings.PrimaryHand;
        UI.TitleScreen.DryRun = true; SceneSwitcher.DryRun = true;
        var title = GD.Load<PackedScene>(SceneSwitcher.TitlePath).Instantiate<UI.TitleScreen>();
        AddChild(title); await Frames(4);
        // the order: difficulty, then the hand, then the origin; back from the origin goes to the hand
        title.NewGame.EmitSignal(BaseButton.SignalName.Pressed); await Frames(1);
        bool diffFirst = title.Difficulty.Visible && !title.Origin.Visible;
        title.Difficulty.Confirm(); await Frames(1);
        bool handNext = title.Handed.Visible && !title.Origin.Visible;
        title.Handed.Confirm(); await Frames(1);
        bool originThird = title.Origin.Visible && !title.Started && title.SubOpen && title.Origin.Selected == 0;
        bool words = UI.OriginPicker.Plates.Select(p => p.origin).SequenceEqual(Levels.FestivalCourse.Origins);
        var picks = new System.Collections.Generic.List<string>();
        foreach (var want in Levels.FestivalCourse.Origins)
        {
            title.Origin.Open();
            title.Origin.Move(UI.OriginPicker.IndexOf(want) - title.Origin.Selected);
            title.Origin.Confirm(); await Frames(1);
            picks.Add($"{want}:{(title.Started && title.LastRequest == "new" && Campaign.PendingOrigin == want && WorldState.Get("origin") == want ? "ok" : $"pending={Campaign.PendingOrigin} ws={WorldState.Get("origin")}")}");
        }
        bool picked = picks.All(p => p.EndsWith(":ok"));
        title.QueueFree(); await Frames(2);
        UI.TitleScreen.DryRun = false; SceneSwitcher.DryRun = false;
        Campaign.PendingOrigin = null;

        // the pick is where the Festival starts, and the story's origin card has one talk left (so it asks nothing)
        bool starts = true, oneTalk = true; string why = "";
        var lv = Levels.Blockout.Build(this, "festival", new Vector3(4000f, 0f, 4800f), null, spawnFoes: false);
        await Frames(4);
        var c = lv.Course;
        var spots = Levels.FestivalCourse.Origins.Select(o => c.StartFor(o)).ToList();
        starts = spots.Distinct().Count() == 3;
        lv.QueueFree(); await Frames(2);
        foreach (var o in Levels.FestivalCourse.Origins)
        {
            StoryFlags.Clear(); WorldState.Set("origin", o);
            var mine = new[] { "pro_origin_family", "pro_origin_orphan", "pro_origin_escaped" }.Where(Remiris.Systems.QuestCampaign.ForThisPlayer).ToList();
            if (mine.Count != 1 || mine[0] != "pro_origin_" + o) { oneTalk = false; why += $"{o}=[{string.Join(",", mine)}] "; }
        }
        StoryFlags.Load(saved);
        GameSettings.Handedness = hand0; GameSettings.PrimaryHand = prim0;
        Check(diffFirst && handNext && originThird && words && picked && starts && oneTalk,
            "origin pick: New Game asks difficulty, weapon hand, then where the player wakes (Family flat, Orphan hall, Escaped); the pick is the Festival's origin and start spot, and the story's origin card has nothing left to ask",
            $"diffFirst={diffFirst} handNext={handNext} originThird={originThird} words={words} picks=[{string.Join(" ", picks)}] starts={starts} oneTalk={oneTalk} {why}", tag);
    }
}
