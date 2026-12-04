using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;

namespace Remiris.Systems;

/// <summary>
/// Region wildlife and foe spawns from data/world/ecology.json (systems thread 12/02, DRAFT; Wildlife, ecology and
/// overworld budget v1). Pure picker: every 20 s per player the world asks <see cref="Pick"/> what to spawn; it answers
/// with a creature and a group size, or nothing. Rules from the data: under the region cap, rows match the day part, the
/// act and the 'near' tag, weighted by weather; fixed danger (never scales with level); act changes (Cult +25% with an
/// uncleared Cult site in act 3+, Thralls x1.5 at night in act 4, Thralls fall away after the ending); a live raid within
/// 300 m pauses the hostile rows; co-op shares one table with the cap +50%. The world places the spawn 90-160 m away,
/// outside the view cone (<see cref="SpawnRingMin"/>, <see cref="SpawnRingMax"/>) and despawns beyond 220 m.
/// </summary>
public static class EcologySpawner
{
    public const string DataPath = "res://data/world/ecology.json";
    public const float TickSeconds = 20f, SpawnRingMin = 90f, SpawnRingMax = 160f, DespawnRange = 220f, DespawnOutOfView = 30f, KeepClearOf = 60f;

    public sealed record Row(string Creature, float Weight, int GroupMin, int GroupMax, string[] Parts, string Near, int FromAct, Dictionary<string, float> Weather);
    public sealed record Region(string Id, string Band, int Cap, List<Row> Rows);
    public sealed record Creature(string Id, string Kind, string Temper);

    public static readonly Dictionary<string, Region> Regions = new();
    public static readonly Dictionary<string, Creature> Creatures = new();
    static bool _loaded;

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true; Regions.Clear(); Creatures.Clear();
        if (!Godot.FileAccess.FileExists(DataPath)) { errs.Add("ecology: " + DataPath + " not found"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(DataPath));
            var r = doc.RootElement;
            foreach (var c in r.GetProperty("creatures").EnumerateArray())
                Creatures[c.GetProperty("id").GetString()] = new Creature(c.GetProperty("id").GetString(), c.GetProperty("kind").GetString(), c.GetProperty("temper").GetString());
            foreach (var reg in r.GetProperty("regions").EnumerateObject())
            {
                var rows = new List<Row>();
                foreach (var x in reg.Value.GetProperty("rows").EnumerateArray())
                {
                    var g = x.GetProperty("group");
                    var w = new Dictionary<string, float>();
                    if (x.TryGetProperty("weather", out var we)) foreach (var kv in we.EnumerateObject()) w[kv.Name] = kv.Value.GetSingle();
                    rows.Add(new Row(x.GetProperty("creature").GetString(), x.GetProperty("weight").GetSingle(), g[0].GetInt32(), g[1].GetInt32(),
                        x.GetProperty("parts").EnumerateArray().Select(p => p.GetString()).ToArray(),
                        x.TryGetProperty("near", out var n) ? n.GetString() : "", x.TryGetProperty("fromAct", out var fa) ? fa.GetInt32() : 1, w));
                }
                Regions[reg.Name] = new Region(reg.Name, reg.Value.TryGetProperty("band", out var b) ? b.GetString() : "",
                    reg.Value.TryGetProperty("cap", out var cap) ? cap.GetInt32() : 0, rows);
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { errs.Add("ecology: " + ex.Message); }
        foreach (var reg in Regions.Values)
            foreach (var row in reg.Rows)
            {
                if (!Creatures.ContainsKey(row.Creature)) errs.Add($"ecology: {reg.Id} spawns unknown creature {row.Creature}");
                if (row.GroupMin < 1 || row.GroupMax < row.GroupMin) errs.Add($"ecology: {reg.Id} {row.Creature} has a bad group");
            }
        return errs;
    }

    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[ecology] " + e); }

    public static bool Hostile(string creature) => Creatures.TryGetValue(creature, out var c) && c.Temper == "hostile";
    static bool IsThrall(string creature) => Creatures.TryGetValue(creature, out var c) && c.Kind == "thrall";
    static bool IsCult(string creature) => Creatures.TryGetValue(creature, out var c) && c.Kind == "cultist";

    /// <summary>What the world knows at a tick.</summary>
    public struct Context
    {
        public string Region, Part, Weather;   // part: dawn/day/dusk/night; weather: clear, rain, fog, blizzard, chime_storm...
        public int Act, Alive, Players;        // Alive: creatures of this region's table already out
        public string[] NearTags;              // e.g. "water"
        public bool RaidNearby, CultSiteUncleared;
        public string Ending;                  // after the ending: "best" (Thralls slack), "seal" (x0.3), "iron_seal" (Wardens only)
    }

    /// <summary>The weight a row gets now, 0 when it cannot spawn.</summary>
    /// <summary>AI r6 hook: a multiplier on Cult rows by region (CultLife.Weight).</summary>
    public static Func<string, float> CultWeight;

    public static float WeightOf(Row row, in Context c)
    {
        if (!row.Parts.Contains(c.Part) || c.Act < row.FromAct) return 0f;
        if (row.Near.Length > 0 && (c.NearTags == null || !c.NearTags.Contains(row.Near))) return 0f;
        if (c.RaidNearby && Hostile(row.Creature)) return 0f;
        float w = row.Weight;
        if (c.Weather != null && row.Weather.TryGetValue(c.Weather, out var wm)) w *= wm;
        if (IsCult(row.Creature) && c.Act >= 3 && c.CultSiteUncleared) w *= 1.25f;
        if (IsCult(row.Creature) && CultWeight != null) w *= CultWeight(c.Region);   // AI r6: the Cult's strength, heat and wrath there (CultLife)
        if (IsThrall(row.Creature))
        {
            if (c.Act == 4 && c.Part == "night") w *= 1.5f;
            if (c.Ending == "best") w = 0f;
            else if (c.Ending == "seal") w *= 0.3f;
            else if (c.Ending == "iron_seal" && !row.Creature.Contains("warden")) w = 0f;
        }
        return w;
    }

    public static int CapFor(string region, int players)
    {
        Ensure();
        if (!Regions.TryGetValue(region, out var r)) return 0;
        return players >= 2 ? (int)MathF.Floor(r.Cap * 1.5f) : r.Cap;
    }

    /// <summary>One tick: the creature and group to spawn, or null. A group never pushes the region past its cap.</summary>
    public static (string Creature, int Count)? Pick(in Context c, Random rng)
    {
        Ensure();
        if (!Regions.TryGetValue(c.Region ?? "", out var reg)) return null;
        int cap = CapFor(c.Region, Math.Max(1, c.Players));
        if (c.Alive >= cap) return null;
        var ctx = c;
        var weighted = reg.Rows.Select(r => (r, w: WeightOf(r, ctx))).Where(x => x.w > 0f).ToList();
        float total = weighted.Sum(x => x.w);
        if (total <= 0f) return null;
        double roll = rng.NextDouble() * total;
        foreach (var (r, w) in weighted)
        {
            if ((roll -= w) > 0) continue;
            int n = rng.Next(r.GroupMin, r.GroupMax + 1);
            return (r.Creature, Math.Min(n, cap - c.Alive));
        }
        return null;
    }

    public static List<string> Validate()
    {
        var errs = Load();
        if (Regions.Count == 0) return errs;
        var rng = new Random(3);
        var allNear = Regions.Values.SelectMany(r => r.Rows).Select(r => r.Near).Where(n => n.Length > 0).Distinct().ToArray();
        foreach (var reg in Regions.Values)
        {
            if (reg.Rows.Count == 0) continue;
            var seen = new Dictionary<string, int>();
            foreach (var part in new[] { "dawn", "day", "dusk", "night" })
                for (int i = 0; i < 200; i++)
                {
                    var c = new Context { Region = reg.Id, Part = part, Weather = "clear", Act = 5, Alive = 0, Players = 1, NearTags = allNear };
                    var p = Pick(c, rng);
                    if (p is { } x)
                    {
                        seen[x.Creature] = seen.TryGetValue(x.Creature, out var k) ? k + 1 : 1;
                        if (x.Count < 1 || x.Count > reg.Cap) errs.Add($"ecology self-test: {reg.Id} spawned a group of {x.Count}");
                    }
                }
            if (seen.Count == 0) errs.Add($"ecology self-test: {reg.Id} never spawns anything");
        }
        // rules on one region
        var ef = Regions.GetValueOrDefault("east_farms");
        if (ef != null)
        {
            var c = new Context { Region = "east_farms", Part = "night", Weather = "clear", Act = 3, Alive = ef.Cap, Players = 1 };
            if (Pick(c, rng) != null) errs.Add("ecology self-test: spawned over the cap");
            c.Players = 2;
            if (CapFor("east_farms", 2) != (int)(ef.Cap * 1.5f) || Pick(c, rng) == null) errs.Add("ecology self-test: co-op did not raise the cap by half");
            c.Players = 1; c.Alive = 0; c.RaidNearby = true;
            for (int i = 0; i < 200; i++) if (Pick(c, rng) is { } x && Hostile(x.Creature)) { errs.Add("ecology self-test: a hostile spawned during a nearby raid"); break; }
            var heron = ef.Rows.FirstOrDefault(r => r.Near == "water");
            if (heron != null && WeightOf(heron, new Context { Part = "day", Act = 1, NearTags = Array.Empty<string>() }) != 0f) errs.Add("ecology self-test: a water row spawned away from water");
            var cult = ef.Rows.FirstOrDefault(r => IsCult(r.Creature));
            if (cult != null)
            {
                var a = new Context { Part = "night", Act = 3 }; var b = a; b.CultSiteUncleared = true;
                if (Mathf.Abs(WeightOf(cult, b) - WeightOf(cult, a) * 1.25f) > 0.001f) errs.Add("ecology self-test: an uncleared Cult site did not add 25%");
                if (WeightOf(cult, new Context { Part = "day", Act = 3 }) != 0f) errs.Add("ecology self-test: a night-only row spawned by day");
            }
        }
        var thrallRow = Regions.Values.SelectMany(r => r.Rows).FirstOrDefault(r => IsThrall(r.Creature) && !r.Creature.Contains("warden"));
        if (thrallRow != null)
        {
            string part = thrallRow.Parts.Contains("night") ? "night" : thrallRow.Parts[0];
            var baseC = new Context { Part = part, Act = 3 }; var clock = baseC; clock.Act = 4; var best = baseC; best.Ending = "best";
            if (part == "night" && Mathf.Abs(WeightOf(thrallRow, clock) - WeightOf(thrallRow, baseC) * 1.5f) > 0.001f) errs.Add("ecology self-test: Thralls are not x1.5 at night in act 4");
            if (WeightOf(thrallRow, best) != 0f) errs.Add("ecology self-test: Thralls still spawn after the best ending");
        }
        var wolf = Regions.Values.SelectMany(r => r.Rows).FirstOrDefault(r => r.Weather.ContainsKey("fog"));
        if (wolf != null)
        {
            var p = wolf.Parts[0];
            var clear = new Context { Part = p, Act = 5, Weather = "clear", NearTags = new[] { wolf.Near } }; var fog = clear; fog.Weather = "fog";
            if (Mathf.Abs(WeightOf(wolf, fog) - WeightOf(wolf, clear) * wolf.Weather["fog"]) > 0.001f) errs.Add("ecology self-test: the weather multiplier is not applied");
        }
        return errs;
    }
}
