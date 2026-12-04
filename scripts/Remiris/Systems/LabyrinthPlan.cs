using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] quests thread 12/04: the seven labyrinths as one structure (data/labyrinths/plan.json, built
/// by tools/gen_labyrinth_plan.py from the labyrinth, block-out, boss, quest and map files).
/// Per labyrinth: six rooms in the gain / rule / test / mix / pressure / hold pattern, the room whose fight teaches the
/// power's first ward, the Keeper, the Proving (a repeatable combat trial in the Keeper's hall once cleared), the King's
/// Trial and the player's own step, each with its reward, and the state the map shows.
/// The Proving pays once (labyrinth.&lt;id&gt;.proving); later runs are practice.</summary>
public static class LabyrinthPlan
{
    public const string DataPath = "res://data/labyrinths/plan.json";
    public enum State { Unknown, Rumoured, Found, Walked, Cleared, Proven, Trialled, Mastered }

    public sealed record Room(string Id, int Order, string Name, string Role, string Teaches, string[] Kit, bool HasFight, string[] Wards);
    public sealed class Entry
    {
        public string Id = "", Name = "", Power = "", Shows = "", Region = "", Place = "", Virtue = "";
        public int Act = 1;
        public string QuestWalk = "", QuestTrial = "", QuestOwn = "";
        public string LessonRoom = "", LessonWard = "";
        public string Keeper = "", TrialBoss = "", Proving = "";
        public int ProvingMarks, KeeperMarks, TrialMarks;
        public readonly List<Room> Rooms = new();
        public Polarity PowerId => Elements.TryParse(Power, out var p) ? p : Polarity.Thermal;
        public string Flag(string what) => Labyrinths.Prefix + Id + "." + what;
    }

    public static readonly List<Entry> All = new();
    public static readonly List<string> Roles = new() { "gain", "rule", "test", "mix", "pressure", "hold" };
    public static Entry Of(string id) { Ensure(); return All.FirstOrDefault(e => e.Id == id); }
    public static Entry ByEncounter(string enc) { Ensure(); return All.FirstOrDefault(e => e.Proving == enc); }
    public static Entry ByPlace(string place) { Ensure(); return All.FirstOrDefault(e => e.Place == place); }
    static bool _loaded, _installed;
    public static event Action<string, int> Proven;   // (labyrinth, marks paid; 0 = practice)

    static void Ensure() { if (!_loaded) Load(); }

    public static List<string> Load(string path = DataPath)
    {
        var errs = new List<string>();
        All.Clear(); _loaded = true;
        if (!FileAccess.FileExists(path)) { errs.Add($"labyrinth plan: {path} is missing"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(path));
            foreach (var l in doc.RootElement.GetProperty("labyrinths").EnumerateArray())
            {
                var e = new Entry
                {
                    Id = S(l, "id"), Name = S(l, "name"), Power = S(l, "power"), Shows = S(l, "shows"), Region = S(l, "region"),
                    Place = S(l, "place"), Virtue = S(l, "virtue"), Act = l.GetProperty("act").GetInt32(),
                };
                var q = l.GetProperty("quests"); e.QuestWalk = S(q, "walk"); e.QuestTrial = S(q, "trial"); e.QuestOwn = S(q, "own");
                if (l.TryGetProperty("wardLesson", out var wl) && wl.ValueKind == JsonValueKind.Object) { e.LessonRoom = S(wl, "room"); e.LessonWard = S(wl, "ward"); }
                var k = l.GetProperty("keeper"); e.Keeper = S(k, "boss"); e.KeeperMarks = I(k, "marks");
                var pv = l.GetProperty("proving"); e.Proving = S(pv, "encounter"); e.ProvingMarks = I(pv, "marks");
                var kt = l.GetProperty("kingsTrial"); e.TrialBoss = S(kt, "boss"); e.TrialMarks = I(kt, "marks");
                foreach (var r in l.GetProperty("rooms").EnumerateArray())
                {
                    bool fight = r.TryGetProperty("fight", out var f) && f.ValueKind == JsonValueKind.Object;
                    var wards = fight && f.TryGetProperty("wards", out var ws) ? ws.EnumerateArray().Select(w => S(w, "ward")).ToArray() : Array.Empty<string>();
                    e.Rooms.Add(new Room(S(r, "id"), I(r, "order"), S(r, "name"), S(r, "role"), S(r, "teaches"),
                        r.GetProperty("kit").EnumerateArray().Select(x => x.GetString() ?? "").ToArray(), fight, wards));
                }
                All.Add(e);
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { errs.Add($"labyrinth plan: {ex.Message}"); }
        return errs;
    }

    static string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
    static int I(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : 0;

    // ---------------------------------------------------------------- state and the map
    public static State StateOf(string id)
    {
        var e = Of(id);
        if (e == null) return State.Unknown;
        if (StoryFlags.Has(e.Flag("own_step"))) return State.Mastered;
        if (StoryFlags.Has(e.Flag("trial"))) return State.Trialled;
        if (StoryFlags.Has(e.Flag("proving"))) return State.Proven;
        if (StoryFlags.Has(e.Flag("cleared"))) return State.Cleared;
        if (StoryFlags.Has(e.Flag("walk"))) return State.Walked;
        var place = WorldMap.Places.FirstOrDefault(p => p.Id == e.Place);
        if (place != null && WorldMap.PlaceKnown(place)) return State.Found;
        var def = Labyrinths.All.FirstOrDefault(d => d.Id == id);
        if (StoryFlags.Has(e.Flag("known")) || def != null && Labyrinths.Known(def)) return State.Rumoured;
        return State.Unknown;
    }

    /// <summary>The map's line for a labyrinth (no compass words).</summary>
    public static string MapLine(string id)
    {
        var e = Of(id);
        if (e == null) return "";
        return StateOf(id) switch
        {
            State.Unknown => "",
            State.Rumoured => $"{Cap(e.Name)}: the stories put it somewhere here.",
            State.Found => $"{Cap(e.Name)}: the gate is found. {e.Shows} waits inside.",
            State.Walked => $"{Cap(e.Name)}: the rooms are walked. The Keeper waits.",
            State.Cleared => $"{Cap(e.Name)}: {e.Shows} is yours. The Proving is open in the Keeper's hall.",
            State.Proven => $"{Cap(e.Name)}: {e.Shows} is yours, and proven.",
            State.Trialled => $"{Cap(e.Name)}: the King's Trial is passed.",
            _ => $"{Cap(e.Name)}: your own step is passed. The fork is open.",
        };
    }
    static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s[1..];

    // ---------------------------------------------------------------- the Proving
    public static bool ProvingOpen(string id) => Of(id) is { } e && StoryFlags.Has(e.Flag("cleared"));

    /// <summary>Run the Proving (the Keeper's hall's stone calls it). Null when it is not open or a stage refuses.</summary>
    public static Node StartProving(Node root, string id, Vector3 at, Node3D player)
    {
        var e = Of(id);
        if (e == null || !ProvingOpen(id) || root == null) return null;
        Install();
        if (Bounties.Stage?.Invoke(root, e.Proving, at, player) is Node n) return n;   // the combat thread's stage, when wired
        return BountyStage.Run(root, e.Proving, at, player);
    }

    /// <summary>The Proving ended: the first win pays and sets the flag; later wins are practice.</summary>
    public static int OnEnded(string enc, string outcome)
    {
        var e = ByEncounter(enc);
        if (e == null || outcome != "won") return -1;
        int paid = 0;
        if (!StoryFlags.Has(e.Flag("proving")))
        {
            StoryFlags.Set(e.Flag("proving"));
            paid = e.ProvingMarks;
            if (paid > 0) Purse.Earn(paid, "proving " + e.Id);
            Remiris.Skills.SoulProgress.GrantQuest("proving." + e.Id, QuestRewards.XpSize.GetValueOrDefault("M", 12f));
        }
        Proven?.Invoke(e.Id, paid);
        return paid;
    }

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        Encounters.Ended += (id, outcome) => OnEnded(id, outcome);
    }

    // ---------------------------------------------------------------- the checks
    /// <summary>Every labyrinth has its six rooms in the pattern, a ward lesson its own power answers, a Proving whose
    /// first wave its power answers and whose last wears its own power, and real quests, bosses and a map place.</summary>
    public static List<string> Validate()
    {
        var errs = Load();
        if (All.Count != Labyrinths.All.Length) errs.Add($"labyrinth plan: {All.Count} labyrinths, the game has {Labyrinths.All.Length}");
        var bosses = BossData.Ids().ToHashSet();
        foreach (var d in Labyrinths.All)
        {
            var e = Of(d.Id);
            if (e == null) { errs.Add($"labyrinth plan: {d.Id} has no row"); continue; }
            string w = $"labyrinth plan {e.Id}";
            if (e.PowerId != d.Power) errs.Add($"{w}: power {e.Power} but the game says {d.Power}");
            if (e.Rooms.Count != 6) errs.Add($"{w}: {e.Rooms.Count} rooms, the rule is six");
            for (int i = 0; i < e.Rooms.Count; i++)
                if (e.Rooms[i].Order != i + 1 || e.Rooms[i].Role != Roles[Math.Min(i, Roles.Count - 1)]) errs.Add($"{w}: room {e.Rooms[i].Id} is out of the pattern");
            if (e.LessonRoom == "" || !Elements.TryParse(e.LessonWard, out var lw) || !EnemyWard.Answers[lw].Contains(d.Power))
                errs.Add($"{w}: no room teaches a ward {Elements.Name(d.Power)} breaks");
            foreach (var r in e.Rooms) foreach (var ward in r.Wards)
                    if (ward.Length > 0 && ward != "per room" && !Elements.TryParse(ward, out _)) errs.Add($"{w}: room {r.Id} ward \"{ward}\" is not a power");
            foreach (var q in new[] { e.QuestWalk, e.QuestTrial, e.QuestOwn })
                if (!FileAccess.FileExists($"res://data/quests/{q}.json")) errs.Add($"{w}: quest {q} is missing");
            if (!bosses.Contains(e.Keeper)) errs.Add($"{w}: keeper {e.Keeper} is missing");
            if (!bosses.Contains(e.TrialBoss)) errs.Add($"{w}: trial boss {e.TrialBoss} is missing");
            if (WorldMap.Places.Count > 0 && WorldMap.Places.All(p => p.Id != e.Place)) errs.Add($"{w}: map place {e.Place} is missing");
            var enc = Encounters.Get(e.Proving);
            if (enc == null) { errs.Add($"{w}: proving {e.Proving} is missing"); continue; }
            if (!enc.Repeat) errs.Add($"{w}: the Proving must be repeatable");
            var first = enc.Waves.FirstOrDefault()?.Foes.Where(f => f.WardPower != "").Select(f => Elements.TryParse(f.WardPower, out var p) ? p : (Polarity?)null).ToList();
            if (first == null || first.Count == 0 || first.Any(p => p == null || !EnemyWard.Answers[p.Value].Contains(d.Power)))
                errs.Add($"{w}: the Proving's first wave must wear wards {Elements.Name(d.Power)} breaks");
            var last = enc.Waves.LastOrDefault()?.Foes.FirstOrDefault(f => f.Boss);
            if (last == null || !Elements.TryParse(last.WardPower, out var lp) || lp != d.Power)
                errs.Add($"{w}: the Proving's last leader must wear a {Elements.Name(d.Power)} ward");
            if (e.ProvingMarks <= 0) errs.Add($"{w}: the Proving pays nothing");
        }
        return errs;
    }
}
