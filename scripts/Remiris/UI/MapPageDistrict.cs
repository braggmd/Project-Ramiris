using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.UI;

/// <summary>[DRAFT - Claude] 12/31. The map, two steps closer. From the city sheet the player looks at one district, and from there at
/// one of its broken streets. The ground is a plan surveyed from the city as it stands (Levels/CityPlan). On it: every plot with its
/// root or its people, where somebody waiting for a home was last seen, the packs the player has already met on these streets, and
/// the watch's bells. Beside it, in words: what the district thinks of the player, who walks it at night and what they have learnt,
/// what its people earn, and the one rule each street's roots follow.</summary>
public partial class MapPage
{
    /// <summary>The district up close ("" = the city or the world sheet).</summary>
    public string District { get; private set; } = "";
    /// <summary>The street up close ("" = its whole district).</summary>
    public string Street { get; private set; } = "";
    /// <summary>The rows of a close view: streets of the district, or what can be done about one street.</summary>
    public readonly List<Button> Rows = new();
    public Button CloserButton => _closer;
    public CityPlan Plan { get; private set; }
    Button _closer; Label _head;

    /// <summary>The one rule each street's roots follow, as somebody who has looked at it would say it.</summary>
    static string RuleOf(CityWorks.CityBlock b) => b.Rule switch
    {
        "creep" => "At dawn a living root takes back clean ground beside it if nobody has been given it.",
        "keeper" => $"One root feeds the others: {b.PlotOf(b.Heart)?.Name}. While it lives the rest knit shut when cut. Fire still kills them.",
        "crowd" => "There is one neighbour more than there are plots. Somebody will have to lodge.",
        "night" => $"The roots sink under the paving by day. They're up from {Constants.BlockRootsUp:0}:00 until {Constants.BlockRootsDown:0}:00.",
        "twin" => "Roots facing each other keep each other alive. Break both of a pair within moments.",
        "crew" => "No house goes up until every plot is given. Then they all go up in one dawn.",
        "lamp" => "In the dark these roots heal. A lit home beside one softens it, and fire kills any of them.",
        "petition" => "Nobody signs for a plot here until it suits them.",
        "deed" => $"A lender holds the deeds. Each plot costs {b.Deed} marks before anybody can have it.",
        "vigil" => "A cut root has to be watched until it dies. Walk off and it grows back.",
        _ => "Cut or burn a root and the ground is clean.",
    };

    static string OpinionOf(string d) => Deeds.Band(d) switch
    {
        "trusted" => "People here trust you.", "warm" => "People here have heard good things about you.", "wary" => "People here watch your hands.",
        "shut" => "Doors close here when you walk past.", _ => "People here don't know what to make of you.",
    } + (Deeds.OnEdge(d) ? " They're on edge after what has been done here." : "");

    public static bool PersonKnown(CityWorks.CityBlock b, CityWorks.Neighbour p) => p.District.Length == 0 || CityWorks.Found(b.Id, b.People[0].Id) || CityWorks.PlotsClear(b.Id) > 0;
    /// <summary>People without a home who were last seen in a district, as far as the player has been told.</summary>
    /// <summary>The door the lane errand under way leads to, when it is in this district.</summary>
    static Vector2? ErrandHere(string district) => WorldHome.Kit?.Lanes is { } l && GodotObject.IsInstanceValid(l) && l.ErrandDoor() is { } e && SideStreets.Errand is { } j && l.ResidentOf(j.To.Length > 0 ? j.To : j.Giver).House.District == district ? e.at : null;
    public static IEnumerable<(CityWorks.CityBlock Block, CityWorks.Neighbour Who)> SeenIn(string district) =>
        from b in CityWorks.Blocks from p in b.People
        where (p.District.Length == 0 ? b.District : p.District) == district && !CityWorks.Found(b.Id, p.Id) && !CityWorks.Here(b.Id, p.Id) && PersonKnown(b, p)
        select (b, p);
    /// <summary>Street packs the player has come across here and that still hold their ground.</summary>
    public static IEnumerable<StreetDangers.Post> PacksIn(string district) => StreetDangers.Instance is { } s && IsInstanceValid(s)
        ? s.Posts.Where(p => p.District == district && !p.Watch && p.Placed && !p.Shut && !(p.GoneWith != "" && StoryFlags.Has(p.GoneWith)) && !CityWorks.PackGone(district, p.Id)) : Enumerable.Empty<StreetDangers.Post>();

    public static List<string> DistrictLines(string id)
    {
        var (homes, plots, roots) = CityWorks.DistrictCount(id);
        var l = new List<string> { OpinionOf(id) };
        if (plots > 0) l.Add($"{Share(homes, plots)}% restored. {(roots == 0 ? "No root is left here." : roots == 1 ? "One root still lives." : $"{roots} roots still live.")}");
        if (StreetDangers.IsGuarded(id) && !Campaign.PlaceOpen(id)) l.Add("The watch turns strangers back here.");
        if (NightRules.Walked(id))
        {
            l.Add($"The watch walks these streets from {NightRules.From:0}:00 until {NightRules.To:0}:00.");
            l.AddRange(NightRules.Known(id).Select(h => $"After what they've seen, {NightRules.Learnt(h)}."));
        }
        var packs = PacksIn(id).ToList();
        if (packs.Count > 0) l.Add(packs.Count == 1 ? "You've met one pack on these streets." : $"You've met {packs.Count} packs on these streets.");
        if (DistrictPosts.Summary(id) is { Length: > 0 } work) l.Add(char.ToUpperInvariant(work[0]) + work[1..] + ".");
        var seen = SeenIn(id).ToList();
        if (seen.Count > 0) l.Add($"Last seen here: {string.Join(", ", seen.Select(s => $"{s.Who.Name} ({s.Block.Name})"))}.");
        return l;
    }

    public static List<string> StreetLines(string id)
    {
        if (CityWorks.BlockOf(id) is not { } b) return new();
        var l = new List<string> { $"{CityWorks.HomesFilled(id)} of {b.Plots.Count} houses lived in." };
        if (CityWorks.PlotsClear(id) < b.Plots.Count) l.Add(RuleOf(b));
        var here = CityWorks.AtLantern(id);
        if (here.Count > 0) l.Add("Waiting by the lantern: " + string.Join(", ", here.Select(p => p.Name)) + ".");
        var ready = b.People.Where(p => CityWorks.Found(id, p.Id) && CityWorks.PlotFor(id, p.Id).Length == 0 && !CityWorks.Lodges(id, p.Id)).ToList();
        if (ready.Count > 0) l.Add("Ready for a plot: " + string.Join(", ", ready.Select(p => p.Name)) + ".");
        foreach (var p in b.People.Where(p => !CityWorks.Found(id, p.Id) && !CityWorks.Here(id, p.Id) && PersonKnown(b, p))) l.Add($"{p.Name}, {p.Trade}: {p.Seen}.");
        return l;
    }

    /// <summary>Look at a district (or one street of it) up close.</summary>
    public bool Look(string district, string street = "")
    {
        if (WorldMap.Districts.All(d => d.Id != district) || street.Length > 0 && CityWorks.BlockOf(street)?.District != district) return false;
        City = true; District = district; Street = street; _status.Text = "";
        var (mid, half) = Frame(district, street);
        Plan = new CityPlan(mid, half);
        Refresh(); FocusRow();
        return true;
    }

    /// <summary>One sheet back out. False = there is nothing further out than this.</summary>
    public bool StepOut()
    {
        if (District.Length == 0) return false;
        if (Street.Length > 0) return Look(District);
        District = ""; Plan = null; _status.Text = ""; Refresh(); _closer.GrabFocus();
        return true;
    }

    static (Vector2 Mid, float Half) Frame(string district, string street)
    {
        if (street.Length > 0 && CityWorks.BlockOf(street) is { } s) return (new Vector2(s.X, s.Z), Mathf.Max(s.Length, s.Width) * 0.5f + 16f);
        var d = WorldMap.Districts.First(x => x.Id == district);
        var box = new Rect2(d.X - Constants.WorldDistrictRadius, d.Z - Constants.WorldDistrictRadius, Constants.WorldDistrictRadius * 2f, Constants.WorldDistrictRadius * 2f);
        foreach (var b in CityWorks.Blocks.Where(b => b.District == district)) box = box.Merge(new Rect2(b.X - 36f, b.Z - 36f, 72f, 72f));
        return (box.GetCenter(), Mathf.Max(box.Size.X, box.Size.Y) * 0.5f);
    }

    /// <summary>The district the city sheet offers to look at: the one the player stands in.</summary>
    static string NearestDistrict()
    {
        if (WorldMap.PlayerAt?.Invoke() is not { } me) return "lumen_ring";
        return WorldMap.Districts.OrderBy(d => (d.X - me.x) * (d.X - me.x) + (d.Z - me.z) * (d.Z - me.z)).First().Id;
    }
    static string NameOf(string district) => WorldMap.Districts.FirstOrDefault(d => d.Id == district)?.Name ?? district;
    /// <summary>The next one round the city, so one button walks through them all.</summary>
    static string After(string district)
    {
        var round = WorldMap.Districts.OrderBy(d => d.Id == "lumen_ring" ? -9f : Mathf.Atan2(d.Z, d.X)).Select(d => d.Id).ToList();
        return round[(round.IndexOf(district) + 1) % round.Count];
    }

    void Closer() => Look(District.Length == 0 ? NearestDistrict() : After(District));

    void FocusRow() { if (Rows.FirstOrDefault(r => !r.Disabled) is { } r) r.GrabFocus(); else if (_closer.Visible) _closer.GrabFocus(); else _back?.GrabFocus(); }

    /// <summary>The words and rows of a close view (Refresh, once the sheet is a district's).</summary>
    void RefreshClose()
    {
        foreach (var r in Rows) r.QueueFree();
        Rows.Clear();
        _closer.Visible = City && Street.Length == 0;
        _closer.Text = District.Length == 0 ? "LOOK CLOSER AT " + NameOf(NearestDistrict()).ToUpperInvariant() : "NEXT: " + NameOf(After(District)).ToUpperInvariant();
        _turn.Visible = District.Length == 0;
        _quest.Visible = District.Length == 0;
        _title.Text = District.Length == 0 ? "MAP" : Street.Length > 0 ? CityWorks.BlockOf(Street).Name.ToUpperInvariant() : NameOf(District).ToUpperInvariant();
        _head.Text = District.Length == 0 ? "TRAVEL" : Street.Length > 0 ? "" : "STREETS TO WIN BACK";
        _about.Modulate = District.Length == 0 ? UiKit.Muted : UiKit.Ink;
        if (District.Length == 0) return;
        _about.Text = string.Join("\n", Street.Length > 0 ? StreetLines(Street) : DistrictLines(District));
        _scroll.CustomMinimumSize = new Vector2(540, 250);
        if (Street.Length == 0)
            foreach (var b in CityWorks.Blocks.Where(b => b.District == District))
            {
                int roots = b.Plots.Count - CityWorks.PlotsClear(b.Id);
                Row($"{b.Name}  ({CityWorks.HomesFilled(b.Id)} of {b.Plots.Count} homes{(roots > 0 ? roots == 1 ? ", 1 root" : $", {roots} roots" : "")})", () => Look(District, b.Id));
            }
        else
        {
            string q = "q_" + Street;
            bool on = QuestTracker.Tracked == q, can = QuestLog.State(q) == "active";
            if (can) Row(on ? "You're tracking this street" : "TRACK THIS STREET", () => { QuestTracker.Track(q); Refresh(); FocusRow(); }).Disabled = on;
            Row("BACK TO " + NameOf(District).ToUpperInvariant(), () => StepOut());
        }
        if (Street.Length == 0 && WorldMap.Districts.First(d => d.Id == District) is var st && WorldMap.Lit(st))
        {
            string why = WorldMap.Refusal(st);
            Row(why.Length == 0 ? $"GO THERE  ({WorldMap.Hours(st)} h)" : $"Go there  ({why})", () => Go(st.Id)).Disabled = why.Length > 0;
        }
    }
    Button Row(string text, System.Action does)
    {
        var b = UiKit.MenuButton(text, new Vector2(520, 48), 18);
        b.Pressed += () => does();
        _list.AddChild(b); Rows.Add(b);
        return b;
    }

    public override void _Process(double delta)
    {
        if (Visible && Plan is { Done: false } p && p.Step(Rate)) _sheet.QueueRedraw();
    }
    const int Rate = 18;   // PROTOTYPE rows of the plan read a frame

    public partial class MapSheet
    {
        static readonly Color Paving = new("#D8C9A0"), Person = new("#1F5E63");

        public override void _GuiInput(InputEvent e)
        {
            if (!City || Page.Street.Length > 0 || e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } m) return;
            var at = new Vector2((m.Position.X / Size.X * 2f - 1f) * Span, (m.Position.Y / Size.Y * 2f - 1f) * Span) + Mid;
            if (Page.District.Length == 0)
            {
                if (at.Length() < CityEdge) Page.Look(WorldMap.Districts.OrderBy(d => new Vector2(d.X, d.Z).DistanceSquaredTo(at)).First().Id);
            }
            else if (CityWorks.Blocks.Where(b => b.District == Page.District).OrderBy(b => new Vector2(b.X, b.Z).DistanceSquaredTo(at)).FirstOrDefault() is { } near && new Vector2(near.X, near.Z).DistanceTo(at) < near.Length * 0.7f)
                Page.Look(Page.District, near.Id);
            AcceptEvent();
        }

        static Vector2 On(CityWorks.CityBlock b, float x, float z) => new Vector2(b.X, b.Z) + new Vector2(x, z).Rotated(-Mathf.DegToRad(b.Yaw));

        /// <summary>One district, or one street of it: the surveyed plan with what the player knows marked on it.</summary>
        void DrawClose()
        {
            var font = UiKit.Body; bool street = Page.Street.Length > 0;
            var (homes, plots, _) = CityWorks.DistrictCount(Page.District);
            DrawRect(new Rect2(Vector2.Zero, Size), Paper.Lerp(Ash.Lerp(Whole, plots == 0 ? 0f : homes / (float)plots), 0.3f));
            Neighbours();
            Paths();
            if (Page.Plan?.Picture is { } plan) DrawTextureRect(plan, new Rect2(Vector2.Zero, Size), false);
            DrawArc(ToPx(0f, 0f), Px(CityEdge), 0f, Mathf.Tau, 96, InkC, 5f, true);
            foreach (var b in CityWorks.Blocks)
                foreach (var p in b.Plots)
                {
                    var c = ToPx(On(b, p.X, p.Z).X, On(b, p.X, p.Z).Y); var now = CityWorks.PlotNow(b.Id, p.Id); string who = CityWorks.PlotWho(b.Id, p.Id);
                    DrawCircle(c, street ? 15f : 9f, Paper with { A = 0.9f });
                    DrawSetTransform(c, 0f, Vector2.One * (street ? 2.1f : 1.3f)); PlotMark(Vector2.Zero, now, who.Length > 0); DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
                    if (!street || b.Id != Page.Street) continue;
                    Tag(font, c + new Vector2(0f, 34f), who.Length > 0 && b.Person(who) is { } n ? n.Name : p.Name, 20, now == CityWorks.PlotState.Dead ? Dead : InkC);
                    if (who.Length > 0 && b.Person(who) is { } m) Tag(font, c + new Vector2(0f, 54f), now == CityWorks.PlotState.Promised ? "home at dawn" : m.Trade, 18, InkC);
                }
            foreach (var b in CityWorks.Blocks.Where(b => b.District == Page.District && CityWorks.PlotsClear(b.Id) > 0))
            {   // the lantern at the street's mouth, bright while somebody waits there
                var c = On(b, -b.Length * 0.5f + 0.8f, 0f) is var q ? ToPx(q.X, q.Y) : default; bool wait = CityWorks.AtLantern(b.Id).Count > 0;
                Lantern(c, street ? 1.8f : 1.1f, wait);
                if (street && b.Id == Page.Street) Tag(font, c + new Vector2(0f, 34f), wait ? $"{CityWorks.AtLantern(b.Id).Count} waiting" : "the lantern", 18, InkC);
            }
            var at = new List<Vector2>();   // names keep off each other
            if (!street)
                foreach (var b in CityWorks.Blocks.Where(b => b.District == Page.District)) { var c = ToPx(b.X, b.Z) + new Vector2(0f, Px(b.Width * 0.5f) + 26f); at.Add(c); Tag(font, c, b.Name, 22, InkC); }
            if (ErrandHere(Page.District) is { } door) Lantern(ToPx(door.X, door.Y), 0.9f, true);   // 12/31: the door an errand in the lanes leads to
            foreach (var (b, p) in SeenIn(Page.District))
            {
                var d = WorldMap.Districts.First(x => x.Id == Page.District);
                var w = p.District.Length == 0 ? On(b, p.X, p.Z) : new Vector2(d.X + p.X, d.Z + p.Z); var c = ToPx(w.X, w.Y);
                DrawCircle(c, 13f, Person with { A = 0.25f }); DashedCircle(c, 13f, Person);
                DrawCircle(c + new Vector2(0f, -3f), 3f, Person); DrawColoredPolygon(new[] { c + new Vector2(0f, 0f), c + new Vector2(4.5f, 8f), c + new Vector2(-4.5f, 8f) }, Person);
                var t = c + new Vector2(0f, 30f); while (at.Any(o => Mathf.Abs(o.Y - t.Y) < 18f && Mathf.Abs(o.X - t.X) < 120f)) t.Y += 18f;
                at.Add(t); Tag(font, t, p.Name, 18, Person);
            }
            if (WorldHome.Open && WorldHome.Kit is { } kit)
            {
                var back = WorldHome.Level.GlobalBasis.Inverse();
                Vector2 Flat(Vector3 v) { var q = back * (v - kit.CityCentre); return ToPx(q.X, q.Z); }
                foreach (var k in PacksIn(Page.District))
                {   // three claw marks
                    var c = Flat(k.At);
                    foreach (float s in new[] { -5f, 0f, 5f }) DrawLine(c + new Vector2(s + 3f, -8f), c + new Vector2(s - 3f, 8f), Dead, 2.6f, true);
                }
                if (NightWatch.Instance is { } w && IsInstanceValid(w))
                    foreach (var bell in w.Bells.Where(b => b.District == Page.District))
                    { var c = Flat(bell.At); DrawArc(c, 6f, Mathf.Pi, Mathf.Tau, 12, InkC, 2.4f, true); DrawLine(c + new Vector2(-8f, 1f), c + new Vector2(8f, 1f), InkC, 2.4f, true); DrawCircle(c + new Vector2(0f, 5f), 2.2f, InkC); }
            }
            at.AddRange(CityWorks.Blocks.Where(b => b.District == Page.District).SelectMany(b => b.Plots.Select(p => On(b, p.X, p.Z))).Select(q => ToPx(q.X, q.Y)));
            if (!street)
                foreach (var d in WorldMap.Districts.Where(d => d.Id != Page.District))
                {   // which way the next districts lie, at the sheet's edge
                    var o = new Vector2(d.X, d.Z) - Mid; float far = Mathf.Max(Mathf.Abs(o.X), Mathf.Abs(o.Y));
                    if (far > Span * 2.6f || !Cell(Page.District).Any(q => Cell(d.Id).Any(r => r.DistanceTo(q) < 1f))) continue;
                    var c = ToPx(Mid.X + o.X * Mathf.Min(1f, Span / far), Mid.Y + o.Y * Mathf.Min(1f, Span / far));
                    c.Y = Mathf.Clamp(c.Y, 30f, Size.Y - 12f);
                    while (at.Any(q => Mathf.Abs(q.Y - c.Y) < 24f && Mathf.Abs(q.X - c.X) < 110f)) c.Y += c.Y < Size.Y * 0.5f ? 26f : -26f;
                    at.Add(c); Tag(font, c, "to " + d.Name, 18, new Color("#6B5636"));
                }
            CloseKey(font);
        }

        /// <summary>The ground of the districts beside this one, a shade darker, with the line between them.</summary>
        void Neighbours()
        {
            foreach (var d in WorldMap.Districts.Where(d => d.Id != Page.District))
            {
                var poly = Cell(d.Id).Select(q => ToPx(q.X, q.Y)).ToArray();
                if (poly.Length > 2) DrawColoredPolygon(poly, new Color("#B7A67F") with { A = 0.5f });
            }
            var own = Cell(Page.District).Select(q => ToPx(q.X, q.Y)).ToArray();
            if (own.Length > 2) DrawPolyline(own.Append(own[0]).ToArray(), InkC with { A = 0.35f }, 2f, true);
        }

        void Paths()
        {
            float wide = Px(Constants.WorldStreetHalf * 2f - 2f);
            foreach (var q in CityWorks.Quarters.Where(q => q.Street != null)) for (int i = 0; i + 1 < q.Street.Count; i++) DrawLine(ToPx(q.Street[i].X, q.Street[i].Y), ToPx(q.Street[i + 1].X, q.Street[i + 1].Y), Paving, wide, true);
            if (!WorldHome.Open || WorldHome.Kit is not { } kit) return;
            var back = WorldHome.Level.GlobalBasis.Inverse();
            foreach (var path in kit.HeartStreetPaths.Values)
            {
                var px = path.Select(v => back * (v - kit.CityCentre)).Select(v => ToPx(v.X, v.Z)).ToArray();
                if (px.Length > 1) DrawPolyline(px, Paving, wide, true);
            }
        }

        void Lantern(Vector2 c, float k, bool lit)
        {
            if (lit) DrawCircle(c, 11f * k, new Color("#F2B63C") with { A = 0.35f });
            DrawRect(new Rect2(c + new Vector2(-4f, -4f) * k, new Vector2(8f, 9f) * k), lit ? new Color("#F2B63C") : Paper);
            DrawRect(new Rect2(c + new Vector2(-4f, -4f) * k, new Vector2(8f, 9f) * k), InkC, false, 1.6f);
            DrawArc(c + new Vector2(0f, -4f) * k, 3f * k, Mathf.Pi, Mathf.Tau, 10, InkC, 1.6f, true);
        }

        void CloseKey(Font font)
        {
            var rows = new List<(string, System.Action<Vector2>)>
            {
                ("living root", c => PlotMark(c, CityWorks.PlotState.Dead, true)), ("clean ground", c => PlotMark(c, CityWorks.PlotState.Cleared, true)), ("home", c => PlotMark(c, CityWorks.PlotState.Standing, true)),
            };
            if (CityWorks.Blocks.Any(b => b.District == Page.District && CityWorks.AtLantern(b.Id).Count > 0)) rows.Add(("waiting at a lantern", c => Lantern(c, 0.9f, true)));
            if (Page.Street.Length == 0 && SeenIn(Page.District).Any()) rows.Add(("looking for a home", c => { DrawCircle(c + new Vector2(0f, -3f), 2.6f, Person); DrawColoredPolygon(new[] { c, c + new Vector2(4f, 7f), c + new Vector2(-4f, 7f) }, Person); }));
            if (Page.Street.Length == 0 && ErrandHere(Page.District) != null) rows.Add(("your errand's door", c => Lantern(c, 0.9f, true)));
            if (Page.Street.Length == 0 && PacksIn(Page.District).Any()) rows.Add(("a pack you've met", c => { foreach (float s in new[] { -4f, 0f, 4f }) DrawLine(c + new Vector2(s + 2f, -5f), c + new Vector2(s - 2f, 5f), Dead, 2f, true); }));
            if (Page.Street.Length == 0 && NightWatch.Instance is { } w && IsInstanceValid(w) && w.Bells.Any(b => b.District == Page.District)) rows.Add(("the watch's bell", c => { DrawArc(c, 5f, Mathf.Pi, Mathf.Tau, 12, InkC, 2f, true); DrawLine(c + new Vector2(-6f, 1f), c + new Vector2(6f, 1f), InkC, 2f, true); }));
            // in the corner that hides none of the district's own plots
            var box = new Vector2(196f, rows.Count * 22f + 14f);
            var marks = CityWorks.Blocks.Where(b => b.District == Page.District).SelectMany(b => b.Plots.Select(p => On(b, p.X, p.Z)).Append(new Vector2(b.X, b.Z))).Select(q => ToPx(q.X, q.Y)).ToList();
            var from = new[] { new Vector2(4f, Size.Y - box.Y - 4f), new Vector2(Size.X - box.X - 4f, Size.Y - box.Y - 4f), new Vector2(4f, 4f), new Vector2(Size.X - box.X - 4f, 4f) }
                .OrderBy(k => marks.Count(m => new Rect2(k, box).Grow(24f).HasPoint(m))).First();
            DrawRect(new Rect2(from, box), Paper with { A = 0.88f });
            float y = from.Y + 23f;
            foreach (var (says, mark) in rows) { mark(from + new Vector2(13f, y - from.Y - 6f)); DrawString(font, new Vector2(from.X + 28f, y), says, HorizontalAlignment.Left, -1, 19, InkC); y += 22f; }
        }

        /// <summary>A name on a scrap of paper, so it reads over roofs.</summary>
        void Tag(Font font, Vector2 c, string text, int size, Color col)
        {
            float w = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
            c.X = Mathf.Clamp(c.X, w * 0.5f + 10f, Size.X - w * 0.5f - 10f); c.Y = Mathf.Clamp(c.Y, size + 4f, Size.Y - 8f);
            DrawRect(new Rect2(c.X - w * 0.5f - 5f, c.Y - size * 0.85f, w + 10f, size * 1.15f), Paper with { A = 0.82f });
            Line(font, c, text, size, col);
        }
    }
}
