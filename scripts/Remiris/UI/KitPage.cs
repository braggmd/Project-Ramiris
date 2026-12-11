using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Combat;

namespace Remiris.UI;

/// <summary>Combat overhaul (Oriid playtest 12/10: "martial arts styles combinable through a Sekiro-like kit menu")
/// [DRAFT - Claude]. PAUSE > KIT. Two slots: HANDS (the primary style: your fists and how every weapon string feels) and ART
/// (the secondary style's signature move on a held Strike). Each style row puts that style in the slot being edited; the
/// detail panel lists its moves with their damage type and aim, the art, the passive and how it bends weapons. Pad: up and
/// down pick a style, L1 / R1 (or left / right) switch the slot, Cross puts it in, Circle backs out.</summary>
public partial class KitPage : Control
{
    public event System.Action Back;
    public bool EditingPrimary { get; private set; } = true;
    public readonly Dictionary<string, Button> Rows = new();
    public Button HandsTab, ArtTab, SwapButton;
    public Label Detail, Slots, Say;

    public static KitPage Make()
    {
        var p = new KitPage { Visible = false, MouseFilter = MouseFilterEnum.Stop, Name = "KitPage" };
        p.SetAnchorsPreset(LayoutPreset.FullRect);
        return p;
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        var shade = new ColorRect { Color = new Color(0.03f, 0.03f, 0.04f, 0.96f), MouseFilter = MouseFilterEnum.Ignore };
        shade.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(shade);
        AddChild(UiKit.Backdrop(true));
        var panel = UiKit.Panel(new Vector2(1240, 760));
        AddChild(UiKit.Center(panel));
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 10); panel.AddChild(v);
        v.AddChild(UiKit.Text("KIT", 40, UiKit.Gold, true));
        v.AddChild(UiKit.Text("Carry two styles. HANDS shapes your fists and every weapon string. ART is the other style's signature move: hold Strike, then let go.", 17, UiKit.Muted));
        Slots = UiKit.Text("", 22, UiKit.Ink, true); v.AddChild(Slots);
        var tabs = new HBoxContainer(); tabs.AddThemeConstantOverride("separation", 10); v.AddChild(tabs);
        HandsTab = UiKit.MenuButton("HANDS", new Vector2(220, 44), 18); HandsTab.Pressed += () => SetSlot(true); tabs.AddChild(HandsTab);
        ArtTab = UiKit.MenuButton("ART", new Vector2(220, 44), 18); ArtTab.Pressed += () => SetSlot(false); tabs.AddChild(ArtTab);
        SwapButton = UiKit.MenuButton("SWAP THE TWO", new Vector2(260, 44), 18); SwapButton.Pressed += () => { Kit.Swap(); Say.Text = "Swapped."; Refresh(); }; tabs.AddChild(SwapButton);
        v.AddChild(new HSeparator());
        var body = new HBoxContainer(); body.AddThemeConstantOverride("separation", 24); v.AddChild(body);
        var list = new VBoxContainer(); list.AddThemeConstantOverride("separation", 8); body.AddChild(list);
        foreach (var s in MartialStyles.All)
        {
            var b = UiKit.MenuButton(s.Name.ToUpperInvariant(), new Vector2(360, 56), 20); b.Name = "Style_" + s.Id;
            var id = s.Id;
            b.Pressed += () => Pick(id);
            b.FocusEntered += () => Show(id); b.MouseEntered += () => b.GrabFocus();
            list.AddChild(b); Rows[id] = b;
        }
        Detail = UiKit.Text("", 18, UiKit.Ink); Detail.AutowrapMode = TextServer.AutowrapMode.WordSmart; Detail.CustomMinimumSize = new Vector2(780, 460);
        body.AddChild(Detail);
        v.AddChild(new HSeparator());
        Say = UiKit.Text("", 17, UiKit.GoldDim); v.AddChild(Say);
        v.AddChild(UiKit.Text(Keys.Either("Strike: X key or mouse back button. Swap styles: B.", "Strike: Triangle / Y. Swap styles: D-pad down + Triangle / Y."), 16, UiKit.Muted));
        var back = UiKit.MenuButton("BACK", new Vector2(240, 56), 22); back.Pressed += Close; v.AddChild(back);
        // pad flow: the slot tabs sit above the list; the list's top row goes up to the tabs
        var rows = MartialStyles.All.Select(s => Rows[s.Id]).ToList();
        for (int i = 0; i < rows.Count; i++)
        {
            rows[i].FocusNeighborTop = i == 0 ? HandsTab.GetPath() : rows[i - 1].GetPath();
            rows[i].FocusNeighborBottom = i == rows.Count - 1 ? back.GetPath() : rows[i + 1].GetPath();
        }
        HandsTab.FocusNeighborBottom = ArtTab.FocusNeighborBottom = SwapButton.FocusNeighborBottom = rows[0].GetPath();
        back.FocusNeighborTop = rows[^1].GetPath();
    }

    public bool IsOpen => Visible;
    public void Open() { Visible = true; Say.Text = ""; SetSlot(true); }
    public void Close() { Visible = false; Back?.Invoke(); }

    public void SetSlot(bool primary)
    {
        EditingPrimary = primary;
        Refresh();
        Rows[(primary ? Kit.Primary : Kit.Secondary).Id].GrabFocus();
    }

    /// <summary>Puts a style in the slot being edited. Tests call it.</summary>
    public void Pick(string id)
    {
        if (!Kit.Set(EditingPrimary, id)) { Say.Text = "Not learned yet."; return; }
        Say.Text = EditingPrimary ? $"Hands: {Kit.Primary.Name}." : $"Art: {Kit.Secondary.ArtName} ({Kit.Secondary.Name}).";
        Remiris.Audio.AudioHooks.Play("equip");
        Refresh();
    }

    public void Refresh()
    {
        Slots.Text = $"HANDS  {Kit.Primary.Name}        ART  {Kit.Secondary.ArtName} ({Kit.Secondary.Name})";
        HandsTab.Text = EditingPrimary ? "> HANDS <" : "HANDS";
        ArtTab.Text = EditingPrimary ? "ART" : "> ART <";
        foreach (var s in MartialStyles.All)
        {
            var b = Rows[s.Id];
            string tag = s.Id == Kit.PrimaryId ? "   [HANDS]" : s.Id == Kit.SecondaryId ? "   [ART]" : "";
            b.Text = s.Name.ToUpperInvariant() + tag;
            b.Disabled = !Kit.Unlocked(s);
        }
        Show(EditingPrimary ? Kit.PrimaryId : Kit.SecondaryId);
    }

    public string Shown { get; private set; } = "";
    void Show(string id)
    {
        var s = MartialStyles.Get(id);
        Shown = id;
        string Moves() => string.Join("\n", s.Fists.Select((m, i) => $"  {i + 1}. {m.Step.Name}  ({DamageTypes.Name(m.Type)}, {Aim(m.Line)}){(m.Step.Finisher ? "  finisher" : "")}"));
        string bend = $"x{s.WeaponTime:0.00} time, x{s.WeaponDmg:0.00} damage, x{s.WeaponPosture:0.00} guard break" + (s.WeaponLunge > 0f ? $", +{s.WeaponLunge:0.0} m lunge" : "");
        Detail.Text = $"{s.Name.ToUpperInvariant()}\n{s.Tagline}\n\nHANDS (Strike, tap):\n{Moves()}\n\nWith a weapon: {bend}.\n\n"
                      + $"ART (hold Strike, let go): {s.ArtName}  ({DamageTypes.Name(s.Art.Type)}, {Aim(s.Art.Line)})\n  {s.ArtText}\n\nPASSIVE (in HANDS): {s.Passive}";
    }

    static string Aim(StrikeLine l) => l switch { StrikeLine.High => "high", StrikeLine.Low => "low", StrikeLine.Hand => "the hand", _ => "body" };

    public override void _Input(InputEvent e)
    {
        if (!Visible) return;
        if (e.IsActionPressed("ui_cancel") || PadMapBack(e)) { Close(); GetViewport().SetInputAsHandled(); return; }
        if (e is InputEventJoypadButton jb && jb.Pressed && !jb.IsEcho() && (jb.ButtonIndex == JoyButton.LeftShoulder || jb.ButtonIndex == JoyButton.RightShoulder))
        { SetSlot(jb.ButtonIndex == JoyButton.LeftShoulder); GetViewport().SetInputAsHandled(); }
    }

    static bool PadMapBack(InputEvent e) => Remiris.Core.PadMap.IsMenuBack(e);
}
