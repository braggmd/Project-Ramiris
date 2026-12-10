using System.Linq;
using System.Threading.Tasks;
using Remiris.Core;
using Remiris.Items;
using Remiris.Story;
using Remiris.Systems;
using Remiris.Text;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>Playtest 12/03 fixes on the story and build side: commented text files load, the Dusk Needle's name, chapter
/// ids, the dev key help off by default, the NOTEBOOK page, the COMBAT settings tab and the pause tip. Tag: smith.</summary>
public partial class CoreLoopTest
{
    async Task PlaytestFixTests()
    {
        await Frames(1);
        // the text loader reads files that open with "// [DRAFT - Claude]" lines
        var en = GameText.LoadFolder(GameText.Folder);
        bool text = new[] { "prompts", "signs", "journal", "shops", "achievements", "help" }.All(stem => en.Keys.Any(k => k.StartsWith(stem + ".")));
        // the Jab weapon is the Dusk Needle everywhere
        bool needle = ItemDatabase.Get(ItemDatabase.ShadowNeedle)?.Name == "Dusk Needle";
        // chapter ids: an act number finds its first chapter
        bool chapters = Campaign.ChapterId("2") == "2.1" && Campaign.ChapterId("1.3") == "1.3" && Campaign.ChapterId("") == "1.1";
        // the notebook page reads the found pages, foes and people
        var keep = StoryFlags.All.ToList();
        foreach (var who in new[] { "saiya", "rhen", "kaelin", "lirael" }) StoryFlags.Clear($"companion.{who}.oath");   // an earlier campaign walk may have sworn them
        GrammarNotebook.Fill(GrammarNotebook.Pages.First().Id);
        Codex.Seen("rabbit");
        StoryFlags.Set("people.met.saiya"); StoryFlags.Set("companion.saiya.met");
        var g = FieldBookPage.Grammar(); var f = FieldBookPage.Foes(); var pp = FieldBookPage.People();
        bool book = g.body.Contains(GrammarNotebook.Pages.First().Title) && g.body.Contains("a blank page") && f.body.Contains("Rabbit") && pp.body.Contains("Saiya")
            && !pp.body.Contains("She swore an oath");
        StoryFlags.Load(keep);
        // the combat page: its text loads and the tab sits before DEBUG
        var ct = CombatOptionText.Load();
        bool combat = ct.ContainsKey("timing_window") && ct.ContainsKey("tell_colours") && SettingsMenu.TabNames.Contains("COMBAT") && SettingsMenu.TabNames[^1] == "DEBUG";
        P.PauseUi.Open(); await Frames(2);
        bool tip = LoadingTips.Pick().Length > 0 && P.PauseUi.TipLine != null && P.PauseUi.TipLine.Text.StartsWith("Tip: ");
        P.PauseUi.Close(); await Frames(2);
        Check(text && needle && chapters && book && combat && tip,
            "playtest fixes: commented text files load, the Dusk Needle, --chapter=2 is 2.1, the NOTEBOOK page lists pages, foes and people, the COMBAT settings tab, a pause tip",
            $"text={text} needle={needle} chapters={chapters} book={book} combat={combat} tip={tip}", "smith");
    }
}
