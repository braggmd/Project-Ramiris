using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Art;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31. The ground inside the city wall that no street has. A walk over every metre of the city (Debug/CityWalk.cs) found
/// almost half of it bare lawn; now every quarter has an edge that grows or makes what it lives on: orchards behind Parkside, strips behind
/// Warrenrow, clay pits by Dustveil, reeds and flax for Inkward's paper. Laid by tools/gen_city_fields.py into data/world/city_fields.json. The looks
/// join the city's own batches. Who works here by day is in SideStreetsFields.cs.</summary>
public partial class CityFields : Node3D
{
    public const string DataPath = "res://data/world/city_fields.json";
    public static bool Off => SideStreets.Off || OS.GetCmdlineUserArgs().Contains("--no-city-fields");
    public sealed record Plot(string Kind, float X, float Z, float Yaw, float W, float D, string District)
    {
        public Transform3D Frame => new(new Basis(Vector3.Up, Mathf.DegToRad(Yaw)), new Vector3(X, 0f, Z));
    }
    public sealed record Way(string Id, float Half, List<Vector2> Points);
    public sealed record Hand(string Job, string Who, float From, float To, bool Rain, string[] Lines);
    public static readonly List<Plot> Plots = new(); public static readonly List<Way> Ways = new(); public static readonly Dictionary<string, Hand> Hands = new();
    static bool _read;

    public static List<string> Load(bool again = false)
    {
        var errs = new List<string>(); if (_read && !again) return errs; _read = true; Plots.Clear(); Ways.Clear(); Hands.Clear();
        if (!FileAccess.FileExists(DataPath)) { errs.Add("city fields: " + DataPath + " not found"); return errs; }
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(DataPath)); var r = doc.RootElement; static float F(JsonElement e, string k) => e.GetProperty(k).GetSingle(); static string S(JsonElement e, string k) => e.GetProperty(k).GetString();
        Plots.AddRange(r.GetProperty("plots").EnumerateArray().Select(e => new Plot(S(e, "kind"), F(e, "x"), F(e, "z"), F(e, "yaw"), F(e, "w"), F(e, "d"), S(e, "district"))));
        Ways.AddRange(r.GetProperty("paths").EnumerateArray().Select(e => new Way(S(e, "id"), F(e, "half"), e.GetProperty("points").EnumerateArray().Select(p => new Vector2(p[0].GetSingle(), p[1].GetSingle())).ToList())));
        foreach (var h in r.GetProperty("folk").EnumerateObject()) Hands[h.Name] = new(S(h.Value, "job"), S(h.Value, "who"), F(h.Value, "from"), F(h.Value, "to"), h.Value.GetProperty("rain").GetBoolean(), h.Value.GetProperty("lines").EnumerateArray().Select(x => x.GetString()).ToArray());
        return errs;
    }

    public int BuiltMs { get; private set; }
    public int Triangles { get; private set; }
    static CityFields _standing;

    public static CityFields Build(RegionKit kit)
    {
        if (Off) return null; foreach (var e in Load()) GD.PushWarning(e);
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); var f = new CityFields { Name = "CityFields" }; kit.AddChild(f); _standing = f; f.GlobalTransform = new Transform3D(kit.Level.GlobalBasis, kit.CityCentre); f.Raise();
        f.BuiltMs = (int)((System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000L / System.Diagnostics.Stopwatch.Frequency);
        GD.Print($"[city-fields] {Plots.Count} plots, {Ways.Count} ways, {f.Triangles} triangles in {f.BuiltMs} ms"); return f;
    }

    /// <summary>Is a place in the world on somebody's crop or in a fold? The passers-by keep to the ways, the green and the trees.</summary>
    public static bool InPlot(Vector3 global)
    {
        if (_standing == null || !IsInstanceValid(_standing) || !_standing.IsInsideTree()) return false; var l = _standing.ToLocal(global); if (Mathf.Abs(l.Y) > 4f) return false;
        return PlotAt(l.X, l.Z, 0f) is { Kind: not ("meadow" or "trees" or "park" or "graves") };
    }
    public static Plot PlotAt(float x, float z, float room)
    {
        foreach (var p in Plots)
        {
            float dx = x - p.X, dz = z - p.Z; if (dx * dx + dz * dz > 700f) continue; float a = Mathf.DegToRad(p.Yaw), s = Mathf.Sin(a), c = Mathf.Cos(a);
            if (Mathf.Abs(dx * c - dz * s) < p.W * 0.5f + room && Mathf.Abs(dx * s + dz * c) < p.D * 0.5f + room) return p;
        }
        return null;
    }

    const float Piece = 64f, LeafSee = 200f;   // PROTOTYPE m: leaves have no far copy (World/WorldBatcher.cs keeps none for what fades this near)
    void Raise()
    {
        var masons = new Dictionary<(int, int), Mason>(); var leaves = new Dictionary<(int, int), Mason>(); (int, int) Key(float x, float z) => (Mathf.FloorToInt(x / Piece), Mathf.FloorToInt(z / Piece));
        Mason At((int, int) k) => masons.TryGetValue(k, out var m) ? m : masons[k] = new Mason(k.Item1 * 71 + k.Item2 * 17 + 5);
        var bodies = new Dictionary<(int, int), StaticBody3D>(); StaticBody3D Body((int, int) k) { if (bodies.TryGetValue(k, out var b)) return b; b = bodies[k] = new StaticBody3D { Name = $"Solid_{k.Item1}_{k.Item2}" }; AddChild(b); return b; }
        foreach (var p in Plots)
        {
            var k = Key(p.X, p.Z); var at = p.Frame; var small = leaves.TryGetValue(k, out var ls) ? ls : leaves[k] = new Mason(k.Item1 * 31 + k.Item2); At(k).Frame(at, () => BlockLook.Field(At(k), small, BlockLook.Of(p.District), p.Kind, p.W, p.D));
            void Solid(Vector3 size, Vector3 mid) => Body(k).AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Transform = at * new Transform3D(Basis.Identity, mid) });
            float x = p.W * 0.5f, z = p.D * 0.5f, g = BlockLook.FieldGate * 0.5f;
            if (BlockLook.Fenced(p.Kind))
            {
                float t = p.Kind == "pasture" ? 0.14f : 0.8f; const float h = 1.35f; Solid(new(p.W, h, t), new(0f, h * 0.5f, z)); foreach (float s in new[] { -1f, 1f }) { Solid(new(t, h, p.D), new(s * x, h * 0.5f, 0f)); Solid(new(x - g, h, t), new(s * (g + (x - g) * 0.5f), h * 0.5f, -z)); }
            }
            var (r, high) = BlockLook.Bulk(p.Kind); if (high <= 0f) continue;
            foreach (var q in BlockLook.TreesIn(p.Kind, p.W, p.D))
            {
                if (r <= 0f) { Solid(p.Kind == "timber" ? new(5.6f, high, 2.2f) : new(2.6f, high, 1.3f), new(q.X, high * 0.5f, q.Y)); continue; }
                Body(k).AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = r, Height = high }, Transform = at * new Transform3D(Basis.Identity, new(q.X, high * 0.5f, q.Y)) });
            }
        }
        int i = 0;
        foreach (var w in Ways) { float y = 0.194f + i++ % 5 * 0.0015f; for (int j = 0; j + 1 < w.Points.Count; j++) { var mid = (w.Points[j] + w.Points[j + 1]) * 0.5f; BlockLook.FieldPath(At(Key(mid.X, mid.Y)), w.Points[j], w.Points[j + 1], w.Half, y); } }
        foreach (var (k, m) in masons) { var look = new Node3D { Name = $"Look_{k.Item1}_{k.Item2}" }; ProxyArt.Mark(look); AddChild(look); m.Build(look, 450f); Triangles += m.Triangles; if (leaves.TryGetValue(k, out var l)) { l.Build(look, LeafSee); Triangles += l.Triangles; } }
    }
}
