using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;

namespace Remiris.Levels;

/// <summary>12/10 grounded look: Stormheart (the Volt labyrinth) dressed at the street-lamp fidelity ceiling (pieces from vault
/// Claude/art/tools/models/labyrinth_hq.py). Open highland heath under the storm: the flat sand ground becomes a dark heath,
/// dead lattice pylons march to the horizon, dry stone outcrops and copper roots break the ground between the sites (never
/// on a site or the walk between two). The site pads turn to worn stone and their yellow edge rings to a faint copper line.
/// The puzzle pieces wear their models: the dead pylon at the start (20 m), the charge door, the knife switches on the board,
/// the ridge and the far stone, iron line posts round the long circuit, the half-buried plaque cairn, sigil stones at the
/// resets and a giant dead pylon as the Keeper's landmark. Each piece keeps its collision and logic; only its grey render
/// stops. Visual only.</summary>
public partial class VoltKit
{
    /// <summary>The prop look on each piece (marker id or block name), for the states and the tests.</summary>
    public readonly Dictionary<string, Node3D> Looks = new();
    public int Scattered { get; private set; }
    Node3D _art;
    /// <summary>Scatter across the heath. PROTOTYPE</summary>
    public const int HorizonPylons = 14, Outcrops = 46, RootPatches = 70;   // PROTOTYPE

    void DressArt()
    {
        if (!ProxyArt.On || !ProxyArt.Has("pieces/VL_switch_stone.glb")) return;
        _art = new Node3D { Name = "VoltArt" };
        AddChild(_art);
        Ground();
        DressMarker("v1_pylon", "VL_pylon_dead", 1f, false);
        DressMarker("v2_switch", "VL_switch_stone", 0.9f, true);
        DressMarker("v3_plaque", "VL_plaque_cairn", 1f, false, -0.25f);
        if (Level.Doors.TryGetValue("v1_arch", out var door) && door.Body is { } leaf && Level.Markers.TryGetValue("v1_arch", out var am))
            if (Put(am, "VL_door_charge", Vector3.Zero, 0f, new Vector3(leaf.Size.X / 3f, leaf.Size.Y / 4f, 1f), true) is { } d)
            {
                Grey(leaf); Looks["v1_arch"] = d;
                if (door.Open) ProxyProps.SetState(d, "open");
            }
        foreach (var b in GetChildren().OfType<CsgBox3D>())
        {
            string n = b.Name;
            if (n.StartsWith("V3Switch") || n.StartsWith("V5Switch")) OverBlock(b, "VL_switch_stone", 0.85f, true);
            else if (n.StartsWith("V6Pylon")) OverBlock(b, "VL_pylon_small", 0.72f, false);
        }
        foreach (var m in Level.Markers.Values.Where(x => x.GetMeta("kind", "").AsString() == "reset_stone"))
            if (Put(m, "VL_reset_stone", Vector3.Zero, 0f, Vector3.One * 0.8f, true) is { } rs) { Grey(m); Looks[m.GetMeta("id", "").AsString()] = rs; }
        Pools();
        Landmark();
        Scatter();
        Level.DoorOpened += id => { if (Looks.TryGetValue(id, out var l)) ProxyProps.SetState(l, "open"); };
        GD.Print($"[volt-art] {Looks.Count} props, {Scattered} scattered");
    }

    // ------------------------------------------------------------------ ground: heath, stone pads, copper edge lines
    void Ground()
    {
        if (Level.Geometry?.GetNodeOrNull<CsgBox3D>("Ground") is { } g) g.MaterialOverride = Heath();
        var pad = Flagstone();
        var edge = new StandardMaterial3D { AlbedoColor = new Color("#9a6a40") { A = 0.35f }, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.5f };
        foreach (var site in Level.Geometry?.GetChildren().OfType<Node3D>().Where(n => n.Name.ToString().StartsWith("Site_")) ?? Enumerable.Empty<Node3D>())
        {
            if (site.GetNodeOrNull<CsgShape3D>("Pad") is { } p) p.MaterialOverride = pad;
            if (site.GetNodeOrNull<CsgShape3D>("Ramp") is { } r) r.MaterialOverride = pad;
            if (site.GetNodeOrNull<MeshInstance3D>("Edge") is { } e) e.MaterialOverride = edge;
            if (site.GetNodeOrNull<CsgCylinder3D>("Pad") is { } c) Skirt(site, c);
        }
        // the r2 root-wire: copper, not floor
        if (Level.Markers.TryGetValue("v2_wire", out var w))
            foreach (var s in w.GetChildren().OfType<GeometryInstance3D>()) s.MaterialOverride = Tone("#8a5a34");
    }

    /// <summary>A raised site's sheer side hidden behind a ring of dry outcrops, open where its ramp comes down.</summary>
    void Skirt(Node3D site, CsgCylinder3D pad)
    {
        float rad = pad.Radius, h = pad.Height - 0.5f;
        var ramp = site.GetNodeOrNull<Node3D>("Ramp");
        float rampA = ramp != null ? Mathf.Atan2(ramp.Position.X, ramp.Position.Z) : 99f;
        int n = Mathf.CeilToInt(Mathf.Tau * rad / 5.5f);
        var rng = new RandomNumberGenerator { Seed = (ulong)site.Name.ToString().GetHashCode() };
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.Tau / n + rng.RandfRange(-0.04f, 0.04f);
            if (Mathf.Abs(Mathf.AngleDifference(a, rampA)) < 0.22f + 4f / rad) continue;
            float k = Mathf.Clamp(h / 2.4f, 0.8f, 4f) * rng.RandfRange(0.85f, 1.2f);
            var at = new Vector3(Mathf.Sin(a) * (rad + 0.4f * k), -h - 0.5f * k, Mathf.Cos(a) * (rad + 0.4f * k));
            if (Put(site, "VL_rock_dry", at, a + rng.RandfRange(-0.5f, 0.5f), new Vector3(k * 1.2f, k * 1.05f, k), false) != null) Scattered++;
        }
    }

    static StandardMaterial3D Flagstone()
    {
        var ramp = new Gradient();
        ramp.SetColor(0, new Color("#4a463e")); ramp.SetColor(1, new Color("#8a8374"));
        ramp.AddPoint(0.1f, new Color("#625d52"));
        ramp.AddPoint(0.5f, new Color("#77705f"));
        var tex = new NoiseTexture2D
        {
            Width = 256, Height = 256, Seamless = true, ColorRamp = ramp,
            Noise = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Cellular, CellularReturnType = FastNoiseLite.CellularReturnTypeEnum.Distance2Sub, Frequency = 0.045f, Seed = 11 },
        };
        return new StandardMaterial3D { AlbedoTexture = tex, Roughness = 0.9f, Uv1Triplanar = true, Uv1WorldTriplanar = true, Uv1Scale = Vector3.One / (11.5f * 1.6f), TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic };
    }

    static StandardMaterial3D Heath()
    {
        var ramp = new Gradient();
        ramp.SetColor(0, new Color("#3f4632")); ramp.SetColor(1, new Color("#6b6450"));
        ramp.AddPoint(0.45f, new Color("#535a40"));
        ramp.AddPoint(0.7f, new Color("#5e5a44"));
        var tex = new NoiseTexture2D
        {
            Width = 256, Height = 256, Seamless = true, ColorRamp = ramp,
            Noise = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, FractalOctaves = 4, Frequency = 0.02f, Seed = 7 },
        };
        return new StandardMaterial3D { AlbedoTexture = tex, Roughness = 0.95f, Uv1Triplanar = true, Uv1WorldTriplanar = true, Uv1Scale = Vector3.One / 24f, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic };
    }

    /// <summary>The r4 pools: dark still water, not grey slabs.</summary>
    void Pools()
    {
        var water = new StandardMaterial3D { AlbedoColor = new Color("#2f4a4e") { A = 0.85f }, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.08f, Metallic = 0.1f };
        foreach (var m in Level.Markers.Values.Where(x => x.GetMeta("kind", "").AsString() == "water_pool"))
            if (m.GetNodeOrNull<CsgBox3D>("Shape") is { } s)
            {   // round pools, not slabs: the box stays for the logic, a disc of water draws instead
                Remiris.World.LayerSwap.Set(s, 0); s.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                var disc = new MeshInstance3D { Name = "PoolWater", Mesh = new CylinderMesh { TopRadius = s.Size.X * 0.5f, BottomRadius = s.Size.X * 0.5f, Height = 0.06f, RadialSegments = 40 }, MaterialOverride = water, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                disc.AddToGroup("no_batch");
                m.AddChild(disc); disc.Position = s.Position;
                var rim = Put(m, "VL_rock_dry", new Vector3(s.Size.X * 0.45f, -0.35f, 0f), 0.6f, Vector3.One * 0.45f, false);
                if (rim != null) Scattered++;
            }
    }

    /// <summary>The Keeper's landmark: a giant dead pylon (twice the r1 one) in place of the grey column.</summary>
    void Landmark()
    {
        if (Level.Geometry?.GetNodeOrNull<CsgCylinder3D>("Landmark") is not { } mark) return;
        var at = mark.Position - Vector3.Up * mark.Height * 0.5f;
        if (Put(Level.Geometry, "VL_pylon_dead", at, 0.4f, Vector3.One * 2f, false) is { } p) { Remiris.World.LayerSwap.Set(mark, 0); mark.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; Looks["landmark"] = p; }
    }

    // ------------------------------------------------------------------ scatter: horizon pylons, outcrops, copper roots
    void Scatter()
    {
        var ground = Level.OpenGround;
        var sites = Level.Data.AllRooms.Where(r => r.Open).ToList();
        if (Level.Data.Keeper != null && !sites.Contains(Level.Data.Keeper)) sites.Add(Level.Data.Keeper);
        var walks = new List<(Vector3 a, Vector3 b)>();
        for (int i = 1; i < sites.Count; i++) walks.Add((sites[i - 1].At with { Y = 0 }, sites[i].At with { Y = 0 }));
        foreach (var s in sites) if (Level.RampFoot(s.Id) is { } foot) walks.Add((s.At with { Y = 0 }, foot with { Y = 0 }));
        bool Clear(Vector3 p, float pad)
        {
            foreach (var s in sites) if ((s.At with { Y = 0 }).DistanceTo(p) < s.Radius + pad + 6f) return false;
            foreach (var (a, b) in walks)
            {
                var ab = b - a; float t = Mathf.Clamp((p - a).Dot(ab) / Mathf.Max(ab.LengthSquared(), 0.01f), 0f, 1f);
                if ((a + ab * t).DistanceTo(p) < pad + 7f) return false;
            }
            return true;
        }
        var rng = new RandomNumberGenerator { Seed = 5150 };
        float y = Level.Geometry?.GetNodeOrNull<CsgBox3D>("Ground") is { } g ? g.Position.Y + 0.25f : 0f;
        // two lines of dead pylons to the horizon, west and east of the route, walking north
        for (int line = 0; line < 2; line++)
            for (int i = 0; i < HorizonPylons / 2; i++)
            {
                float z = ground.Position.Y + 40f + i * (ground.Size.Y - 80f) / (HorizonPylons / 2 - 1);
                float x = (line == 0 ? -1f : 1f) * (110f + 18f * Mathf.Sin(i * 1.3f + line)) + 30f;
                var p = new Vector3(x, y, z);
                if (!Clear(p, 4f)) continue;
                if (Put(_art, "VL_pylon_dead", p, rng.RandfRange(-0.15f, 0.15f) + (line == 0 ? 0f : Mathf.Pi), Vector3.One * rng.RandfRange(0.85f, 1.1f), false) != null) Scattered++;
            }
        int Strew(string id, int count, float pad, float s0, float s1, float sink)
        {
            int n = 0;
            for (int tries = 0; n < count && tries < count * 12; tries++)
            {
                var p = new Vector3(rng.RandfRange(ground.Position.X + 20f, ground.End.X - 20f), y - sink, rng.RandfRange(ground.Position.Y + 20f, ground.End.Y - 20f));
                if (!Clear(p, pad)) continue;
                if (Put(_art, id, p, rng.RandfRange(0f, Mathf.Tau), Vector3.One * rng.RandfRange(s0, s1), false) != null) n++;
            }
            return n;
        }
        Scattered += Strew("VL_rock_dry", Outcrops, 3f, 0.8f, 2.4f, 0.3f);
        Scattered += Strew("VL_copper_roots", RootPatches, 2f, 0.9f, 1.6f, 0f);
    }

    // ------------------------------------------------------------------ helpers
    void DressMarker(string id, string piece, float scale, bool changes, float sink = 0f)
    {
        if (!Level.Markers.TryGetValue(id, out var m)) return;
        if (Put(m, piece, Vector3.Down * sink, 0f, Vector3.One * scale, changes) is not { } look) return;
        Grey(m); Looks[id] = look;
    }

    /// <summary>A VoltKit block (switch post, line post) wears a piece standing on its foot; the box keeps its collision.</summary>
    void OverBlock(CsgBox3D b, string piece, float scale, bool changes)
    {
        if (Put(b, piece, Vector3.Down * b.Size.Y * 0.5f, 0f, Vector3.One * scale, changes) is not { } look) return;
        Remiris.World.LayerSwap.Set(b, 0); b.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        Looks[b.Name] = look;
    }

    static Node3D Put(Node3D parent, string id, Vector3 at, float yaw, Vector3 scale, bool changes)
    {
        if (ProxyArt.Make($"pieces/{id}.glb") is not { } p) return null;
        ProxyArt.Mark(p);
        p.Name = "PropLook_" + id;
        if (changes) p.AddToGroup("no_batch"); else p.AddToGroup(Remiris.World.StaticBatcher.ArtGroup);
        parent.AddChild(p);
        p.Position = at; p.Rotation = new Vector3(0f, yaw, 0f); p.Scale = scale;
        return p;
    }

    /// <summary>A marker's grey shapes stop drawing (collision, logic, lights and status hosts stay).</summary>
    static void Grey(Node n)
    {
        if (n is GeometryInstance3D g0 && !g0.Name.ToString().StartsWith("PropLook")) { Remiris.World.LayerSwap.Set(g0, 0); g0.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
        foreach (var c in n.GetChildren())
            if (c is GeometryInstance3D g && !c.Name.ToString().StartsWith("PropLook")) { Remiris.World.LayerSwap.Set(g, 0); g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
    }

    static StandardMaterial3D Tone(string hex) => new() { AlbedoColor = new Color(hex), Roughness = 0.8f };
}
