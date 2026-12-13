using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Characters;
using Remiris.Core;

namespace Remiris.Tests;

/// <summary>12/13 rigged player body (SkinnedBody). Tag: human.</summary>
public partial class CoreLoopTest
{
    async Task SkinnedBodyTests()
    {
        ReleaseAll();
        var rig = P.Rig;
        if (!SkinnedBody.On) { Check(true, "skinned body off (--old-body)", "", "human"); return; }
        var sb = rig?.Skinned;
        var sk = sb?.Skeleton;
        int pieces = rig == null ? -1 : new Node3D[] { rig.KneeL, rig.KneeR, rig.ElbowL, rig.ElbowR, rig.ThighL, rig.ShoulderR }
            .Sum(j => j.GetChildren().OfType<MeshInstance3D>().Count());
        bool built = sb != null && sk != null && sk.GetBoneCount() == SkinnedBody.BoneNames.Length && sb.Mesh?.Skin != null
                     && sb.Mesh.Mesh.GetSurfaceCount() <= 2 && sb.VertexCount < 8000 && pieces == 0;
        Check(built, "human the player wears one skinned mesh on a 25-bone skeleton (no primitive limb pieces), in 2 surfaces (shirt + one vertex-coloured) and 8000 vertices",
            $"bones={sk?.GetBoneCount()} surfaces={sb?.Mesh?.Mesh?.GetSurfaceCount()} verts={sb?.VertexCount} limb pieces={pieces}", "human");
        if (sb == null) return;

        P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad, 0f);
        await Frames(30);
        bool flat = sb.SoleTiltL < 0.15f && sb.SoleTiltR < 0.15f && sb.PlantL > 0.8f && sb.PlantR > 0.8f;
        Check(flat, "human standing still, both feet are planted and their soles lie flat",
            $"tilt L={sb.SoleTiltL:0.00} R={sb.SoleTiltR:0.00} plant L={sb.PlantL:0.00} R={sb.PlantR:0.00}", "human");

        // the bones follow the rig's joints: knee and hand on their joints (the clavicle may shift a hand a little)
        float worst = 0f, worstHand = 0f;
        Input.ActionPress(InputActions.MoveForward);
        float tails = 0f;
        for (int i = 0; i < 45; i++)
        {
            await Frame();
            tails = Mathf.Max(tails, sb.TailSwing);
            if (i % 5 != 4) continue;
            foreach (var (bone, joint) in new[] { ("LowerLegL", rig.KneeL), ("LowerLegR", rig.KneeR), ("LowerArmL", rig.ElbowL), ("LowerArmR", rig.ElbowR) })
                worst = Mathf.Max(worst, (sk.GlobalTransform * sk.GetBoneGlobalPose(sk.FindBone(bone))).Origin.DistanceTo(joint.GlobalPosition));
            foreach (var (bone, joint) in new[] { ("HandL", rig.HandL), ("HandR", rig.HandR) })
                worstHand = Mathf.Max(worstHand, (sk.GlobalTransform * sk.GetBoneGlobalPose(sk.FindBone(bone))).Origin.DistanceTo(joint.GlobalPosition));
        }
        Input.ActionRelease(InputActions.MoveForward);
        Check(worst < 0.02f && worstHand < 0.06f, "human walking, the skeleton's knees and elbows stay on the rig's joints and the hands within a clavicle's shift",
            $"worst knee/elbow={worst:0.000} m hands={worstHand:0.000} m", "human");
        Check(tails > 0.04f, "human walking swings the coat tails", $"max tail swing={tails:0.00} rad", "human");
        await Frames(20);

        // clip set 1 (12/13): a jump plays the rise and fall clips, the landing plays the land clip
        var rig2 = P.Rig;
        P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad, 0f);
        await Frames(20);
        bool rise = false, fall = false, land = false;
        Input.ActionPress(InputActions.Jump);
        for (int i = 0; i < 120; i++)
        {
            await Frame();
            if (i == 6) Input.ActionRelease(InputActions.Jump);
            rise |= rig2.Clip == "HR_loco_jump_rise";
            fall |= rig2.Clip == "HR_loco_jump_fall";
            land |= rig2.LandT >= 0f && rig2.Clip == "HR_loco_land";
            if (land && i > 30) break;
        }
        Input.ActionRelease(InputActions.Jump);
        Check(rise && land, "human a jump plays the rise clip in the air and the land clip on touchdown (the fall clip when the drop is long)",
            $"rise={rise} fall={fall} land={land}", "human");
        await Frames(30);
    }
}
