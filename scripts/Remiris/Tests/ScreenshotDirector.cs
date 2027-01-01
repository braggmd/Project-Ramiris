using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Inventory;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>Loads main.tscn, stages views and saves PNGs to res://screenshots/. Needs a real (non-headless) renderer.
/// v5: element pairs HUD + wheel, both hands, dual casts, Embodied auras, F2 menu, temperature box.</summary>
public partial class ScreenshotDirector : Node
{
    /// <summary>Trailer capture (-- --no-captions): the clip recorders hide their captions and step counter.</summary>
    public static bool NoCaptions;

    PlayerController P;
    Node3D _main;

    public override async void _Ready()
    {
        DebugSettings.Reset();
        var args = OS.GetCmdlineUserArgs();
        NoCaptions = System.Array.IndexOf(args, "--no-captions") >= 0;
        Remiris.Debugging.TestRoom.ShowMarks = System.Array.IndexOf(args, "--marks") >= 0;   // playtest r3: no "CENTER 0.2 m" in recorded clips
        Remiris.Story.CombatPrompts.Muted = System.Array.IndexOf(args, "--prompts") < 0;   // playtest r3: the tutorial cards stay off recorder captions unless asked for
        if (System.Array.IndexOf(args, "--menus") >= 0) { await LoadYard(); await MenuShots(); GetTree().Quit(); return; }   // 12/09: menu cut-off check
        if (System.Array.IndexOf(args, "--ui-audit") >= 0) { await LoadYard(); await UiAuditShots(); GetTree().Quit(); return; }   // 12/10 UI rework: every play-screen UI state
        if (System.Array.IndexOf(args, "--talk-cards") >= 0) { await LoadYard(); await TalkCardShots(); GetTree().Quit(); return; }   // 12/13 dialogue overhaul: the new talk cards
        if (System.Array.IndexOf(args, "--gate-walk") >= 0) { await GateWalkShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--slice-review") >= 0 || System.Array.IndexOf(args, "--slice-three") >= 0 || System.Array.IndexOf(args, "--slice-two") >= 0) { await SliceReviewShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--roomnear") >= 0) { await RoomNearShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--f3panel") >= 0) { await F3PanelShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--f3nav") >= 0) { await F3NavShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--health") >= 0) { await HealthShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--breath") >= 0) { await BreathFramerShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--cast") >= 0) { await CastIndicatorShot(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--bay") >= 0) { await BayShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--fight") >= 0) { await FightShot(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--ai") >= 0) { await AiMenuShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--origin") >= 0) { await OriginShot(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--frost") >= 0) { await FrostShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--aqua") >= 0) { await AquaShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--volt") >= 0) { await VoltShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--stage-a") >= 0) { await StageAShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--ws0") >= 0) { await Ws0Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--ws0b") >= 0) { await Ws0bShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--breakbay") >= 0) { await BreakBayShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--breakbay-retake") >= 0) { await BreakBayRetake(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--pyre-dph") >= 0) { await PyreDualShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--slice-rooms") >= 0) { await SliceRoomShots(); GetTree().Quit(); return; }   // v10 art sweep
        if (System.Array.IndexOf(args, "--audit") >= 0) { await AuditShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--jump") >= 0) { await JumpShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--beams") >= 0) { await BeamShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--wounds") >= 0) { await WoundShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--foes") >= 0) { await FoeShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--powers") >= 0) { await PowerShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--oath-hall") >= 0) { await OathHallShots(); GetTree().Quit(); return; }   // 12/30
        if (System.Array.IndexOf(args, "--chamber-shots") >= 0) { await ChamberShots(); GetTree().Quit(); return; }   // 12/30
        if (System.Array.IndexOf(args, "--vault-shots") >= 0) { await VaultShots(); GetTree().Quit(); return; }   // 12/31
        if (System.Array.IndexOf(args, "--monastery-shots") >= 0) { await MonasteryShots(); GetTree().Quit(); return; }   // 12/31
        if (System.Array.IndexOf(args, "--causeway-shots") >= 0) { await CausewayShots(); GetTree().Quit(); return; }   // 12/31
        if (System.Array.IndexOf(args, "--porter-shots") >= 0) { await PorterShots(); GetTree().Quit(); return; }   // 12/31
        if (System.Array.IndexOf(args, "--moon-shots") >= 0) { await MoonShots(); GetTree().Quit(); return; }   // 12/31
        if (System.Array.IndexOf(args, "--celestial-shots") >= 0) { await CelestialShots(); GetTree().Quit(); return; }   // 12/31
        if (System.Array.IndexOf(args, "--tower-shots") >= 0) { await TowerShots(); GetTree().Quit(); return; }   // 12/31
        if (System.Array.IndexOf(args, "--overtime-shots") >= 0) { await OvertimeShots(); GetTree().Quit(); return; }   // 12/31
        if (System.Array.IndexOf(args, "--scaffold-shots") >= 0) { await ScaffoldShots(); GetTree().Quit(); return; }   // 12/31
        if (System.Array.IndexOf(args, "--corering-shots") >= 0) { await CoreRingShots(); GetTree().Quit(); return; }   // 12/31
        if (System.Array.IndexOf(args, "--districtgate-shots") >= 0) { await DistrictGateShots(); GetTree().Quit(); return; }   // 12/31
        if (System.Array.IndexOf(args, "--castleyard-shots") >= 0) { await CastleYardShots(); GetTree().Quit(); return; }   // 12/31
        if (System.Array.IndexOf(args, "--infected-shots") >= 0) { await InfectedShots(); GetTree().Quit(); return; }   // 12/31
        if (System.Array.IndexOf(args, "--leap-shots") >= 0) { await LeapShots(); GetTree().Quit(); return; }   // 12/31
        if (System.Array.IndexOf(args, "--plazadoor-shots") >= 0) { await PlazaDoorShots(); GetTree().Quit(); return; }   // 12/31
        if (System.Array.IndexOf(args, "--drill-shots") >= 0) { await DrillShots(); GetTree().Quit(); return; }   // 12/31
        if (System.Array.IndexOf(args, "--spine-road") >= 0) { await SpineRoadShots(); GetTree().Quit(); return; }   // 12/30
        if (System.Array.IndexOf(args, "--own-casts") >= 0) { await OwnCastShots(); GetTree().Quit(); return; }   // 12/29: build your own casts
        if (System.Array.IndexOf(args, "--auras") >= 0) { await AuraShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--foe-flair") >= 0) { await FoeFlairShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--weather-flair") >= 0) { await WeatherFlairShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--boss-flair") >= 0) { await BossFlairShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--combat-clip") >= 0) { await CombatClip(); GetTree().Quit(); return; }
        if (System.Array.Find(args, a => a.StartsWith("--hulk-swing=")) is { } hs) { await HulkSwingShots(hs["--hulk-swing=".Length..]); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--foe-clip") >= 0) { await FoeClip(); GetTree().Quit(); return; }
        if (System.Array.Exists(args, a => a.StartsWith("--keeper-clip"))) { await KeeperClip(); GetTree().Quit(); return; }
        if (System.Array.Exists(args, a => a.StartsWith("--boss-lines-clip"))) { await BossLinesClip(); GetTree().Quit(); return; }
        if (System.Array.Exists(args, a => a.StartsWith("--boss-clip"))) { await BossClip(); GetTree().Quit(); return; }   // playtest r2 R5
        if (System.Array.Exists(args, a => a == "--feel-clip")) { await FeelClip(); GetTree().Quit(); return; }   // v9 movement feel
        if (System.Array.Exists(args, a => a == "--camhud")) { await CamHudShots(); GetTree().Quit(); return; }   // camera and HUD lane 12/16: lock mark, hurt arc, body fade
        if (System.Array.Exists(args, a => a == "--juice-clip")) { await JuiceClip(); GetTree().Quit(); return; }   // combat feel polish
        if (System.Array.Exists(args, a => a == "--tribes-clip")) { await TribesClip(); GetTree().Quit(); return; }   // Beast tribe kits
        if (System.Array.Exists(args, a => a == "--foes-clip")) { await FoesClip(); GetTree().Quit(); return; }   // v9 foe rework
        if (System.Array.IndexOf(args, "--body-sheet") >= 0) { await BodySheet(); GetTree().Quit(); return; }   // 12/13 rigged player body
        if (System.Array.IndexOf(args, "--build-sheet") >= 0) { await BuildSheet(); GetTree().Quit(); return; }   // 12/29: body variety
        if (System.Array.IndexOf(args, "--kin-sheet") >= 0) { await KinSheet(); GetTree().Quit(); return; }   // 12/30: the Warrenkin, and the GPU street crowd up close
        if (System.Array.IndexOf(args, "--warren-sheet") >= 0) { await WarrenSheet(); GetTree().Quit(); return; }   // 12/30: the Deep Warren valley, with its draws
        if (System.Array.IndexOf(args, "--ground-sheet") >= 0) { await GroundSheet(); GetTree().Quit(); return; }   // 12/31: the Shallows' reefs and Ironroot's wood
        if (System.Array.IndexOf(args, "--shaft-sheet") >= 0) { await ShaftSheet(); GetTree().Quit(); return; }   // 12/31: the Pyre's last shaft with its rubble way
        if (System.Array.IndexOf(args, "--draw-sheet") >= 0) { await DrawSheet(); GetTree().Quit(); return; }   // 12/30: the inside of the Draw labyrinth, with its draws
        if (System.Array.IndexOf(args, "--street-sheet") >= 0) { await StreetSheet(); GetTree().Quit(); return; }   // 12/13: the crowd on the new body system
        if (System.Array.IndexOf(args, "--cast-sheet") >= 0) { await CastSheet(); GetTree().Quit(); return; }   // 12/13: the cast on the rigged body
        if (System.Array.IndexOf(args, "--flame-sheet") >= 0) { await FlameSheet(); GetTree().Quit(); return; }   // 12/13 lane C: the Flame armor
        if (System.Array.IndexOf(args, "--human") >= 0) { await HumanShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--art-swap") >= 0) { await ArtSwapShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--labyrinth-art") >= 0) { await LabyrinthArtShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--art-city") >= 0) { await ArtCityShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--region-looks") >= 0) { await RegionLooks(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--front-end") >= 0) { await FrontEndShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--traversal") >= 0) { await TraversalShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--festival-art") >= 0) { await FestivalArtShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--act2-art") >= 0) { await Act2ArtShots(); GetTree().Quit(); return; }
        if (System.Array.Exists(args, a => a.StartsWith("--cutscene-stage"))) { await CutsceneStageShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--foe-lineup") >= 0) { await FoeLineup(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--rig-sheets") >= 0) { await RigSheets(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--showcase") >= 0) { await ShowcaseA(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--showcase-elements") >= 0) { await ShowcaseB(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--showcase-foes") >= 0) { await ShowcaseC(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--showcase-beasts") >= 0) { await ShowcaseD(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--showcase-ai") >= 0) { await ShowcaseAi(); GetTree().Quit(); return; }   // v9 AI r10
        GD.Print("[shots] no capture switch given; pass one of the --<name> switches listed in ScreenshotDirector._Ready");
        GetTree().Quit();
    }

    Vector2 _lastMouse;

    // ------------------------------------------------------------------ v5.1 shots
    async Task<Image> View()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        return GetViewport().GetTexture().GetImage();
    }

    /// <summary>Freeze the player, look from a temporary camera, grab the frame, restore.</summary>
    async Task<Image> SideImage(Vector3 eye, Vector3 look, string caption = null, bool hideHud = true, float fov = 55f)
    {
        P.SetPhysicsProcess(false);
        var cam = new Camera3D { Fov = fov };
        _main.AddChild(cam);
        cam.GlobalPosition = eye; cam.LookAt(look, Vector3.Up); cam.MakeCurrent();
        if (hideHud) P.Hud.Visible = false;
        Label3D cap = null;
        if (caption != null)
        {
            cap = new Label3D { Text = caption, FontSize = 64, OutlineSize = 14, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true };
            _main.AddChild(cap);
            cap.GlobalPosition = look + Vector3.Up * 2.6f;
        }
        await Frames(4);
        var img = await View();
        cap?.QueueFree(); cam.QueueFree(); P.Cam.Camera.MakeCurrent(); P.Hud.Visible = true;
        P.SetPhysicsProcess(true);
        await Frames(2);
        return img;
    }

    async Task<Image> FirstPerson(string caption, Vector3 at)
    {
        Label3D cap = new() { Text = caption, FontSize = 72, OutlineSize = 16, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, Modulate = new Color(1f, 0.95f, 0.8f) };
        _main.AddChild(cap); cap.GlobalPosition = at;
        await Frames(2);
        var img = await View();
        cap.QueueFree();
        return img;
    }

    async Task PairCast(Hand first, int frames, int lead)
    {
        string a = first == Hand.Left ? InputActions.HandLeft : InputActions.HandRight;
        string b = first == Hand.Left ? InputActions.HandRight : InputActions.HandLeft;
        Input.ActionPress(a); await PhysFrames(lead);
        Input.ActionPress(b); await PhysFrames(frames - lead);
        Input.ActionRelease(a); Input.ActionRelease(b);
    }

    async Task Mouse(Vector2 canvasPos, bool? pressed, bool dragging = false)
    {
        var at = GetViewport().GetScreenTransform() * canvasPos;
        var rel = at - _lastMouse; _lastMouse = at;
        if (pressed == null)
            Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at, Relative = rel, ButtonMask = dragging ? MouseButtonMask.Left : 0 });
        else
            Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = pressed.Value, Position = at, GlobalPosition = at, ButtonMask = pressed.Value ? MouseButtonMask.Left : 0 });
        await Frames(2);
    }

    /// <summary>Front three-quarter view of the player via a temporary camera; returns the image (HUD hidden).</summary>
    async Task<Image> GearImage(string caption = null)
    {
        var cam = new Camera3D { Fov = 42f };
        _main.AddChild(cam);
        var basis = P.GlobalBasis;
        var target = P.GlobalPosition + Vector3.Up * 1.25f;
        var eye = target - basis.Z * 4.3f + basis.X * 0.9f + Vector3.Up * 0.45f;
        cam.GlobalPosition = eye;
        cam.LookAt(target, Vector3.Up);
        cam.MakeCurrent();
        P.Hud.Visible = false;
        Label3D cap = null;
        if (caption != null)
        {
            cap = new Label3D { Text = caption, FontSize = 56, OutlineSize = 12, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true };
            _main.AddChild(cap);
            cap.GlobalPosition = P.GlobalPosition + Vector3.Up * 2.2f;
        }
        await Frames(6);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var img = GetViewport().GetTexture().GetImage();
        cap?.QueueFree();
        cam.QueueFree();
        P.Cam.Camera.MakeCurrent();
        P.Hud.Visible = true;
        await Frames(2);
        return img;
    }

    async Task GearShot(string name)
    {
        var img = await GearImage();
        Save(img, name);
    }

    void SaveSheet(List<Image> imgs, int cols, string name)
    {
        int w = imgs[0].GetWidth() / 2, h = imgs[0].GetHeight() / 2, rows = (imgs.Count + cols - 1) / cols;
        var sheet = Image.CreateEmpty(w * cols, h * rows, false, imgs[0].GetFormat());
        for (int i = 0; i < imgs.Count; i++)
        {
            var im = (Image)imgs[i].Duplicate();
            im.Resize(w, h, Image.Interpolation.Lanczos);
            sheet.BlitRect(im, new Rect2I(0, 0, w, h), new Vector2I((i % cols) * w, (i / cols) * h));
        }
        Save(sheet, name);
    }

    async Task AimFrom(Vector3 feet, Vector3 target)
    {
        P.Movement.Teleport(feet, 0f);
        await Frames(8);
        P.AimAt(target); await Frames(2); P.AimAt(target); await Frames(2);
    }

    async Task Cast(int frames, Hand hand = Hand.Right)
    {
        string a = hand == Hand.Left ? InputActions.HandLeft : InputActions.HandRight;
        Input.ActionPress(a);
        await PhysFrames(frames);
        Input.ActionRelease(a);
        await PhysFrames(2);
    }

    async Task PhysFrames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }

    async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }

    async Task Shot(string name)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        Save(GetViewport().GetTexture().GetImage(), name);
    }

    static void Save(Image img, string name)
    {
        string path = ProjectSettings.GlobalizePath("res://screenshots/" + name);
        var err = img.SavePng(path);
        GD.Print($"[Screenshot] {path} {img.GetWidth()}x{img.GetHeight()} {err}");
    }
}
