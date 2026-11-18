using Godot;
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
        void Tag(string text, Vector3 at) => root.AddChild(BayLabel(text, at));

        root.AddChild(Plate("BayFloor", new Vector3(BayLength, 0.04f, BayWidth), At(BayLength * 0.5f, 0.02f, BayWidth * 0.5f),
            new StandardMaterial3D { AlbedoColor = new Color(0.38f, 0.40f, 0.43f), Roughness = 1f }));

        root.AddChild(Box("Tier4", new Vector3(4f, BayTier4, 4f), At(8f, BayTier4 * 0.5f, 8f), stone));
        root.AddChild(Box("Tier8", new Vector3(4f, BayTier8, 4f), At(16f, BayTier8 * 0.5f, 8f), stone));
        root.AddChild(Box("Tier12", new Vector3(4f, BayTier12, 4f), At(24f, BayTier12 * 0.5f, 8f), stone));
        Tag("4 m", At(8f, BayTier4 + 0.6f, 8f));
        Tag("8 m", At(16f, BayTier8 + 0.6f, 8f));
        Tag("12 m", At(24f, BayTier12 + 0.6f, 8f));
        root.AddChild(Box("WallRun6", new Vector3(0.6f, BayWallRun6, 16f), At(36f, BayWallRun6 * 0.5f, 14f), stone));
        root.AddChild(Box("WallRun8", new Vector3(0.6f, BayWallRun8, 16f), At(42f, BayWallRun8 * 0.5f, 14f), stone));
        Tag("RUN 6", At(36f, BayWallRun6 + 0.6f, 14f));
        Tag("RUN 8", At(42f, BayWallRun8 + 0.6f, 14f));
        root.AddChild(Box("Ledge4", new Vector3(4f, 0.4f, 3f), At(50f, BayLedge4, 10f), stone));
        root.AddChild(Box("Ledge8", new Vector3(4f, 0.4f, 3f), At(58f, BayLedge8, 10f), stone));
        root.AddChild(Box("Exit8b", new Vector3(4f, 0.4f, 3f), At(58f, BayLedge8, 18f), stone));
        root.AddChild(Box("ExitHigh", new Vector3(4f, 0.4f, 3f), At(66f, 12f, 10f), stone));
        Tag("EXIT 4", At(50f, BayLedge4 + 0.8f, 10f));
        Tag("EXIT 8", At(58f, BayLedge8 + 0.8f, 10f));
        Tag("EXIT 8b", At(58f, BayLedge8 + 0.8f, 18f));
        Tag("HIGH EXIT", At(66f, 13f, 10f));

        root.AddChild(Box("KidStep06", new Vector3(3f, 0.6f, 2f), At(8f, 0.3f, 44f), stone));
        root.AddChild(Box("KidStep11", new Vector3(3f, 1.1f, 2f), At(13f, 0.55f, 44f), stone));
        root.AddChild(Box("KidStep12", new Vector3(3f, 1.2f, 2f), At(18f, 0.6f, 44f), stone));
        root.AddChild(Box("KidFail13", new Vector3(3f, 1.3f, 2f), At(23f, 0.65f, 44f), mark));
        Tag("KID 0.6", At(8f, 1.2f, 44f));
        Tag("1.1", At(13f, 1.7f, 44f));
        Tag("1.2", At(18f, 1.8f, 44f));
        Tag("1.3 FAIL", At(23f, 2f, 44f));

        // 24 m city wall. The walk gap stays 4 m so the soft boundary still meets a sprint.
        // The door is a 2 x 3 m panel in that gap and does not collide.
        root.AddChild(Box("GateWallWest", new Vector3(10f, BayWall, 1.2f), At(5f, BayWall * 0.5f, 1f), stone));
        root.AddChild(Box("GateWallEast", new Vector3(10f, BayWall, 1.2f), At(19f, BayWall * 0.5f, 1f), stone));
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
        var gate = new Area3D { Name = "Z3Gate", Position = At(12f, 6f, 1f), Monitoring = true, Monitorable = false };
        gate.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(12f, 12f, 3f) } });
        root.AddChild(gate);
        root.AddChild(ZoneBox("Z3Volume", new Vector3(12f, 8f, 3f), At(12f, 4f, 1.2f), new Color(0.2f, 0.75f, 0.35f, 0.28f)));
        root.AddChild(ZoneBox("Z3Line", new Vector3(12f, 0.06f, 0.18f), At(12f, 0.06f, 2.2f), new Color(0.25f, 0.9f, 0.4f, 0.95f)));
        Tag("Z3 GATE", At(12f, BayWall + 1.2f, 1f));
        Tag("DOOR 2x3", At(10.4f, 4.2f, 2.4f));
        var boundary = new SoftBoundary
        {
            Name = "BayBoundary",
            Size = new Vector3(BayWall, Constants.BoundaryCoverHeight, Constants.BoundaryPushBand + 2f),
            Position = At(12f, Constants.BoundaryCoverHeight * 0.5f, -1f),
            Rotation = new Vector3(0f, Mathf.Pi, 0f),
        };
        root.AddChild(boundary);
        root.AddChild(ZoneBox("BoundaryBand", new Vector3(8f, 0.08f, Constants.BoundaryPushBand), At(12f, 0.08f, 4f), new Color(0.9f, 0.35f, 0.15f, 0.55f)));
        Tag("PUSH 4 m", At(12f, 1.2f, 4f));

        root.AddChild(Box("Tower", new Vector3(2f, BayTower, 2f), At(70f, BayTower * 0.5f, 20f), stone));
        for (int h = 4; h <= (int)BayTower; h += 4)
        {
            root.AddChild(Box($"TowerMark{h}", new Vector3(2.6f, 0.45f, 2.6f), At(70f, h, 20f), mark));
            Tag($"{h} m", At(72.4f, h, 20f));
        }

        // Crane mock. Dimensions from gen_plaza.py lines 64-66. Z2 toggles the hook.
        root.AddChild(Box("CranePost", new Vector3(1.2f, 10f, 1.2f), At(80f, 5f, 30f), brass));
        var arm = Box("CraneArm", new Vector3(0.6f, 0.6f, 14f), At(80f, 10.2f, 24f), brass);
        arm.Rotation = new Vector3(Mathf.DegToRad(17f), 0f, 0f);
        root.AddChild(arm);
        var hook = Box("CraneHook", new Vector3(0.3f, 3.5f, 0.3f), At(80f, 8.2f, 18f), brass);
        hook.Name = "CraneHook";
        root.AddChild(hook);
        root.AddChild(Box("Perch", new Vector3(3f, 0.4f, 3f), At(80f, 12f, 18f), stone));
        Tag("Z2", At(82f, 12.5f, 30f));
        Tag("PERCH 12", At(80f, 13f, 18f));

        AddPad(root, "PadA", At(27f, 0.08f, 36f), padMat);
        AddPad(root, "PadB", At(42f, 0.08f, 36f), padMat);
        AddPad(root, "Pad80", At(82f, 0.08f, 36f), padMat);
        AddPad(root, "Pad100", At(102f, 0.08f, 36f), padMat);
        root.AddChild(ZoneBox("PadZone", new Vector3(6f, 2.5f, 6f), At(42f, 1.2f, 36f), new Color(0.2f, 0.55f, 0.95f, 0.22f)));
        Tag("PAD 25", At(27f, 1.4f, 36f));
        Tag("PAD 40", At(42f, 1.4f, 36f));
        Tag("PAD 80", At(82f, 1.4f, 36f));
        Tag("PAD 100", At(102f, 1.4f, 36f));

        for (int m = 0; m <= 100; m += 10)
        {
            root.AddChild(Box($"RunMark{m}", new Vector3(0.15f, 0.7f, 0.15f), At(2f + m, 0.35f, 40f), mark));
            Tag($"{m}", At(2f + m, 1.3f, 40f));
        }
        root.AddChild(Plate("ScaleBar", new Vector3(10f, 0.08f, 0.35f), At(8f, 0.08f, 46.5f),
            new StandardMaterial3D { AlbedoColor = new Color(0.08f, 0.08f, 0.1f) }));
        root.AddChild(Box("ScaleTick0", new Vector3(0.12f, 0.25f, 0.7f), At(3f, 0.16f, 46.5f), mark));
        root.AddChild(Box("ScaleTick4", new Vector3(0.12f, 0.25f, 0.7f), At(7f, 0.16f, 46.5f), mark));
        root.AddChild(Box("ScaleTick8", new Vector3(0.12f, 0.25f, 0.7f), At(11f, 0.16f, 46.5f), mark));
        Tag("10 m", At(8f, 0.9f, 46.5f));
        Tag("TEST YARD  104 x 48", At(52f, 2.2f, 24f));
        root.AddChild(ZoneBox("TierZone", new Vector3(22f, 0.05f, 8f), At(16f, 0.05f, 8f), new Color(0.95f, 0.85f, 0.2f, 0.35f)));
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
