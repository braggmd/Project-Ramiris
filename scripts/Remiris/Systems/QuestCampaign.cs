using System;
using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// Data-driven campaign driver (systems thread 12/02; Content completeness audit v1, gap 1). It walks a route's quest
/// list (data/tests/routes/&lt;route&gt;.json, e.g. slice_v1 = Prologue to the Pyre labyrinth cleared) in order, one quest
/// at a time, instead of the hand-coded chapters. It never loads scenes or plays talks itself: the game asks it what is
/// next (<see cref="Current"/>, <see cref="Step"/>, <see cref="NextTalks"/>, <see cref="Where"/>), plays that, and the
/// driver moves on when <see cref="Dialogue.Ended"/> fires, a scene flag is set, or <see cref="Poke"/> is called.
/// Off by default (<see cref="Enabled"/>): the old chapter code in Campaign.cs keeps running until the slice passes.
/// State lives in world values (quest.&lt;id&gt; via QuestLog, plus quest.route and quest.pin) so it saves with the run.
/// </summary>
public static class QuestCampaign
{
    public const string RouteKey = "quest.route", PinKey = "quest.pin";
    public static bool Enabled { get; private set; }
    public static QuestData.Route Route { get; private set; }
    /// <summary>The quest id the journal pins: the first route quest not done or failed. Empty when the route is finished.</summary>
    public static string Current { get; private set; } = "";
    public static bool Finished => Enabled && Current.Length == 0;
    /// <summary>Raised with the new current quest id ("" when the route ends).</summary>
    public static event Action<string> QuestChanged;
    /// <summary>Raised with the act name when the driver moves the story into a new act.</summary>
    public static event Action<string> ActChanged;
    /// <summary>Talks the driver has seen end while it ran, in order (for tests and the playtest log).</summary>
    public static readonly List<string> Played = new();

    static string _stopAfter = "";

    /// <summary>Start (or resume from a save) on a route. Loads the quest files if needed. Returns problems, empty when fine.</summary>
    public static List<string> Start(string routeName)
    {
        var errs = new List<string>();
        if (!QuestLog.Loaded) QuestLog.Load(errs);
        Route = QuestData.LoadRoute(routeName, errs, new HashSet<string>(QuestLog.All.Keys));
        if (Route == null) { Enabled = false; return errs; }
        _stopAfter = ReadStopAfter(routeName);
        Stop();
        Enabled = true;
        WorldState.Set(RouteKey, routeName);
        Dialogue.Ended += OnTalkEnded;
        StoryFlags.FlagSet += OnFlag;
        Current = "";
        Advance();
        return errs;
    }

    /// <summary>Resume after a save load: the route name was saved in quest.route.</summary>
    public static List<string> Resume() => WorldState.Get(RouteKey) is { Length: > 0 } r ? Start(r) : new List<string> { "quest campaign: no route in this save" };

    public static void Stop()
    {
        Dialogue.Ended -= OnTalkEnded;
        StoryFlags.FlagSet -= OnFlag;
        Enabled = false;
    }

    static bool _busy;
    static void OnTalkEnded(string id)
    {
        if (!Enabled) return;
        StoryFlags.Set("scene." + id);   // a talk counts as played when it ends, whoever started it
        Played.Add(id);
        Poke();
    }
    static void OnFlag(string f) { if (Enabled && !_busy && (f.StartsWith("scene.") || f.StartsWith("labyrinth.") || f.StartsWith("power."))) Poke(); }

    /// <summary>Re-check the current quest after anything happened in play. Safe to call any time.</summary>
    public static void Poke()
    {
        if (!Enabled || _busy) return;
        _busy = true;
        try { Advance(); } finally { _busy = false; }
    }

    static void Advance()
    {
        for (int guard = 0; guard < 64; guard++)
        {
            string next = Route.Quests.FirstOrDefault(id => QuestLog.State(id) is not ("done" or "failed")) ?? "";
            if (_stopAfter.Length > 0 && QuestLog.State(_stopAfter) == "done") next = "";
            if (next.Length > 0 && QuestLog.All.TryGetValue(next, out var q))
            {
                // 12/31: a quest open in several acts (a priest hunt: 1 to 3) stays in the act the story is in. It used to take its
                // first, so the Open Board sent the story back to Chapter 2 and its title.
                string act = q.Acts.Length == 0 || q.Acts.Contains(QuestLog.Act) ? QuestLog.Act : q.Acts[0];
                if (act != QuestLog.Act) { QuestLog.Act = act; ActChanged?.Invoke(act); }
            }
            QuestLog.Refresh();
            if (next.Length > 0 && QuestLog.State(next) is "done" or "failed") continue;   // finished by this refresh: look again
            if (next != Current)
            {
                Current = next;
                WorldState.Set(PinKey, next);
                QuestChanged?.Invoke(next);
            }
            return;
        }
    }

    /// <summary>The step the journal shows for the current quest, or null.</summary>
    public static QuestData.Step Step => Current.Length > 0 ? QuestLog.Current(Current) : null;

    /// <summary>Where the current quest happens (the quest file's "where").</summary>
    public static string Where => Current.Length > 0 && QuestLog.All.TryGetValue(Current, out var q) ? q.Where : "";

    /// <summary>The talks that would move the current step on, in the order to offer them: talks for this player's
    /// household and origin first, then the rest. Only talks named by an unmet scene:/talked: check of the step.</summary>
    public static List<string> NextTalks()
    {
        var s = Step;
        if (s == null) return new();
        var want = new List<string>();
        foreach (var check in s.Done)
        {
            if (QuestCheck.Holds(check)) continue;
            foreach (var side in check.Split('|'))
            {
                string c = side.Trim();
                int colon = c.IndexOf(':');
                if (colon > 0 && c[..colon] is "scene" or "talked" && !c.StartsWith('!')) { string t = c[(colon + 1)..]; if (!want.Contains(t)) want.Add(t); }
            }
        }
        return want.OrderBy(t => ForThisPlayer(t) ? 0 : 1).ToList();
    }

    /// <summary>The checks of the current step that no talk can meet (labyrinth rooms, places, items): the level or
    /// system that owns them has to set them.</summary>
    public static List<string> NonTalkChecks()
    {
        var s = Step;
        if (s == null) return new();
        return s.Done.Where(c => !QuestCheck.Holds(c) && !c.Split('|').Any(x => x.Trim().StartsWith("scene:") || x.Trim().StartsWith("talked:"))).ToList();
    }

    static readonly string[] Households = { "brin", "pell", "rook", "tovik" };
    static readonly string[] Origins = { "family", "orphan", "escaped" };
    /// <summary>False for a talk written for another household or origin than this player's (a1_skip_pell when the player
    /// lives with Brin). Talks with no household or origin in the name are for everyone.</summary>
    public static bool ForThisPlayer(string talk)
    {
        string house = Households.FirstOrDefault(h => StoryFlags.Has("household." + h)) ?? (StoryFlags.Has("household.none") ? "none" : "");
        // 12/16 audit: the shelter elder's Act 1 talks (a1_*_none) are for a player with no household, and a household's
        // talks are not for that player; a step can then list the five as alternatives
        if (talk.StartsWith("a1_") && talk.EndsWith("_none") && house.Length > 0 && house != "none") return false;
        string origin = WorldState.Get("origin");
        var parts = talk.Split('_');   // household names sit after the place word: a1_door_pell, a1_job_pell_pay (kf_rook_dais is the King's finger)
        for (int i = 2; i < parts.Length; i++) if (Households.Contains(parts[i]) && house.Length > 0 && parts[i] != house) return false;
        foreach (var o in Origins) if (talk.EndsWith("_" + o) && origin.Length > 0 && o != origin) return false;
        // story lane 12/10: the Warrenkin gate reads one heart band (or holds the reckoning when the Warren is hostile)
        if (talk.StartsWith("rf_read_") && talk != "rf_read_entry") return RabbitFolk.Read() != RabbitFolk.Pass.Hostile && talk == "rf_read_" + HeartBands.Band;
        if (talk == "rf_reckoning") return RabbitFolk.Read() == RabbitFolk.Pass.Hostile;
        return true;
    }

    /// <summary>The route's expected end flags that are not set yet.</summary>
    public static List<string> MissingExpected() => Route == null ? new() : Route.ExpectFlags.Where(f => !QuestCheck.Holds(f)).ToList();

    static string ReadStopAfter(string routeName)
    {
        string path = QuestData.RouteFolder + routeName + ".json";
        if (!Godot.FileAccess.FileExists(path)) return "";
        string value = ReadRouteField(Godot.FileAccess.GetFileAsString(path), "ending_act", "stop_after", out string warning);
        if (warning.Length > 0) Godot.GD.PushWarning("[quest campaign] " + path + ": " + warning);
        return value;
    }

    /// <summary>One string field under a route object. Broken JSON returns "" and explains why in <paramref name="warning"/>
    /// (empty when the read was fine). A missing field is also "" with no warning.</summary>
    public static string ReadRouteField(string json, string group, string field, out string warning)
    {
        warning = "";
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(json,
                new System.Text.Json.JsonDocumentOptions { CommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (doc.RootElement.TryGetProperty(group, out var ea) && ea.TryGetProperty(field, out var sa)) return sa.GetString() ?? "";
        }
        catch (System.Text.Json.JsonException ex)
        {
            warning = group + "." + field + " unreadable (" + ex.Message + ")";
        }
        return "";
    }

    public sealed class PlayReport
    {
        public bool Reached;
        public int Quests, Talks, OtherHouseholdTalks, NonTalkForced, Steps, OptionsPicked;
        public readonly List<string> ActOrder = new(), QuestOrder = new(), Missing = new(), OtherHouseholdNeeded = new(), Problems = new();
    }

    /// <summary>KI-26 (12/03): the route bot walks each talk node by node like a player, so options' flags, standing and
    /// Heart notes land. At a node the route's "choices" names (talk -> node -> goto) it takes that option; elsewhere the
    /// first open one (a Heart-tagged node leans good, or evil on a route that expects an evil run). A talk with no
    /// dialogue file just ends. Returns how many options were picked.</summary>
    public static bool WalkTalks = true;

    /// <summary>What the last scenes decide, which a quest route alone never runs: the Act 5 accounting
    /// (mirrors Campaign.Act5Door: an evil run is more than half of the tagged choices) and, on a stair route, the full
    /// Awakening at the top step (Field Grammar is not modelled by the bot, so it counts as full).</summary>
    static void EndOfRouteRules()
    {
        Virtues.StampEvilRun();   // design audit 12/16: the one ending rule's evil run (Story/EndingRule.cs)
        if (ReadEndingPlace() == "stair_of_seven") Ascension.TryFull(100);
    }

    static string ReadEndingPlace()
    {
        string path = QuestData.RouteFolder + WorldState.Get(RouteKey) + ".json";
        if (!Godot.FileAccess.FileExists(path)) return "";
        string value = ReadRouteField(Godot.FileAccess.GetFileAsString(path), "ending_act", "place", out string warning);
        if (warning.Length > 0) Godot.GD.PushWarning("[quest campaign] " + path + ": " + warning);
        return value;
    }

    static int PlayTalk(string talk)
    {
        if (!WalkTalks) { Dialogue.RaiseEnded(talk); return 0; }
        // the player's age as the campaign sets it: adult from the Awakening, so Act 2 on (adult-only options, the
        // evil roads among them, are open to the bot as they are to a player)
        if (AgeStage.Current != Age.Adult && (StoryFlags.Has("campaign.awakened") || QuestLog.Act is "2" or "3" or "4" or "5" or "epilogue"))
            AgeStage.Set(Age.Adult);
        var errs = new List<string>();
        var script = Godot.FileAccess.FileExists(Dialogue.Folder + talk + ".json") ? Dialogue.Load(talk, errs) : null;
        if (script == null || errs.Count > 0) { Dialogue.RaiseEnded(talk); return 0; }
        var run = new Dialogue.Session(script);
        if (run.Done) { Dialogue.RaiseEnded(talk); return 0; }
        Dictionary<string, string> picks = null;
        Route?.Choices.TryGetValue(talk, out picks);
        int picked = 0;
        // where the route names no option, a Heart-tagged node leans the way the route's ending needs
        string lean = Route != null && Route.ExpectFlags.Contains(Virtues.FlagEvilRun) ? "evil" : "good";
        for (int guard = 0; guard < 200 && !run.Done; guard++)
        {
            var opts = run.Options;
            int i = 0;
            if (opts.Count > 0)
            {
                int leaning = opts.FindIndex(o => o.Heart == lean);
                if (leaning >= 0) i = leaning;
                if (picks != null && picks.TryGetValue(run.Current.Id, out var want))
                {
                    int at = opts.FindIndex(o => o.Goto == want);
                    if (at >= 0) i = at;
                }
                picked++;
            }
            run.Choose(i);
        }
        if (!run.Done) Dialogue.RaiseEnded(talk);
        return picked;
    }

    /// <summary>Plays a route the way a player would: on each step it ends the talks <see cref="NextTalks"/> offers (this
    /// household and origin first) through <see cref="Dialogue.Ended"/>, and sets only the non-talk checks that a level
    /// or system owns. It reports where a step needed another household's talk (quest data a real player cannot meet).
    /// Restores every flag and world value afterwards.</summary>
    public static PlayReport PlayRoute(string routeName, string household = "brin", string origin = "family")
    {
        var rep = new PlayReport();
        var snapshot = StoryFlags.All.ToList();
        string act0 = QuestLog.Act;
        bool pay0 = QuestLog.PayRewards;
        QuestLog.PayRewards = false;   // the bot plays the route; soul XP lives outside the flags it restores
        try
        {
            StoryFlags.Clear(); QuestLog.Reset(); Played.Clear();
            StoryFlags.Set("household." + household); WorldState.Set("origin", origin);
            void Acts(string a) => rep.ActOrder.Add(a);
            void Qs(string q) { if (q.Length > 0) rep.QuestOrder.Add(q); }
            ActChanged += Acts; QuestChanged += Qs;
            try
            {
                rep.Problems.AddRange(Start(routeName));
                if (!Enabled) return rep;
                for (int guard = 0; guard < 400 && !Finished; guard++)
                {
                    string q = Current;
                    var talks = NextTalks();
                    if (talks.Count > 0)
                    {
                        string t = talks[0];
                        if (!ForThisPlayer(t)) { rep.OtherHouseholdTalks++; rep.OtherHouseholdNeeded.Add($"{q}: {t}"); }
                        rep.Talks++;
                        rep.OptionsPicked += PlayTalk(t);
                    }
                    else
                    {
                        var other = NonTalkChecks();
                        if (other.Count == 0 && QuestLog.State(q) != "active")
                            foreach (var c in QuestLog.All[q].Heard.Concat(QuestLog.All[q].Start)) if (!QuestCheck.Holds(c)) other.Add(c);
                        if (other.Count == 0) { rep.Problems.Add($"{q}: stuck, nothing to play or set"); break; }
                        foreach (var c in other) { QuestCheck.Force(c); rep.NonTalkForced++; }
                        Poke();
                    }
                    if (Current != q) rep.Steps++;
                }
                rep.Quests = rep.QuestOrder.Count;
                EndOfRouteRules();
                rep.Missing.AddRange(MissingExpected());
                rep.Reached = Finished && rep.Missing.Count == 0;
            }
            finally { ActChanged -= Acts; QuestChanged -= Qs; Stop(); }
        }
        finally { StoryFlags.Load(snapshot); QuestLog.Act = act0; Current = ""; QuestLog.PayRewards = pay0; }
        return rep;
    }

    /// <summary>Self-test: plays the slice route (Brin household, Loving family) to the end the way a player would.
    /// Errors: the route does not reach its end, acts or quests come out of order, a non-talk check was needed where a
    /// talk should do. Talks only another household could see are warnings (quest data for the story thread).</summary>
    public static List<string> Validate(string routeName = "slice_v1")
    {
        var errs = new List<string>();
        if (!Godot.FileAccess.FileExists(QuestData.RouteFolder + routeName + ".json")) return errs;
        var rep = PlayRoute(routeName);
        foreach (var p in rep.Problems) errs.Add("quest campaign: " + p);
        if (!rep.Reached) errs.Add($"quest campaign: {routeName} did not reach its end (quests {rep.Quests}, missing {string.Join(", ", rep.Missing)})");
        var order = Route?.Quests.Where(rep.QuestOrder.Contains).ToList() ?? new();
        if (!order.SequenceEqual(rep.QuestOrder)) errs.Add("quest campaign: quests came out of route order: " + string.Join(" > ", rep.QuestOrder));
        for (int i = 1; i < rep.ActOrder.Count; i++)
            if (Array.IndexOf(QuestData.ActNames, rep.ActOrder[i]) < Array.IndexOf(QuestData.ActNames, rep.ActOrder[i - 1])) errs.Add("quest campaign: the act went backwards: " + string.Join(" > ", rep.ActOrder));
        foreach (var w in rep.OtherHouseholdNeeded) Godot.GD.PushWarning("[quest campaign] a step needs a talk this household cannot see: " + w);
        LastReport = rep;
        return errs;
    }
    public static PlayReport LastReport { get; private set; }
}
