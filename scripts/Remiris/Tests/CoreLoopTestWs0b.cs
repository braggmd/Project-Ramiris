using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Combat;
using Remiris.Debugging;
using Remiris.Movement;
using Remiris.Shared;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task Ws0bTests()
    {
        var door = DayOneDoor.Spawn(_main, P.GlobalPosition + new Vector3(6f, 0f, 2f));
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
        Check(card && entered && gap && rail && mantle && duck && run && dummyLast && back && locked && swapped && light && heavy,
            "WS0b The Day 1 card matches, each Feel Yard beat fits the current moves, and a fall returns to that beat",
            $"card={card} enter={entered} gap={FeelYard.Gap:0.0}/{reach:0.0} rail={rail} mantle={mantle} duck={duck} wall={run} dummy={dummyLast} respawn={back} lock={locked} stance={swapped} swing={light}/{heavy} popups={yard?.Popups}", "movement");
    }
}
