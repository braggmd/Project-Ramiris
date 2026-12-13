using System.Collections.Generic;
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
        await ClipSet2Tests(rig2);
    }

    /// <summary>Clip set 2 (12/13): hard landing, dodge by direction, hit reacts by side, sneak, and the stone's pose.</summary>
    async Task ClipSet2Tests(HumanRig rig)
    {
        // a long drop lands hard
        P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad + Vector3.Up * 7f, 0f);
        bool hard = false;
        for (int i = 0; i < 150 && !hard; i++) { await Frame(); hard |= rig.LandClip == "HR_loco_land_hard" && rig.Clip == "HR_loco_land_hard"; }
        Check(hard, "human a long drop lands on the hard landing clip (knees deep, a hand down)", $"land clip='{rig.LandClip}' clip='{rig.Clip}'", "human");
        await Frames(50);

        // dodge to the right plays the right slip
        var right = rig.GlobalBasis.X.Normalized(); right.Y = 0f;
        bool dodged = P.Movement.StartDodge(right.Normalized());
        bool rSlip = false;
        for (int i = 0; i < 12; i++) { await Frame(); rSlip |= rig.Clip == "HR_mv_dodge_R"; }
        Check(dodged && rSlip, "human a dodge to the side plays that side's dodge clip", $"started={dodged} right slip={rSlip} clip='{rig.Clip}'", "human");
        await Frames(30);

        // a blow from the left plays the left flinch
        var src = new Node3D { Name = "TestBlowSource" };
        P.GetParent().AddChild(src);
        src.GlobalPosition = P.GlobalPosition - rig.GlobalBasis.X.Normalized() * 2f;
        float hp = P.Health.Current;
        P.Health.Damage(1f, src);
        await Frames(3);
        string hit = rig.HitClip;
        src.QueueFree();
        P.Health.SetCurrent(hp);
        Check(hit == "HR_hit_L", "human a blow from the left plays the left hit react", $"hit='{hit}'", "human");
        await Frames(30);

        // crouched still: the crouch clip
        P.DebugCrouch(true); await Frames(15);
        string crouchClip = rig.Clip;
        P.DebugCrouch(false); await Frames(15);
        Check(crouchClip == "HR_loco_crouch", "human crouching still plays the crouch clip", $"clip='{crouchClip}'", "human");

        // the stone: the flash pose, then the rig stops and the statue tips over
        Petrify.Stone(P, false, rig, P.Cam);
        bool flash = false;
        for (int i = 0; i < 10; i++) { await Frame(); flash |= rig.Clip == "HR_ST_petrify"; }
        await Frames(70);
        bool frozen = rig.Frozen;
        float tipDeg = Mathf.RadToDeg(-rig.Rotation.X);
        Petrify.Restore(P, rig);
        await Frames(10);
        Check(flash && frozen && tipDeg > Remiris.Shared.Constants.StoneTippedDegrees * 0.6f && !rig.Frozen,
            "human turning to stone strikes the flash pose, holds it, and the statue tips over (flesh again moves)",
            $"flash={flash} frozen={frozen} tipped={tipDeg:0}deg unfrozen={!rig.Frozen}", "human");
        await Frames(20);

        // detail pass (12/13): the player's head is one sculpted mesh (skull, nose, ears, eyes, brows, hair), not the old pieces
        int headMeshes = P.Rig.Head.GetChildren().OfType<MeshInstance3D>().Count();
        var sculpt = P.Rig.Head.GetNodeOrNull<MeshInstance3D>("SculptHead");
        Check(!SculptHead.On || (sculpt != null && headMeshes <= 4 && sculpt.Mesh.GetFaces().Length / 3 > 4000),
            "human the player's head is one sculpted mesh (face, ears, eyes, brows and hair in one), with at most a few style pieces beside it",
            $"sculpt={(sculpt != null)} head meshes={headMeshes} tris={(sculpt?.Mesh.GetFaces().Length ?? 0) / 3}", "human");

        // the Flame armor on the player's own body, on every proportion set (12/13: --player-flame)
        var holder = new Node3D { Name = "FlameFitTest" };
        P.GetParent().AddChild(holder);
        string fits = "";
        bool allFit = true;
        foreach (var (shape, suit) in new[] { (BodyShape.Sturdy, "vale"), (BodyShape.Heavy, "bulwark"), (BodyShape.Athletic, "scout") })
        {
            var b = HumanRig.MakePlayerBody(holder, shape, true, suit);
            var sb = b.Skinned;
            bool ok = sb != null && sb.GlowSurface >= 0 && sb.Skeleton?.GetBoneCount() == 25
                      && (sb.ShirtMaterial as BaseMaterial3D)?.AlbedoColor.Luminance < 0.3f;   // dark underlayer, not linen
            allFit &= ok;
            fits += $"{shape.Id}/{suit}:{(ok ? "ok" : $"glow={sb?.GlowSurface} shirt={(sb?.ShirtMaterial as BaseMaterial3D)?.AlbedoColor}")} ";
        }
        holder.QueueFree();
        Check(allFit, "human the Flame armor builds on the player's own rigged body for every proportion set (lit seams, 25 bones, the suit's underlayer instead of linen)",
            fits, "human");

        // 12/13: the companions and key NPCs wear the rigged body too, each in their own build, with a sculpted head,
        // still in two or three draws (shirt, vertex colours, no glow), and their silhouettes differ
        var castHold = new Node3D { Name = "CastFitTest" };
        P.GetParent().AddChild(castHold);
        string castLog = ""; bool castOk = true;
        var shapes = new HashSet<string>(); var verts = new HashSet<int>();
        foreach (var id in new[] { "Wade", "Katrina", "Saiya", "Kaelin", "Rhen", "Lirael", "Irena", "Sergeant Holm", "Dame Ysra Vale" })
        {
            var look = HumanRig.CastLook(id);
            var r = HumanRig.MakeNpc(castHold, HumanRig.CastHeight(id, 1.76f), look);
            var sb = r.Skinned;
            bool ok = look?.Cast != null && sb != null && sb.Skeleton?.GetBoneCount() == 25 && sb.Mesh.Mesh.GetSurfaceCount() <= 3
                      && (!SculptHead.On || r.Head.GetNodeOrNull<MeshInstance3D>("SculptHead") != null);
            if (sb != null) { shapes.Add(sb.Shape.Id); verts.Add(sb.VertexCount); }
            castOk &= ok;
            castLog += $"{look?.Cast}:{(ok ? sb.Shape.Id : "FAIL")} ";
        }
        // the companion's body follows who it fights as (it used to stay Kaelin's under another name)
        var comp = new Remiris.Story.Companion { Name = "CompBodyTest" };
        castHold.AddChild(comp);
        HumanRig.MakeNpc(comp, 1.62f, HumanRig.CastLook("kaelin"));
        comp.Who = "wade";
        await Frames(2);
        var compRig = comp.GetChildren().OfType<HumanRig>().FirstOrDefault(h => !h.IsQueuedForDeletion());
        bool follows = compRig?.Skinned?.Shape.Id == "wade";
        castHold.QueueFree();
        Check(castOk && shapes.Count == 9 && verts.Count >= 8 && follows,
            "human the companions and key NPCs wear the rigged body in their own build and outfit (nine builds, a sculpted head, at most 3 surfaces), and a companion's body follows who it is",
            $"{castLog} builds={shapes.Count} distinct meshes={verts.Count} companion as wade={compRig?.Skinned?.Shape.Id}", "human");
    }
}
