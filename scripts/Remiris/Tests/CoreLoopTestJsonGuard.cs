using System.Threading.Tasks;
using Remiris.City;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>Broken data keeps the old fallback and says why. Tag: json.</summary>
public partial class CoreLoopTest
{
    Task JsonGuardTests()
    {
        int fallback = Constants.BestOwnStepsDefault;
        int good = Labyrinths.ReadOwnSteps("{\"endings\":{\"best\":{\"ownSteps\":2}}}", fallback, out string wGood);
        int bad = Labyrinths.ReadOwnSteps("{", fallback, out string wBad);
        int missing = Labyrinths.ReadOwnSteps("{\"endings\":{}}", fallback, out string wMiss);
        Check(good == 2 && wGood.Length == 0 && bad == fallback && wBad.Contains("unreadable") && missing == fallback && wMiss.Length == 0,
            "a broken labyrinth file keeps the own-step default and says why",
            $"good={good} warnGood={wGood.Length} bad={bad} warnBad={wBad} missing={missing}", "json");

        string stop = QuestCampaign.ReadRouteField("{\"ending_act\":{\"stop_after\":\"q_x\"}}", "ending_act", "stop_after", out string sw);
        string place = QuestCampaign.ReadRouteField("{ // note\n \"ending_act\": { \"place\": \"stair_of_seven\", } }", "ending_act", "place", out string pw);
        string broken = QuestCampaign.ReadRouteField("{", "ending_act", "place", out string bw);
        string absent = QuestCampaign.ReadRouteField("{}", "ending_act", "place", out string aw);
        Check(stop == "q_x" && sw.Length == 0 && place == "stair_of_seven" && pw.Length == 0 && broken.Length == 0 && bw.Contains("unreadable") && absent.Length == 0 && aw.Length == 0,
            "a broken route file keeps an empty ending field and says why",
            $"stop={stop} place={place} brokenWarn={bw.Length} absentWarn={aw.Length}", "json");

        var ids = CompanionRules.ReadItemIds("{\"items\":[{\"id\":\"lantern\"},{\"id\":\"bread\"}]}", out string iw);
        var badItems = CompanionRules.ReadItemIds("{", out string ib);
        var half = CompanionRules.ReadItemIds("{\"items\":[{\"id\":\"lantern\"},{\"nope\":1}]}", out string hw);
        Check(ids.Count == 2 && ids.Contains("lantern") && iw.Length == 0 && badItems.Count == 0 && ib.Contains("unreadable") && half.Contains("lantern") && hw.Contains("unreadable"),
            "a broken items file keeps the ids read before it failed and says why",
            $"ids={ids.Count} bad={badItems.Count} half={half.Count} halfWarn={hw.Length}", "json");

        bool saw = false;
        try
        {
            CityData.Reload("res://data/world/no-such-review-folder");
            saw = CityData.Validate().Exists(e => e.Contains("no folder"));
        }
        finally
        {
            CityData.Reload();
        }
        Check(saw && CityData.Errors.Count == 0 && CityData.Districts.Count > 0,
            "city data names a missing folder, then a reload comes back clean",
            $"saw={saw} errors={CityData.Errors.Count} districts={CityData.Districts.Count}", "json");
        // No talk or cutscene line may show a raw {token}: each one is a passed var or has a default.
        var raw = new System.Collections.Generic.List<string>();
        var tok = new System.Text.RegularExpressions.Regex(@"\{([^}]*)\}");
        foreach (var dir in new[] { "res://data/dialogue", "res://data/cutscenes" })
            foreach (var f in Godot.DirAccess.GetFilesAt(dir))
            {
                if (!f.EndsWith(".json")) continue;
                string text = Godot.FileAccess.GetFileAsString(dir + "/" + f);
                foreach (var line in text.Split('\n'))
                {
                    string t = line.Trim();
                    if (!(t.StartsWith("\"line\"") || t.StartsWith("\"text\"") || t.StartsWith("\"who\"") || t.StartsWith("\"caption\""))) continue;
                    foreach (System.Text.RegularExpressions.Match m in tok.Matches(t))
                        if (!Dialogue.Session.Defaults.ContainsKey(m.Groups[1].Value)) raw.Add(f + ":" + m.Value);
                }
            }
        string filled = Dialogue.Session.FillDefaults("Pay {fine}. {nope} Done.");
        Check(raw.Count == 0 && filled == "Pay Twenty marks. Done.",
            "no talk or cutscene line shows a raw {token}; missing vars fall back to a default",
            $"raw={raw.Count} {string.Join(",", raw.GetRange(0, System.Math.Min(5, raw.Count)))} filled='{filled}'", "json");
        return Task.CompletedTask;
    }
}
