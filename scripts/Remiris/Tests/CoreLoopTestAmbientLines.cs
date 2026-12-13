using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Remiris.Core;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>Systems lane 12/10: the ambient line player (barks, walking banter, law barks, street lines).</summary>
    async Task AmbientLineTests()
    {
        var flags0 = StoryFlags.All.ToList();
        var show0 = AmbientLines.Show; var fight0 = AmbientLines.InFight; var busy0 = AmbientLines.Busy; var clock0 = AmbientLines.Clock; var talk0 = AmbientLines.PlayTalk;
        double now = 1000;
        var shown = new List<(string talk, string who, string line)>();
        AmbientLines.Clock = () => now;
        AmbientLines.Show = (t, w, l, _) => shown.Add((t, w, l));
        AmbientLines.InFight = () => false; AmbientLines.Busy = () => false;
        AmbientLines.Install();
        AmbientLines.Reset();
        void Party(params string[] ids) { WorldState.Set("party.slot1", ids.Length > 0 ? ids[0] : ""); WorldState.Set("party.slot2", ids.Length > 1 ? ids[1] : ""); }
        void Finish() { for (int i = 0; i < 12 && AmbientLines.Current.Length > 0; i++) { now += AmbientLines.LineSeconds + 0.1; AmbientLines.Tick(1.0); } }

        // ---- the table covers every silent line, with known triggers and places
        var errs = AmbientLines.Validate();
        var kinds = AmbientLines.Rows.GroupBy(r => r.Kind).ToDictionary(g => g.Key, g => g.Count());
        Check(errs.Count == 0 && kinds.GetValueOrDefault("bark") == 57 && kinds.GetValueOrDefault("banter") == 16 && kinds.GetValueOrDefault("law") == 49 && kinds.GetValueOrDefault("street") >= 80,
            "ambient: every companion bark, walking banter, law bark and street line has a row saying when it plays (a known trigger, place and speaker)",
            $"errs=[{string.Join("; ", errs.Take(3))}] kinds={string.Join(",", kinds.Select(k => k.Key + "=" + k.Value))}", "ambient");

        // ---- a good deed: the companion with you says their line, over their body and on the bar; the gap holds the next
        Party("kaelin");
        Virtues.NoCount = false;
        Virtues.Act("aqua", 2f, "Helped");
        bool good = AmbientLines.Played.LastOrDefault() == "bk_kaelin_good" && shown.Any(s => s.talk == "bk_kaelin_good" && s.who == "Kaelin Windreed");
        Finish();
        int before = AmbientLines.Played.Count;
        now += 5; Virtues.Act("aqua", -4f, "CruelKill");
        bool gap = AmbientLines.Played.Count == before;
        now += AmbientLines.BarkGapSeconds + 1; Virtues.Act("aqua", -4f, "CruelKill");
        bool evil = AmbientLines.Played.LastOrDefault() == "bk_kaelin_evil";
        Finish();
        Party("lirael");
        now += AmbientLines.BarkGapSeconds + 1; Virtues.Act("aqua", 2f, "Helped");
        bool other = AmbientLines.Played.LastOrDefault() == "bk_lirael_good";
        Finish();
        Check(good && gap && evil && other,
            "ambient: a good or cruel deed draws the line of the companion travelling with you, one bark per gap; nobody who is away speaks",
            $"good={good} gap={gap} evil={evil} other={other} played=[{string.Join(",", AmbientLines.Played.TakeLast(4))}]", "ambient");

        // ---- a trust track rising draws that companion's lantern or iron line; Wade's lines are gesture cards
        Party("wade");
        now += AmbientLines.BarkGapSeconds + 1;
        CompanionRules.AddTrack("wade", "lantern", 3);
        bool wade = AmbientLines.Played.LastOrDefault() == "bk_wade_lantern" && shown.Last().who == "Narration";
        Finish();
        Check(wade, "ambient: Wade's lantern line plays when his lantern trust rises, as a gesture card (he never speaks)",
            $"last={AmbientLines.Played.LastOrDefault()} who={shown.LastOrDefault().who}", "ambient");

        // ---- law: a guard catching you voices a caught line from its pool, never the same one twice running
        now += 100; LawDriver.Say("guard", "caught"); string c1 = AmbientLines.Current; Finish();
        now += 100; LawDriver.Say("guard", "caught"); string c2 = AmbientLines.Current; Finish();
        now += 100; AmbientLines.Fire("law", AmbientLines.LevelPool(1, 0)); string lost = AmbientLines.Current; Finish();
        Check(c1.StartsWith("lb_guard_caught_") && c2.StartsWith("lb_guard_caught_") && c1 != c2 && lost.StartsWith("lb_guard_lost_"),
            "ambient: law moments voice a line from their pool (lb_role_state_N), never the same one twice in a row; losing the guard draws a lost line",
            $"c1={c1} c2={c2} lost={lost}", "ambient");

        // ---- street lines: in the city after the Pyre, a passer-by's line plays once and counts as heard
        Party();
        StoryFlags.Set("labyrinth.pyre.cleared");
        WorldState.Set("place", "lumen_ring");
        string heardEnd = "";
        System.Action<string> onEnd = id => heardEnd = id;
        Dialogue.Ended += onEnd;
        now += AmbientLines.StreetGapSeconds + 1;
        string street = AmbientLines.Street();
        Finish();
        Dialogue.Ended -= onEnd;
        WorldState.Set("place", "w_lab_volt");
        now += AmbientLines.StreetGapSeconds + 1;
        string away = AmbientLines.Street();
        Finish(); // an echo row may stand at a labyrinth (12/13)
        Check(street != null && street.StartsWith("fh_city_") && StoryFlags.Has("scene." + street) && heardEnd == street && (away == null || !away.StartsWith("fh_city_")),
            "ambient: a street line plays where its row says once its need holds, then counts as heard (scene flag, talk ended); out of the city it waits",
            $"street={street} heardEnd={heardEnd} away={away}", "ambient");

        // ---- walking banter: a pair travelling together gets their exchanges in order; party flags follow
        Party("kaelin", "lirael");
        AmbientLines.SyncFlags();
        bool sync = StoryFlags.Has("comp.kaelin.state=party") && StoryFlags.Has("comp.lirael.state=party") && !StoryFlags.Has("comp.wade.state=party");
        foreach (var t in new[] { "bt_kaelin_lirael_1", "bt_kaelin_lirael_2", "bt_kaelin_lirael_3" }) StoryFlags.Clear("scene." + t);
        int shownWait = shown.Count;
        string w1 = AmbientLines.Walk(); Finish();
        int lines1 = shown.Count - shownWait;
        string w2 = AmbientLines.Walk(); Finish();
        Check(sync && w1 == "bt_kaelin_lirael_1" && w2 == "bt_kaelin_lirael_2" && lines1 == 2,
            "ambient: walking banter plays a travelling pair's exchanges in order, each line in turn; comp.<id>.state=party follows the party",
            $"sync={sync} w1={w1} w2={w2} lines1={lines1}", "ambient");

        // ---- in a fight or a talk, barks and street lines wait (law lines do not)
        AmbientLines.InFight = () => true;
        Party("rhen");
        now += AmbientLines.BarkGapSeconds + 1;
        string inFight = AmbientLines.Fire("deed", "good");
        string lawInFight = AmbientLines.Fire("law", "guard_l2");
        Finish();
        Check(inFight == null && lawInFight != null && lawInFight.StartsWith("lb_guard_l2_"),
            "ambient: no bark or street line in a fight; the guard's warrant call still comes",
            $"inFight={inFight} law={lawInFight}", "ambient");

        // ---- round 6 (12/13): a wait or a night's sleep gets a companion's answer, and its line follows the writ
        Party("saiya");
        now += AmbientLines.BarkGapSeconds + 1;
        AmbientLines.InFight = () => false; Finish(); int shownSlept = shown.Count;
        string waitWhy = Remiris.Systems.PassTime.Hours(1);
        bool waited = waitWhy == "" && AmbientLines.Played.LastOrDefault() == "bk_saiya_waited" && shown.Count > shownSlept;
        Finish();
        bool writHad = StoryFlags.Has("flame.writ.taken"); StoryFlags.Set("flame.writ.taken");
        now += AmbientLines.BarkGapSeconds + 1;
        string slept = AmbientLines.Fire("wait", "sleep");
        string sleptLine = shown.LastOrDefault().line ?? "";
        Finish();
        if (!writHad) StoryFlags.Clear("flame.writ.taken");
        Check(waited && slept == "bk_saiya_slept" && sleptLine.Contains("writ"),
            "ambient: waiting an hour or sleeping gets a companion's line, and the line follows the Flame writ (alts)",
            $"wait={waitWhy}|{AmbientLines.Played.LastOrDefault()} waited={waited} slept={slept} line={sleptLine}", "ambient");

        AmbientLines.Show = show0; AmbientLines.InFight = fight0; AmbientLines.Busy = busy0; AmbientLines.Clock = clock0; AmbientLines.PlayTalk = talk0;
        AmbientLines.Reset();
        StoryFlags.Load(flags0);
        await Task.CompletedTask;
    }
}
