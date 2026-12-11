using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.UI;

/// <summary>v9 (12/03): the pause menu's NOTEBOOK page. Three tabs read what the run has found: the Field Grammar
/// notebook (filled pages show their title and note, the rest a blank line), the Foe Codex (seen foes show the first
/// line, known foes the second) and People (each person's lines up to the furthest stage reached). Hidden entries stay
/// off the list until found. Read-only; it changes no flag.
/// 12/04 (story thread): CODEX lists the codex_help pages whose need holds (powers, wards, the economy, the world's
/// systems), and GUIDE is the optional Help (help.json topics; a topic with a need shows once it holds). Prices in the
/// Guide are tokens filled from prices.json, so balance changes never touch the text.</summary>
public partial class FieldBookPage : Control
{
    public static readonly string[] TabNames = { "FIELD GRAMMAR", "FOES", "PEOPLE", "RECORD", "FEATS", "ROADS", "CODEX", "GUIDE", "MOVES" };
    public event System.Action Back;
    public int TabIndex { get; private set; }
    public string Body => _body?.Text ?? "";
    public string CountText => _count?.Text ?? "";
    RichTextLabel _body;
    Label _count;
    readonly List<Button> _tabs = new();

    public static FieldBookPage Make()
    {
        var p = new FieldBookPage { Visible = false, MouseFilter = MouseFilterEnum.Stop, Name = "FieldBookPage" };
        p.SetAnchorsPreset(LayoutPreset.FullRect);
        return p;
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        AddChild(UiKit.Backdrop(true));
        var panel = UiKit.Panel(new Vector2(1240, 800));
        AddChild(UiKit.Center(panel));
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 12); panel.AddChild(v);
        v.AddChild(UiKit.Text("NOTEBOOK", 40, UiKit.Gold, true, HorizontalAlignment.Center));
        var tabs = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; tabs.AddThemeConstantOverride("separation", 6);
        v.AddChild(tabs);
        for (int i = 0; i < TabNames.Length; i++)
        {
            int k = i; var t = UiKit.Tab(TabNames[i]);
            t.Pressed += () => ShowTab(k);
            tabs.AddChild(t); _tabs.Add(t);
        }
        UiKit.FitTabs(tabs, 1180);   // 12/09: eight tabs no longer run past the panel
        _count = UiKit.Text("", 20, UiKit.GoldDim, false, HorizontalAlignment.Center); v.AddChild(_count);
        _body = new RichTextLabel { BbcodeEnabled = true, CustomMinimumSize = new Vector2(1160, 540), ScrollActive = true, FitContent = false };
        _body.AddThemeFontSizeOverride("normal_font_size", 20);
        _body.AddThemeFontSizeOverride("bold_font_size", 22);
        v.AddChild(_body);
        var foot = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; foot.AddThemeConstantOverride("separation", 24); v.AddChild(foot);
        var hint = UiKit.Text("", 18, UiKit.GoldDim);
        Keys.Bind(hint, () => $"{Keys.Either("Q / E", Keys.Chip(InputActions.PolarityRadial) + " / " + Keys.Chip(InputActions.Stealth))}  page    {Keys.Either("mouse wheel", "right stick")}  scroll    {Keys.Back}  back");
        foot.AddChild(hint);
        var back = UiKit.MenuButton("BACK", new Vector2(240, 60), 22); back.Pressed += Close; foot.AddChild(back);
        _foot = foot;
        // menus overhaul 12/11 (menu audit): the tabs were not focusable, so opening the notebook left the pad on the pause list
        // behind it and Circle did nothing here. Tabs take focus now (left / right walk them), down reaches BACK, L1 / R1 page.
        _tabRow = new MenuNav.TabRow(_tabs, _ => _foot, ShowTab);
    }
    Control _foot;
    MenuNav.TabRow _tabRow;

    public void Open()
    {
        Visible = true; ShowTab(TabIndex);
        if (_tabs.Count > 0) { _tabRow?.Hold(TabIndex); Callable.From(() => _tabRow?.Wire(TabIndex)).CallDeferred(); }
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible || e.IsEcho()) return;
        bool l1 = e is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.LeftShoulder } || e is InputEventKey { Pressed: true, PhysicalKeycode: Key.Q };
        bool r1 = e is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.RightShoulder } || e is InputEventKey { Pressed: true, PhysicalKeycode: Key.E };
        if (l1 || r1)
        {
            ShowTab(TabIndex + (r1 ? 1 : -1));
            if (_tabRow != null && (_tabRow.Focused || GetViewport().GuiGetFocusOwner() == null)) _tabRow.Hold(TabIndex);
            Remiris.Audio.AudioHooks.Play("ui_move");
            GetViewport().SetInputAsHandled();
            return;
        }
        if (PadMap.IsMenuBack(e) || e.IsActionPressed("ui_cancel") || e.IsActionPressed(InputActions.Pause)) { Close(); GetViewport().SetInputAsHandled(); }
    }

    public override void _Process(double delta)
    {
        if (!Visible || _body == null) return;
        float y = 0f;
        foreach (var pad in Input.GetConnectedJoypads()) if (Mathf.Abs(Input.GetJoyAxis(pad, JoyAxis.RightY)) > Mathf.Abs(y)) y = Input.GetJoyAxis(pad, JoyAxis.RightY);
        if (Mathf.Abs(y) > MenuScroll.Deadzone && _body.GetVScrollBar() is { } bar) bar.Value += y * MenuScroll.PixelsPerSecond * (float)delta;
    }
    public void Close() { Visible = false; Back?.Invoke(); }

    public void ShowTab(int i)
    {
        TabIndex = Mathf.PosMod(i, TabNames.Length);
        for (int k = 0; k < _tabs.Count; k++) _tabs[k].Modulate = k == TabIndex ? Colors.White : new Color(1, 1, 1, 0.6f);
        if (_tabRow != null) Callable.From(() => _tabRow.Wire(TabIndex)).CallDeferred();
        var (count, body) = TabIndex switch { 0 => Grammar(), 1 => Foes(), 2 => People(), 3 => Record(), 4 => Feats(), 5 => EndingTracker.Roads(), 6 => CodexPages(), 7 => Guide(), _ => MoveList.Page() };
        if (_count != null) _count.Text = count;
        if (_body != null) { _body.Text = body; _body.ScrollToLine(0); }
    }

    static string Esc(string s) => (s ?? "").Replace("[", "[lb]");

    /// <summary>The Field Grammar tab: pages in the notebook's order, grouped by chapter.</summary>
    public static (string count, string body) Grammar()
    {
        int total = GrammarNotebook.Total;   // loads the pages
        var sb = new System.Text.StringBuilder();
        foreach (var g in GrammarNotebook.Pages.GroupBy(p => p.Chapter))
        {
            if (g.Key.Length > 0) sb.Append("[b][color=#c9a24a]").Append(Esc(char.ToUpperInvariant(g.Key[0]) + g.Key[1..])).Append("[/color][/b]\n");
            foreach (var p in g)
            {
                if (GrammarNotebook.Has(p.Id)) sb.Append("[b]").Append(Esc(p.Title)).Append("[/b]  ").Append(Esc(p.Note)).Append('\n');
                else sb.Append("[color=#777066]— a blank page —[/color]\n");
            }
            sb.Append('\n');
        }
        return ($"{GrammarNotebook.Found} of {total} pages", sb.ToString());
    }

    /// <summary>The Foe Codex tab: listed foes; seen gives the first line, known the second.</summary>
    public static (string count, string body) Foes()
    {
        var rows = CodexText.Foes();
        var sb = new System.Text.StringBuilder();
        int seen = 0;
        foreach (var (group, entries) in rows)
        {
            var shown = entries.Where(e => Codex.Listed(e.id)).ToList();
            if (shown.Count == 0) continue;
            sb.Append("[b][color=#c9a24a]").Append(Esc(group)).Append("[/color][/b]\n");
            foreach (var e in shown)
            {
                bool s = StoryFlags.Has(Codex.SeenPrefix + e.id), k = StoryFlags.Has(Codex.KnownPrefix + e.id);
                if (!s && !k) { sb.Append("[color=#777066]???[/color]\n"); continue; }
                seen++;
                sb.Append("[b]").Append(Esc(e.name)).Append("[/b]  ").Append(Esc(e.seen));
                if (k && e.known.Length > 0) sb.Append("  [i]").Append(Esc(e.known)).Append("[/i]");
                sb.Append('\n');
            }
            sb.Append('\n');
        }
        return ($"{seen} foes recorded", sb.ToString());
    }

    /// <summary>12/04 RECORD tab: how far this life has come (completion by part, then overall) and the fight record.
    /// Counts only: it names no ending, no hidden place and no hidden foe.</summary>
    public static (string count, string body) Record()
    {
        var parts = RunStats.Completion();
        int overall = RunStats.Overall(parts);
        var sb = new System.Text.StringBuilder();
        sb.Append("[b][color=#c9a24a]How far this life has come[/color][/b]\n");
        foreach (var p in parts) sb.Append(Esc(p.Label)).Append(": ").Append(p.Got).Append(" of ").Append(p.Total).Append("  (").Append(p.Percent).Append("%)\n");
        sb.Append("\n[b][color=#c9a24a]The fight record[/color][/b]\n");
        foreach (var (key, label) in RunStats.Rows)
        {
            int n = RunStats.Get(key);
            if (key.StartsWith("hulk.") && RunStats.Get("hulks_down") == 0) continue;
            sb.Append(Esc(label)).Append(": ").Append(n.ToString("N0")).Append('\n');
        }
        return ($"{overall}% complete", sb.ToString());
    }

    /// <summary>12/04 FEATS tab: every achievement, unlocked first. A hidden one shows only "A hidden feat" until it is
    /// earned, so the list spoils nothing (the ROADS tab keeps the endings).</summary>
    public static (string count, string body) Feats()
    {
        var all = Remiris.Platform.StoreAchievements.All;
        bool Has(Remiris.Platform.StoreAchievements.Def d) => Remiris.Platform.PlatformHub.Backend.IsUnlocked(d.Api);
        var sb = new System.Text.StringBuilder();
        int got = 0;
        foreach (var g in all.GroupBy(d => d.Group))
        {
            sb.Append("[b][color=#c9a24a]").Append(Esc(g.Key)).Append("[/color][/b]\n");
            foreach (var d in g.OrderBy(d => Has(d) ? 0 : 1))
            {
                bool on = Has(d);
                if (on) got++;
                var (name, desc) = Remiris.Platform.StoreAchievements.Shown(d, on);
                if (on) sb.Append("[b]").Append(Esc(name)).Append("[/b]  ").Append(Esc(desc)).Append('\n');
                else sb.Append("[color=#777066]").Append(Esc(name)).Append("  ").Append(Esc(desc)).Append("[/color]\n");
            }
            sb.Append('\n');
        }
        return ($"{got} of {all.Count} feats", sb.ToString());
    }

    /// <summary>True when every check in a "need" list holds (none = always).</summary>
    static bool Open(Godot.Collections.Dictionary d)
    {
        if (!d.ContainsKey("need")) return true;
        foreach (var n in d["need"].AsGodotArray()) if (!QuestCheck.Holds(n.AsString())) return false;
        return true;
    }

    /// <summary>The CODEX tab: the system pages (codex_help.json) whose need holds, in file order.</summary>
    public static (string count, string body) CodexPages()
    {
        var d = CodexText.Read(CodexText.HelpCodexPath);
        var sb = new System.Text.StringBuilder();
        int open = 0, total = 0;
        if (d != null && d.ContainsKey("texts"))
            foreach (var t in d["texts"].AsGodotArray().Select(x => x.AsGodotDictionary()))
            {
                total++;
                if (!Open(t)) continue;
                open++;
                sb.Append("[b][color=#c9a24a]").Append(Esc(CodexText.S(t, "title"))).Append("[/color][/b]  [i]").Append(Esc(CodexText.S(t, "teaches"))).Append("[/i]\n")
                  .Append(Esc(CodexText.S(t, "text"))).Append("\n\n");
            }
        return ($"{open} of {total} pages", sb.ToString());
    }

    /// <summary>The GUIDE tab: the optional Help, topic by topic. Tokens such as {rail} come from prices.json.</summary>
    public static (string count, string body) Guide()
    {
        var d = CodexText.Read(CodexText.HelpPath);
        var sb = new System.Text.StringBuilder();
        int shown = 0;
        var tokens = new Dictionary<string, string>();
        if (d != null && d.ContainsKey("tokens"))
            foreach (var kv in d["tokens"].AsGodotDictionary())
            {
                string svc = kv.Value.AsString(); if (svc.StartsWith("services.")) svc = svc[9..];
                tokens["{" + kv.Key.AsString() + "}"] = Remiris.Systems.Purse.Service(svc).ToString();
            }
        string Fill(string s) { foreach (var kv in tokens) s = s.Replace(kv.Key, kv.Value); return s; }
        if (d != null && d.ContainsKey("topics"))
            foreach (var t in d["topics"].AsGodotArray().Select(x => x.AsGodotDictionary()))
            {
                if (!Open(t)) continue;
                shown++;
                sb.Append("[b][color=#c9a24a]").Append(Esc(CodexText.S(t, "title"))).Append("[/color][/b]  [i]").Append(Esc(CodexText.S(t, "summary"))).Append("[/i]\n");
                if (t.ContainsKey("pages"))
                    foreach (var pg in t["pages"].AsGodotArray().Select(x => x.AsGodotDictionary()))
                    {
                        sb.Append("[b]").Append(Esc(CodexText.S(pg, "heading"))).Append("[/b]  ");
                        if (pg.ContainsKey("text")) sb.Append(Esc(Fill(string.Join(" ", pg["text"].AsGodotArray().Select(x => x.AsString())))));
                        sb.Append('\n');
                    }
                sb.Append('\n');
            }
        // 12/09 (RAM-41): the recall list, what the world has already taught (coaching lines shown or spoken in a talk)
        var recalled = Remiris.Systems.Coaching.Recalled();
        if (recalled.Count > 0)
        {
            sb.Append("[b][color=#c9a24a]What you have learned[/color][/b]\n");
            foreach (var r in recalled) sb.Append(Esc(Remiris.Systems.Coaching.RecallText(r))).Append('\n');
        }
        return ($"{shown} topics", sb.ToString());
    }

    /// <summary>The People tab: everyone met, with each stage line reached.</summary>
    public static (string count, string body) People()
    {
        var sb = new System.Text.StringBuilder();
        int met = 0;
        foreach (var (group, entries) in CodexText.People())
        {
            var shown = entries.Where(e => StoryFlags.Has(Codex.MetPrefix + e.id) || e.stages.Any(st => st.gate.Length > 0 && QuestCheck.Holds(st.gate))).ToList();
            if (shown.Count == 0) continue;
            sb.Append("[b][color=#c9a24a]").Append(Esc(group)).Append("[/color][/b]\n");
            foreach (var e in shown)
            {
                met++;
                sb.Append("[b]").Append(Esc(e.name)).Append("[/b]  ");
                var lines = e.stages.Where(st => st.gate.Length == 0 || QuestCheck.Holds(st.gate)).Select(st => st.text).ToList();
                if (lines.Count == 0 && e.stages.Count > 0) lines.Add(e.stages[0].text);
                sb.Append(Esc(string.Join(" ", lines))).Append('\n');
            }
            sb.Append('\n');
        }
        return ($"{met} people met", sb.ToString());
    }
}

/// <summary>The codex files' display text (Systems.Codex keeps only what the flags need).</summary>
public static class CodexText
{
    public sealed record FoeRow(string id, string name, string seen, string known);
    public sealed record Stage(string gate, string text);
    public sealed record PersonRow(string id, string name, List<Stage> stages);

    public const string HelpPath = "res://data/text/help.json", HelpCodexPath = "res://data/text/codex_help.json";

    public static Godot.Collections.Dictionary Read(string path)
    {
        if (!Godot.FileAccess.FileExists(path)) return null;
        string text = string.Join("\n", Godot.FileAccess.GetFileAsString(path).Split('\n').Where(l => !l.TrimStart().StartsWith("//")));
        var v = Json.ParseString(text);
        return v.VariantType == Variant.Type.Dictionary ? v.AsGodotDictionary() : null;
    }

    static List<(string id, string name)> Groups(Godot.Collections.Dictionary d)
    {
        var res = new List<(string, string)>();
        if (d != null && d.ContainsKey("groups"))
            foreach (var g in d["groups"].AsGodotArray()) { var gd = g.AsGodotDictionary(); res.Add((gd["id"].AsString(), gd.ContainsKey("name") ? gd["name"].AsString() : gd["id"].AsString())); }
        return res;
    }

    public static string S(Godot.Collections.Dictionary d, string k) => d.ContainsKey(k) ? d[k].AsString() : "";

    public static List<(string group, List<FoeRow> rows)> Foes()
    {
        var d = Read(Codex.FoePath);
        var res = new List<(string, List<FoeRow>)>();
        if (d == null || !d.ContainsKey("entries")) return res;
        var all = d["entries"].AsGodotArray().Select(x => x.AsGodotDictionary()).ToList();
        foreach (var (gid, gname) in Groups(d))
            res.Add((gname, all.Where(e => S(e, "group") == gid).Select(e => new FoeRow(S(e, "id"), S(e, "name"), S(e, "seen"), S(e, "known"))).ToList()));
        return res;
    }

    public static List<(string group, List<PersonRow> rows)> People()
    {
        var d = Read(Codex.PeoplePath);
        var res = new List<(string, List<PersonRow>)>();
        if (d == null || !d.ContainsKey("entries")) return res;
        var all = d["entries"].AsGodotArray().Select(x => x.AsGodotDictionary()).ToList();
        foreach (var (gid, gname) in Groups(d))
            res.Add((gname, all.Where(e => S(e, "group") == gid).Select(e => new PersonRow(S(e, "id"), S(e, "name"),
                e.ContainsKey("stages") ? e["stages"].AsGodotArray().Select(st => st.AsGodotDictionary()).Select(st => new Stage(S(st, "gate"), S(st, "text"))).ToList() : new List<Stage>())).ToList()));
        return res;
    }
}
