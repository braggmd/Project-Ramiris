using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31. The day of whoever lives in a lane house (words in data/world/lane_homes.json, "day"). In the morning they
/// go down the lane to their district's nearest small square, at noon they eat at its food cart, and in the afternoon they shop at its counter. The
/// carts only stand once the player has brought people back (CityWorks.DistrictStage), so a dead district keeps its people at their
/// doors and a full one has them out three times. Where somebody is follows from the clock alone, seen or unseen. An errand of the
/// player's with them, rain or a fright sends them home.</summary>
public partial class SideStreets
{
    /// <summary>One walk of the day: when they get there, how long they stay and what for (morning, noon, trade).</summary>
    public sealed record Trip(string Kind, float There, float Stay, List<Vector3> Way, float Length)
    {
        public float Walk => Length / Constants.LaneFolkWalk * Constants.ClockMinutesPerSecond / 60f;
        public float From => There - Walk;
        public float To => There + Stay + Walk;
        /// <summary>How far along the way somebody is at an hour, in metres.</summary>
        public float Along(float h) => Length * (h < There ? (h - From) / Walk : h < There + Stay ? 1f : (To - h) / Walk);
        public bool Back(float h) => h >= There + Stay;
    }
    public static bool DayOff => OS.GetCmdlineUserArgs().Contains("--no-lane-day");
    /// <summary>For tests that need everybody at their own door.</summary>
    public static bool DayHeld;
    static readonly Dictionary<string, (List<Vector3> way, float len)> _dayWays = new(); static readonly Dictionary<(string id, int carts), List<Trip>> _days = new();
    /// <summary>Works out everybody's ways while the city loads, so nobody pays for them on the street.</summary>
    static void PlanDays() { if (!DayOff) foreach (var h in HomeDefs.Concat(Families_.Select(f => f.Def))) for (int stage = 0; stage < 4; stage++) DayOf(h.Id, stage); }

    // ------------------------------------------------------------------ the way to the square
    /// <summary>The small square somebody goes to: the nearest one of their own district by the lanes.</summary>
    public static Spot SquareOf(string id) => RouteOf(id).Square;
    static readonly Dictionary<string, (Spot Square, List<Vector2> Way)> _routes = new();
    static (Spot Square, List<Vector2> Way) RouteOf(string id)
    {
        if (_routes.TryGetValue(id, out var known)) return known;
        var def = DefOf(id); var house = Houses[def.House]; var door = OpenFrame(house) * new Vector3(1.35f, 0f, 5.75f); var (lane, seg, at) = NearestLane(new(door.X, door.Z));
        // the lanes as a net: points that lie together are one crossing
        var pts = new List<Vector2>(); var next = new List<List<int>>(); int Id(Vector2 p) { int i = pts.FindIndex(q => q.DistanceTo(p) < 0.6f); if (i < 0) { i = pts.Count; pts.Add(p); next.Add(new()); } return i; }
        foreach (var l in Lanes) for (int i = 0; i + 1 < l.Points.Count; i++) { int a = Id(l.Points[i]), b = Id(l.Points[i + 1]); next[a].Add(b); next[b].Add(a); }
        var far = Enumerable.Repeat(float.MaxValue, pts.Count).ToArray(); var from = Enumerable.Repeat(-1, pts.Count).ToArray(); var open = new PriorityQueue<int, float>();
        foreach (int e in new[] { Id(lane.Points[seg]), Id(lane.Points[seg + 1]) }) { float d = pts[e].DistanceTo(at); if (d < far[e]) { far[e] = d; open.Enqueue(e, d); } }
        while (open.TryDequeue(out int u, out float du)) { if (du > far[u]) continue; foreach (int v in next[u]) { float d = du + pts[u].DistanceTo(pts[v]); if (d < far[v]) { far[v] = d; from[v] = u; open.Enqueue(v, d); } } }
        (Spot, List<Vector2>) best = (null, null); float near = float.MaxValue;
        var one = Tales.FirstOrDefault(t => t.Fam == id) is { } tale ? RouteOf(tale.Lane).Square : null;   // whoever has a story with a neighbour goes where that neighbour goes
        foreach (var q in Squares.Where(q => one != null ? q == one : q.District == house.District)) for (int i = 0; i < pts.Count; i++)
            {
                if (far[i] >= near || pts[i].DistanceTo(new(q.X, q.Z)) > SquareR + 1f) continue;
                near = far[i]; var way = new List<Vector2>(); for (int u = i; u >= 0; u = from[u]) way.Add(pts[u]); way.Add(at); way.Reverse(); best = (q, way);
            }
        return _routes[id] = best;
    }
    static float MiddleOf(string kind) => kind switch { "fountain" => 2.3f, "tree" => 1.7f, "beds" => 3f, "well" => 1.25f, "oven" => 1.7f, "trough" => 1.7f, "awnings" => 0.2f, "clock" => 0.75f, "crystal" => 1.6f, "statue" => 1.2f, "board" => 0.6f, _ => 1.5f };

    /// <summary>From the door to the middle of the square (cart -1), its food cart (0) or its counter (1), in city metres.</summary>
    public static List<Vector3> WayToSquare(string id, int cart)
    {
        var (q, lane) = RouteOf(id); if (q == null) return new(); var def = DefOf(id); var house = Houses[def.House]; var mid = new Vector2(q.X, q.Z);
        var way = new List<Vector3> { OpenFrame(house) * new Vector3(1.35f, Floor, house.District == "lumen_ring" ? 6.7f : 5.75f) }; var last = lane[0];
        for (int i = 0; i < lane.Count; i++)
        {
            var p = lane[i]; if (p.DistanceTo(mid) < SquareR + 1f) break;
            if (i > 0 && i + 1 < lane.Count && Squares.FirstOrDefault(x => x != q && p.DistanceTo(new(x.X, x.Z)) < SquareR + 1f) is { } by) { var c = new Vector2(by.X, by.Z); way.Add(OnRim(by, (last - c).Angle(), SquareR * 0.95f) with { Y = 0.23f }); way.AddRange(Round(by, (last - c).Angle(), (lane[i + 1] - c).Angle())); way.Add(OnRim(by, (lane[i + 1] - c).Angle(), SquareR * 0.95f) with { Y = 0.23f }); }
            else way.Add(new(p.X, Floor, p.Y));
            last = p;
        }
        // round the middle, never through it; two neighbours stand side by side
        var fam = FamilyBy(id); float side = fam != null ? FamilySide(fam) : HomeDefs.Where(h => Houses[h.House].District == house.District).TakeWhile(h => h.Id != id).Count() % 2 == 0 ? -1f : 1f, a = (last - mid).Angle(), to = cart < 0 ? a + side * (fam != null ? 0.95f : 0.5f) : CartAngle(q, cart) + side * (fam != null ? 0.28f : 0.11f);
        way.Add(OnRim(q, a, SquareR * 0.95f) with { Y = 0.23f }); way.AddRange(Round(q, a, to));
        way.Add(OnRim(q, to, cart < 0 ? MiddleOf(q.Kind) + (fam != null ? 1.5f : 0.6f) : CartR - 1.15f) with { Y = 0.23f }); return way;
    }

    static IEnumerable<Vector3> Round(Spot q, float a, float to)
    {
        float turn = Mathf.AngleDifference(a, to); int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(turn) / 0.35f));
        for (int i = 0; i <= steps; i++) yield return OnRim(q, a + turn * i / steps, SquareR * 0.46f) with { Y = 0.23f };
    }

    static (List<Vector3> way, float len) DayWay(string id, int cart)
    {
        string k = id + cart; if (_dayWays.TryGetValue(k, out var w)) return w;
        var way = WayToSquare(id, cart); float len = 0f; for (int i = 0; i + 1 < way.Count; i++) len += Flat(way[i], way[i + 1]);
        return _dayWays[k] = (way, len);
    }
    static Vector3 AtLength(List<Vector3> way, float u, out Vector3 ahead)
    {
        for (int i = 0; i + 1 < way.Count; i++) { float leg = Flat(way[i], way[i + 1]); if (u <= leg || i + 2 == way.Count) { ahead = way[i + 1] - way[i]; return way[i].Lerp(way[i + 1], leg < 0.001f ? 1f : Mathf.Clamp(u / leg, 0f, 1f)); } u -= leg; }
        ahead = Vector3.Forward; return way.Count > 0 ? way[0] : Vector3.Zero;
    }

    // ------------------------------------------------------------------ the plan of a day
    /// <summary>Everything somebody goes out for on a dry day, with their district at a stage.</summary>
    public static List<Trip> DayOf(string id, int stage)
    {
        if (_days.TryGetValue((id, CartsAt(stage)), out var known)) return known;
        var day = _days[(id, CartsAt(stage))] = new List<Trip>(); if (RouteOf(id).Square == null) return day; int carts = CartsAt(stage);
        void Add(string kind, float there, int cart)
        {
            var (way, len) = DayWay(id, cart); var t = new Trip(kind, there, Constants.LaneTripStay, way, len);
            if (t.From >= Wake + 0.3f && t.To <= Constants.SitFrom - 0.05f && (day.Count == 0 || t.From >= day[^1].To + 0.1f)) day.Add(t);
        }
        if (FamilyBy(id) is { } fam)
        {   // 12/31: the first family of a district comes for its dinner, the second for water and, once there is one, the counter
            if (fam.Stage == 1 || DayWay(id, -1).len > Constants.LaneTripFar) { if (carts >= 1) Add("noon", Constants.LaneTripNoon, 0); return day; }
            Add("morning", Constants.LaneTripMorning, -1); if (carts >= 2) Add("trade", Constants.LaneTripTrade, 1); return day;
        }
        bool distant = DayWay(id, -1).len > Constants.LaneTripFar;   // a long way off: one walk a day, at noon
        if (!distant) Add("morning", Constants.LaneTripMorning, -1);
        if (carts >= 1) Add("noon", Constants.LaneTripNoon, 0); else if (distant) Add("morning", Constants.LaneTripNoon, -1);
        if (carts >= 2) Add("trade", Constants.LaneTripTrade, 1);
        return day;
    }

    static readonly Dictionary<Trip, Trip> _longNoons = new();
    /// <summary>What somebody is out for now, or null: they are at home.</summary>
    public static Trip TripOf(string id)
    {
        if (DayOff || DayHeld || Off || Wet || Errand is { } e && (e.Giver == id || e.To == id)) return null; var def = DefOf(id); if (FamilyBy(id) != null && (Empty(def.House) || MovingIn(def.House))) return null;
        float h = CityClock.Hour; if (h < Wake || h > Constants.SitFrom) return null;
        var day = DayOf(id, CityWorks.DistrictStage(Houses[def.House].District));
        if (Telling(id) && day.FindIndex(t => t.Kind == "noon") is >= 0 and var noon)
        {   // 1/1: two with a story to tell sit over their dinner till well into the afternoon, and leave the shopping for another day
            if (!_longNoons.TryGetValue(day[noon], out var sit)) _longNoons[day[noon]] = sit = day[noon] with { Stay = Mathf.Max(day[noon].Stay, Mathf.Min(Constants.TaleStay, Constants.SitFrom - 0.05f - day[noon].There - day[noon].Walk)) };
            if (h >= sit.From) return h < sit.To ? sit : null;
        }
        foreach (var t in day) if (h >= t.From && h < t.To) return t;
        return null;
    }

    // ------------------------------------------------------------------ on the way
    /// <summary>Somebody out on a walk of the day: a lane neighbour, or somebody from a rebuilt block (SideStreetsBlockDay.cs).</summary>
    public class Stroller
    {
        public Node3D Body, Thing; public Vector3 Pos; public Trip Out; public float Along, Hold, WalkT; public string Has = ""; public bool Walking; public int Said; public Stroller With; public float Call;   // Call: seconds left of calling out to somebody; With: who they are talking to
       
        public string Job = "", District = "", Label = ""; public int Seed; public Spot Square;
    }

    /// <summary>Moves somebody who is out. True: they are, and nothing at the house concerns them.</summary>
    bool DayTick(Resident r, float d, Vector3 me)
    {
        var plan = TripOf(r.Def.Id); if (plan != null && Scared(r.Out == null ? r.Frame.Origin : r.Pos)) plan = null;
        if (r.Out == null)
        {
            if (plan == null || Within(r, me)) return false;
            if (r.Body == null) { r.Out = plan; r.Along = plan.Along(CityClock.Hour); r.At = "trip"; r.Way.Clear(); }
            else if (r.At == "door" && r.Way.Count == 0) { r.Out = plan; r.Along = 0f; r.At = "trip"; }
            else { if (r.Way.Count == 0) Send(r, "door"); return false; }
        }
        if (Stroll(r, plan, d, me)) return true;
        if (r.Body == null) { r.At = ""; return false; }
        r.At = "door"; r.Way.Clear(); r.Pos = StandAt(r, "door"); r.Pause = 20f; Carry(r, "", false); return false;
    }

    /// <summary>One step of a walk under way. False: it is over, seen (they have a body) or unseen.</summary>
    bool Stroll(Stroller r, Trip plan, float d, Vector3 me)
    {
        bool same = plan != null && plan.Way == r.Out.Way; float hour = CityClock.Hour, goal = same ? Mathf.Clamp(plan.Along(hour), 0f, r.Out.Length) : 0f, was = r.Along;
        r.Pos = AtLength(r.Out.Way, r.Along, out _); bool near = Flat(r.Pos, me) < Constants.LaneFolkSee * (r.Body == null ? 1f : 1.15f);
        if (r.Body != null && !near) Undress(r);
        if (r.Body == null)
        {   // nobody sees them: they are where the hour says
            r.Along = goal; r.Pos = AtLength(r.Out.Way, r.Along, out var way0); if (!same) { r.Out = null; return false; }
            string job = CrowdLooks.OffWork(r.Job); if (Flat(r.Pos, me) >= Constants.LaneFolkSee || !LivingBodies.FolkReady(job, r.District, r.Seed)) return true;
            r.Body = Dressed(job, r.District, r.Seed, r.Label); if (r is Resident at) at.Sit = 0f; Turn(r.Body, plan.Back(hour) ? -way0 : way0, 99f); was = r.Along;
        }
        r.Hold = Mathf.Max(0f, r.Hold - d); float behind = Mathf.Abs(goal - r.Along);
        if (r.Hold <= 0f) r.Along = Mathf.MoveToward(r.Along, goal, Constants.LaneFolkWalk * d * (!same ? 1.7f : behind > 3f ? 1.4f : 1f));
        bool walks = Mathf.Abs(r.Along - was) > 0.0005f; r.WalkT = walks ? 0.35f : Mathf.Max(0f, r.WalkT - d); r.Walking = r.WalkT > 0f;   // the clock steps by the minute: no stop between two of them
        r.Pos = AtLength(r.Out.Way, r.Along, out var ahead); r.Body.Position = r.Pos; r.Body.Visible = true; bool there = r.Along >= r.Out.Length - 0.05f, talks = r.Hold > 0f || !r.Walking && Flat(r.Pos, me) < 3f;
        Turn(r.Body, talks ? (r.With?.Pos ?? me) - r.Pos : r.Along < was ? -ahead : ahead, d * 6f); r.Call = Mathf.Max(0f, r.Call - d); Show(r.Body, r.Walking ? "walk" : r.Call > 0f ? "shout" : there && !talks && r.Out.Kind == "morning" && Carried(r) == "bucket" ? "work" : "idle");
        Carry(r, Carried(r), same && plan.Back(hour) || !same && r.Along < r.Out.Length * 0.99f);
        if (!same && r.Along <= 0.01f) { r.Out = null; return false; }
        return true;
    }

    void Undress(Stroller r) { r.Body.QueueFree(); r.Body = null; r.Thing = null; r.Has = ""; }

    /// <summary>What they carry on this walk: a bucket both ways where there is water, what they bought on the way home.</summary>
    static string Carried(Stroller r) => r.Out == null ? "" : r.Out.Kind switch { "noon" => "parcel", "trade" => "basket", _ => r.Square?.Kind is "well" or "fountain" or "trough" ? "bucket" : "" };
    void Carry(Stroller r, string thing, bool back)
    {
        string has = thing is "" or "bucket" or "basket" ? thing : back ? thing : ""; if (r.Has == has) return; r.Has = has; r.Thing?.QueueFree(); r.Thing = null; if (has.Length == 0) return;
        var n = new Node3D { Name = "Carried" }; r.Body.AddChild(n); ProxyArt.Mark(n); n.Position = has == "parcel" ? new(0f, 1.02f, 0.3f) : new(0.4f, has == "bucket" ? 0.38f : 0.42f, 0.06f); var m = new Mason(3); BlockLook.LaneThing(m, has); m.Build(n, 60f); r.Thing = n;
    }

    // ------------------------------------------------------------------ what they say
    /// <summary>The next thing somebody says: about where they are going, else about the state of their street first, else one of their own lines.</summary>
    string LineOf(Resident r)
    {
        if (TaleWord(r) is { Length: > 0 } word) return word;
        int n = r.Said++; if (r.Out != null && n % 2 == 0 && r.Def.Day.TryGetValue(r.Out.Kind, out var go)) return go;
        int stage = CityWorks.DistrictStage(r.House.District); if (r.Fam is { } fam) return MovingIn(r.Def.House) && n == 0 ? fam.Moving : fam.Lines[Mathf.Max(0, n - (MovingIn(r.Def.House) ? 1 : 0)) % fam.Lines.Length];
        string street = stage == 0 ? "before" : stage >= 3 ? "full" : ""; var own = r.Def.Lines.ToList(); if (street.Length > 0 && r.Def.Day.TryGetValue(street, out var s)) own.Insert(0, s);
        return own[(r.Out != null ? n / 2 : n) % own.Count];
    }
    Resident OutNear(Vector3 me) => Lived_.FirstOrDefault(r => r.Out != null && Flat(Door(r), me) < 2.2f);
}
