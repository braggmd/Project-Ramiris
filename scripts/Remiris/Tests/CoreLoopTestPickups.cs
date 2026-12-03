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
}
