using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Systems;

namespace Remiris.UI;

/// <summary>Oriid's skill tree, the fruit screen (plan job 8, 12/09): the soul at the top as Soul Level and fruit to spend,
/// three branches below (Physical, Magical, Intelligence), each line with its perks in the order they open. A perk is
/// gold when taken, ink when it can be taken now, muted while its line is still growing. Opened from the Skills page.</summary>
public partial class FruitTreePage : Control
{
    public event System.Action Back;
    public Label SoulLabel, Say, Detail, Pairs;
    public readonly Dictionary<string, Button> PerkButtons = new();
    readonly Dictionary<string, Label> _lineLabels = new();
    public string Selected { get; private set; } = "";

    public static FruitTreePage Make()
    {
        var p = new FruitTreePage { Visible = false, MouseFilter = MouseFilterEnum.Stop, Name = "FruitTreePage" };
        p.SetAnchorsPreset(LayoutPreset.FullRect);
        return p;
    }

    public override void _Ready()
    {
        MenuNav.Trap(this);   // menus pass 2 (12/11): the D-pad cannot walk off onto the SKILLS page underneath
        ProcessMode = ProcessModeEnum.Always;
        var shade = new ColorRect { Color = new Color(0.03f, 0.03f, 0.04f, 0.96f), MouseFilter = MouseFilterEnum.Ignore };   // the Skills page stays hidden behind
        shade.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(shade);
        AddChild(UiKit.Backdrop(true));
        var panel = UiKit.Panel(new Vector2(1500, 840));
        AddChild(UiKit.Center(panel));
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 10); panel.AddChild(v);
        var head = new HBoxContainer(); head.AddThemeConstantOverride("separation", 28); v.AddChild(head);
        head.AddChild(UiKit.Text("THE TREE", 40, UiKit.Gold, true));
        SoulLabel = UiKit.Text("", 26, UiKit.Ink, true); head.AddChild(SoulLabel);
        v.AddChild(UiKit.Text("The soul is the root. Each Soul Level grows one fruit; spend it on a perk whose branch has grown far enough. Many perks ask a price.", 17, UiKit.Muted));
        v.AddChild(new HSeparator());
        var cols = new HBoxContainer(); cols.AddThemeConstantOverride("separation", 24); v.AddChild(cols);
        FruitTree.EnsureLoaded();
        foreach (var (bid, lines) in FruitTree.Branches)
        {
            var col = new VBoxContainer { CustomMinimumSize = new Vector2(470, 0) }; col.AddThemeConstantOverride("separation", 6); cols.AddChild(col);
            col.AddChild(UiKit.Text(bid.ToUpperInvariant(), 22, UiKit.Gold, true));
            foreach (var l in lines)
            {
                var name = UiKit.Text("", 16, UiKit.GoldDim); col.AddChild(name); _lineLabels[l.Id] = name;   // the line's name and growth above its perks
                var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 6); col.AddChild(row);
                foreach (var p in l.Perks)
                {
                    var b = UiKit.MenuButton(p.Name, new Vector2(150, 38), 15); b.Name = "Perk_" + p.Id;
                    b.ClipText = true; b.FocusMode = FocusModeEnum.All;
                    var id = p.Id;
                    b.FocusEntered += () => Show(id); b.MouseEntered += () => b.GrabFocus();
                    b.Pressed += () => TakePerk(id);
                    row.AddChild(b); PerkButtons[p.Id] = b;
                }
            }
        }
        v.AddChild(new HSeparator());
        Detail = UiKit.Text("", 20, UiKit.Ink); Detail.AutowrapMode = TextServer.AutowrapMode.WordSmart; Detail.CustomMinimumSize = new Vector2(1420, 60); v.AddChild(Detail);
        Pairs = UiKit.Text("", 17, UiKit.Muted); v.AddChild(Pairs);
        Say = UiKit.Text("", 17, UiKit.GoldDim); v.AddChild(Say);
        var back = UiKit.MenuButton("BACK", new Vector2(240, 56), 22); back.Pressed += Close; v.AddChild(back);
    }

    public bool IsOpen => Visible;
    public void Open() { Visible = true; Say.Text = ""; Refresh(); PerkButtons.Values.FirstOrDefault()?.GrabFocus(); }
    public void Close() { Visible = false; Back?.Invoke(); }

    /// <summary>Spend a fruit on a perk. Tests call it.</summary>
    public bool TakePerk(string id)
    {
        string why = FruitTree.WhyNot(id);
        bool ok = why == "" && FruitTree.Take(id);
        Say.Text = ok ? $"{FruitTree.Perks[id].Name} is yours." : why;
        Refresh(); Show(id);
        return ok;
    }

    void Show(string id)
    {
        Selected = id;
        if (!FruitTree.Perks.TryGetValue(id, out var p)) return;
        string state = FruitTree.Taken(id) ? "taken" : FruitTree.Open(p) ? "ready" : (p.Line.Kind == "stat" ? $"opens at {p.Line.Source} {p.At}" : $"opens at {p.Line.Name} level {p.At}");
        Detail.Text = $"{p.Name}: {p.Text}  ({state})";
        Pairs.Text = p.Pairs.Count == 0 ? "" : "Works well with " + string.Join(" and ", p.Pairs.Where(FruitTree.Perks.ContainsKey).Select(q => $"{FruitTree.Perks[q].Name} ({FruitTree.Perks[q].Line.Name}{(FruitTree.Taken(q) ? ", taken" : "")})")) + ".";
    }

    public void Refresh()
    {
        if (SoulLabel == null) return;
        int free = Growth.FruitFree;
        SoulLabel.Text = $"Soul Level {Remiris.Skills.SoulProgress.Level}   ·   {free} fruit to spend";
        foreach (var (_, lines) in FruitTree.Branches)
            foreach (var l in lines)
            {
                if (_lineLabels.TryGetValue(l.Id, out var lab)) lab.Text = l.Kind == "stat" ? $"{l.Name}  ·  {l.Source} {l.Grown()}" : $"{l.Name}  ·  level {l.Grown()}";
                foreach (var p in l.Perks)
                {
                    if (!PerkButtons.TryGetValue(p.Id, out var b)) continue;
                    bool taken = FruitTree.Taken(p.Id), open = FruitTree.Open(p);
                    var c = taken ? UiKit.Gold : open ? UiKit.Ink : UiKit.Muted;
                    b.AddThemeColorOverride("font_color", c); b.AddThemeColorOverride("font_focus_color", c); b.AddThemeColorOverride("font_hover_color", c);
                    b.Modulate = open || taken ? Colors.White : new Color(1f, 1f, 1f, 0.6f);
                    b.TooltipText = p.Text;
                }
            }
        if (Selected != "") Show(Selected);
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible) return;
        if (e.IsActionPressed(InputActions.Pause) || e is InputEventJoypadButton jb && jb.Pressed && jb.ButtonIndex == PadMap.MenuBack) { Close(); GetViewport().SetInputAsHandled(); }
    }
}
