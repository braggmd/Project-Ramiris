using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31: how the island castle and its ring tower look, and how the climb feels. A quay, a walled court with one low
/// stone for each Head of the Flame who was shown the tower, a round tower with no roof, and above it the stair in pieces, hanging in the dark on the
/// way to the ring. The dusk goes out as the player climbs, and the pull on the player weakens. The block-out keeps the collision;
/// `--old-tower` shows its boxes again.</summary>
public partial class RingTowerKit
{
    public static bool LookOn = !OS.GetCmdlineUserArgs().Contains("--old-tower");
    static readonly Color Lime = new("#8E8A88"), LimeLow = new("#5E5B60"), Pale = new("#B4B0A8"), Rock = new("#34343C"), Slate = new("#3A3F4C"), Iron = new("#26262A"), Oak = new("#4A3626"), Tallow = new("#FFC98A"), Teal = new("#7FE0D4"), Gold = new("#F0DCA0");
    public Node3D Place { get; private set; }
    public int PlaceTriangles { get; private set; }
    /// <summary>0 in the court, 1 once the night has gone altogether.</summary>
    public float Dark { get; private set; }
    RoadLight _sky; StandardMaterial3D _starMat, _sea; MeshInstance3D _air; bool _pulled;

    void Put(Mason m, string name, bool shadow = true, float range = 900f)
    {
        var o = m.Build(Place, range); if (o == null) return; o.Name = name; PlaceTriangles += m.Triangles;
        o.CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off;
    }
    void Glim(Vector3 at, float reach, float power, Color c) { var l = new OmniLight3D { Name = "Glim", LightColor = c, OmniRange = reach, LightEnergy = power, LightSpecular = 0.3f, DistanceFadeEnabled = true, DistanceFadeBegin = 55f, DistanceFadeLength = 15f }; Place.AddChild(l); l.Position = at; }

    void PlaceBuild(CsgShape3D ring, CsgShape3D moon)
    {
        Stop("SeaDoor", Room("rt_landing").At + new Vector3(0f, 3f, -0.6f), new Vector3(8f, 7f, 0.6f));
        var tr = Room("rt_tower"); Stop("FarDoor", tr.At + new Vector3(0f, 3f, tr.Radius * 2f + 0.5f), new Vector3(6f, 7f, 1f));   // the round room's second doorway leads nowhere
        if (!LookOn || !ProxyArt.On) return;
        Place = new Node3D { Name = "TowerPlace" }; Place.AddToGroup("no_batch"); AddChild(Place); Place.GlobalTransform = Level.GlobalTransform;
        foreach (var g in Level.Geometry.FindChildren("*", "CSGShape3D", true, false).Concat(Level.Markers.Values.SelectMany(v => v.FindChildren("*", "CSGShape3D", true, false))).OfType<CsgShape3D>().Append(ring).Append(moon)) NotDrawn(g);
        foreach (var l in Level.GetChildren().OfType<OmniLight3D>()) l.Visible = false;
        foreach (var b in GetChildren().OfType<StaticBody3D>()) if (b.Name.ToString() is var n && (n.StartsWith("Stair_") || n.StartsWith("Piece_"))) foreach (var mi in b.GetChildren().OfType<MeshInstance3D>()) { b.RemoveChild(mi); mi.QueueFree(); }
        PlaceSea(); PlaceQuay(); PlaceCourt(); PlaceTower(); PlacePieces(); PlaceSky();
        if (P == null) return;
        _sky = RoadLight.Raise(Level, "ring_island");
        if (_sky?.GetNodeOrNull<DirectionalLight3D>("RoadSun") is { } sun) sun.LookAtFromPosition(MoonAt, Centre + Vector3.Up * 20f, Vector3.Up);   // the light here is the second moon's
        Remiris.World.SkyDriver.OffWorld = true;
    }

    // ------------------------------------------------------------------ what lies round it
    void PlaceSea()
    {
        var noise = new NoiseTexture2D { Width = 256, Height = 256, Seamless = true, AsNormalMap = true, BumpStrength = 5f, Noise = new FastNoiseLite { Seed = 5, Frequency = 0.018f, NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth } };
        _sea = new StandardMaterial3D { AlbedoColor = new Color("#0E1626"), Roughness = 0.24f, MetallicSpecular = 0.6f, NormalEnabled = true, NormalTexture = noise, NormalScale = 0.6f, Uv1Scale = new Vector3(150f, 150f, 1f) };
        Place.AddChild(new MeshInstance3D { Name = "Sea", Mesh = new PlaneMesh { Size = new Vector2(3000f, 3000f) }, MaterialOverride = _sea, Position = new Vector3(0f, -3.2f, 0f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        var m = new Mason(901);
        var court = Room("rt_court"); var tower = Room("rt_tower");
        void Crag(Vector3 at, float r) { for (int k = 0; k < 3; k++) m.Round(new Vector3(r * m.R(0.6f, 1f), r * m.R(0.5f, 0.9f), r * m.R(0.6f, 1f)), at + new Vector3(m.R(-r, r) * 0.6f, m.R(-0.4f, 0.1f) * r, m.R(-r, r) * 0.6f), Rock, Pat.Earth, 9, 6, 0.13f, 0.5f); }
        for (float z = court.At.Z - 2f; z < court.At.Z + court.L; z += 6f) foreach (float s in new[] { -1f, 1f }) Crag(new Vector3(s * (court.W * 0.5f + 3.6f), -2.2f, z), m.R(2.4f, 4f));
        for (int i = 0; i < 9; i++) { float a = Mathf.Pi * (0.05f + 0.9f * i / 8f); Crag(tower.At + new Vector3(Mathf.Cos(a) * 14f, -2.4f, tower.Radius + Mathf.Sin(a) * 14f), m.R(2.6f, 4.4f)); }
        foreach (float s in new[] { -1f, 1f }) { Crag(new Vector3(s * 13f, -2.8f, 5f), 2.6f); Crag(new Vector3(s * 26f, -3.4f, -8f), 2f); }
        Put(m, "Rocks", true, 260f);
        // the city it came from, low on the water behind: dark, but for the districts the Flame is holding
        var c = new Mason(902); var ink = new Color("#10131F");
        for (int i = 0; i < 90; i++)
        {
            float x = c.R(-300f, 300f), near = 1f - Mathf.Abs(x) / 300f, z = -c.R(400f, 520f), h = 8f + c.R(4f, 20f) + 34f * near * near * c.R(0.4f, 1f), w = c.R(9f, 24f);
            c.Box(new Vector3(w, h, 10f), new Vector3(x, h * 0.5f - 3.2f, z), ink, Pat.Plain, 1.6f, 0.8f);
            if (c.Chance(0.3f)) for (int k = 0; k < 4; k++) c.Lamp(new Vector3(0.7f, 0.9f, 0.2f), new Vector3(x + c.R(-w, w) * 0.4f, c.R(1f, h * 0.7f), z + 5.2f), Teal);
        }
        Put(c, "City", false);
    }

    /// <summary>A wall's top: blocks and gaps along a line, some of them long gone.</summary>
    static void Teeth(Mason m, Vector3 a, Vector3 b, float thick, Color c)
    {
        float len = a.DistanceTo(b); int n = Mathf.Max(1, Mathf.RoundToInt(len / 2.2f)); bool across = Mathf.Abs(b.X - a.X) > Mathf.Abs(b.Z - a.Z);
        for (int i = 0; i < n; i++) if (!m.Chance(0.16f)) { float h = m.R(0.75f, 1.2f); m.Box(across ? new Vector3(1.25f, h, thick) : new Vector3(thick, h, 1.25f), a.Lerp(b, (i + 0.5f) / n) + Vector3.Up * h * 0.5f, c, Pat.Ashlar, 0.95f, 1.1f); }
    }
    /// <summary>A lantern on an iron arm: tallow, no oil. The light itself is set apart.</summary>
    static void Lantern(Mason m, Vector3 at, Vector3 outward)
    {
        m.Limb(new[] { at, at + outward * 0.35f + Vector3.Up * 0.12f, at + outward * 0.6f }, 0.03f, 0.03f, Iron, Pat.Metal, 4);
        m.Frame(at + outward * 0.6f + Vector3.Down * 0.28f, 0f, () => { m.Box(new Vector3(0.24f, 0.05f, 0.24f), Vector3.Up * 0.2f, Iron, Pat.Metal); m.Box(new Vector3(0.24f, 0.05f, 0.24f), Vector3.Down * 0.2f, Iron, Pat.Metal); m.Lamp(new Vector3(0.16f, 0.34f, 0.16f), Vector3.Zero, Tallow); });
    }

    void PlaceQuay()
    {
        var r = Room("rt_landing"); var m = new Mason(903) { At = new Transform3D(Basis.Identity, r.At) }; float hw = r.W * 0.5f;
        m.Box(new Vector3(r.W + 1f, 4f, r.L + 0.6f), new Vector3(0f, -1.98f, r.L * 0.5f), LimeLow, Pat.Flags, 0.6f, 1.2f);
        foreach (float s in new[] { -1f, 1f })
        {
            m.Box(new Vector3(0.6f, 1.0f, r.L), new Vector3(s * (hw + 0.2f), 0.5f, r.L * 0.5f), Lime, Pat.Ashlar, 0.8f, 1.1f); m.Box(new Vector3(0.8f, 0.14f, r.L + 0.2f), new Vector3(s * (hw + 0.2f), 1.05f, r.L * 0.5f), Pale, Pat.Plain);
            m.Box(new Vector3(hw - 2f, 1.0f, 0.6f), new Vector3(s * (hw + 2f) * 0.5f, 0.5f, -0.2f), Lime, Pat.Ashlar, 0.8f, 1.1f); m.Box(new Vector3(hw - 1.8f, 0.14f, 0.8f), new Vector3(s * (hw + 2f) * 0.5f, 1.05f, -0.2f), Pale, Pat.Plain);
            m.Drum(0.2f, 0.15f, 1.3f, new Vector3(s * 2.3f, 0f, -0.1f), Oak, Pat.Bark, 7); m.Drum(0.18f, 0.18f, 0.12f, new Vector3(s * 2.3f, 0.9f, -0.1f), Iron, Pat.Metal, 7);
        }
        // the boat, tied up at the steps
        m.Frame(new Transform3D(Basis.FromEuler(new Vector3(0f, 0.12f, 0.05f)), new Vector3(0.6f, -2.9f, -3.4f)), () =>
        {
            const int n = 10; Vector3 Rim(int i, float s) { float t = i / (float)n * 2f - 1f; return new Vector3(s * 0.95f * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t * t * t)), 0.75f + 0.45f * t * t, t * 2.9f); }
            Vector3 Keel(int i) { float t = i / (float)n * 2f - 1f; return new Vector3(0f, 0.1f + 0.7f * t * t * t * t, t * 2.6f); }
            for (int i = 0; i < n; i++) foreach (float s in new[] { -1f, 1f }) { Vector3 a = Rim(i, s), b = Rim(i + 1, s), c = Keel(i + 1), d = Keel(i); m.Quad(a, b, c, d, Oak, Pat.Planks, 1f, 0.6f); m.Quad(b, a, d, c, Oak, Pat.Planks, 0.7f, 0.5f); m.Limb(new[] { a, b }, 0.05f, 0.05f, Oak.Lightened(0.15f), Pat.Planks, 4); }
            foreach (float z in new[] { -1f, 0.9f }) m.Box(new Vector3(1.6f, 0.06f, 0.35f), new Vector3(0f, 0.62f, z), Oak.Lightened(0.1f), Pat.Planks);
            m.Limb(new[] { new Vector3(-1.2f, 0.95f, -1.5f), new Vector3(0.3f, 0.75f, 1.9f) }, 0.035f, 0.03f, Oak.Lightened(0.2f), Pat.Plain, 5);
        });
        m.Limb(new[] { new Vector3(2.3f, 0.95f, -0.1f), new Vector3(1.8f, -0.6f, -0.9f), new Vector3(1f, -1.8f, -1.2f) }, 0.03f, 0.03f, new Color("#8A7A5C"), Pat.Plain, 4);
        // the last resting stone before the ring
        if (r.Objects.FirstOrDefault(o => o.Id == "rt_save") is { } sv) m.Frame(sv.Pos, 0f, () => { m.Drum(0.5f, 0.42f, 0.22f, Vector3.Zero, LimeLow, Pat.Plain, 10); m.Drum(0.27f, 0.2f, 0.72f, Vector3.Up * 0.22f, Pale, Pat.Plain, 8); m.Ball(new Vector3(0.17f, 0.2f, 0.17f), Vector3.Up * 1.08f, Teal, glow: true, sides: 8, rings: 6); });
        // the castle's face
        float cw = Level.Data.CorridorW, ch = Level.Data.CorridorH, half = Room("rt_court").W * 0.5f + 1.2f; const float H = 11f; float z0 = r.L + 0.2f;
        foreach (float s in new[] { -1f, 1f })
        {
            m.Box(new Vector3(half - cw * 0.5f, H + 3f, 1.4f), new Vector3(s * (half + cw * 0.5f) * 0.5f, H * 0.5f - 1.5f, z0 + 0.7f), Lime, Pat.Ashlar, 0.55f, 1.05f); m.Box(new Vector3(half - cw * 0.5f, 0.35f, 1.8f), new Vector3(s * (half + cw * 0.5f) * 0.5f, H - 0.9f, z0 + 0.7f), Pale, Pat.Plain);
            Teeth(m, new Vector3(s * (cw * 0.5f + 1.5f), H, z0 + 0.7f), new Vector3(s * half, H, z0 + 0.7f), 0.7f, Lime);
            m.Drum(2.5f, 2.2f, H + 5.5f, new Vector3(s * (cw * 0.5f + 2.2f), -2f, z0 + 0.9f), Lime, Pat.Ashlar, 14, 0.55f, 1.05f); m.Drum(2.55f, 2.6f, 0.5f, new Vector3(s * (cw * 0.5f + 2.2f), H + 3.2f, z0 + 0.9f), Pale, Pat.Plain, 14);
            if (s < 0f) m.Drum(2.8f, 0f, 4.2f, new Vector3(s * (cw * 0.5f + 2.2f), H + 3.7f, z0 + 0.9f), Slate, Pat.Tiles, 14);   // the other one lost its roof
            else for (int i = 0; i < 9; i++) { float a = Mathf.Tau * i / 9f; m.Frame(new Vector3(s * (cw * 0.5f + 2.2f) + Mathf.Sin(a) * 2.2f, H + 3.7f, z0 + 0.9f + Mathf.Cos(a) * 2.2f), a, () => m.Box(new Vector3(1f, m.R(0.4f, 1.9f), 0.5f), Vector3.Up * 0.5f, Lime, Pat.Ashlar)); }
            Lantern(m, new Vector3(s * (cw * 0.5f + 0.9f), 3.3f, z0 - 0.6f), Vector3.Forward);
        }
        m.Box(new Vector3(cw + 0.4f, H - ch, 1.4f), new Vector3(0f, (H + ch) * 0.5f, z0 + 0.7f), Lime, Pat.Ashlar, 0.85f, 1.05f); m.Box(new Vector3(cw + 1f, 0.6f, 1.8f), new Vector3(0f, ch + 0.3f, z0 + 0.7f), Pale, Pat.Plain);
        for (int i = 0; i < 6; i++) m.Box(new Vector3(0.09f, 1.5f, 0.09f), new Vector3((i - 2.5f) * 0.62f, ch - 0.7f, z0 + 1.6f), Iron, Pat.Metal);   // the grate, up
        Put(m, "Quay"); Glim(r.At + new Vector3(0f, 3.4f, z0 - 1.6f), 13f, 1.6f, Tallow); Glim(r.At + new Vector3(5f, 1.8f, 8f), 6f, 0.7f, Teal);
        var t = new Mason(904); foreach (var co in Level.Geometry.GetChildren().OfType<Node3D>().Where(c => c.Name.ToString().StartsWith("Corridor_"))) foreach (var b in co.FindChildren("*", "CSGBox3D", true, false).OfType<CsgBox3D>().Where(b => b.Operation == CsgShape3D.OperationEnum.Union)) PrisonLook.Retrace(t, b, Place, LimeLow, Pat.Ashlar);
        Put(t, "Gateways");
    }

    void PlaceCourt()
    {
        var r = Room("rt_court"); var m = new Mason(905) { At = new Transform3D(Basis.Identity, r.At) }; float hw = r.W * 0.5f, cw = Level.Data.CorridorW, ch = Level.Data.CorridorH; const float H = 9f;
        m.Box(new Vector3(r.W + 2f, 0.5f, r.L + 0.6f), new Vector3(0f, -0.23f, r.L * 0.5f), LimeLow, Pat.Setts, 0.9f, 1f);
        m.Box(new Vector3(3.4f, 0.06f, r.L), new Vector3(0f, 0.02f, r.L * 0.5f), Pale.Darkened(0.2f), Pat.Flags);   // the way everybody was walked along
        foreach (float s in new[] { -1f, 1f })
        {
            m.Box(new Vector3(1.4f, H + 3f, r.L + 2.4f), new Vector3(s * (hw + 0.72f), H * 0.5f - 1.5f, r.L * 0.5f), Lime, Pat.Ashlar, 0.6f, 1.05f); m.Box(new Vector3(1.8f, 0.3f, r.L + 2.4f), new Vector3(s * (hw + 0.72f), H - 0.8f, r.L * 0.5f), Pale, Pat.Plain);
            Teeth(m, new Vector3(s * (hw + 0.72f), H, 0f), new Vector3(s * (hw + 0.72f), H, r.L), 0.7f, Lime);
            for (float z = 5f; z < r.L; z += 6.6f) { m.Box(new Vector3(0.7f, H * 0.72f, 1.2f), new Vector3(s * (hw - 0.2f), H * 0.36f, z), Lime, Pat.Ashlar, 0.6f, 1f); m.Box(new Vector3(0.9f, 0.3f, 1.4f), new Vector3(s * (hw - 0.2f), H * 0.74f, z), Pale, Pat.Plain); }
            foreach (float x in new[] { 0f, r.L }) m.Box(new Vector3(hw - cw * 0.5f, H, 0.6f), new Vector3(s * (hw + cw * 0.5f) * 0.5f, H * 0.5f, x + (x > 0f ? 0.32f : -0.05f)), Lime, Pat.Ashlar, 0.6f, 1.05f);
            Teeth(m, new Vector3(s * 8f, H, r.L + 0.4f), new Vector3(s * hw, H, r.L + 0.4f), 0.7f, Lime);
            // one low stone for every Head who was shown the tower and told to wait
            for (int i = 0; i < 6; i++)
            {
                var at = new Vector3(s * (6.4f + (i % 2) * 0.5f), 0f, 4.5f + i * 3.6f); float h = m.R(0.95f, 1.3f); int k = i;
                m.Frame(at, -s * Mathf.Pi * 0.5f + m.R(-0.08f, 0.08f), () =>
                {
                    m.Box(new Vector3(0.9f, 0.18f, 0.5f), Vector3.Up * 0.09f, LimeLow, Pat.Plain); m.Box(new Vector3(0.66f, h, 0.24f), Vector3.Up * (h * 0.5f + 0.1f), Pale, Pat.Plaster, 0.75f, 1.05f); m.Drum(0.05f, 0.05f, 0.03f, Vector3.Zero, Pale);
                    if (!(s > 0f && k == 5)) m.Lamp(new Vector3(0.03f, h * 0.55f, 0.02f), new Vector3(0f, h * 0.55f + 0.1f, 0.13f), Teal);   // the last one has no light cut in it yet
                });
                Stop($"Head{(s < 0f ? "L" : "R")}{i}", r.At + at + Vector3.Up * 0.6f, new Vector3(0.4f, 1.3f, 0.8f));
            }
            Lantern(m, new Vector3(s * (cw * 0.5f + 0.9f), 3.4f, r.L - 0.05f), Vector3.Forward);
        }
        foreach (var (z, up) in new[] { (-0.05f, 0f), (r.L + 0.32f, 0f) }) { m.Box(new Vector3(cw + 0.2f, H - ch, 0.6f), new Vector3(0f, (H + ch) * 0.5f, z), Lime, Pat.Ashlar, 0.9f, 1.05f); m.Box(new Vector3(cw + 1f, 0.5f, 0.9f), new Vector3(0f, ch + 0.25f, z), Pale, Pat.Plain); }
        Put(m, "Court"); Glim(r.At + new Vector3(0f, 3.4f, r.L - 1.4f), 15f, 1.8f, Tallow); foreach (float s in new[] { -1f, 1f }) Glim(r.At + new Vector3(s * 5f, 1.6f, 13f), 12f, 0.7f, Teal);
        // the tower door: iron on oak
        if (Level.Doors.TryGetValue("rt_tower_door", out var d) && d.Body != null)
        {
            var k = new Mason(906); k.Box(new Vector3(cw, ch, 0.36f), Vector3.Zero, Oak, Pat.Planks, 0.7f, 1f); foreach (float y in new[] { -1.7f, 0f, 1.7f }) k.Box(new Vector3(cw, 0.22f, 0.44f), new Vector3(0f, y, 0f), Iron, Pat.Metal);
            k.Frame(new Transform3D(Basis.FromEuler(new Vector3(-Mathf.Pi * 0.5f, 0f, 0f)), new Vector3(0f, 0f, -0.2f)), () => { for (int i = 0; i < 16; i++) { float a = Mathf.Tau * i / 16f, b = Mathf.Tau * (i + 1) / 16f; k.Limb(new[] { new Vector3(Mathf.Cos(a), 0.05f, Mathf.Sin(a)) * new Vector3(0.8f, 1f, 0.8f), new Vector3(Mathf.Cos(b), 0.05f, Mathf.Sin(b)) * new Vector3(0.8f, 1f, 0.8f) }, 0.08f, 0.08f, Pale, Pat.Plain, 6); } });
            foreach (var c in d.Body.FindChildren("*", "CSGShape3D", true, false).OfType<CsgShape3D>()) NotDrawn(c); if (d.Body is GeometryInstance3D self) NotDrawn(self);
            var o = k.Build(d.Body, 400f); if (o != null) o.Name = "Look";
        }
    }

    void PlaceTower()
    {
        var r = Room("rt_tower"); var m = new Mason(907) { At = new Transform3D(Basis.Identity, Level.ToLocal(Centre)) }; float R0 = r.Radius, R1 = r.Radius + 1.1f, H = r.H, cw = Level.Data.CorridorW + 0.2f, ch = Level.Data.CorridorH; const int N = 40; const float Row = 2.6f; int rows = Mathf.RoundToInt(H / Row);
        Vector3 At(float a, float y, float rad) => new(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad);
        float door = -Mathf.Pi * 0.5f; float gap = Mathf.Asin(cw * 0.5f / R0);
        // each ring of stones a shade of its own; the doorway is left out, and a slit every fifth stone from the second ring up
        for (int j = 0; j < rows + 1; j++) for (int i = 0; i < N; i++)
        {
            float a = Mathf.Tau * i / N, b = Mathf.Tau * (i + 1) / N, mid = (a + b) * 0.5f, y0 = j * H / rows, y1 = (j + 1) * H / rows;
            if (j == rows) { if (m.Chance(0.35f)) continue; y1 = y0 + m.R(0.5f, 2.2f); }   // the broken crown
            float off = Mathf.Abs(Mathf.Wrap(mid - door, -Mathf.Pi, Mathf.Pi)); if (off < gap && y1 <= ch + 0.3f) continue; if (off < gap && y0 < ch) y0 = ch;
            var tone = Pale.Darkened(m.R(0f, 0.1f)); float lo = Mathf.Lerp(0.6f, 0.95f, j / (float)rows), hi = Mathf.Lerp(0.6f, 0.95f, (j + 1f) / rows);
            m.Quad(At(b, y0, R1), At(a, y0, R1), At(a, y1, R1), At(b, y1, R1), tone, Pat.Ashlar, lo, hi); m.Quad(At(a, y0, R0), At(b, y0, R0), At(b, y1, R0), At(a, y1, R0), tone, Pat.Ashlar, lo * 0.9f, hi * 0.9f);
            if (j >= rows - 1) { m.Quad(At(a, y1, R0), At(b, y1, R0), At(b, y1, R1), At(a, y1, R1), tone, Pat.Plain); m.Quad(At(a, y0, R0), At(a, y0, R1), At(a, y1, R1), At(a, y1, R0), tone, Pat.Plain, 0.8f, 0.8f); m.Quad(At(b, y0, R1), At(b, y0, R0), At(b, y1, R0), At(b, y1, R1), tone, Pat.Plain, 0.8f, 0.8f); }
            if (j is > 1 && j < rows && (i + j * 3) % 8 == 0)
                m.Frame(new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(-Mathf.Cos(mid), -Mathf.Sin(mid))), At(mid, (y0 + y1) * 0.5f, R0)), () => { m.Box(new Vector3(0.62f, 1.9f, 0.1f), Vector3.Zero, LimeLow, Pat.Plain); m.Lamp(new Vector3(0.2f, 1.5f, 0.04f), new Vector3(0f, 0f, 0.05f), new Color("#3C4768")); m.Box(new Vector3(0.24f, 1.5f, 0.06f), new Vector3(0f, 0f, -1.12f), new Color("#0B0C12")); });
        }
        foreach (float y in new[] { Row * 2f, Row * 6f, H - 0.4f }) for (int i = 0; i < N; i++) { float a = Mathf.Tau * i / N, b = Mathf.Tau * (i + 1) / N; m.Quad(At(b, y, R1 + 0.2f), At(a, y, R1 + 0.2f), At(a, y + 0.45f, R1 + 0.2f), At(b, y + 0.45f, R1 + 0.2f), Pale, Pat.Plain); m.Quad(At(b, y + 0.45f, R1 + 0.2f), At(a, y + 0.45f, R1 + 0.2f), At(a, y + 0.45f, R1), At(b, y + 0.45f, R1), Pale, Pat.Plain, 1.1f, 1.1f); }
        m.Drum(R0 + 0.3f, R0 + 0.3f, 0.3f, Vector3.Down * 0.28f, LimeLow, Pat.Flags, N); Put(m, "Wall");
        // the column and the stair on it: treads across a ramp, a kerb on the open side of each turn
        var c = new Mason(908) { At = new Transform3D(Basis.Identity, Level.ToLocal(Centre)) }; float ri = LevelTuning.StairInner - 0.1f; c.Drum(ri, ri, H + 4.5f, Vector3.Zero, Pale, Pat.Ashlar, 18, 0.7f, 0.95f); for (int i = 0; i < 6; i++) c.Drum(0.9f, 0.2f, c.R(0.6f, 2f), new Vector3(c.R(-1.6f, 1.6f), H + 4.4f, c.R(-1.6f, 1.6f)), Pale, Pat.Ashlar, 6);
        foreach (var (at, size) in _treads) c.Frame(new Transform3D(Basis.Identity, -Centre) * at, () =>
        {
            c.Box(size, Vector3.Zero, Lime, Pat.Flags, 0.7f, 1f); for (int k = -1; k <= 1; k++) c.Box(new Vector3(size.X, 0.035f, 0.08f), new Vector3(0f, size.Y * 0.5f + 0.012f, k * size.Z / 3f), Pale, Pat.Plain);
        });
        Put(c, "Stair");
        var l = new Mason(909) { At = new Transform3D(Basis.Identity, Level.ToLocal(Centre)) };
        for (int i = 0; i < 5; i++) { float h = 2.6f + i * 5.6f, a = -Mathf.Pi * 0.5f + h / LevelTuning.TowerTurnRise * Mathf.Tau; var way = -At(a, 0f, 1f); Lantern(l, At(a, h + 2.4f, R0 - 0.05f), way); Glim(Level.ToLocal(Centre) + At(a, h + 2f, R0 - 1.2f), 10f, 1.5f, Tallow); }
        Put(l, "Lanterns", false);
    }

    void PlacePieces()
    {
        var m = new Mason(910); int n = Hung.Count;
        for (int i = 0; i < n; i++)
        {
            var (at, size) = Hung[i]; float t = i / (n - 1f); bool last = i == n - 1; var tone = Lime.Lerp(PrisonLook.White.Darkened(0.2f), t); var h = size * 0.5f;
            m.Frame(Level.GlobalTransform.AffineInverse() * at, () =>
            {
                m.Box(size, Vector3.Down * h.Y, tone, last ? Pat.Plaster : Pat.Flags, 0.7f, 1.05f);
                if (!last) for (float z = -h.Z + 0.35f; z < h.Z; z += 0.62f) m.Box(new Vector3(size.X, 0.035f, 0.07f), new Vector3(0f, 0.012f, z), Pale.Lerp(PrisonLook.White, t), Pat.Plain);
                // what it broke off with, hanging under it
                int k = last ? 12 : 5; for (int j = 0; j < k; j++) m.Frame(new Transform3D(Basis.FromEuler(new Vector3(Mathf.Pi + m.R(-0.18f, 0.18f), m.R(0f, 6f), m.R(-0.18f, 0.18f))), new Vector3(m.R(-0.62f, 0.62f) * h.X, -size.Y + 0.05f, m.R(-0.62f, 0.62f) * h.Z)), () => m.Drum(m.R(0.55f, 1.1f) * (last ? 1.6f : 1f), m.R(0.05f, 0.2f), m.R(0.9f, 2.3f) * (last ? 2f : 1f), Vector3.Zero, tone, Pat.Ashlar, 7, 1f, 0.45f));
                foreach (float s in new[] { -1f, 1f }) { m.Lamp(new Vector3(0.05f, 0.05f, size.Z * 0.94f), new Vector3(s * (h.X - 0.02f), 0.01f, 0f), Gold.Lerp(PrisonLook.Light, t)); m.Lamp(new Vector3(size.X * 0.94f, 0.05f, 0.05f), new Vector3(0f, 0.01f, s * (h.Z - 0.02f)), Gold.Lerp(PrisonLook.Light, t)); }   // the edge can be seen in the dark
            });
            // crumbs of the same stair, turning in the gap
            for (int j = 0; j < 4; j++) { var p = Level.ToLocal(at.Origin) + new Vector3(m.R(-5f, 5f), m.R(-4f, 0.2f), m.R(-5f, 5f)); if (Hung.All(x => (Level.ToLocal(x.At.Origin) - p).Length() > 3.6f)) m.Box(Vector3.One * m.R(0.2f, 0.7f), p, tone, Pat.Ashlar, 0.6f, 1f, new Vector3(m.R(0f, 3f), m.R(0f, 3f), m.R(0f, 3f))); }
        }
        Put(m, "Pieces");
        // the ring: white stone standing on nothing, and the moon's own colour in it
        var ring = GetNodeOrNull<Node3D>("RingGate"); if (ring == null) return;
        var g = new Mason(911) { At = Level.GlobalTransform.AffineInverse() * ring.GlobalTransform }; var pts = new List<Vector3>(); for (int i = 0; i <= 36; i++) { float a = Mathf.Tau * i / 36f; pts.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2.2f); }
        g.Limb(pts, 0.34f, 0.34f, PrisonLook.White, Pat.Plaster, 9);
        for (int i = 0; i < 12; i++) { float a = Mathf.Tau * i / 12f; g.Frame(new Transform3D(new Basis(Vector3.Up, -a), new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 2.2f), () => { g.Box(new Vector3(0.86f, 0.78f, 0.2f), Vector3.Zero, PrisonLook.BlackLit, Pat.Plain); g.Lamp(new Vector3(0.9f, 0.05f, 0.05f), new Vector3(0f, 0f, 0.13f), PrisonLook.Light); }); }
        Put(g, "Ring");
        _air = new MeshInstance3D { Name = "Air", Mesh = new CylinderMesh { TopRadius = 1.95f, BottomRadius = 1.95f, Height = 0.02f, RadialSegments = 32 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = Gold with { A = 0.4f }, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, DisableFog = true } };
        Place.AddChild(_air); _air.GlobalTransform = ring.GlobalTransform; Glim(Level.ToLocal(ring.GlobalPosition), 12f, 1.6f, Gold);
    }

    void PlaceSky()
    {
        var stars = MoonLook.StarField(Place, Level.ToLocal(Centre)); _starMat = stars.MaterialOverride as StandardMaterial3D; stars.Visible = false;
        var craters = new NoiseTexture2D { Width = 512, Height = 256, Seamless = true, Noise = new FastNoiseLite { Seed = 12, NoiseType = FastNoiseLite.NoiseTypeEnum.Cellular, Frequency = 0.022f, FractalType = FastNoiseLite.FractalTypeEnum.Fbm, FractalOctaves = 3 }, ColorRamp = new Gradient { Offsets = new[] { 0f, 0.45f, 1f }, Colors = new[] { new Color("#8E7E58"), new Color("#D8C48C"), new Color("#F4E6BC") } } };
        var moon = new MeshInstance3D { Name = "MoonLook", Mesh = new SphereMesh { Radius = 60f, Height = 120f, RadialSegments = 48, Rings = 24 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoTexture = craters, AlbedoColor = new Color(0.92f, 0.9f, 0.86f), DisableFog = true } };
        Place.AddChild(moon); moon.GlobalPosition = MoonAt;
    }

    // ------------------------------------------------------------------ the climb
    void PlaceTick(float d)
    {
        float up = PlayerAt.Y - Base; if (up > 1e5f) return;
        Dark = Mathf.SmoothStep(LevelTuning.SkyFrom, LevelTuning.SkyTo, up);
        if (P != null && IsInstanceValid(P)) { float pull = Mathf.Lerp(1f, LevelTuning.SkyPull, Mathf.Clamp((up - LevelTuning.SkyFrom) / (Rise - LevelTuning.SkyFrom), 0f, 1f)); if (_pulled || pull < 1f) { Remiris.World.Ground.GravityScale = pull; _pulled = true; } }
        if (Place == null) return;
        _sky?.Between("ring_island", "ring_high", Dark);
        if (_sea != null) { _sea.Uv1Offset += new Vector3(0.004f, 0.0025f, 0f) * d; }
        if (Place.GetNodeOrNull<Node3D>("Stars") is { } s) { s.Visible = Dark > 0.05f; if (_starMat != null) _starMat.AlbedoColor = new Color(Dark, Dark, Dark); }
        if (Place.GetNodeOrNull<Node3D>("Sea") is { } sea) sea.Visible = Dark < 0.98f; if (Place.GetNodeOrNull<Node3D>("City") is { } city) city.Visible = Dark < 0.9f;
    }

    public override void _ExitTree()
    {
        if (_pulled) Remiris.World.Ground.GravityScale = 1f;
        if (_sky != null) Remiris.World.SkyDriver.OffWorld = false;
        base._ExitTree();
    }
}
