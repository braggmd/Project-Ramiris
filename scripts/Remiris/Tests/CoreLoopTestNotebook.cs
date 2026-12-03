using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Platform;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Story thread 4e41680: the Field Grammar notebook, loading tips and the spoiler fixes. Tag: smith.</summary>
public partial class CoreLoopTest
{
    void NotebookTests()
    {
        var keep = StoryFlags.All.ToList();
        var errs = new List<string>();
        GrammarNotebook.Load(errs);
        StoryFlags.ClearPrefix(GrammarNotebook.Prefix);
        bool pages = GrammarNotebook.Total == 39;
        string freeze = GrammarNotebook.PageFor(new ElementEvent(ElementEventKind.Freeze, Vector3.Zero));
        string douse = GrammarNotebook.PageFor(new ElementEvent(ElementEventKind.Douse, Vector3.Zero));
        bool filled = GrammarNotebook.Fill("water_hoarfrost") && !GrammarNotebook.Fill("water_hoarfrost") && !GrammarNotebook.Fill("no_such_page")
            && GrammarNotebook.Found == 1;
        var carry = Rebirth.Gather("the_watch");
        bool carried = carry.Grammar.Contains("water_hoarfrost");
        // loading tips: act 1 shows no late-game tip, never the same twice in a row
        LoadingTips.Load();
        WorldState.Set("act", 1);
        var rng = new System.Random(3);
        var seen = new List<string>();
        for (int i = 0; i < 40; i++) seen.Add(LoadingTips.Pick(rng));
        bool gated = LoadingTips.All.Count > 0 && seen.All(t => LoadingTips.All.First(x => x.Text == t).Act <= 1);
        bool norepeat = Enumerable.Range(1, seen.Count - 1).All(i => seen[i] != seen[i - 1]);
        // spoilers: hidden achievements read Hidden until earned; item names come from the story text
        var hid = StoreAchievements.All.FirstOrDefault(d => d.Hidden);
        bool hidden = hid != null && StoreAchievements.Shown(hid, false).name == "Hidden" && StoreAchievements.Shown(hid, true).name == hid.Name;
        ItemText.Reload(); Remiris.Systems.Items.Load();
        bool names = Remiris.Systems.Items.Get("shadow_needle")?.Name == "Dusk Needle" && Remiris.Systems.Items.Get("menders_poultice")?.Name == "Relief Poultice";
        StoryFlags.Load(keep);
        Check(errs.Count == 0 && pages && freeze == "water_hoarfrost" && douse == "burning_aqua" && filled && carried && gated && norepeat && hidden && names,
            "notebook and spoilers: 39 Field Grammar pages fill once from world reactions and carry into the next life; loading tips follow the act and never repeat back to back; hidden achievements read Hidden; items take the story's names (Dusk Needle, Relief Poultice)",
            $"errs={string.Join(";", errs)} pages={GrammarNotebook.Total} freeze={freeze} douse={douse} filled={filled} carried={carried} gated={gated} norepeat={norepeat} hidden={hidden} names={names} ({Remiris.Systems.Items.Get("shadow_needle")?.Name})", "smith");
    }
}
