using Godot;
using Remiris.Movement;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Debugging;

public partial class TestRoom
{
    /// <summary>South-west corner of the 104 x 48 m bay. Clear of the shell parkour on +X.</summary>
    public static readonly Vector3 BayOrigin = new(-130f, 0f, 55f);
    public const float BayLength = 104f, BayWidth = 48f;
    public const float BayTier4 = 4f, BayTier8 = 8f, BayTier12 = 12f;
    public const float BayWallRun6 = 6f, BayWallRun8 = 8f;
    public const float BayLedge4 = 4f, BayLedge8 = 8f;
    public const float BayTower = 36f, BayWall = 24f;

    public bool Z2On { get; private set; } = true;
    public bool ZonesOn { get; private set; } = true;

    public void ToggleZ2()
    {
        Z2On = !Z2On;
        var hook = GetNodeOrNull<Node3D>("Config_bay/CraneHook");
        if (hook != null) hook.Visible = Z2On;
    }

    public void SetZones(bool on)
    {
        ZonesOn = on;
        var cfg = GetNodeOrNull<Node3D>("Config_bay");
        if (cfg == null) return;
        foreach (var n in cfg.GetChildren())
            if (n is Node3D body && body.IsInGroup("bay_zone")) body.Visible = on;
    }

    void BuildBay(Node3D root)
    {
        var stone = new StandardMaterial3D { AlbedoColor = new Color(0.90f, 0.91f, 0.92f), Roughness = 0.85f };
        var mark = new StandardMaterial3D { AlbedoColor = new Color(0.85f, 0.75f, 0.4f) };
        var brass = new StandardMaterial3D { AlbedoColor = new Color(0.72f, 0.58f, 0.28f), Metallic = 0.6f };
        var padMat = new StandardMaterial3D { AlbedoColor = new Color(0.15f, 0.62f, 0.72f), Roughness = 0.4f };
        var doorMat = new StandardMaterial3D { AlbedoColor = new Color(0.25f, 0.32f, 0.42f), Roughness = 0.6f };
        float floor = FloorTop;
        Vector3 At(float x, float y, float z) => BayOrigin + new Vector3(x, floor + y, z);
        void Tag(string text, Vector3 at, bool floor = false)
        {
            var label = BayLabel(text, at);
            if (floor) label.AddToGroup("bay_floor_label");
            root.AddChild(label);
        }

        root.AddChild(Plate("BayFloor", new Vector3(BayLength, 0.04f, BayWidth), At(BayLength * 0.5f, 0.02f, BayWidth * 0.5f),
            new StandardMaterial3D { AlbedoColor = new Color(0.38f, 0.40f, 0.43f), Roughness = 1f }));

        root.AddChild(Box("Tier4", new Vector3(4f, BayTier4, 4f), At(48f, BayTier4 * 0.5f, 32f), stone));
        root.AddChild(Box("Tier8", new Vector3(4f, BayTier8, 4f), At(56f, BayTier8 * 0.5f, 32f), stone));
        root.AddChild(Box("Tier12", new Vector3(4f, BayTier12, 4f), At(64f, BayTier12 * 0.5f, 32f), stone));
        Tag("4 m", At(54f, BayTier4 + 1.2f, 22f));
        Tag("8 m", At(56f, BayTier8 + 1.2f, 30f));
        Tag("12 m", At(64f, BayTier12 + 1.2f, 36f));
        // One row, spaced on Z, so a side view looking along X shows every wall and its label.
        // The top sits the named height above the bay floor plate (plate top is 0.04 m above FloorTop).
        void RunWall(string name, float h, float z, string label, bool probe)
        {
            var body = Box(name, new Vector3(0.6f, h, 3.2f), At(36f, 0.04f + h * 0.5f, z), probe ? mark : stone);
            body.AddToGroup(Remiris.Movement.WallRunSurface.City);
            body.AddToGroup(Remiris.Movement.WallRunSurface.Mark);
            root.AddChild(body);
            var tag = BayLabel(label, At(36.6f, 0.04f + h + 0.45f, z));
            tag.PixelSize = 0.012f;
            tag.FontSize = 48;
            tag.OutlineSize = 8;
            root.AddChild(tag);
        }
        RunWall("Probe55", 5.5f, 5f, "PROBE 5.5", true);
        RunWall("Probe59", 5.9f, 12f, "PROBE 5.9", true);
        RunWall("WallRun6", BayWallRun6, 19f, "RUN 6.0", false);
        RunWall("Probe61", 6.1f, 26f, "PROBE 6.1", true);
        RunWall("Probe75", 7.5f, 33f, "PROBE 7.5", true);
        RunWall("WallRun8", BayWallRun8, 40f, "RUN 8.0", false);
        root.AddChild(Box("Ledge4", new Vector3(4f, 0.4f, 3f), At(50f, BayLedge4, 22f), stone));
        root.AddChild(Box("Ledge8", new Vector3(4f, 0.4f, 3f), At(58f, BayLedge8, 22f), stone));
        Tag("LEDGE 4", At(50f, 1.2f, 46f));
        Tag("LEDGE 8", At(58f, 6.2f, 46f));
        Stair(root, "Exit8West", 2f, 24f, 8, 1f, stone);
        Stair(root, "Exit8East", 102f, 24f, 8, -1f, stone);
        Stair(root, "ExitHigh", 40f, 46f, 12, 0f, stone);
        Tag("EXIT 8 WEST", At(2f, 20f, 32f));
        Tag("EXIT 8 EAST", At(98f, 10f, 46f));
        Tag("HIGH EXIT", At(24f, 14f, 50f));

        root.AddChild(Box("KidStep06", new Vector3(3f, 0.6f, 2f), At(8f, 0.3f, 44f), stone));
        root.AddChild(Box("KidStep11", new Vector3(3f, 1.1f, 2f), At(13f, 0.55f, 44f), stone));
        root.AddChild(Box("KidStep12", new Vector3(3f, 1.2f, 2f), At(18f, 0.6f, 44f), stone));
        root.AddChild(Box("KidFail13", new Vector3(3f, 1.3f, 2f), At(23f, 0.65f, 44f), mark));
        Tag("KID 0.6", At(6f, 1.2f, 44f), true);
        Tag("1.1", At(18f, 1.7f, 44f), true);
        Tag("1.2", At(30f, 1.8f, 44f), true);
        Tag("1.3 FAIL", At(44f, 2f, 44f), true);

        // 24 m city wall. The walk gap stays 4 m so the soft boundary still meets a sprint.
        // The door is a 2 x 3 m panel in that gap and does not collide.
        root.AddChild(Box("GateWallWest", new Vector3(9.4f, BayWall, 1.2f), At(4.7f, BayWall * 0.5f, 1f), stone));
        root.AddChild(Box("GateWallEast", new Vector3(12.6f, BayWall, 1.2f), At(17.7f, BayWall * 0.5f, 1f), stone));
        var door = new MeshInstance3D
        {
            Name = "GateDoor",
            Mesh = new BoxMesh { Size = new Vector3(2f, 3f, 0.18f) },
            MaterialOverride = doorMat,
            Position = At(10.4f, 1.5f, 1.6f),
            Rotation = new Vector3(0f, Mathf.DegToRad(28f), 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        root.AddChild(door);
        var gate = new Area3D { Name = "Z3Gate", Position = At(12f, 18f, 1f), Monitoring = true, Monitorable = false };
        gate.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(12f, 36f, 3f) } });
        root.AddChild(gate);
        root.AddChild(ZoneBox("Z3Volume", new Vector3(12f, 36f, 3f), At(12f, 18f, 1.2f), new Color(0.2f, 0.75f, 0.35f, 0.28f)));
        root.AddChild(ZoneBox("Z3Line", new Vector3(12f, 0.06f, 0.18f), At(12f, 0.06f, 2.2f), new Color(0.25f, 0.9f, 0.4f, 0.95f)));
        Tag("Z3 GATE", At(12f, BayWall + 2.4f, 8f), true);
        Tag("Z3 36", At(28f, 36.6f, 12f));
        Tag("DOOR 2x3", At(2f, 4f, 8f), true);
        // 12 m wide: the gate strip only. The plain wall on either side stays landable.
        var boundary = new SoftBoundary
        {
            Name = "BayBoundary",
            Size = new Vector3(12f, Constants.BoundaryCoverHeight, Constants.BoundaryPushBand + 2f),
            Position = At(12f, Constants.BoundaryCoverHeight * 0.5f, -1f),
            Rotation = new Vector3(0f, Mathf.Pi, 0f),
        };
        root.AddChild(boundary);
        root.AddChild(ZoneBox("BoundaryBand", new Vector3(8f, 0.08f, Constants.BoundaryPushBand), At(12f, 0.08f, 4f), new Color(0.9f, 0.35f, 0.15f, 0.55f)));
        Tag("PUSH 4 m", At(22f, 2f, 8f), true);
        Tag("COVER 40", At(36f, Constants.BoundaryCoverHeight + 0.6f, 3f));

        root.AddChild(Box("Tower", new Vector3(2f, BayTower, 2f), At(70f, BayTower * 0.5f, 20f), stone));
        float[] towerZ = { 6f, 14f, 18f, 26f, 10f, 30f, 34f, 38f, 42f };
        int towerStep = 0;
        for (int h = 4; h <= (int)BayTower; h += 4)
        {
            root.AddChild(Box($"TowerMark{h}", new Vector3(2.6f, 0.45f, 2.6f), At(70f, h, 20f), mark));
            Tag($"{h} m", At(42f, h + 0.6f, towerZ[towerStep]));
            towerStep++;
        }

        // Crane mock. Dimensions from gen_plaza.py lines 64-66. Z2 toggles the hook.
        var post = Box("CranePost", new Vector3(1.2f, 10f, 1.2f), At(80f, 5f, 30f), brass);
        var arm = Box("CraneArm", new Vector3(0.6f, 0.6f, 14f), At(80f, 10.2f, 24f), brass);
        arm.Rotation = new Vector3(Mathf.DegToRad(17f), 0f, 0f);
        var hook = Box("CraneHook", new Vector3(0.3f, 3.5f, 0.3f), At(80f, 8.2f, 18f), brass);
        hook.Name = "CraneHook";
        var perch = Box("Perch", new Vector3(3f, 0.4f, 3f), At(80f, 12f, 18f), stone);
        foreach (var piece in new[] { post, arm, hook, perch })
            piece.AddToGroup(WallRunSurface.NoLanding);
        root.AddChild(post);
        root.AddChild(arm);
        root.AddChild(hook);
        root.AddChild(perch);
        root.AddChild(ZoneBox("CraneZone", new Vector3(10f, 14.5f, 18f), At(80f, 7.25f, 24.5f), new Color(0.85f, 0.55f, 0.15f, 0.28f)));
        Tag("Z2", At(86f, 18f, 46f));
        Tag("PERCH 12", At(86f, 11f, 4f));
        Tag("CRANE 14.5", At(96f, 15.2f, 20f));
        Tag("NO LANDING", At(80f, 0.6f, 24.5f), true);
        Tag("TOWER", At(70f, BayTower + 2f, 4f));

        AddPad(root, "PadA", At(25f, 0.08f, 36f), padMat);
        AddPad(root, "PadB", At(80f, 0.08f, 28f), padMat);
        var padIn = Box("PadIn", new Vector3(2.4f, 0.35f, 2.4f), At(80f, 0.18f, 28f), padMat);
        padIn.AddToGroup(WallRunSurface.NoLanding);
        root.AddChild(padIn);
        AddPad(root, "Pad40", At(40f, 0.08f, 36f), padMat);
        AddPad(root, "PadOut", At(80f, 0.08f, 13f), padMat);
        AddPad(root, "Pad80", At(80f, 0.08f, 40f), padMat);
        AddPad(root, "Pad100", At(100f, 0.08f, 36f), padMat);
        Tag("PAD 25", At(27f, 2f, 38f), true);
        Tag("PAD 40", At(30f, 2f, 16f), true);
        Tag("PAD IN", At(74f, 2f, 28f), true);
        Tag("PAD OUT", At(74f, 2f, 13f), true);
        Tag("PAD 80", At(82f, 2f, 42f), true);
        Tag("PAD 100", At(100f, 2f, 33f), true);

        for (int m = 0; m <= 100; m += 10)
        {
            root.AddChild(Box($"RunMark{m}", new Vector3(0.15f, 0.7f, 0.15f), At(2f + m, 0.35f, 40f), mark));
            Tag($"{m}", At(2f + m, 1.3f, 40f), true);
        }
        root.AddChild(Plate("ScaleBar", new Vector3(10f, 0.08f, 0.35f), At(8f, 0.08f, 46.5f),
            new StandardMaterial3D { AlbedoColor = new Color(0.08f, 0.08f, 0.1f) }));
        root.AddChild(Box("ScaleTick0", new Vector3(0.35f, 1.4f, 0.35f), At(3f, 0.7f, 46.2f), mark));
        root.AddChild(Box("ScaleTick4", new Vector3(0.35f, 1.4f, 0.35f), At(7f, 0.7f, 46.2f), mark));
        root.AddChild(Box("ScaleTick8", new Vector3(0.35f, 1.4f, 0.35f), At(11f, 0.7f, 46.2f), mark));
        Tag("0", At(3f, 1.6f, 52.2f), true);
        Tag("4", At(7f, 1.6f, 52.2f), true);
        Tag("8", At(11f, 1.6f, 52.2f), true);
        Tag("10 m", At(18f, 2.4f, 52.2f), true);
        Tag("TEST YARD  104 x 48", At(8f, 3f, 18f), true);
    }

    static void Stair(Node3D root, string name, float x, float z, int rise, float stepX, Material mat)
    {
        float depth = stepX == 0f ? 1f : 1.2f;
        float width = stepX == 0f ? 2f : 1.6f;
        for (int i = 1; i <= rise; i++)
        {
            float along = stepX == 0f ? z - i * 1f : x + stepX * i;
            var size = stepX == 0f ? new Vector3(width, 0.28f, depth) : new Vector3(depth, 0.28f, width);
            var at = stepX == 0f
                ? TestRoom.BayOrigin + new Vector3(x, TestRoom.FloorTop + i - 0.14f, along)
                : TestRoom.BayOrigin + new Vector3(along, TestRoom.FloorTop + i - 0.14f, z);
            root.AddChild(Box($"{name}Step{i}", size, at, mat));
        }
        var deck = stepX == 0f
            ? TestRoom.BayOrigin + new Vector3(x, TestRoom.FloorTop + rise, z)
            : TestRoom.BayOrigin + new Vector3(x, TestRoom.FloorTop + rise, z);
        root.AddChild(Box(name, new Vector3(3f, 0.3f, 3f), deck, mat));
    }

    static void AddPad(Node3D root, string name, Vector3 at, Material mat)
    {
        var pad = new Area3D { Name = name, Position = at, Monitoring = true };
        pad.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(3f, 1.2f, 3f) } });
        pad.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = 1.5f, BottomRadius = 1.5f, Height = 0.12f },
            MaterialOverride = mat,
            Position = Vector3.Zero,
        });
        root.AddChild(pad);
    }

    static MeshInstance3D Plate(string name, Vector3 size, Vector3 at, Material mat) => new()
    {
        Name = name,
        Mesh = new BoxMesh { Size = size },
        MaterialOverride = mat,
        Position = at,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
    };

    static MeshInstance3D ZoneBox(string name, Vector3 size, Vector3 at, Color color)
    {
        var box = new MeshInstance3D
        {
            Name = name,
            Mesh = new BoxMesh { Size = size },
            Position = at,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = color,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            },
        };
        box.AddToGroup("bay_zone");
        return box;
    }

    static Label3D BayLabel(string text, Vector3 at) => new()
    {
        Text = text,
        FontSize = 64,
        PixelSize = 0.028f,
        OutlineSize = 16,
        Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
        NoDepthTest = true,
        Position = at,
        Modulate = new Color(0.08f, 0.07f, 0.06f),
        OutlineModulate = new Color(1f, 0.96f, 0.88f),
    };
}
