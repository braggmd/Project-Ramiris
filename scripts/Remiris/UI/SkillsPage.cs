using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Skills;

namespace Remiris.UI;

/// <summary>
/// v6 skills / attributes page (pause menu > SKILLS). One simple page, minimal and diegetic-leaning (engraved cards on
/// the menu panel): the Soul Level, each attribute as ONE combined number with a small +N for buffs (A-2/A-3), and the
/// skill cards with the three-tier reveal (A-6) and the locked-door story gate (A-7). Glyphs are Framer's Skill Glyphs
/// v1.1 PLACEHOLDERS: grade art where the grade is known (Repel), else the base glyph; the selected / active skill glows
/// with a 3-frame loop (Ignite / Shock frames; others pulse). The base / temporary / permanent layers show only with the
/// F3 debug HUD on.
/// </summary>
public partial class SkillsPage : Control
{
    public const string DoorIcon = "res://textures/v6/ui/ui_skill_locked_door_128.png";
    public System.Func<string> ActiveSkill = () => null;
    public event System.Action Back;
    public readonly Dictionary<string, Control> Cards = new();
    public readonly Dictionary<string, TextureRect> Glyphs = new();
    public readonly Dictionary<string, Label> Names = new();
    public readonly Dictionary<string, TextureRect> ComboIcons = new();
    public readonly Dictionary<string, Label> ComboNames = new();
    public readonly Dictionary<string, Reveal> Shown = new();
    public string Selected { get; private set; }
    public int GlowFrame { get; private set; }
    public Label SoulLabel { get; private set; }
    public readonly Dictionary<Attr, Label> AttrLabels = new();
    public Label Gives;
    public Button TreeButton;
    public FruitTreePage TreeUi { get; private set; }
    public void OpenTree()
    {
        if (TreeUi == null) { TreeUi = FruitTreePage.Make(); TreeUi.Back += () => { Cover(false); Refresh(); TreeButton?.GrabFocus(); }; AddChild(TreeUi); }
        Cover(true);
        TreeUi.Open();
    }
    // plan phase 2 (12/10): foci and the Collector's book
    public Button FociButton, CollectorButton;
    public FociPage FociUi { get; private set; }
    public CollectorPage CollectorUi { get; private set; }
    public void OpenFoci()
    {
        if (FociUi == null) { FociUi = FociPage.Make(); FociUi.Back += () => { Cover(false); Refresh(); FociButton?.GrabFocus(); }; AddChild(FociUi); }
        Cover(true);
        FociUi.Open();
    }
    public void OpenCollector()
    {
        if (CollectorUi == null) { CollectorUi = CollectorPage.Make(); CollectorUi.Back += () => { Cover(false); CollectorButton?.GrabFocus(); }; AddChild(CollectorUi); }
        Cover(true);
        CollectorUi.Open();
    }
    /// <summary>Menus pass 2 (12/11): while the tree, foci or Collector page is up, this page's own rows hide, so the D-pad's
    /// nearest-neighbour search cannot land on a row underneath (the pages were pad dead ends).</summary>
    void Cover(bool on)
    {
        foreach (var c in GetChildren())
            if (c is CanvasItem ci && c is not FruitTreePage && c is not FociPage && c is not CollectorPage) ci.Visible = !on;
    }
    public readonly Dictionary<Attr, Button> RaiseButtons = new();
    public Label PointsLabel { get; private set; }
    public Button RespecButton { get; private set; }
    /// <summary>12/10 glint sinks: the shrine's offerings (shown at a lit shrine), keyed health, pool, attune.</summary>
    public readonly Dictionary<string, Button> OfferButtons = new();
    public Label RespecSay { get; private set; }
    Label _layers;
    GridContainer _grid;
    float _glowT;

    public static SkillsPage Make()
    {
        var p = new SkillsPage { Visible = false, MouseFilter = MouseFilterEnum.Stop, Name = "SkillsPage" };
        p.SetAnchorsPreset(LayoutPreset.FullRect);
        return p;
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        AddChild(UiKit.Backdrop(true));
        var panel = UiKit.Panel(new Vector2(1400, 820));
        AddChild(UiKit.Center(panel));
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 10); panel.AddChild(v);
        var head = new HBoxContainer(); head.AddThemeConstantOverride("separation", 28); v.AddChild(head);
        head.AddChild(UiKit.Text("SKILLS", 40, UiKit.Gold, true));
        SoulLabel = UiKit.Text("", 30, UiKit.Ink, true); head.AddChild(SoulLabel);
        var attrs = new HBoxContainer(); attrs.AddThemeConstantOverride("separation", 26); v.AddChild(attrs);
        foreach (var a in System.Enum.GetValues<Attr>())
        {
            var l = UiKit.Text("", 22, UiKit.Ink); AttrLabels[a] = l; attrs.AddChild(l);
            // v9 progression (12/04): spend Soul Level points here, one press per point
            var plus = UiKit.MenuButton("+", new Vector2(44, 40), 20); var aa = a; plus.Pressed += () => RaiseAttr(aa);
            RaiseButtons[a] = plus; attrs.AddChild(plus);
        }
        Gives = UiKit.Text("", 16, UiKit.Muted); v.AddChild(Gives);   // 12/09 plan job 8: what the three sides give now
        var pts = new HBoxContainer(); pts.AddThemeConstantOverride("separation", 20); v.AddChild(pts);
        PointsLabel = UiKit.Text("", 20, UiKit.Gold); pts.AddChild(PointsLabel);
        RespecButton = UiKit.MenuButton("", new Vector2(520, 44), 18); RespecButton.Pressed += () => DoRespec(); pts.AddChild(RespecButton);
        TreeButton = UiKit.MenuButton("THE TREE (FRUIT)", new Vector2(300, 44), 18); TreeButton.Pressed += OpenTree; pts.AddChild(TreeButton);   // 12/09 plan job 8
        RespecSay = UiKit.Text("", 17, UiKit.Muted); pts.AddChild(RespecSay);
        var finds = new HBoxContainer(); finds.AddThemeConstantOverride("separation", 20); v.AddChild(finds);   // plan phase 2 (12/10)
        FociButton = UiKit.MenuButton("FOCI", new Vector2(220, 44), 18); FociButton.Pressed += OpenFoci; finds.AddChild(FociButton);
        CollectorButton = UiKit.MenuButton("COLLECTOR'S BOOK", new Vector2(300, 44), 18); CollectorButton.Pressed += OpenCollector; finds.AddChild(CollectorButton);
        foreach (var k in new[] { "health", "pool", "attune" })
        {
            var ob = UiKit.MenuButton("", new Vector2(330, 44), 16); ob.Name = "Offer_" + k; var kk = k;
            ob.Pressed += () => Offer(kk);
            finds.AddChild(ob); OfferButtons[k] = ob;
        }
        _layers = UiKit.Text("", 15, UiKit.Muted); v.AddChild(_layers);
        v.AddChild(new HSeparator());
        _grid = new GridContainer { Columns = 8 }; _grid.AddThemeConstantOverride("h_separation", 12); _grid.AddThemeConstantOverride("v_separation", 12);
        v.AddChild(_grid);
        foreach (var d in Remiris.Skills.Skills.Defs) _grid.AddChild(MakeCard(d));
        // v6.1: combos & reactions row (Framer's combo glyph sample v1, placeholders; WB-G5 open)
        var combos = new HBoxContainer { Name = "Combos" }; combos.AddThemeConstantOverride("separation", 14); v.AddChild(combos);
        combos.AddChild(UiKit.Text("SYNCS & REACTIONS", 18, UiKit.Gold, true));
        foreach (var cd in Remiris.Skills.ComboGlyphs.Defs)
        {
            var box = new HBoxContainer { Name = "Combo_" + cd.Id }; box.AddThemeConstantOverride("separation", 6);
            var tr = new TextureRect { CustomMinimumSize = new Vector2(64, 64), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Texture = UiKit.Tex(cd.GlyphPath) };
            var lb = UiKit.Text("", 15, UiKit.Ink); lb.CustomMinimumSize = new Vector2(190, 0); lb.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            box.AddChild(tr); box.AddChild(lb); combos.AddChild(box);
            ComboIcons[cd.Id] = tr; ComboNames[cd.Id] = lb;
        }
        v.AddChild(UiKit.Text("Blacked out = more than 20 points short · gray = within 20 (attribute marks shown) · full = within 5 · door = story-locked (a quest line or teacher opens it)." + (Remiris.Core.DevFlag.On ? " Grades and glyphs are placeholders." : ""), 16, UiKit.Muted));
        var back = UiKit.MenuButton("BACK", new Vector2(240, 60), 22); back.Pressed += Close; v.AddChild(back);
    }

    Control MakeCard(SkillDef d)
    {
        var card = new PanelContainer { CustomMinimumSize = new Vector2(158, 214), FocusMode = FocusModeEnum.All, Name = "Card_" + d.Id };
        var sb = new StyleBoxFlat { BgColor = new Color(0.08f, 0.07f, 0.06f, 0.85f), BorderColor = UiKit.GoldDim }; sb.SetBorderWidthAll(2); sb.SetCornerRadiusAll(8);
        var sbf = (StyleBoxFlat)sb.Duplicate(); sbf.BorderColor = UiKit.Gold; sbf.SetBorderWidthAll(3);
        card.AddThemeStyleboxOverride("panel", sb);
        card.FocusEntered += () => { Selected = d.Id; card.AddThemeStyleboxOverride("panel", sbf); };
        card.FocusExited += () => card.AddThemeStyleboxOverride("panel", sb);
        card.MouseEntered += () => card.GrabFocus();
        var v = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        card.AddChild(v);
        var g = new TextureRect { CustomMinimumSize = new Vector2(120, 120), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
        v.AddChild(g); Glyphs[d.Id] = g;
        var n = UiKit.Text("", 18, UiKit.Ink, true, HorizontalAlignment.Center); n.AutowrapMode = TextServer.AutowrapMode.WordSmart; n.CustomMinimumSize = new Vector2(150, 0);
        v.AddChild(n); Names[d.Id] = n;
        Cards[d.Id] = card;
        return card;
    }

    /// <summary>Spend one point on an attribute. Tests call it.</summary>
    public bool RaiseAttr(Attr a) { bool ok = Remiris.Systems.Growth.Raise(a); Refresh(); return ok; }

    /// <summary>The shrine's respec (once an act, for marks). Tests call it.</summary>
    public bool DoRespec()
    {
        bool ok = Remiris.Systems.Growth.Respec(out var why);
        RespecSay.Text = ok ? "Every point is yours to place again." : why;
        Refresh();
        return ok;
    }

    /// <summary>12/10: an offering of glints at the shrine ("health", "pool", "attune"). Tests call it.</summary>
    public string Offer(string kind)
    {
        var why = Remiris.Systems.GlintSinks.Offer(kind, Remiris.Systems.Growth.AtShrine?.Invoke() == true);
        RespecSay.Text = why != "" ? why : kind switch
        {
            "health" => "The shrine warms you: a little more life in you.",
            "pool" => "The shrine hums: your Ramiri runs a little deeper.",
            _ => "The shrine rings through your focus: it has grown.",
        };
        if (why == "" && GetTree()?.GetFirstNodeInGroup("player") is Remiris.Player.PlayerController p) Remiris.Systems.Growth.SyncVitals(p);
        Refresh();
        return why;
    }

    public bool IsOpen => Visible;
    public void Open() { Visible = true; Refresh(); (Cards.Values.FirstOrDefault())?.GrabFocus(); }
    public void Close() { if (TreeUi != null) TreeUi.Visible = false; if (FociUi != null) FociUi.Visible = false; if (CollectorUi != null) CollectorUi.Visible = false; Cover(false); Visible = false; Back?.Invoke(); }

    public void Select(string id) { if (Cards.TryGetValue(id, out var c)) { c.GrabFocus(); Selected = id; } }

    public void Refresh()
    {
        foreach (var cd in Remiris.Skills.ComboGlyphs.Defs)
        {
            if (!ComboNames.TryGetValue(cd.Id, out var lb)) continue;
            bool on = Remiris.Skills.ComboGlyphs.IsUnlocked(cd);
            lb.Text = $"{cd.Name}\n{string.Join(" + ", cd.Parts)}{(cd.Kind == Remiris.Skills.ComboKind.SkillCombo ? (on ? (Remiris.Core.DevFlag.On ? " · placeholder" : "") : (Remiris.Core.DevFlag.On ? " · locked (placeholder)" : " · locked")) : cd.Kind == Remiris.Skills.ComboKind.Sync ? " · sync" : " · reaction")}";
            ComboIcons[cd.Id].Modulate = on ? Colors.White : new Color(0.35f, 0.35f, 0.35f);
        }
        var at = Remiris.Skills.Skills.Attrs;
        SoulLabel.Text = $"Soul Level {Remiris.Skills.SoulProgress.Level}";
        foreach (var (a, l) in AttrLabels)
        {
            int c = at.Combined(a), b = at.Buff(a);
            l.Text = $"{a} {c}{(b > 0 ? $" +{b}" : "")}  {Attributes.TierName(Attributes.Tier(c))}";   // 12/09: the three sides by name
            l.TooltipText = a switch   // 12/09 plan job 8: what a point buys
            {
                Attr.Physical => $"Weapon damage, and health (+{Remiris.Systems.Growth.HealthBonus:0} now)",
                Attr.Magical => $"Ramiri pool (x{Remiris.Systems.Growth.PoolMult:0.00} now)",
                _ => $"Skill learning (x{Remiris.Systems.Growth.XpMult:0.00} now) and better prices",
            };
        }
        int free = Remiris.Systems.Growth.Unspent;
        int fruit = Remiris.Systems.Growth.FruitFree;   // Design C (12/09 fold): a fruit a level for Oriid's tree
        Gives.Text = $"Physical: weapon damage, +{Remiris.Systems.Growth.HealthBonus:0} health   ·   Magical: Ramiri pool x{Remiris.Systems.Growth.PoolMult:0.00}   ·   Intelligence: skills learn x{Remiris.Systems.Growth.XpMult:0.00}, better prices\n{Remiris.Characters.PlayerBuild.Line()}";
        PointsLabel.Text = (free > 0 ? $"{free} point{(free == 1 ? "" : "s")} to spend" : "No points to spend") + (fruit > 0 ? $"   ·   {fruit} fruit" : "");
        foreach (var (a, b) in RaiseButtons) { b.Visible = free > 0; b.Disabled = !Remiris.Systems.Growth.CanRaise(a); }
        // left and right walk the three + buttons in a row: by distance alone the D-pad could skip one of them
        var plus = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Where(RaiseButtons.Values, b => b.Visible && !b.Disabled && b.IsInsideTree()));
        for (int i = 0; i < plus.Count; i++) { plus[i].FocusNeighborLeft = plus[(i + plus.Count - 1) % plus.Count].GetPath(); plus[i].FocusNeighborRight = plus[(i + 1) % plus.Count].GetPath(); }
        bool shrine = Remiris.Systems.Growth.AtShrine?.Invoke() == true;
        RespecButton.Visible = shrine;
        RespecButton.Text = Remiris.Systems.Growth.RespecUsed ? "The shrine has heard you this act" : $"Start over at the shrine ({Remiris.Systems.Growth.RespecPrice} marks)";
        RespecButton.Disabled = Remiris.Systems.Growth.RespecUsed;
        int hp = Remiris.Systems.GlintSinks.OfferPrice("health"), pp = Remiris.Systems.GlintSinks.OfferPrice("pool");
        var att = Remiris.Systems.GlintSinks.AttuneTarget();
        OfferButtons["health"].Text = hp > 0 ? $"Offer {hp} glints: +{Remiris.Systems.GlintSinks.HealthPer:0} health" : "Health: the shrine gave all";
        OfferButtons["pool"].Text = pp > 0 ? $"Offer {pp} glints: +{Remiris.Systems.GlintSinks.PoolPer * 100:0}% Ramiri" : "Ramiri: the shrine gave all";
        OfferButtons["attune"].Text = att != null ? $"Offer {Remiris.Systems.GlintSinks.AttunePrice(att)} glints: attune {att.Name}" : "No held focus to attune";
        foreach (var ob in OfferButtons.Values) ob.Visible = shrine;
        _layers.Visible = DebugSettings.DebugHud;
        _layers.Text = "debug layers  " + string.Join("   ", System.Enum.GetValues<Attr>().Select(a => $"{Attributes.Symbol(a)} b{at.Base[a]}/p{at.Permanent[a]}/t{at.Temporary[a]}"));
        foreach (var d in Remiris.Skills.Skills.Defs)
        {
            var r = Remiris.Skills.Skills.RevealOf(d); Shown[d.Id] = r;
            var g = Glyphs[d.Id]; var n = Names[d.Id];
            var st = Remiris.Skills.Skills.Of(d.Id);
            string needs = string.Join(" ", d.Needs.Select(kv => $"{Attributes.Symbol(kv.Key)} {kv.Value}"));
            switch (r)
            {
                case Reveal.StoryLocked:
                    g.Texture = UiKit.Tex(DoorIcon); g.Modulate = Colors.White;
                    n.Text = "LOCKED\n(story)"; n.Modulate = UiKit.GoldDim; break;
                case Reveal.Blacked:
                    g.Texture = GlyphTex(d); g.Modulate = new Color(0f, 0f, 0f, 0.9f);
                    n.Text = "—"; n.Modulate = UiKit.Muted; break;
                case Reveal.Grayed:
                    g.Texture = GlyphTex(d); g.Modulate = new Color(0.45f, 0.45f, 0.45f, 0.8f);
                    n.Text = $"?\n{needs}"; n.Modulate = UiKit.Muted; break;
                default:
                    g.Texture = GlyphTex(d); g.Modulate = PowerTint(d);
                    string lvl = st.Learned ? $"Lv {st.Level}{(Remiris.Skills.Skills.IsDiscoveredOnly(st.Level) ? " (discovered)" : "")}" : Remiris.Skills.Skills.CanLearn(d) ? "learnable" : needs;
                    n.Text = $"{d.Name}\n{lvl}"; n.Modulate = UiKit.Ink; break;
            }
        }
    }

    static Texture2D GlyphTex(SkillDef d) { var p = Remiris.Skills.Skills.GlyphPath(d); return p != null && ResourceLoader.Exists(p) ? UiKit.Tex(p) : null; }
    static Color PowerTint(SkillDef d) => d.Power is Polarity p ? PolarityVisuals.Color(p).Lerp(Colors.White, 0.35f) : UiKit.Ink;

    /// <summary>The 3-frame glow loop on the selected skill (and the active power's skill), ~8 fps.</summary>
    public override void _Process(double delta)
    {
        if (!Visible) return;
        _glowT += (float)delta;
        int f = (int)(_glowT * 8f) % 3;
        if (f == GlowFrame) return;
        GlowFrame = f;
        var active = ActiveSkill?.Invoke();
        foreach (var d in Remiris.Skills.Skills.Defs)
        {
            if (!Shown.TryGetValue(d.Id, out var r) || r != Reveal.Full) continue;
            bool glow = d.Id == Selected || d.Id == active;
            var g = Glyphs[d.Id];
            var frames = Remiris.Skills.Skills.GlowFrames(d);
            if (glow && frames != null && ResourceLoader.Exists(frames[f])) g.Texture = UiKit.Tex(frames[f]);
            else g.Texture = GlyphTex(d);
            g.Modulate = glow ? PowerTint(d) * (1.15f + 0.15f * f) : PowerTint(d);
        }
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible || (TreeUi?.Visible ?? false) || (FociUi?.Visible ?? false) || (CollectorUi?.Visible ?? false)) return;
        if (e.IsActionPressed(InputActions.Pause) || e is InputEventJoypadButton jb && jb.Pressed && jb.ButtonIndex == PadMap.MenuBack) { Close(); GetViewport().SetInputAsHandled(); }
    }
}
