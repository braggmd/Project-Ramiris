using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>Collectibles (Oriid 12/06 "Common plus rare finds"; plan phase 2, 12/10). Data: data/world/collectibles.json
/// [DRAFT - Claude]. GLINTS are the common pickup (crystal chips): placed ones are taken once (ws.glint.&lt;id&gt;), fodder
/// shakes a few loose. RELICS are the rare finds (the Collector's book lore finds); a region's full set pays one extra
/// fruit (Growth.RelicSetDone). All state is world values, so it saves with everything else:
/// ws.glints (held), ws.glints.found (ever found), ws.glint.&lt;id&gt; = 1, ws.relic.&lt;id&gt; = 1.</summary>
public static class Collectibles
{
    public const string DataPath = "res://data/world/collectibles.json";

    public sealed class Relic { public string Id = "", Region = "", Kind = "", Name = "", Where = "", Text = ""; }
    public sealed class Region { public string Id = "", Name = ""; }

    static readonly Dictionary<string, Relic> _relics = new();
    static readonly List<Region> _regions = new();
    static bool _loaded;
    public static int FodderMin = 1, FodderMax = 3;
    public static event System.Action Changed;

    public static void Load()
    {
        if (_loaded || !FileAccess.FileExists(DataPath)) return;
        _loaded = true;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(DataPath), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var root = doc.RootElement;
        if (root.TryGetProperty("fodderGlints", out var fg)) { var a = fg.EnumerateArray().Select(x => x.GetInt32()).ToArray(); FodderMin = a[0]; FodderMax = a[^1]; }
        foreach (var r in root.GetProperty("regions").EnumerateArray())
            _regions.Add(new Region { Id = r.GetProperty("id").GetString(), Name = r.GetProperty("name").GetString() });
        foreach (var r in root.GetProperty("relics").EnumerateArray())
        {
            string S(string k) => r.TryGetProperty(k, out var v) ? v.GetString() ?? "" : "";
            var rel = new Relic { Id = S("id"), Region = S("region"), Kind = S("kind"), Name = S("name"), Where = S("where"), Text = S("text") };
            _relics[rel.Id] = rel;
        }
    }

    public static IReadOnlyList<Region> Regions { get { Load(); return _regions; } }
    public static IEnumerable<Relic> RelicsIn(string region) { Load(); return _relics.Values.Where(r => r.Region == region); }
    public static Relic GetRelic(string id) { Load(); return id != null && _relics.TryGetValue(id, out var r) ? r : null; }

    // ---------------------------------------------------------------- glints
    public static int Glints => WorldState.GetInt("glints");
    public static int GlintsFound => WorldState.GetInt("glints.found");
    public static bool GlintTaken(string id) => id != "" && WorldState.GetInt("glint." + id) > 0;

    /// <summary>A glint picked up. A placed one (id) is taken once; a loose one (id "") just counts.</summary>
    public static void TakeGlint(string id, int value = 1)
    {
        if (id != "") { if (GlintTaken(id)) return; WorldState.Set("glint." + id, 1); }
        WorldState.Set("glints", Glints + value);
        WorldState.Set("glints.found", GlintsFound + value);
        Changed?.Invoke();
    }

    public static bool SpendGlints(int n)
    {
        if (n <= 0) return true;
        if (Glints < n) return false;
        WorldState.Set("glints", Glints - n);
        Changed?.Invoke();
        return true;
    }

    // ---------------------------------------------------------------- relics
    public static bool HasRelic(string id) => WorldState.GetInt("relic." + id) > 0;
    public static int FoundIn(string region) => RelicsIn(region).Count(r => HasRelic(r.Id));

    /// <summary>A relic found. Returns the line to show (with the set's extra fruit when this one finishes it), or "".</summary>
    public static string TakeRelic(string id)
    {
        var r = GetRelic(id);
        if (r == null || HasRelic(id)) return "";
        WorldState.Set("relic." + id, 1);
        int found = FoundIn(r.Region), all = RelicsIn(r.Region).Count();
        string line = $"Relic: {r.Name} ({found}/{all} in {Regions.FirstOrDefault(x => x.Id == r.Region)?.Name ?? r.Region}). In the Collector's book.";
        if (found == all && Growth.RelicSetDone(r.Region)) line += " The set is whole: one more fruit for the tree.";
        Changed?.Invoke();
        return line;
    }

    /// <summary>Data check for --validate-data.</summary>
    public static List<string> Validate()
    {
        var errs = new List<string>();
        Load();
        foreach (var r in _relics.Values)
        {
            if (_regions.All(x => x.Id != r.Region)) errs.Add($"collectibles: relic {r.Id} is in unknown region '{r.Region}'");
            if (r.Kind is not ("whisper_shard" or "king_scrap" or "sentence_page")) errs.Add($"collectibles: relic {r.Id} has unknown kind '{r.Kind}'");
            if (r.Name == "" || r.Text == "") errs.Add($"collectibles: relic {r.Id} needs a name and text");
        }
        return errs;
    }
}
