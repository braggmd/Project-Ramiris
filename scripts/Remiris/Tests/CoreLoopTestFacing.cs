using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v9 movement feel (Oriid 12/03): free look out of combat, follow look in combat, the soft start. Tag: facing.</summary>
public partial class CoreLoopTest
{
    async Task FacingTests()
    {
        ReleaseAll();
        // full-suite hygiene: an earlier test can leave the player held, staggered, locked or in a forced fight
        P.Steadied(); P.CutsceneLock = false; P.CombatOverride = null; P.Lock.Release("facing test");
        P.Movement.SoftStart = true;
        var home = new Vector3(-40f, 0.05f, 60f);
        await Place(home, 0f, 20);
        P.FaceCameraNow();
        static float Gap(float a, float b) => Mathf.Abs(Mathf.Wrap(a - b, -Mathf.Pi, Mathf.Pi));

        // ---- free look: walking toward the camera turns the model round (no backward walk); the camera heading stays put
        Input.ActionPress(InputActions.MoveBack);
        await Frames(10);
        float midTurn = Gap(P.FacingYaw, Mathf.Pi);
        for (int i = 0; i < 60 && Gap(P.FacingYaw, Mathf.Pi) >= 0.1f; i++) await Frame();
        Input.ActionRelease(InputActions.MoveBack);
        bool faced = Gap(P.FacingYaw, Mathf.Pi) < 0.1f && Gap(P.Rotation.Y, 0f) < 0.01f;
        bool eased = midTurn > 0.05f;   // the turn takes a few frames, it is not a snap
        Check(faced && eased && !P.FollowLook, "facing Out of combat the model turns smoothly to face where it walks, and the camera heading stays where the player put it",
            $"facing={P.FacingYaw:0.00} body={P.Rotation.Y:0.00} midTurnGap={midTurn:0.00} follow={P.FollowLook} state={P.Movement.State} stun={P.Stunned} grabbed={P.Grabbed}", "facing");

        // ---- standing still the camera orbits freely: the model keeps its world facing
        await Frames(20);
        float before = P.FacingYaw;
        P.RotateY(1.2f);
        await Frames(10);
        var vis = P.GetNode<Node3D>("Visual");
        float visWorld = vis.GlobalRotation.Y;
        Check(Gap(P.FacingYaw, before) < 0.01f && Gap(visWorld, before) < 0.02f, "facing Standing still, orbiting the camera leaves the model facing the same way",
            $"before={before:0.00} after={P.FacingYaw:0.00} visual={visWorld:0.00}", "facing");

        // ---- entering combat: the camera swings in behind the model, then the model follows the camera heading
        int sw0 = P.CamSwings;
        P.CombatOverride = () => true;
        await Frames(2);
        bool swinging = P.CamSwinging && P.FollowLook;
        await Frames((int)(Constants.CombatCamSwing * 60f) + 6);
        bool behind = Gap(P.Rotation.Y, P.FacingYaw) < 0.05f && Gap(P.Rotation.Y, before) < 0.1f;
        Check(P.CamSwings == sw0 + 1 && swinging && behind, "facing Entering combat swings the camera in behind the fighter (follow look) over a short ease",
            $"swings={P.CamSwings - sw0} swinging={swinging} body={P.Rotation.Y:0.00} facing={P.FacingYaw:0.00}", "facing");

        P.RotateY(1.0f);
        await Frames(3);
        float lag = Gap(P.FacingYaw, P.Rotation.Y);
        await Frames(25);
        Check(lag > 0.05f && Gap(P.FacingYaw, P.Rotation.Y) < 0.03f, "facing In combat turning the camera turns the fighter, smoothly (it follows at a turn rate)",
            $"lagAfter3={lag:0.00} gapAfter28={Gap(P.FacingYaw, P.Rotation.Y):0.00}", "facing");

        // ---- in combat a sidestep strafes: the model keeps facing the camera heading
        Input.ActionPress(InputActions.MoveRight);
        await Frames(30);
        Input.ActionRelease(InputActions.MoveRight);
        Check(Gap(P.FacingYaw, P.Rotation.Y) < 0.05f && new Vector2(P.Velocity.X, P.Velocity.Z).Length() > 1f, "facing In combat a sidestep strafes and the fighter keeps facing the way the camera looks",
            $"gap={Gap(P.FacingYaw, P.Rotation.Y):0.00} speed={new Vector2(P.Velocity.X, P.Velocity.Z).Length():0.0}", "facing");

        // ---- locked on: the fighter faces the target
        var foe = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(6f, 0f, 0f), 0f);
        await Frames(3);
        foe.Freeze_(true);
        P.Lock.Targets.Clear(); P.Lock.Targets.Add(foe);
        await Frames(40);
        var to = foe.GlobalPosition - P.GlobalPosition;
        float want = Mathf.Atan2(-to.X, -to.Z);
        Check(Gap(P.FacingYaw, want) < 0.1f && Gap(P.Rotation.Y, want) < 0.06f, "facing Locked on, the fighter turns to face the target, and the lock steers along the player-to-target line (not the camera's)",
            $"facing={P.FacingYaw:0.00} body={P.Rotation.Y:0.00} want={want:0.00}", "facing");
        P.Lock.Release("test");
        foe.QueueFree();
        P.CombatOverride = null;
        await Frames(3);
        Check(!P.FollowLook, "facing Leaving combat hands the camera back to free look", $"follow={P.FollowLook}", "facing");

        // ---- the soft start: from a standstill the first frames build speed instead of jumping to it
        async Task<float> SpeedAfter(bool soft, int frames)
        {
            await Place(home, 0f, 10);
            P.Movement.SoftStart = soft;
            Input.ActionPress(InputActions.MoveForward);
            await Frames(frames);
            float s = new Vector2(P.Velocity.X, P.Velocity.Z).Length();
            Input.ActionRelease(InputActions.MoveForward);
            return s;
        }
        float hard = await SpeedAfter(false, 3), soft3 = await SpeedAfter(true, 3), soft30 = await SpeedAfter(true, 30), hard30 = await SpeedAfter(false, 30);
        P.Movement.SoftStart = true;
        Check(soft3 < hard * 0.8f && Mathf.Abs(soft30 - hard30) < 0.05f, "facing The first step builds up (a soft start) and reaches the same speed a moment later",
            $"3 frames: soft={soft3:0.00} hard={hard:0.00}; 30 frames: soft={soft30:0.00} hard={hard30:0.00}", "facing");

        // ---- left- and right-handed clips: a hand's own version (_L / _R) wins; until it lands the shared clip plays
        string baseClip = Remiris.Combat.CombatAnim.PlayerStepClip(Remiris.Items.WeaponClass.Slash, 0);
        // art 12/04: the real left-hand set has landed, so the fallback is checked on a clip with no hand twin
        const string bare = "PL_test_no_twin";
        bool fallback = Remiris.Combat.CombatAnim.Handed(bare, true) == bare && Remiris.Combat.CombatAnim.Handed(bare, false) == bare;
        var src = Remiris.Combat.CombatAnim.Get(baseClip);
        bool had = Remiris.Combat.CombatAnim.Clips.ContainsKey(baseClip + "_L");
        if (!had) Remiris.Combat.CombatAnim.Clips[baseClip + "_L"] = src with { Name = baseClip + "_L" };
        bool left = Remiris.Combat.CombatAnim.Handed(baseClip, true) == baseClip + "_L" && Remiris.Combat.CombatAnim.Handed(baseClip, false) == baseClip;
        if (!had) Remiris.Combat.CombatAnim.Clips.Remove(baseClip + "_L");
        Check(baseClip != null && fallback && left, "facing A left- or right-handed clip (_L / _R) plays for that hand, and the shared clip plays until that hand's set lands",
            $"base={baseClip} fallback={fallback} left={left}", "facing");
        await Place(home, 0f, 5);
        P.FaceCameraNow();
    }
}
