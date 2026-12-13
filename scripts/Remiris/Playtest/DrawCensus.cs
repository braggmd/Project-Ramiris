using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Godot;

namespace Remiris.Playtest;

/// <summary>v9 draw-call pass (12/04): a census of what the current scene draws. `-- --draw-census` (with any
/// level) prints, a few seconds after the scene loads, every visible geometry node grouped by kind and by name stem
/// (digits and ids stripped), with its surface count (each surface is a draw, twice with shadows), how many sit
/// within 120 m of the player, and how many cast shadows. Used to find what to merge. Dev only.</summary>
public partial class DrawCensus : Node
{
    public static bool Wanted() => OS.GetCmdlineUserArgs().Contains("--draw-census");

    double _t;
    bool _done;

    public override void _Process(double delta)
    {
        if (_done) return;
        _t += delta;
        if (_t < (float.TryParse(PlaytestLog.Arg("--census-after=") ?? "", out var s) ? s : 6f)) return;
        _done = true;
        var only = PlaytestLog.Arg("--census-root=");
        GD.Print(Report(only != null ? GetTree().Root.FindChild(only, true, false) : GetTree().Root));
        if (OS.GetCmdlineUserArgs().Contains("--flair-load")) { _ = FlairLoad(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--draw-bisect")) { _ = Bisect(); return; }
        if (Remiris.World.WorldBatcher.Last is { } wb && IsInstanceValid(wb)) GD.Print("[census] batch skipped/lost: " + string.Join(", ", wb.Skipped.OrderByDescending(kv => kv.Value).Take(20).Select(kv => $"{kv.Key} {kv.Value}")));
        if (OS.GetCmdlineUserArgs().Contains("--census-quit")) GetTree().Quit();
    }

    static long Draws(Viewport v) => (long)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);   // all views and passes (the per-view counters stall on the compatibility renderer)

    /// <summary>`--draw-bisect`: hides each top-level part of the scene (and of the autoloads) in turn and prints how many
    /// draw calls (visible + shadow, main view) it was worth.</summary>
    async System.Threading.Tasks.Task Bisect()
    {
        var tree = GetTree(); var vp = tree.Root;
        async System.Threading.Tasks.Task<long> Settle() { for (int i = 0; i < 2; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame); return Draws(vp); }
        long baseD = await Settle();
        GD.Print($"[bisect] main view: {baseD} draws (visible {RenderingServer.ViewportGetRenderInfo(vp.GetViewportRid(), RenderingServer.ViewportRenderInfoType.Visible, RenderingServer.ViewportRenderInfo.DrawCallsInFrame)}, shadow {RenderingServer.ViewportGetRenderInfo(vp.GetViewportRid(), RenderingServer.ViewportRenderInfoType.Shadow, RenderingServer.ViewportRenderInfo.DrawCallsInFrame)})");
        foreach (var l in tree.Root.FindChildren("*", "DirectionalLight3D", true, false).OfType<DirectionalLight3D>()) GD.Print($"[bisect] sun {l.GetPath()} shadow={l.ShadowEnabled} mode={l.DirectionalShadowMode} dist={l.DirectionalShadowMaxDistance} visible={l.IsVisibleInTree()}");
        var parts = new List<Node3D>();
        foreach (var c in tree.CurrentScene.GetChildren()) if (c is Node3D n && n.Visible && !n.IsInGroup("enemy")) parts.Add(n);
        foreach (var c in tree.Root.GetChildren()) if (c != tree.CurrentScene) foreach (var cc in c.GetChildren()) if (cc is Node3D n && n.Visible) parts.Add(n);
        if (OS.GetCmdlineUserArgs().Contains("--bisect-deep")) foreach (var kit in parts.ToList()) if (kit.GetChildCount() > 40) foreach (var c in kit.GetChildren()) if (c is Node3D n && n.Visible) parts.Add(n);   // big kits: their children too
        var rows = new List<(long d, string name)>();
        {   // every foe at once
            var foes = tree.GetNodesInGroup("enemy").OfType<Node3D>().Where(f => f.Visible).ToList();
            baseD = await Settle();
            foreach (var f in foes) f.Visible = false;
            long d = await Settle();
            foreach (var f in foes) if (IsInstanceValid(f)) f.Visible = true;
            GD.Print($"[bisect] {baseD - d,6}  ALL {foes.Count} FOES");
        }
        foreach (var n in parts)
        {
            if (!IsInstanceValid(n)) continue;
            baseD = await Settle();
            n.Visible = false;
            long d = await Settle();
            n.Visible = true;
            rows.Add((baseD - d, n.GetPath().ToString().Replace("/root/", ""))); if (baseD - d != 0) GD.Print($"[bisect] {baseD - d,6}  {rows[^1].name}");
        }
        foreach (var r in rows.OrderByDescending(r => r.d).Take(30)) GD.Print($"[bisect] {r.d,6}  {r.name}");
        tree.Quit();
    }

    public static string Stem(Node n)
    {
        var name = n.Name.ToString();
        var sb = new StringBuilder();
        foreach (var c in name) { if (char.IsDigit(c)) { if (sb.Length == 0 || sb[^1] != '#') sb.Append('#'); } else sb.Append(c); }
        var p = n.GetParent();
        return (p != null ? p.Name.ToString().Split('_')[0] + "/" : "") + sb;
    }

    public static string Report(Node root)
    {
        if (root == null) return "[census] no scene";
        var player = root.GetTree().Root.FindChildren("*", "PlayerController", true, false).OfType<Node3D>().FirstOrDefault();
        var at = player?.GlobalPosition ?? Vector3.Zero;
        var rows = new Dictionary<string, (int nodes, int surfaces, int near, int shadow, int instances)>();
        int totalNodes = 0, totalSurf = 0, nearSurf = 0;
        foreach (var n in root.FindChildren("*", "GeometryInstance3D", true, false))
        {
            if (n is not GeometryInstance3D g || !g.IsVisibleInTree() || g.Layers == 0) continue;   // layers 0: drawn by a merged batch instead
            int surf = 1, inst = 1;
            string kind = g.GetClass();
            if (g is MeshInstance3D mi) surf = mi.Mesh?.GetSurfaceCount() ?? 0;
            else if (g is MultiMeshInstance3D mm) { surf = mm.Multimesh?.Mesh?.GetSurfaceCount() ?? 0; inst = mm.Multimesh?.VisibleInstanceCount is int v && v >= 0 ? v : mm.Multimesh?.InstanceCount ?? 0; }
            if (surf == 0) continue;
            bool near = g.GlobalPosition.DistanceTo(at) <= 120f;
            bool shadow = g.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off;
            string key = kind + "  " + Stem(g);
            var r = rows.GetValueOrDefault(key);
            rows[key] = (r.nodes + 1, r.surfaces + surf, r.near + (near ? surf : 0), r.shadow + (shadow ? surf : 0), r.instances + inst);
            totalNodes++; totalSurf += surf; if (near) nearSurf += surf;
        }
        var o = new StringBuilder($"[census] {totalNodes} geometry nodes, {totalSurf} surfaces, {nearSurf} within 120 m of the player\n");
        foreach (var kv in rows.OrderByDescending(kv => kv.Value.surfaces).Take(45))
            o.Append($"[census] {kv.Value.surfaces,6} surf {kv.Value.near,6} near {kv.Value.shadow,6} shadow {kv.Value.nodes,5} nodes {kv.Value.instances,7} inst  {kv.Key}\n");
        return o.ToString();
    }
}
