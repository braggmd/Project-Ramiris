using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] systems lane 12/10: plays the short written lines nothing played before (story read-through
/// 12/10): companion barks (bk_), walking pair banter (bt_), law barks (lb_) and the street lines after main beats (lh_, mh_,
/// fh_). data/world/ambient_lines.json (tools/gen_ambient_lines.py) says when each one plays; the talk file's own need must
/// hold too. A line never stops the game: it floats over the speaker and runs on the subtitle bar, one at a time, never in
/// a talk or a card. Barks and street lines out of a fight only; law lines and the pull-up gesture may come in one.
///   once rows (gap 0) set scene.&lt;talk&gt; and raise Dialogue.Ended, so quests and the talk sync read them as heard;
///   repeatable rows wait their gap; law rows are pools (lb_&lt;role&gt;_&lt;state&gt;_N), never the same line twice in a row.
/// The game hears it through <see cref="Fire"/> (hooks in <see cref="Install"/>) and <see cref="Tick"/> (street, banter, hurt).</summary>
public static class AmbientLines
{
    public const string DataPath = "res://data/world/ambient_lines.json";
    public sealed record Row(string Talk, string Kind, string On, string Key, string Who, string At, float Gap, int Order, string[] Need);
    public static readonly List<Row> Rows = new();
    public static readonly HashSet<string> Settlements = new(), CultCamps = new();
    // PROTOTYPE [GUESS] defaults; the data file's "rules" block wins
    public static float LineSeconds = 3.2f, StreetGapSeconds = 75f, BarkGapSeconds = 40f, WalkSeconds = 25f, WalkGapSeconds = 180f, HurtShare = 0.3f, SpeakerReach = 18f;

    /// <summary>Shows one line: (talk, speaker name, line, the body to float it over or null). Null: lines only queue.</summary>
    public static Action<string, string, string, Node3D> Show;
    /// <summary>Finds a body for a speaker (a companion id, a law role, "" for a passer-by). Null = subtitle only.</summary>
    public static Func<string, Node3D> SpeakerBody = _ => null;
    /// <summary>Is a fight on near the players (shared with the companion talks).</summary>
    public static Func<bool> InFight = () => CompanionTalks.InFight?.Invoke() ?? false;
    /// <summary>Is a talk, card or cutscene up (lines wait).</summary>
    public static Func<bool> Busy = () => StoryUi.AnyOpen || Remiris.UI.TalkWheelUi.AnyOpen;
    /// <summary>A street line with choices plays as a real talk (glue: the companion talks' level beats). Null: skipped.</summary>
    public static Func<string, bool> PlayTalk;
    /// <summary>Tests: the clock (null = real time).</summary>
    public static Func<double> Clock;
    static double Now => Clock?.Invoke() ?? Time.GetTicksMsec() / 1000.0;

    /// <summary>Every line started, by talk id, in order (tests, playtest log).</summary>
    public static readonly List<string> Played = new();
    public static string Current { get; private set; } = "";
    static readonly Queue<(string who, string line)> _lines = new();
    static string _currentWho = "";
    static double _lineEnds, _lastStreet = -9999, _lastBark = -9999, _lastWalk = -9999, _walkFor;
    static readonly Dictionary<string, double> _lastRow = new();
    static readonly Dictionary<string, string> _lastInPool = new();
    static readonly RandomNumberGenerator _rng = new();
    static bool _loaded, _installed;

    // ---------------------------------------------------------------- data
    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[ambient lines] " + e); }
    static void EnsureMap() { if (WorldMap.Places.Count == 0) WorldMap.RegionById(""); }   // the map loads on first use

    public static List<string> Load(string path = DataPath)
    {
        var errs = new List<string>();
        _loaded = true; Rows.Clear(); Settlements.Clear(); CultCamps.Clear();
        if (!Godot.FileAccess.FileExists(path)) { errs.Add("ambient lines: " + path + " not found"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var r = doc.RootElement;
            var ru = r.GetProperty("rules");
            float F(string k, float d) => ru.TryGetProperty(k, out var v) ? v.GetSingle() : d;
            LineSeconds = F("lineSeconds", LineSeconds); StreetGapSeconds = F("streetGapSeconds", StreetGapSeconds); BarkGapSeconds = F("barkGapSeconds", BarkGapSeconds);
            WalkSeconds = F("walkSeconds", WalkSeconds); WalkGapSeconds = F("walkGapSeconds", WalkGapSeconds); HurtShare = F("hurtShare", HurtShare); SpeakerReach = F("speakerReach", SpeakerReach);
            foreach (var s in r.GetProperty("settlements").EnumerateArray()) Settlements.Add(s.GetString() ?? "");
            foreach (var s in r.GetProperty("cultCamps").EnumerateArray()) CultCamps.Add(s.GetString() ?? "");
            static string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.GetString() ?? "" : "";
            foreach (var t in r.GetProperty("lines").EnumerateArray())
                Rows.Add(new Row(S(t, "talk"), S(t, "kind"), S(t, "on"), S(t, "key"), S(t, "who"), S(t, "at"), t.GetProperty("gap").GetSingle(),
                    t.GetProperty("order").GetInt32(), t.GetProperty("need").EnumerateArray().Select(x => x.GetString() ?? "").ToArray()));
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { errs.Add("ambient lines: " + ex.Message); }
        return errs;
    }

    public static readonly string[] Ons = { "deed", "track", "hurt", "arrive", "weather", "echo", "road", "spotted", "spared", "pulledup", "stone", "relic", "talk", "law", "street", "walk", "wait", "embody" };

    // ---------------------------------------------------------------- where the player is
    /// <summary>The place (sticky, PlaceWatch), district and region the lead player is in now.</summary>
    public static (string place, string region) Where()
    {
        string place = WorldState.Get("place");
        string region = WorldMap.PlayerAt?.Invoke() is { } at ? WorldMap.RegionAt(at.x, at.z)?.Id ?? "" : "";
        return (place, region);
    }

    static bool IsDistrict(string id) => WorldMap.Districts.Any(d => d.Id == id);

    /// <summary>Does the row's "at" hold where the player is?</summary>
    public static bool AtHolds(string at, string place, string region)
    {
        if (string.IsNullOrEmpty(at)) return true;
        EnsureMap();
        bool inCity = region == "lucendra" || IsDistrict(place);
        return at switch
        {
            "city" => inCity,
            "wild" => !inCity && (region.Length > 0 || place.Length > 0),
            "settlement" => Settlements.Contains(place),
            "cult_camp" => CultCamps.Contains(place),
            _ => place == at || region == at,
        };
    }

    // ---------------------------------------------------------------- picking
    static bool Heard(string talk) => StoryFlags.Has("scene." + talk);

    /// <summary>Could this row play now (party, place, gap, its needs and the file's own need)? Not the busy checks.</summary>
    public static bool Open(Row r, string place, string region)
    {
        if (r.Gap <= 0f && Heard(r.Talk)) return false;
        if (r.Gap > 0f && _lastRow.TryGetValue(r.Talk, out var t) && Now - t < r.Gap) return false;
        if (r.Kind is "bark" && !CompanionRules.InParty(r.Who)) return false;
        if (r.Kind is "banter" && !r.Who.Split('+').All(CompanionRules.InParty)) return false;
        if (!AtHolds(r.At, place, region)) return false;
        return r.Need.All(QuestCheck.Holds) && Dialogue.Playable(r.Talk);
    }

    /// <summary>A moment happened: play the first row that answers it (its gap and needs met). <paramref name="who"/> narrows
    /// to one speaker (a companion whose track moved). Returns the talk started, or null.</summary>
    public static string Fire(string on, string key = "", string who = "")
    {
        Ensure();
        bool inFightOk = on is "law" or "pulledup" or "spotted";   // the guard is right there; the pull-up and the loud foe are the fight
        if (Busy() || (!inFightOk && InFight())) return null;
        if (Current.Length > 0 && on != "law") return null;   // one line at a time; law lines cut in (the guard is right there)
        var (place, region) = Where();
        if (on == "law") return FireLaw(key);
        var open = Rows.Where(r => r.On == on && KeyMatches(r, on, key, place, region) && (who.Length == 0 || r.Who == who) && Open(r, place, region)).ToList();
        if (open.Count == 0) return null;
        // barks share one gap so the party does not chatter; a once line always gets its moment
        var once = open.FirstOrDefault(r => r.Gap <= 0f);
        var pick = once ?? (Now - _lastBark >= BarkGapSeconds ? open[_rng.RandiRange(0, open.Count - 1)] : null);
        if (pick == null) return null;
        return Start(pick);
    }

    static bool KeyMatches(Row r, string on, string key, string place, string region)
    {
        if (on == "arrive") return AtHolds(r.Key, place, region) && (key.Length == 0 || r.Key == key || r.Key is "city" or "wild" or "settlement" or "cult_camp" || r.Key == region);
        if (on == "spotted") return key.Contains(r.Key, StringComparison.OrdinalIgnoreCase);
        return r.Key.Length == 0 || string.Equals(r.Key, key, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A law moment: one line from the pool lb_&lt;key&gt;_N, never the same one twice in a row.</summary>
    static string FireLaw(string pool)
    {
        var rows = Rows.Where(r => r.Kind == "law" && r.Key == pool && Dialogue.Playable(r.Talk)).ToList();
        if (rows.Count == 0) return null;
        if (rows.Any(r => _lastRow.TryGetValue(r.Talk, out var t) && Now - t < r.Gap)) return null;
        if (rows.Count > 1 && _lastInPool.TryGetValue(pool, out var prev)) rows = rows.Where(r => r.Talk != prev).ToList();
        var pick = rows[_rng.RandiRange(0, rows.Count - 1)];
        _lastInPool[pool] = pick.Talk;
        _lines.Clear(); Current = "";
        return Start(pick);
    }

    /// <summary>Begin a row's lines: the whole talk plays as a run of floated lines (no choices in these files).</summary>
    static string Start(Row r)
    {
        var d = Dialogue.Load(r.Talk, new List<string>());
        if (d == null || !d.Nodes.TryGetValue(d.Start, out var n)) return null;
        if (d.Nodes.Values.Any(x => x.Options.Count > 0))
        {
            // a street meeting with a choice (fh_cutters_welcome): a talk, not a floated line
            if (PlayTalk == null || !PlayTalk(r.Talk)) return null;
            _lastRow[r.Talk] = Now; _lastStreet = Now; Played.Add(r.Talk);
            return r.Talk;
        }
        int guard = 0;
        while (n != null && guard++ < 16)
        {
            foreach (var piece in Dialogue.Sentences(Dialogue.Session.FillDefaults(Dialogue.LineNow(n)))) _lines.Enqueue((n.Who, piece));   // 12/13: paragraphs float in pieces; alts follow crowd, writ, time
            n = n.Next.Length > 0 && d.Nodes.TryGetValue(n.Next, out var nx) ? nx : null;
        }
        Current = r.Talk; _currentWho = r.Who;
        _lastRow[r.Talk] = Now;
        if (r.Kind is "bark" or "banter") _lastBark = Now;
        if (r.Kind == "street") _lastStreet = Now;
        if (r.Kind == "banter") _lastWalk = Now;
        if (r.Gap <= 0f) StoryFlags.Set("scene." + r.Talk);
        Played.Add(r.Talk);
        Remiris.Playtest.PlaytestLog.Ev("ambient", ("id", r.Talk), ("on", r.On));
        _lineEnds = 0;
        Next();
        return r.Talk;
    }

    static void Next()
    {
        if (_lines.Count == 0)
        {
            string done = Current; Current = "";
            if (done.Length > 0 && Rows.FirstOrDefault(x => x.Talk == done) is { Gap: <= 0f }) Dialogue.RaiseEnded(done);   // heard: quests and companion talks read it
            return;
        }
        var (who, line) = _lines.Dequeue();
        _lineEnds = Now + LineSeconds;
        string speakerKey = _currentWho.Contains('+') ? BanterSpeaker(who) : _currentWho;
        Show?.Invoke(Current, who, line, SpeakerBody?.Invoke(speakerKey));
    }

    /// <summary>Banter: which of the pair says this line (by the name in the file).</summary>
    static string BanterSpeaker(string name)
    {
        string first = name.Split(' ')[0].ToLowerInvariant();
        return CompanionRules.Ids.Contains(first) ? first : _currentWho.Split('+')[0];
    }

    // ---------------------------------------------------------------- the clock
    /// <summary>Once a second or so: the line in play moves on; street lines, banter and the hurt bark get their chance.</summary>
    public static void Tick(double step, Remiris.Player.PlayerController lead = null)
    {
        Ensure();
        SyncFlags();
        if (Current.Length > 0) { if (Now >= _lineEnds) Next(); return; }
        bool fight = InFight(), busy = Busy();
        _walkFor = fight || busy || CompanionRules.Party.Length < 2 ? 0 : _walkFor + step;
        if (fight || busy) return;
        if (lead != null && GodotObject.IsInstanceValid(lead) && lead.Health != null && lead.Health.MaxHealth > 0f
            && lead.Health.Current / lead.Health.MaxHealth < HurtShare && Fire("hurt") != null) return;
        if (_walkFor >= WalkSeconds && Now - _lastWalk >= WalkGapSeconds && Walk() != null) { _walkFor = 0; return; }
        if (Now - _lastStreet >= StreetGapSeconds) Street();
    }

    /// <summary>A street line for where the player stands now (first in file order among the open ones), or null.</summary>
    public static string Street()
    {
        Ensure();
        if (Current.Length > 0) return null;
        var (place, region) = Where();
        var pick = Rows.FirstOrDefault(r => r.On == "street" && Open(r, place, region));
        return pick == null ? null : Start(pick);
    }

    /// <summary>Walking banter: the lowest exchange not yet heard of any pair travelling together.</summary>
    public static string Walk()
    {
        Ensure();
        if (Current.Length > 0) return null;
        var (place, region) = Where();
        var pick = Rows.Where(r => r.On == "walk" && Open(r, place, region))
            .Where(r => Rows.Where(o => o.On == "walk" && o.Key == r.Key && o.Order < r.Order).All(o => Heard(o.Talk)))
            .OrderBy(r => r.Order).ThenBy(r => r.Key).FirstOrDefault();
        return pick == null ? null : Start(pick);
    }

    /// <summary>Flags the written needs name but nothing kept true (12/10 audit): comp.&lt;id&gt;.state=party follows the party,
    /// work.board.known once the board's first talk is heard, and ws.settle.last follows the last settlement to change.</summary>
    public static void SyncFlags()
    {
        foreach (var id in CompanionRules.Ids)
        {
            string f = $"comp.{id}.state=party";
            bool on = CompanionRules.InParty(id);
            if (on && !StoryFlags.Has(f)) StoryFlags.Set(f);
            else if (!on && StoryFlags.Has(f)) StoryFlags.Clear(f);
        }
        if (Heard("fh_board_intro") && !StoryFlags.Has("work.board.known")) StoryFlags.Set("work.board.known");
    }

    /// <summary>Tests: forget what played and when.</summary>
    public static void Reset()
    {
        Played.Clear(); _lines.Clear(); _lastRow.Clear(); _lastInPool.Clear(); Current = "";
        _lastStreet = _lastBark = _lastWalk = -9999; _walkFor = 0; _lineEnds = 0;
    }

    // ---------------------------------------------------------------- hooks
    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        Ensure();
        Virtues.Acted += (power, weight, why) =>
        {
            if (why == nameof(Virtues.DeedKind.Spared) && Fire("spared") != null) return;
            if (weight >= 2f) Fire("deed", "good"); else if (weight <= -3f) Fire("deed", "evil");
        };
        CompanionRules.TrackChanged += (id, track, before, after) => { if (after > before) Fire("track", track, id); };
        PlaceWatch.Arrived += p => Fire("arrive", p);
        WorldState.Changed += (key, value) =>
        {
            if (key.StartsWith("settle.") && key.EndsWith(".state") && key != "settle.last") WorldState.Set("settle.last", value);   // the last settlement to change (the raid board lines read ws.settle.last)
            if (key.StartsWith("relic.") && Collectibles.GetRelic(key[6..]) is { } rel) Fire("relic", rel.Kind);
        };
        Remiris.World.Weather.Changed += (was, now) => { if (was.Kind != now.Kind) Fire("weather", now.Kind.ToString()); };
        Remiris.Levels.EchoWalker.Started += _ => Fire("echo");
        RoadEvents.Ended += (_, how) => { if (how is "won" or "helped") Fire("road"); };
        EncounterStage.OnBegan += (s, _) => Fire("spotted", string.Join(",", Encounters.Plan(s.Id).SelectMany(w => w.Foes).Select(f => f.Kind)));
        DefeatRules.PulledUp += c => Fire("pulledup", "", c?.Who ?? "");
        Remiris.Characters.Petrify.Stoned += body => { if (body is not Remiris.Player.PlayerController) Fire("stone"); };
        Dialogue.Ended += id =>
        {
            if (id == Current) return;
            Fire("talk", id);
            var d = Dialogue.Load(id, new List<string>());
            if (d != null && d.Nodes.Values.Any(n => n.Who.Contains("Katrina") || n.Line.Contains("Katrina"))) Fire("talk", "katrina");
        };
        PassTime.Passed += how => Fire("wait", how);
        Remiris.Field.EmbodiedRemiris.Began += power => Fire("embody", power);   // 12/13: first embodiments, a companion's first look   // 12/13: a companion answers a wait or a night's sleep
        LawDriver.Said += (role, state) => Fire("law", role + "_" + state);
        LawDriver.LevelChanged += (was, now) => Fire("law", LevelPool(was, now));
        PlaceWatch.Arrived += p =>
        {
            if (p == "w_old_castle") { Fire("law", "kings_guard_castle"); return; }
            if (!IsDistrict(p)) return;
            string standing = LawDriver.GuardStanding();
            if (standing is "honoured" or "hostile") { Fire("law", "guard_" + standing); return; }
            float habit = Virtues.Powers.Sum(Virtues.Habit);
            if (habit >= FameHabit) Fire("law", "townsfolk_fame_good"); else if (habit <= -FameHabit) Fire("law", "townsfolk_fame_evil");
        };
    }

    /// <summary>PROTOTYPE [GUESS]: the sum of the seven habit meters past which the streets know the player's name.</summary>
    public static float FameHabit = 120f;

    /// <summary>The pool a warrant level change voices: up to a level, the role that comes for you at it (a house's retainers
    /// in Crown Terraces, the sergeant at 3, an officer or the King's guard at 4, the hunters at 5, else the guard; the
    /// street calls it now and then); down to nothing, the guard who lost you.</summary>
    public static string LevelPool(int was, int now)
    {
        if (now <= 0) return was > 0 ? "guard_lost" : "";
        if (now < was) return "";
        string place = WorldState.Get("place");
        bool street = _rng.Randf() < 0.35f;
        return now switch
        {
            2 when place == "crown_terraces" => "house_retainer_l2",
            3 => street ? "townsfolk_l3" : _rng.Randf() < 0.5f ? "sergeant_l3" : "guard_l3",
            4 => street ? "townsfolk_l4" : Where().region == "old_castle" ? "kings_guard_l4" : "officer_l4",
            5 => street ? "townsfolk_l5" : _rng.Randf() < 0.5f ? "hunter_l5" : "guard_l5",
            _ => street ? $"townsfolk_l{now}" : $"guard_l{now}",
        };
    }

    // ---------------------------------------------------------------- checks
    /// <summary>Every row names a clean line file with no choices, a known trigger, a known place and a party member; every
    /// bk_, bt_, lb_ and street file (but those the quests and the moon level own) has a row.</summary>
    public static List<string> Validate()
    {
        var errs = Load();
        if (errs.Count > 0) return errs;
        EnsureMap();
        var ids = Dialogue.Ids().ToHashSet();
        foreach (var r in Rows)
        {
            if (!ids.Contains(r.Talk)) { errs.Add($"ambient lines: {r.Talk} has no talk file"); continue; }
            var fe = new List<string>();
            var d = Dialogue.Load(r.Talk, fe);
            if (d == null || fe.Count > 0) errs.Add($"ambient lines: {r.Talk} does not load clean ({string.Join("; ", fe.Take(2))})");
            else if (r.Kind != "street" && d.Nodes.Values.Any(n => n.Options.Count > 0)) errs.Add($"ambient lines: {r.Talk} has choices (lines float; a choice needs a talk)");
            if (!Ons.Contains(r.On)) errs.Add($"ambient lines: {r.Talk} on \"{r.On}\"");
            if (r.Kind is "bark" && !CompanionRules.Ids.Contains(r.Who)) errs.Add($"ambient lines: {r.Talk} speaker {r.Who} is not a companion");
            if (r.Kind is "banter" && !r.Who.Split('+').All(w => CompanionRules.Ids.Contains(w))) errs.Add($"ambient lines: {r.Talk} pair {r.Who}");
            foreach (var at in new[] { r.At, r.On == "arrive" ? r.Key : "" })
                if (at.Length > 0 && at is not ("city" or "wild" or "settlement" or "cult_camp") && WorldMap.Places.All(p => p.Id != at)
                    && WorldMap.Districts.All(p => p.Id != at) && WorldMap.Regions.All(p => p.Id != at))
                    errs.Add($"ambient lines: {r.Talk} plays at \"{at}\", which is not a place, district or region");
            foreach (var c in r.Need) if (QuestCheck.Problem(c) is string why) errs.Add($"ambient lines: {r.Talk} need {c}: {why}");
        }
        foreach (var s in Settlements.Concat(CultCamps)) if (WorldMap.Places.All(p => p.Id != s)) errs.Add($"ambient lines: {s} is not a map place");
        var rowed = Rows.Select(r => r.Talk).ToHashSet();
        var owned = new HashSet<string> { "fh_board_first_paid", "fh_board_intro", "fh_saiya_book", "fh_saiya_join" };
        foreach (var id in ids.Where(i => i.StartsWith("bk_") || i.StartsWith("bt_") || i.StartsWith("lb_") || i.StartsWith("lh_")
                     || i.StartsWith("fh_") || (i.StartsWith("mh_") && !i.StartsWith("mh_gate_") && !System.Text.RegularExpressions.Regex.IsMatch(i, @"^mh_h[123]_"))))
            if (!rowed.Contains(id) && !owned.Contains(id)) errs.Add($"ambient lines: {id} has no row in {DataPath}, so it never plays (tools/gen_ambient_lines.py)");
        return errs;
    }
}

/// <summary>[DRAFT - Claude] systems lane 12/10: the clock and the voice of <see cref="AmbientLines"/>. Floats each line over
/// its speaker (a companion, the nearest guard or passer-by) and puts "Name: line" on the subtitle bar; Wade's gesture cards
/// and narration go on the bar alone, in brackets. SystemsBoot adds one.</summary>
public partial class AmbientVoice : Node
{
    double _t;

    public override void _Ready()
    {
        AmbientLines.Install();
        AmbientLines.Show = (talk, who, line, body) =>
        {
            bool gesture = who == "Narration" || who.Length == 0;
            string text = gesture ? "[" + line + "]" : line;
            if (body != null && GodotObject.IsInstanceValid(body) && body.IsInsideTree()) CombatBarks.Bubble_(body, text);
            CombatBarks.SubtitleLine(gesture ? text : $"{who}: {line}");   // the bar keeps the Subtitles option
        };
        AmbientLines.SpeakerBody = Speaker;
    }

    Remiris.Player.PlayerController Lead => GetTree()?.GetFirstNodeInGroup("player") as Remiris.Player.PlayerController;

    /// <summary>A companion's body by id; for a law role the nearest guard (or anyone for townsfolk and witnesses); for a
    /// passer-by the nearest Ring folk. Null when nobody fits within reach.</summary>
    Node3D Speaker(string key)
    {
        if (!IsInsideTree()) return null;
        if (CompanionRules.Ids.Contains(key))
            return GetTree().GetNodesInGroup("ally").OfType<Companion>().FirstOrDefault(c => IsInstanceValid(c) && c.Who == key);
        var lead = Lead;
        if (lead == null || RingFolk.Instance is not { } folk || !IsInstanceValid(folk)) return null;
        bool guard = key is "guard" or "sergeant" or "officer" or "kings_guard";
        return folk.NearestOut(lead.GlobalPosition, AmbientLines.SpeakerReach, guard ? p => p.Role.Contains("Guard") : null)?.body;
    }

    public override void _Process(double delta)
    {
        _t += delta;
        if (_t < 0.25) return;
        double step = _t; _t = 0;
        AmbientLines.Tick(step, Lead);
    }
}
