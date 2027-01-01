using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Art;
using Remiris.City;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.UI;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31. The people of the side streets (data/world/side_streets_life.json). Each yard has somebody at its
/// trade for the hours that trade keeps, a second pair of hands once the district is half rebuilt, and nobody at night. They come
/// in by the lane and go home by it. A small square gets a food cart when its district's first people are back, and a second cart
/// with the district's counter when every house is lived in. Only the few nearest the player have bodies. What happens in the
/// lanes themselves is in SideStreetsMoments.cs.</summary>
public partial class SideStreets
{
    public const string LifePath = "res://data/world/side_streets_life.json";
    public sealed record YardJob(string Kind, string Job, string Who, float From, float To, bool Rain, string[] Lines);
    public sealed record SquareFood(string Food, float From, float To, string[] Lines);
    public static readonly Dictionary<string, YardJob> YardJobs = new();
    public static readonly Dictionary<string, SquareFood> Foods = new();
    public static readonly Dictionary<string, string> LifeSays = new();
    static bool _lifeRead;

    public static List<string> LoadLife(bool again = false)
    {
        var errs = new List<string>(); if (_lifeRead && !again) return errs;
        _lifeRead = true; YardJobs.Clear(); Foods.Clear(); LifeSays.Clear(); MomentKinds.Clear();
        if (!FileAccess.FileExists(LifePath)) { errs.Add(LifePath + " not found"); return errs; }
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(LifePath)); var r = doc.RootElement;
        static string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.GetString() : ""; static string[] L(JsonElement e) => e.GetProperty("lines").EnumerateArray().Select(x => x.GetString()).ToArray();
        foreach (var y in r.GetProperty("yards").EnumerateObject()) YardJobs[y.Name] = new(y.Name, S(y.Value, "job"), S(y.Value, "who"), y.Value.GetProperty("from").GetSingle(), y.Value.GetProperty("to").GetSingle(), y.Value.GetProperty("rain").GetBoolean(), L(y.Value));
        foreach (var q in r.GetProperty("squares").EnumerateObject()) Foods[q.Name] = new(S(q.Value, "food"), q.Value.GetProperty("from").GetSingle(), q.Value.GetProperty("to").GetSingle(), L(q.Value));
        foreach (var s in r.GetProperty("says").EnumerateObject()) LifeSays[s.Name] = s.Value.GetString();
        foreach (var m in r.GetProperty("moments").EnumerateObject())
            MomentKinds[m.Name] = new(m.Name, S(m.Value, "job"), S(m.Value, "who"), S(m.Value, "call"), S(m.Value, "left"), S(m.Value, "done"), S(m.Value, "prompt"), S(m.Value, "wait"), m.Value.GetProperty("marks").GetInt32(), m.Value.GetProperty("when")[0].GetSingle(), m.Value.GetProperty("when")[1].GetSingle());
        Load();
        foreach (var k in Yards.Select(y => y.Kind).Distinct().Where(k => !YardJobs.ContainsKey(k))) errs.Add("nobody works in a yard of " + k);
        foreach (var d in Squares.Select(q => q.District).Distinct().Where(d => !Foods.ContainsKey(d))) errs.Add("nothing is cooked on the squares of " + d);
        return errs;
    }

    /// <summary>Is an hour inside from..to, where to may run past midnight (25 = one in the night)?</summary>
    public static bool Open(float hour, float from, float to) => hour >= from && hour < to || hour + 24f < to;

    public sealed class Worker
    {
        public string Id = "", Who = "", Job = "", District = "", State = "work";   // coming, work, leaving
        public string[] Lines = Array.Empty<string>(); public int Yard = -1, House = -1, Field = -1, Slot, Seed; public bool Named; public Spot Square;
        public Node3D Body; public Vector3 Pos, Face; public readonly Queue<Vector3> Way = new(); public float Pause; public bool Walking; public int Said;
        internal Vector3[] Stands = Array.Empty<Vector3>(); internal int At;
        public bool Seller => Square != null;
    }
    public readonly List<Worker> People = new();
    readonly HashSet<string> _seen = new(); readonly Dictionary<int, Node3D> _hens = new();
    float _lifeT; Node3D _folk; string _prompt = "";
    public string LifePrompt => _prompt;
    const float Floor = 0.215f;

    static SideStreets _standing;
    /// <summary>Is a place in the world inside somebody's yard?</summary>
    public static bool InYard(Vector3 global)
    {
        if (_standing == null || !IsInstanceValid(_standing) || !_standing.IsInsideTree()) return false; var l = _standing.ToLocal(global); if (Mathf.Abs(l.Y) > 4f) return false;
        foreach (var y in Yards)
        {
            float dx = l.X - y.X, dz = l.Z - y.Z; if (dx * dx + dz * dz > 120f) continue; float a = Mathf.DegToRad(y.Yaw), s = Mathf.Sin(a), c = Mathf.Cos(a);
            if (Mathf.Abs(dx * c - dz * s) < y.W * 0.5f && Mathf.Abs(dx * s + dz * c) < y.D * 0.5f) return true;
        }
        return false;
    }

    // ------------------------------------------------------------------ where they stand
    static Transform3D FrameOf(Box y) => new(new Basis(Vector3.Up, Mathf.DegToRad(y.Yaw)), new Vector3(y.X, 0f, y.Z));
    /// <summary>The places a yard's work is done at, in the yard's own frame (its gate toward +Z).</summary>
    static Vector3[] StandsOf(Box y, int slot)
    {
        float w = y.W, b = -y.D * 0.5f + YardIn, u = w * 0.24f;
        if (y.Kind == "washing") { float z = (slot == 0 ? 0.22f : -0.15f) * y.D + 0.65f; return new Vector3[] { new(-u, Floor, z), new(u, Floor, z) }; }
        if (y.Kind is "beds" or "herbs") { float z = b + (slot == 0 || y.Kind == "herbs" && y.D < 11f ? 2.05f : 4.15f); return new Vector3[] { new(-u, Floor, z), new(0f, Floor, z), new(u, Floor, z) }; }
        if (y.Kind == "statue") return slot == 0 ? new Vector3[] { new(0f, Floor, 0.75f), new(1.6f, Floor, -0.8f) } : new Vector3[] { new(-u, Floor, b + 2.05f), new(u, Floor, b + 2.05f) };
        float back = b + y.Kind switch { "carts" or "hens" => 3.1f, "timber" => 2.8f, _ => 2.2f };
        return slot == 0 ? new Vector3[] { new(-u, Floor, back), new(u * 0.2f, Floor, back) } : new Vector3[] { new(u, Floor, back), new(u * 0.6f, Floor, y.D * 0.18f) };
    }
    const float YardIn = BlockLook.YardThick;

    /// <summary>From a stand out through the gate, clear of what fills the yard.</summary>
    static IEnumerable<Vector3> OutOf(Box y, Vector3 from)
    {
        float side = y.W * 0.5f - 0.65f, z = y.D * 0.5f; if (from.X < 0f) side = -side;
        if (y.Kind is "beds" or "herbs" or "washing" or "statue") { yield return new(side, Floor, from.Z); yield return new(side, Floor, z - 1.1f); }
        yield return new(0f, Floor, z - 1.1f); yield return new(0f, Floor, z + 2.2f);
    }

    /// <summary>For the tests: a yard's stands and ways home, in city metres.</summary>
    public static Vector3[] StandsIn(int yard, int slot) => StandsOf(Yards[yard], slot).Select(p => FrameOf(Yards[yard]) * p).ToArray();
    public static List<Vector3> HomeFrom(int yard, int slot, bool far) { var way = WayHome(Yards[yard], StandsOf(Yards[yard], slot)[^1], far); way.Insert(0, StandsIn(yard, slot)[^1]); return way; }

    static (Lane lane, int seg, Vector2 at) NearestLane(Vector2 p)
    {
        (Lane, int, Vector2) best = default; float far = float.MaxValue;
        foreach (var l in Lanes) for (int i = 0; i + 1 < l.Points.Count; i++)
            {
                var q = Geometry2D.GetClosestPointToSegment(p, l.Points[i], l.Points[i + 1]); float d = q.DistanceSquaredTo(p);
                if (d < far) { far = d; best = (l, i, q); }
            }
        return best;
    }

    /// <summary>The way home from a yard, in city metres: the gate, the lane, and along it to one end.</summary>
    static List<Vector3> WayHome(Box y, Vector3 from, bool far)
    {
        var f = FrameOf(y); var way = OutOf(y, from).Select(p => f * p).ToList(); var g = way[^1];
        var (l, seg, at) = NearestLane(new(g.X, g.Z)); way.Add(new(at.X, Floor, at.Y));
        if (far) for (int i = seg + 1; i < l.Points.Count; i++) way.Add(new(l.Points[i].X, Floor, l.Points[i].Y)); else for (int i = seg; i >= 0; i--) way.Add(new(l.Points[i].X, Floor, l.Points[i].Y));
        return way;
    }

    // ------------------------------------------------------------------ the carts on a square
    /// <summary>Where a square's cart stands (0 the food, 1 the counter): on the rim, as far from the lanes' mouths and the seats as it gets.</summary>
    public static float CartAngle(Spot q, int n)
    {
        var mid = new Vector2(q.X, q.Z); var mouths = new List<float>();
        foreach (var l in Lanes) for (int i = 0; i < l.Points.Count; i++) if (l.Points[i].DistanceTo(mid) < SquareR + 1f)
                {
                    if (i > 0) mouths.Add((l.Points[i - 1] - mid).Angle()); if (i + 1 < l.Points.Count) mouths.Add((l.Points[i + 1] - mid).Angle());
                }
        for (int i = 0; i < 4; i++) mouths.Add(i * Mathf.Pi * 0.5f + 0.5f);   // the lamps and seats (Art/BlockLookYards.Square)
        float Room(float a, List<float> from) => from.Count == 0 ? Mathf.Pi : from.Min(m => Mathf.Abs(Mathf.AngleDifference(a, m)));
        var turns = Enumerable.Range(0, 48).Select(i => i * Mathf.Tau / 48f).ToList();
        float first = turns.MaxBy(a => Room(a, mouths)); if (n == 0) return first;
        mouths.Add(first); return turns.MaxBy(a => Room(a, mouths));
    }
    static Vector3 OnRim(Spot q, float a, float r) => new(q.X + Mathf.Cos(a) * r, 0f, q.Z + Mathf.Sin(a) * r);
    public static Vector3 CartAt(Spot q, int n) => OnRim(q, CartAngle(q, n), CartR);
    const float CartR = 6.6f;
    public static int CartsAt(int stage) => stage >= 3 ? 2 : stage >= 1 ? 1 : 0;

    void Carts(Mason m, Spot q, Node3D look, int stage)
    {
        for (int i = 0; i < CartsAt(stage); i++)
        {
            float a = CartAngle(q, i); var at = new Transform3D(new Basis(Vector3.Up, Mathf.Pi * 0.5f - a), new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * CartR);
            int no = i; m.Frame(at, () => BlockLook.Cart(m, BlockLook.Of(q.District), no == 0));   // +Z away from the middle: whoever sells stands there and looks in
            var body = new StaticBody3D { Name = "Cart_" + i }; look.AddChild(body); body.Transform = at;
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(2f, 1.2f, 1f) }, Position = Vector3.Up * 0.8f });
        }
    }

    // ------------------------------------------------------------------ who is about
    static bool Wet => Weather.Active && Weather.Now is (WeatherKind.Rain or WeatherKind.Storm or WeatherKind.Snow or WeatherKind.HeavySnow or WeatherKind.Blizzard or WeatherKind.Sleet);

    /// <summary>The people wanted near a place now, nearest first.</summary>
    IEnumerable<(string id, float d, Func<Worker> make)> Wanted(Vector3 me)
    {
        float h = CityClock.Hour; bool wet = Wet; var flat = new Vector2(me.X, me.Z);
        for (int i = 0; i < Yards.Count; i++)
        {
            var y = Yards[i]; float d = new Vector2(y.X, y.Z).DistanceTo(flat); if (d > Constants.LaneFolkSee) continue;
            var j = YardJobs[y.Kind]; if (!Open(h, j.From, j.To) || wet && !j.Rain) continue;
            int stage = CityWorks.DistrictStage(y.District), hands = stage >= 2 ? 2 : stage >= 1 || i % 3 != 0 ? 1 : 0;   // one yard in three stands empty until somebody comes back
            for (int s = 0; s < hands; s++) { int no = i, slot = s; yield return ($"yard{i}.{s}", d + s * 8f, () => new Worker { Yard = no, Slot = slot, Who = j.Who, Job = j.Job, District = y.District, Lines = j.Lines, Seed = 700 + no * 5 + slot }); }
        }
        foreach (var q in Squares)
        {
            float d = new Vector2(q.X, q.Z).DistanceTo(flat); if (d > Constants.LaneFolkSee) continue;
            var f = Foods[q.District]; int carts = CartsAt(StageOf(q.Id)); if (!Open(h, f.From, f.To)) continue;
            for (int s = 0; s < carts; s++) { int slot = s; yield return ($"square.{q.Id}.{s}", d - 12f, () => new Worker { Square = q, Slot = slot, Who = slot == 0 ? "Cook" : "Trader", Job = slot == 0 ? "bread_seller" : "stall_keeper", District = q.District, Lines = f.Lines, Seed = 1300 + (int)Mathf.Abs(q.X) + slot }); }
        }
    }

    void Place(Worker w, bool walkIn)
    {
        if (w.House >= 0) { PlaceAtDoor(w); return; } if (w.Field >= 0) { PlaceInField(w, walkIn); return; }
        if (w.Seller)
        {
            float a = CartAngle(w.Square, w.Slot); w.Pos = OnRim(w.Square, a, CartR + 1.05f) + Vector3.Up * 0.23f; w.Face = new Vector3(-Mathf.Cos(a), 0f, -Mathf.Sin(a)); w.Stands = new[] { w.Pos };
            return;
        }
        var y = Yards[w.Yard]; var f = FrameOf(y); w.Stands = StandsOf(y, w.Slot).Select(p => f * p).ToArray(); w.Face = f.Basis * Vector3.Forward; w.Pos = w.Stands[0];
        if (y.Kind == "statue" && w.Slot == 0) w.Face = f.Basis * Vector3.Forward;
        if (!walkIn) return;
        var way = WayHome(y, StandsOf(y, w.Slot)[0], w.Seed % 2 == 0); way.Reverse(); w.State = "coming"; w.Pos = way[0];
        // from no further off than it takes to be out of sight
        while (way.Count > 6 && (way[1] - f.Origin).Length() > Constants.LaneFolkSee * 0.7f) way.RemoveAt(0); w.Pos = way[0];
        foreach (var p in way.Skip(1)) w.Way.Enqueue(p); w.Way.Enqueue(w.Stands[0]);
    }

    void Leave(Worker w)
    {
        if (w.State == "leaving") return;
        w.State = "leaving"; w.Way.Clear(); if (w.Field >= 0) { foreach (var q in FieldWay(w, w.Pos)) w.Way.Enqueue(q); return; } if (w.House >= 0) { w.Way.Enqueue(HouseFrame(w.House) * new Vector3(0f, Floor, Houses[w.House].D * 0.5f + 0.25f)); return; }   // in at their own door
        if (w.Seller)
        {
            var (l, seg, at) = NearestLane(new(w.Pos.X, w.Pos.Z)); float a = CartAngle(w.Square, w.Slot); w.Way.Enqueue(OnRim(w.Square, a + 0.32f, CartR + 1.4f) + Vector3.Up * 0.23f);
            bool toEnd = l.Points[0].DistanceTo(new(w.Square.X, w.Square.Z)) < l.Points[^1].DistanceTo(new(w.Square.X, w.Square.Z)); w.Way.Enqueue(new(at.X, Floor, at.Y));
            if (toEnd) for (int i = seg + 1; i < l.Points.Count; i++) w.Way.Enqueue(new(l.Points[i].X, Floor, l.Points[i].Y)); else for (int i = seg; i >= 0; i--) w.Way.Enqueue(new(l.Points[i].X, Floor, l.Points[i].Y));
            return;
        }
        var y = Yards[w.Yard]; foreach (var p in WayHome(y, FrameOf(y).AffineInverse() * w.Pos, w.Seed % 2 == 0)) w.Way.Enqueue(p);
    }

    /// <summary>Everyone near has a body, everyone else has none. A yard first seen already has its people at work in it.</summary>
    void LifeRoll(Vector3 me)
    {
        var want = Wanted(me).Concat(Newcomers(me)).Concat(FieldHands(me)).OrderBy(x => x.d).Take(Constants.LaneFolkCap).ToList(); var ids = want.Select(x => x.id).ToHashSet();
        foreach (var w in People.ToList())
        {
            float d = Flat(w.Pos, me);
            if (d > Constants.LaneFolkSee * 1.25f || w.State == "leaving" && (w.Way.Count == 0 || d > Constants.LaneFolkSee)) { w.Body?.QueueFree(); People.Remove(w); continue; }
            if (!ids.Contains(w.Id)) { bool hours = w.Seller || w.House >= 0 || (w.Field >= 0 ? FieldHours(FieldOf(w)) : YardJobs[Yards[w.Yard].Kind] is var j && Open(CityClock.Hour, j.From, j.To)); if (!hours || d < Constants.LaneFolkSee && People.Count <= Constants.LaneFolkCap || w.Seller || w.House >= 0) Leave(w); else if (d > 30f) { w.Body?.QueueFree(); People.Remove(w); } }
        }
        foreach (var (id, d, make) in want)
        {
            if (People.Any(w => w.Id == id) || People.Count >= Constants.LaneFolkCap) continue;
            var w = make(); if (!LivingBodies.FolkReady(w.Job, w.District, w.Seed)) continue;
            w.Id = id; Place(w, _seen.Contains(id) && !w.Seller); People.Add(w);
            w.Body = Dressed(w.Job, w.District, w.Seed, "Lane_" + id.Replace('.', '_')); w.Body.Position = w.Pos; Turn(w.Body, w.Face, 99f); break;   // one a roll
        }
        // whoever is in range counts as met, at work or not: from now on they come and go by the lane
        for (int i = 0; i < Yards.Count; i++) { bool near = new Vector2(Yards[i].X - me.X, Yards[i].Z - me.Z).Length() < Constants.LaneFolkSee; for (int s = 0; s < 2; s++) { string id = $"yard{i}.{s}"; if (!near) _seen.Remove(id); else if (People.Any(w => w.Id == id) || !ids.Contains(id)) _seen.Add(id); } }
        if (!CityFields.Off) for (int i = 0; i < CityFields.Plots.Count; i++) { string id = "field" + i; if (new Vector2(CityFields.Plots[i].X - me.X, CityFields.Plots[i].Z - me.Z).Length() >= Constants.LaneFolkSee) _seen.Remove(id); else if (People.Any(w => w.Id == id) || !ids.Contains(id)) _seen.Add(id); }
        HensNear(me);
    }

    Node3D Dressed(string job, string district, int seed, string name)
    {
        var b = new Node3D { Name = name }; _folk.AddChild(b);
        if (LivingBodies.Folk(job, district, seed) is { } look) { ProxyArt.Mark(look); b.AddChild(look); LivingBodies.Play(look, "idle"); }
        else b.AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.3f, Height = 1.7f }, Position = Vector3.Up * 0.85f, MaterialOverride = Mason.SolidMat });
        return b;
    }
    static void Show(Node3D body, string word) { if (body?.GetChildOrNull<Node3D>(0) is { } look && look is not MeshInstance3D) LivingBodies.Play(look, word); }
    static void Turn(Node3D b, Vector3 way, float k) { if (new Vector2(way.X, way.Z).LengthSquared() > 0.0001f) b.Rotation = new Vector3(0f, Mathf.LerpAngle(b.Rotation.Y, Mathf.Atan2(way.X, way.Z), Mathf.Min(1f, k)), 0f); }
    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

    /// <summary>The nearest hen yard has its hens out by day (one drawn thing for the lot).</summary>
    void HensNear(Vector3 me)
    {
        for (int i = 0; i < Yards.Count; i++)
        {
            var y = Yards[i]; bool want = y.Kind == "hens" && CityClock.Hour is > 6f and < 19f && new Vector2(y.X - me.X, y.Z - me.Z).Length() < Constants.LaneFolkSee;
            if (want == _hens.ContainsKey(i)) continue;
            if (!want) { _hens[i].QueueFree(); _hens.Remove(i); continue; }
            var n = new Node3D { Name = "Hens_" + i }; _folk.AddChild(n); n.Transform = FrameOf(y); var m = new Mason(i);
            for (int k = 0; k < 6; k++) m.Frame(new(m.R(-y.W * 0.3f, y.W * 0.3f), Floor, m.R(-0.5f, y.D * 0.3f)), m.R(0f, Mathf.Tau), () => BlockLook.Hen(m, k % 2 == 0)); m.Build(n, 60f); _hens[i] = n;
        }
    }

    // ------------------------------------------------------------------ the tick
    bool Scared(Vector3 at) => _kit?.CityLifeNow?.Alarm is { } a && IsInstanceValid(a) && a.Level >= CrowdAlarm.Afraid && Flat(ToLocal(a.Source), at) < 60f;
    PlayerController Player => _kit?.Level.Player is { } p && IsInstanceValid(p) ? p : null;

    /// <summary>Called by the region kit each step with the player's place.</summary>
    public void LifeTick(float d, Vector3 global)
    {
        if (LifeOff) return; LoadLife(); var me = ToLocal(global);
        if (_folk == null) { _folk = new Node3D { Name = "Folk" }; _folk.AddToGroup("no_batch"); AddChild(_folk); }
        if ((_lifeT -= d) <= 0f) { _lifeT = 0.4f; LifeRoll(me); if (!SitOff) { LoadEvenings(); SitRoll(me); } }
        foreach (var w in People) Move(w, d, me);
        MomentTick(d, me); SitTick(d, me); HomesTick(d, me); GoersTick(d, me); ReturnTick(d, me); TaleTick(d, me); LampTick(d, me); DoorTick(d, me); Prompts(me);
    }
    public static bool LifeOff => OS.GetCmdlineUserArgs().Contains("--no-lane-life");

    void Move(Worker w, float d, Vector3 me)
    {
        w.Walking = false; float near = Flat(w.Pos, me);
        if (Scared(w.Pos) && w.State == "work") { Show(w.Body, "cower"); return; }
        if (w.Way.Count > 0)
        {
            w.Walking = Step(w.Body, ref w.Pos, w.Way.Peek(), Constants.LaneFolkWalk, d); if (!w.Walking) { w.Way.Dequeue(); if (w.Way.Count == 0 && w.State == "coming") { w.State = "work"; w.Pause = 8f; } w.Walking = w.Way.Count > 0; }
        }
        else if (w.State == "work")
        {
            bool guest = near < 3.4f; Turn(w.Body, guest ? me - w.Pos : w.Face, d * 4f);
            if (!guest && w.Stands.Length > 1 && (w.Pause -= d) <= 0f) { w.Pause = 9f + w.Seed % 7; w.At = (w.At + 1) % w.Stands.Length; w.Way.Enqueue(w.Stands[w.At]); }
            Show(w.Body, guest || w.Seller && w.Slot == 1 ? "idle" : "work"); w.Body.Position = w.Pos; return;
        }
        w.Body.Position = w.Pos; Show(w.Body, w.Walking ? "walk" : "idle");
    }

    /// <summary>One step toward a place. False once there.</summary>
    static bool Step(Node3D body, ref Vector3 pos, Vector3 to, float speed, float d)
    {
        var go = to - pos; float far = new Vector2(go.X, go.Z).Length(); if (far < 0.12f) return false;
        pos = pos.MoveToward(to, speed * d); if (body != null) Turn(body, go, d * 7f); return true;
    }

    // ------------------------------------------------------------------ talk and trade
    Worker Near(Vector3 me) => People.Where(w => w.State == "work" && w.Way.Count == 0 && Mathf.Abs(me.Y - w.Pos.Y) < 2.5f && Flat(w.Pos, me) < (w.Seller ? 3.2f : Constants.BlockUseReach)).MinBy(w => Flat(w.Pos, me));
    static string AteKey(string square) => "lanes.ate." + square;
    public static bool Ate(string square) => WorldState.GetInt(AteKey(square), 0) == CityClock.Day;
    public static int FoodPrice(string district) => Mathf.Max(1, Mathf.RoundToInt(Constants.LaneFoodMarks * Deeds.PriceMult(district) * StreetPrice(district)));

    void Prompts(Vector3 me)
    {
        _prompt = ""; if (_kit == null || _kit.BlocksHeld || Player is not { } pl || pl.CutsceneLock || pl.InCombat) return;
        string use = Keys.Bracket(InputActions.Use);
        if (MomentPrompt(me) is { Length: > 0 } mp) _prompt = $"{use}  {mp}";
        else if (SitPrompt(me) is { Length: > 0 } sp) _prompt = $"{use}  {sp}";
        else if (HomePrompt(me) is { Length: > 0 } hp) _prompt = $"{use}  {hp}";
        else if (Near(me) is { } w) _prompt = $"{use}  " + (w.Seller && w.Slot == 1 ? LifeSays["counter"] : w.Seller && !Ate(w.Square.Id) ? string.Format(LifeSays["buy"], Foods[w.District].Food, FoodPrice(w.District)) : string.Format(LifeSays["talk"], w.Named ? w.Who : w.Who.ToLowerInvariant()));
        else if (ThingPrompt(me) is { Length: > 0 } tp) _prompt = $"{use}  {tp}";
        else if (DoorPrompt(me) is { Length: > 0 } dp) _prompt = $"{use}  {dp}";
        if (_prompt.Length > 0) pl.Hud?.SetRingPrompt(_prompt);
    }

    /// <summary>Use beside a worker, a cart or whatever is going on in the lane. False when nobody took the press.</summary>
    public bool Use(Vector3 global)
    {
        if (LifeOff || _kit == null || _kit.BlocksHeld || Player is not { } pl || pl.InCombat) return false;
        var me = ToLocal(global); if (MomentUse(me) || SitUse(me) || HomeUse(me)) return true;
        if (Near(me) is not { } w) return ThingUse(me) || Knock(me);
        if (w.Seller && w.Slot == 1) { _kit.OpenShop(w.District, "stall"); return true; }
        if (w.Seller && !Ate(w.Square.Id))
        {
            if (Treat(w.District) is { } friend) { WorldState.Set(AteKey(w.Square.Id), CityClock.Day); pl.Health.Heal(pl.Health.MaxHealth * Constants.LaneFoodHeal); pl.Post($"{w.Who}: {friend}"); return true; }
            int cost = FoodPrice(w.District); if (!Purse.Pay(cost, "a meal on the square")) { pl.Post($"{w.Who}: {string.Format(LifeSays["poor"], "", cost)}"); return true; }
            WorldState.Set(AteKey(w.Square.Id), CityClock.Day); pl.Health.Heal(pl.Health.MaxHealth * Constants.LaneFoodHeal); Remiris.Audio.AudioHooks.Play("ui_buy"); pl.Post($"{w.Who}: {Line(w)}"); return true;
        }
        pl.Post($"{w.Who}: {(w.Seller && w.Said > w.Lines.Length ? LifeSays["ate"] : Line(w))}"); return true;
    }

    string Line(Worker w)
    {   // every third thing they say is about what the district has seen of the player
        int n = w.Said++; if (n % 3 == 2 && Deeds.StreetLine(w.District, false, w.Seed + n).Line is { Length: > 0 } seen) return seen;
        return w.Lines[(w.Seed + n) % w.Lines.Length];
    }
}
