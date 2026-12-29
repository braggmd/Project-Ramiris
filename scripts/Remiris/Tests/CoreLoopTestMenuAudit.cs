using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>Menus pass 2 (12/11): every page a player can reach is walked with the pad alone. A page passes when it opens
/// with focus inside it, the D-pad never drops focus or leaves the page, it reaches every button it shows, and Circle
/// closes it. Also: the HUD layout editor, and text size reaching subtitles and story cards. Tag: menus (also runs with hud).</summary>
public partial class CoreLoopTest
{
    static bool Inside(Node page, Control c) => c != null && GodotObject.IsInstanceValid(c) && c.IsVisibleInTree() && (page == c || page.IsAncestorOf(c));

    static List<Control> Focusables(Node page)
    {
        var all = new List<Control>();
        void Walk(Node n)
        {
            foreach (var ch in n.GetChildren())
            {
                if (ch is CanvasItem ci && !ci.Visible) continue;
                if (ch is Control c && c.FocusMode == Control.FocusModeEnum.All && c.IsVisibleInTree() && !(c is BaseButton bb && bb.Disabled)) all.Add(c);
                Walk(ch);
            }
        }
        Walk(page);
        return all;
    }

    /// <summary>Opens a page, walks it with the D-pad, closes it with Circle. Returns a one-line report and pass.</summary>
    async Task<(bool ok, string report)> AuditPage(string name, Node page, System.Action open, System.Func<bool> isOpen, bool sides = true, Node skip = null)
    {
        var vp = GetViewport();
        open();
        for (int i = 0; i < 4; i++) await Frames(1);
        if (!isOpen()) return (false, $"{name}: did not open");
        var start = vp.GuiGetFocusOwner();
        bool focusAtOpen = Inside(page, start);
        var want = Focusables(page);
        var seen = new HashSet<Control>();
        if (focusAtOpen) seen.Add(start);
        bool lost = false;
        string lostAt = "";
        async Task Step(JoyButton b)
        {
            await JoyButton(b, true); await JoyButton(b, false);
            var f = vp.GuiGetFocusOwner();
            if (!isOpen()) return;
            if (!Inside(page, f)) { if (!lost) lostAt = $"{b}->{(f == null ? "none" : f.Name)}"; lost = true; }
            else seen.Add(f);
        }
        // every highlight the pad can reach: from each reached control, try all four directions
        var queue = new Queue<Control>(seen);
        int budget = 160;
        while (queue.Count > 0 && budget-- > 0 && isOpen())
        {
            var c = queue.Dequeue();
            var dirs = sides || c is Button ? new[] { Godot.JoyButton.DpadDown, Godot.JoyButton.DpadRight, Godot.JoyButton.DpadUp, Godot.JoyButton.DpadLeft }
                             : new[] { Godot.JoyButton.DpadDown, Godot.JoyButton.DpadUp };   // settings: left / right would change a toggle, choice or slider (plain buttons are walked both ways)
            foreach (var d in dirs)
            {
                if (!isOpen() || !GodotObject.IsInstanceValid(c) || !c.IsVisibleInTree()) break;
                c.GrabFocus(); await Frames(1);
                int before = seen.Count;
                await Step(d);
                var f = vp.GuiGetFocusOwner();
                if (seen.Count > before && f != null) queue.Enqueue(f);
            }
        }
        foreach (var c in Focusables(page)) if (!want.Contains(c)) want.Add(c);
        var missed = want.Where(c => GodotObject.IsInstanceValid(c) && c.IsVisibleInTree() && !seen.Contains(c) && !(skip != null && skip.IsAncestorOf(c))).Select(c => c is Button bt && bt.Text.Length > 0 ? bt.Text.Replace("\n", " ") : c.Name.ToString()).Take(4).ToList();
        bool stillOpen = isOpen();
        await JoyButton(Godot.JoyButton.B, true); await JoyButton(Godot.JoyButton.B, false);
        for (int i = 0; i < 3; i++) await Frames(1);
        bool closed = !isOpen();
        bool ok = focusAtOpen && !lost && missed.Count == 0 && stillOpen && closed;
        return (ok, $"{name}: focus={focusAtOpen} lost={(lost ? lostAt : "no")} reached={seen.Count}/{want.Count}{(missed.Count > 0 ? " missed " + string.Join("|", missed) : "")} open={stillOpen} circle={closed}");
    }

    async Task MenuAuditTests()
    {
        InputDevice.Force = InputDevice.Kind.PlayStation;
        var pause = P.PauseUi;
        var reports = new List<(bool ok, string r)>();
        bool InPause(Control page) => GodotObject.IsInstanceValid(page) && page.Visible;
        if (pause != null)
        {
            pause.Open(); await Frames(2);
            reports.Add(await AuditPage("SKILLS", pause.SkillsUi, () => pause.SkillsUi.Open(), () => InPause(pause.SkillsUi)));
            if (!pause.IsOpen) { pause.Open(); await Frames(2); }
            reports.Add(await AuditPage("NOTEBOOK", pause.NotebookUi, () => pause.NotebookUi.Open(), () => InPause(pause.NotebookUi)));
            if (!pause.IsOpen) { pause.Open(); await Frames(2); }
            reports.Add(await AuditPage("MAP", pause.MapUi, () => pause.MapUi.Open(), () => InPause(pause.MapUi)));
            if (!pause.IsOpen) { pause.Open(); await Frames(2); }
            pause.SkillsUi.Open(); await Frames(2);
            pause.SkillsUi.OpenTree(); await Frames(1); pause.SkillsUi.TreeUi.Close(); await Frames(1);
            reports.Add(await AuditPage("SKILL TREE", pause.SkillsUi.TreeUi, () => pause.SkillsUi.OpenTree(), () => InPause(pause.SkillsUi.TreeUi)));
            pause.SkillsUi.OpenFoci(); await Frames(1); pause.SkillsUi.FociUi.Close(); await Frames(1);
            reports.Add(await AuditPage("FOCI", pause.SkillsUi.FociUi, () => pause.SkillsUi.OpenFoci(), () => InPause(pause.SkillsUi.FociUi)));
            pause.SkillsUi.OpenCollector(); await Frames(1); pause.SkillsUi.CollectorUi.Close(); await Frames(1);
            reports.Add(await AuditPage("COLLECTOR", pause.SkillsUi.CollectorUi, () => pause.SkillsUi.OpenCollector(), () => InPause(pause.SkillsUi.CollectorUi)));
            if (pause.SkillsUi.Visible) pause.SkillsUi.Close();
            if (!pause.IsOpen) { pause.Open(); await Frames(2); }
            reports.Add(await AuditPage("SAVE SLOTS", pause.Slots, () => pause.Slots.Open(SaveSlotsScreen.Mode.Save), () => InPause(pause.Slots)));
            if (pause.IsOpen) pause.Close();
            await Frames(2);
            reports.Add(await AuditPage("PACK", pause.PackUi, () => pause.PackUi.Open(P), () => pause.PackUi.IsOpen));
            reports.Add(await AuditPage("WORK BOARD", pause.BoardUi, () => pause.BoardUi.Open(P), () => pause.BoardUi.IsOpen));
            reports.Add(await AuditPage("TRADE", pause.MerchantUi, () => pause.MerchantUi.Open(P), () => pause.MerchantUi.IsOpen));
            reports.Add(await AuditPage("CITY WORKS", pause.WorksUi, () => pause.WorksUi.Open(P), () => pause.WorksUi.IsOpen));
            reports.Add(await AuditPage("REBUILT BLOCK", pause.BlockUi, () => pause.BlockUi.Open(P, "tallow_lane", "n1"), () => pause.BlockUi.IsOpen));
            reports.Add(await AuditPage("PAUSE", pause, () => pause.Open(), () => pause.IsOpen));
        }
        var smith = new SmithPage { Name = "AuditSmith" }; AddChild(smith); await Frames(1);
        reports.Add(await AuditPage("SMITH", smith, () => smith.Open(P), () => smith.IsOpen));
        smith.QueueFree();
        var trader = new TraderPage { Name = "AuditTrader" }; AddChild(trader); await Frames(1);
        reports.Add(await AuditPage("TRADER", trader, () => trader.Open(P), () => trader.IsOpen));
        trader.QueueFree();
        var sm = P.SettingsUi;
        if (sm != null)
        {
            for (int t = 0; t < SettingsMenu.TabNames.Length; t++)
            {
                int tab = t;
                reports.Add(await AuditPage("SETTINGS " + SettingsMenu.TabNames[t], sm, () => { sm.Open(); sm.ShowTab(tab); }, () => sm.IsOpen, sides: false, skip: sm.TabBar));   // the other tabs: left / right on the tab row (TabRow checks)
                if (sm.IsOpen) sm.Close();
            }
        }
        if (GetTree().Paused) GetTree().Paused = false;
        foreach (var (ok, r) in reports) GD.Print("[menu audit] " + (ok ? "ok   " : "DEAD ") + r);
        var bad = reports.Where(x => !x.ok).Select(x => x.r).ToList();
        Check(reports.Count >= 10 && bad.Count == 0,
            "Menus pass 2: every page opens with the highlight inside it, the D-pad never drops it or leaves the page, reaches every button, and Circle closes it (skills, tree, foci, collector, notebook, map, save slots, pack, work board, trade, city works, pause, smith, trader)",
            bad.Count == 0 ? $"{reports.Count} pages" : string.Join("  //  ", bad), "menus");
        InputDevice.Force = null;
        await HudLayoutTests();
        await TextSizeTests();
    }

    /// <summary>Settings > INTERFACE > MOVE HUD PIECES: pad moves a piece, the HUD follows, it saves, Square puts it back.</summary>
    async Task HudLayoutTests()
    {
        InputDevice.Force = InputDevice.Kind.PlayStation;
        AccessOptions.ResetHud(false);
        var win0 = GetTree().Root.Size;
        GetTree().Root.Size = new Vector2I(1600, 900);   // headless windows are 64 px: give the pieces room to move
        await Frames(3);
        var sm = P.SettingsUi;
        var pause = P.PauseUi;
        pause.Open(); sm.Open(); sm.ShowTab(System.Array.IndexOf(SettingsMenu.TabNames, "INTERFACE")); await Frames(3);
        var vitals = HudHolder.Find("vitals");
        var piece = vitals?.Piece;
        var at0 = piece?.GetGlobalRect().Position ?? Vector2.Zero;
        var btn = sm.Widgets.TryGetValue("hud_move", out var w) ? w as Button : null;
        btn?.GrabFocus(); await Frames(1);
        await JoyButton(Godot.JoyButton.A, true); await JoyButton(Godot.JoyButton.A, false);
        await Frames(2);
        var ed = HudLayoutEditor.Current;
        bool opened = HudLayoutEditor.Active && ed != null && ed.SelectedId == "vitals";
        bool aside = opened && !sm.Visible && !pause.Visible;
        bool shown = piece != null && piece.IsVisibleInTree() && piece.Modulate.A > 0.99f;
        MenuNav.ForcedDir = new Vector2I(1, 0);
        for (int i = 0; i < 40; i++) await Frames(1);
        MenuNav.ForcedDir = new Vector2I(0, 1);
        for (int i = 0; i < 20; i++) await Frames(1);
        MenuNav.ForcedDir = null; await Frames(2);
        var off = AccessOptions.HudOffset("vitals");
        var at1 = piece?.GetGlobalRect().Position ?? Vector2.Zero;
        bool moved = off.X > 0.01f && off.Y > 0.005f && at1.X > at0.X + 20f && at1.Y > at0.Y + 5f;
        await JoyButton(Godot.JoyButton.RightShoulder, true); await JoyButton(Godot.JoyButton.RightShoulder, false);
        bool picked = ed != null && GodotObject.IsInstanceValid(ed) && ed.SelectedId == "hands";
        // a piece cannot leave the screen
        MenuNav.ForcedDir = new Vector2I(1, 0);
        for (int i = 0; i < 90; i++) await Frames(1);
        MenuNav.ForcedDir = null; await Frames(2);
        var hr = HudHolder.Find("hands")?.Piece?.GetGlobalRect() ?? new Rect2();
        bool onScreen = hr.End.X <= GetViewport().GetVisibleRect().Size.X + 1f;
        await JoyButton(Godot.JoyButton.X, true); await JoyButton(Godot.JoyButton.X, false);
        bool handsBack = AccessOptions.HudOffset("hands") == Vector2.Zero;
        // saved with the settings and read back
        var cfg = new ConfigFile(); AccessOptions.Write(cfg);
        AccessOptions.SetHudOffset("vitals", Vector2.Zero); AccessOptions.Read(cfg);
        bool saved = AccessOptions.HudOffset("vitals").DistanceTo(off) < 0.0001f;
        await JoyButton(Godot.JoyButton.B, true); await JoyButton(Godot.JoyButton.B, false);
        await Frames(3);
        bool closed = !HudLayoutEditor.Active && sm.Visible && pause.Visible && sm.IsOpen && GetViewport().GuiGetFocusOwner() == btn;
        Check(opened && aside && shown && moved && picked && onScreen && handsBack && saved && closed,
            "Menus pass 2: MOVE HUD PIECES (Settings > INTERFACE). The pages step aside, the D-pad moves the bars and the HUD follows, R1 picks the hand marks, a piece stays on screen, Square puts it back, the layout saves, and Circle returns to the button",
            $"open={opened} aside={aside} shown={shown} off={off} moved {at0}->{at1} pick={picked} onScreen={onScreen} back={handsBack} saved={saved} closed={closed}", "menus");
        // RESET HUD puts every piece back
        AccessOptions.ResetHud();
        await Frames(2);
        var at2 = piece?.GetGlobalRect().Position ?? Vector2.Zero;
        Check(!AccessOptions.HudMoved && at2.DistanceTo(at0) < 1.5f, "Menus pass 2: RESET HUD puts moved pieces back where they were built", $"at {at2} built {at0}", "menus");
        sm.Close(); pause.Close(); await Frames(2);
        GetTree().Root.Size = win0; await Frames(2);
        InputDevice.Force = null;
    }

    /// <summary>Text size reaches subtitles and story cards (and the HUD) along with every menu.</summary>
    async Task TextSizeTests()
    {
        var ui = new Remiris.Story.StoryUi { Name = "TextSizeStory" };
        AddChild(ui); await Frames(2);
        ui.Open("Holm", "Up. The bells are ringing.", new[] { "Go" });
        ui.Subtitle("Holm: \"Up.\"");
        int keep = AccessOptions.TextSize;
        AccessOptions.TextSize = 0; await Frames(3);
        // text size is the root window's content scale: everything drawn in the root viewport grows by it
        var root = GetTree().Root;
        var hud = HudHolder.Find("vitals")?.Piece;
        bool sameCanvas = ui.BodyLabel.GetViewport() == root && ui.SubtitleLabel.GetViewport() == root && hud?.GetViewport() == root;
        float card0 = root.ContentScaleFactor, sub0 = root.Size.X / root.GetVisibleRect().Size.X, hud0 = card0;
        AccessOptions.TextSize = 2; await Frames(3);
        float card2 = root.ContentScaleFactor, sub2 = root.Size.X / root.GetVisibleRect().Size.X, hud2 = card2;
        AccessOptions.TextSize = keep; await Frames(3);
        ui.Close(); ui.QueueFree(); await Frames(1);
        float k = AccessOptions.TextScale[2];
        Check(sameCanvas && Mathf.Abs(card2 / card0 - k) < 0.02f && Mathf.Abs(sub2 / sub0 - k) < 0.02f,
            "Menus pass 2: Settings > INTERFACE > Text size also grows story cards, subtitles and the HUD (Largest = x1.5), on top of subtitle size",
            $"same canvas={sameCanvas} scale {card0:0.00}->{card2:0.00} drawn {sub0:0.00}->{sub2:0.00}", "menus");
    }
}
