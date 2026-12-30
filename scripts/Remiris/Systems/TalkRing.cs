using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] v10 inbox rulings (12/09, RAM-14 / RAM-42 / RAM-10): the talk ring, Oriid's three talk tiers
/// (12/06, genre doc v3). Hold the left trigger (right mouse) out of a fight with someone in reach to focus on them; the
/// ring offers what their tier allows:
/// <list type="bullet">
/// <item>tier 1, the crowd (anyone not listed): Y / 1 Greet, B / 2 Antagonise. One short line each way, no pause. Each
/// city's crowd is one hive mind: how the player treats any of them moves that city's crowd standing (Oriid 12/13).</item>
/// <item>tier 2, shopkeepers and other mid-depth people: + X / 3 Ask, two or three questions from their talk file's opening options.</item>
/// <item>tier 3, the main cast and companions: + A / 4 Talk, the full conversation.</item>
/// Numbering is Oriid's (12/13): 1 = crowd, 2 = mid, 3 = main cast (before 12/13 the code counted the other way).
/// </list>
/// The ring replaces TalkInput's start: a quick E (pad X) still starts a talk as a shortcut, and R1 is block only again.
/// Antagonise fires the shove rule (RAM-10): nothing the first time in a day; after that, with a Guard in sight, the
/// crime <c>disorder</c> (law level 1 only warns, RAM-44). A person calling the Guard fires nothing on the player.
/// Secondary people remember how they were treated (world value talk.mood.&lt;name&gt;, -3..3).
/// Data: data/world/talk_ring.json from tools/gen_talk_ring.py. Taught once with card tp_focus_ring.</summary>
public static class TalkRing
{
    public const string DataPath = "res://data/world/talk_ring.json", TeachCard = "tp_focus_ring";
    public const string MoodKey = "talk.mood.", RudeDayKey = "talk.rude.day", RudeCountKey = "talk.rude.count";
    public enum Pick { None, Greet, Antagonise, Ask, Talk }

    /// <summary>Hold to focus (LT / right mouse), then the four picks (Y B X A / keys 1 to 4). project.godot binds them.</summary>
    public const string FocusAction = "TalkFocus", GreetAction = "TalkGreet", AntagoniseAction = "TalkAntagonise", AskAction = "TalkAsk", TalkAction = "TalkTalk";
    public static readonly string[] Actions = { FocusAction, GreetAction, AntagoniseAction, AskAction, TalkAction };
    /// <summary>How close someone must stand to be focused (metres).</summary>
    public static float Reach = 3f;

    /// <summary>Oriid's tier numbers (12/13).</summary>
    public const int Crowd = 1, Mid = 2, MainCast = 3;
    /// <summary>Each city's crowd is one hive mind (Oriid 12/13). Since 12/16 its number is the city's City standing
    /// (Meters.CityKey + city); this is that key.</summary>
    public const string CrowdKey = Meters.CityKey;
    /// <summary>How far one greeting / one insult moves the crowd (talk_ring.json crowd.greet / crowd.rude).</summary>
    public static int CrowdGreet { get { Ensure(); return _crowdGreet; } }
    public static int CrowdRude { get { Ensure(); return _crowdRude; } }
    static int _crowdGreet = 1, _crowdRude = -3;
    static float _crowdBarkGap = 25f;
    /// <summary>The city the player stands in, for the crowd standing (region kits set it; the campaign is Lucendra).</summary>
    public static string City = "lucendra";
    /// <summary>The crowd reads the city's whole City standing (its base plus groups, compass and the law).</summary>
    public static int CrowdStanding(string city = null) => Meters.CityStanding(city ?? City);
    static void MoveCrowd(string name, int by)
    {
        if (TierOf(name) != Crowd) return;
        Meters.MoveCity(by, City);
    }

    public sealed record Band(string Id, int At, float Price);
    static readonly List<Band> Bands = new();
    static readonly Dictionary<string, Dictionary<string, string[]>> CrowdLines = new();
    /// <summary>The crowd's band in a city: loved, warm, neutral, wary or hostile (talk_ring.json crowd.bands).</summary>
    public static string CrowdBand(string city = null)
    {
        return BandAt(CrowdStanding(city));
    }
    /// <summary>The band a City standing number falls in.</summary>
    public static string BandAt(int v)
    {
        Ensure();
        foreach (var b in Bands) if (v >= b.At) return b.Id;
        return "neutral";
    }
    /// <summary>What shops in the city ask, times this (Purse.BuyPrice).</summary>
    public static float CrowdPriceMult(string city = null)
    {
        Ensure();
        string id = CrowdBand(city);
        foreach (var b in Bands) if (b.Id == id) return b.Price;
        return 1f;
    }
    /// <summary>A line from the crowd's band set ("greet", "guard" or "bark"), or "" in the neutral band (the kind's own
    /// lines stand).</summary>
    public static string CrowdLine(string set, string name, int salt = 0)
    {
        Ensure();
        string band = CrowdBand();
        if (band == "neutral" || !CrowdLines.TryGetValue(band, out var sets) || !sets.TryGetValue(set, out var lines)) return "";
        return PickLine(lines, name, salt);
    }
    static ulong _lastBarkMs;
    /// <summary>Street folk mutter as the player passes when the crowd is not neutral: at most one line per gap
    /// (talk_ring.json crowd.barkGap). Returns "Name: line" or "".</summary>
    public static string CrowdBark(string name, string shown = null, string kind = null, string district = "")
    {
        if (TierOf(name) != Crowd) return "";
        ulong now = Time.GetTicksMsec();
        if (_lastBarkMs != 0 && now - _lastBarkMs < (ulong)(CrowdBarkGapSeconds * 1000f)) return "";
        string line = district.Length > 0 ? Deeds.StreetLine(district, kind == "guard", StableHash(name)).Line : "";   // 12/30: what the player did comes before how the city feels
        if (line.Length == 0) line = CrowdLine(kind == "guard" ? "guard" : "bark", name, (int)(now / 1000));
        if (line.Length == 0) return "";
        _lastBarkMs = now;
        return $"{shown ?? name}: \"{line}\"";
    }
    public static float CrowdBarkGapSeconds { get { Ensure(); return _crowdBarkGap; } }
    /// <summary>Tests: the next CrowdBark may play at once.</summary>
    public static void ResetCrowdBark() => _lastBarkMs = 0;
    static readonly Dictionary<string, int> Tiers = new(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string, string> Kinds = new(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string, (string[] greet, string[] rude)> Lines = new();
    static readonly Dictionary<string, string[]> React = new();
    static readonly Dictionary<string, string> ReactLines = new();
    static int _askMax = 3;
    static string _askEmpty = "";
    static bool _loaded;

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true;
        Tiers.Clear(); Kinds.Clear(); Lines.Clear(); React.Clear(); ReactLines.Clear(); Bands.Clear(); CrowdLines.Clear();
        if (!Godot.FileAccess.FileExists(DataPath)) { errs.Add("talk ring: data/world/talk_ring.json is missing"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(DataPath), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var r = doc.RootElement;
            foreach (var kv in r.GetProperty("tiers").EnumerateObject()) Tiers[kv.Name] = kv.Value.GetInt32();
            foreach (var kv in r.GetProperty("kinds").EnumerateObject()) Kinds[kv.Name] = kv.Value.GetString() ?? "default";
            foreach (var kv in r.GetProperty("lines").EnumerateObject())
                Lines[kv.Name] = (kv.Value.GetProperty("greet").EnumerateArray().Select(x => x.GetString() ?? "").ToArray(),
                                  kv.Value.GetProperty("antagonise").EnumerateArray().Select(x => x.GetString() ?? "").ToArray());
            foreach (var kv in r.GetProperty("react").EnumerateObject()) React[kv.Name] = kv.Value.EnumerateArray().Select(x => x.GetString() ?? "").ToArray();
            foreach (var kv in r.GetProperty("reactLines").EnumerateObject()) ReactLines[kv.Name] = kv.Value.GetString() ?? "";
            if (r.TryGetProperty("crowd", out var cr))
            {   // Oriid 12/13: the crowd hive's bands and lines
                foreach (var b in cr.GetProperty("bands").EnumerateArray())
                    Bands.Add(new Band(b.GetProperty("id").GetString() ?? "", b.GetProperty("at").GetInt32(), b.GetProperty("price").GetSingle()));
                Bands.Sort((x, y) => y.At.CompareTo(x.At));
                _crowdGreet = cr.GetProperty("greet").GetInt32(); _crowdRude = cr.GetProperty("rude").GetInt32();
                _crowdBarkGap = cr.GetProperty("barkGap").GetSingle();
                foreach (var band in cr.GetProperty("lines").EnumerateObject())
                    CrowdLines[band.Name] = band.Value.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.EnumerateArray().Select(v => v.GetString() ?? "").ToArray());
            }
            var ask = r.GetProperty("ask");
            _askMax = ask.GetProperty("max").GetInt32(); _askEmpty = ask.GetProperty("empty").GetString() ?? "";
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException or FormatException) { errs.Add("talk ring: " + ex.Message); }
        return errs;
    }
    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[talk ring] " + e); }

    // ---------------------------------------------------------------- who gets what
    /// <summary>3 main cast, 2 mid (shopkeepers, secondary people), 1 the crowd (everyone else). A talk_spots.json
    /// speaker is at least 2.</summary>
    public static int TierOf(string name)
    {
        Ensure();
        if (string.IsNullOrEmpty(name)) return Crowd;
        if (Tiers.TryGetValue(name, out int t)) return t;
        return TalkSpots.Entries().Any(e => e.Who == name) ? Mid : Crowd;
    }
    public static string KindOf(string roleOrJob) { Ensure(); return roleOrJob != null && Kinds.TryGetValue(roleOrJob, out var k) ? k : "default"; }
    /// <summary>What the ring offers a tier, in pick order.</summary>
    public static Pick[] Offers(int tier) => tier >= MainCast ? new[] { Pick.Greet, Pick.Antagonise, Pick.Ask, Pick.Talk }
        : tier == Mid ? new[] { Pick.Greet, Pick.Antagonise, Pick.Ask } : new[] { Pick.Greet, Pick.Antagonise };

    static string ActionOf(Pick p) => p switch { Pick.Greet => GreetAction, Pick.Antagonise => AntagoniseAction, Pick.Ask => AskAction, Pick.Talk => TalkAction, _ => "" };
    static string Word(Pick p) => p switch { Pick.Greet => "Greet", Pick.Antagonise => "Antagonise", Pick.Ask => "Ask", Pick.Talk => "Talk", _ => "" };

    // ---------------------------------------------------------------- input
    /// <summary>Tests and the co-op seat can drive the ring without the real buttons.</summary>
    public static bool? FocusOverride;
    public static Pick ForcePick;
    /// <summary>The focus button is held (never in a fight: there the triggers are the hands).</summary>
    public static bool FocusHeld(Remiris.Player.PlayerController p)
    {
        if (p != null && GodotObject.IsInstanceValid(p) && p.InCombat) return false;
        string a = Remiris.Coop.CoopInput.ActName(p?.Seat ?? 0, FocusAction);   // plan job 8: seat 2 reads its own pad
        return FocusOverride ?? (InputMap.HasAction(a) && Input.IsActionPressed(a));
    }
    /// <summary>The pick pressed this frame among what the tier offers (None when nothing, or not offered).</summary>
    public static Pick ReadPick(int tier, int seat = 0)
    {
        var offers = Offers(tier);
        if (ForcePick != Pick.None) { var f = ForcePick; ForcePick = Pick.None; return offers.Contains(f) ? f : Pick.None; }
        foreach (var o in offers) { var a = (string)Remiris.Coop.CoopInput.ActName(seat, ActionOf(o)); if (InputMap.HasAction(a) && Input.IsActionJustPressed(a)) return o; }
        return Pick.None;
    }
    /// <summary>The prompt while focused: the glyph chip and word of each pick the tier offers.</summary>
    public static string PromptFor(string name, int tier)
    {
        var f = Remiris.Story.CombatPrompts.FamilyNow();
        return name + "   " + string.Join("   ", Offers(tier).Select(o => $"[{Remiris.Story.CombatPrompts.ChipText(Remiris.Platform.InputGlyphs.For(ActionOf(o), f))}] {Word(o)}"));
    }
    /// <summary>The hint while not focused, near someone: hold to focus (and E still talks to a tier 2 or 3 talker).</summary>
    public static string HintFor(string name, bool canTalk)
    {
        var f = Remiris.Story.CombatPrompts.FamilyNow();
        string hold = $"[hold {Remiris.Story.CombatPrompts.ChipText(Remiris.Platform.InputGlyphs.For(FocusAction, f))}] {name}";
        return canTalk ? $"{Remiris.UI.Keys.Bracket(InputActions.Use)} Talk to {name}   {hold}" : hold;
    }

    // ---------------------------------------------------------------- the lines
    static string PickLine(string[] set, string name, int salt)
    {
        if (set == null || set.Length == 0) return "";
        int i = (int)((uint)(StableHash(name) + salt * 7919 + Remiris.World.CityClock.Day) % (uint)set.Length);
        return set[i];
    }
    static int StableHash(string s) { unchecked { int h = 23; foreach (char c in s ?? "") h = h * 31 + c; return h & 0x7fffffff; } }
    static (string[] greet, string[] rude) SetOf(string kind) { Ensure(); return Lines.TryGetValue(kind ?? "default", out var l) ? l : Lines.GetValueOrDefault("default"); }

    /// <summary>A friendly word: their answer as a subtitle line ("Name: line"). Secondary people warm up a step.</summary>
    public static string Greet(string name, string kind, string shown = null)
    {
        var line = PickLine(SetOf(kind).greet, name, WorldState.GetInt(MoodKey + name) + 3);
        if (TierOf(name) == Crowd && CrowdLine(kind == "guard" ? "guard" : "greet", name, WorldState.GetInt(MoodKey + name)) is { Length: > 0 } c) line = c;   // 12/13: the city's crowd remembers
        if (Deeds.PersonLine(name, "lumen_ring") is { Length: > 0 } own) line = own;   // 12/30: a named person's own words for what the player did (the Ring's regulars)
        Mood(name, +1);
        MoveCrowd(name, CrowdGreet);
        Remiris.Playtest.PlaytestLog.Ev("talk.greet", ("who", name));
        return $"{shown ?? name}: \"{line}\"";
    }

    public sealed record Rude(string Line, string Reaction, string ReactionLine, bool Crime);
    /// <summary>An insult. Their answer and how they react (walk off, shove back, call the Guard, warn). The shove rule:
    /// the first antagonise of a day is free; after that a Guard in sight writes up <c>disorder</c> (guardNear tells).</summary>
    public static Rude Antagonise(string name, string kind, Vector3 at, Func<Vector3, bool> guardNear = null, string shown = null)
    {
        Ensure();
        int day = Remiris.World.CityClock.Day;
        if (WorldState.GetInt(RudeDayKey, -1) != day) { WorldState.Set(RudeDayKey, day); WorldState.Set(RudeCountKey, 0); }
        int n = WorldState.GetInt(RudeCountKey) + 1;
        WorldState.Set(RudeCountKey, n);
        int mood = Mood(name, -1);
        MoveCrowd(name, CrowdRude);
        var line = PickLine(SetOf(kind).rude, name, -mood);
        var react = React.GetValueOrDefault(kind ?? "default") ?? React.GetValueOrDefault("default") ?? new[] { "walk_off" };
        string r = react.Length == 0 ? "walk_off" : react[Math.Min(react.Length - 1, mood <= -2 ? 1 : 0)];
        bool crime = false;
        if (n >= 2 && (guardNear ?? GuardNear)(at))
        {
            var law = Law.Current;
            crime = law != null && GodotObject.IsInstanceValid(law) && law.Commit("disorder", at);
        }
        Remiris.Playtest.PlaytestLog.Ev("talk.antagonise", ("who", name), ("react", r), ("crime", crime));
        string rl = ReactLines.TryGetValue(r, out var t) ? t.Replace("{name}", shown ?? name) : "";
        return new Rude($"{shown ?? name}: \"{line}\"", r, rl, crime);
    }
    /// <summary>A Guard is within the law's witness range (the Ring's folk; elsewhere nobody, until the city's guards say).</summary>
    public static Func<Vector3, bool> GuardNear = at =>
        RingFolk.Instance is { } f && GodotObject.IsInstanceValid(f) && f.NearestOut(at, Remiris.Shared.Constants.LawWitnessRange, w => w.Role.Contains("Guard")) != null;

    /// <summary>How a person feels about the player, -3..3. Returns the new value.</summary>
    public static int Mood(string name, int add)
    {
        int m = Math.Clamp(WorldState.GetInt(MoodKey + name) + add, -3, 3);
        if (add != 0) WorldState.Set(MoodKey + name, m);
        return m;
    }

    // ---------------------------------------------------------------- Ask (tier 2 and 3)
    public sealed record Question(string Text, string Goto);
    /// <summary>The Ask list: the talk file's opening options, without the goodbye (an option that goes straight to the
    /// node the other answers end in), at most the data's max (3).</summary>
    public static List<Question> AskOf(string talkId)
    {
        Ensure();
        var list = new List<Question>();
        if (string.IsNullOrEmpty(talkId) || !Dialogue.Playable(talkId)) return list;
        var errs = new List<string>();
        var s = Dialogue.Load(talkId, errs);
        if (s == null || errs.Count > 0 || !s.Nodes.TryGetValue(s.Start, out var start)) return list;
        var endings = new HashSet<string>(s.Nodes.Values.Where(n => n.Next.Length > 0).Select(n => n.Next));
        foreach (var o in start.Options)
        {
            if (o.Goto.Length == 0 || !s.Nodes.TryGetValue(o.Goto, out var to)) continue;
            if (endings.Contains(o.Goto) && to.Options.Count == 0 && to.Next.Length == 0) continue;   // the goodbye
            if (o.Need.Count > 0 && !o.Need.All(Dialogue.Session.Met)) continue;
            list.Add(new Question(Dialogue.Session.FillDefaults(o.Text), o.Goto));
            if (list.Count >= _askMax) break;
        }
        return list;
    }
    /// <summary>The answer to one Ask question: the line it leads to ("Who: line"). Sets nothing: Ask is a quick
    /// question in passing; the full conversation (and its flags) is tier 3's Talk.</summary>
    public static string Answer(string talkId, Question q)
    {
        var errs = new List<string>();
        var s = Dialogue.Load(talkId, errs);
        if (s == null || q == null || !s.Nodes.TryGetValue(q.Goto, out var n)) return _askEmpty;
        Remiris.Playtest.PlaytestLog.Ev("talk.ask", ("talk", talkId), ("goto", q.Goto));
        return $"{Dialogue.Session.FillDefaults(n.Who)}: \"{Dialogue.Session.FillDefaults(Dialogue.LineNow(n))}\"";
    }
    public static string AskEmpty { get { Ensure(); return _askEmpty; } }

    // ---------------------------------------------------------------- validate
    public static List<string> Validate()
    {
        var errs = Load();
        if (errs.Count > 0) return errs;
        foreach (var a in Actions) if (!InputMap.HasAction(a)) errs.Add($"talk ring: input action {a} is not in project.godot");
        foreach (var (n, t) in Tiers) if (t is < 1 or > 3) errs.Add($"talk ring: {n} has tier {t}");
        if (!Lines.ContainsKey("default")) errs.Add("talk ring: no default line set");
        if (Bands.Count == 0 || !Bands.Any(b => b.Id == "neutral")) errs.Add("talk ring: crowd bands missing (or no neutral band)");
        foreach (var b in Bands.Where(b => b.Id != "neutral"))
            foreach (var set in new[] { "greet", "guard", "bark" })
                if (!CrowdLines.TryGetValue(b.Id, out var cs) || !cs.TryGetValue(set, out var l) || l.Length == 0) errs.Add($"talk ring: crowd band {b.Id} has no {set} lines");
        foreach (var (k, l) in Lines) if (l.greet.Length == 0 || l.rude.Length == 0) errs.Add($"talk ring: kind {k} needs greet and antagonise lines");
        foreach (var k in Kinds.Values.Distinct()) if (!Lines.ContainsKey(k)) errs.Add($"talk ring: kind {k} has no lines");
        foreach (var (k, rs) in React) foreach (var r in rs) if (!ReactLines.ContainsKey(r)) errs.Add($"talk ring: {k} reacts with {r}, which has no line");
        foreach (var (name, talk) in RingFolk.Talks)
            if (talk != RingFolk.SmithTalk && TierOf(name) == Mid && AskOf(talk).Count == 0) errs.Add($"talk ring: {name} is tier 2 but {talk} gives nothing to ask");
        if (!CombatPrompts.Has(TeachCard)) errs.Add($"talk ring: teach-once card {TeachCard} is missing from combat_onboarding.json");
        return errs;
    }
}
