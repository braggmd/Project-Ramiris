using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>v9.0 (OPTION): the central region's overworld greybox, overworld_central_blockout.json, on Oriid's map
/// [Oriid via coordinator - 17:36 - 12/02/2026] (Claude/story/World_map_v1_OPTION.md). North is -z, east is +x.
///   The city: a walled ring (gates north, south, east and west) with the seven districts as blocks and the Lumen pillar.
///   The river: out of the south gate, winding down to the sea, with two bridges. The sea fills the south from seaAt
///     (version B, on the horizon; a smaller seaAt is version A, the city by the sea).
///   The great lake (the Twin Mirrors) to the north, with its dam and a channel down to the north gate.
///   The Old Castle and its town to the west, and its pond with the walled island castle and the ring tower. The jetty's
///     boat rows the player across; the tower's door raises ToTower (the scene loads ring_tower).
///   The mountains: a ridge closing the west, solid. Woods north, plains north-east and woodland east are signposted.
///   The region's edge is a plain wall for now (the real edge storm belongs to the whole map).</summary>
public partial class OverworldKit : ActKit
{
    public float CityRadius { get; private set; } = 550f;
    public float SeaAt { get; private set; } = 3000f;
    public float RiverWidth { get; private set; } = 60f;
    public Vector2 LakeAt { get; private set; } = new(0, -2100);
    public float LakeRadius { get; private set; } = 650f;
    public Vector2 PondAt { get; private set; } = new(-1500, 380);
    public float PondRadius { get; private set; } = 190f;
    public Vector2 CastleAt { get; private set; } = new(-1500, 0);
    public float RidgeX { get; private set; } = -2700f;
    /// <summary>The river's centre line, city to sea (level frame, y = 0).</summary>
    public readonly List<Vector3> River = new();
    public readonly Dictionary<string, Vector3> Gates = new();
    public readonly Dictionary<string, Vector3> Districts = new();
    public readonly List<Node3D> Peaks = new();
    public Vector3 BoatAt { get; private set; }
    public Vector3 IslandAt { get; private set; }
    public Vector3 TowerDoor { get; private set; }
    public bool OnIsland { get; private set; }
    public event Action ToTower;
    float _towerCooldown;

    static readonly StandardMaterial3D WaterMat = new() { AlbedoColor = new Color(0.2f, 0.45f, 0.62f), Roughness = 0.7f, MetallicSpecular = 0.1f };
    static readonly StandardMaterial3D SeaMat = new() { AlbedoColor = new Color(0.16f, 0.36f, 0.56f), Roughness = 0.7f, MetallicSpecular = 0.1f };
    static readonly StandardMaterial3D WallMat = Mat("#A89A84"), RockMat = Mat("#6E6A66"), SnowMat = Mat("#E8EEF2"), TreeMat = Mat("#3E5A36"), RoofMat = Mat("#8A5A44"), FieldMat = Mat("#8AA05A");

    static readonly (string id, string name, float angle, float r)[] DistrictRing =
    {
        ("lumen_ring", "Lumen Ring", 0f, 0f), ("citadel_spine", "Citadel Spine", 90f, 230f), ("crown_terraces", "Crown Terraces", 30f, 330f),
        ("inkward", "Inkward", -30f, 330f), ("warrenrow", "Warrenrow", 150f, 330f), ("dustveil", "Dustveil", 210f, 360f), ("veinworks", "Veinworks", 270f, 330f),
    };

    Vector3 W(float x, float z, float y = 0f) => Level.ToGlobal(new Vector3(x, y, z));

    protected override void Build()
    {
        MakeTalk();
        ReadFile();
        BuildCity();
        BuildRiverAndSea();
        BuildLake();
        BuildOldCastle();
        BuildMountains();
        BuildMarks();
    }

    void ReadFile()
    {
        const string path = BlockoutData.Folder + "overworld_central_blockout.json";
        if (!FileAccess.FileExists(path)) return;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        if (!doc.RootElement.TryGetProperty("overworld", out var o)) return;
        float F(string k, float or) => o.TryGetProperty(k, out var v) ? v.GetSingle() : or;
        Vector2 V(string k, Vector2 or) => o.TryGetProperty(k, out var v) && v.GetArrayLength() == 2 ? new Vector2(v[0].GetSingle(), v[1].GetSingle()) : or;
        CityRadius = F("cityRadius", CityRadius); SeaAt = F("seaAt", SeaAt); RiverWidth = F("riverWidth", RiverWidth);
        LakeAt = V("lakeAt", LakeAt); LakeRadius = F("lakeRadius", LakeRadius);
        PondAt = V("pondAt", PondAt); PondRadius = F("pondRadius", PondRadius);
        CastleAt = V("castleAt", CastleAt); RidgeX = F("ridgeX", RidgeX);
    }

    /// <summary>A flat water sheet (no collision; the ground is under it).</summary>
    MeshInstance3D Sheet(string name, Vector3 world, Vector2 size, Material mat, float yaw = 0f)
    {
        var m = new MeshInstance3D { Name = name, Mesh = new PlaneMesh { Size = size }, MaterialOverride = mat };
        AddChild(m);
        m.GlobalPosition = world + Vector3.Up * 0.6f;
        m.Rotation = new Vector3(0, yaw, 0);
        return m;
    }

    MeshInstance3D Disc(string name, Vector3 world, float radius, Material mat, float y = 0.6f)
    {
        var m = new MeshInstance3D { Name = name, Mesh = new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = 0.1f, RadialSegments = 48 }, MaterialOverride = mat };
        AddChild(m);
        m.GlobalPosition = world + Vector3.Up * y;
        return m;
    }

    void Sign(string text, Vector3 world, float size = 1f)
    {
        var l = new Label3D { Name = "Sign_" + text.Replace(' ', '_').Replace(":", ""), Text = text, FontSize = 96, PixelSize = 0.25f * size, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = new Color(1, 1, 1, 0.85f), NoDepthTest = false };
        AddChild(l);
        l.GlobalPosition = world;
    }

    // ------------------------------------------------------------------ the city
    void BuildCity()
    {
        var c = W(0, 0);
        var wall = new CsgCylinder3D { Name = "CityWall", Radius = CityRadius + 4f, Height = 14f, Sides = 64, Material = WallMat, UseCollision = true };
        AddChild(wall);
        wall.GlobalPosition = c + Vector3.Up * 7f;
        wall.AddChild(new CsgCylinder3D { Name = "Inside", Operation = CsgShape3D.OperationEnum.Subtraction, Radius = CityRadius, Height = 16f, Sides = 64 });
        foreach (var (id, dir) in new[] { ("north", Vector3.Forward), ("south", Vector3.Back), ("east", Vector3.Right), ("west", Vector3.Left) })
        {
            var gap = new CsgBox3D { Name = "Gate_" + id, Operation = CsgShape3D.OperationEnum.Subtraction, Size = dir.X != 0 ? new Vector3(20f, 12f, 30f) : new Vector3(30f, 12f, 20f) };
            wall.AddChild(gap);
            gap.Position = dir * (CityRadius + 2f) + Vector3.Down * 1f;
            Gates[id] = W(dir.X * (CityRadius + 2f), dir.Z * (CityRadius + 2f));
        }
        foreach (var (id, name, ang, r) in DistrictRing)
        {
            float a = Mathf.DegToRad(ang);
            var at = W(Mathf.Cos(a) * r, -Mathf.Sin(a) * r);   // angle 0 = east, 90 = north
            Districts[id] = at;
            if (id == "lumen_ring")
            {
                Block("LumenPillar", at, new Vector3(6f, 80f, 6f), Lit);
                AddChild(new OmniLight3D { Name = "LumenLight", Position = ToLocal(at + Vector3.Up * 82f), OmniRange = 300f, LightEnergy = 3f, LightColor = new Color("#FFE6A8") });
            }
            // a few house blocks round each district centre, leaving streets
            var rng = new RandomNumberGenerator { Seed = (ulong)id.GetHashCode() & 0xffff };
            for (int i = 0; i < 10; i++)
            {
                float ha = rng.RandfRange(0, Mathf.Tau), hr = rng.RandfRange(id == "lumen_ring" ? 60f : 15f, id == "lumen_ring" ? 120f : 90f);
                var hs = new Vector3(rng.RandfRange(10f, 24f), rng.RandfRange(8f, id == "citadel_spine" ? 40f : 18f), rng.RandfRange(10f, 24f));
                Block($"House_{id}_{i}", at + new Vector3(Mathf.Cos(ha) * hr, 0, Mathf.Sin(ha) * hr), hs, i % 3 == 0 ? RoofMat : WallMat);
            }
            Sign(name, at + Vector3.Up * 50f, 1.4f);
        }
    }

    // ------------------------------------------------------------------ the river and the sea
    void BuildRiverAndSea()
    {
        // out of the south gate, winding gently, to the sea
        int steps = 12;
        float z0 = CityRadius - 20f, z1 = SeaAt + 40f;
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps, z = Mathf.Lerp(z0, z1, t);
            float x = Mathf.Sin(t * Mathf.Pi * 2.2f) * 140f * t;
            River.Add(new Vector3(x, 0, z));
        }
        for (int i = 1; i < River.Count; i++)
        {
            var a = River[i - 1]; var b = River[i];
            var mid = (a + b) * 0.5f; var d = b - a;
            Sheet($"River_{i}", Level.ToGlobal(mid), new Vector2(RiverWidth, d.Length() + RiverWidth * 0.5f), WaterMat, Mathf.Atan2(d.X, d.Z) + Level.GlobalRotation.Y);
        }
        // two bridges
        foreach (int i in new[] { 3, 8 })
        {
            var a = River[i - 1]; var b = River[i]; var mid = (a + b) * 0.5f;
            var br = Block($"Bridge_{i}", Level.ToGlobal(mid), new Vector3(RiverWidth + 16f, 1.2f, 10f), WallMat);
            br.Rotation = new Vector3(0, Mathf.Atan2((b - a).X, (b - a).Z) + Level.GlobalRotation.Y + Mathf.Pi * 0.5f, 0);
        }
        var ground = Level.OpenGround;
        float seaDepth = Mathf.Max(500f, ground.End.Y - SeaAt + 200f);
        Sheet("Sea", W(ground.Position.X + ground.Size.X * 0.5f, SeaAt + seaDepth * 0.5f), new Vector2(ground.Size.X + 400f, seaDepth), SeaMat);
        Block("Shore", W(ground.Position.X + ground.Size.X * 0.5f, SeaAt - 15f), new Vector3(ground.Size.X, 0.3f, 30f), Mat("#D8C89A"), false);
        Sign("South: the Azure Expanse", W(0, SeaAt - 60f, 40f), 2f);
    }

    // ------------------------------------------------------------------ the lake
    void BuildLake()
    {
        var lake = W(LakeAt.X, LakeAt.Y);
        Disc("Lake", lake, LakeRadius, WaterMat);
        // the dam on the lake's south shore, and the channel down to the north gate
        var damAt = W(LakeAt.X, LakeAt.Y + LakeRadius + 10f);
        Block("Dam", damAt, new Vector3(260f, 18f, 14f), WallMat);
        float zTop = LakeAt.Y + LakeRadius + 20f, zBot = -CityRadius;
        Sheet("Channel", W(LakeAt.X, (zTop + zBot) * 0.5f), new Vector2(24f, zBot - zTop), WaterMat);
        Sign("The Twin Mirrors", lake + Vector3.Up * 60f, 2f);
        // the woods round the north shore
        var rng = new RandomNumberGenerator { Seed = 7 };
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new CylinderMesh { TopRadius = 0f, BottomRadius = 12f, Height = 40f, RadialSegments = 6 }, InstanceCount = 240 };
        for (int i = 0; i < mm.InstanceCount; i++)
        {
            float a = rng.RandfRange(Mathf.Pi * 1.05f, Mathf.Pi * 1.95f), r = rng.RandfRange(LakeRadius + 40f, LakeRadius + 600f);
            var at = Level.ToLocal(lake) + new Vector3(Mathf.Cos(a) * r, 20f, Mathf.Sin(a) * r);
            mm.SetInstanceTransform(i, new Transform3D(Basis.Identity, at));
        }
        var woods = new MultiMeshInstance3D { Name = "NorthWoods", Multimesh = mm, MaterialOverride = TreeMat };
        Level.AddChild(woods);
        Sign("North: the Whispering Groves", W(LakeAt.X, LakeAt.Y - LakeRadius - 200f, 40f), 2f);
    }

    // ------------------------------------------------------------------ the Old Castle, its town, the pond and the island
    void BuildOldCastle()
    {
        var castle = W(CastleAt.X, CastleAt.Y);
        Block("OldCastleKeep", castle, new Vector3(40f, 34f, 40f), WallMat);
        foreach (var (dx, dz) in new[] { (-28f, -28f), (28f, -28f), (-28f, 28f), (28f, 28f) })
            Block($"OldCastleTower_{dx}_{dz}", castle + new Vector3(dx, 0, dz), new Vector3(10f, 44f, 10f), WallMat);
        for (int i = 0; i < 14; i++)
        {
            float a = i * Mathf.Tau / 14f, r = 110f + (i % 3) * 25f;
            Block($"OldTown_{i}", castle + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r * 0.7f - 60f), new Vector3(14f, 9f, 12f), i % 2 == 0 ? RoofMat : WallMat);
        }
        Sign("The Old Castle", castle + Vector3.Up * 60f, 1.6f);
        // the pond, the island, its walls and the ring tower
        var pond = W(PondAt.X, PondAt.Y);
        Disc("Pond", pond, PondRadius, WaterMat);
        IslandAt = pond;
        var island = new CsgCylinder3D { Name = "Island", Radius = 55f, Height = 2f, Sides = 32, Material = FieldMat, UseCollision = true };
        AddChild(island);
        island.GlobalPosition = pond + Vector3.Up * 0.5f;
        var iwall = new CsgCylinder3D { Name = "IslandWall", Radius = 50f, Height = 10f, Sides = 32, Material = WallMat, UseCollision = true };
        AddChild(iwall);
        iwall.GlobalPosition = pond + Vector3.Up * 6.5f;
        iwall.AddChild(new CsgCylinder3D { Name = "Inside", Operation = CsgShape3D.OperationEnum.Subtraction, Radius = 48f, Height = 12f, Sides = 32 });
        var igate = new CsgBox3D { Name = "IslandGate", Operation = CsgShape3D.OperationEnum.Subtraction, Size = new Vector3(8f, 8f, 6f) };
        iwall.AddChild(igate);
        igate.Position = new Vector3(0, -1f, -49f);   // facing the jetty (north)
        var tower = new CsgCylinder3D { Name = "RingTower", Radius = 10f, Height = 40f, Sides = 24, Material = Mat("#F2F0EA", 0.2f), UseCollision = true };
        AddChild(tower);
        tower.GlobalPosition = pond + Vector3.Up * 21.5f;
        TowerDoor = pond + new Vector3(0, 1.5f, -11f);
        Block("RingTowerDoor", TowerDoor - Vector3.Up * 0.1f, new Vector3(3f, 4f, 0.4f), Mat("#4A3A2A"), false);
        Sign("The ring tower", pond + Vector3.Up * 50f, 1.2f);
        // the jetty and the boat
        BoatAt = ObjAt("ow_boat");
        Block("Boat", BoatAt, new Vector3(2f, 0.8f, 5f), Bark, false);
        Block("Jetty", BoatAt + Vector3.Forward * 10f, new Vector3(4f, 0.4f, 18f), Bark);
        Add("ow_boat", "boat", BoatAt, LevelTuning.TalkReach, null);
    }

    /// <summary>Row across (Use at the boat): the player lands inside the island gate, or back at the jetty.</summary>
    public void Row()
    {
        OnIsland = !OnIsland;
        Put(OnIsland ? IslandAt + new Vector3(0, 1.6f, -40f) : BoatAt + Vector3.Up * 0.5f + Vector3.Forward * 3f);
        Say(OnIsland ? "You row across the pond. The ring tower stands over the island's walls." : "You row back to the jetty.");
    }

    // ------------------------------------------------------------------ the mountains
    void BuildMountains()
    {
        var rng = new RandomNumberGenerator { Seed = 11 };
        var ground = Level.OpenGround;
        for (float z = ground.Position.Y + 150f; z < Mathf.Min(SeaAt, ground.End.Y) - 100f; z += 260f)
        {
            for (int row = 0; row < 3; row++)
            {
                float h = rng.RandfRange(260f, 520f) * (row == 1 ? 1.2f : 0.8f), r = h * 0.75f;
                float x = RidgeX - row * 320f + rng.RandfRange(-60f, 60f);
                var peak = new CsgCylinder3D { Name = $"Peak_{Peaks.Count}", Cone = true, Radius = r, Height = h, Sides = 10, Material = RockMat, UseCollision = true };
                AddChild(peak);
                peak.GlobalPosition = W(x, z + rng.RandfRange(-60f, 60f), h * 0.5f);
                var cap = new CsgCylinder3D { Name = "Snow", Cone = true, Radius = r * 0.25f, Height = h * 0.25f, Sides = 10, Material = SnowMat, UseCollision = false };
                peak.AddChild(cap);
                cap.Position = new Vector3(0, h * 0.375f + 0.5f, 0);
                Peaks.Add(peak);
            }
        }
        Sign("West: the Verdant Crowns", W(RidgeX + 300f, 0, 80f), 2.5f);
    }

    // ------------------------------------------------------------------ the rest: signs and the region's edge
    void BuildMarks()
    {
        var g = Level.OpenGround;
        Sign("North-east: the Endless Reach", W(1400f, -1400f, 40f), 2f);
        Sign("East: the Verdant Veil", W(1800f, 200f, 40f), 2f);
        Sign("The First King's temple (north-west)", W(-1600f, -1700f, 40f), 1.6f);
        for (int i = 0; i < 40; i++)   // a few east farm fields by the walls
            Block($"EastField_{i}", W(CityRadius + 80f + (i % 8) * 70f, -250f + (i / 8) * 110f, -0.2f), new Vector3(60f, 0.3f, 90f), FieldMat, false);
        // the region's edge: plain walls for the greybox
        float h = 200f;
        var c = new Vector3(g.Position.X + g.Size.X * 0.5f, 0, g.Position.Y + g.Size.Y * 0.5f);
        foreach (var (n, at, size) in new[]
        {
            ("EdgeN", new Vector3(c.X, 0, g.Position.Y), new Vector3(g.Size.X, h, 4f)), ("EdgeS", new Vector3(c.X, 0, g.End.Y), new Vector3(g.Size.X, h, 4f)),
            ("EdgeW", new Vector3(g.Position.X, 0, c.Z), new Vector3(4f, h, g.Size.Y)), ("EdgeE", new Vector3(g.End.X, 0, c.Z), new Vector3(4f, h, g.Size.Y)),
        })
        {
            Block(n, Level.ToGlobal(at), size, Mat("#C8D8E8", 0.2f, 0.15f));
        }
    }

    protected override void Tick(float d)
    {
        Talk.Tick();
        if (_towerCooldown > 0f) _towerCooldown -= d;
        if (UsePressed && Near(BoatAt, LevelTuning.TalkReach)) Row();
        else if (UsePressed && OnIsland && Near(IslandAt + new Vector3(0, 0, -40f), LevelTuning.TalkReach)) Row();
        if (_towerCooldown <= 0f && Near(TowerDoor, 2.5f) && Mathf.Abs(PlayerAt.Y - TowerDoor.Y) < 3f)
        {
            _towerCooldown = 3f;
            Say("The ring tower's door.");
            ToTower?.Invoke();
        }
    }

    protected override void OnTalkEnded(string id) { }
}
