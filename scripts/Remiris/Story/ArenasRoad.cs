using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;

namespace Remiris.Story;

/// <summary>12/30 [DRAFT - Claude, PROTOTYPE sizes]: the last stretch of road before a labyrinth's door, where the fight written
/// for that road is played (Campaign.RoadFights). Four of them outdoors:
///   berry_slope   the Crowns, a bear on its berries on one side and the lamp cellars' mouth at the end
///   frozen_tarn   dusk snow and a frozen tarn under a cliff, where the wolves cross
///   tide_flats    the Shallows at low tide, black sludge between the rocks
///   warren_mouth  the gap in the ice the Rabbit Folk use
/// One shape: the way in is south (+z), the place the foes hold (<see cref="Arena.Camp"/>) is north of the middle, banks of rock
/// close both sides. The trees and rocks are the region's own pieces (ClimateDress), one MultiMesh a piece, looks only.
/// The things that burn, freeze and fall come from data/levels/encounter_chem.json, laid out from Camp.</summary>
public partial class Arena
{
    /// <summary>Where the foes of this road's fight are (null = the campaign looks for a place round the player).</summary>
    public Vector3? Camp;
    /// <summary>Past them: reaching it unhunted wins a fight that can be slipped.</summary>
    public Vector3? Past;

    const float RoadHalf = 22f, RoadSouth = 40f, RoadNorth = -40f;

    sealed record RoadLook(string Ground, string Dark, string Rock, string RockDark, string Path, (string piece, float min, float max)[] Trees, (string piece, float min, float max, int count)[] Low);
    static readonly Dictionary<string, RoadLook> RoadLooks = new()
    {
        ["berry_slope"] = new("#76874E", "#5F723F", "#7E776A", "#5A5449", "#94825E",
            new[] { ("crowns_beech", 0.8f, 1.3f), ("crowns_beech", 0.8f, 1.3f), ("ice_fir_bare", 0.9f, 1.2f) },
            new[] { ("crowns_bracken", 0.8f, 1.6f, 46), ("crowns_cut_blocks", 0.8f, 1.1f, 3), ("crowns_survey_post", 1f, 1f, 2) }),
        ["frozen_tarn"] = new("#C9D3DE", "#A9B6C6", "#6B7078", "#484D55", "#AEB8C4",
            new[] { ("ice_fir_snow", 0.8f, 1.3f), ("ice_fir_snow", 0.8f, 1.3f), ("ice_fir_bare", 0.8f, 1.2f), ("ice_spire", 0.9f, 1.6f) },
            new[] { ("ice_drift", 0.8f, 1.6f, 16), ("ice_boulder_snow", 0.4f, 0.8f, 7), ("ice_cairn", 1f, 1f, 2) }),
        ["tide_flats"] = new("#B8AE98", "#9A9382", "#666C6A", "#474D4C", "#A89C84",
            new[] { ("coast_pine", 0.8f, 1.3f), ("coast_pine", 0.8f, 1.2f), ("coast_sea_stack", 0.7f, 1.1f) },
            new[] { ("coast_dune_grass", 0.7f, 1.3f, 22), ("coast_driftwood", 0.8f, 1.3f, 5), ("coast_tide_rocks", 0.6f, 1.1f, 9), ("coast_kelp_line", 1f, 1.5f, 10) }),
        ["warren_mouth"] = new("#BCC8D6", "#9AA8BA", "#565B64", "#3A3E46", "#A2AEBC",
            new[] { ("ice_spire", 1f, 1.8f), ("ice_fir_bare", 0.8f, 1.1f), ("fs_shard_cluster", 0.8f, 1.3f) },
            new[] { ("ice_drift", 0.8f, 1.8f, 20), ("ice_boulder_snow", 0.4f, 0.9f, 9) }),
    };
    public static bool IsRoad(string kind) => RoadLooks.ContainsKey(kind);

    /// <summary>One MultiMesh of a region piece.</summary>
    void Scatter(string piece, List<Transform3D> at, bool shadow)
    {
        if (at.Count == 0 || !ProxyArt.On || ClimateDress.MeshOf("RG_" + piece) is not Mesh mesh) return;
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = at.Count };
        for (int i = 0; i < at.Count; i++) mm.SetInstanceTransform(i, at[i]);
        AddChild(new MultiMeshInstance3D { Name = "Dress_" + piece, Multimesh = mm, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off });
    }
    static Transform3D Stand(Vector3 at, float yaw, float scale) => new(new Basis(Vector3.Up, yaw).Scaled(Vector3.One * scale), at);

    void Solid(Vector3 center, Vector3 size, string name)
    {
        var b = new StaticBody3D { Name = name, Position = center }; AddChild(b);
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
    }

    void BuildRoad(string kind)
    {
        var look = RoadLooks[kind];
        Spawn = new(kind == "berry_slope" ? -5f : 0f, 0.05f, kind == "berry_slope" ? 31f : 26f); Center = Vector3.Zero; EnemyGate = new(0f, 0.05f, -26f);
        Camp = new Vector3(0f, 0f, -8f); Goal = new(0f, 0.05f, -30f); Past = null;
        int seed = 0; foreach (char c in kind) seed = seed * 31 + c;
        var m = new Mason(seed); var rng = m.Rng;
        Color rock = new(look.Rock), rockDark = new(look.RockDark), ground = new(look.Ground), dark = new(look.Dark), path = new(look.Path);

        // the ground: one flat floor to walk on, drawn in patches of two shades with the trodden way up the middle
        Solid(new(0f, -0.5f, -2f), new(110f, 1f, 130f), "Floor");
        const float cell = 5f;
        Color Shade(float x, float z)
        {
            float n = Mathf.Sin(x * 0.31f + seed % 7) * Mathf.Cos(z * 0.23f + x * 0.11f) * 0.5f + 0.5f;
            var c = ground.Lerp(dark, n * 0.8f);
            float way = Mathf.Abs(x - Mathf.Sin(z * 0.09f) * 3f);
            return c.Lerp(path, Mathf.Clamp(1.3f - way / 3.5f, 0f, 0.9f));
        }
        for (float x = -55f; x < 55f; x += cell)
            for (float z = -65f; z < 60f; z += cell)
                m.Blend(new(x, 0f, z + cell), new(x + cell, 0f, z + cell), new(x + cell, 0f, z), new(x, 0f, z),
                    Shade(x, z + cell), Shade(x + cell, z + cell), Shade(x + cell, z), Shade(x, z), Pat.Earth);

        // banks of rock on every side: a plain wall to walk into, lumps of stone to look at, trees behind
        foreach (float s in new[] { -1f, 1f }) Solid(new(s * (RoadHalf + 2f), 4f, 0f), new(4f, 10f, 86f), "Bank");
        Solid(new(0f, 4f, RoadSouth + 2f), new(50f, 10f, 4f), "BankS"); Solid(new(0f, 4f, RoadNorth - 2f), new(50f, 10f, 4f), "BankN");
        void Lump(float x, float z, float r, float high)
            => m.Ball(new(r * m.R(0.9f, 1.4f), high, r * m.R(0.9f, 1.4f)), new(x, high * 0.35f, z), rock.Lerp(rockDark, rng.Randf()), Pat.Earth, sides: 7, rings: 4, rough: 0.22f);
        for (float z = RoadNorth - 2f; z < RoadSouth + 3f; z += 2.4f)
            foreach (float s in new[] { -1f, 1f }) { Lump(s * (RoadHalf + 1.6f + m.R(-0.3f, 0.5f)), z, 1.9f, m.R(2.2f, 4.4f)); Lump(s * (RoadHalf + 4.4f), z + 1f, 2.6f, m.R(3.6f, 6.5f)); }
        for (float x = -RoadHalf; x < RoadHalf + 1f; x += 2.4f)
        {
            Lump(x, RoadSouth + 1.6f, 1.9f, m.R(1.8f, 3.2f));
            if (Mathf.Abs(x) > 5f || kind is "frozen_tarn" or "tide_flats") { Lump(x, RoadNorth - 1.4f, 2f, m.R(3f, 5f)); Lump(x, RoadNorth - 4.4f, 2.8f, m.R(5f, 8.5f)); }
        }
        var trees = new Dictionary<string, List<Transform3D>>();
        void Tree(float x, float z) { var t = look.Trees[(int)(rng.Randi() % (uint)look.Trees.Length)]; if (!trees.TryGetValue(t.piece, out var l)) trees[t.piece] = l = new(); l.Add(Stand(new(x, 0f, z), m.R(0f, Mathf.Tau), m.R(t.min, t.max))); }
        for (int i = 0; i < 70; i++)
        {
            float s = i % 2 == 0 ? 1f : -1f;
            if (kind == "tide_flats" && s > 0f) continue;   // the sea is on that side
            Tree(s * m.R(RoadHalf + 7f, 52f), m.R(-60f, 56f));
        }
        for (int i = 0; i < 16; i++) Tree(m.R(-RoadHalf, RoadHalf), i % 3 == 0 ? m.R(48f, 58f) : m.R(-62f, -50f));
        foreach (var (piece, at) in trees) Scatter(piece, at, true);
        // low growth: thick at the banks, thin in the open, never on the path
        foreach (var (piece, min, max, count) in look.Low)
        {
            var at = new List<Transform3D>();
            for (int i = 0; i < count; i++)
            {
                float x = (rng.Randf() < 0.5f ? -1f : 1f) * Mathf.Lerp(6f, RoadHalf - 1f, Mathf.Sqrt(rng.Randf())), z = m.R(RoadNorth + 3f, RoadSouth - 2f);
                if (piece is "ice_boulder_snow" or "coast_tide_rocks" or "crowns_cut_blocks") { x = Mathf.Sign(x) * m.R(RoadHalf - 5f, RoadHalf - 1f); Solid(new(x, 0.6f, z), new(1.6f, 1.6f, 1.6f), "Rock"); }
                at.Add(Stand(new(x, 0f, z), m.R(0f, Mathf.Tau), m.R(min, max)));
            }
            Scatter(piece, at, false);
        }
        switch (kind)
        {
            case "berry_slope": BerrySlope(m); break;
            case "frozen_tarn": FrozenTarn(m); break;
            case "tide_flats": TideFlats(m); break;
            case "warren_mouth": WarrenMouth(m, rock, rockDark); break;
        }
        m.Build(this);
    }

    /// <summary>A dark way into the rock at the north end, framed in stone or timber.</summary>
    void Mouth(Mason m, float half, float high, Color frame, Pat p, Color rock, Color rockDark)
    {
        float z = RoadNorth + 1.4f;
        m.Box(new(half * 2f, high, 0.3f), new(0f, high * 0.5f, z - 1.4f), new Color("#0B0A0C"));
        foreach (float s in new[] { -1f, 1f }) m.Box(new(0.9f, high + 0.6f, 1.6f), new(s * (half + 0.45f), high * 0.5f + 0.3f, z - 0.6f), frame, p, 0.7f);
        m.Box(new(half * 2f + 2.6f, 1f, 1.8f), new(0f, high + 0.5f, z - 0.6f), frame, p, 0.85f);
        for (int i = 0; i < 9; i++)
        {
            float a = Mathf.Pi * (i + 0.5f) / 9f;
            m.Ball(new(2.6f, 2.2f, 2.2f), new(-Mathf.Cos(a) * (half + 3.4f), Mathf.Sin(a) * (high + 1.2f) + 0.6f, z - 2f), rock.Lerp(rockDark, m.R(0f, 1f)), Pat.Earth, sides: 7, rings: 4, rough: 0.2f);
        }
    }

    void BerrySlope(Mason m)
    {
        Camp = new Vector3(-2f, 0f, -14f); Past = new Vector3(0f, 0f, -34f); Goal = new(0f, 0.05f, -34f);
        Mouth(m, 3f, 3.4f, new Color("#6E5A42"), Pat.Planks, new Color("#6E675A"), new Color("#4C473D"));
        // the lamp cellars: the Cult's cold lamps either side of the door
        foreach (float s in new[] { -1f, 1f }) { m.Drum(0.14f, 0.1f, 2.4f, new(s * 5f, 0f, -36.6f), new Color("#3A332B"), Pat.Planks, 6); m.Lamp(new(0.34f, 0.44f, 0.34f), new(s * 5f, 2.6f, -36.6f), new Color("#A9D8C8")); Glow(new(s * 4.6f, 2.8f, -35.6f), "#A9D8C8", 1.6f, 11f); }
        // the berry slope on the right, where the bear eats: bushes low enough to see it over
        Color leaf = new("#3E5A2C"), berry = new("#A8262E");
        for (int i = 0; i < 16; i++)
        {
            var at = new Vector3(15f + m.R(-5.5f, 5f), 0f, 13f + m.R(-7f, 7f)); float r = m.R(0.6f, 1.05f);
            m.Ball(new(r * 1.2f, r * 0.8f, r * 1.2f), at + Vector3.Up * r * 0.45f, leaf.Lerp(new Color("#56703A"), m.R(0f, 1f)), sides: 7, rings: 4, rough: 0.2f);
            for (int k = 0; k < 7; k++) { float a = m.R(0f, Mathf.Tau), e = m.R(0.1f, 0.9f); m.Box(Vector3.One * 0.11f, at + new Vector3(Mathf.Sin(a) * r * 1.15f * Mathf.Cos(e), r * 0.45f + Mathf.Sin(e) * r * 0.8f, Mathf.Cos(a) * r * 1.15f * Mathf.Cos(e)), berry); }
        }
        Glow(new(-8f, 5f, 10f), "#FFC890", 1.2f, 26f);
    }

    void FrozenTarn(Mason m)
    {
        Camp = new Vector3(3f, 0f, -4f); Goal = new(0f, 0.05f, -33f);
        // the tarn's shore: a lip of stones round the ice (the ice itself comes with the fight's element setup, at Camp)
        for (int i = 0; i < 26; i++) { float a = Mathf.Tau * i / 26f; m.Ball(Vector3.One * m.R(0.25f, 0.55f), new(8f + Mathf.Sin(a) * 8.6f, 0.05f, -4f + Mathf.Cos(a) * 7.2f), new Color("#7A828C"), Pat.Earth, sides: 6, rings: 3, rough: 0.2f); }
        // the cliff on the left, the wall to put at your back
        for (float z = -18f; z < 12f; z += 2.6f) { m.Ball(new(3f, m.R(4.5f, 7f), 2.4f), new(-15.6f + m.R(-0.5f, 0.5f), 2.2f, z), new Color("#6B7078").Lerp(new Color("#484D55"), m.R(0f, 1f)), Pat.Earth, sides: 7, rings: 5, rough: 0.16f); m.Ball(new(3f, 0.7f, 2.2f), new(-15.4f, 6.4f, z), new Color("#DCE4EC"), sides: 7, rings: 3, rough: 0.1f); }
        Solid(new(-16.4f, 4f, -3f), new(6f, 10f, 32f), "Cliff");
        Door(m, "#9FC8E8");
    }

    void TideFlats(Mason m)
    {
        Camp = new Vector3(2f, 0f, -6f); Goal = new(0f, 0.05f, -33f);
        // the sea beyond the right-hand rocks, and pools the tide left
        var sea = new StandardMaterial3D { AlbedoColor = new Color("#2E5A66"), Roughness = 0.12f, Metallic = 0.1f };
        AddChild(new MeshInstance3D { Name = "Sea", Mesh = new PlaneMesh { Size = new(70f, 130f), Material = sea }, Position = new(62f, 0.12f, -2f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        var pool = new StandardMaterial3D { AlbedoColor = new Color("#3C6A70"), Roughness = 0.08f };
        foreach (var (x, z, w, d) in new[] { (12f, 16f, 6f, 4f), (-12f, 4f, 5f, 7f), (14f, -18f, 7f, 5f) })
            AddChild(new MeshInstance3D { Name = "Pool", Mesh = new CylinderMesh { TopRadius = 1f, BottomRadius = 1f, Height = 0.02f, RadialSegments = 14, Material = pool }, Position = new(x, 0.02f, z), Scale = new(w * 0.5f, 1f, d * 0.5f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        // the Mender's work: black runnels coming down to the water
        Color black = new("#17141A");
        foreach (var (x0, z0) in new[] { (-6f, -30f), (3f, -27f), (10f, -24f), (-12f, -14f) })
        {
            float x = x0, z = z0, way = m.R(-0.5f, 0.5f);
            for (int i = 0; i < 13; i++)
            {   // a thread of flat blots, wandering downhill
                m.Ball(new(m.R(0.35f, 0.95f), 0.05f, m.R(0.7f, 1.2f)), new(x, 0.01f, z), black, sides: 8, rings: 4, rough: 0.25f);
                way = Mathf.Clamp(way + m.R(-0.45f, 0.45f), -0.9f, 0.9f); x += Mathf.Sin(way) * 0.95f; z += Mathf.Cos(way) * 0.95f;
            }
        }
        Door(m, "#7FD0C8");
    }

    void WarrenMouth(Mason m, Color rock, Color rockDark)
    {
        Camp = new Vector3(0f, 0f, -12f); Goal = new(0f, 0.05f, -33f);
        Mouth(m, 2.2f, 2.8f, new Color("#8E99A6"), Pat.Ashlar, rock, rockDark);
        // the Rabbit Folk's signs: tied straw on low posts, and a light far inside
        foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 3; i++)
        {
            var at = new Vector3(s * (3.4f + i * 0.9f), 0f, -34f + i * 5f);
            m.Drum(0.09f, 0.07f, 1.3f, at, new Color("#5A4632"), Pat.Planks, 6); m.Ball(new(0.2f, 0.3f, 0.2f), at + Vector3.Up * 1.35f, new Color("#C2A35A"), sides: 6, rings: 4, rough: 0.2f);
        }
        m.Lamp(new(0.3f, 0.3f, 0.1f), new(0.5f, 1.2f, -39.6f), new Color("#FFB46A"));
        Glow(new(0f, 1.8f, -37f), "#FFB46A", 1.6f, 10f);
        for (int i = 0; i < 9; i++) { float x = -2f + i * 0.5f; m.Drum(0.09f, 0f, 0.1f, new(x, 2.8f, -38.2f), new Color("#CFE4F2"), sides: 5); m.Box(new(0.12f, m.R(0.3f, 0.9f), 0.12f), new(x, 2.5f, -38.1f), new Color("#CFE4F2")); }
    }

    /// <summary>12/30: the landing below the First King's tomb, high in the ice range at dusk. The way in is south, a wide stair
    /// climbs north to the shut door between two rows of pillars, and the cliff closes both sides. The fight's braziers,
    /// banners, basins and iron gate come with its element setup (enc_5_01), laid out from Camp.</summary>
    void BuildTombStair()
    {
        const float half = 21.5f, south = 37.5f;
        Spawn = new(0f, 0.05f, 24f); Center = Vector3.Zero; Goal = new(0f, 0.05f, -24f); EnemyGate = new(0f, 0.05f, -26f);
        Camp = new Vector3(0f, 0f, -15f);
        var m = new Mason(5001); var rng = m.Rng;
        Color stone = new("#9C9C9A"), worn = new("#7C7E80"), pale = new("#C2BEB4"), dark = new("#5A564E"), snow = new("#DDE3EA"), rock = new("#6C6F76"), rockDark = new("#484B53"), gold = new("#B98F3C");

        // what bodies meet: one floor, a wall each side, the steps
        Solid(new(0f, -0.5f, -2f), new(90f, 1f, 110f), "Floor");
        foreach (float s in new[] { -1f, 1f }) Solid(new(s * (half + 2f), 5f, 0f), new(4f, 12f, 82f), "Cliff");
        Solid(new(0f, 5f, south + 2f), new(48f, 12f, 4f), "CliffS"); Solid(new(0f, 6f, -39.4f), new(48f, 14f, 4f), "TombFace");
        for (int i = 0; i < 6; i++)
        {
            float top = 0.2f + i * 0.2f, z = -28f - i * 1.1f;
            Solid(new(0f, top * 0.5f, z), new(20f, top, 1.1f), "Step");
            m.Box(new(20f, 0.2f, 1.16f), new(0f, top - 0.1f, z), i % 2 == 0 ? pale : stone, Pat.Ashlar, 0.8f, 1f);
            m.Box(new(19.9f, top, 1f), new(0f, top * 0.5f - 0.1f, z - 0.05f), worn, Pat.Ashlar, 0.6f, 0.8f);
        }
        Solid(new(0f, 0.7f, -36f), new(20f, 1.4f, 3.8f), "Sill"); m.Box(new(20f, 1.4f, 3.8f), new(0f, 0.7f, -36f), stone, Pat.Flags, 0.7f, 1f);

        // the court: big worn flags in the middle, going under the snow towards the cliffs
        const float cell = 4f;
        Color Shade(float x, float z)
        {
            float drift = Mathf.Sin(x * 0.37f + 2f) * Mathf.Cos(z * 0.21f - x * 0.13f) * 2.4f;
            return worn.Lerp(stone, 0.5f + 0.5f * Mathf.Sin(z * 0.5f + x * 0.3f)).Lerp(snow, Mathf.Clamp((Mathf.Abs(x) + drift - 11f) / 5f, 0f, 1f));
        }
        for (float x = -44f; x < 44f; x += cell)
            for (float z = -56f; z < 52f; z += cell)
                m.Blend(new(x, 0f, z + cell), new(x + cell, 0f, z + cell), new(x + cell, 0f, z), new(x, 0f, z),
                    Shade(x, z + cell), Shade(x + cell, z + cell), Shade(x + cell, z), Shade(x, z), Mathf.Abs(x + cell * 0.5f) < 13f ? Pat.Flags : Pat.Earth);
        // a line of paler slabs up the middle: the way the King was carried
        for (float z = 34f; z > -26f; z -= 2.1f) m.Box(new(3.2f + m.R(-0.1f, 0.1f), 0.04f, 1.95f), new(m.R(-0.06f, 0.06f), 0.012f, z), pale.Lerp(stone, m.R(0f, 0.6f)), Pat.Plain, rot: new(0f, m.R(-0.02f, 0.02f), 0f));

        // the cliffs, with snow lying on every ledge
        void Lump(float x, float z, float r, float high)
        {
            m.Ball(new(r * m.R(0.9f, 1.4f), high, r * m.R(0.9f, 1.4f)), new(x, high * 0.35f, z), rock.Lerp(rockDark, rng.Randf()), Pat.Earth, sides: 7, rings: 4, rough: 0.2f);
            if (m.Chance(0.7f)) m.Ball(new(r * 0.95f, high * 0.16f, r * 0.95f), new(x, high * 1.22f, z), snow, sides: 7, rings: 3, rough: 0.12f);
        }
        for (float z = -40f; z < south + 4f; z += 2.6f)
            foreach (float s in new[] { -1f, 1f }) { Lump(s * (half + 1.5f), z, 2f, m.R(2.6f, 5f)); Lump(s * (half + 4.8f), z + 1.2f, 3f, m.R(5f, 9f)); }
        for (float x = -half; x < half + 1f; x += 2.6f) Lump(x, south + 1.7f, 2f, m.R(1.8f, 3.4f));

        // the tomb's face, cut into the mountain: courses of stone, a tall door, the sunburst over it
        m.Box(new(46f, 13f, 2f), new(0f, 6.5f, -38.9f), stone, Pat.Ashlar, 0.55f, 0.95f);
        foreach (float s in new[] { -1f, 1f })
        {
            for (int i = 0; i < 3; i++) Column(m, new(s * (5.2f + i * 4.6f), 1.4f * (i == 0 ? 1f : 0f), -36.9f), 0.62f, i == 0 ? 8.4f : 9.8f, pale, worn, gold);
            m.Box(new(0.8f, 7.6f, 0.9f), new(s * 3.5f, 5.2f, -37.6f), pale, Pat.Ashlar, 0.8f);
        }
        m.Box(new(33f, 1.1f, 2.2f), new(0f, 11.7f, -37.4f), pale, Pat.Ashlar); m.Box(new(34f, 0.35f, 2.6f), new(0f, 12.4f, -37.3f), worn, Pat.Ashlar); m.Box(new(34.2f, 0.3f, 2.7f), new(0f, 12.7f, -37.3f), snow);
        for (int k = 0; k < 7; k++) m.Box(new(30f - k * 4.2f, 0.62f, 1.9f), new(0f, 13.1f + k * 0.6f, -37.5f), k % 2 == 0 ? stone : pale, Pat.Ashlar);
        m.Box(new(6.2f, 7.4f, 0.4f), new(0f, 5.1f, -37.9f), new Color("#3A3630"), Pat.Metal, 0.7f);
        foreach (float s in new[] { -1f, 1f }) for (int r = 0; r < 4; r++) { m.Box(new(2.5f, 1.45f, 0.12f), new(s * 1.5f, 2.4f + r * 1.75f, -37.66f), new Color("#4A443A"), Pat.Metal); m.Box(new(1.9f, 0.08f, 0.1f), new(s * 1.5f, 2.4f + r * 1.75f, -37.58f), gold); }
        m.Seam(new(0f, 1.5f, -37.6f), new(0f, 8.7f, -37.6f), Vector3.Forward, 0.1f, new Color(LightPalette.StoneGlow));
        for (int i = 0; i < 15; i++)
        {   // the sunburst: gold rays over the door, one missing where the King had it struck out
            if (i == 10) continue;
            float a = Mathf.Pi * (i + 0.5f) / 15f, len = i % 2 == 0 ? 1.5f : 1.05f;
            m.Frame(new Transform3D(new Basis(Vector3.Back, a - Mathf.Pi * 0.5f), new(0f, 9.4f, -37.5f)), () => m.Box(new(0.14f, len, 0.12f), new(0f, 0.75f + len * 0.5f, 0f), gold));
        }
        m.Drum(0.55f, 0.55f, 0.14f, new(0f, 9.3f, -37.5f), gold, sides: 14);

        // the two rows of pillars; three have come down, and their drums lie where they fell
        foreach (float s in new[] { -1f, 1f })
            for (int i = 0; i < 6; i++)
            {
                float x = s * 16.5f, z = -24f + i * 10f; bool fallen = (s > 0f && i == 2) || (s < 0f && (i == 1 || i == 4));
                Solid(new(x, fallen ? 0.8f : 4f, z), new(1.9f, fallen ? 1.6f : 8f, 1.9f), "Pillar");
                if (!fallen) { Column(m, new(x, 0f, z), 0.85f, 7.6f, pale, worn, gold); m.Ball(new(1.15f, 0.22f, 1.15f), new(x, 7.75f, z), snow, sides: 8, rings: 3, rough: 0.1f); }
                else
                {
                    m.Box(new(2.3f, 0.5f, 2.3f), new(x, 0.25f, z), worn, Pat.Ashlar, 0.7f); m.Drum(0.85f, 0.82f, 1.1f, new(x, 0.5f, z), pale, Pat.Plain, 12, 0.7f);
                    for (int k = 0; k < 3; k++) m.Frame(new Transform3D(new Basis(Vector3.Up, m.R(-0.5f, 0.5f)) * new Basis(Vector3.Right, Mathf.Pi * 0.5f), new(x + s * m.R(-0.2f, 1.6f), 0.72f, z + 2f + k * 1.5f)), () => m.Drum(0.8f, 0.8f, 1.2f, Vector3.Zero, pale.Lerp(worn, 0.4f), Pat.Plain, 12));
                }
                if (i % 2 == 0) Glow(new(s * 14.6f, 3f, z), "#FFC27A", 1.9f, 15f);
            }
        // the wall and posts the iron gate hangs between, at the foot of the stair
        foreach (float s in new[] { -1f, 1f })
        {
            Solid(new(s * 6.3f, 0.6f, -26.2f), new(7.4f, 1.2f, 0.7f), "Balustrade");
            m.Box(new(7.4f, 1f, 0.5f), new(s * 6.3f, 0.5f, -26.2f), stone, Pat.Ashlar, 0.7f); m.Box(new(7.5f, 0.2f, 0.8f), new(s * 6.3f, 1.1f, -26.2f), pale, Pat.Ashlar);
            m.Box(new(0.9f, 3.6f, 0.9f), new(s * 2.6f, 1.8f, -26.2f), pale, Pat.Ashlar, 0.75f); m.Box(new(1.15f, 0.25f, 1.15f), new(s * 2.6f, 3.7f, -26.2f), worn, Pat.Ashlar);
            m.Lamp(new(0.34f, 0.4f, 0.34f), new(s * 2.6f, 4.05f, -26.2f), new Color("#FFD79A"));
        }
        Glow(new(0f, 4.4f, -34.4f), "#FFE2A0", 2.2f, 15f); Glow(new(0f, 4f, -24.8f), "#FFD79A", 1.4f, 10f);
        m.Build(this);

        // the temple's own things: votive lamps and offerings beside the way, hand stones, yews and firs on the cliffs
        List<Transform3D> lamps = new(), cairns = new(), hands = new(), drifts = new(), yews = new(), firs = new();
        for (int i = 0; i < 6; i++) foreach (float s in new[] { -1f, 1f }) lamps.Add(Stand(new(s * (3.4f + m.R(0f, 0.3f)), 0f, 28f - i * 9.4f), -s * (1.2f + m.R(-0.2f, 0.2f)), 0.8f));
        for (int i = 0; i < 9; i++) { float s = i % 2 == 0 ? 1f : -1f; cairns.Add(Stand(new(s * m.R(12f, 19f), 0f, m.R(-22f, 32f)), m.R(0f, Mathf.Tau), m.R(0.9f, 1.4f))); }
        foreach (float s in new[] { -1f, 1f }) { hands.Add(Stand(new(s * 5.6f, 0f, 30f), s * 0.4f, 1.8f)); hands.Add(Stand(new(s * 9f, 0f, -24f), s * 0.6f, 1.6f)); }
        for (int i = 0; i < 22; i++) { float s = i % 2 == 0 ? 1f : -1f; drifts.Add(Stand(new(s * m.R(16f, 21f), 0f, m.R(-27f, 35f)), m.R(0f, Mathf.Tau), m.R(0.6f, 1.2f))); }
        for (int i = 0; i < 40; i++) { float s = i % 2 == 0 ? 1f : -1f; (i % 3 == 0 ? yews : firs).Add(Stand(new(s * m.R(half + 7f, 42f), 1.5f, m.R(-44f, 48f)), m.R(0f, Mathf.Tau), m.R(0.8f, 1.3f))); }
        Scatter("tomb_votive_lamp", lamps, false); Scatter("tomb_offering_cairn", cairns, false); Scatter("tomb_hand_stone", hands, true); Scatter("ice_drift", drifts, false); Scatter("tomb_yew", yews, true); Scatter("ice_fir_snow", firs, true);
    }

    /// <summary>12/30: the Inkward archive, for "protect the shelves" (enc_3_09). A long reading hall: the four shelves that
    /// matter stand in the middle with the fight's element setup, the walls are books the Cult has already been through.</summary>
    void BuildArchive()
    {
        const float hx = 14f, north = -19f, south = 21f, high = 8.5f;
        Spawn = new(0f, 0.05f, 18.5f); Center = Vector3.Zero; Camp = new Vector3(0f, 0f, -3f); Goal = new(0f, 0.05f, -16f); EnemyGate = new(0f, 0.05f, -17f);
        var m = new Mason(3009); var rng = m.Rng;
        Color wall = new("#8A7C6A"), wood = new("#5A3F28"), oak = new("#7A5636"), floor = new("#7E7466"), trim = new("#B0A28A");
        string[] cloth = { "#7A2E2A", "#2E4A5E", "#5A4A2C", "#3E5A44", "#6A5470", "#A08A5C", "#2C2A30" };
        float mid = (north + south) * 0.5f, len = south - north;
        Solid(new(0f, -0.5f, mid), new(hx * 2f + 6f, 1f, len + 6f), "Floor");
        foreach (float s in new[] { -1f, 1f }) Solid(new(s * (hx + 0.5f), high * 0.5f, mid), new(2.2f, high, len + 2f), "Wall");
        foreach (float z in new[] { north - 0.5f, south + 0.5f }) Solid(new(0f, high * 0.5f, z), new(hx * 2f + 2f, high, 1.4f), "WallEnd");
        m.Box(new(hx * 2f + 2f, 0.1f, len + 2f), new(0f, -0.05f, mid), floor, Pat.Flags);
        m.Box(new(5f, 0.03f, 30f), new(0f, 0.012f, mid + 1f), new Color("#6A2F2C")); foreach (float s in new[] { -1f, 1f }) m.Box(new(0.16f, 0.035f, 30f), new(s * 2.3f, 0.013f, mid + 1f), new Color("#B98F3C"));
        foreach (float s in new[] { -1f, 1f }) m.Box(new(0.6f, high, len + 1f), new(s * (hx + 0.9f), high * 0.5f, mid), wall, Pat.Ashlar, 0.7f);
        foreach (float z in new[] { north - 0.5f, south + 0.5f }) m.Box(new(hx * 2f + 2f, high + 4f, 0.8f), new(0f, high * 0.5f + 2f, z), wall, Pat.Ashlar, 0.7f);
        // the roof is open timber: beams across, dark boards above them
        for (float z = north + 2f; z < south; z += 4.6f) { m.Box(new(hx * 2f + 1.6f, 0.45f, 0.45f), new(0f, high - 0.1f, z), wood, Pat.Planks); foreach (float s in new[] { -1f, 1f }) m.Box(new(0.35f, 0.35f, 3.4f), new(s * (hx - 1f), high - 1.2f, z), wood, Pat.Planks, rot: new(0f, Mathf.Pi * 0.5f, 0f)); }
        foreach (float s in new[] { -1f, 1f }) m.Quad(new(s * (hx + 1.2f), high, s > 0f ? north - 1f : south + 1f), new(s * (hx + 1.2f), high, s > 0f ? south + 1f : north - 1f), new(0f, high + 4.5f, s > 0f ? south + 1f : north - 1f), new(0f, high + 4.5f, s > 0f ? north - 1f : south + 1f), wood, Pat.Planks, 0.5f, 0.35f);
        // cases of books along both walls, gaps where whole rows were pulled out, tall windows between them
        foreach (float s in new[] { -1f, 1f })
            for (int c = 0; c < 6; c++)
            {
                float z0 = north + 2.4f + c * 6.6f; const float wide = 4.6f, tall = 5f;
                m.Box(new(0.7f, tall, wide), new(s * (hx - 0.05f), tall * 0.5f, z0 + wide * 0.5f), wood, Pat.Planks, 0.6f);
                for (int r = 0; r < 7; r++)
                {
                    float y = 0.2f + r * 0.68f; m.Box(new(0.4f, 0.07f, wide), new(s * (hx - 0.55f), y, z0 + wide * 0.5f), oak);
                    bool gone = m.Chance(0.22f);
                    for (float z = z0 + 0.1f; z < z0 + wide - 0.15f;) { float w = m.R(0.1f, 0.24f), h = m.R(0.36f, 0.55f); if (!gone && m.Chance(0.9f)) m.Box(new(0.24f, h, w * 0.92f), new(s * (hx - 0.55f), y + 0.04f + h * 0.5f, z + w * 0.5f), new Color(cloth[(int)(rng.Randi() % (uint)cloth.Length)])); z += w; }
                }
                m.Box(new(0.9f, 0.25f, wide + 0.2f), new(s * (hx - 0.1f), tall + 0.1f, z0 + wide * 0.5f), oak);
                float wz = z0 + wide + 1f; m.Box(new(0.3f, 5.4f, 1.5f), new(s * (hx + 0.5f), 4.6f, wz), trim, Pat.Ashlar); float fx = s * (hx + 0.33f);
                m.Shine(new(fx, 2.3f, wz - s * -0.55f), new(fx, 2.3f, wz + s * -0.55f), new(fx, 7f, wz + s * -0.55f), new(fx, 7f, wz - s * -0.55f), new Color("#E8B88A"), false);
            }
        // reading desks by the door, a ladder, and what the Cult has pulled down already
        foreach (var (x, z, yaw) in new[] { (-8.5f, 13f, 0.05f), (8.5f, 12.2f, -0.12f), (9.2f, -14.5f, 0.3f), (-9f, -14f, -0.1f) })
        {
            Solid(new(x, 0.5f, z), new(3.4f, 1f, 1.5f), "Desk");
            m.Frame(new Vector3(x, 0f, z), yaw, () =>
            {
                m.Box(new(3.4f, 0.12f, 1.4f), new(0f, 0.96f, 0f), oak, Pat.Planks); foreach (float a in new[] { -1f, 1f }) m.Box(new(0.16f, 0.9f, 1.2f), new(a * 1.5f, 0.45f, 0f), wood, Pat.Planks);
                for (int k = 0; k < 4; k++) m.Box(new(m.R(0.35f, 0.5f), m.R(0.08f, 0.2f), m.R(0.3f, 0.4f)), new(-1.1f + k * 0.65f, 1.1f, m.R(-0.3f, 0.3f)), new Color(cloth[k]), rot: new(0f, m.R(-0.6f, 0.6f), 0f));
                m.Drum(0.05f, 0.05f, 0.35f, new(1.2f, 1.02f, 0.2f), new Color("#B98F3C"), sides: 6); m.Lamp(new(0.18f, 0.22f, 0.18f), new(1.2f, 1.48f, 0.2f), new Color("#FFD79A"));
            });
        }
        for (int i = 0; i < 46; i++) { float x = m.R(-11.5f, 11.5f), z = m.R(north + 3f, south - 4f); if (Mathf.Abs(x) < 3f) continue; m.Box(new(m.R(0.25f, 0.4f), 0.07f, m.R(0.3f, 0.45f)), new(x, 0.05f, z), i % 3 == 0 ? new Color("#D8CDB4") : new Color(cloth[i % cloth.Length]), rot: new(0f, m.R(0f, 6f), m.R(-0.1f, 0.1f))); }
        // the door in, the door out
        foreach (var (z, f) in new[] { (south + 0.05f, -1f), (north - 0.05f, 1f) }) { m.Box(new(3.4f, 4.4f, 0.3f), new(0f, 2.2f, z), trim, Pat.Ashlar); m.Box(new(2.6f, 3.9f, 0.3f), new(0f, 1.95f, z + f * 0.08f), wood, Pat.Planks, 0.7f); }
        // crystal lamps on chains down the middle
        foreach (float z in new[] { -13f, -3f, 7f, 16f }) { m.Box(new(0.05f, 2.4f, 0.05f), new(0f, high - 1.3f, z), new Color("#2C2A2C")); m.Drum(0.75f, 0.75f, 0.1f, new(0f, high - 2.6f, z), new Color("#B98F3C"), sides: 12); for (int k = 0; k < 6; k++) m.Lamp(new(0.16f, 0.3f, 0.16f), new(Mathf.Sin(k * Mathf.Tau / 6f) * 0.7f, high - 2.4f, z + Mathf.Cos(k * Mathf.Tau / 6f) * 0.7f), new Color("#FFE6BE")); Glow(new(0f, high - 3f, z), "#FFD8A4", 2.3f, 15f); }
        m.Build(this);
    }

    static void Column(Mason m, Vector3 at, float r, float high, Color pale, Color worn, Color gold)
    {
        m.Box(new(r * 2.7f, 0.35f, r * 2.7f), at + Vector3.Up * 0.17f, worn, Pat.Ashlar, 0.7f);
        m.Drum(r * 1.2f, r * 1.05f, 0.3f, at + Vector3.Up * 0.35f, pale, sides: 12);
        for (int i = 0; i < 4; i++) { float h = (high - 1.5f) / 4f; m.Drum(r * (1f - i * 0.025f), r * (0.985f - i * 0.025f), h - 0.05f, at + Vector3.Up * (0.65f + i * h), pale.Lerp(worn, 0.15f + 0.12f * (i % 2)), Pat.Plain, 14, 0.85f); }
        m.Drum(r * 0.94f, r * 0.94f, 0.12f, at + Vector3.Up * (high - 0.95f), gold, sides: 12);
        m.Drum(r * 0.95f, r * 1.25f, 0.4f, at + Vector3.Up * (high - 0.83f), pale, sides: 12);
        m.Box(new(r * 2.8f, 0.4f, r * 2.8f), at + Vector3.Up * (high - 0.22f), pale, Pat.Ashlar);
    }

    /// <summary>The labyrinth's own door at the end of the road: two standing stones and a lit seam between them.</summary>
    void Door(Mason m, string light)
    {
        foreach (float s in new[] { -1f, 1f }) m.Box(new(1.6f, 6.4f, 1.6f), new(s * 2.9f, 3.2f, -37.6f), new Color("#6A6E74"), Pat.Ashlar, 0.7f, 1f, new(0f, 0f, s * 0.05f));
        m.Box(new(8f, 1.2f, 1.8f), new(0f, 6.8f, -37.6f), new Color("#75797F"), Pat.Ashlar);
        m.Box(new(4.4f, 6.2f, 0.5f), new(0f, 3.1f, -37.9f), new Color("#24262B"), Pat.Metal);
        m.Seam(new(0f, 0.3f, -37.6f), new(0f, 6f, -37.6f), Vector3.Forward, 0.16f, new Color(light));
        Glow(new(0f, 3f, -35.5f), light, 2f, 14f);
    }

    void Glow(Vector3 at, string hex, float energy, float range)
        => AddChild(new OmniLight3D { Position = at, LightColor = new Color(hex), LightEnergy = energy, OmniRange = range, ShadowEnabled = false });
}
