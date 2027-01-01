using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Systems;

namespace Remiris.UI;

/// <summary>v9 world map page (world map thread 12/04; HUD doc: "drawn, not scanned"). A parchment sheet of the
/// marked map: regions fill in as you walk them (fog of war by cell), rumoured regions show as dashed circles, known places
/// as marks, the tracked quest as a pin (or a rumour circle when its place is unknown), and you as an arrow. The list on the
/// right is every travel point you can reach; picking one travels (Systems/WorldMap). Opened from the pause menu.
/// 12/30: inside Lucendra it opens on the city sheet instead: every district with the share of its dead blocks that is lived in
/// again, every plot of every block, and which roots are still alive (CityWorks.DistrictCount). One button turns the sheet over.
/// 12/31: from the city sheet one district, then one street, can be looked at up close (MapPageDistrict.cs).</summary>
public partial class MapPage : Control
{
    public event System.Action Back;
    /// <summary>A trip from the map landed (the pause menu closes).</summary>
    public event System.Action Traveled;
    public readonly List<Button> TravelButtons = new();
    public string Status => _status?.Text ?? "";
    public string QuestLine => _quest?.Text ?? "";
    public int Draws { get; private set; }
    MapSheet _sheet;
    VBoxContainer _list;
    Label _status, _quest, _where, _about, _title;
    Button _turn;
    ScrollContainer _scroll;
    /// <summary>The city sheet is up (false = the whole world).</summary>
    public bool City { get; private set; }
    public Button TurnButton => _turn;
    public string About => _about?.Text ?? "";
    /// <summary>The art thread's drawn sheet (v9-map/art, fetched by tools/fetch_map_art.sh). Without it the page draws plain paper.</summary>
    public const string SheetArt = "res://art/ui/map/map_sheet_2048.png";

    static readonly Color Paper = new("#E9DDBF"), PaperDark = new("#CDBB93"), InkC = new("#3B2E22"), Fog = new("#2A231C"), Rumour = new("#E0B070"), Label = new("#F2E6C8"),
        Lit = new("#2F6FA8"), Unlit = new("#8C8273"), Pin = new("#B0302A"), You = new("#1E5A3A");

    public static MapPage Make()
    {
        var p = new MapPage { Visible = false, MouseFilter = MouseFilterEnum.Stop, Name = "MapPage" };
        p.SetAnchorsPreset(LayoutPreset.FullRect);
        return p;
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        AddChild(UiKit.Backdrop(true));
        var panel = UiKit.Panel(new Vector2(1500, 860));
        AddChild(UiKit.Center(panel));
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 18); panel.AddChild(row);
        var left = new VBoxContainer(); left.AddThemeConstantOverride("separation", 8); row.AddChild(left);
        _title = UiKit.Text("MAP", 40, UiKit.Gold, true, HorizontalAlignment.Center); left.AddChild(_title);
        _sheet = new MapSheet { Page = this, CustomMinimumSize = new Vector2(720, 720), ClipContents = true };
        left.AddChild(_sheet);
        var right = new VBoxContainer { CustomMinimumSize = new Vector2(560, 760) }; right.AddThemeConstantOverride("separation", 10); row.AddChild(right);
        _where = UiKit.Text("", 22, UiKit.Ink); right.AddChild(_where);
        _about = UiKit.Text("", 18, UiKit.Muted); _about.AutowrapMode = TextServer.AutowrapMode.WordSmart; _about.CustomMinimumSize = new Vector2(540, 0); right.AddChild(_about);
        _quest = UiKit.Text("", 20, UiKit.GoldDim); _quest.AutowrapMode = TextServer.AutowrapMode.WordSmart; _quest.CustomMinimumSize = new Vector2(540, 0); right.AddChild(_quest);
        _turn = UiKit.MenuButton("", new Vector2(520, 48), 18); _turn.Pressed += () => { City = !City; Refresh(); }; right.AddChild(_turn);
        _closer = UiKit.MenuButton("", new Vector2(520, 48), 18); _closer.Pressed += Closer; right.AddChild(_closer);
        _head = UiKit.Text("TRAVEL", 26, UiKit.Gold, true); right.AddChild(_head);
        var scroll = _scroll = new ScrollContainer { FollowFocus = true, CustomMinimumSize = new Vector2(540, 380) }; right.AddChild(scroll);
        _list = new VBoxContainer(); _list.AddThemeConstantOverride("separation", 6); scroll.AddChild(_list);
        _status = UiKit.Text("", 19, new Color(1f, 0.75f, 0.55f)); _status.AutowrapMode = TextServer.AutowrapMode.WordSmart; _status.CustomMinimumSize = new Vector2(540, 0); right.AddChild(_status);
        var back = UiKit.MenuButton("BACK", new Vector2(240, 60), 22); back.Pressed += () => { if (!StepOut()) Close(); }; right.AddChild(back);
        _back = back;
        WorldMap.Changed += OnChanged;
    }

    public override void _ExitTree() => WorldMap.Changed -= OnChanged;
    void OnChanged() { if (Visible) Refresh(); }

    Button _back;
    /// <summary>Menus pass 2 (12/11): with nowhere to travel yet the map opened with no highlight (a pad dead end); BACK takes it.</summary>
    public void Open() { Visible = true; _status.Text = ""; District = ""; Street = ""; Plan = null; City = WorldMap.PlayerAt?.Invoke() is { } at && WorldMap.RegionAt(at.x, at.z)?.Id == "lucendra"; Refresh(); if (TravelButtons.FirstOrDefault(b => b.Visible && !b.Disabled) is { } t) t.GrabFocus(); else _back?.GrabFocus(); }
    public void Close() { Visible = false; Plan = null; Back?.Invoke(); }

    public void Refresh()
    {
        var me = WorldMap.PlayerAt?.Invoke();
        var reg = me is { } m ? WorldMap.RegionAt(m.x, m.z) : null;
        _about.Text = reg != null && reg.Id != "lucendra" ? WorldCodex.About(reg.Id) : "";
        if (reg != null) foreach (var lab in LabyrinthPlan.All.Where(l => l.Region == reg.Id))
            { string line = LabyrinthPlan.MapLine(lab.Id); if (line.Length > 0) _about.Text = (_about.Text.Length > 0 ? _about.Text + "\n" : "") + line; }
        _turn.Text = City ? "TURN TO THE WHOLE MAP" : "TURN TO THE CITY MAP";
        _scroll.CustomMinimumSize = new Vector2(540, City ? 170 : 380);
        if (City) _about.Text = string.Join("\n", CityLines());
        _where.Text = me == null ? "You can't see the map from here." : reg != null ? "You are in " + reg.Name + "." : "You are on the open road.";
        var mk = WorldMap.QuestMarker();
        var near = WorldMap.NearestToQuest();
        _quest.Text = mk == null ? (QuestTracker.Tracked.Length > 0 ? "Your tracked quest names no place. Ask the people in it." : "No quest tracked. Press T in the journal to track one.")
            : (mk.Exact ? $"Tracked: {mk.Label}. It's marked." : $"Tracked: {mk.Label}. Somewhere in the circle.") + (near != null ? $" Nearest stone: {near.Name}." : "");
        foreach (var b in TravelButtons) b.QueueFree();
        TravelButtons.Clear();
        foreach (var p in WorldMap.Points().Where(p => WorldMap.Lit(p) && District.Length == 0))
        {
            string why = WorldMap.Refusal(p);
            string w = why.Length == 0 ? WorldMap.Weather(p, WorldMap.Hours(p)) : "";
            string text = why.Length == 0 ? $"{p.Name}  ({WorldMap.Hours(p)} h{(w.Length > 0 ? ", " + w.ToLowerInvariant() : "")})" : $"{p.Name}  ({why})";
            var b = UiKit.MenuButton(text, new Vector2(520, 48), 18);
            b.Disabled = why.Length > 0;
            string id = p.Id;
            b.Pressed += () => Go(id);
            string codex = WorldCodex.Codex(id);
            if (codex.Length > 0) { b.FocusEntered += () => _about.Text = codex; b.MouseEntered += () => _about.Text = codex; }
            _list.AddChild(b); TravelButtons.Add(b);
        }
        RefreshClose();
        if (TravelButtons.Count == 0 && District.Length == 0) _status.Text = "Light a waystone, or walk a district of the city, to travel from here.";
        _sheet?.QueueRedraw();
    }

    /// <summary>The city in words: how much of it is lived in again, then each district and where its roots still live.</summary>
    public static List<string> CityLines()
    {
        var all = WorldMap.Districts.Select(d => (d, c: CityWorks.DistrictCount(d.Id))).Where(x => x.c.Plots > 0).ToList();
        int homes = all.Sum(x => x.c.Homes), plots = all.Sum(x => x.c.Plots), roots = all.Sum(x => x.c.Roots);
        var lines = new List<string> { $"{homes} of {plots} dead houses are lived in again. {(roots == 0 ? "No root is left alive in the city." : roots == 1 ? "One root still lives." : $"{roots} roots still live.")}" };
        foreach (var (d, c) in all)
        {
            var where = CityWorks.Blocks.Where(b => b.District == d.Id && CityWorks.PlotsClear(b.Id) < b.Plots.Count).Select(b => b.Name).ToList();
            lines.Add($"{d.Name}: {Share(c.Homes, c.Plots)}% restored. {(c.Roots == 0 ? c.Homes == c.Plots ? "Every house has somebody in it." : "The ground is clean." : $"{c.Roots} {(c.Roots == 1 ? "root" : "roots")}: {string.Join(" and ", where)}.")}");
        }
        return lines;
    }
    public static int Share(int homes, int plots) => plots == 0 ? 0 : homes * 100 / plots;

    public bool Go(string id)
    {
        if (WorldMap.Travel(id, out var why)) { Visible = false; Traveled?.Invoke(); return true; }
        _status.Text = why;
        return false;
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible) return;
        if (e.IsActionPressed("ui_cancel") && StepOut()) { GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionPressed("ui_cancel") || e.IsActionPressed(Remiris.Core.InputActions.Map)) { Close(); GetViewport().SetInputAsHandled(); }   // v9: the remappable map key
    }

    /// <summary>The drawn sheet. Map metres to pixels: the marked map (plus a margin) fills the square.</summary>
    public partial class MapSheet : Control
    {
        public MapPage Page;
        Texture2D _art;
        public bool HasArt => _art != null;
        const float CityEdge = 520f;   // the wall
        bool City => Page?.City ?? false;
        float Span => Page?.District.Length > 0 ? Frame(Page.District, Page.Street).Half : City ? CityEdge * 1.06f : WorldMap.Marked * 1.15f;
        Vector2 Mid => Page?.District.Length > 0 ? Frame(Page.District, Page.Street).Mid : Vector2.Zero;
        Vector2 ToPx(float x, float z) => new(((x - Mid.X) / Span * 0.5f + 0.5f) * Size.X, ((z - Mid.Y) / Span * 0.5f + 0.5f) * Size.Y);
        float Px(float metres) => metres / (2f * Span) * Size.X;

        public override void _Draw()
        {
            if (Page != null) Page.Draws++;
            DrawRect(new Rect2(Vector2.Zero, Size), Paper);
            if (Page?.District.Length > 0) { DrawClose(); DrawRect(new Rect2(Vector2.Zero, Size), PaperDark, false, 4f); Marks(); return; }
            if (City) { DrawCity(); DrawRect(new Rect2(Vector2.Zero, Size), PaperDark, false, 4f); Marks(); return; }
            _art ??= ResourceLoader.Exists(SheetArt) ? EngineCalls.Load<Texture2D>(SheetArt) : null;
            if (_art != null) DrawTextureRect(_art, new Rect2(Vector2.Zero, Size), false);   // the sheet spans the same +-Span square
            DrawRect(new Rect2(Vector2.Zero, Size), PaperDark, false, 4f);
            var font = UiKit.Body;
            // regions under the fog: seen and charted are inked; rumoured are dashed
            foreach (var r in WorldMap.Regions)
            {
                var st = WorldMap.StateOf(r.Id);
                if (st == WorldMap.Known.Unknown) continue;
                var c = ToPx(r.X, r.Z);
                if (st != WorldMap.Known.Rumoured && _art == null) DrawArc(c, Px(r.Radius), 0, Mathf.Tau, 48, InkC with { A = 0.6f }, 2f);
            }
            // fog of war
            int n = WorldMap.Side; float cell = WorldMap.Cell, half = WorldMap.Half;
            for (int cz = 0; cz < n; cz++)
                for (int cx = 0; cx < n; cx++)
                {
                    float x0 = cx * cell - half, z0 = cz * cell - half;
                    if (x0 + cell < -Span || x0 > Span || z0 + cell < -Span || z0 > Span) continue;
                    if (WorldMap.RevealedCell(cx, cz)) continue;
                    var a = ToPx(x0, z0); var b = ToPx(x0 + cell, z0 + cell);
                    DrawRect(new Rect2(a, b - a), Fog with { A = 0.82f });
                }
            // names over the fog, for regions you know (light ink with a dark edge, so they read on paper and on fog)
            foreach (var r in WorldMap.Regions)
            {
                var st = WorldMap.StateOf(r.Id);
                if (st == WorldMap.Known.Unknown || font == null) continue;
                var c = ToPx(r.X, r.Z);
                string name = st == WorldMap.Known.Rumoured ? r.Name + "?" : r.Name;
                var size = font.GetStringSize(name, HorizontalAlignment.Left, -1, 20);
                if (st == WorldMap.Known.Rumoured) DashedCircle(c, Px(r.Radius), Rumour);   // over the fog, so a rumour reads
                bool below = r.Id == "lucendra";
                var pos = c + new Vector2(-size.X * 0.5f, below ? Px(r.Radius) + 22f : -Px(r.Radius) - 8f);
                if (r.Id == "old_castle") pos += new Vector2(-40f, -6f);
                DrawStringOutline(font, pos, name, HorizontalAlignment.Left, -1, 20, 5, Fog);
                DrawString(font, pos, name, HorizontalAlignment.Left, -1, 20, st == WorldMap.Known.Rumoured ? Rumour : Label);
            }
            // the city and its districts
            var city = WorldMap.RegionById("lucendra");
            if (city != null) DrawCircle(ToPx(city.X, city.Z), Px(city.Radius), PaperDark);
            foreach (var d in WorldMap.Districts) DrawCircle(ToPx(d.X, d.Z), 3f, WorldMap.Lit(d) ? Lit : Unlit);
            // places you know
            foreach (var p in WorldMap.Places.Where(WorldMap.PlaceKnown))
            {
                var c = ToPx(p.X, p.Z);
                if (p.Kind == "labyrinth") DrawLabyrinth(p, c);
                else if (p.Kind == "camp") DrawLine(c - new Vector2(5, 5), c + new Vector2(5, 5), Pin, 2f);
                else DrawCircle(c, 3.5f, InkC);
            }
            // waystones
            foreach (var w in WorldMap.Waystones.Where(w => WorldMap.Lit(w) || WorldMap.Revealed(w.X, w.Z)))
            {
                var c = ToPx(w.X, w.Z);
                DrawColoredPolygon(new[] { c + new Vector2(0, -7), c + new Vector2(6, 0), c + new Vector2(0, 7), c + new Vector2(-6, 0) }, WorldMap.Lit(w) ? Lit : Unlit);
            }
            Marks();
        }

        /// <summary>The tracked quest and you, on either sheet.</summary>
        void Marks()
        {
            var mk = WorldMap.QuestMarker();
            if (mk != null && new Rect2(Vector2.Zero, Size).HasPoint(ToPx(mk.X, mk.Z)))
            {
                var c = ToPx(mk.X, mk.Z);
                if (mk.Exact) { DrawCircle(c, 7f, Pin); DrawLine(c, c + new Vector2(0, 14), Pin, 3f); }
                else DashedCircle(c, Px(mk.Radius), Pin);
            }
            // you
            if (WorldMap.PlayerAt?.Invoke() is { } me)
            {
                var c = ToPx(me.x, me.z);
                DrawColoredPolygon(new[] { c + new Vector2(0, -9), c + new Vector2(6, 7), c + new Vector2(-6, 7) }, You);
            }
        }

        static readonly Color Ash = new("#A79D8B"), Whole = new("#E3B75A"), House = new("#7A4A12"), Dead = new("#8E1F1A");
        /// <summary>Which district owns which ground: everything inside the wall that lies nearer to it than to any other.</summary>
        static List<Vector2> Cell(string id)
        {
            var me = WorldMap.Districts.First(d => d.Id == id);
            var poly = Enumerable.Range(0, 72).Select(i => Vector2.Right.Rotated(Mathf.Tau * i / 72f) * CityEdge).ToList();
            foreach (var o in WorldMap.Districts.Where(d => d.Id != id))
            {
                var mid = new Vector2(me.X + o.X, me.Z + o.Z) * 0.5f; var away = new Vector2(o.X - me.X, o.Z - me.Z).Normalized();
                var cut = new List<Vector2>();
                for (int i = 0; i < poly.Count; i++)
                {
                    var a = poly[i]; var b = poly[(i + 1) % poly.Count]; float da = (a - mid).Dot(away), db = (b - mid).Dot(away);
                    if (da <= 0f) cut.Add(a);
                    if (da < 0f != db < 0f && Mathf.Abs(da - db) > 0.001f) cut.Add(a.Lerp(b, da / (da - db)));
                }
                poly = cut;
            }
            return poly;
        }

        /// <summary>The city sheet: districts warm from ash to gold as their dead houses fill; every plot is a mark (a cross for a
        /// living root, an empty square for clean ground, a house for somebody's home). Numbers say what the colours say.</summary>
        void DrawCity()
        {
            var font = UiKit.Body;
            foreach (var d in WorldMap.Districts)
            {
                var (homes, plots, _) = CityWorks.DistrictCount(d.Id);
                var poly = Cell(d.Id).Select(q => ToPx(q.X, q.Y)).ToArray();
                if (poly.Length < 3) continue;
                DrawColoredPolygon(poly, Ash.Lerp(Whole, plots == 0 ? 0f : homes / (float)plots));
                DrawPolyline(poly.Append(poly[0]).ToArray(), InkC with { A = 0.55f }, 1.5f, true);
            }
            DrawArc(ToPx(0f, 0f), Px(CityEdge), 0f, Mathf.Tau, 96, InkC, 4f, true);
            foreach (var b in CityWorks.Blocks)
                foreach (var p in b.Plots)
                {
                    var at = new Vector2(b.X, b.Z) + new Vector2(p.X, p.Z).Rotated(-Mathf.DegToRad(b.Yaw));
                    PlotMark(ToPx(at.X, at.Y), CityWorks.PlotNow(b.Id, p.Id), CityWorks.PlotWho(b.Id, p.Id).Length > 0);
                }
            foreach (var d in WorldMap.Districts)
            {
                var (homes, plots, roots) = CityWorks.DistrictCount(d.Id);
                var c = ToPx(d.X, d.Z);
                // the words clear the marks below them; in the Ring they clear the plaza, where the player and the first pins stand
                float down = CityWorks.Blocks.Where(b => b.District == d.Id).Select(b => ToPx(b.X, b.Z) - c).Where(o => o.Y > 0f && Mathf.Abs(o.X) < 95f).Select(o => o.Y - 18f).Append(99f).Min();
                c.Y += d.Id == "lumen_ring" ? 34f : -Mathf.Max(0f, 40f - down);
                Line(font, c, d.Name, 24, InkC);
                if (plots == 0) continue;
                Line(font, c + new Vector2(0f, 20f), $"{Share(homes, plots)}% restored", 20, InkC);
                if (roots > 0) Line(font, c + new Vector2(0f, 38f), roots == 1 ? "1 root lives" : $"{roots} roots live", 20, Dead);
            }
            // the key
            float y = Size.Y - 58f;
            foreach (var (state, says) in new[] { (CityWorks.PlotState.Dead, "living root"), (CityWorks.PlotState.Cleared, "clean ground"), (CityWorks.PlotState.Standing, "home") })
            {
                PlotMark(new Vector2(14f, y - 5f), state, true);
                DrawString(font, new Vector2(27f, y), says, HorizontalAlignment.Left, -1, 19, InkC); y += 22f;
            }
        }

        void PlotMark(Vector2 c, CityWorks.PlotState st, bool lived)
        {
            if (st == CityWorks.PlotState.Dead) { foreach (float s in new[] { -1f, 1f }) DrawLine(c + new Vector2(-4f, -4f * s), c + new Vector2(4f, 4f * s), Dead, 2.6f, true); return; }
            if (st == CityWorks.PlotState.Standing && lived) { DrawColoredPolygon(new[] { c + new Vector2(-4f, 4f), c + new Vector2(-4f, -1f), c + new Vector2(0f, -6f), c + new Vector2(4f, -1f), c + new Vector2(4f, 4f) }, House); return; }
            DrawRect(new Rect2(c - new Vector2(3.5f, 3.5f), new Vector2(7f, 7f)), InkC, false, 1.5f);
        }

        void Line(Font font, Vector2 c, string text, int size, Color col)
        {
            var at = c - new Vector2(font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X * 0.5f, 0f);
            DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, size, 2, Paper with { A = 0.5f });
            foreach (float w in new[] { 0f, 0.7f }) DrawString(font, at + new Vector2(w, 0f), text, HorizontalAlignment.Left, -1, size, col);   // twice: the face is thin on colour
        }

        /// <summary>12/04: a labyrinth's square shows how far the player is in it (<see cref="LabyrinthPlan.State"/>).</summary>
        void DrawLabyrinth(WorldMap.Place p, Vector2 c)
        {
            var lab = LabyrinthPlan.ByPlace(p.Id);
            var st = lab == null ? LabyrinthPlan.State.Cleared : LabyrinthPlan.StateOf(lab.Id);
            var box = new Rect2(c - new Vector2(5, 5), new Vector2(10, 10));
            var gold = new Color("#B8862E");
            switch (st)
            {
                case LabyrinthPlan.State.Unknown or LabyrinthPlan.State.Rumoured or LabyrinthPlan.State.Found:
                    DrawRect(box, InkC, false, 1.5f); break;
                case LabyrinthPlan.State.Walked:
                    DrawRect(box, InkC, false, 1.5f); DrawRect(new Rect2(box.Position + new Vector2(0, 5), new Vector2(10, 5)), InkC); break;
                case LabyrinthPlan.State.Cleared:
                    DrawRect(box, InkC); break;
                case LabyrinthPlan.State.Proven:
                    DrawRect(box, InkC); DrawArc(c, 9f, 0f, Mathf.Tau, 24, InkC, 1.5f); break;
                case LabyrinthPlan.State.Trialled:
                    DrawRect(box, InkC); DrawRect(box.Grow(2f), gold, false, 2f); break;
                default:
                    DrawRect(box, gold); DrawRect(box.Grow(2f), InkC, false, 1.5f); break;
            }
        }

        void DashedCircle(Vector2 c, float r, Color col)
        {
            const int seg = 40;
            for (int i = 0; i < seg; i += 2)
                DrawArc(c, r, Mathf.Tau * i / seg, Mathf.Tau * (i + 1) / seg, 4, col, 2f);
        }
    }
}
