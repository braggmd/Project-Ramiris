using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Debugging;

/// <summary>
/// Debug Room / Muster Yard (v6.2.1, Oriid greenlit Nov 4 ~10:54 PM). Phase-1 core: script-generated 40 x 40 m room on a
/// 1 m grid with hub pad (0,8), duel ring (0,-8), dirt patches, teacher dummy and checkpoints. Framer Muster Yard v2.1
/// districts grow around those anchors (+x east, +z north → Position(x,0,z)) via <see cref="MusterYard"/>. Reachable from
/// F2 > "Debug Room" still opens this 40 m yard. Title and pause TEST GROUNDS open the enclosed room on main.tscn.
/// </summary>
public partial class DebugRoom : Node3D
{
    public const string ScenePath = "res://debug/DebugRoom.tscn";
    public static readonly Vector3 HubPos = new(0f, 0f, 8f), DuelPos = new(0f, 0f, -8f);
    public bool Built { get; private set; }

    public override void _EnterTree() { if (!Built) Build(); }

    static StandardMaterial3D Mat(Color c, float rough = 0.9f) => new() { AlbedoColor = c, Roughness = rough };

    void Build()
    {
        Built = true;
        float S = Constants.DebugRoomSize;
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.16f, 0.18f, 0.22f), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.55f, 0.55f, 0.6f), AmbientLightEnergy = 0.8f } });
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-55, 35, 0), LightEnergy = 1.1f, ShadowEnabled = true });
        var level = new Node3D { Name = "Level" }; AddChild(level);
        var grid = EngineCalls.Load<Texture2D>("res://textures/grid_1m.png");
        var floorMat = new StandardMaterial3D { AlbedoTexture = grid, Uv1Scale = new Vector3(S, S, 1f) * 1f, AlbedoColor = new Color(0.62f, 0.64f, 0.68f), Roughness = 0.95f, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic };
        level.AddChild(new CsgBox3D { Name = "Floor", Size = new Vector3(S, 1f, S), Position = new Vector3(0, -0.5f, 0), UseCollision = true, Material = floorMat });
        var wallMat = Mat(new Color(0.32f, 0.34f, 0.4f));
        for (int i = 0; i < 4; i++)
        {
            bool x = i < 2; float sgn = i % 2 == 0 ? 1f : -1f;
            level.AddChild(new CsgBox3D { Name = $"Wall{i}", Size = x ? new Vector3(0.5f, 3f, S) : new Vector3(S, 3f, 0.5f), Position = x ? new Vector3(sgn * S / 2f, 1.5f, 0) : new Vector3(0, 1.5f, sgn * S / 2f), UseCollision = true, Material = wallMat });
        }
        // hub pad
        level.AddChild(new MeshInstance3D { Name = "HubPad", Mesh = new CylinderMesh { TopRadius = 3f, BottomRadius = 3f, Height = 0.04f }, Position = HubPos + new Vector3(0, 0.02f, 0), MaterialOverride = Mat(new Color(0.78f, 0.62f, 0.3f)) });
        Label(level, "HUB  (spawn / reset)", HubPos + new Vector3(0, 2.6f, -2.5f), 64);
        level.AddChild(new CsgCylinder3D { Name = "ResetPillar", Radius = 0.35f, Height = 2f, Position = HubPos + new Vector3(3.6f, 1f, 0f), UseCollision = true, Material = Mat(new Color(0.85f, 0.25f, 0.25f)) });
        // duel ring: a torus line + 2 m distance ticks
        float r = Constants.DuelRingRadius;
        level.AddChild(new MeshInstance3D { Name = "DuelRing", Mesh = new TorusMesh { InnerRadius = r - 0.12f, OuterRadius = r }, Position = DuelPos + new Vector3(0, 0.03f, 0), MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.9f, 0.3f, 0.25f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded } });
        for (int m = 2; m <= 10; m += 2)
        {
            level.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.6f, 0.02f, 0.08f) }, Position = DuelPos + new Vector3(0, 0.03f, m), MaterialOverride = Mat(Colors.White) });
            Label(level, $"{m} m", DuelPos + new Vector3(0.8f, 0.3f, m), 36);
        }
        Label(level, "DUEL RING", DuelPos + new Vector3(0, 2.6f, -r), 64);
        // dirt patches (Aqua -> mud) and a teacher dummy
        var dirt = new Node3D { Name = "DirtPatches" }; AddChild(dirt);
        dirt.AddChild(new DirtPatch { Name = "DirtA", Position = new Vector3(-10f, 0f, 2f) });
        dirt.AddChild(new DirtPatch { Name = "DirtB", Position = new Vector3(10f, 0f, 2f) });
        var dummies = new Node3D { Name = "Dummies" }; AddChild(dummies);
        var dummyScene = EngineCalls.Load<PackedScene>("res://scenes/dummy.tscn");
        var t = dummyScene.Instantiate<TrainingDummy>(); t.Name = "Teacher"; t.IsTeacher = true; t.Position = new Vector3(14f, 0f, -12f); dummies.AddChild(t);
        Label(level, "TEACHER (debug placeholder, x1.5 XP)", t.Position + new Vector3(0, 2.6f, 0), 32);
        var dd = dummyScene.Instantiate<TrainingDummy>(); dd.Name = "DuelDummy"; dd.Position = DuelPos + new Vector3(0, 0, -2f); dummies.AddChild(dd);
        // checkpoints / teleport pads
        var cps = new Node3D { Name = "Checkpoints" }; AddChild(cps);
        cps.AddChild(new Marker3D { Name = "Checkpoint_DbgHub", Position = HubPos + new Vector3(0, 0.05f, 0) });
        cps.AddChild(new Marker3D { Name = "Checkpoint_DbgDuel", Position = DuelPos + new Vector3(0, 0.05f, 4f) });
        // v6.2.1 Muster Yard districts (Framer v2.1 on these anchors; Researcher systems)
        MusterYard.Build(this, level);
        // district teleport pads (Researcher)
        cps.AddChild(new Marker3D { Name = "Checkpoint_DbgParkour", Position = new Vector3(-30f, 0.05f, 30f) });
        cps.AddChild(new Marker3D { Name = "Checkpoint_DbgFight", Position = new Vector3(32f, 0.05f, 0f) });
        cps.AddChild(new Marker3D { Name = "Checkpoint_DbgPowers", Position = new Vector3(2f, 0.05f, -36f) });
        cps.AddChild(new Marker3D { Name = "Checkpoint_DbgStealth", Position = new Vector3(-40f, 0.05f, 12f) });
        cps.AddChild(new Marker3D { Name = "Checkpoint_DbgAnnex", Position = new Vector3(31f, 0.05f, -36f) });
        if (System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--menu-boot") >= 0)
            Callable.From(() => Remiris.Core.MenuBootReport.Write(GetTree(), ScenePath, false, false, HubPos)).CallDeferred();
    }

    static void Label(Node parent, string text, Vector3 at, int size) =>
        parent.AddChild(new Label3D { Text = text, FontSize = size, OutlineSize = 10, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Position = at, Modulate = new Color(1f, 0.95f, 0.8f) });
}
