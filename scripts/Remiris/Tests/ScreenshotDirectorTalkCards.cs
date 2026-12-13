using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>12/13 dialogue overhaul: the new talk cards for Oriid to look at. `tests/screenshots.tscn -- --talk-cards`
/// writes screenshots/talk_*.png: a Chapter 1 beat with its cut-in, the same beat with paragraph replies, the writ's four
/// replies, a companion on the wheel, and two tier 2 regulars reacting to what you remember and to the crowd.</summary>
public partial class ScreenshotDirector
{
    async Task TalkCardShots()
    {
        var ui = new StoryUi { Name = "TalkCardShots" }; AddChild(ui);
        var wheel = new Remiris.UI.TalkWheelUi { Name = "TalkCardWheel" }; AddChild(wheel);
        await Frames(2);
        string tag = $"{GetTree().Root.Size.X}x{GetTree().Root.Size.Y}";
        (Dialogue.Session s, List<Dialogue.Session.Para> beat) Beat(string talk, int skip = 0)
        {
            var d = Dialogue.Load(talk, new List<string>());
            var s = new Dialogue.Session(d);
            var b = s.TakeBeat();
            for (int i = 0; i < skip && !s.Done; i++) { s.Choose(0); b = s.TakeBeat(); }
            return (s, b);
        }
        async Task Card(string name, Dialogue.Session s, List<Dialogue.Session.Para> beat, bool cutIn)
        {
            string who = s.Who == "Narration" ? "" : s.Who;
            var opts = s.Options;
            var said = opts.Where(o => !o.Interrupt).ToList();
            ui.Open(who, StoryUi.BeatText(beat, who), cutIn ? System.Array.Empty<string>() : said.Count == 0 ? new[] { "Continue" } : said.Select(StoryUi.ReplyText).ToArray());
            if (cutIn && TalkWheel.InterruptOf(opts) is { } intr) wheel.ShowInterrupt(TalkWheel.ShortOf(opts[intr.index]), 30f);
            await Frames(10);
            Save(await View(), $"talk_{tag}_{name}.png");
            ui.Close(); wheel.TakeInterrupt(); wheel.Close(); await Frames(3);
        }
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "talk.");
        var (saw, sawBeat) = Beat("ch1_saw");
        await Card("01_ch1_saw_cut_in", saw, sawBeat, true);
        await Card("02_ch1_saw_replies", saw, sawBeat, false);
        var (writ, _) = Beat("ch1_writ");
        writ.Choose(1); var writBeat = writ.TakeBeat();   // "Talk. Now." then the cloak and Ysra's offer
        while (!writ.Done && writ.Options.Count == 0) { writ.Choose(0); writBeat = writ.TakeBeat(); }
        await Card("03_ch1_writ_offer", writ, writBeat, false);
        var (lusk, luskBeat) = Beat("ch1_writ");
        await Card("04_ch1_writ_kick_cut_in", lusk, luskBeat, true);
        // a companion on the wheel: Saiya at night
        {
            var d = Dialogue.Load("rm_saiya_night", new List<string>());
            var s = new Dialogue.Session(d); var b = s.TakeBeat();
            while (!s.Done && s.Options.Count < 2) { s.Choose(0); b = s.TakeBeat(); }
            wheel.Open(s.Who, StoryUi.BeatText(b, s.Who), TalkWheel.Arrange(s.Options));
            await Frames(10);
            Save(await View(), $"talk_{tag}_05_companion_wheel.png");
            wheel.Close(); await Frames(3);
        }
        // tier 2 regulars: Hesper when you remember the wrong lamps; Widow Ansel when the crowd has turned on you
        StoryFlags.Set("knows.wrong_lamps");
        var (hes, hesBeat) = Beat("ring_hesper");
        await Card("06_regular_hesper_knows", hes, hesBeat, false);
        StoryFlags.Clear("knows.wrong_lamps");
        WorldState.Set(TalkRing.CrowdKey + "lucendra", -40);
        var (ans, ansBeat) = Beat("ring_ansel");
        await Card("07_regular_ansel_hostile_crowd", ans, ansBeat, false);
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "talk.");
        ui.QueueFree(); wheel.QueueFree();
    }
}
