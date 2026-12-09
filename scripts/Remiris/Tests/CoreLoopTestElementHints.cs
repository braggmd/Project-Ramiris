using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 world chemistry (OPTION, 12/04): first-time hints for the world rules and their Field Grammar pages
/// (Powers/Elements/ElementHints.cs, data/text/element_hints.json). Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task ElementHintTests()
    {
        var pages = new[] { "wet_dries", "salt_volt", "smoke_hides", "water_volt", "mud_pyre" };
        bool hadPage(string p) => GrammarNotebook.Has(p);
        var keepPages = pages.Where(hadPage).ToList();
        StoryFlags.ClearPrefix(ElementHints.Prefix);
        foreach (var p in pages) StoryFlags.Clear(GrammarNotebook.Prefix + p);
        ElementHints.Load();
        ElementWorld.Reset(); ElementSmoke.Reset(); ElementSea.Reset();
        var o = new Vector3(7000f, 0f, 7000f);
        ElementHints.SeatsOverride = new List<Vector3> { o };
        ElementHints.Enabled = true;
        try
        {
            _ = GrammarNotebook.Total;
            bool data = ElementHints.All.Count >= 12 && ElementHints.All.Values.All(h => h.Text.Length > 0 && !h.Text.Contains("press", System.StringComparison.OrdinalIgnoreCase))
                && ElementHints.All.Values.Where(h => h.Page.Length > 0).All(h => GrammarNotebook.Pages.Any(p => p.Id == h.Page));

            // wet grass only dries under a quick Pyre: the hint once, its page filled, never twice
            var g = o + new Vector3(4f, 0.02f, 0f);
            ElementWorld.Paint(g, new Vector2(4f, 4f), Surface.Grass, true);
            ElementWorld.ApplyStimulusAt(g, Stimulus.Wet, 1.5f, 2f, P);
            int s0 = ElementHints.Shown;
            ElementWorld.ApplyElementAt(g, Polarity.Thermal, 0.6f, 1f, P);
            bool wet = ElementHints.LastId == "wet_dries_first" && ElementHints.Shown == s0 + 1 && GrammarNotebook.Has("wet_dries");
            ElementWorld.ApplyStimulusAt(g, Stimulus.Wet, 1.5f, 2f, P);
            ElementWorld.ApplyElementAt(g, Polarity.Thermal, 0.6f, 1f, P);
            bool once = ElementHints.Shown == s0 + 1;

            // Pyre on mud
            var m = o + new Vector3(-6f, 0.02f, 0f);
            ElementWorld.Paint(m, new Vector2(4f, 4f), Surface.Mud, true);
            ElementWorld.ApplyElementAt(m, Polarity.Thermal, 1f, 1f, P);
            bool mud = ElementHints.Seen("mud_stops_fire");

            // salt water swallows a spark
            var sea = new Rect2(o.X - 10f, o.Z + 10f, 20f, 10f);
            ElementWorld.Grid.PaintRegion(sea, 0.02f, Surface.Water);
            ElementSea.AddCoast(new ElementSea.Coast(sea, new Rect2(), new Rect2(), new Rect2(), 0.02f));
            ElementWorld.ApplyElementAt(o + new Vector3(0f, 0.05f, 15f), Polarity.Electrostatic, 1f, 0.6f, P);
            bool salt = ElementHints.Seen("salt_volt") && GrammarNotebook.Has("salt_volt");

            // a pool near the seat lights up: water carries the shock
            var pool = o + new Vector3(0f, 0.02f, -5f);
            ElementWorld.Paint(pool, new Vector2(3f, 3f), Surface.Water, true);
            ElementWorld.ApplyStimulusAt(pool, Stimulus.Shock, 1f, 0.6f, null);
            bool water = ElementHints.Seen("water_carries");

            // standing in thick smoke
            var hints = (ElementHints)GetTree().Root.FindChild("ElementHints", true, false) ?? new ElementHints();
            ElementSmoke.Puff(o + Vector3.Up * 1.2f, 4f, indoor: false);
            hints.Step(0.6f);
            bool smoke = ElementHints.Seen("smoke_hides") && GrammarNotebook.Has("smoke_hides");

            // off: nothing shows
            ElementHints.Enabled = false;
            StoryFlags.Clear(ElementHints.Prefix + "salt_volt");
            bool off = !ElementHints.Show("salt_volt");
            Check(data && wet && once && mud && salt && water && smoke && off,
                "element hints: each world rule is taught once, the first time a player meets it (wet grass only dries under a quick Pyre, Pyre dies on mud, salt water swallows a spark, a pool carries a shock, smoke hides you), with its Field Grammar page; the 12 hints never name a key, and nothing shows when hints are off",
                $"data={data} wet={wet} once={once} mud={mud} salt={salt} water={water} smoke={smoke} off={off} last={ElementHints.LastId}", "chem");
        }
        finally
        {
            ElementHints.Enabled = false; ElementHints.SeatsOverride = null;
            StoryFlags.ClearPrefix(ElementHints.Prefix);
            foreach (var p in pages) if (!keepPages.Contains(p)) StoryFlags.Clear(GrammarNotebook.Prefix + p);
            ElementWorld.Reset(); ElementSmoke.Reset(); ElementSea.Reset();
            await Frames(1);
        }
    }
}
