using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Art;
using Remiris.Shared;
using Remiris.Systems;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31. The city between its high streets: lanes with rows of houses, walled yards and small squares, laid
/// by tools/gen_side_streets.py into data/world/side_streets.json and raised here. Houses are boxes to stand on and Mason looks
/// that join the city's own batches, so a whole quarter costs next to no extra draws. A square shows its district's stage
/// (<see cref="CityWorks.DistrictStage"/>): the well fills, the lamps burn, seats and lamp strings come out.</summary>
public partial class SideStreets : Node3D
{
    public const string DataPath = "res://data/world/side_streets.json";
    public static bool Off => OS.GetCmdlineUserArgs().Contains("--no-side-streets");
    public sealed record Box(float X, float Z, float Yaw, float W, float D, float H, string District, string Kind);
    public sealed record Spot(string Id, float X, float Z, string Kind, string District);
    public sealed record Lane(string Id, List<Vector2> Points);
    public static readonly List<Box> Houses = new(), Yards = new();
    public static readonly List<Spot> Squares = new();
    public static readonly List<Lane> Lanes = new();
    public static float Half = 3.4f, SquareR = 11f;
    static bool _read;

    /// <summary>Reads the data once: [] or what is wrong with it.</summary>
    public static List<string> Load(bool again = false)
    {
        var errs = new List<string>(); if (_read && !again) return errs;
        _read = true; Houses.Clear(); Yards.Clear(); Squares.Clear(); Lanes.Clear();
        if (!FileAccess.FileExists(DataPath)) { errs.Add("side streets: " + DataPath + " not found"); return errs; }
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(DataPath)); var r = doc.RootElement;
        static float F(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.GetSingle() : 0f; static string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.GetString() : "";
        static Box B(JsonElement e) => new(F(e, "x"), F(e, "z"), F(e, "yaw"), F(e, "w"), F(e, "d"), F(e, "h"), S(e, "district"), S(e, "kind"));
        Half = F(r, "half"); SquareR = F(r, "squareR");
        Houses.AddRange(r.GetProperty("houses").EnumerateArray().Select(B)); Yards.AddRange(r.GetProperty("yards").EnumerateArray().Select(B));
        for (int i = 0, n = 0; i < Yards.Count; i++) if (Yards[i].Kind == "herbs" && n++ % 4 == 1) Yards[i] = Yards[i] with { Kind = "hens" };   // some of the gardens keep hens
        Squares.AddRange(r.GetProperty("squares").EnumerateArray().Select(e => new Spot(S(e, "id"), F(e, "x"), F(e, "z"), S(e, "kind"), S(e, "district"))));
        Lanes.AddRange(r.GetProperty("lanes").EnumerateArray().Select(e => new Lane(S(e, "id"), e.GetProperty("points").EnumerateArray().Select(p => new Vector2(p[0].GetSingle(), p[1].GetSingle())).ToList())));
        foreach (var d in Houses.Concat(Yards).Select(h => h.District).Concat(Squares.Select(q => q.District)).Distinct()) if (WorldMap.Districts.Count > 0 && WorldMap.Districts.All(x => x.Id != d)) errs.Add("side streets: unknown district " + d);
        return errs;
    }

    /// <summary>Is a flat spot (map metres) inside a house or a yard, grown by <paramref name="room"/>?</summary>
    public static bool Taken(float x, float z, float room)
    {
        if (Off) return false; Load();
        foreach (var list in new[] { Houses, Yards }) foreach (var h in list)
            {
                float dx = x - h.X, dz = z - h.Z; if (dx * dx + dz * dz > 400f) continue;
                float a = Mathf.DegToRad(h.Yaw), s = Mathf.Sin(a), c = Mathf.Cos(a);
                if (Mathf.Abs(dx * c - dz * s) < h.W * 0.5f + room && Mathf.Abs(dx * s + dz * c) < h.D * 0.5f + room) return true;
            }
        return false;
    }

    RegionKit _kit; readonly Dictionary<string, (Node3D node, int stage, bool told)> _squares = new(); float _t;
    public int BuiltMs { get; private set; }
    public int Triangles { get; private set; }

    public static SideStreets Build(RegionKit kit)
    {
        if (Off) return null; foreach (var e in Load().Concat(LoadHomes())) GD.PushWarning(e);
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        var s = new SideStreets { Name = "SideStreets", _kit = kit }; kit.AddChild(s); _standing = s;
        s.GlobalTransform = new Transform3D(kit.Level.GlobalBasis, kit.CityCentre);
        s.Raise();
        var said = LoadReturn(); PlanDays(); foreach (var e in LoadBlockDay().Concat(said)) GD.PushWarning(e);
        s.BuiltMs = (int)((System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000L / System.Diagnostics.Stopwatch.Frequency);
        GD.Print($"[side-streets] {Houses.Count} houses, {Yards.Count} yards, {Squares.Count} squares, {s.Triangles} triangles in {s.BuiltMs} ms");
        return s;
    }

    const float Piece = 64f;   // metres of city in one mesh: the city's batcher joins them again by its own chunks
    void Raise()
    {
        var masons = new Dictionary<(int, int), Mason>(); var bodies = new Dictionary<(int, int), StaticBody3D>();
        (int, int) Key(float x, float z) => (Mathf.FloorToInt(x / Piece), Mathf.FloorToInt(z / Piece));
        Mason At((int, int) k) => masons.TryGetValue(k, out var m) ? m : masons[k] = new Mason(k.Item1 * 97 + k.Item2 * 13);
        StaticBody3D Body((int, int) k) { if (bodies.TryGetValue(k, out var b)) return b; b = bodies[k] = new StaticBody3D { Name = $"Walls_{k.Item1}_{k.Item2}" }; AddChild(b); return b; }
        void Solid((int, int) k, Transform3D at, Vector3 size, Vector3 mid) => Body(k).AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Transform = at * new Transform3D(Basis.Identity, mid) });
        int no = 0; LoadReturn();
        foreach (var h in Houses)
        {
            var k = Key(h.X, h.Z); var at = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(h.Yaw)), new Vector3(h.X, 0f, h.Z)); no++;
            if (RaiseOpen(no - 1, h, v => At(Key(v.X, v.Z)))) continue;
            At(k).Lit = LightsOf(no - 1); At(k).Frame(at, () => BlockLook.CityHouse(At(k), BlockLook.Of(h.District), 1000 + no * 7, new Vector3(h.W, h.H, h.D))); At(k).Lit = null;
            Solid(k, at, new Vector3(h.W, h.H, h.D), Vector3.Up * h.H * 0.5f);
        }
        foreach (var y in Yards)
        {
            var k = Key(y.X, y.Z); var at = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(y.Yaw)), new Vector3(y.X, 0f, y.Z));
            At(k).Frame(at, () => BlockLook.Yard(At(k), BlockLook.Of(y.District), y.Kind, y.W, y.D));
            float x = y.W * 0.5f, z = y.D * 0.5f, w = BlockLook.YardWall, t = BlockLook.YardThick, side = x - BlockLook.YardGate * 0.5f;
            Solid(k, at, new(y.W, w, t), new(0f, w * 0.5f, -z + t * 0.5f));
            foreach (float s in new[] { -1f, 1f }) { Solid(k, at, new(t, w, y.D), new(s * (x - t * 0.5f), w * 0.5f, 0f)); Solid(k, at, new(side, w, t), new(s * (BlockLook.YardGate * 0.5f + side * 0.5f), w * 0.5f, z - t * 0.5f)); }
            if (y.Kind is not ("washing" or "beds" or "herbs")) Solid(k, at, new(y.W - 2f, y.Kind == "statue" ? 0.6f : 1f, 1.5f), new(0f, 0.5f, -z + 1.1f));
        }
        int i = 0;
        foreach (var l in Lanes)
        {
            float y = 0.205f + i++ % 9 * 0.0025f;   // lanes cross: each lies a hair over the last
            for (int j = 0; j + 1 < l.Points.Count; j++)
            {
                Vector2 a = l.Points[j], b = l.Points[j + 1]; int n = Mathf.Max(1, Mathf.CeilToInt(a.DistanceTo(b) / 32f));
                for (int q = 0; q < n; q++)
                {
                    var p0 = a.Lerp(b, q / (float)n); var p1 = a.Lerp(b, (q + 1f) / n); var mid = (p0 + p1) * 0.5f;
                    if (p0.DistanceTo(p1) < 0.1f) continue;
                    BlockLook.Lane(At(Key(mid.X, mid.Y)), BlockLook.Of(NearestDistrict(mid)), new(p0.X, y, p0.Y), new(p1.X, y, p1.Y), Half);
                }
            }
        }
        RaiseLamps(v => At(Key(v.X, v.Z)), (v, at, size, mid) => Solid(Key(v.X, v.Z), at, size, mid));   // 12/31: SideStreetsNight.cs
        foreach (var (k, m) in masons)
        {   // its own frame in the middle of its ground, so the city's batcher files it in the right chunk
            var look = new Node3D { Name = $"Look_{k.Item1}_{k.Item2}" }; ProxyArt.Mark(look); AddChild(look); m.Build(look, 450f); Triangles += m.Triangles;
        }
        foreach (var q in Squares)
        {
            var body = new StaticBody3D { Name = "Square_" + q.Id }; AddChild(body); body.Position = new Vector3(q.X, 0f, q.Z);
            var (r, h) = q.Kind switch { "fountain" => (2.3f, 0.9f), "tree" => (1.7f, 0.7f), "beds" => (3f, 0.7f), "well" => (1.25f, 1.15f), "oven" => (1.7f, 2.2f), "trough" => (1.7f, 0.95f), "awnings" => (0.2f, 3.6f), "clock" => (0.75f, 6f), "crystal" => (1.6f, 2.4f), "statue" => (1.2f, 4.4f), "board" => (0.6f, 2.8f), _ => (1.5f, 0.9f) };
            body.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = r, Height = h }, Position = Vector3.Up * h * 0.5f });
            Dress(q);
        }
    }

    static string NearestDistrict(Vector2 p) => WorldMap.Districts.Count == 0 ? "warrenrow" : WorldMap.Districts.OrderBy(d => new Vector2(d.X, d.Z).DistanceSquaredTo(p)).First().Id;

    void Dress(Spot q)
    {
        int stage = CityWorks.DistrictStage(q.District);
        if (_squares.TryGetValue(q.Id, out var was)) { if (was.stage == stage && was.told == Told(q)) return; was.node.Name = "Old"; was.node.QueueFree(); }
        var n = new Node3D { Name = "SquareLook_" + q.Id }; n.AddToGroup("no_batch"); ProxyArt.Mark(n); AddChild(n); n.Position = new Vector3(q.X, 0f, q.Z);
        var m = new Mason(q.Id.Length * 31 + (int)q.X); BlockLook.Square(m, BlockLook.Of(q.District), q.Kind, SquareR, stage); Carts(m, q, n, stage); TaleThing(m, q, n, stage); m.Build(n, 170f);
        if (stage >= 1)
        {
            var l = new OmniLight3D { Name = "SquareLamp", LightColor = new Color("#FFC982"), LightEnergy = 1.3f, OmniRange = 15f, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 70f, DistanceFadeLength = 20f };
            n.AddChild(l); l.Position = Vector3.Up * 4.4f; l.AddToGroup(Remiris.AI.StealthWorld.LightGroup);
        }
        _squares[q.Id] = (n, stage, Told(q));
    }
    public int StageOf(string square) => _squares.TryGetValue(square, out var s) ? s.stage : -1;

    public override void _Process(double delta)
    {
        if ((_t -= (float)delta) > 0f) return; _t = 1f;
        foreach (var q in Squares) if (StageOf(q.Id) != CityWorks.DistrictStage(q.District) || _squares[q.Id].told != Told(q)) { Dress(q); break; }   // one a second: nobody is looking at two at once
    }
}
