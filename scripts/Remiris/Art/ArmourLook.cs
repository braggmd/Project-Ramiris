using System.Collections.Generic;
using Godot;

namespace Remiris.Art;

/// <summary>v9 loot art (DRAFT, art thread 12/04): body armour worn on a character. Each armour file (art/proxy/armour/&lt;item id&gt;.glb,
/// built by vault Claude/art/tools/models/loot_models.py) holds one node per bone, armour_&lt;Bone&gt;, modelled on the 1.75 m
/// player skeleton (hips 0.92 m). Wear pins each node to that bone: a BoneAttachment3D on a Skeleton3D (the original
/// character models), or a child of the node named for the bone (the proxy cast). It scales by the body's hip height, and
/// cancels a bone's rest turn so the shell sits upright. One armour at a time; Strip takes it off.</summary>
public static class ArmourLook
{
    public const string Folder = "armour/";
    public const float RigHips = 0.92f;   // loot_models.py J['Hips'].y
    public const string Tag = "armour_worn";
    static readonly HashSet<string> NoModel = new();

    public static string File(string itemId) => string.IsNullOrEmpty(itemId) ? null : $"{Folder}{itemId}.glb";
    public static bool HasModel(string itemId) => itemId != null && ProxyArt.Has(File(itemId));

    /// <summary>Puts the armour on; returns how many pieces were pinned (0 = no model, or no matching bones).</summary>
    public static int Wear(Node3D body, string itemId)
    {
        if (body == null) return 0;
        Strip(body);
        if (itemId == null || NoModel.Contains(itemId) || ProxyArt.Make(File(itemId)) is not Node3D shell) { if (itemId != null) NoModel.Add(itemId); return 0; }
        var skel = Find<Skeleton3D>(body);
        float scale = 1f;
        if (skel != null && skel.FindBone("Hips") is int hi and >= 0) scale = Mathf.Clamp(skel.GetBoneGlobalRest(hi).Origin.Y * skel.GlobalTransform.Basis.Scale.Y / RigHips, 0.5f, 2f);
        else if (FindNamed(body, "Hips") is Node3D hips) scale = Mathf.Clamp((hips.GlobalPosition.Y - body.GlobalPosition.Y) / RigHips, 0.5f, 2f);
        if (scale < 0.55f) scale = 1f;   // a body whose hips sit at its origin
        int pinned = 0;
        var pieces = new List<Node3D>(); Pieces(shell, pieces);   // the import may wrap the file's root in the scene's own root
        foreach (var piece in pieces)
        {
            string bone = piece.Name.ToString()["armour_".Length..];
            Node3D host = null; Basis unturn = Basis.Identity;
            if (skel != null && skel.FindBone(bone) is int bi and >= 0)
            {
                var at = new BoneAttachment3D { Name = Tag + "_" + bone, BoneName = bone };
                skel.AddChild(at); host = at;
                unturn = skel.GetBoneGlobalRest(bi).Basis.Orthonormalized().Inverse();
            }
            else if (FindNamed(body, bone) is Node3D n)
            {
                host = new Node3D { Name = Tag + "_" + bone }; n.AddChild(host);
            }
            if (host == null) continue;
            host.SetMeta(Tag, itemId);
            piece.GetParent().RemoveChild(piece);
            piece.Transform = new Transform3D(unturn.Scaled(Vector3.One * scale), Vector3.Zero);
            host.AddChild(piece);
            pinned++;
        }
        shell.QueueFree();
        body.SetMeta(Tag, pinned > 0 ? itemId : "");
        return pinned;
    }

    public static string Worn(Node3D body) => body != null && body.HasMeta(Tag) ? body.GetMeta(Tag).AsString() : "";

    public static void Strip(Node3D body)
    {
        if (body == null) return;
        var gone = new List<Node>();
        Collect(body, gone);
        foreach (var n in gone) { n.GetParent()?.RemoveChild(n); n.QueueFree(); }
        body.SetMeta(Tag, "");
    }

    static void Pieces(Node n, List<Node3D> into)
    {
        foreach (var c in n.GetChildren())
        {
            if (c is Node3D p && p.Name.ToString().StartsWith("armour_")) into.Add(p);
            else Pieces(c, into);
        }
    }

    static void Collect(Node n, List<Node> into)
    {
        foreach (var c in n.GetChildren())
        {
            if (c.HasMeta(Tag)) { into.Add(c); continue; }
            Collect(c, into);
        }
    }
    static T Find<T>(Node n) where T : Node
    {
        if (n is T t) return t;
        foreach (var c in n.GetChildren()) if (Find<T>(c) is T f) return f;
        return null;
    }
    static Node3D FindNamed(Node n, string name)
    {
        foreach (var c in n.GetChildren())
        {
            if (c is Node3D c3 && c.Name == name && !c.HasMeta(Tag)) return c3;
            if (FindNamed(c, name) is Node3D f) return f;
        }
        return null;
    }
}
