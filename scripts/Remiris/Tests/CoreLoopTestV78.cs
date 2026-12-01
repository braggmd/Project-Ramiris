using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Debugging;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V78Seed()
    {
        const ulong seed = 0xa7c3e19b04d2f8e1UL;
        const ulong other = 0x0123456789abcdefUL;
        bool hash = PlaythroughSeed.Hash64("saiya_schedule") == 0xff7a5cc2919662baUL;
        var slots = PlaythroughSeed.LoadFile();
        var once = PlaythroughSeed.Resolve(seed, slots);
        var twice = PlaythroughSeed.Resolve(seed, slots);
        bool same = once["saiya_schedule"] == "plan_rumour_road_desert" && once["festival_weather"] == "fog"
                    && once["beastmaster_camp_site"] == "site_b" && once["news_carrier"] == "carrier_y"
                    && once.OrderBy(kv => kv.Key).SequenceEqual(twice.OrderBy(kv => kv.Key));
        var alt = PlaythroughSeed.Resolve(other, slots);
        bool varies = alt["saiya_schedule"] != once["saiya_schedule"] || alt["festival_weather"] != once["festival_weather"]
                      || alt["news_carrier"] != once["news_carrier"];
        var extra = slots.ToList();
        extra.Add(new PlaythroughSeed.Slot("extra_notice", new[] { "one", "two", "three" }));
        var grown = PlaythroughSeed.Resolve(seed, extra);
        bool stable = grown["saiya_schedule"] == once["saiya_schedule"] && grown["festival_weather"] == once["festival_weather"]
                      && grown["beastmaster_camp_site"] == once["beastmaster_camp_site"] && grown["news_carrier"] == once["news_carrier"]
                      && grown.ContainsKey("extra_notice");
        Check(hash && slots.Count == 4 && same && varies && stable,
            "v7.5 seed: the same seed picks the same four ids, another seed differs, and a new slot leaves the old picks alone",
            $"hash={hash} same={same} varies={varies} stable={stable} extra={grown.GetValueOrDefault("extra_notice")}", "saves");

        PlaythroughSeed.ApplyLaunch(new[] { "--playthrough-seed=a7c3e19b04d2f8e1", "--seed-override=festival_weather:rain" });
        bool cli = PlaythroughSeed.Pick("saiya_schedule") == "plan_rumour_road_desert" && PlaythroughSeed.Pick("festival_weather") == "rain"
                   && PlaythroughSeed.Overrides.Contains("festival_weather") && PlaythroughSeed.Source == "cli";
        var saved = new SaveData
        {
            SeedHex = PlaythroughSeed.Hex,
            SeedSchema = PlaythroughSeed.Schema,
            SeedResolved = PlaythroughSeed.ResolvedJson(),
            SeedOverrides = string.Join(",", PlaythroughSeed.Overrides),
            SeedSource = PlaythroughSeed.Source,
        };
        var loaded = SaveData.FromDict(saved.ToDict());
        PlaythroughSeed.TrySetMaster("0123456789abcdef", "f3");
        PlaythroughSeed.Restore(loaded.SeedHex, PlaythroughSeed.ParseMap(loaded.SeedResolved),
            loaded.SeedOverrides.Split(',', System.StringSplitOptions.RemoveEmptyEntries), loaded.SeedSource);
        bool round = loaded.SeedHex == "a7c3e19b04d2f8e1" && PlaythroughSeed.Pick("festival_weather") == "rain"
                     && PlaythroughSeed.Pick("saiya_schedule") == "plan_rumour_road_desert" && PlaythroughSeed.Source == "cli";
        Check(cli && round,
            "v7.5 seed: a command-line override wins, and a save round-trip keeps the seed and the picks",
            $"cli={cli} round={round} weather={PlaythroughSeed.Pick("festival_weather")}", "saves");

        var folder = SessionLog.Folder;
        SessionLog.SetEnabled(false, persist: false);
        SessionLog.Folder = "user://test_seed_logs";
        SessionLog.SetEnabled(true, persist: false);
        var text = SessionLog.ReadFile(SessionLog.CurrentPath);
        bool logged = text.Contains("\"type\":\"seed\"") && text.Contains("a7c3e19b04d2f8e1") && text.Contains("festival_weather");
        SessionLog.SetEnabled(false, persist: false);
        SessionLog.Folder = folder;
        Check(logged, "v7.5 seed: the session log records the seed and the picks", logged ? "seed line present" : text, "debug");
        await Frames(1);
    }
}
