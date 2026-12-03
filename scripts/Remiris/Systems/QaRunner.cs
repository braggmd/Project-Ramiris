using System;
using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// QA plan v1 helpers (systems thread 12/02, DRAFT). Two checks the local CI script (tools/ci.sh) drives through
/// --validate-data, so no game file needs a new flag:
///  * <see cref="SaveFuzz"/> (always on): seeded random flag lists, old and new, through <see cref="SaveV2.Migrate"/>.
///    A migrated save must keep every flag (or its rename), be idempotent, end on the current version, never take a
///    newer-build save apart, and never throw;
///  * <see cref="RouteMatrix"/> (only with --qa-matrix): every route in data/tests/routes played by
///    <see cref="QuestCampaign.PlayRoute"/>, ending routes with the family origin and the slice with all three origins.
///    A quest chain that does not finish is an error; end flags set by options or levels, and other-household talks, are
///    warnings (this bot ends talks and forces fights, it does not pick options).
/// Results also go to user://qa/matrix.txt for the CI summary.
/// </summary>
public static class QaRunner
{
    public static readonly string[] Origins = { "family", "orphan", "escaped" };
    public static readonly string[] EndingRoutes = { "main", "saiya", "watch", "parting", "redemption", "evil", "damnation", "unmaking", "final_king" };
    public const string SliceRoute = "slice_v1";
    /// <summary>KI-14: the household talks (a1_door_*, a1_skip_*, a1_job_*_pay) are per household by design, so the slice
    /// also runs once per household; together the runs cover every household's talks.</summary>
    public static readonly string[] Households = { "brin", "pell", "rook", "tovik" };
    public static int FuzzRuns = 200, FuzzSeed = 9001;

    public static bool MatrixWanted => Godot.OS.GetCmdlineUserArgs().Contains("--qa-matrix");

    public static List<string> Validate()
    {
        var errs = SaveFuzz(FuzzRuns, FuzzSeed);
        if (MatrixWanted) errs.AddRange(RouteMatrix(out _));
        return errs;
    }

    // ------------------------------------------------------------------ save/load fuzzing

    static readonly string[] Plain =
    {
        "companion.kaelin.recruited", "companion.saiya.recruited", "companion.rhen.dead", "companion.wade.recruited",
        "quest.rq_rf_8.done", "scene.rf_read_entry", "labyrinth.pyre.cleared", "labyrinth.rabbit_way", "household.brin",
        "law.remember.tess", "rf.blood", "home.rabbit_folk_burrow.owned", "skill.haggle", "ending.seen.ascension", "x.unknown.flag",
    };
    static readonly string[] Values =
    {
        "wanted", "act", "origin", "heart.band", "marks", "clock.minutes", "law.heat", "party.slot1", "time.dawn_day", "rf.route",
        "companion.kaelin.loyalty", "home.upkeep_owed", "debt.flat", "stash.shelter",
    };
    static readonly string[] Bands = { "absolute_good", "good", "neutral", "evil", "absolute_evil" };

    static string RandomValue(Random r, string key) => key switch
    {
        "wanted" => r.Next(0, 6).ToString(),
        "act" => r.Next(1, 6).ToString(),
        "origin" => Origins[r.Next(3)],
        "heart.band" => Bands[r.Next(Bands.Length)],
        "clock.minutes" => r.Next(0, 1440 * 40).ToString(),
        "party.slot1" => new[] { "", "kaelin", "saiya", "rhen" }[r.Next(4)],
        _ => r.Next(-50, 5000).ToString(),
    };

    public static List<string> RandomSave(Random r, int version)
    {
        var list = new List<string>();
        int n = r.Next(0, 40);
        for (int i = 0; i < n; i++)
        {
            if (r.Next(2) == 0) list.Add(Plain[r.Next(Plain.Length)]);
            else { var k = Values[r.Next(Values.Length)]; list.Add(WorldState.ValuePrefix + k + "=" + RandomValue(r, k)); }
        }
        foreach (var rn in FlagRegistry.Renames) if (r.Next(6) == 0) list.Add(rn.From);
        if (r.Next(8) == 0 && list.Count > 0) list.Add(list[r.Next(list.Count)]);   // a duplicate
        if (version > 1) list.Add(SaveV2.VersionFlag + "=" + version);
        return list.OrderBy(_ => r.Next()).ToList();
    }

    /// <summary>The flag a save's flag should become after every rename that applies to its version.</summary>
    static string Expected(string f, int from)
    {
        for (int g = 0; g < 8; g++)
        {
            int eq = f.IndexOf('='); string key = eq > 0 ? f[..eq] : f, tail = eq > 0 ? f[eq..] : "";
            var r = FlagRegistry.Renames.FirstOrDefault(x => x.From == key && x.Since > from);
            if (r.From == null) break;
            f = r.To + tail;
        }
        return f;
    }

    public static List<string> SaveFuzz(int runs, int seed)
    {
        var errs = new List<string>();
        var r = new Random(seed);
        for (int i = 0; i < runs && errs.Count < 8; i++)
        {
            int version = r.Next(1, SaveV2.Current + 2);   // includes one newer than this build
            var save = RandomSave(r, version);
            try
            {
                var once = SaveV2.Migrate(save, out int from, out _);
                if (version > SaveV2.Current)
                {
                    if (!once.SequenceEqual(save)) errs.Add($"save fuzz #{i}: a newer-build save (v{version}) was changed");
                    continue;
                }
                if (from != version) errs.Add($"save fuzz #{i}: read as v{from}, written as v{version}");
                if (SaveV2.VersionOf(once) != SaveV2.Current) errs.Add($"save fuzz #{i}: v{version} did not end on v{SaveV2.Current}");
                var set = new HashSet<string>(once);
                foreach (var f in save.Where(f => !f.StartsWith(SaveV2.VersionFlag + "=")))
                {
                    string want = Expected(f, version);
                    // a v3 fill may set a ws. value again (one value per key); the key must still be there
                    bool kept = set.Contains(want) || (want.StartsWith(WorldState.ValuePrefix) && want.Contains('=') && once.Any(o => o.StartsWith(want[..(want.IndexOf('=') + 1)])));
                    if (!kept) { errs.Add($"save fuzz #{i}: v{version} lost '{f}'"); break; }
                }
                if (once.Count != set.Count) errs.Add($"save fuzz #{i}: duplicates after migrating");
                var twice = SaveV2.Migrate(once, out _, out int renamed2);
                if (!twice.ToHashSet().SetEquals(set) || renamed2 != 0) errs.Add($"save fuzz #{i}: migrating twice changed the save");
            }
            catch (Exception e) { errs.Add($"save fuzz #{i}: threw {e.GetType().Name}: {e.Message}"); }
        }
        // edge saves
        foreach (var edge in new[] { new List<string>(), null, new List<string> { SaveV2.VersionFlag + "=junk" }, new List<string> { "=", "ws.=", "ws.wanted=" } })
        {
            try { var m = SaveV2.Migrate(edge, out _, out _); if (SaveV2.VersionOf(m) < 1) errs.Add("save fuzz: an edge save came out with no version"); }
            catch (Exception e) { errs.Add($"save fuzz: an edge save threw {e.GetType().Name}: {e.Message}"); }
        }
        return errs;
    }

    // ------------------------------------------------------------------ route bots

    /// <summary>Reached: the quest chain ran to its end and every expected end flag holds. ChainOk: the chain ran to its end
    /// but some end flags did not hold; those are set by dialogue options or by levels, which this bot does not play (it ends
    /// talks, it does not pick options, and it forces fights and rooms), so they are warnings for the in-game campaign bot.</summary>
    public sealed record Cell(string Route, string Origin, string Household, bool Reached, bool ChainOk, int Quests, int Talks, int Forced, int OtherHousehold, string Note);

    public static List<string> RouteMatrix(out List<Cell> cells)
    {
        var errs = new List<string>(); cells = new();
        var plan = EndingRoutes.Select(r => (r, "family", "brin")).Concat(Origins.Select(o => (SliceRoute, o, "brin")))
            .Concat(Households.Skip(1).Select(h => (SliceRoute, "family", h)));
        foreach (var (route, origin, household) in plan)
        {
            if (!Godot.FileAccess.FileExists(QuestData.RouteFolder + route + ".json")) { errs.Add($"qa matrix: route {route} is missing"); continue; }
            QuestCampaign.PlayReport rep;
            try { rep = QuestCampaign.PlayRoute(route, household, origin); }
            catch (Exception e) { errs.Add($"qa matrix: {route}/{origin}/{household} threw {e.GetType().Name}: {e.Message}"); continue; }
            bool chain = rep.Problems.Count == 0 && rep.Quests > 0;
            string note = rep.Problems.Count > 0 ? rep.Problems[0] : rep.Missing.Count > 0 ? "end flags from options or levels: " + string.Join(",", rep.Missing.Distinct()) : "";
            cells.Add(new Cell(route, origin, household, rep.Reached, chain, rep.Quests, rep.Talks, rep.NonTalkForced, rep.OtherHouseholdTalks, note));
            if (!chain) errs.Add($"qa matrix: {route}/{origin}/{household} quest chain did not finish ({rep.Quests} quests; {note})");
            else if (!rep.Reached) Godot.GD.Print($"[qa] warn: {route}/{origin}/{household} chain ok, {note}");
        }
        WriteMatrix(cells);
        return errs;
    }

    static void WriteMatrix(List<Cell> cells)
    {
        Godot.DirAccess.MakeDirRecursiveAbsolute("user://qa");
        using var f = Godot.FileAccess.Open("user://qa/matrix.txt", Godot.FileAccess.ModeFlags.Write);
        if (f == null) return;
        f.StoreLine("route\torigin\thousehold\treached\tchain\tquests\ttalks\tforced\tother_household\tnote");
        foreach (var c in cells) f.StoreLine($"{c.Route}\t{c.Origin}\t{c.Household}\t{(c.Reached ? "yes" : "no")}\t{(c.ChainOk ? "ok" : "BROKEN")}\t{c.Quests}\t{c.Talks}\t{c.Forced}\t{c.OtherHousehold}\t{c.Note}");
        Godot.GD.Print("[qa] matrix: " + string.Join(" ", cells.Select(c => $"{c.Route}/{c.Origin}/{c.Household}={(c.Reached ? "ok" : c.ChainOk ? "chain" : "BROKEN")}")));
    }
}
