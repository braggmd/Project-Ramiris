using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Debugging;

/// <summary>
/// Playable test room on main.tscn. One 300 m cube, one configuration inside the spawn envelope, and the
/// player plus the area panel outside that envelope. The automated suite sets <see cref="KeepLegacy"/> so the
/// original yard fixtures stay where those tests measured them.
/// </summary>
public partial class TestRoom : Node3D
{
    public const float Inner = 300f; // PROTOTYPE m. Internal width, depth, and height. Fits a 100 m teleport plus a run-up.
    public const float Half = Inner * 0.5f;
    public static bool KeepLegacy { get; set; }

    /// <summary>Ring center. The ring top is y = 0, so a body standing there is at the world origin.</summary>
    public static readonly Vector3 FloorCenter = Vector3.Zero;
    public const float CenterRingRadius = 3.5f; // PROTOTYPE m.
    public const float CenterRingHeight = 0.2f; // PROTOTYPE m. Raised above the surrounding floor. The top is y = 0.
    /// <summary>Surrounding walkable surface. The ring top is this far above it, at y = 0.</summary>
    public static float FloorTop => -CenterRingHeight;
    public const float PracticeIdleSeconds = 60f; // PROTOTYPE s. After a hit or heal, left alone.
    /// <summary>Player spawn on the center ring. Feet start just above the top so they settle to (0, 0, 0), facing +Z.</summary>
    public static readonly Vector3 SetupPad = new(0f, 0.05f, 0f);
    public const float SpawnYaw = Mathf.Pi;
    /// <summary>Neutral-grey test-world marker, left of center. Not the player spawn. Not hazard magenta.</summary>
    public static readonly Vector3 TestWorldPad = new(-14f, 0f, -8f);
    public static readonly Vector3 KioskAt = new(-14f, 0f, -12f);
    /// <summary>A point ahead of the player spawn. Ahead is +Z, which yaw PI looks along. Y is height above the surrounding floor.</summary>
    public static Vector3 Course(float x, float y, float ahead) => new(SetupPad.X + x, FloorTop + y, SetupPad.Z + ahead);

    public string CurrentId { get; private set; } = "empty";
    public string ElementId { get; private set; } = "Pyre";
    public bool LastSwitchOk { get; private set; } = true;
    public int SpawnedBodies { get; private set; }
    public TestRoomPanel Panel { get; private set; }
    public static TestRoom Live { get; private set; }
    /// <summary>Menus overhaul 12/11 (Oriid: "debug / God mode ON by default in the test world"). Set by TEST GROUNDS on the
    /// title and pause menus; the suite's own test-room loads leave it off.</summary>
    public static bool GodOnArrive;
    CanvasLayer _hintLayer;
    Label _hint;
    public string HintText => _hint?.Text ?? "";
    /// <summary>Screenshot runs set this before the title button changes scene. The fresh room writes that PNG and stops.</summary>
    public static string CaptureShot;

    Node3D _config;
    PlayerController _player;
    bool _legacyParked;

    public override void _Ready()
    {
        Live = this;
        _player = GetParent()?.GetNodeOrNull<PlayerController>("Player");
        Panel = new TestRoomPanel(this) { Name = "AreaPanel" };
        AddChild(Panel);
        if (!KeepLegacy) EnsureShell();
    }

    public void EnsureShell()
    {
        if (GetNodeOrNull("Shell") != null) return;
        BuildShell(floor: true);
        BuildZones(GetNode<Node3D>("Shell"));
        BuildKiosk();
        ParkLegacy();
        PlacePlayer(SetupPad, SpawnYaw);
        StanceMode.ArmCombat();
        // Playtest 12/10 (Oriid): the test world is for testing, so God mode and unlimited powers start on. F2 turns them off.
        if (DisplayServer.GetName() != "headless") { DebugSettings.GodMode = true; DebugSettings.UnlimitedPowers = true; Remiris.Systems.Casts.AllKnown = true; }   // 12/29: every cast shape open to build with here
        Remiris.AI.YardActor.PlaceRoster(this, _player);
        if (GetNodeOrNull("ThermalBar") == null)
            ThermalBar.Spawn(this, new Vector3(PowersBar.X, FloorTop + 0.4f, PowersBar.Z));   // 12/11 layout: POWERS & ELEMENTS
        if (GetNodeOrNull("DayOneDoor") == null)
            DayOneDoor.Spawn(this, new Vector3(StoryDoor.X, FloorTop, StoryDoor.Z));   // 12/11 layout: WORLD & STORY (was inside the parkour)
        if (!string.IsNullOrEmpty(CaptureShot))
            Callable.From(CaptureArrival).CallDeferred();
        BuildHint();
        if (GodOnArrive) { GodOnArrive = false; Callable.From(() => { if (_player?.DebugUi != null && !DebugSettings.GodmodePreset) _player.DebugUi.ToggleGodmode(); }).CallDeferred(); }
        if (System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--menu-boot") >= 0)
            Callable.From(() => Remiris.Core.MenuBootReport.Write(GetTree(), GetTree().CurrentScene?.SceneFilePath ?? "", GetNodeOrNull("Shell/RoomCeiling") != null, Panel != null, _player != null ? _player.GlobalPosition : Vector3.Zero)).CallDeferred();
    }

    /// <summary>12/11: a line at the top says how to open the test room menu and the debug menu, in the device in use (a pad
    /// that is plugged in counts before anything is pressed). It steps back while a menu is open.</summary>
    void BuildHint()
    {
        if (_hintLayer != null) return;
        InputDevice.PreferConnectedPad();
        _hintLayer = new CanvasLayer { Name = "TestWorldHint", Layer = 20 };
        AddChild(_hintLayer);
        _hint = Remiris.UI.UiKit.Text("", 20, Remiris.UI.UiKit.Ink, false, HorizontalAlignment.Center);
        _hint.MouseFilter = Control.MouseFilterEnum.Ignore;
        _hint.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _hint.GrowHorizontal = Control.GrowDirection.Both; _hint.OffsetTop = 14f;
        _hint.AddThemeConstantOverride("outline_size", 6); _hint.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.85f));
        Remiris.UI.Keys.Bind(_hint, () => Remiris.UI.Keys.Pad
            ? $"{Remiris.UI.Keys.Chip(InputActions.Manager)}  test room menu      {Remiris.UI.Keys.Chip(InputActions.PolarityRadial)} + {Remiris.UI.Keys.Chip(InputActions.Stealth)} + {Remiris.UI.Keys.Chip(InputActions.Sprint)}  debug menu      Start  pause"
            : $"{Remiris.UI.Keys.Chip(InputActions.Manager)}  test room menu      F2  debug menu      F1  God mode      Esc  pause");
        _hintLayer.AddChild(_hint);
        GetTree().ProcessFrame += FadeHint;
        TreeExiting += () => GetTree().ProcessFrame -= FadeHint;
    }

    /// <summary>Runs on the tree's frame signal, so it also fades out under a paused menu.</summary>
    void FadeHint()
    {
        if (_hint == null || !IsInstanceValid(_hint) || !IsInsideTree()) return;
        bool menu = TestRoomPanel.IsOpen || GetTree().Paused || Remiris.UI.UiKit.AnyMenuOpen || (_player != null && (_player.MenuOpen || _player.DebugMenuOpen || _player.SettingsOpen));
        var m = _hint.Modulate; m.A = Mathf.MoveToward(m.A, menu ? 0f : 0.9f, 4f * (float)GetProcessDeltaTime()); _hint.Modulate = m;
    }

    async void CaptureArrival()
    {
        var name = CaptureShot;
        CaptureShot = null;
        if (string.IsNullOrEmpty(name)) return;
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        if (GetWindow() != null) GetWindow().Size = new Vector2I(1280, 720);
        for (int i = 0; i < 8; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (_player != null) _player.HelpVisible = false;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _player?.Cam?.Camera?.MakeCurrent();
        RenderingServer.ForceDraw();
        var img = GetViewport().GetTexture().GetImage();
        string shots = ShotDirectory();
        DirAccess.MakeDirRecursiveAbsolute(shots);
        img.SavePng(shots + "/" + name);
        GD.Print($"[v72-shot] arrived id={CurrentId} pos={_player?.GlobalPosition} near={(_player != null && NearKiosk(_player.GlobalPosition))} ceiling={GetNodeOrNull("Shell/RoomCeiling") != null}");
        if (_player != null && NearKiosk(_player.GlobalPosition))
        {
            Input.ActionRelease(InputActions.Use);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            Input.ActionPress(InputActions.Use);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            GD.Print($"[v72-shot] use edge open={TestRoomPanel.IsOpen} held={Input.IsActionPressed(InputActions.Use)} pos={_player.GlobalPosition}");
            for (int i = 0; i < 4; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            Input.ActionRelease(InputActions.Use);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            RenderingServer.ForceDraw();
            var panel = GetViewport().GetTexture().GetImage();
            panel.SavePng(ShotDirectory() + "/v72_main_playercam_menu_room_panel.png");
            GD.Print($"[v72-shot] kiosk panel={TestRoomPanel.IsOpen}");
        }
        GetTree().Quit();
    }

    /// <summary>Cloud artifact captures are opt-in. The default folder is user://screenshots.</summary>
    public static bool WriteArtifactShots;
    public static string ShotDirectory()
    {
        bool artifacts = WriteArtifactShots || OS.GetEnvironment("REMIRIS_ARTIFACTS") == "1";
        return artifacts ? "/opt/cursor/artifacts" : ProjectSettings.GlobalizePath("user://screenshots");
    }

    public override void _ExitTree() { if (Live == this) { Live = null; Remiris.Systems.Casts.AllKnown = false; } }

    public override void _PhysicsProcess(double _)
    {
        if (Live == null || !IsInstanceValid(Live)) Live = this;
        if (_player == null || !IsInstanceValid(_player) || GetNodeOrNull("Shell") == null) return;
        var p = _player.GlobalPosition;
        if (Mathf.Abs(p.Z) > 1000f && Remiris.Story.Campaign.Instance is { Finished: false } story && IsInstanceValid(story)) return;   // 12/31: a story fight in its own far place; an open test room used to pull the player out of it for good
        bool outside = Mathf.Abs(p.X) > Half - 1f || Mathf.Abs(p.Z) > Half - 1f || p.Y > Inner - 1f;
        bool fell = _legacyParked && p.Y < -1f;
        if (outside || fell) PlacePlayer(SetupPad, SpawnYaw);
    }

    public bool Select(string id, string element = null)
    {
        if (element != null) ElementId = element;
        if (id is "density" or "narrative" or "hot" or "cold" or "wet" or "wind")
        {
            LastSwitchOk = false;
            return false;
        }
        try
        {
            ParkLegacy();
            QuietPlayer();
            PlacePlayer(SetupPad, SpawnYaw);
            Wipe();
            if (id != "empty")
            {
                _config = new Node3D { Name = "Config_" + id };
                AddChild(_config);
                BuildConfig(id, _config);
            }
            CurrentId = id;
            LastSwitchOk = true;
            SessionLog.Room(id);
            return true;
        }
        catch (Exception e)
        {
            GD.PushWarning($"[TestRoom] {id} failed: {e.Message}");
            Wipe();
            CurrentId = "empty";
            PlacePlayer(SetupPad, SpawnYaw);
            LastSwitchOk = false;
            return false;
        }
    }

    public bool ResetArea() => CurrentId == "empty" ? Select("empty") : Select(CurrentId, ElementId);

    public bool ClearRoom() => Select("empty");

    /// <summary>Empty the module and stand the roster back up. The player stays where they are.</summary>
    public bool ResetWorld()
    {
        bool cleared = ClearRoom();
        ResetBots();
        return cleared;
    }

    /// <summary>Stand every yard fighter and training dummy back up, including the ones that read down.</summary>
    public int ResetBots()
    {
        int n = 0;
        if (YardActor.Live.Count == 0 && _player != null) YardActor.PlaceRoster(this, _player);
        foreach (var a in YardActor.Live.ToArray())
            if (GodotObject.IsInstanceValid(a)) { a.Restore(); n++; }
        foreach (var d in FindDummies(GetTree().Root))
            if (GodotObject.IsInstanceValid(d)) { d.RestoreNow(); n++; }
        return n;
    }

    /// <summary>Full vitals, no charge, standing on the center ring, facing +Z.</summary>
    public void ResetPlayer()
    {
        if (_player == null) return;
        if (_player.Health.IsDead) _player.Health.Revive();
        _player.DebugRefill();
        _player.Caster?.CancelCharge();
        _player.EndPowerDual();
        ClearLiveCasts();
        StatusHost.FindOn(_player)?.ClearAll();
        PlacePlayer(SetupPad, SpawnYaw);
        _player.Post("Player reset");
    }

    public void OpenPanel() => Panel?.Open();
    public void QuietInputs() => _player?.ReleaseLatchedInputs();

    void BuildShell(bool floor)
    {
        var shell = new Node3D { Name = "Shell" };
        AddChild(shell);
        var wallMat = new StandardMaterial3D { AlbedoColor = new Color(0.30f, 0.32f, 0.38f), Roughness = 0.95f };
        var ceilMat = new StandardMaterial3D { AlbedoColor = new Color(0.22f, 0.24f, 0.30f), Roughness = 1f };
        if (floor)
        {
            var grid = EngineCalls.Load<Texture2D>("res://textures/grid_1m.png");
            var floorMat = new StandardMaterial3D
            {
                AlbedoTexture = grid,
                AlbedoColor = new Color(0.55f, 0.58f, 0.62f),
                Roughness = 0.95f,
                Uv1Scale = new Vector3(Inner, Inner, 1f),
                TextureFilter = BaseMaterial3D.TextureFilterEnum.Linear,
            };
            shell.AddChild(Box("RoomFloor", new Vector3(Inner + 2f, 1f, Inner + 2f), new Vector3(0f, FloorTop - 0.5f, 0f), floorMat));
        }
        float top = Inner;
        shell.AddChild(Box("RoomCeiling", new Vector3(Inner + 2f, 1f, Inner + 2f), new Vector3(0f, top + 0.5f, 0f), ceilMat));
        shell.AddChild(Box("RoomWallEast", new Vector3(1f, Inner, Inner + 2f), new Vector3(Half + 0.5f, top * 0.5f, 0f), wallMat));
        shell.AddChild(Box("RoomWallWest", new Vector3(1f, Inner, Inner + 2f), new Vector3(-Half - 0.5f, top * 0.5f, 0f), wallMat));
        shell.AddChild(Box("RoomWallNorth", new Vector3(Inner + 2f, Inner, 1f), new Vector3(0f, top * 0.5f, Half + 0.5f), wallMat));
        shell.AddChild(Box("RoomWallSouth", new Vector3(Inner + 2f, Inner, 1f), new Vector3(0f, top * 0.5f, -Half - 0.5f), wallMat));
        Mark(shell, "TEST ROOM  300 m", Course(0f, 2.2f, 12f));
        Mark(shell, "25 m", Course(0f, 0.4f, 25f));
        Mark(shell, "50 m", Course(0f, 0.4f, 50f));
        Mark(shell, "100 m", Course(0f, 0.4f, 100f));
        BuildChemistry(shell);
    }

    void BuildChemistry(Node3D shell)
    {
        var at = new Vector3(PowersWater.X, FloorTop + 0.02f, PowersWater.Z);   // 12/11 layout: POWERS & ELEMENTS (was off on its own at 40, -30)
        var waterMat = new StandardMaterial3D { AlbedoColor = new Color(0.25f, 0.45f, 0.62f), Roughness = 0.15f, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
        var water = new WaterPatch { Name = "ChemistryWater", Radius = 3f };
        shell.AddChild(water);
        water.GlobalPosition = at;
        water.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 3f, BottomRadius = 3f, Height = 0.05f }, MaterialOverride = waterMat });
        var lampRoot = new Node3D { Name = "ChemistryLamp" };
        shell.AddChild(lampRoot);
        var head = new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.22f, Height = 0.44f } };
        var light = new OmniLight3D();
        lampRoot.AddChild(head);
        lampRoot.AddChild(light);
        head.GlobalPosition = at + new Vector3(6f, 3f, 0f);
        light.GlobalPosition = head.GlobalPosition;
        var lamp = new BreakableLamp { Name = "Breakable", LampName = "Chemistry", Head = head, Light = light };
        head.AddChild(lamp);
        lamp.Setup(LampKind.Gas);
    }

    void BuildZones(Node3D shell)
    {
        var ringMat = new StandardMaterial3D { AlbedoColor = new Color(0.88f, 0.72f, 0.22f), Roughness = 0.55f };
        shell.AddChild(Cylinder("CenterRing", CenterRingRadius, CenterRingHeight, new Vector3(0f, FloorTop + CenterRingHeight * 0.5f, 0f), ringMat));
        Mark(shell, "CENTER  0.2 m", new Vector3(4.4f, 0.55f, 0f));

        var pink = new StandardMaterial3D { AlbedoColor = new Color("6A6A6A"), Roughness = 1f, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        shell.AddChild(Box("TestWorldPad", new Vector3(10f, 0.06f, 12f), new Vector3(TestWorldPad.X, FloorTop + 0.03f, TestWorldPad.Z), pink));
        Mark(shell, "TEST WORLD", TestWorldPad + new Vector3(0f, 2.2f, 0f));

        var green = new StandardMaterial3D { AlbedoColor = new Color(0.28f, 0.62f, 0.34f), Roughness = 0.85f };
        var dummyPad = new Vector3(-34f, FloorTop + 0.03f, 4f);
        shell.AddChild(Box("DummyPad", new Vector3(16f, 0.06f, 22f), dummyPad, green));
        Mark(shell, "DUMMIES", dummyPad + new Vector3(0f, 2.6f, 0f));
        float feet = FloorTop + 0.06f;
        PracticeDummy(shell, "PracticeSingle", new Vector3(-30f, feet, -2f), false, "");
        PracticeDummy(shell, "PracticeAlly", new Vector3(-30f, feet, 4f), true, "", 40f);
        PracticeDummy(shell, "PracticeQuiet", new Vector3(-30f, feet, 10f), false, "");
        PracticeDummy(shell, "FoeA", new Vector3(-38f, feet, -2f), false, "foes");
        PracticeDummy(shell, "FoeB", new Vector3(-38f, feet, 1.2f), false, "foes");
        PracticeDummy(shell, "FoeC", new Vector3(-38f, feet, 4.4f), false, "foes");
        PracticeDummy(shell, "AllyA", new Vector3(-38f, feet, 9f), true, "allies", 50f);
        PracticeDummy(shell, "AllyB", new Vector3(-38f, feet, 12.2f), true, "allies", 50f);

        BuildParkour(shell);
        BuildMetal(shell);
        BuildDistricts(shell);   // 12/11 layout: stations grouped by theme, each with its floor colour, floor label and a path from the centre
    }

    void BuildMetal(Node3D shell)
    {
        var mat = new StandardMaterial3D { AlbedoColor = new Color(0.72f, 0.75f, 0.8f), Metallic = 0.88f, Roughness = 0.32f };
        shell.AddChild(MetalProp("MetalCrate", new Vector3(MetalAt.X, FloorTop + 0.45f, MetalAt.Z), new Vector3(0.8f, 0.8f, 0.8f), mat));
        shell.AddChild(MetalProp("MetalBar", new Vector3(MetalAt.X + 2.4f, FloorTop + 0.18f, MetalAt.Z + 0.2f), new Vector3(1.5f, 0.22f, 0.22f), mat));
        shell.AddChild(MetalProp("MetalScrap", new Vector3(MetalAt.X - 1.8f, FloorTop + 0.16f, MetalAt.Z + 2.2f), new Vector3(0.5f, 0.18f, 0.7f), mat));
        var dummy = EngineCalls.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        dummy.Name = "ArmoredDummy";
        dummy.Position = new Vector3(MetalAt.X, FloorTop + 0.06f, MetalAt.Z - 6f);
        shell.AddChild(dummy);
        var plate = new MeshInstance3D
        {
            Name = "Plate",
            Mesh = new BoxMesh { Size = new Vector3(0.72f, 0.85f, 0.28f) },
            Position = new Vector3(0f, 1.15f, 0.22f),
            MaterialOverride = mat,
        };
        var blade = new MeshInstance3D
        {
            Name = "Blade",
            Mesh = new BoxMesh { Size = new Vector3(0.08f, 0.75f, 0.08f) },
            Position = new Vector3(0.55f, 1.05f, 0.1f),
            MaterialOverride = mat,
        };
        dummy.AddChild(plate);
        dummy.AddChild(blade);
        Magnetic.Mark(plate, armor: true);
        Magnetic.Mark(blade, weapon: true);
        dummy.AttachGear(armor: true);
        dummy.AttachGear(armor: false);
        Mark(shell, "METAL", new Vector3(MetalAt.X, 2.5f, MetalAt.Z));
    }

    static RigidBody3D MetalProp(string name, Vector3 at, Vector3 size, Material mat)
    {
        var body = new RigidBody3D { Name = name, Position = at, Mass = 6f, CanSleep = false };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = mat });
        body.AddChild(new StatusHost { Material = MaterialKind.Metal });
        Magnetic.Mark(body);
        return body;
    }

    static void PracticeDummy(Node parent, string name, Vector3 at, bool ally, string group, float startHealth = 0f)
    {
        var dummy = EngineCalls.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        dummy.Name = name;
        dummy.Position = at;
        dummy.IsAlly = ally;
        dummy.PracticeMode = true;
        dummy.PracticeGroup = group;
        dummy.RespawnDelay = 0.6f;
        if (startHealth > 0f) dummy.StartHealth = startHealth;
        parent.AddChild(dummy);
    }

    /// <summary>Greybox along the +X side: a step, a gap, a low mantle, a wall-run with a kick wall, a high mantle, and a crouch roof.</summary>
    void BuildParkour(Node3D shell)
    {
        var ribbon = new StandardMaterial3D { AlbedoColor = new Color(0.45f, 0.62f, 0.82f), Roughness = 0.9f };
        var block = new StandardMaterial3D { AlbedoColor = new Color(0.32f, 0.42f, 0.55f), Roughness = 0.85f };
        for (int i = 0; i < 8; i++)
        {
            float z = -18f + i * 8f;
            float x = 28f + 6f * Mathf.Sin(i * 0.55f);
            shell.AddChild(Box($"ParkourRibbon{i}", new Vector3(7f, 0.08f, 7f), new Vector3(x, FloorTop + 0.04f, z), ribbon));
        }
        shell.AddChild(Box("ParkourStep", new Vector3(4f, 0.8f, 3f), new Vector3(24f, FloorTop + 0.4f, -18f), block));
        shell.AddChild(Box("ParkourGapLand", new Vector3(4f, 0.8f, 3f), new Vector3(27f, FloorTop + 0.4f, -11f), block));
        shell.AddChild(Box("ParkourMantleLow", new Vector3(4f, 1.5f, 1.4f), new Vector3(30f, FloorTop + 0.75f, -3f), block));
        var run = Box("ParkourWallRun", new Vector3(0.5f, 5f, 14f), new Vector3(36f, FloorTop + 2.5f, 8f), block);
        run.AddToGroup(Remiris.Movement.WallRunSurface.City);
        run.AddToGroup(Remiris.Movement.WallRunSurface.Mark);
        shell.AddChild(run);
        shell.AddChild(Box("ParkourKickWall", new Vector3(0.5f, 5f, 10f), new Vector3(38.6f, FloorTop + 2.5f, 8f), block));
        shell.AddChild(Box("ParkourMantleHigh", new Vector3(4f, 3f, 1.4f), new Vector3(32f, FloorTop + 1.5f, 20f), block));
        float lip = (Constants.CapsuleHeight + Constants.CrouchHeight) * 0.5f;
        shell.AddChild(Box("ParkourCrouch", new Vector3(6f, 0.5f, 6f), new Vector3(28f, FloorTop + lip + 0.25f, 30f), block));
        Mark(shell, "PARKOUR", new Vector3(32f, 4.2f, 8f));
    }

    void BuildKiosk()
    {
        // The physical kiosk is retired. Select / F10 opens the manager anywhere in this room.
    }

    public bool NearKiosk(Vector3 feet) => false;

    void BuildConfig(string id, Node3D root)
    {
        switch (id)
        {
            case "movement": BuildMovement(root); break;
            case "combat": BuildCombat(root); break;
            case "elements": BuildElements(root); break;
            case "teleport": BuildTeleport(root); break;
            case "bay": BuildBay(root); break;
            default: throw new InvalidOperationException(id);
        }
    }

    void BuildMovement(Node3D root)
    {
        var mat = new StandardMaterial3D { AlbedoColor = new Color(0.45f, 0.5f, 0.55f), Roughness = 0.9f };
        float stand = Constants.CapsuleHeight;
        float crouch = Constants.CrouchHeight;
        float lip = (stand + crouch) * 0.5f;
        root.AddChild(Box("Step0", new Vector3(2f, 0.3f, 1.2f), Course(-6f, 0.15f, 8f), mat));
        root.AddChild(Box("Step1", new Vector3(2f, 0.6f, 1.2f), Course(-6f, 0.3f, 10f), mat));
        root.AddChild(Box("Step2", new Vector3(2f, 0.9f, 1.2f), Course(-6f, 0.45f, 12f), mat));
        root.AddChild(Box("LowCeiling", new Vector3(4f, 0.6f, 4f), Course(0f, lip + 0.3f, 16f), mat));
        root.AddChild(Box("FlashWall", new Vector3(4f, 2.4f, 0.4f), Course(6f, 1.2f, 10f), mat));
        Mark(root, "STAIRS", Course(-6f, 2f, 8f));
        Mark(root, "CROUCH", Course(0f, 2.4f, 16f));
        Mark(root, "5 m WALL", Course(6f, 2.6f, 10f));
        CountBodies(root);
    }

    void BuildCombat(Node3D root)
    {
        var dummy = EngineCalls.Load<PackedScene>("res://scenes/dummy.tscn");
        var a = dummy.Instantiate<TrainingDummy>();
        a.Name = "CombatDummy";
        a.Position = Course(-2.5f, 0f, 12f);
        root.AddChild(a);
        var ally = dummy.Instantiate<TrainingDummy>();
        ally.Name = "CombatAlly";
        ally.IsAlly = true;
        ally.Position = Course(2.5f, 0f, 12f);
        root.AddChild(ally);
        var crate = EngineCalls.Load<PackedScene>("res://scenes/crate_light.tscn").Instantiate<Node3D>();
        crate.Name = "CombatCrate";
        crate.Position = Course(0f, 0.4f, 16f);
        root.AddChild(crate);
        Mark(root, "COMBAT", Course(0f, 2.6f, 12f));
        CountBodies(root);
    }

    void BuildElements(Node3D root)
    {
        var power = Polarity.Thermal;
        foreach (var p in Elements.WheelOrder)
            if (Elements.Name(p) == ElementId) power = p;
        var mat = new StandardMaterial3D { AlbedoColor = PolarityVisuals.Color(power), Roughness = 0.7f };
        root.AddChild(Box("ElementPad", new Vector3(6f, 0.08f, 6f), Course(0f, 0.04f, 14f), mat));
        var dummy = EngineCalls.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        dummy.Name = "ElementDummy";
        dummy.Position = Course(0f, 0f, 18f);
        root.AddChild(dummy);
        if (power == Polarity.Thermal)
        {
            var timber = EngineCalls.Load<PackedScene>("res://scenes/crate_light.tscn").Instantiate<Node3D>();
            timber.Name = "ElementTimber";
            timber.Position = Course(-2f, 0.4f, 14f);
            root.AddChild(timber);
        }
        else if (power == Polarity.Aqua)
        {
            var wet = EngineCalls.Load<PackedScene>("res://scenes/crate_wet.tscn").Instantiate<Node3D>();
            wet.Name = "ElementWet";
            wet.Position = Course(-2f, 0.4f, 14f);
            root.AddChild(wet);
        }
        Mark(root, ElementId.ToUpperInvariant(), Course(0f, 2.6f, 14f));
        CountBodies(root);
    }

    static Vector3 Stake(float meters, float y) => Course(0f, y, meters);

    void BuildTeleport(Node3D root)
    {
        var mat = new StandardMaterial3D { AlbedoColor = new Color(0.75f, 0.78f, 0.82f), Roughness = 0.8f };
        root.AddChild(Box("Range25", new Vector3(0.3f, 1.6f, 0.3f), Stake(25f, 0.8f), mat));
        root.AddChild(Box("Range50", new Vector3(0.3f, 1.6f, 0.3f), Stake(50f, 0.8f), mat));
        root.AddChild(Box("Range100", new Vector3(0.4f, 2.4f, 0.4f), Stake(100f, 1.2f), mat));
        root.AddChild(Box("AirPanel", new Vector3(1.6f, 1.6f, 0.3f), Course(4f, 4.2f, 14f), mat));
        float lip = (Constants.CapsuleHeight + Constants.CrouchHeight) * 0.5f;
        root.AddChild(Box("LowRoof", new Vector3(4f, 0.4f, 6f), Course(-4f, lip + 0.2f, 20f), mat));
        Mark(root, "25 m", Stake(25f, 2.4f));
        Mark(root, "50 m", Stake(50f, 2.4f));
        Mark(root, "100 m", Stake(100f, 3.2f));
        Mark(root, "AIR", Course(4f, 5.4f, 14f));
        Mark(root, "LOW ROOF", Course(-4f, 3f, 20f));
        CountBodies(root);
    }

    void ParkLegacy()
    {
        if (_legacyParked) return;
        _legacyParked = true;
        var main = GetParent();
        if (main == null) return;
        foreach (var name in new[] { "Level", "Dummies", "Props", "TemperatureBox", "DirtPatches" })
        {
            var n = main.GetNodeOrNull<Node>(name);
            if (n == null) continue;
            n.ProcessMode = ProcessModeEnum.Disabled;
            ParkNode(n);
        }
    }

    static IEnumerable<TrainingDummy> FindDummies(Node n)
    {
        if (n is TrainingDummy d) yield return d;
        foreach (var c in n.GetChildren())
            foreach (var found in FindDummies(c)) yield return found;
    }

    static void ParkNode(Node n)
    {
        if (n is Node3D d) d.Visible = false;
        if (n is CsgShape3D csg) csg.UseCollision = false;
        if (n is CollisionObject3D body)
        {
            body.CollisionLayer = 0;
            body.CollisionMask = 0;
            body.ProcessMode = ProcessModeEnum.Disabled;
        }
        foreach (var c in n.GetChildren()) ParkNode(c);
    }

    void QuietPlayer()
    {
        if (_player == null) return;
        _player.Caster?.AbortCast();
        _player.ReleaseLatchedInputs();
        if (_player.Caster != null && _player.Caster.IsCharging) _player.Caster.CancelCharge();
    }

    void Wipe()
    {
        if (_config != null && IsInstanceValid(_config)) _config.QueueFree();
        _config = null;
        foreach (var n in GetTree().GetNodesInGroup("test_room_spawn"))
            if (n is Node node && IsInstanceValid(node)) node.QueueFree();
        foreach (var z in FieldZone.Active.ToArray())
            if (GodotObject.IsInstanceValid(z)) z.QueueFree();
        FrostMist.ClearAll();
        foreach (var w in HeatWave.All.ToArray())
            if (GodotObject.IsInstanceValid(w)) w.QueueFree();
        ClearLiveCasts();
        SpawnedBodies = 0;
    }

    /// <summary>Drop shoulder metal and remove casts that are still in the world: nukes, domes, shields, shots, jets.</summary>
    public void ClearLiveCasts()
    {
        _player?.Caster?.ReleaseShoulder();
        var tree = GetTree();
        if (tree == null) return;
        foreach (var n in tree.GetNodesInGroup("remiris_cast"))
            if (n is Node node && GodotObject.IsInstanceValid(node)) node.QueueFree();
        foreach (var n in MiniNuke.All.ToArray())
            if (GodotObject.IsInstanceValid(n)) n.QueueFree();
        foreach (var n in AquaDome.All.ToArray())
            if (GodotObject.IsInstanceValid(n)) n.QueueFree();
        foreach (var n in AquaWard.All.ToArray())
            if (GodotObject.IsInstanceValid(n)) n.QueueFree();
        foreach (var n in AquaWall.All.ToArray())
            if (GodotObject.IsInstanceValid(n)) n.QueueFree();
    }

    /// <summary>Yaw that looks from <paramref name="feet"/> toward the room origin. Godot forward is -Z.</summary>
    public static float YawTowardCenter(Vector3 feet)
    {
        var to = new Vector3(-feet.X, 0f, -feet.Z);
        if (to.LengthSquared() < 0.25f) return Mathf.Pi;
        to = to.Normalized();
        return Mathf.Atan2(to.X, -to.Z);
    }

    void PlacePlayer(Vector3 feet, float yaw)
    {
        if (_player == null) return;
        _player.Movement?.Teleport(feet, yaw, cause: "room");
        _player.Cam?.SetPitch(0f);
        _player.SetReturnPoint(feet, yaw);
    }

    void CountBodies(Node root)
    {
        int n = 0;
        foreach (var c in root.GetChildren())
            if (c is CollisionObject3D or CsgShape3D) n++;
        SpawnedBodies = n;
    }

    static StaticBody3D Cylinder(string name, float radius, float height, Vector3 at, Material mat)
    {
        var body = new StaticBody3D { Name = name, Position = at };
        body.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = radius, Height = height } });
        body.AddChild(new MeshInstance3D
        {
            Mesh = new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = height },
            MaterialOverride = mat,
        });
        return body;
    }

    static StaticBody3D Box(string name, Vector3 size, Vector3 at, Material mat)
    {
        var body = new StaticBody3D { Name = name, Position = at };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = mat });
        return body;
    }

    /// <summary>The room's measuring labels ("CENTER 0.2 m" and the like). Dev aids: the clip recorders turn them off
    /// (playtest 12/04 r3) unless run with --marks.</summary>
    public static bool ShowMarks = true;
    static void Mark(Node parent, string text, Vector3 at) =>
        parent.AddChild(new Label3D
        {
            Visible = ShowMarks,
            Text = text,
            FontSize = 48,
            OutlineSize = 8,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            Position = at,
            Modulate = new Color(1f, 0.95f, 0.8f),
        });
}

/// <summary>Area list for the test room. Confirm is Cross/A, back is Circle/B. Gameplay is gated while it is open.</summary>
public partial class TestRoomPanel : CanvasLayer
{
    public static bool IsOpen { get; private set; }
    public int Index { get; private set; }
    readonly TestRoom _room;
    readonly List<(string id, string label, bool enabled)> _rows = new()
    {
        ("empty", "Empty Room", true),
        ("movement", "Movement Course", true),
        ("combat", "Combat + Casting", true),
        ("elements", "Elements", true),
        ("teleport", "Teleport Range", true),
        ("bay", "Test Yard Bay", true),
        ("density", "Density Lab", false),
        ("narrative", "Narrative Stage", false),
        ("reset", "Reset Area", true),
        ("clear", "Clear Room", true),
        ("reset_world", "Reset World", true),
        ("reset_bots", "Reset Bots", true),
        ("reset_player", "Reset Player", true),
    };
    readonly string[] _elements = { "Hoarfrost", "Pyre", "Dawnlight", "Volt", "Thrum", "Draw", "Aqua" };
    int _element = 1;
    PanelContainer _panel;
    readonly List<Button> _buttons = new();

    public TestRoomPanel(TestRoom room) { _room = room; Layer = 25; }

    public override void _Ready()
    {
        _panel = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        var sb = new StyleBoxFlat { BgColor = new Color(0.05f, 0.06f, 0.09f, 0.94f), BorderColor = new Color(0.85f, 0.78f, 0.55f) };
        sb.SetBorderWidthAll(2); sb.SetContentMarginAll(14);
        _panel.AddThemeStyleboxOverride("panel", sb);
        _panel.SetAnchorsPreset(Control.LayoutPreset.Center);
        _panel.OffsetLeft = -280; _panel.OffsetRight = 280; _panel.OffsetTop = -320; _panel.OffsetBottom = 320;
        AddChild(_panel);
        var vb = new VBoxContainer(); vb.AddThemeConstantOverride("separation", 6);
        _panel.AddChild(vb);
        var title = new Label { Text = "TEST ROOM MANAGER" };
        title.AddThemeFontSizeOverride("font_size", 22);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        vb.AddChild(title);
        var hint = new Label();   // 12/11: the device in use, from Keys
        Remiris.UI.Keys.Bind(hint, () => $"{Remiris.UI.Keys.Chip(InputActions.Manager)} opens    {Remiris.UI.Keys.Accept} confirms    {Remiris.UI.Keys.Back} closes    {Remiris.UI.Keys.NavSides} element");
        hint.AddThemeFontSizeOverride("font_size", 14);
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        hint.Modulate = new Color(0.75f, 0.78f, 0.82f);
        vb.AddChild(hint);
        // menus overhaul 12/11 (Oriid: "polish its menu"): two groups, rows that are not built are not shown, a gold frame on
        // the focused row, and the dead "hot cold wet wind unavailable" line is gone
        for (int i = 0; i < _rows.Count; i++)
        {
            int n = i;
            if (_rows[i].id == "empty") vb.AddChild(Group("AREAS"));
            if (_rows[i].id == "reset") vb.AddChild(Group("RESET"));
            var b = new Button { FocusMode = Control.FocusModeEnum.All, Visible = _rows[i].enabled };
            b.AddThemeFontSizeOverride("font_size", 18);
            b.AddThemeStyleboxOverride("focus", Remiris.UI.MenuNav.Frame());
            b.AddThemeColorOverride("font_focus_color", Remiris.UI.UiKit.Gold);
            b.Pressed += () => Activate(n);
            b.FocusEntered += () => { if (Index != n) { Index = n; RefreshLabels(); } };
            vb.AddChild(b);
            _buttons.Add(b);
        }
        RefreshLabels();
    }

    static Label Group(string name)
    {
        var l = new Label { Text = name };
        l.AddThemeFontSizeOverride("font_size", 13);
        l.Modulate = new Color(0.72f, 0.66f, 0.5f);
        return l;
    }

    public void Open()
    {
        IsOpen = true;
        if (_panel != null) _panel.Visible = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        RefreshLabels();
        _buttons[Mathf.Clamp(Index, 0, _buttons.Count - 1)].GrabFocus();
    }

    public void Close()
    {
        IsOpen = false;
        if (_panel != null) _panel.Visible = false;
        _room.QuietInputs();
        if (_room.GetTree() != null) Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public override void _Process(double _)
    {
        if (IsOpen && Input.MouseMode == Input.MouseModeEnum.Captured)
            Input.MouseMode = Input.MouseModeEnum.Visible;
        if (!IsOpen) { _repeat.Reset(); return; }
        // 12/11: D-pad and stick share one path (tap = one step, hold = repeat); up / down wrap, left / right cycle the element
        var step = _repeat.Tick(Remiris.UI.MenuNav.PadDir(), (float)_);
        if (step.Y != 0) Move(step.Y);
        else if (step.X != 0) CycleElement(step.X);
    }
    readonly Remiris.UI.MenuNav.Repeat _repeat = new();

    public override void _Input(InputEvent e)
    {
        if (!IsOpen || e.IsEcho()) return;
        Remiris.UI.MenuNav.Feed(e);
        if (Remiris.UI.MenuNav.IsPadDirEvent(e)) { GetViewport().SetInputAsHandled(); return; }   // read in _Process
        if (e.IsActionPressed("ui_up")) { Move(-1); GetViewport().SetInputAsHandled(); }
        else if (e.IsActionPressed("ui_down")) { Move(1); GetViewport().SetInputAsHandled(); }
        else if (e.IsActionPressed("ui_left")) { CycleElement(-1); GetViewport().SetInputAsHandled(); }
        else if (e.IsActionPressed("ui_right")) { CycleElement(1); GetViewport().SetInputAsHandled(); }
        else if (e.IsActionPressed("ui_accept") || PadMap.IsMenuConfirm(e)) { Activate(Index); GetViewport().SetInputAsHandled(); }
        else if (e.IsActionPressed("ui_cancel") || PadMap.IsMenuBack(e) || e.IsActionPressed(InputActions.ReleaseMouse)) { Close(); GetViewport().SetInputAsHandled(); }
        else if (e is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left && _panel != null && !_panel.GetGlobalRect().Grow(4f).HasPoint(mb.Position))
        { Close(); GetViewport().SetInputAsHandled(); }
    }

    public void Move(int dir)
    {
        if (_buttons.Count == 0) return;
        for (int k = 0; k < _buttons.Count; k++)   // 12/11: skips rows that are not built
        {
            Index = (Index + dir + _buttons.Count) % _buttons.Count;
            if (_rows[Index].enabled) break;
        }
        _buttons[Index].GrabFocus();
        RefreshLabels();
    }

    public void Confirm() => Activate(Index);

    void CycleElement(int dir)
    {
        if (_rows[Index].id != "elements") return;
        _element = (_element + dir + _elements.Length) % _elements.Length;
        RefreshLabels();
    }

    void Activate(int n)
    {
        Index = n;
        var row = _rows[n];
        if (!row.enabled) { RefreshLabels(); return; }
        if (row.id == "reset") _room.ResetArea();
        else if (row.id == "clear") _room.ClearRoom();
        else if (row.id == "reset_world") _room.ResetWorld();
        else if (row.id == "reset_bots") _room.ResetBots();
        else if (row.id == "reset_player") _room.ResetPlayer();
        else _room.Select(row.id, row.id == "elements" ? _elements[_element] : _room.ElementId);
        RefreshLabels();
    }

    void RefreshLabels()
    {
        if (_buttons.Count != _rows.Count) return;
        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            string text = row.label;
            if (row.id == "elements") text = $"Elements: {_elements[_element]}";
            if (!row.enabled) text += "  unavailable";
            _buttons[i].Text = text;
            _buttons[i].Disabled = !row.enabled;
            bool on = row.enabled && row.id == _room.CurrentId;
            _buttons[i].Modulate = on ? new Color(1f, 0.85f, 0.45f) : row.enabled ? Colors.White : new Color(0.55f, 0.55f, 0.58f);
        }
    }
}
