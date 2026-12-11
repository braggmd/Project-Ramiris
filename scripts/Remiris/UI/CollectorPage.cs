using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Systems;

namespace Remiris.UI;

/// <summary>Plan phase 2 (12/10): the Collector's book, the one tracker for finds (collectibles design 12/06). Glints held
/// and ever found; per region, the relic set (found ones by name with their text, missing ones as "???" with a hint of
/// where), and whether the set's extra fruit is paid. Opened from the Skills page.</summary>
public partial class CollectorPage : Control
{
    public event System.Action Back;
    public Label Glints;
    public VBoxContainer List;
    public readonly Dictionary<string, Label> RegionLabels = new();
    Button _back;

    public static CollectorPage Make()
    {
        var p = new CollectorPage { Visible = false, MouseFilter = MouseFilterEnum.Stop, Name = "CollectorPage" };
        p.SetAnchorsPreset(LayoutPreset.FullRect);
        return p;
    }

    public override void _Ready()
    {
        MenuNav.Trap(this);   // menus pass 2 (12/11): the D-pad cannot walk off onto the SKILLS page underneath
        ProcessMode = ProcessModeEnum.Always;
        var shade = new ColorRect { Color = new Color(0.03f, 0.03f, 0.04f, 0.96f), MouseFilter = MouseFilterEnum.Ignore };
        shade.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(shade);
        AddChild(UiKit.Backdrop(true));
        var panel = UiKit.Panel(new Vector2(1200, 760));
        AddChild(UiKit.Center(panel));
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 10); panel.AddChild(v);
        var head = new HBoxContainer(); head.AddThemeConstantOverride("separation", 28); v.AddChild(head);
        head.AddChild(UiKit.Text("THE COLLECTOR'S BOOK", 36, UiKit.Gold, true));
        Glints = UiKit.Text("", 22, UiKit.Ink, true); head.AddChild(Glints);
        v.AddChild(UiKit.Text("Glints are crystal chips: spend them on foci. Relics are the rare finds; a region's whole set grows one more fruit.", 17, UiKit.Muted));
        v.AddChild(new HSeparator());
        var scroll = new ScrollContainer { FollowFocus = true, CustomMinimumSize = new Vector2(1150, 520), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        v.AddChild(scroll);
        List = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; List.AddThemeConstantOverride("separation", 8);
        scroll.AddChild(List);
        _back = UiKit.MenuButton("BACK", new Vector2(240, 56), 22); _back.Pressed += Close; v.AddChild(_back);
    }

    public bool IsOpen => Visible;
    public void Open() { Visible = true; Refresh(); _back.GrabFocus(); }
    public void Close() { Visible = false; Back?.Invoke(); }

    public void Refresh()
    {
        Glints.Text = $"Glints {Collectibles.Glints} held, {Collectibles.GlintsFound} found";
        foreach (var c in List.GetChildren()) c.QueueFree();
        RegionLabels.Clear();
        foreach (var reg in Collectibles.Regions)
        {
            var relics = Collectibles.RelicsIn(reg.Id).ToList();
            int found = relics.Count(r => Collectibles.HasRelic(r.Id));
            var h = UiKit.Text($"{reg.Name.ToUpperInvariant()}   relics {found}/{relics.Count}{(found == relics.Count && relics.Count > 0 ? "   SET WHOLE: one more fruit" : "")}", 21, UiKit.Gold, true);
            List.AddChild(h); RegionLabels[reg.Id] = h;
            foreach (var r in relics)
            {
                bool has = Collectibles.HasRelic(r.Id);
                var t = UiKit.Text(has ? $"{r.Name}: {r.Text}" : $"???  ({KindName(r.Kind)}) {(GlintSinks.HasLead(r.Id) ? r.Where : "No Lead yet: a merchant sells one for glints.")}", 17, has ? UiKit.Ink : UiKit.Muted);
                t.AutowrapMode = TextServer.AutowrapMode.WordSmart; t.CustomMinimumSize = new Vector2(1120, 0);
                List.AddChild(t);
            }
        }
    }

    public static string KindName(string kind) => kind switch { "whisper_shard" => "a whisper shard", "king_scrap" => "a King's scrap", "sentence_page" => "a sentence page", _ => kind };

    public override void _Input(InputEvent e)
    {
        if (!Visible) return;
        if (e.IsActionPressed(InputActions.Pause) || e is InputEventJoypadButton jb && jb.Pressed && jb.ButtonIndex == PadMap.MenuBack) { Close(); GetViewport().SetInputAsHandled(); }
    }
}
