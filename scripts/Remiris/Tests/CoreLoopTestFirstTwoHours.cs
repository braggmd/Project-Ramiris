using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Godot;

namespace Remiris.Tests;

/// <summary>First-two-hours data (items, the satchel and bell feeds, unwired how-to pages). Tag: ftdata.</summary>
public partial class CoreLoopTest
{
    static readonly string[] HowToIds =
    {
        "move", "sprint", "use", "climb", "throw", "noise_turns", "hold_still", "run_noise", "stealth_hold", "darkness",
        "lure", "grab", "parry", "lockdown_doors", "save_bed", "journal_open", "dodge", "lose_wanted", "first_cast", "finisher", "shop",
    };
    static readonly string[] HowToLeftOut = { "hold_hud", "attack", "parkour" };
    static readonly Regex HowToUnlock = new(@"^tut\.[a-z_]+\.done$");

    async Task FirstTwoHoursDataTests()
    {
        const string tag = "ftdata";
        var stamp = ItemRow("fest_bread_stamp");
        bool stampOk = stamp.HasValue && stamp.Value.TryGetProperty("questItem", out var q) && q.ValueKind == JsonValueKind.True
            && stamp.Value.TryGetProperty("stack", out var st) && st.TryGetInt32(out int stack) && stack == 1
            && stamp.Value.TryGetProperty("price", out var pr) && pr.TryGetInt32(out int price) && price == 0
            && stamp.Value.TryGetProperty("kind", out var kind) && kind.GetString() == "key";
        Check(stampOk, "ftdata fest_bread_stamp is a key quest item with stack 1 and price 0",
            stamp.HasValue ? stamp.Value.ToString() : "row missing", tag);

        var cakes = ItemRow("honey_cakes");
        bool cakesSame = cakes.HasValue && cakes.Value.GetProperty("name").GetString() == "Honey Cakes"
            && cakes.Value.GetProperty("price").GetInt32() == 4 && cakes.Value.GetProperty("stack").GetInt32() == 10
            && cakes.Value.GetProperty("kind").GetString() == "consumable";
        Check(cakesSame, "ftdata the honey_cakes item row is unchanged",
            cakes.HasValue ? $"name={cakes.Value.GetProperty("name").GetString()} price={cakes.Value.GetProperty("price")} stack={cakes.Value.GetProperty("stack")}" : "row missing", tag);

        using var feeds = ParseData("res://data/story/feeds.json");
        var rows = feeds.RootElement.GetProperty("feeds").EnumerateArray().ToList();
        var satchel = rows.FirstOrDefault(r => r.TryGetProperty("id", out var id) && id.GetString() == "satchel");
        bool satchelHas = satchel.ValueKind == JsonValueKind.Object && satchel.TryGetProperty("items", out var sit)
            && sit.TryGetProperty("fest_bread_stamp", out var nStamp) && nStamp.TryGetInt32(out int gotStamp) && gotStamp == 1
            && sit.TryGetProperty("ring_bread", out var loaf) && loaf.TryGetInt32(out int gotLoaf) && gotLoaf == 1;
        Check(satchelHas, "ftdata the satchel feed includes one fest_bread_stamp",
            satchel.ValueKind == JsonValueKind.Object && satchel.TryGetProperty("items", out var shown) ? shown.ToString() : "no satchel feed", tag);

        var bells = rows.Where(r => r.TryGetProperty("when", out var w) && w.GetString() == "fest.bell_rung").ToList();
        bool bell = bells.Count == 1 && bells[0].TryGetProperty("items", out var bit)
            && bit.TryGetProperty("honey_cakes", out var cakesN) && cakesN.TryGetInt32(out int gotCakes) && gotCakes == 1;
        Check(bell, "ftdata a feed on fest.bell_rung grants one honey_cakes",
            $"rows={bells.Count} items={(bells.Count == 1 && bells[0].TryGetProperty("items", out var bi) ? bi.ToString() : "")}", tag);

        var howIds = new List<string>();
        var howBad = new List<string>();
        bool howParsed = false;
        if (FileAccess.FileExists("res://data/text/howto_pages_OPTION.json"))
        {
            using var how = ParseData("res://data/text/howto_pages_OPTION.json");
            howParsed = how.RootElement.TryGetProperty("pages", out var pages) && pages.ValueKind == JsonValueKind.Array;
            if (howParsed)
                foreach (var p in pages.EnumerateArray())
                {
                    string id = p.TryGetProperty("id", out var i) ? i.GetString() ?? "" : "";
                    howIds.Add(id);
                    string text = p.TryGetProperty("text", out var t) ? t.GetString() ?? "" : "";
                    if (text.Length == 0) howBad.Add(id + ":empty");
                    if (!p.TryGetProperty("unlock", out var u) || !HowToUnlock.IsMatch(u.GetString() ?? "")) howBad.Add(id + ":unlock");
                }
        }
        bool howIdsOk = howIds.SequenceEqual(HowToIds);
        bool howLeftOut = HowToLeftOut.All(x => !howIds.Contains(x));
        Check(howParsed && howIdsOk && howLeftOut && howBad.Count == 0,
            "ftdata how-to pages are the 21 unwired ids, each with text and a tut.<id>.done unlock",
            $"parsed={howParsed} ids={howIds.Count} leftOut={howLeftOut} bad={string.Join(",", howBad)}", tag);

        using var steam = ParseData("res://data/platform/steam.json");
        string endCard = steam.RootElement.GetProperty("demo").GetProperty("endCard").GetString();
        Check(endCard == "The demo ends here. Wishlist Ramiris to keep your save.",
            "ftdata steam.json endCard is unchanged", endCard ?? "", tag);

        using var merchants = ParseData("res://data/economy/merchants.json");
        var dust = merchants.RootElement.GetProperty("merchants").EnumerateArray()
            .FirstOrDefault(m => m.TryGetProperty("district", out var d) && d.GetString() == "dustveil");
        var stock = dust.ValueKind == JsonValueKind.Object && dust.TryGetProperty("stock", out var sk)
            ? sk.EnumerateArray().Select(x => x.GetProperty("item").GetString()).ToList() : new List<string>();
        var rare = dust.ValueKind == JsonValueKind.Object && dust.TryGetProperty("rare", out var rr)
            ? rr.EnumerateArray().Select(x => x.GetString()).ToList() : new List<string>();
        bool dustSame = stock.SequenceEqual(new[] { "dustveil_noodles", "festival_skewers", "ring_bread", "smoked_eel", "roast_chestnuts", "clan_jerky" })
            && rare.SequenceEqual(new[] { "lantern_pie" })
            && dust.TryGetProperty("name", out var dn) && dn.GetString() == "Dustveil noodle row";
        Check(dustSame, "ftdata Dustveil noodle-row stock is unchanged",
            $"stock={string.Join(",", stock)} rare={string.Join(",", rare)}", tag);

        await Frames(1);
    }

    static JsonDocument ParseData(string path)
    {
        string text = string.Join("\n", FileAccess.GetFileAsString(path).Split('\n').Where(l => !l.TrimStart().StartsWith("//")));
        return JsonDocument.Parse(text);
    }

    static JsonElement? ItemRow(string id)
    {
        using var doc = ParseData("res://data/items/items.json");
        foreach (var row in doc.RootElement.GetProperty("items").EnumerateArray())
            if (row.TryGetProperty("id", out var i) && i.GetString() == id) return row.Clone();
        return null;
    }
}
