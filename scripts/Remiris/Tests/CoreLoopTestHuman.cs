using System.Threading.Tasks;
using Godot;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>Placeholder low-poly human player (Oriid 12/01). Tag: human.</summary>
public partial class CoreLoopTest
{
    async Task HumanTests()
    {
        ReleaseAll();
        var rig = P.Rig;
        var body = P.GetNodeOrNull<MeshInstance3D>("Visual/Body");
        var visor = P.GetNodeOrNull<MeshInstance3D>("Visual/Visor");
        bool built = Constants.HumanPlayerModel && rig != null && IsInstanceValid(rig) && rig.GetParent()?.Name == "Visual"
                     && body != null && body.Layers == 0 && visor != null && visor.Layers == 0 && body.Visible
                     && rig.HandL != null && rig.HandR != null && rig.Head != null && P.Gear.FollowsHands;
        Check(built, "human the player is a jointed low-poly human under Visual; the old capsule and visor stay in the tree but render on no layer; weapon and orbs follow the hands",
            $"rig={rig != null} body layers={body?.Layers} visor layers={visor?.Layers} follows hands={P.Gear?.FollowsHands}", "human");
        if (rig == null) return;

        P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad, 0f);
        await Frames(20);
        float footIdle = rig.LowestFootY();
        bool idle = rig.Pose == "idle" && Mathf.Abs(footIdle) < 0.12f;
        Check(idle, "human standing still plays idle and the feet sit on the floor",
            $"pose={rig.Pose} lowest foot={footIdle:0.000} m", "human");

        float phase0 = rig.GaitPhase;
        Input.ActionPress(InputActions.MoveForward);
        float gait = 0f, swing = 0f, footWalk = -1f, speed = 0f;
        string walkPose = rig.Pose;
        for (int i = 0; i < 40; i++)
        {
            float before = rig.GaitPhase;
            await Frame();
            gait += Mathf.Abs(Mathf.AngleDifference(before, rig.GaitPhase));
            float split = Mathf.Abs(rig.ThighL.Rotation.X - rig.ThighR.Rotation.X);
            if (split > swing) { swing = split; walkPose = rig.Pose; }
            footWalk = Mathf.Max(footWalk, rig.LowestFootY());
            speed = Mathf.Max(speed, new Vector2(P.Velocity.X, P.Velocity.Z).Length());
        }
        Input.ActionRelease(InputActions.MoveForward);
        bool walks = (walkPose is "walk" or "run" or "sprint") && gait > 0.05f && swing > 0.1f && footWalk < 0.2f;
        Check(walks, "human moving forward plays the gait: legs swing in opposition, the cycle advances with distance, feet stay near the floor",
            $"pose={walkPose} speed={speed:0.0} phase moved={gait:0.00} thigh split={swing:0.00} rad highest low-foot={footWalk:0.000}", "human");
        await Frames(30);

        await Tap(InputActions.Duck);
        await Frames(25);
        var vis = P.GetNode<Node3D>("Visual");
        float squash = vis.Scale.Y / vis.Scale.X;
        bool crouchPose = P.Movement.IsCrouching && rig.Pose.StartsWith("crouch") && Mathf.Abs(rig.Scale.Y * squash - 1f) < 0.01f
                          && rig.KneeL.Rotation.X < -1f;
        Check(crouchPose, "human crouch is a pose (knees bent, hips down), not a squashed body: the rig undoes the Visual Y squash",
            $"crouching={P.Movement.IsCrouching} pose={rig.Pose} visual squash={squash:0.00} rig y={rig.Scale.Y:0.00} knee={rig.KneeL.Rotation.X:0.00}", "human");
        ReleaseAll();
        await Frames(20);

        var mat = new StandardMaterial3D { AlbedoColor = new Color(0.9f, 0.1f, 0.1f) };
        var old = body.MaterialOverride;
        var oldSurf = body.GetSurfaceOverrideMaterial(0);
        body.SetSurfaceOverrideMaterial(0, mat);
        await Frames(2);
        bool tint = false;
        foreach (var n in rig.Spine.GetChildren()) if (n is MeshInstance3D m && m.MaterialOverride == mat) tint = true;
        if (rig.Skinned is { } sbody && sbody.ShirtMaterial == mat && sbody.Mesh.GetSurfaceOverrideMaterial(sbody.ShirtSurface) == mat) tint = true;   // 12/13 rigged body
        body.SetSurfaceOverrideMaterial(0, oldSurf);
        body.MaterialOverride = old;
        await Frames(2);
        Check(tint, "human the shirt follows the hidden Body material, so condition tints and the embodied look still show",
            $"shirt took the new material={tint}", "human");

        P.SetChildMode(true);
        await Frames(10);
        bool kid = Mathf.IsEqualApprox(rig.Head.Scale.X, Constants.HumanChildHeadScale) && P.GetNode<Node3D>("Visual").Scale.X < 0.8f;
        P.SetChildMode(false);
        await Frames(5);
        bool adultBack = Mathf.IsEqualApprox(rig.Head.Scale.X, rig.Skinned?.Shape.Head ?? 1f);
        Check(kid && adultBack, "human the child is the same rig at child scale with a bigger head; the adult head returns after",
            $"kid head={kid} adult head back={adultBack}", "human");
        ReleaseAll();
    }
}
