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

    public void ToggleZ2()
    {
        Z2On = !Z2On;
        var hook = GetNodeOrNull<Node3D>("Config_bay/CraneHook");
        if (hook != null) hook.Visible = Z2On;
    }

    void BuildBay(Node3D root)
    {
        var stone = new StandardMaterial3D { AlbedoColor = new Color(0.55f, 0.56f, 0.58f), Roughness = 0.85f };
        var mark = new StandardMaterial3D { AlbedoColor = new Color(0.85f, 0.75f, 0.4f) };
        var brass = new StandardMaterial3D { AlbedoColor = new Color(0.72f, 0.58f, 0.28f), Metallic = 0.6f };
        float floor = FloorTop;
        Vector3 At(float x, float y, float z) => BayOrigin + new Vector3(x, floor + y, z);

        root.AddChild(Box("Tier4", new Vector3(4f, BayTier4, 4f), At(8f, BayTier4 * 0.5f, 8f), stone));
        root.AddChild(Box("Tier8", new Vector3(4f, BayTier8, 4f), At(16f, BayTier8 * 0.5f, 8f), stone));
        root.AddChild(Box("Tier12", new Vector3(4f, BayTier12, 4f), At(24f, BayTier12 * 0.5f, 8f), stone));
        root.AddChild(Box("WallRun6", new Vector3(0.6f, BayWallRun6, 16f), At(36f, BayWallRun6 * 0.5f, 14f), stone));
        root.AddChild(Box("WallRun8", new Vector3(0.6f, BayWallRun8, 16f), At(42f, BayWallRun8 * 0.5f, 14f), stone));
        root.AddChild(Box("Ledge4", new Vector3(4f, 0.4f, 3f), At(50f, BayLedge4, 10f), stone));
        root.AddChild(Box("Ledge8", new Vector3(4f, 0.4f, 3f), At(58f, BayLedge8, 10f), stone));

        // 24 m wall on the south edge with a 4 m gate. The soft boundary covers the gate.
        root.AddChild(Box("GateWallWest", new Vector3(10f, 8f, 0.6f), At(5f, 4f, 1f), stone));
        root.AddChild(Box("GateWallEast", new Vector3(10f, 8f, 0.6f), At(19f, 4f, 1f), stone));
        var gate = new Area3D { Name = "Z3Gate", Position = At(12f, 4f, 1f), Monitoring = true, Monitorable = false };
        gate.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(4f, 8f, 2f) } });
        root.AddChild(gate);
        Mark(root, "Z3 GATE", At(12f, 9f, 1f));
        var boundary = new SoftBoundary
        {
            Name = "BayBoundary",
            Size = new Vector3(BayWall, Constants.BoundaryCoverHeight, Constants.BoundaryPushBand + 2f),
            Position = At(12f, Constants.BoundaryCoverHeight * 0.5f, -1f),
            Rotation = new Vector3(0f, Mathf.Pi, 0f),
        };
        root.AddChild(boundary);

        root.AddChild(Box("Tower", new Vector3(2f, BayTower, 2f), At(70f, BayTower * 0.5f, 20f), stone));
        for (int h = 1; h <= (int)BayTower; h++)
        {
            root.AddChild(Box($"TowerMark{h}", new Vector3(2.3f, 0.06f, 0.15f), At(70f, h, 21.1f), mark));
            if (h % 4 == 0) Mark(root, $"{h} m", At(72f, h, 21f));
        }

        // Crane mock. Dimensions from gen_plaza.py lines 64-66. Z2 toggles the hook.
        root.AddChild(Box("CranePost", new Vector3(1.2f, 10f, 1.2f), At(80f, 5f, 30f), brass));
        var arm = Box("CraneArm", new Vector3(0.6f, 0.6f, 14f), At(80f, 10.2f, 24f), brass);
        arm.Rotation = new Vector3(Mathf.DegToRad(17f), 0f, 0f);
        root.AddChild(arm);
        var hook = Box("CraneHook", new Vector3(0.3f, 3.5f, 0.3f), At(80f, 8.2f, 18f), brass);
        hook.Name = "CraneHook";
        root.AddChild(hook);
        Mark(root, "Z2", At(82f, 11f, 30f));

        var padA = new Area3D { Name = "PadA", Position = At(90f, 1f, 20f), Monitoring = true };
        padA.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2f, 2f, 2f) } });
        var padB = new Area3D { Name = "PadB", Position = At(96f, 1f, 36f), Monitoring = true };
        padB.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2f, 2f, 2f) } });
        root.AddChild(padA);
        root.AddChild(padB);
        Mark(root, "PAD A", At(90f, 2f, 20f));
        Mark(root, "PAD B", At(96f, 2f, 36f));

        for (int m = 0; m <= 100; m += 10)
        {
            root.AddChild(Box($"RunMark{m}", new Vector3(0.3f, 1.2f, 0.3f), At(2f + m, 0.6f, 40f), mark));
            Mark(root, $"{m}", At(2f + m, 2f, 40f));
        }
        Mark(root, "TEST YARD", At(40f, 3f, 24f));
    }
}
