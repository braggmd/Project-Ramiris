using System.Collections.Generic;
using Godot;
using Remiris.Core;

namespace Remiris.AI;

/// <summary>v5.6 city-centre dressing from the sketch (decor only - no collision, so navigation is unchanged): shopfronts on
/// the ring wall, the inner guild rooms re-signed (Pharmacy, Bar &amp; Hotel, Watch HQ, Public Affairs, Residences), three
/// alley mouths (side streets) and a small park. The six ring exits stay the main paths; Lumen Ring / Citadel Spine names kept.
/// Built once per plaza load; stays for the run (the attack happens in the same streets).</summary>
public static class FestivalDressing
{
    public static readonly List<string> Signs = new();
    static Vector3 P(float r, float deg) { float a = Mathf.DegToRad(deg); return new Vector3(r * Mathf.Cos(a), 0, -r * Mathf.Sin(a)); }
    static float YawToCenter(Vector3 at) => Mathf.Atan2(at.X, at.Z);   // local -Z faces the plaza centre
    static readonly Dictionary<(string, float), StandardMaterial3D> _mats = new();
    static StandardMaterial3D M(string hex, float emit = 0f)
    {   // one material per colour (v10 perf): the merge below needs equal colours to be the same material
        if (_mats.TryGetValue((hex, emit), out var have)) return have;
        var m = new StandardMaterial3D { AlbedoColor = new Color(hex), Roughness = 0.85f };
        if (emit > 0f) { m.EmissionEnabled = true; m.Emission = new Color(hex); m.EmissionEnergyMultiplier = emit; }
        return _mats[(hex, emit)] = m;
    }

    public static bool NoMerge => System.Linq.Enumerable.Contains(OS.GetCmdlineUserArgs(), "--no-dressing-merge");

    /// <summary>v10 perf (12/04): the dressing was ~90 boxes, each its own draw call and shadow call, built after the
    /// plaza's static batch. Their shapes now merge into one mesh, one surface per colour (about 17). The shop, sign
    /// and park nodes and every Label3D stay; only the plain box meshes go. Decor only, no collision either way.</summary>
    static void Merge(Node3D root)
    {
        var tools = new Dictionary<Material, SurfaceTool>();
        var gone = new List<MeshInstance3D>(); var sheet = new Remiris.World.Skyline.Sheet();
        foreach (var n in root.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (n is not MeshInstance3D mi || mi.Mesh == null || mi.MaterialOverride == null) continue;
            var xf = Transform3D.Identity;
            for (Node3D at = mi; at != null && at != root; at = at.GetParent() as Node3D) xf = at.Transform * xf;
            if (!Remiris.World.Skyline.Off && Remiris.World.Skyline.Fits(mi.MaterialOverride))
            {   // 12/30: plain colours and glows all fit one surface (it was 18)
                for (int k = 0; k < mi.Mesh.GetSurfaceCount(); k++) sheet.Take(mi.Mesh, k, mi.MaterialOverride, xf);
                gone.Add(mi); continue;
            }
            if (!tools.TryGetValue(mi.MaterialOverride, out var st)) { st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); tools[mi.MaterialOverride] = st; }
            for (int k = 0; k < mi.Mesh.GetSurfaceCount(); k++) st.AppendFrom(mi.Mesh, k, xf);
            gone.Add(mi);
        }
        if (gone.Count == 0) return;
        var am = new ArrayMesh(); sheet.Commit(am);
        foreach (var (mat, st) in tools) { st.BuiltInto(am); am.SurfaceSetMaterial(am.GetSurfaceCount() - 1, mat); }
        foreach (var mi in gone) { mi.GetParent().RemoveChild(mi); mi.Free(); }
        root.AddChild(new MeshInstance3D { Name = "MergedDressing", Mesh = am });
    }
    static MeshInstance3D Box(Node3D parent, Vector3 size, Vector3 local, string hex, float emit = 0f, Vector3? rot = null)
    {
        var b = new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = M(hex, emit), Position = local, RotationDegrees = rot ?? Vector3.Zero };
        parent.AddChild(b); return b;
    }
    static Label3D Sign(Node3D parent, string text, Vector3 local, int size = 64)
    {
        var l = new Label3D { Text = text, FontSize = size, PixelSize = 0.006f, Position = local, Modulate = new Color("#E8C98A"), OutlineSize = 8, OutlineModulate = new Color(0.08f, 0.06f, 0.04f) };
        var f = EngineCalls.Load<FontFile>("res://fonts/Cinzel.ttf"); if (f != null) l.Font = f;
        parent.AddChild(l); Signs.Add(text); return l;
    }

    public static Node3D Build(Node plazaRoot)
    {
        var old = plazaRoot.GetNodeOrNull<Node3D>("FestivalDressing");
        if (old != null) return old;
        Signs.Clear();
        var root = new Node3D { Name = "FestivalDressing" };
        plazaRoot.AddChild(root);
        string[] awnings = { "#7A2E2A", "#2E4A6A", "#5A6A2E", "#7A5A2A", "#4A2E5A", "#2E5A52", "#6A3A2A" };
        int i = 0; var stone = Remiris.Art.BlockLook.OldCity && Remiris.Art.ProxyArt.On ? new Remiris.Art.Mason(940) : null;   // 12/30: shopfronts set into the ring's arches
        foreach (var (name, spot) in FestivalTuning.Shopfronts)
        {
            float deg = stone != null ? -Remiris.Art.BlockLook.Bay(-spot) : spot;
            var at = P(46.75f, deg);
            var f = new Node3D { Name = "Shop_" + name.Replace(" ", "").Replace("&", "") };
            root.AddChild(f); f.GlobalPosition = at; f.Rotation = new Vector3(0, YawToCenter(at), 0);
            if (stone != null) { int no = i; stone.Frame(P(47f, deg), Mathf.Atan2(-at.X, -at.Z), () => Remiris.Art.BlockLook.Shopfront(stone, no)); Sign(f, name, new Vector3(0, 3.72f, -0.27f)).RotationDegrees = new Vector3(0, 180f, 0); i++; continue; }
            Box(f, new Vector3(6.2f, 4.8f, 0.3f), new Vector3(0, 2.4f, 0), "#4A4038");                       // frontage
            Box(f, new Vector3(1.3f, 2.3f, 0.12f), new Vector3(0, 1.15f, -0.18f), "#1A1410");                 // door
            Box(f, new Vector3(1.4f, 1.1f, 0.1f), new Vector3(-2.0f, 1.7f, -0.18f), "#F2C26B", 0.9f);        // lit windows
            Box(f, new Vector3(1.4f, 1.1f, 0.1f), new Vector3(2.0f, 1.7f, -0.18f), "#F2C26B", 0.9f);
            Box(f, new Vector3(6.4f, 0.08f, 1.4f), new Vector3(0, 2.95f, -0.75f), awnings[i % awnings.Length], 0f, new Vector3(-14f, 0, 0));   // awning
            Box(f, new Vector3(4.2f, 0.7f, 0.1f), new Vector3(0, 3.75f, -0.2f), "#2A2018");                   // sign board
            Sign(f, name, new Vector3(0, 3.75f, -0.27f)).RotationDegrees = new Vector3(0, 180f, 0);
            i++;
        }
        // the inner guild rooms (north of the dais) get the sketch's centre buildings
        for (int k = 0; k < FestivalTuning.GuildRoomSigns.Length; k++)
        {
            var g = plazaRoot.GetNodeOrNull<Node3D>($"Level/GuildRoom{k}");
            if (g == null) continue;
            var toC = -new Vector3(g.GlobalPosition.X, 0, g.GlobalPosition.Z).Normalized();
            var s = new Node3D { Name = $"GuildSign{k}" };
            root.AddChild(s); s.GlobalPosition = g.GlobalPosition with { Y = 0f } + toC * 2.08f; s.Rotation = new Vector3(0, Mathf.Atan2(-toC.X, -toC.Z), 0);
            Box(s, new Vector3(3.6f, 0.65f, 0.08f), new Vector3(0, 3.9f, 0), "#2A2018");
            Sign(s, FestivalTuning.GuildRoomSigns[k], new Vector3(0, 3.9f, -0.06f), 56).RotationDegrees = new Vector3(0, 180f, 0);
            if (stone == null) Box(s, new Vector3(1.4f, 1.0f, 0.08f), new Vector3(0, 1.8f, -0.02f), "#F2C26B", 0.8f);
        }
        // alley mouths = side streets (dark gap with a crate barricade)
        foreach (var spot in FestivalTuning.AlleyMouths)
        {
            float deg = stone != null ? -Remiris.Art.BlockLook.Bay(-spot) : spot;
            var at = P(46.8f, deg);
            var a = new Node3D { Name = $"Alley{deg:0}" };
            root.AddChild(a); a.GlobalPosition = at; a.Rotation = new Vector3(0, YawToCenter(at), 0);
            if (stone != null) { stone.Frame(P(47f, deg), Mathf.Atan2(-at.X, -at.Z), () => Remiris.Art.BlockLook.AlleyMouth(stone)); Sign(a, "SIDE STREET", new Vector3(0, 3.75f, -0.3f), 40).RotationDegrees = new Vector3(0, 180f, 0); continue; }
            Box(a, new Vector3(2.6f, 3.4f, 0.2f), new Vector3(0, 1.7f, 0), "#0B0A0C");
            Box(a, new Vector3(0.9f, 0.9f, 0.9f), new Vector3(-0.6f, 0.45f, -0.6f), "#7A5A3A");
            Box(a, new Vector3(0.7f, 0.7f, 0.7f), new Vector3(0.5f, 0.35f, -0.7f), "#6A4A2E", 0f, new Vector3(0, 20f, 0));
            Box(a, new Vector3(2.2f, 0.45f, 0.08f), new Vector3(0, 3.7f, -0.12f), "#2A2018");
            Sign(a, "SIDE STREET", new Vector3(0, 3.7f, -0.18f), 40).RotationDegrees = new Vector3(0, 180f, 0);
        }
        // a small park (sketch: bottom-right corner)
        var pk = new Node3D { Name = "CityPark" };
        root.AddChild(pk); pk.GlobalPosition = new Vector3(FestivalTuning.ParkAt.X, 0, FestivalTuning.ParkAt.Y);
        var grass = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 3.4f, BottomRadius = 3.4f, Height = 0.05f }, MaterialOverride = M("#3E5A34"), Position = new Vector3(0, 0.03f, 0) };
        pk.AddChild(grass);
        for (int t = 0; t < 3; t++)
        {
            var o = new Vector3(Mathf.Cos(t * 2.1f) * 2.1f, 0, Mathf.Sin(t * 2.1f) * 2.1f);
            pk.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.12f, BottomRadius = 0.16f, Height = 2.2f }, MaterialOverride = M("#4A3A2A"), Position = o + Vector3.Up * 1.1f });
            pk.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 1.1f, Height = 1.8f }, MaterialOverride = M("#2F4A2A"), Position = o + Vector3.Up * 2.7f });
        }
        var ps = Sign(pk, "CITY PARK", new Vector3(0, 1.4f, 0), 48); ps.Billboard = BaseMaterial3D.BillboardModeEnum.FixedY;
        if (!NoMerge) Merge(root);
        if (stone != null) stone.Build(root, 0f).Name = "MergedDressing_Stone";
        return root;
    }
}
