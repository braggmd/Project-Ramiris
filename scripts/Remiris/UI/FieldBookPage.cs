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
/// off the list until found. Read-only; it changes no flag.</summary>
public partial class FieldBookPage : Control
{
    public static readonly string[] TabNames = { "FIELD GRAMMAR", "FOES", "PEOPLE", "RECORD", "FEATS", "ROADS", "MOVES" };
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
        _count = UiKit.Text("", 20, UiKit.GoldDim, false, HorizontalAlignment.Center); v.AddChild(_count);
        _body = new RichTextLabel { BbcodeEnabled = true, CustomMinimumSize = new Vector2(1160, 540), ScrollActive = true, FitContent = false };
        _body.AddThemeFontSizeOverride("normal_font_size", 20);
        _body.AddThemeFontSizeOverride("bold_font_size", 22);
        v.AddChild(_body);
        var back = UiKit.MenuButton("BACK", new Vector2(240, 60), 22); back.Pressed += Close; v.AddChild(back);
    }

    public void Open() { Visible = true; ShowTab(TabIndex); if (_tabs.Count > 0) _tabs[TabIndex].GrabFocus(); }
    public void Close() { Visible = false; Back?.Invoke(); }

    public void ShowTab(int i)
    {
        TabIndex = Mathf.PosMod(i, TabNames.Length);
        for (int k = 0; k < _tabs.Count; k++) _tabs[k].Modulate = k == TabIndex ? Colors.White : new Color(1, 1, 1, 0.6f);
        var (count, body) = TabIndex switch { 0 => Grammar(), 1 => Foes(), 2 => People(), 3 => Record(), 4 => Feats(), 5 => EndingTracker.Roads(), _ => MoveList.Page() };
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
            if (g.Key.Length > 0) sb.Append("[b][color=#c9a24a]").Append(Esc(g.Key)).Append("[/color][/b]\n");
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

    static Godot.Collections.Dictionary Read(string path)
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

    static string S(Godot.Collections.Dictionary d, string k) => d.ContainsKey(k) ? d[k].AsString() : "";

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
