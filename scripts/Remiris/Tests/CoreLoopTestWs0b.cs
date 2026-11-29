using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Movement;
using Remiris.Shared;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task Ws0bTests()
    {
        var door = DayOneDoor.Spawn(_main, P.GlobalPosition + new Vector3(6f, 0f, 2f));
        door.SetHighlight(true);
        bool hullOn = door.Outline != null && door.Outline.Highlighted && door.Outline.HullCount >= 1
                      && door.Outline.HullMaterial is StandardMaterial3D hullMat
                      && hullMat.ShadingMode == BaseMaterial3D.ShadingModeEnum.Unshaded
                      && hullMat.AlbedoColor == Colors.White;
        door.SetHighlight(false);
        bool hullOff = door.Outline != null && !door.Outline.Highlighted;
        door.Card.Open();
        await Frames(1);
        bool card = door.Card.IsOpen
                    && door.Card.TitleLabel.Text == "Lockdown, Day 1"
                    && door.Card.SubLabel.Text == "Player 2 can join here."
                    && door.Card.TagLabel.Text == "[PLACEHOLDER — Luna]";
        string tutorial = P.Hud.TutorialText;
        door.Card.Confirm();
        await Frames(3);
        var yard = FeelYard.Live;
        bool entered = yard != null && !door.Card.IsOpen && P.GlobalPosition.DistanceTo(yard.Starts[0]) < 2f
                       && yard.Popups == 0 && P.Hud.TutorialText == tutorial;
        float reach = FeelYard.SprintJumpReach;
        bool gap = FeelYard.Gap <= reach && Constants.JumpBufferTime > 0f && yard.GetNodeOrNull("Pit1") != null;
        bool rail = FeelYard.Rail < Constants.RunUpMaxRise && FeelYard.Rail < Constants.CapsuleHeight * 0.7f;
        bool mantle = FeelYard.Ledge <= Constants.MantleReach && FeelYard.Ledge > Constants.CrouchHeight;
        bool duck = FeelYard.Beam > Constants.CrouchHeight && FeelYard.Beam < Constants.CapsuleHeight;
        var wall = yard.GetNodeOrNull<StaticBody3D>("RunWall");
        bool run = wall != null && wall.IsInGroup(WallRunSurface.Mark) && wall.IsInGroup(WallRunSurface.City)
                   && FeelYard.WallLedge <= Constants.WallCatchReach && yard.GetNodeOrNull("MissPit") != null;
        bool dummyLast = yard.Dummy != null && yard.Dummy.GlobalPosition.Z >= yard.Starts[^2].Z
                         && yard.Starts[^1].DistanceTo(yard.Dummy.GlobalPosition) < 0.2f;
        int beat = 3;
        var start = yard.Starts[beat];
        P.Movement.Teleport(start + new Vector3(0f, -4f, 0f), Mathf.Pi);
        yard.Watch();
        bool back = P.GlobalPosition.DistanceTo(start) < 0.6f && yard.Respawns >= 1;
        var stand = yard.Dummy.GlobalPosition + new Vector3(0f, 0.2f, -1.2f);
        P.Movement.Teleport(stand, Mathf.Pi);
        float dummyDist = P.GlobalPosition.DistanceTo(yard.Dummy.GlobalPosition);
        bool locked = dummyDist < 3f;
        P.Stamina.Refill();
        int swings = P.Combat.SwingsStarted;
        bool light = P.Combat.TryAttack();
        await Frames(50);
        var guard = P.Combat.Guard;
        bool swapped = P.Combat.ToggleGuard() && P.Combat.Guard != guard;
        await Frames(30);
        P.Stamina.Refill();
        bool heavy = P.Combat.TryAttack() && P.Combat.SwingsStarted >= swings + 1;
        if (P.Lock.Locked) P.Lock.Release("test");
        P.Movement.Teleport(new Vector3(0f, 0.05f, 0f), Mathf.Pi);
        door.QueueFree();
        yard.QueueFree();
        Check(hullOn && hullOff,
            "WS0b The interactable outline hull is attached while the door is highlighted and drops when it is not",
            $"on={hullOn} off={hullOff} hulls={door.Outline?.HullCount}", "movement");
        Check(card && entered && gap && rail && mantle && duck && run && dummyLast && back && locked && swapped && light && heavy,
            "WS0b The Day 1 card matches, each Feel Yard beat fits the current moves, and a fall returns to that beat. The interactable hull is attached while highlighted",
            $"card={card} enter={entered} gap={FeelYard.Gap:0.0}/{reach:0.0} rail={rail} mantle={mantle} duck={duck} wall={run} dummy={dummyLast} respawn={back} lock={locked} stance={swapped} swing={light}/{heavy} popups={yard?.Popups} hull={hullOn}/{hullOff}", "movement");

        var full = new Vector2(1280, 720);
        var tall = new Vector2(640, 720);
        var wide = new Vector2(1280, 360);
        float fullScale = Remiris.UI.RemirisHud.ScaleFor(full);
        float tallScale = Remiris.UI.RemirisHud.ScaleFor(tall);
        float wideScale = Remiris.UI.RemirisHud.ScaleFor(wide);
        bool layout = !Remiris.UI.RemirisHud.IsSplitLayout(full)
                      && Mathf.Abs(fullScale - 0.8f) < 0.02f
                      && Remiris.UI.RemirisHud.IsSplitLayout(tall)
                      && Remiris.UI.RemirisHud.IsSplitLayout(wide)
                      && Mathf.Abs(tallScale - 640f / Constants.HudRefHeight) < 0.02f
                      && Mathf.Abs(wideScale - Constants.HudSplitScaleFloor) < 0.02f
                      && Remiris.UI.RemirisHud.SplitVitalsFraction(tall) <= 0.25f
                      && Remiris.UI.RemirisHud.SplitVitalsFraction(wide) <= 0.30f
                      && Remiris.UI.RemirisHud.CardsScale(wide, 80f) * 80f / wide.Y < Constants.HudSplitCardFraction
                      && Remiris.UI.RemirisHud.CardsScale(tall, 80f) * 80f / tall.Y < Constants.HudSplitCardFraction
                      && !Remiris.UI.RemirisHud.DebugLinesShown(full, false)
                      && Remiris.UI.RemirisHud.DebugLinesShown(full, true)
                      && !Remiris.UI.RemirisHud.DebugLinesShown(tall, false)
                      && !Remiris.UI.RemirisHud.DebugLinesShown(wide, false)
                      && Remiris.UI.RemirisHud.DebugLinesShown(wide, true);
        GameTitle.Refresh();
        string sha = GameTitle.Build;
        bool stamp = P.Hud.TitleText.Contains(sha) && GameTitle.Window.Contains(sha) && GameTitle.Hud.Contains(sha);
        Check(layout && stamp,
            "WS0b Split viewports use a short-side scale with a 0.5 floor and three thin bars. Debug lines stay off until the debug toggle. The title and the window share the current build",
            $"full={fullScale:0.00} tall={tallScale:0.00}/{Remiris.UI.RemirisHud.SplitVitalsFraction(tall):0.00} wide={wideScale:0.00}/{Remiris.UI.RemirisHud.SplitVitalsFraction(wide):0.00} build={sha} hud={P.Hud.TitleText.Contains(sha)} window={GameTitle.Window.Contains(sha)}", "hud");
    }
}
