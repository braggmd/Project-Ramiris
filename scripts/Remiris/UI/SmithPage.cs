using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Items;
using Remiris.Systems;

namespace Remiris.UI;

/// <summary>The smith's catalog page (Oriid direct 12/02: a catalog, a shop or a list, gets a catalog page; card 12/03: the
/// smith raises a weapon or armor grade for marks plus ore, timber or hide, no recipes). One row per weapon or armor kind the
/// player carries: its grade, the next grade's price, and Upgrade. D-pad / arrows move, A / E takes, B / Esc leaves.</summary>
public partial class SmithPage : CanvasLayer
{
    public bool IsOpen => _root != null && _root.Visible;
    public readonly List<(string Id, string Name, SmithLine Line)> Rows = new();
    public string LastSay { get; private set; } = "";
    Control _root;
    VBoxContainer _list;
    Label _head, _purse, _say;
    Remiris.Player.PlayerController _p;
    public enum SmithLine { Weapon, Armor }

    public override void _Ready()
    {
        Layer = 42;
        _root = new Control { Visible = false };
        _root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);
        var shade = new ColorRect { Color = new Color(0.03f, 0.025f, 0.02f, 0.72f), MouseFilter = Control.MouseFilterEnum.Ignore };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _root.AddChild(shade);
        // a ledger page: warm paper tone, ink text, brass rule (art bible brass #967848)
        var page = new PanelContainer();
        var sb = new StyleBoxFlat { BgColor = new Color("#E9DFC8"), BorderColor = new Color("#967848") };
        sb.SetBorderWidthAll(0); sb.BorderWidthTop = 6; sb.SetContentMarginAll(28); sb.SetCornerRadiusAll(2);
        page.AddThemeStyleboxOverride("panel", sb);
        page.SetAnchorsPreset(Control.LayoutPreset.Center);
        page.OffsetLeft = -430; page.OffsetRight = 430; page.OffsetTop = -270; page.OffsetBottom = 270;
        _root.AddChild(page);
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", 10);
        page.AddChild(col);
        _head = Ink(26, "#3A2A1A"); col.AddChild(_head);
        _purse = Ink(16, "#6A5236"); col.AddChild(_purse);
        col.AddChild(new HSeparator());
        _list = new VBoxContainer();
        _list.AddThemeConstantOverride("separation", 4);
        col.AddChild(_list);
        _say = Ink(16, "#7A3A1A"); _say.AutowrapMode = TextServer.AutowrapMode.WordSmart; col.AddChild(_say);
        var hint = Ink(13, "#6A5236"); Keys.Bind(hint, () => $"{Keys.Nav}  choose    {Keys.Take}  upgrade    {Keys.Back}  leave"); col.AddChild(hint);   // UI rework 12/10: the device in use only
    }

    static Label Ink(int size, string hex)
    {
        var l = new Label();
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", new Color(hex));
        return l;
    }

    public void Open(Remiris.Player.PlayerController p)
    {
        _p = p;
        _head.Text = $"{Smith.Name}, {Smith.Role}";
        LastSay = "\"Show me what you carry. Bring ore, timber or hide, and coin. I don't do recipes.\"";
        _say.Text = LastSay;
        Fill();
        _root.Visible = true;
        if (p != null) p.CutsceneLock = true;
    }

    public void Close()
    {
        _root.Visible = false;
        if (_p != null && IsInstanceValid(_p)) _p.CutsceneLock = false;
    }

    void Fill()
    {
        _purse.Text = $"Purse: {Purse.Marks} marks  ·  {Collectibles.Glints} glints";
        foreach (var c in _list.GetChildren()) { _list.RemoveChild(c); c.QueueFree(); }
        Rows.Clear();
        var inv = _p?.Inventory;
        var seen = new HashSet<string>();
        IEnumerable<ItemInstance> all = inv == null ? Enumerable.Empty<ItemInstance>()
            : inv.Items.Select(x => x.Item).Concat(new[] { inv.LeftHand, inv.RightHand, inv.Stashed }).Where(x => x != null);
        foreach (var it in all)
        {
            if (!Smith.Upgradable(it.Def) || !seen.Add(it.Def.Id)) continue;
            var line = Smith.LineOf(it.Def) == Smith.Line.Armor ? SmithLine.Armor : SmithLine.Weapon;
            Rows.Add((it.Def.Id, it.Def.Name, line));
        }
        // 12/04 loot: body armour and Keeper weapons carried in the pack go to the smith too
        foreach (var (pid, _) in Remiris.Systems.Items.All().ToList())
        {
            var pd = Remiris.Systems.Items.Get(pid);
            if (pd == null || !seen.Add(pid)) continue;
            if (pd.Slot == "body") Rows.Add((pid, pd.Name, SmithLine.Armor));
            else if (pd.Kind == "weapon" && pd.FromLoot) Rows.Add((pid, pd.Name, SmithLine.Weapon));
        }
        for (int i = 0; i < Rows.Count; i++)
        {
            var (id, name, ln) = Rows[i];
            var sl = ln == SmithLine.Armor ? Smith.Line.Armor : Smith.Line.Weapon;
            int g = Smith.Grade(id);
            var next = Smith.Next(id, sl);
            string price = next == null ? "top grade" : $"{next.Marks} marks, " + string.Join(", ", next.Materials.Select(m => $"{m.Value} {Remiris.Systems.Items.Get(m.Key)?.Name ?? m.Key}"));
            string worked = SmithWork.WorkOn(id) is { } wk ? $"  ·  {wk.Name}" : "";
            var b = new Button { Text = $"{name}{worked}  ·  {Smith.GradeName(g)}  →  {price}", Alignment = HorizontalAlignment.Left, Flat = true, FocusMode = Control.FocusModeEnum.All };
            b.AddThemeFontSizeOverride("font_size", 17);
            b.AddThemeColorOverride("font_color", new Color("#3A2A1A"));
            b.AddThemeColorOverride("font_focus_color", new Color("#8A4A12"));
            b.AddThemeStyleboxOverride("focus", MenuNav.PaperFocus());   // menus pass 2: a highlight you can see
            b.AddThemeColorOverride("font_hover_color", new Color("#8A4A12"));
            int idx = i;
            b.Pressed += () => Upgrade(idx);
            _list.AddChild(MerchantPage.WithIcon(b, id, 36));   // 12/04 loot art: the icon with its grade rim, when bound
        }
        // v9 progression (12/04): reforge raises a weapon's quality (its grade ceiling); armour can be worn from here
        ExtraRows.Clear();
        foreach (var (id, name, ln) in Rows.ToList())
        {
            if (ln == SmithLine.Weapon && Growth.NextReforge(id) is { } r)
            {
                string mats = string.Join(", ", r.Materials.Select(m => $"{m.Value} {Remiris.Systems.Items.Get(m.Key)?.Name ?? m.Key}"));
                AddExtra($"Reforge {name}: {QualityName(Growth.Quality(id))} to {QualityName(r.To)}  ·  {r.Marks} marks{(mats.Length > 0 ? ", " + mats : "")}", "reforge", id);
            }
            var sl2 = ln == SmithLine.Armor ? Smith.Line.Armor : Smith.Line.Weapon;
            if (Smith.Next(id, sl2) is { Alt: { } alt } nx)
                AddExtra($"Raise {name} with foe parts instead  ·  {nx.Marks} marks, {Mats(alt)}", "alt", id);
            if (Smith.Next(id, sl2) is { } ng && GlintSinks.SmithGlints(sl2, Smith.Grade(id)) is > 0 and var gp)   // 12/10: crystal for the materials
                AddExtra($"Raise {name} with glints instead  ·  {ng.Marks} marks, {gp} glints", "glints", id);
            if (ln == SmithLine.Weapon && Growth.NextReforge(id) is { Alt: { } ralt } r2)
                AddExtra($"Reforge {name} with foe parts instead  ·  {r2.Marks} marks, {Mats(ralt)}", "reforge_alt", id);
            // the smith's work: a foe part worked into this piece (only the works you hold a part for)
            foreach (var w in SmithWork.For(id, Growth.ActNum))
                if (SmithWork.On(id) != w.Id && w.Parts.Keys.Any(k => Remiris.Systems.Items.Count(k) > 0))
                    AddExtra($"Work in: {w.Name}  ·  {SmithWork.Price(w)} marks, {Mats(w.Parts)}\n    {w.Text}{(SmithWork.On(id).Length > 0 ? " (replaces " + SmithWork.WorkOn(id)?.Name + ")" : "")}", "work:" + w.Id, id);
            if (ln == SmithLine.Armor)
                AddExtra(Growth.WornOf(SeatNow) == id ? $"Wearing {name}  ·  guard {Mathf.RoundToInt(Growth.GuardOf(SeatNow) * 100)}%" : $"Wear {name}", "wear", id);
        }
        // 12/10 glint sinks: foci for the powers the player holds, for glints
        foreach (var f in GlintSinks.SmithFoci())
            AddExtra($"Focus: {f.Name} ({Remiris.Shared.Elements.Table[f.Polarity].DisplayName} {FociPage.ShapeName(f.Shape)})  ·  {f.Price} glints\n    {f.Text}", "focus", f.Id);
        if (Rows.Count == 0 && !ExtraRows.Any(r => r.Kind == "focus")) { var none = Ink(17, "#3A2A1A"); none.Text = "Nothing here a smith can raise."; _list.AddChild(none); }
        else Callable.From(() => { if (MerchantPage.FirstButton(_list) is { } b0) b0.GrabFocus(); }).CallDeferred();
    }

    public readonly List<(string Kind, string Id)> ExtraRows = new();
    int SeatNow => _p != null && IsInstanceValid(_p) ? _p.Seat : 0;

    public static string QualityName(string q) => q switch { "fine" => "Fine", "master" => "Master-made", "relic" => "Relic", _ => "Common" };

    void AddExtra(string text, string kind, string id)
    {
        var b = new Button { Text = text, Alignment = HorizontalAlignment.Left, Flat = true, FocusMode = Control.FocusModeEnum.All };
        b.AddThemeFontSizeOverride("font_size", 16);
        b.AddThemeColorOverride("font_color", new Color("#5A3A1A"));
        b.AddThemeColorOverride("font_focus_color", new Color("#8A4A12"));
        b.AddThemeStyleboxOverride("focus", MenuNav.PaperFocus());   // menus pass 2: a highlight you can see
        b.AddThemeColorOverride("font_hover_color", new Color("#8A4A12"));
        b.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        b.Pressed += () => DoExtra(kind, id);
        _list.AddChild(b);
        ExtraRows.Add((kind, id));
    }

    static string Mats(IReadOnlyDictionary<string, int> m) => string.Join(", ", m.Select(x => $"{x.Value} {Remiris.Systems.Items.Get(x.Key)?.Name ?? x.Key}"));

    /// <summary>Press an extra row (reforge, foe-part grade or reforge, a work, wear). Tests call it.</summary>
    public bool DoExtra(string kind, string id)
    {
        if (kind == "reforge") return Reforge(id);
        if (kind == "reforge_alt") return Reforge(id, alt: true);
        if (kind == "alt") return UpgradeId(id, alt: true);
        if (kind == "glints") return UpgradeId(id, glints: true);
        if (kind == "focus") return BuyFocus(id);
        if (kind.StartsWith("work:")) return WorkIn(id, kind["work:".Length..]);
        return WearArmor(id);
    }

    /// <summary>Work a foe part into a piece. Tests call it.</summary>
    public bool WorkIn(string id, string workId)
    {
        bool ok = SmithWork.TryWork(id, workId, Growth.ActNum, out var why);
        string name = Remiris.Systems.Items.Get(id)?.Name ?? Rows.FirstOrDefault(r => r.Id == id).Name ?? id;
        LastSay = ok ? $"\"{SmithWork.Get(workId)?.Name}. Your {name} won't forget what it was made from.\"" : why;
        if (ok && _p != null && IsInstanceValid(_p)) { Growth.Apply(_p); if (_p.Combat.Weapon?.Id == id) _p.Combat.ApplyWeapon(_p.Combat.Weapon); }
        Fill(); _say.Text = LastSay;
        return ok;
    }

    /// <summary>Raise a grade by item id (alt = pay in foe parts, glints = pay the materials in glints). Tests call it.</summary>
    public bool UpgradeId(string id, bool alt = false, bool glints = false)
    {
        int i = Rows.FindIndex(r => r.Id == id);
        return i >= 0 && Upgrade(i, alt, glints);
    }

    /// <summary>Buy a focus for glints (12/10). Tests call it.</summary>
    public bool BuyFocus(string id)
    {
        var why = Foci.Buy(id);
        LastSay = why == "" ? $"\"{Foci.Get(id)?.Name}. Hold your power through it and it'll come out another shape.\"" : why;
        Remiris.Audio.SoundFeel.Shop("buy", why == "");   // sound feel 12/16
        Fill(); _say.Text = LastSay;
        return why == "";
    }

    /// <summary>Reforge a weapon to its next quality. Tests call it.</summary>
    public bool Reforge(string id, bool alt = false)
    {
        bool ok = Growth.TryReforge(id, out var why, alt);
        string name = Remiris.Systems.Items.Get(id)?.Name ?? id;
        LastSay = ok ? $"\"{name}. {QualityName(Growth.Quality(id))} now. It'll take more than it could.\"" : why;
        Remiris.Audio.SoundFeel.Shop("smith", ok);   // sound feel 12/16: three hammer strikes
        Fill(); _say.Text = LastSay;
        return ok;
    }

    /// <summary>Put on a body armour the player carries (one body slot). Tests call it.</summary>
    public bool WearArmor(string id)
    {
        if (!Rows.Any(r => r.Id == id && r.Line == SmithLine.Armor)) return false;
        Growth.Wear(id, SeatNow);
        if (_p != null && IsInstanceValid(_p)) Growth.Apply(_p);
        LastSay = $"\"Sits right on you.\"";
        Fill(); _say.Text = LastSay;
        return true;
    }

    /// <summary>Upgrade row i. Tests call it.</summary>
    public bool Upgrade(int i, bool alt = false, bool glints = false)
    {
        if (i < 0 || i >= Rows.Count) return false;
        var (id, name, ln) = Rows[i];
        var sl = ln == SmithLine.Armor ? Smith.Line.Armor : Smith.Line.Weapon;
        bool ok = Smith.TryUpgrade(id, sl, out var why, alt, glints);
        LastSay = ok ? $"\"There. {name}, {Smith.GradeName(Smith.Grade(id))}.\"" : why;
        if (ok && _p != null && IsInstanceValid(_p) && _p.Combat.Weapon?.Id == id) _p.Combat.ApplyWeapon(_p.Combat.Weapon);
        Fill();
        _say.Text = LastSay;
        return ok;
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen) return;
        bool back = e is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape }
                    || e is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.B };
        if (back) { Close(); GetViewport().SetInputAsHandled(); }
    }
}
