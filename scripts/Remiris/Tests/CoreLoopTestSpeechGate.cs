using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>12/16 audit job 10: the Festival's speech (and so the attack) waits for the three play beats; walking the
    /// beats in file order, as the story's skip and every bot does, still reaches it. And the Bellwright's missed bells
    /// sting once a run, inside his toll's reach. Tag: speechgate.</summary>
    async Task SpeechGateTests()
    {
        const string tag = "speechgate";
        var keep = StoryFlags.All.Where(f => f.StartsWith("fest.") || f.StartsWith("course.fest.")).ToList();
        var origin = new Vector3(4000f, 0f, 4400f);
        bool gate0 = FestivalCourse.SpeechGate; FestivalCourse.SpeechGate = true;

        // ---- straight to the crawl gap: nothing starts, a hint shows, the escape beats stay shut
        StoryFlags.ClearPrefix("fest."); StoryFlags.ClearPrefix("course.fest.");
        var lv = Blockout.Build(this, "festival", origin, null, spawnFoes: false);
        await Frames(4);
        var c = lv.Course;
        var gap = c.Beats.First(b => b.Data.Id == FestivalCourse.AttackBeat);
        var gapAt = c.W(gap.At.X, gap.At.Y, 0.1f);
        for (int i = 0; i < 5; i++) c.Step(gapAt, 0.05f, false);
        bool held = c.SpeechGated && !gap.Reached && !c.Attacked && c.GateHints == 1 && !c.Events.Contains("course.fest.crawl_gap.enter");
        // one play beat at a time: still shut until the third
        int opensAt = -1;
        foreach (var id in FestivalCourse.PlayBeats)
        {
            var b = c.Beats.First(x => x.Data.Id == id);
            c.Step(c.W(b.At.X, b.At.Y, 0.1f), 0.05f, false);
            c.Step(gapAt, 0.05f, false);
            if (gap.Reached && opensAt < 0) opensAt = c.PlayBeatsReached;
        }
        bool opened = opensAt == Constants.FestivalSpeechPlayBeats && c.Attacked && !c.SpeechGated && c.Events.Contains("course.fest.crawl_gap.enter");
        lv.QueueFree();
        await Frames(3);

        // ---- the story's skip and the bots take the beats in file order: the speech starts with no detour
        StoryFlags.ClearPrefix("fest."); StoryFlags.ClearPrefix("course.fest.");
        lv = Blockout.Build(this, "festival", origin, null, spawnFoes: false);
        await Frames(4);
        c = lv.Course;
        int steps = 0; bool inOrder = false;
        for (int i = 0; i < 12 && !c.Attacked; i++)
        {
            var next = c.Beats.FirstOrDefault(b => !b.Reached);   // Campaign.AdvanceFestival's skip
            if (next == null) break;
            var at = c.W(next.At.X, next.At.Y, 0.2f);
            c.Step(at, 0.5f, false); c.Step(at, 0.5f, false);
            steps++;
        }
        inOrder = c.Attacked && c.GateHints == 0 && steps <= c.Beats.FindIndex(b => b.Data.Id == FestivalCourse.AttackBeat) + 1;
        lv.QueueFree();
        await Frames(3);
        StoryFlags.ClearPrefix("fest."); StoryFlags.ClearPrefix("course.fest.");
        foreach (var f in keep) StoryFlags.Set(f);
        FestivalCourse.SpeechGate = gate0;
        Check(held && opened && inOrder,
            "speech gate: the crawl gap does not start the Festival's speech until the lamp tender, the stall tag and the bell game have been reached (a hint says so); beats taken in file order, as the skip and the bots take them, reach the speech with no detour",
            $"held={held} opensAt={opensAt} opened={opened} inOrder={inOrder} steps={steps}", tag);
    }
}
