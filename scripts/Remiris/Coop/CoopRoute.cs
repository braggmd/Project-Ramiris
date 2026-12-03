using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Story;

namespace Remiris.Coop;

/// <summary>v9 co-op QA routes (OPTION): the "coop" block of a route in data/tests/routes (files named coop_*.json). A
/// route's "quests" are the story beats it stands for (checked like every route); the "coop" block says which two-player
/// run plays them, who does each step (seat 1 or 2), and what must hold after. The live runner is the coopqa test, which
/// plays each step with real bodies and writes user://qa/coop_matrix.txt. [DRAFT - Claude]</summary>
public sealed class CoopRoute
{
    public sealed record Step(int Seat, string Do, string Arg);

    public string Id = "", Play = "", Boss = "", Labyrinth = "", About = "";
    public int Seats;
    public readonly List<Step> Steps = new();
    public string[] Expect = System.Array.Empty<string>();

    public const string Prefix = "coop_";

    /// <summary>The runs the live runner knows, and the steps each takes. A step names a seat (1 or 2) except "both" steps.</summary>
    public static readonly Dictionary<string, string[]> Plays = new()
    {
        ["yard"] = new[] { "call", "string", "parry", "break", "finish", "wall" },
        ["labyrinth"] = new[] { "source", "light", "keeper", "turn", "ward", "parry", "strike", "down" },
        ["fire_warrant"] = new[] { "house", "fire", "burn", "report", "arrest" },
        ["duel"] = new[] { "boss", "guard", "front", "behind", "thrum", "well", "seal", "anchor", "turn", "parry", "mantle", "dawn", "strike", "leave", "down",
            "summon", "edge", "withdraw", "caught", "slack", "crush" },
    };

    /// <summary>What a route may expect. "flag:x" is a story flag; "talk:x" a scene seen; the rest are named checks the
    /// runner measures (see the coopqa test).</summary>
    public static readonly string[] Checks =
    {
        "lessons_both", "overrides_cleared", "source_by_2", "lamps_by_both", "keeper_turned", "damage_both", "keeper_down",
        "ward_by_2", "parry_by_1", "arson", "witnessed", "wanted", "settled_by_2", "fire_by_2",
        "guard_blocks_front", "guard_lets_behind", "guard_broken_by_2", "well_pulls_both", "anchor_own", "boss_turned", "boss_down", "stayed_on_leave",
        "seats_hooked", "parry_row_shared", "dawn_by_2", "seal_pulls_both",
        "health_two", "summons_split", "edge_by_1", "edge_by_2", "withdrew", "caught_1", "caught_2", "slack", "thread_by_1", "thread_by_2", "crush_by_1", "crush_by_2",
    };

    static readonly JsonDocumentOptions Opts = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public static IEnumerable<string> Names() => QuestData.Ids(QuestData.RouteFolder).Where(n => n.StartsWith(Prefix));

    public static CoopRoute Load(string name, List<string> errors)
    {
        string path = QuestData.RouteFolder + name + ".json";
        if (!FileAccess.FileExists(path)) { errors.Add($"coop route {name}: file not found"); return null; }
        var r = new CoopRoute();
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(path), Opts);
            var root = doc.RootElement;
            r.Id = root.TryGetProperty("id", out var id) ? id.GetString() ?? "" : "";
            r.About = root.TryGetProperty("about", out var ab) ? ab.GetString() ?? "" : "";
            if (!root.TryGetProperty("coop", out var c) || c.ValueKind != JsonValueKind.Object) { errors.Add($"coop route {name}: needs a \"coop\" block"); return null; }
            r.Seats = c.TryGetProperty("seats", out var s) && s.ValueKind == JsonValueKind.Number ? s.GetInt32() : 0;
            r.Play = c.TryGetProperty("play", out var p) ? p.GetString() ?? "" : "";
            r.Boss = c.TryGetProperty("boss", out var b) ? b.GetString() ?? "" : "";
            r.Labyrinth = c.TryGetProperty("labyrinth", out var l) ? l.GetString() ?? "" : "";
            if (c.TryGetProperty("steps", out var st) && st.ValueKind == JsonValueKind.Array)
                foreach (var e in st.EnumerateArray())
                {
                    int seat = e.TryGetProperty("seat", out var se) && se.ValueKind == JsonValueKind.Number ? se.GetInt32() : 0;
                    string d = e.TryGetProperty("do", out var dd) ? dd.GetString() ?? "" : "";
                    string arg = e.TryGetProperty("arg", out var aa) ? aa.ToString() : "";
                    r.Steps.Add(new Step(seat, d, arg));
                }
            if (c.TryGetProperty("expect", out var ex) && ex.ValueKind == JsonValueKind.Array)
                r.Expect = ex.EnumerateArray().Select(x => x.GetString() ?? "").ToArray();
        }
        catch (JsonException ex) { errors.Add($"coop route {name}: {ex.Message}"); return null; }

        if (r.Seats != 2) errors.Add($"coop route {name}: \"seats\" must be 2");
        if (!Plays.TryGetValue(r.Play, out var steps)) { errors.Add($"coop route {name}: unknown play \"{r.Play}\" (known: {string.Join(", ", Plays.Keys)})"); return r; }
        if (r.Steps.Count == 0) errors.Add($"coop route {name}: needs \"steps\"");
        foreach (var st in r.Steps)
        {
            if (!steps.Contains(st.Do)) errors.Add($"coop route {name}: play {r.Play} has no step \"{st.Do}\"");
            if (st.Seat is not (0 or 1 or 2)) errors.Add($"coop route {name}: step {st.Do} has seat {st.Seat} (1, 2, or 0 for both)");
        }
        if (r.Steps.Select(x => x.Seat).Where(x => x > 0).Distinct().Count() < 2) errors.Add($"coop route {name}: both seats must do something");
        if (r.Play is "duel" && r.Boss.Length == 0) errors.Add($"coop route {name}: a duel names its \"boss\"");
        if (r.Play is "labyrinth" && r.Labyrinth.Length == 0) errors.Add($"coop route {name}: a labyrinth run names its \"labyrinth\"");
        if (r.Boss.Length > 0 && !BossData.Ids().Contains(r.Boss)) errors.Add($"coop route {name}: boss \"{r.Boss}\" has no file");
        if (r.Expect.Length == 0) errors.Add($"coop route {name}: needs \"expect\"");
        foreach (var e in r.Expect)
            if (!(e.StartsWith("flag:") || e.StartsWith("talk:") || Checks.Contains(e))) errors.Add($"coop route {name}: unknown expect \"{e}\"");
        return r;
    }
}
