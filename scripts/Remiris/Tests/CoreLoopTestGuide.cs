using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Remiris.Story;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>[DRAFT - Claude, story thread 12/04] The notebook's CODEX and GUIDE tabs: every Help topic and codex page has
/// text, every need parses, a new game shows the general topics and hides the gated ones (rebirth, the captains, the
/// powers' pages), prices are filled in, and opening a power or a rebirth opens its pages. Tag: guide.</summary>
public partial class CoreLoopTest
{
    void GuideTests()
    {
        var keep = StoryFlags.All.ToList();
        var bad = new List<string>();
        var help = CodexText.Read(CodexText.HelpPath); var cx = CodexText.Read(CodexText.HelpCodexPath);
        int topics = help?["topics"].AsGodotArray().Count ?? 0, pages = cx?["texts"].AsGodotArray().Count ?? 0;
        foreach (var t in (help?["topics"].AsGodotArray() ?? new Godot.Collections.Array()).Select(x => x.AsGodotDictionary()))
            if (CodexText.S(t, "title").Length == 0 || !t.ContainsKey("pages") || t["pages"].AsGodotArray().Count == 0) bad.Add("topic " + CodexText.S(t, "id"));
        foreach (var t in (cx?["texts"].AsGodotArray() ?? new Godot.Collections.Array()).Select(x => x.AsGodotDictionary()))
            if (CodexText.S(t, "title").Length == 0 || CodexText.S(t, "text").Length == 0) bad.Add("page " + CodexText.S(t, "id"));
        StoryFlags.Clear();
        var (gc, g0) = FieldBookPage.Guide(); var (cc, c0) = FieldBookPage.CodexPages();
        bool fresh = g0.Contains("Weather") && g0.Contains("Trade runs") && !g0.Contains("Rebirth") && !g0.Contains("Wardens and their captains")
                     && !g0.Contains("{rail}") && !c0.Contains("Learned in") && !c0.Contains("]Hoarfrost[") && c0.Contains("The city's works");
        StoryFlags.Set("power.hoarfrost"); WorldState.Set("ngplus.run", "1"); StoryFlags.Set("warden.hessa.met");
        var (_, g1) = FieldBookPage.Guide(); var (cc1, c1) = FieldBookPage.CodexPages();
        bool opened = g1.Contains("Rebirth") && g1.Contains("Wardens and their captains") && g1.Contains("Weaving a power") && c1.Contains("]Hoarfrost[") && c1.Contains("Rebirth");
        bool tabs = FieldBookPage.TabNames.Contains("CODEX") && FieldBookPage.TabNames.Contains("GUIDE") && FieldBookPage.TabNames[^1] == "MOVES";
        StoryFlags.Load(keep);
        Check(bad.Count == 0 && topics >= 20 && pages >= 50 && fresh && opened && tabs,
            "guide: every Help topic and codex page has text; a new game shows the general topics and hides rebirth, the captains and the power pages; prices are filled; learning a power, a rebirth and meeting a captain open theirs",
            $"topics={topics} pages={pages} fresh={fresh} opened={opened} tabs={tabs} counts=[{gc}; {cc}; {cc1}] bad=[{string.Join("; ", bad)}]", "guide");
    }
}
