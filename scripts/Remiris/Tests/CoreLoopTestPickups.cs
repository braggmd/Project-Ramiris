using System.Threading.Tasks;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>Every pickup is useful (Oriid 12/02, card 12/03): every raw name a gathering node or hunt gives becomes an
/// item row or marks; hides become smith hide tiers; honey heals from the pack when there is no bandage. Tag: smith.</summary>
public partial class CoreLoopTest
{
    async Task PickupTests()
    {
        var errs = Pickups.Load();
        // every raw name in ecology.json resolves to a real row (or marks)
        var text = string.Join("\n", Godot.FileAccess.GetFileAsString("res://data/world/ecology.json").Split('\n'));
        var unknown = new System.Collections.Generic.List<string>();
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, "\"(?:gives|yields)\"\\s*:\\s*\\[([^\\]]*)\\]"))
            foreach (System.Text.RegularExpressions.Match q in System.Text.RegularExpressions.Regex.Matches(m.Groups[1].Value, "\"([^\"]+)\""))
            {
                string raw = q.Groups[1].Value;
                if (raw.Contains('<')) continue;
                string id = Pickups.Resolve(raw);
                if (id != "" && !Remiris.Systems.Items.Known(id) && !unknown.Contains(raw)) unknown.Add(raw);
            }
        bool hide = Pickups.Resolve("hide_heavy") == "cloth_and_hide_woven";
        int honey0 = Remiris.Systems.Items.Count("honey");
        Pickups.Give("honey");
        var p = P;
        bool ate = true;
        if (p != null)
        {
            foreach (var h in new[] { "herb", "berry", "mushroom", "root", "meat", "meat_small", "fish_glow" }) while (Remiris.Systems.Items.Count(h) > 0) Remiris.Systems.Items.Take(h);
            p.Health.SetCurrent(p.Health.MaxHealth - 30f);
            float hp0 = p.Health.Current;
            ate = p.EatForage() && p.Health.Current > hp0 && Remiris.Systems.Items.Count("honey") == honey0;
        }
        foreach (var h in new[] { "honey", "herb", "berry", "mushroom", "root", "meat", "meat_small", "fish_glow", "glow_moss" })
            while (Remiris.Systems.Items.Count(h) > 0) Remiris.Systems.Items.Take(h);
        await Frames(1);
        Check(errs.Count == 0 && unknown.Count == 0 && hide && ate,
            "pickups: every gathered or hunted name becomes a real item or marks (hides feed the smith); a forage heal eats from the pack with no bandage",
            $"errs={string.Join(";", errs)} unknown={string.Join(",", unknown)} hide={hide} ate={ate} player={p != null}", "smith");
    }

    /// <summary>Game text v9 (story thread, vault bbf2038): every item has a name and description, the item quality
    /// "masterwork" reads Master-made (smith grade 4 keeps Masterwork), and the new text files parse. Tag: smith.</summary>
    void GameTextV9Tests()
    {
        var bad = new System.Collections.Generic.List<string>();
        Godot.Collections.Dictionary Read(string name)
        {
            var v = Godot.Json.ParseString(Godot.FileAccess.GetFileAsString($"res://data/text/{name}.json"));
            if (v.VariantType != Godot.Variant.Type.Dictionary) { bad.Add(name + " does not parse"); return new(); }
            return v.AsGodotDictionary();
        }
        var items = Read("items");
        var text = items.ContainsKey("items") ? items["items"].AsGodotDictionary() : new();
        foreach (var d in ItemDatabase_Ids())
            if (!text.ContainsKey(d)) bad.Add("no text for item " + d);
        string quality = items.ContainsKey("grades") ? items["grades"].AsGodotDictionary()["quality"].AsGodotDictionary()["masterwork"].AsString() : "";
        foreach (var f in new[] { "smith", "shops_v9", "menus", "status" }) Read(f);
        bool grade4 = Remiris.Systems.Smith.GradeNames.Length > 4 && Remiris.Systems.Smith.GradeNames[4] == "Masterwork";
        Check(bad.Count == 0 && quality == "Master-made" && grade4,
            "game text v9: every item has a name and description, item quality reads Master-made apart from smith grade 4 (Masterwork), and the smith, shop, menu and status text parse",
            $"bad={bad.Count} {string.Join(";", bad.GetRange(0, System.Math.Min(6, bad.Count)))} quality={quality} grade4={grade4}", "smith");
    }

    static System.Collections.Generic.IEnumerable<string> ItemDatabase_Ids()
    {
        var v = Godot.Json.ParseString(Godot.FileAccess.GetFileAsString("res://data/items/items.json"));
        var root = v.AsGodotDictionary();
        foreach (var e in root["items"].AsGodotArray()) yield return e.AsGodotDictionary()["id"].AsString();
    }
}
