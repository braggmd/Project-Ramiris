using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>v9.0 (OPTION): the north region's greybox, overworld_north_blockout.json, on Oriid's map
/// [Oriid via coordinator - 17:36 - 12/02/2026]: the great lake (the Twin Mirrors) that feeds the city, and the
/// Whispering Groves round it. Same world frame as the central region (north -z, east +x, city at 0,0).
///   The lake, its dam on the south shore (the central file's dam) and the channel stub toward the city.
///   The grove road up the west shore to the Grove Wardens' village; the woods everywhere else, kept off the lake, the
///     road and the clearings.
///   Every site is a clearing with a chime tree (pale, lit). Its talks play as in the slice spaces (SliceKit: walk up,
///     once each, "need" flags respected).
///   Chime Storms: ChimeStorm is on in the storm hollow's reach; the hollow's chime trees burn brighter.
///   The region's edge is a plain wall; the north edge is signed as the edge storm.</summary>
public partial class GrovesKit : SliceKit
{
    public Vector2 LakeAt { get; private set; } = new(0, -2100);
    public float LakeRadius { get; private set; } = 650f;
    public float CityRadius { get; private set; } = 550f;
    public readonly List<Vector3> Road = new();
    public readonly Dictionary<string, Vector3> Clearings = new();
    public int Trees { get; private set; }
    public bool ChimeStorm { get; private set; }
    Vector3 _stormAt; float _stormR;
    readonly List<Node3D> _stormChimes = new();

    static readonly StandardMaterial3D WaterMat = new() { AlbedoColor = new Color(0.2f, 0.45f, 0.62f), Roughness = 0.7f, MetallicSpecular = 0.1f };
    static readonly StandardMaterial3D TreeMat = Mat("#3A5434"), RoadMat = Mat("#8A7A5E"), DamMat = Mat("#A89A84"), Chime = Mat("#DCE8F0", 0.6f), ChimeBright = Mat("#E8F4FF", 2.2f);

    Vector3 W(float x, float z, float y = 0f) => Level.ToGlobal(new Vector3(x, y, z));

    protected override void Build()
    {
        base.Build();
        ReadFile();
        foreach (var r in Level.Data.Rooms) Clearings[r.Id] = Level.ToGlobal(r.At);
        var lake = W(LakeAt.X, LakeAt.Y);
        var disc = new MeshInstance3D { Name = "Lake", Mesh = new CylinderMesh { TopRadius = LakeRadius, BottomRadius = LakeRadius, Height = 0.1f, RadialSegments = 64 }, MaterialOverride = WaterMat };
        AddChild(disc);
        disc.GlobalPosition = lake + Vector3.Up * 0.6f;
        Block("Dam", W(LakeAt.X, LakeAt.Y + LakeRadius + 10f), new Vector3(260f, 18f, 14f), DamMat);
        float zTop = LakeAt.Y + LakeRadius + 20f, zBot = -CityRadius;
        var ch = new MeshInstance3D { Name = "Channel", Mesh = new PlaneMesh { Size = new Vector2(24f, zBot - zTop) }, MaterialOverride = WaterMat };
        AddChild(ch);
        ch.GlobalPosition = W(LakeAt.X, (zTop + zBot) * 0.5f) + Vector3.Up * 0.6f;
        Sign("The Twin Mirrors", lake + Vector3.Up * 60f, 2f);
        // the grove road: dam, west shore, Sorrel's clearing, the village
        foreach (var id in new[] { "gr_dam", "gr_road", "gr_sorrel", "gr_village" }) if (Clearings.TryGetValue(id, out var at)) Road.Add(at);
        for (int i = 0; i + 1 < Road.Count; i++)
        {
            var a = Road[i]; var b = Road[i + 1];
            var seg = new CsgBox3D { Name = $"Road_{i}", Size = new Vector3(8f, 0.2f, a.DistanceTo(b)), Material = RoadMat, UseCollision = false };
            AddChild(seg);
            seg.GlobalTransform = new Transform3D(Basis.LookingAt((b - a).Normalized(), Vector3.Up), (a + b) * 0.5f + Vector3.Up * 0.1f);
        }
        // a chime tree at every clearing
        foreach (var r in Level.Data.Rooms)
        {
            if (r.Id == "gr_dam") continue;
            var c = Level.ToGlobal(r.At) + Level.GlobalBasis * new Vector3(-r.Radius * 0.6f, 0, -r.Radius * 0.6f);
            var t = Block("ChimeTree_" + r.Id, c, new Vector3(3f, 26f, 3f), r.Id == "gr_storm" ? ChimeBright : Chime, false);
            if (r.Id == "gr_storm") { _stormChimes.Add(t); _stormAt = Level.ToGlobal(r.At); _stormR = r.Radius * 3f; }
            Sign(r.Name, Level.ToGlobal(r.At) + Vector3.Up * 34f, 0.6f);
        }
        BuildWoods();
        BuildEdge();
    }

    void ReadFile()
    {
        string path = BlockoutData.Folder + Level.Data.Name + "_blockout.json";
        if (!FileAccess.FileExists(path)) return;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        if (!doc.RootElement.TryGetProperty("overworld", out var o)) return;
        float F(string k, float or) => o.TryGetProperty(k, out var v) ? v.GetSingle() : or;
        LakeRadius = F("lakeRadius", LakeRadius); CityRadius = F("cityRadius", CityRadius);
        if (o.TryGetProperty("lakeAt", out var l) && l.GetArrayLength() == 2) LakeAt = new Vector2(l[0].GetSingle(), l[1].GetSingle());
    }

    /// <summary>True where a tree may stand: not in the lake, on the road or in a clearing.</summary>
    public bool TreeFree(Vector3 world)
    {
        var p = Level.ToLocal(world);
        if (new Vector2(p.X, p.Z).DistanceTo(LakeAt) < LakeRadius + 30f) return false;
        foreach (var r in Level.Data.Rooms) if (new Vector2(p.X - r.At.X, p.Z - r.At.Z).Length() < r.Radius + 25f) return false;
        for (int i = 0; i + 1 < Road.Count; i++)
        {
            var a = Level.ToLocal(Road[i]); var b = Level.ToLocal(Road[i + 1]);
            var a2 = new Vector2(a.X, a.Z); var b2 = new Vector2(b.X, b.Z); var q = new Vector2(p.X, p.Z);
            var ab = b2 - a2; float t = Mathf.Clamp((q - a2).Dot(ab) / ab.LengthSquared(), 0f, 1f);
            if (q.DistanceTo(a2 + ab * t) < 18f) return false;
        }
        return p.Z < -CityRadius - 150f;   // the woods stop short of the city's north fields
    }

    void BuildWoods()
    {
        var g = Level.OpenGround;
        var rng = new RandomNumberGenerator { Seed = 23 };
        var spots = new List<Vector3>();
        for (int i = 0; i < 8000 && spots.Count < 2600; i++)
        {
            var at = new Vector3(rng.RandfRange(g.Position.X, g.End.X), 0f, rng.RandfRange(g.Position.Y, g.End.Y));
            if (TreeFree(Level.ToGlobal(at))) spots.Add(at + Vector3.Up * 18f);
        }
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new CylinderMesh { TopRadius = 0f, BottomRadius = 10f, Height = 36f, RadialSegments = 6 }, InstanceCount = spots.Count };
        for (int i = 0; i < spots.Count; i++) mm.SetInstanceTransform(i, new Transform3D(Basis.Identity, spots[i]));
        Level.AddChild(new MultiMeshInstance3D { Name = "Groves", Multimesh = mm, MaterialOverride = TreeMat });
        Trees = spots.Count;
    }

    void BuildEdge()
    {
        var g = Level.OpenGround;
        float h = 200f;
        var c = new Vector3(g.Position.X + g.Size.X * 0.5f, 0, g.Position.Y + g.Size.Y * 0.5f);
        foreach (var (n, at, size) in new[]
        {
            ("EdgeN", new Vector3(c.X, 0, g.Position.Y), new Vector3(g.Size.X, h, 4f)),
            ("EdgeW", new Vector3(g.Position.X, 0, c.Z), new Vector3(4f, h, g.Size.Y)), ("EdgeE", new Vector3(g.End.X, 0, c.Z), new Vector3(4f, h, g.Size.Y)),
        })
            Block(n, Level.ToGlobal(at), size, Mat("#C8D8E8", 0.2f, 0.15f));
        Sign("North: the edge storm", Level.ToGlobal(new Vector3(c.X, 60f, g.Position.Y + 80f)), 2.5f);
        Sign("South: Lucendra", W(0, -CityRadius - 120f, 40f), 2f);
    }

    void Sign(string text, Vector3 world, float size = 1f)
    {
        var l = new Label3D { Name = "Sign_" + text.Replace(' ', '_').Replace(":", "").Replace("'", ""), Text = text, FontSize = 96, PixelSize = 0.25f * size, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = new Color(1, 1, 1, 0.85f) };
        AddChild(l);
        l.GlobalPosition = world;
    }

    protected override void Tick(float d)
    {
        base.Tick(d);
        bool storm = _stormR > 0f && PlayerAt.DistanceTo(_stormAt) < _stormR;
        if (storm != ChimeStorm)
        {
            ChimeStorm = storm;
            if (storm) Say("The trees start to ring. A Chime Storm: every voice in the grove sounds like someone you lost.");
        }
    }
}
