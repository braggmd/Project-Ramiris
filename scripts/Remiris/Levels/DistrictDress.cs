using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/30. How a whole district shows that its dead blocks are lived in again (Oriid's card, 12/29:
/// each district changes as it fills). Dresses the last stretch of its high street, where everybody walks in, from
/// <see cref="CityWorks.DistrictStage"/> alone:
///   0 dead lamps and black pools; 1 the lamps burn; 2 the pools are gone and washing hangs across the street;
///   3 stalls down both sides, lamps strung overhead and the district's name on a board.
/// The street packs that leave (StreetDangers) and the bigger crowd (DistrictLife) read the same stage. Holds no state.</summary>
public partial class DistrictDress : Node3D
{
    public RegionKit Kit;
    public CityWorks.Quarter Data;
    public int Stage { get; private set; } = -1;
    public string LastLine { get; private set; } = "";
    public Vector3 Middle { get; private set; }
    Node3D _now;
    bool _hooked;
    float _t;

    static StandardMaterial3D M(string hex, bool twoSided = false) => new() { AlbedoColor = new Color(hex), Roughness = 0.85f, CullMode = twoSided ? BaseMaterial3D.CullModeEnum.Disabled : BaseMaterial3D.CullModeEnum.Back };
    static readonly StandardMaterial3D Wood = M("#5C452E"), Pave = M("#8E8578"), Rope = M("#8E7C5C");
    static readonly StandardMaterial3D[] Cloths = { M("#8C3B34", true), M("#C9B48A", true), M("#3F5F7A", true), M("#D8D0BE", true), M("#5E6B45", true) };

    public void Raise()
    {
        AddToGroup("no_batch");
        CityWorks.DistrictGrew += Grew;
        _hooked = true;
        Build();
    }

    public override void _ExitTree()
    {
        if (_hooked) CityWorks.DistrictGrew -= Grew;
        _hooked = false;
        base._ExitTree();
    }

    void Grew(string district, int stage)
    {
        if (district != Data.Id) return;
        LastLine = Data.Stages[stage];
        if (stage < CityWorks.DistrictStage(district)) return;   // a whole street came home at once: only the last word
        Kit.Level.Player?.Post($"{LastLine} {SideStreets.ReturnLine(district, stage)}".TrimEnd());   // 12/31: and who moves back into the lanes (SideStreetsReturn.cs)
        if (stage == 3) RegionKit.Tell("district_whole", Data.Name, Constants.DistrictFame, district: "");
    }

    public void Tick(float d, Vector3 me)
    {
        if ((_t -= d) > 0f) return;
        _t = 0.5f;
        if (Stage != CityWorks.DistrictStage(Data.Id)) Build();
    }

    /// <summary>The high street, or the road named in the data for a district too near the Ring to have one (it is paved here).</summary>
    List<Vector3> Path => _path ??= Data.Street?.Select(q => Kit.CityCentre + Kit.Level.GlobalBasis * new Vector3(q.X, 0f, q.Y)).ToList() ?? Kit.HeartStreetPaths[Data.Id];
    List<Vector3> _path;

    /// <summary>Spots down the street, from its district end back toward the Ring: (middle of the street, its way).</summary>
    IEnumerable<(Vector3 at, Vector3 way)> Spots(float first, float step, int count)
    {
        var path = Path;
        float want = first; int n = 0;
        for (int i = path.Count - 1; i > 0 && n < count; i--)
        {
            var along = (path[i - 1] - path[i]) with { Y = 0f };
            float len = along.Length();
            for (; want <= len && n < count; want += step, n++) yield return (path[i] + along / len * want, along / len);
            want -= len;
        }
    }

    void Build()
    {
        Stage = CityWorks.DistrictStage(Data.Id);
        _now?.QueueFree();
        var root = _now = new Node3D { Name = "Now" }; AddChild(root);
        var look = new Node3D { Name = "Look" }; root.AddChild(look);
        float edge = Constants.WorldStreetHalf + 1f, floor = Kit.CityCentre.Y + 0.21f;
        if (Data.Street != null)
        {
            var (a, b) = (Path[0], Path[^1]); var along = b - a;
            var road = new Node3D(); look.AddChild(road); road.GlobalPosition = ((a + b) * 0.5f) with { Y = floor - 0.02f }; road.GlobalRotation = new Vector3(0f, Mathf.Atan2(along.X, along.Z), 0f);
            Box(road, new Vector3(Constants.WorldStreetHalf * 2f - 2f, 0.04f, along.Length()), Vector3.Zero, Pave);
        }
        var style = BlockLook.Of(Data.Id); var strung = new List<(Mason, Transform3D)>();
        int i = 0;
        foreach (var (c, way) in Spots(6f, Constants.DistrictDressStep, 4))
        {
            if (i == 1) Middle = c;
            var at = c with { Y = floor };
            var side = way.Cross(Vector3.Up);
            float yaw = Mathf.Atan2(way.X, way.Z);
            // the frame of this stretch: X across the street, Z along it
            var f = new Node3D(); look.AddChild(f); f.GlobalPosition = at; f.GlobalRotation = new Vector3(0f, yaw, 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                Piece(f, Stage >= 1 ? "LU_lamp_post" : "DU_hes_dead_lamp", new Vector3(s * edge, 0f, 0f), -s * Mathf.Pi * 0.5f);
                var post = new StaticBody3D(); root.AddChild(post);
                post.GlobalPosition = at + side * s * edge + Vector3.Up * 1.8f;
                post.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.35f, 3.6f, 0.35f) } });
                if (Stage < 1) continue;
                var lamp = new OmniLight3D { LightColor = new Color("#FFC982"), LightEnergy = 1.5f, OmniRange = 12f, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 70f, DistanceFadeLength = 25f };
                f.AddChild(lamp); lamp.Position = new Vector3(s * (edge - 0.6f), 3.3f, 0f);
                lamp.AddToGroup(StealthWorld.LightGroup);
            }
            if (Stage < 2) { Piece(f, "MH_sludge_pool", new Vector3((i % 2 * 2 - 1) * 5.5f, 0.02f, 5f), i, 1.3f); Piece(f, "MH_sludge_pool", new Vector3((i % 2 * 2 - 1) * -6.5f, 0.02f, 10f), i + 2f, 0.9f); }
            else
            {
                Box(f, new Vector3(edge * 2f, 0.03f, 0.03f), new Vector3(0f, 6.2f, 6f), Rope);
                foreach (float s in new[] { -1f, 1f }) Box(f, new Vector3(0.14f, 6.3f, 0.14f), new Vector3(s * edge, 3.15f, 6f), Wood);
                for (int k = 0; k < 10; k++) { float h = 0.9f + k % 3 * 0.3f; Box(f, new Vector3(1.1f, h, 0.03f), new Vector3(-7f + k * 1.55f, 6.18f - h * 0.5f, 6f), Cloths[(k + i) % Cloths.Length]); }
            }
            if (Stage >= 3)
            {
                float s = i % 2 * 2 - 1;
                Piece(f, i % 2 == 0 ? "LU_market_stall" : "FE_fest_stall", new Vector3(s * (edge + 0.8f), 0f, 11f), -s * Mathf.Pi * 0.5f);
                var stall = new StaticBody3D(); f.AddChild(stall); stall.Position = new Vector3(s * (edge + 0.8f), 0.5f, 11f);
                stall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.4f, 1f, 2.6f) } });
                var fm = new Mason(i); fm.LampString(new Vector3(-edge, 5.6f, 0f), new Vector3(edge, 5.6f, 0f), 0.8f, 11, new Color("#2F2A24"), new Color(style.Light)); fm.LampString(new Vector3(-edge, 5.6f, 0f), new Vector3(edge, 6.2f, 6f), 0.7f, 11, new Color("#2F2A24"), new Color(style.Light));
                foreach (float q in new[] { -1f, 1f }) BlockLook.Standard(fm, style, new Vector3(q * (edge + 0.35f), 0f, 0f), 5.6f);
                strung.Add((fm, f.GlobalTransform));
                if (i == 3)
                {
                    var name = new Label3D { Text = Data.Name.ToUpperInvariant(), FontSize = 96, PixelSize = 0.013f, Modulate = new Color("#FFE2A0"), OutlineSize = 8, VisibilityRangeEnd = 90f };
                    f.AddChild(name); name.Position = new Vector3(0f, 7.1f, 6.1f);
                }
            }
            i++;
        }
        // stalls' bodies and lamps sit under the pieces' frames: only the meshes merge
        WorldBatcher.MergeUnder(look, null, 240f);
        foreach (var (fm, at) in strung) { var n = new Node3D { Name = "Strung" }; root.AddChild(n); n.GlobalTransform = at; fm.Build(n); }
    }

    static void Piece(Node3D parent, string id, Vector3 at, float yaw = 0f, float scale = 1f)
    {
        var n = ProxyArt.Make($"pieces/{id}.glb");
        if (n == null) return;
        ProxyArt.Mark(n);
        parent.AddChild(n);
        n.Position = at; n.Rotation = new Vector3(0f, yaw, 0f); n.Scale = Vector3.One * scale;
    }
    static MeshInstance3D Shape(Node3D parent, Mesh mesh, Vector3 at, Material mat)
    {
        var m = new MeshInstance3D { Mesh = mesh, MaterialOverride = mat };
        parent.AddChild(m); m.Position = at;
        return m;
    }
    static void Box(Node3D parent, Vector3 size, Vector3 at, Material mat) => Shape(parent, new BoxMesh { Size = size }, at, mat);
}
