using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 draw-call pass 2 (12/04, DRAFT): body merge. A greybox body's rigid pieces draw as one skinned mesh per
/// material; each piece is a bone that follows the piece's live transform, so poses, hand swaps, armour and state
/// looks keep working. In a rendered run it also saves user://bodymerge_on.png (or _off with --no-body-merge).</summary>
public partial class CoreLoopTest
{
    async Task BodyMergeTests()
    {
        const string T = "bodymerge";
        var holder = new Node3D { Name = "BodyMergeYard", Position = new Vector3(-1500f, 0f, -1500f) };
        AddChild(holder);
        try
        {
            var rig = HumanRig.MakeNpc(holder, 1.8f, new HumanRig.Look());
            var foe = EnemyAI.Spawn(holder, "thrall_hulk", holder.GlobalPosition + new Vector3(2.5f, 0f, 0f), 0f);
            foe.SetPhysicsProcess(false); foe.Freeze = true;
            await Frames(75);   // foes are picked up within half a second, merged 0.4 s later
            await MergeShot(holder, rig, foe);
            if (BodyMerge.Off) { Check(true, "body merge: off by switch (picture only)", "", T); return; }
            var bm = BodyMerge.I;
            int pieces = rig.FindChildren("*", "MeshInstance3D", true, false).Count(n => n is MeshInstance3D m && !m.IsInGroup("merged_body"));
            int surf = bm?.SurfacesOf(rig) ?? 0;
            bool off = rig.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => !m.IsInGroup("merged_body")).All(m => m.Layers == 0);
            Check(bm != null && bm.IsMerged(rig) && surf > 0 && surf <= 2 && off,
                "body merge: a townsperson's 25 rig pieces draw as one skinned mesh: plain colours share one palette surface; the pieces stay in the tree on no layer",
                $"pieces={pieces} merged={bm?.PiecesOf(rig)} surfaces={surf} piecesOff={off}", T);

            Node3D fbody = foe.GetNodeOrNull<Node3D>(Remiris.Art.ProxyArt.LookName) is { } fl && bm.IsMerged(fl) ? fl : foe;   // with the proxy art the greybox is hidden and its model merges instead
            int fsurf = bm?.SurfacesOf(fbody) ?? 0, fpieces = bm?.PiecesOf(fbody) ?? 0;
            var named = foe.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()
                .Where(m => { for (Node n = m; n != foe; n = n.GetParent()) { var s = n.Name.ToString(); if (s.StartsWith("weak_") || s.StartsWith("frost_") || s.StartsWith("dry_crust_") || s.StartsWith("broken") || s.StartsWith("rubble")) return true; } return false; }).ToList();
            Check(bm != null && bm.IsMerged(fbody) && fsurf < fpieces && named.All(m => m.Layers != 0),
                "body merge: a greybox Hulk merges too, and its named state nodes (weak_, frost_, dry_crust_, broken, rubble) stay separate for BeastLook",
                $"foe ({fbody.Name}) pieces={fpieces} surfaces={fsurf} named={named.Count}", T);

            // the arm moves with the rig's own pose: its bone follows (v10 perf: placed from the rig's managed joint mirror)
            var arm = rig.ElbowR.GetChildren().OfType<MeshInstance3D>().First();
            var before = bm.BoneOf(rig, arm) ?? Transform3D.Identity;
            rig.Guarding = true;
            await Frames(30);   // a body no camera sees poses every 8th frame
            var after = bm.BoneOf(rig, arm) ?? Transform3D.Identity;
            var want = rig.GlobalTransform.AffineInverse() * arm.GlobalTransform * (bm.RestOf(rig, arm) ?? Transform3D.Identity).AffineInverse();
            Check((after.Origin - before.Origin).Length() > 0.05f && (after.Origin - want.Origin).Length() < 0.01f && arm.Layers == 0,
                "body merge: a piece's bone takes the piece's live pose (the rig's poses drive the merged mesh, from its joint mirror)",
                $"moved={(after.Origin - before.Origin).Length():0.000} off={(after.Origin - want.Origin).Length():0.0000}", T);
            rig.Guarding = false;

            // a joint turned by other code (outside the rig's pose): the mirror check catches it and the bone follows
            rig.SetProcess(false);
            int fell = bm.LiveFallbacks;
            rig.ElbowR.RotationDegrees += new Vector3(-70f, 0f, 0f);
            float off2 = 1f;
            for (int i = 0; i < 300 && off2 > 0.01f; i++)
            {
                await Frame();
                var got = bm.BoneOf(rig, arm) ?? Transform3D.Identity;
                var w2 = rig.GlobalTransform.AffineInverse() * arm.GlobalTransform * (bm.RestOf(rig, arm) ?? Transform3D.Identity).AffineInverse();
                off2 = (got.Origin - w2.Origin).Length();
            }
            Check(off2 <= 0.01f,
                "body merge: a joint turned outside the rig's own pose is caught by the mirror check, and the merged arm follows it",
                $"off={off2:0.0000} fallbacks {fell}->{bm.LiveFallbacks}", T);
            rig.SetProcess(true);

            // a piece hidden: its bone collapses; shown again: back
            var hair = rig.Head.GetChildren().OfType<MeshInstance3D>().Last();
            hair.Visible = false;
            await Frames(2);
            var hid = bm.BoneOf(rig, hair) ?? Transform3D.Identity;
            hair.Visible = true;
            await Frames(2);
            var shown = bm.BoneOf(rig, hair) ?? new Transform3D();
            Check(hid.Basis.Determinant() == 0f && shown.Basis.Determinant() > 0.5f,
                "body merge: hiding a piece (a state look, a hat off) hides it in the merged mesh at once, and showing brings it back",
                $"hidden det={hid.Basis.Determinant()} shown det={shown.Basis.Determinant():0.00}", T);

            // armour worn: a new piece draws itself, then joins on the next rescan; stripped: drawn by itself never again, rebuilt
            int rebuilds = bm.Rebuilds;
            var plate = new MeshInstance3D { Name = "armour_Chest", Mesh = new BoxMesh { Size = new Vector3(0.4f, 0.3f, 0.25f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.5f, 0.5f, 0.55f), Metallic = 0.7f } };
            rig.Chest.AddChild(plate);
            await Frames(3);
            bool drawsAlone = plate.Layers != 0;
            for (int i = 0; i < 180 && bm.BoneOf(rig, plate) == null; i++) await Frame();
            bool joined = bm.BoneOf(rig, plate) != null && plate.Layers == 0;
            plate.QueueFree();
            await Frames(3);
            for (int i = 0; i < 120 && bm.Rebuilds < rebuilds + 2; i++) await Frame();
            Check(drawsAlone && joined && bm.Rebuilds >= rebuilds + 2 && bm.IsMerged(rig),
                "body merge: armour put on draws at once and joins the merged body on the next rescan; taken off, the body is rebuilt without it",
                $"alone={drawsAlone} joined={joined} rebuilds={bm.Rebuilds - rebuilds}", T);

            // a hand swap: a prop moved from one hand to the other draws itself (its old bone collapses)
            var prop = rig.HandR.GetChildren().OfType<MeshInstance3D>().First();
            int r2 = bm.Rebuilds;
            rig.Adopt(prop, rig.HandL);
            await Frames(2);
            Check(prop.Layers != 0 && bm.BoneOf(rig, prop) == null,
                "body merge: a piece moved to the other hand leaves the merge and draws itself straight away (then rejoins)",
                $"layers={prop.Layers}", T);
            for (int i = 0; i < 200 && bm.BoneOf(rig, prop) == null; i++) await Frame();
            Check(bm.BoneOf(rig, prop) != null && bm.Rebuilds > r2, "body merge: ... and it rejoins the merge in its new hand", $"rebuilds={bm.Rebuilds - r2}", T);

            // a material change (BodyCondition tint, the toon pass): the piece draws itself until the rebuild
            var shin = rig.KneeL.GetChildren().OfType<MeshInstance3D>().First();
            shin.MaterialOverride = new StandardMaterial3D { AlbedoColor = Colors.Red };
            for (int i = 0; i < 120 && shin.Layers == 0; i++) await Frame();   // v10 perf: a body no camera sees checks 3 pieces every 8th frame (38 pieces: ~100 frames); near a camera, every 2nd
            bool alone = shin.Layers != 0;
            for (int i = 0; i < 150 && bm.BoneOf(rig, shin) == null; i++) await Frame();
            Check(alone && bm.BoneOf(rig, shin) != null && bm.SurfacesOf(rig) == surf,
                "body merge: a piece given a new material draws itself soon (out of view: within two seconds), then rejoins with its new colour in the palette",
                $"alone={alone} surfaces={bm.SurfacesOf(rig)} (was {surf})", T);

            // a colour changed in place (a wound's glow, a condition tint) is rewritten into the palette; made transparent, the pieces leave
            var skinMat = (StandardMaterial3D)rig.Head.GetChildren().OfType<MeshInstance3D>().First().MaterialOverride;
            var pal = bm.PaletteOf(rig);
            int slot = pal?.SlotIndex(skinMat) ?? -1;
            skinMat.AlbedoColor = new Color(0.2f, 0.9f, 0.3f);
            await Frames(30);
            var row = pal?.Row(slot) ?? default;
            Check(slot >= 0 && Mathf.Abs(row.G - 0.9f) < 0.01f,
                "body merge: a material's colour changed at run time shows on the merged body (its palette row is rewritten)", $"slot={slot} row={row}", T);
            int r3 = bm.Rebuilds;
            skinMat.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
            skinMat.AlbedoColor = new Color(1f, 1f, 1f, 0.3f);
            var headPiece = rig.Head.GetChildren().OfType<MeshInstance3D>().First();
            // Rebuilds counts every body in the scene: wait for this rig's own rebuild (the head piece back on a layer), not any rebuild
            for (int i = 0; i < 120 && (bm.Rebuilds == r3 || headPiece.Layers == 0); i++) await Frame();
            await Frames(2);
            Check(bm.Rebuilds > r3 && headPiece.Layers != 0 && bm.IsMerged(rig),
                "body merge: a body colour made see-through (a fade-out) takes its pieces out of the merge so they fade", $"rebuilds={bm.Rebuilds - r3} headLayers={headPiece.Layers}", T);

            // 12/13 (crash bot, reloads): a body taken out of the tree is not posed or polled until the sweep drops it
            var count = new TransformErrorCount();
            OS.AddLogger(count);
            holder.RemoveChild(rig);
            await Frames(6);
            OS.RemoveLogger(count);
            bool quiet = count.Errors == 0;
            holder.AddChild(rig);
            Check(quiet, "body merge: a body taken out of the tree (a scene reload) is skipped until the sweep drops it, with no out-of-tree transform errors",
                $"errors={count.Errors}", T);
        }
        finally
        {
            holder.QueueFree();
            await Frames(2);
        }
    }

    /// <summary>In a rendered run: a picture of the yard to compare with a --no-body-merge run.</summary>
    async Task MergeShot(Node3D holder, HumanRig rig, EnemyAI foe)
    {
        if (DisplayServer.GetName() == "headless") return;
        var cam = new Camera3D { Name = "BodyMergeCam", Current = true };
        holder.AddChild(cam);
        cam.GlobalPosition = holder.GlobalPosition + new Vector3(1.2f, 1.5f, 4.6f);
        cam.LookAt(holder.GlobalPosition + new Vector3(1.2f, 1.0f, 0f));
        var sun = new DirectionalLight3D { ShadowEnabled = true, RotationDegrees = new Vector3(-50f, 30f, 0f) };
        holder.AddChild(sun);
        var floor = new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(12f, 12f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.5f, 0.5f, 0.45f) } };
        holder.AddChild(floor);
        rig.SetProcess(false); foe.SetProcess(false);
        await Frames(8);
        GetViewport().GetTexture().GetImage().SavePng("user://bodymerge_" + (BodyMerge.Off ? "off" : "on") + ".png");
        rig.SetProcess(true);
    }
}

/// <summary>Counts engine "not inside tree" transform errors while a test watches (12/13).</summary>
public partial class TransformErrorCount : Logger
{
    public int Errors;
    public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)
    {
        if (function.Contains("global_transform") || code.Contains("is_inside_tree")) Errors++;
    }
}
