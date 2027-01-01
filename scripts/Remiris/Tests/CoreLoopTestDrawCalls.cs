using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 draw-call pass (12/04, DRAFT): the world batcher merges static blocks per chunk and material, keeps the
/// sources for gameplay, gives a moved or hidden block back its own drawing, and carries Breakable tints through its
/// shared pass; the shadow LOD keeps full shadows for the nearest foes only.</summary>
public partial class CoreLoopTest
{
    async Task DrawCallTests()
    {
        const string T = "drawcalls";
        var root = new Node3D { Name = "BatchTestLevel" };
        AddChild(root);
        try
        {
            var red = new StandardMaterial3D { AlbedoColor = new Color(0.8f, 0.2f, 0.2f) };
            var blue = new StandardMaterial3D { AlbedoColor = new Color(0.2f, 0.3f, 0.9f) };
            var boxes = new CsgBox3D[12];
            for (int i = 0; i < boxes.Length; i++)
            {
                boxes[i] = new CsgBox3D { Name = "Block_" + i, Size = new Vector3(2, 2, 2), Material = i % 2 == 0 ? red : blue, Position = new Vector3(1000f + i * 3f, 0f, 1000f), UseCollision = true };
                root.AddChild(boxes[i]);
            }
            var tinted = boxes[3];
            var overlay = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(1, 1, 1, 0) };
            tinted.MaterialOverlay = overlay;
            var scripted = new Node3D { Name = "Door" };
            var gd = new GDScript { SourceCode = "extends Node3D\n" }; gd.Reload();
            scripted.SetScript(gd);   // any script: a scripted object (a door, a pickup) keeps its own look
            root.AddChild(scripted);
            var door = new CsgBox3D { Name = "Leaf", Size = Vector3.One, Position = new Vector3(1000f, 0f, 1010f) };
            scripted.AddChild(door);
            await Frames(3);
            var b = WorldBatcher.Attach(root);
            await Frames(5);
            int merged = b.GetChildren().OfType<MeshInstance3D>().Count();
            var near = b.GetChildren().OfType<MeshInstance3D>().FirstOrDefault(m => m.Name.ToString().StartsWith("Near_"));
            int surfaces = near?.Mesh?.GetSurfaceCount() ?? 0;
            bool srcOff = boxes.All(x => x.Layers == 0 && x.IsVisibleInTree());
            Check(b.Sources == 12 && srcOff && door.Layers != 0 && near != null && surfaces <= 2 && b.FarMeshes >= 1,
                "draw calls: twelve static blocks in two colours merge into one chunk mesh of at most two surfaces (plus a far copy); the blocks stay in the tree for gameplay and a scripted object's block is left alone",
                $"sources={b.Sources} merged={merged} nearSurfaces={surfaces} far={b.FarMeshes} srcOff={srcOff} door={door.Layers}", T);

            // a Breakable tint shows through the shared pass
            overlay.AlbedoColor = new Color(0.1f, 0.18f, 0.3f, 0.35f);
            await Frames(5);
            var shown = b.TintShown(overlay);
            Check(Mathf.Abs(shown.A - 0.35f) < 0.02f && b.Sources == 12,
                "draw calls: a merged Breakable's tint (wet, frost, fire) is drawn by the chunk's tint pass without unmerging it", $"shown={shown}", T);

            // v10 perf: burnable proxy pieces (toon colours with a Breakable tint) share a palette surface, with the tint pass
            if (ResourceLoader.Exists(Remiris.Art.ProxyArt.ToonShaderPath))
            {
                var toonRoot = new Node3D { Name = "BatchToonLevel" };
                AddChild(toonRoot);
                var sh = GD.Load<Shader>(Remiris.Art.ProxyArt.ToonShaderPath);
                var cols = new[] { new Color(0.6f, 0.5f, 0.4f), new Color(0.3f, 0.3f, 0.35f), new Color(0.5f, 0.2f, 0.1f), new Color(0.7f, 0.7f, 0.6f) };
                var burnOv = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0.1f, 0.05f, 0f, 0.5f) };
                for (int i = 0; i < 8; i++)
                {
                    var m = new ShaderMaterial { Shader = sh }; m.SetShaderParameter("albedo", cols[i % 4]); m.SetShaderParameter("shade", cols[i % 4].Darkened(0.5f));
                    var mi = new MeshInstance3D { Name = "House_" + i, Mesh = new BoxMesh { Size = new Vector3(2, 2, 2) }, MaterialOverride = m, Position = new Vector3(2000f + i * 3f, 0f, 2000f) };
                    if (i < 6) mi.MaterialOverlay = burnOv;   // six burnable, two not
                    toonRoot.AddChild(mi);
                }
                await Frames(3);
                var tb = WorldBatcher.Attach(toonRoot);
                await Frames(5);
                var tn = tb.GetChildren().OfType<MeshInstance3D>().FirstOrDefault(m => m.Name.ToString().StartsWith("Near_"));
                int ts = tn?.Mesh?.GetSurfaceCount() ?? 0;
                bool pass = false; float tintSlot = 0f;
                for (int q = 0; q < ts; q++)
                {
                    if (tn.Mesh.SurfaceGetMaterial(q) is ShaderMaterial pm && pm.NextPass != null) pass = true;
                    var arr = tn.Mesh.Arrays(q);
                    if (arr[(int)Mesh.ArrayType.TexUV2].VariantType != Variant.Type.Nil) foreach (var uv in arr[(int)Mesh.ArrayType.TexUV2].AsVector2Array()) tintSlot = Mathf.Max(tintSlot, uv.Y);
                }
                var tshown = tb.TintShown(burnOv);
                Check(tn != null && ts == 2 && pass && tintSlot >= 1f && Mathf.Abs(tshown.A - 0.5f) < 0.02f,
                    "draw calls: burnable proxy pieces in four colours share one palette surface with the burn tint pass (and the unburnable ones another): two draws, not eight",
                    $"surfaces={ts} tintPass={pass} tintSlot={tintSlot} tint={tshown}", T);
                toonRoot.QueueFree();
            }

            // 12/16: the whole level hidden and shown again (the open world while the player is in a pocket place) keeps
            // every block merged: the merged copies hide with the level
            int src0 = b.Sources, reb0 = b.Rebuilds;
            root.Visible = false; await Frames(3); root.Visible = true; await Frames(3);
            Check(b.Sources == src0 && b.Rebuilds == reb0, "draw calls: hiding and showing the whole level keeps its blocks merged (no rebuild)",
                $"sources {src0}->{b.Sources} rebuilds+{b.Rebuilds - reb0}", T);

            // a block that moves or hides draws itself again and the chunk is rebuilt without it
            int rebuilds = b.Rebuilds;
            boxes[5].Position += Vector3.Up * 2f;
            boxes[7].Visible = false;
            await Frames(4);
            Check(boxes[5].Layers != 0 && b.Sources == 10 && b.Rebuilds > rebuilds,
                "draw calls: a block that moves or is hidden leaves the batch and draws itself; its chunk is rebuilt", $"moved={boxes[5].Layers} sources={b.Sources} rebuilds={b.Rebuilds - rebuilds}", T);

            // collision is untouched
            var hit = root.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(new Vector3(1000f, 5f, 1000f), new Vector3(1000f, -5f, 1000f)));
            Check(hit.Count > 0, "draw calls: merged blocks keep their own collision", $"hit={hit.Count}", T);
        }
        finally
        {
            root.QueueFree();
            await Frames(2);
        }
    }
}
