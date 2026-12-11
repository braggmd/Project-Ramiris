using Godot;

namespace Remiris.Debugging;

/// <summary>Festival scenes lane (12/11, Oriid: "clean up the test world layout; keep the giant cube; arrange stations by
/// theme with floor labels"). The test room's stations were dropped wherever there was space: the metal props sat on top
/// of the AI people, the Day One door stood inside the parkour, the heat bar beside the spawn and the water and lamp 40 m
/// off on their own. Now each theme has its own district round the centre ring, the way test maps in shipped games are
/// laid out: a tinted floor area, a big label painted on the floor at the edge that faces the centre (readable as you walk
/// up to it), the stations listed under it, and a coloured path from the ring to it.
///
/// Areas are (x0, x1, z0, z1) in metres on the room floor; +Z is ahead of the spawn. The configs lane (the panel's setups
/// and the 25/50/100 m marks) stays straight ahead. Nothing here collides: only the stations themselves do.</summary>
public partial class TestRoom
{
    public sealed record District(string Id, string Title, string Stations, float X0, float X1, float Z0, float Z1, string Hex)
    {
        public Vector3 Center => new((X0 + X1) * 0.5f, 0f, (Z0 + Z1) * 0.5f);
        public bool Contains(Vector3 p) => p.X >= X0 && p.X <= X1 && p.Z >= Z0 && p.Z <= Z1;
    }

    public static readonly District[] Districts =
    {
        new("configs", "TEST SETUPS", "Select / F10 picks a setup  ·  25 m  50 m  100 m", -7f, 7f, 6f, 104f, "4A4C58"),
        new("combat", "COMBAT", "practice dummies  ·  foe group  ·  allies to heal", -48f, -24f, -12f, 22f, "7A3B34"),
        new("movement", "MOVEMENT", "step  ·  gap  ·  mantle  ·  wall run  ·  kick wall  ·  crawl", 21f, 42f, -22f, 46f, "345E7A"),
        new("powers", "POWERS & ELEMENTS", "heat bar  ·  water and lamp  ·  metal for Draw", -2f, 20f, -42f, -14f, "7A6234"),
        new("world", "WORLD & STORY", "test-world pad  ·  Day One door", -24f, -6f, -28f, -2f, "5A3F6E"),
        new("people", "PEOPLE & AI", "careful  ·  fragile  ·  guard  ·  civilian", 8f, 20.5f, 2f, 16f, "3E6A44"),
    };

    /// <summary>Where the theme stations stand (floor x, z).</summary>
    public static readonly Vector3 PowersBar = new(2f, 0f, -20f);
    public static readonly Vector3 PowersWater = new(4f, 0f, -32f);
    public static readonly Vector3 MetalAt = new(15f, 0f, -28f);
    public static readonly Vector3 StoryDoor = new(-15f, 0f, -21f);

    public static District DistrictAt(Vector3 p)
    {
        foreach (var d in Districts) if (d.Contains(p)) return d;
        return null;
    }

    void BuildDistricts(Node3D shell)
    {
        var root = new Node3D { Name = "Districts" };
        shell.AddChild(root);
        MaybeRoomMap();
        foreach (var d in Districts)
        {
            var col = new Color(d.Hex);
            var floorMat = new StandardMaterial3D { AlbedoColor = col, Roughness = 1f };
            var size = new Vector3(d.X1 - d.X0, 0.02f, d.Z1 - d.Z0);
            root.AddChild(new MeshInstance3D { Name = "Floor_" + d.Id, Mesh = new BoxMesh { Size = size }, MaterialOverride = floorMat, Position = new Vector3(d.Center.X, FloorTop + 0.012f, d.Center.Z), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            // the edge that faces the centre: where a ray from the ring enters the area
            var dir = d.Center with { Y = 0f };
            dir = dir.LengthSquared() > 0.01f ? dir.Normalized() : Vector3.Back;
            var edge = Entry(d, dir);
            // a path from the ring to that edge
            float from = CenterRingRadius + 0.6f, len = Mathf.Max(0f, edge.Length() - from);
            if (len > 0.5f)
            {
                var pathMat = new StandardMaterial3D { AlbedoColor = col.Lightened(0.25f), Roughness = 1f };
                var mid = dir * (from + len * 0.5f);
                var path = new MeshInstance3D { Name = "Path_" + d.Id, Mesh = new BoxMesh { Size = new Vector3(0.7f, 0.02f, len) }, MaterialOverride = pathMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                root.AddChild(path);
                path.Position = new Vector3(mid.X, FloorTop + 0.012f, mid.Z);
                path.Rotation = new Vector3(0f, Mathf.Atan2(dir.X, dir.Z), 0f);
            }
            // the floor label: title, and the stations under it (nearer the reader), both reading from the centre
            float yaw = Mathf.Atan2(-dir.X, -dir.Z);
            root.AddChild(FloorText("Label_" + d.Id, d.Title, 120, edge + dir * 3.2f, yaw, Colors.White));
            root.AddChild(FloorText("Stations_" + d.Id, d.Stations, 64, edge + dir * 1.4f, yaw, new Color(1f, 0.93f, 0.78f)));
            // the same name on the path at the ring, so the way out of the centre is labelled too
            if (len > 3f) root.AddChild(FloorText("Sign_" + d.Id, d.Title, 56, dir * (from + 1.4f), yaw, col.Lightened(0.6f)));
        }
    }

    /// <summary>Dev: <c>-- --scene=yard --room-map</c> looks straight down on the room (a map of the districts for shots).</summary>
    void MaybeRoomMap()
    {
        if (System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--room-map") < 0) return;
        var cam = new Camera3D { Name = "RoomMapCam", Projection = Camera3D.ProjectionType.Orthogonal, Size = 110f, Far = 400f };
        AddChild(cam);
        cam.GlobalPosition = new Vector3(-3f, 150f, 2f);
        cam.GlobalRotation = new Vector3(-Mathf.Pi * 0.5f, Mathf.Pi, 0f);   // +Z (ahead of the spawn) at the top
        Callable.From(() => cam.MakeCurrent()).CallDeferred();
        GetTree().CreateTimer(0.5).Timeout += () => { if (IsInstanceValid(cam)) cam.MakeCurrent(); };
        GetTree().CreateTimer(1.5).Timeout += () => { if (IsInstanceValid(cam)) cam.MakeCurrent(); };
    }

    static Vector3 Entry(District d, Vector3 dir)
    {
        if (d.Contains(Vector3.Zero)) return Vector3.Zero;
        for (float t = 0f; t < 200f; t += 0.25f) { var p = dir * t; if (d.Contains(p)) return p; }
        return new Vector3(Mathf.Clamp(0f, d.X0, d.X1), 0f, Mathf.Clamp(0f, d.Z0, d.Z1));
    }

    /// <summary>Text painted flat on the floor, its top pointing away from the centre (yaw), readable walking outward.</summary>
    static Label3D FloorText(string name, string text, int size, Vector3 at, float yaw, Color color) => new()
    {
        Name = name,
        Text = text,
        FontSize = size,
        PixelSize = 0.01f,
        OutlineSize = size / 8,
        OutlineModulate = new Color(0f, 0f, 0f, 0.55f),
        Modulate = color,
        Position = new Vector3(at.X, FloorTop + 0.1f, at.Z),
        Rotation = new Vector3(-Mathf.Pi * 0.5f, yaw, 0f),
        DoubleSided = false,
        Shaded = false,
    };
}
