using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using Remiris.Combat;
using Remiris.Items;
using Remiris.Shared;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>v9 UI art pass (DRAFT, art thread 12/04): the Workshop skin for menus, the ledger pages, the HUD bars, the power
/// wheel, the posture bar, the tell art, and an icon for every item, skill, weave, power and co-op Signal. Tag: uiart.</summary>
public partial class CoreLoopTest
{
    async Task UiArtTests()
    {
        const string tag = "uiart";
        ReleaseAll();
        // 1. every Framer menu texture and the wheel's layers have a Workshop twin of the same size; off, Framer's art comes back
        var framer = new[] { "ui_button_normal_464x96", "ui_button_hover_464x96", "ui_button_disabled_464x96", "ui_panel_1400x820", "ui_tab_active_230x60", "ui_tab_inactive_230x60",
            "ui_toggle_on_120x52", "ui_toggle_off_120x52", "ui_slider_track_520x36", "ui_slider_fill_layer_520x36", "ui_slider_knob_44", "ui_selector_arrows_360x52",
            "ui_toast_checkpoint_reached_560x96", "ui_toast_saving_560x96", "ui_toast_saving_layer_spinner_72",
            "ui_saveslot_frame_normal_1160x200", "ui_saveslot_frame_selected_1160x200", "ui_saveslot_frame_empty_1160x200", "ui_saveslot_frame_checkpoint_1160x200" }
            .Select(n => "res://textures/ui/" + n + ".png")
            .Concat(new[] { PolarityPicker.BaseTex, PolarityPicker.RimTex, PolarityPicker.WedgeTex })
            .Concat(new[] { Polarity.Thermal, Polarity.Kinetic, Polarity.Electrostatic, Polarity.Aqua, Polarity.Resonant, Polarity.Gravitational, Polarity.Luminous }.Select(PolarityPicker.IconPath));
        var bad = new List<string>();
        UiKit.Workshop = true;
        foreach (var f in framer)
        {
            var skin = UiKit.Skin(f);
            var a = GD.Load<Texture2D>(f); var b = ResourceLoader.Exists(skin) ? GD.Load<Texture2D>(skin) : null;
            if (!skin.StartsWith(UiKit.WorkshopDir) || b == null || a == null || a.GetSize() != b.GetSize()) bad.Add($"{f.GetFile()} {a?.GetSize()} vs {b?.GetSize()}");
        }
        UiKit.Workshop = false;
        bool off = UiKit.Skin(framer.First()) == framer.First() && UiKit.Ledger() is StyleBoxFlat;
        UiKit.Workshop = true;
        bool ledger = UiKit.Ledger() is StyleBoxTexture && UiKit.LedgerInk(16, "#3A2A1A").GetThemeColor("font_color") == new Color("#3A2A1A");
        Check(bad.Count == 0 && off && ledger, "uiart every menu texture and the power wheel has a Workshop twin of the same size, the ledger pages share one paper, and turning the skin off brings Framer's art back",
            $"twins={framer.Count() - bad.Count}/{framer.Count()} off={off} ledger={ledger} {string.Join(", ", bad.Take(4))}", tag);

        // 2. an icon for every item, skill (all trees), weave art, power and Signal
        var miss = new List<string>();
        foreach (var id in Remiris.Systems.Items.Defs.Keys) if (UiKit.Icon("item:" + id) == null) miss.Add("item:" + id);
        foreach (var id in ItemDatabase.All.Keys) if (UiKit.Icon(id) == null) miss.Add("old:" + id);   // the older inventory's ids
        using (var sk = JsonDocument.Parse(FileAccess.GetFileAsString("res://data/text/skills.json")))
            foreach (var s in sk.RootElement.GetProperty("skills").EnumerateObject()) if (UiKit.Icon("skill:" + s.Name) == null) miss.Add("skill:" + s.Name);
        foreach (var w in WeaveArts.Table.Values) if (UiKit.Icon("weave:" + w.Name.ToLowerInvariant().Replace(' ', '_')) == null) miss.Add("weave:" + w.Name);
        foreach (var p in new[] { "pyre", "hoarfrost", "volt", "aqua", "thrum", "draw", "dawnlight" }) if (UiKit.Icon("power:" + p) == null) miss.Add("power:" + p);
        int signals = 0;
        using (var cw = JsonDocument.Parse(FileAccess.GetFileAsString("res://data/text/coop_wheel.json")))
            foreach (var sec in new[] { "calls", "replies", "emotes", "paired" })
                foreach (var x in cw.RootElement.GetProperty(sec).EnumerateArray()) { signals++; if (UiKit.Icon("signal:" + x.GetProperty("id").GetString()) == null) miss.Add("signal:" + x.GetProperty("id").GetString()); }
        var one = UiKit.Icon("herbal_salve") as AtlasTexture;   // a bare item id works too
        bool cell = one != null && one.Region.Size == new Vector2(128, 128) && UiKit.Icon("item:no_such_thing") == null;
        Check(miss.Count == 0 && signals >= 20 && cell, "uiart every item, skill, weave art, power and co-op Signal has a Workshop icon (128 px cells), and a bare item id finds its icon",
            $"icons={UiKit.IconCount} items={Remiris.Systems.Items.Defs.Count}+{ItemDatabase.All.Count} signals={signals} cell={cell} miss={miss.Count} {string.Join(", ", miss.Take(5))}", tag);

        // 3. the HUD bars wear the brass rim (fill colours stay the HUD's), and the posture and tell art loads
        var bar = new ProgressBar { CustomMinimumSize = new Vector2(200, 16) };
        bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = Colors.Red });
        bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = Colors.Gray });
        AddChild(bar);
        UiKit.DressBar(bar); UiKit.DressBar(bar);
        bool rim = bar.GetChildren().Count(c => c.Name == "WorkshopRim") == 1 && ((StyleBoxFlat)bar.GetThemeStylebox("fill")).BgColor == Colors.Red;
        bar.QueueFree();
        bool world = UiKit.PostureBack != null && UiKit.PostureFill != null && UiKit.TellRing(false) != null && UiKit.TellRing(true) != null && UiKit.TellMark(true) != null && UiKit.TellMark(false) != null;
        Check(rim && world, "uiart the HUD bars wear a brass rim once (their fill colours stay the HUD's own), and the posture plate and the amber and crimson tell art load",
            $"rim={rim} world={world}", tag);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }
}
