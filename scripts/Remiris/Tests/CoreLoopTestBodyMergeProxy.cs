using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 draw-call pass 2 (12/04, DRAFT): proxy bodies merge too. The art models are rigid mesh nodes moved by
/// node tracks (no skin), one draw per primitive: a captain is about 60. Each mesh node becomes a bone; toon band
/// colours share one surface through the toon palette; grips (weapons) and emissive parts keep their own.
/// Needs the proxy art (tools/fetch_proxy_art.sh); in a rendered run it saves user://proxymerge_on|off.png.</summary>
public partial class CoreLoopTest
{
    async Task BodyMergeProxyTests()
    {
        const string T = "bodymerge";
        if (!ProxyArt.On) { Check(true, "body merge (proxies): no proxy art unpacked, skipped", "", T); return; }
        var holder = new Node3D { Name = "ProxyMergeYard", Position = new Vector3(-1500f, 0f, -1700f) };
        AddChild(holder);
        try
        {
            var cap = EnemyAI.Spawn(holder, "thrall_warden", holder.GlobalPosition, 0f);
            cap.WardenId = "ysgar";
            ProxyFoe.DressCaptain(cap);
            var beh = EnemyAI.Spawn(holder, "wl_trench_behemoth", holder.GlobalPosition + new Vector3(0f, 0f, -40f), 0f, tag: "eco:trench_behemoth");
            var whale = LivingBodies.Animal("sky_whale");
            if (whale != null) { holder.AddChild(whale); whale.GlobalPosition = holder.GlobalPosition + new Vector3(-30f, 8f, -40f); }
            foreach (var e in new[] { cap, beh }) { e.SetPhysicsProcess(false); e.Freeze = true; }
            await Frames(90);
            var look = cap.GetNodeOrNull<Node3D>(ProxyArt.LookName);
            var bm = BodyMerge.I;
            int pieces = look?.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Count(m => !m.IsInGroup("merged_body")) ?? 0;
            int prims = look?.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => !m.IsInGroup("merged_body")).Sum(m => m.Mesh?.GetSurfaceCount() ?? 0) ?? 0;
            int drawsNow = look?.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => m.Layers != 0 && m.IsVisibleInTree()).Sum(m => m.Mesh?.GetSurfaceCount() ?? 0) ?? 0;
            bool gripsAlone = look?.FindChildren("*Grip*", "Node3D", true, false).All(g => g.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().All(m => m.Layers != 0)) ?? false;
            if (!BodyMerge.Off)
                Check(look != null && bm != null && bm.IsMerged(look) && drawsNow * 3 < prims && gripsAlone,
                    "body merge (proxies): a captain's model (rigid mesh nodes on node tracks) draws as one skinned mesh with a toon palette; weapons on the grips draw themselves",
                    $"pieces={pieces} primitives={prims} drawn now={drawsNow} grips alone={gripsAlone}", T);

            if (DisplayServer.GetName() != "headless")
            {
                var cam = new Camera3D { Name = "ProxyMergeCam", Current = true, Fov = 50f };
                holder.AddChild(cam);
                cam.GlobalPosition = holder.GlobalPosition + new Vector3(2.2f, 1.6f, 3.4f);
                cam.LookAt(holder.GlobalPosition + new Vector3(0f, 1.1f, 0f));
                var sun = new DirectionalLight3D { ShadowEnabled = true, LightColor = new Color("#F0A070"), RotationDegrees = new Vector3(-35f, 150f, 0f) };
                holder.AddChild(sun);
                foreach (var e in new Node3D[] { cap, beh, whale }) { if (e == null) continue; if (e.GetNodeOrNull<Node3D>(ProxyArt.LookName) is { } l) foreach (var ap in l.FindChildren("*", "AnimationPlayer", true, false).OfType<AnimationPlayer>()) { ap.Seek(0.4, true); } e.ProcessMode = ProcessModeEnum.Disabled; }   // the same frozen pose in both runs
                await Frames(8);
                GetViewport().GetTexture().GetImage().SavePng("user://proxymerge_" + (BodyMerge.Off ? "off" : "on") + ".png");
                cam.GlobalPosition = holder.GlobalPosition + new Vector3(30f, 14f, -5f);
                cam.GlobalPosition = holder.GlobalPosition + new Vector3(10f, 25f, 25f);
                cam.LookAt(holder.GlobalPosition + new Vector3(-12f, 4f, -40f));
                cam.Far = 400f;
                await Frames(8);
                GetViewport().GetTexture().GetImage().SavePng("user://proxymerge_behemoth_" + (BodyMerge.Off ? "off" : "on") + ".png");
                foreach (var e in new Node3D[] { cap, beh, whale }) if (e != null) e.ProcessMode = ProcessModeEnum.Inherit;
            }

            if (!BodyMerge.Off)
            {
                string Line(Node3D n) => n == null ? "none" : $"{n.GetParent()?.Name}/{n.Name}: {n.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => !m.IsInGroup("merged_body")).Sum(m => m.Mesh?.GetSurfaceCount() ?? 0)} primitives -> {n.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => m.Layers != 0 && m.IsVisibleInTree()).Sum(m => m.Mesh?.GetSurfaceCount() ?? 0)} draws";
                var bl = beh.GetNodeOrNull<Node3D>(ProxyArt.LookName);
                Check(bl != null && bm.IsMerged(bl) && (whale == null || bm.IsMerged(whale)),
                    "body merge (proxies): the trench behemoth (a fighting creature) and the sky whale (a living-world body) merge too",
                    Line(bl) + "; " + Line(whale), T);
            }

            // the clips still move it: a bone follows its animated node
            var anyPiece = look?.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().FirstOrDefault(m => m.Layers == 0 && !m.IsInGroup("merged_body"));
            if (!BodyMerge.Off && anyPiece != null)
            {
                var b0 = bm.BoneOf(look, anyPiece) ?? default;
                ProxyFoe.PlayCaptain(cap, "challenge");
                await Frames(30);
                var b1 = bm.BoneOf(look, anyPiece) ?? default;
                Check(!b0.IsEqualApprox(b1), "body merge (proxies): the captain's clip moves the merged pieces", $"moved={(b1.Origin - b0.Origin).Length():0.000}", T);
            }

        }
        finally
        {
            holder.QueueFree();
            await Frames(2);
        }
    }
}
