using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;

namespace Remiris.World;

/// <summary>12/30: the city seen from far off, in one draw a piece of it. Every opaque surface whose look is a colour, a shade
/// and a glow (the kit's shaders, Mason walls, plain materials) goes into one mesh with art/toon/skyline.gdshader; patterns
/// are averaged, they cannot be made out from there. <see cref="Sheet.Take"/> says no to anything else (textures,
/// see-through), and the caller draws that as it did.
/// WorldBatcher builds its far copies with it; <see cref="Cover"/> does the same for the dressed plaza.</summary>
public static class Skyline
{
    /// <summary>The plaza's full detail ends this far from its middle, m.</summary>
    public const float PlazaRange = 260f;   // PROTOTYPE
    /// <summary>A loose thing of up to <see cref="SmallSize"/> m stops drawing this far off; a sign's letters sooner.</summary>
    public const float SmallRange = 140f, LabelRange = 90f, SmallSize = 4f;   // PROTOTYPE
    /// <summary>Material name for a guide mark (climbable edges): of no use from afar, so it is left out of far copies.</summary>
    public const string MarkName = "guide_mark";
    public static bool Off => OS.GetCmdlineUserArgs().Contains("--no-skyline");

    static ShaderMaterial _mat;
    public static ShaderMaterial Mat => _mat ??= new ShaderMaterial { Shader = EngineCalls.Load<Shader>("res://art/toon/skyline.gdshader") };

    readonly record struct Look(Color Col, Color Shade, Color Glow, float Energy, int Kind, bool Vertex, bool TwoSided, bool Glows = false);
    static readonly Dictionary<ulong, Look?> _looks = new();

    static Color Of(ShaderMaterial m, string k, Color none) { var v = m.GetShaderParameter(k); return v.VariantType == Variant.Type.Nil ? none : v.AsColor(); }
    static float Num(ShaderMaterial m, string k, float none) { var v = m.GetShaderParameter(k); return v.VariantType == Variant.Type.Nil ? none : v.AsSingle(); }
    static Color Times(Color a, float r, float g, float b) { var l = a.SrgbToLinear(); return new Color(l.R * r, l.G * g, l.B * b).LinearToSrgb(); }

    static Look? Read(Material mat)
    {
        if (mat == null) return new Look(Colors.White, Colors.Black, Colors.Black, 0f, 1, false, false);
        if (mat.NextPass != null) return null;
        if (mat is StandardMaterial3D s)
        {
            if (s.Transparency != BaseMaterial3D.TransparencyEnum.Disabled || s.AlbedoTexture != null || s.EmissionTexture != null || s.BillboardMode != BaseMaterial3D.BillboardModeEnum.Disabled
                || s.NoDepthTest || s.Grow || s.CullMode == BaseMaterial3D.CullModeEnum.Front) return null;
            bool flat = s.ShadingMode == BaseMaterial3D.ShadingModeEnum.Unshaded;
            if (flat && s.VertexColorUseAsAlbedo) return null;
            return new Look(flat ? Colors.Black : s.AlbedoColor, Colors.Black, flat ? s.AlbedoColor : s.EmissionEnabled ? s.Emission : Colors.Black, flat ? 1f : s.EmissionEnabled ? s.EmissionEnergyMultiplier : 0f, 1,
                s.VertexColorUseAsAlbedo, s.CullMode == BaseMaterial3D.CullModeEnum.Disabled);
        }
        if (mat is not ShaderMaterial m || m.Shader is not { } sh) return null;
        string file = sh.ResourcePath.GetFile();
        if (file == "toon_band.gdshader")
            return new Look(Of(m, "albedo", new Color(0.8f, 0.8f, 0.8f)), Of(m, "shade", new Color(0.35f, 0.33f, 0.4f)), Of(m, "emission", Colors.Black), 1f, 0, false, false);
        if (file == "workshop_toon.gdshader")
        {
            if (m.GetShaderParameter("albedo_texture").VariantType != Variant.Type.Nil && m.GetShaderParameter("albedo_texture").AsGodotObject() != null) return null;
            var c = Of(m, "albedo", new Color(0.6f, 0.55f, 0.5f));
            return new Look(c, Times(c, 0.54f, 0.58f, 0.8f), Of(m, "emission", Colors.Black), Num(m, "emission_energy", 0f), Num(m, "weather_cover", 1f) > 0.5f ? 2 : 0, false, false);
        }
        if (file == "mason.gdshader")
        {
            var c = Times(Of(m, "base", Colors.White), 0.93f, 0.93f, 0.93f);   // the joints' share of the dark
            return new Look(c, Times(c, 0.36f, 0.36f, 0.5f), Colors.Black, 0f, 0, Num(m, "kind", -1f) < 0f, false);
        }
        if (file == "mason_glow.gdshader") return new Look(Colors.White, Colors.Black, Colors.White, 1f, 1, true, false, true);
        return null;
    }

    static (Color[] col, Color[] shade)? Palette(Material mat)
    {
        if (mat is not ShaderMaterial m || m.NextPass != null) return null;
        var c = m.GetShaderParameter("albedo_p"); var s = m.GetShaderParameter("shade_p");
        return c.VariantType == Variant.Type.Nil || s.VariantType == Variant.Type.Nil ? null : (c.AsColorArray(), s.AsColorArray());
    }
    /// <summary>True when a surface with this material can go into a far mesh.</summary>
    public static bool Fits(Material mat) => Palette(mat) != null || Read(mat) != null;

    static float Pack(Color c) => Mathf.Round(Mathf.Clamp(c.R, 0f, 1f) * 255f) * 65536f + Mathf.Round(Mathf.Clamp(c.G, 0f, 1f) * 255f) * 256f + Mathf.Round(Mathf.Clamp(c.B, 0f, 1f) * 255f);

    /// <summary>One far mesh in the making.</summary>
    public sealed class Sheet
    {
        readonly List<Vector3> _v = new(), _n = new(); readonly List<Vector2> _uv = new(), _uv2 = new(); readonly List<Color> _c = new(); readonly List<int> _i = new();
        public int Vertices => _v.Count;

        /// <summary>Lays a surface in, moved by <paramref name="xf"/>. False: this one needs its own material.</summary>
        public bool Take(Material mat, Transform3D xf, Vector3[] v, Vector3[] nrm, Color[] col, int[] idx)
        {
            ulong id = mat?.GetInstanceId() ?? 0;
            if (!_looks.TryGetValue(id, out var got)) { if (_looks.Count > 4096) _looks.Clear(); _looks[id] = got = Read(mat); }
            if (got is not { } k || nrm == null || nrm.Length < v.Length) return false;
            int at = _v.Count; var basis = xf.Basis.Inverse().Transposed();
            float energy = Mathf.Clamp(Mathf.Round(k.Energy * 64f), 0f, 4096f);
            var uv = new Vector2(0f, k.Kind + 4f * energy); var glow = Pack(k.Glow); var uv2 = new Vector2(Pack(k.Shade), glow);
            for (int i = 0; i < v.Length; i++)
            {
                _v.Add(xf * v[i]); _n.Add((basis * nrm[i]).Normalized()); _uv.Add(uv);
                if (k.Vertex && col != null && i < col.Length)
                {
                    var c = k.Col * col[i];
                    if (k.Glows)
                    {   // Mason's lit surface: alpha under 0.75 = a pane, which goes dark by day; over it, a lamp
                        bool pane = col[i].A < 0.75f;
                        _uv[^1] = new Vector2(pane ? 1f : 0f, 1f + 4f * (pane ? 61f : 86f)); _uv2.Add(new Vector2(0f, Pack(c))); _c.Add(Times(c, 0.3f, 0.3f, 0.3f));
                        continue;
                    }
                    _c.Add(c with { A = 1f });
                    _uv2.Add(k.Kind == 1 ? uv2 : new Vector2(Pack(Times(c, 0.36f, 0.36f, 0.5f)), glow));
                }
                else { _c.Add(k.Col with { A = 1f }); _uv2.Add(uv2); }
            }
            int n = idx?.Length ?? v.Length; bool mirrored = xf.Basis.Determinant() < 0f;
            for (int t = 0; t + 2 < n; t += 3)
            {
                int a = at + (idx?[t] ?? t), b = at + (idx?[t + 1] ?? t + 1), c = at + (idx?[t + 2] ?? t + 2);
                _i.Add(a); _i.Add(mirrored ? c : b); _i.Add(mirrored ? b : c);
                if (k.TwoSided) { _i.Add(a); _i.Add(mirrored ? b : c); _i.Add(mirrored ? c : b); }
            }
            return true;
        }

        public bool Take(Mesh mesh, int surface, Material mat, Transform3D xf)
        {
            var a = mesh.Arrays(surface);
            T[] Arr<[MustBeVariant] T>(Mesh.ArrayType t) => a[(int)t].VariantType == Variant.Type.Nil ? null : a[(int)t].As<T[]>();
            var v = Arr<Vector3>(Mesh.ArrayType.Vertex); var nrm = Arr<Vector3>(Mesh.ArrayType.Normal); var idx = Arr<int>(Mesh.ArrayType.Index);
            var col = Arr<Color>(Mesh.ArrayType.Color); var slot = Arr<Vector2>(Mesh.ArrayType.TexUV2); System.GC.KeepAlive(a);
            if (Palette(mat) is not { } p) return Take(mat, xf, v, nrm, col, idx);
            if (slot == null || nrm == null) return false;
            int at = _v.Count;
            if (!Take(null, xf, v, nrm, null, idx)) return false;
            for (int i = 0; i < v.Length; i++)
            {   // a shared kit palette: each vertex knows its slot
                int k = Mathf.Clamp((int)slot[i].X, 0, p.col.Length - 1);
                _c[at + i] = p.col[k] with { A = 1f }; _uv[at + i] = Vector2.Zero; _uv2[at + i] = new Vector2(Pack(p.shade[k]), 0f);
            }
            return true;
        }

        public void Commit(ArrayMesh am)
        {
            if (_v.Count == 0) return;
            var arrays = new Godot.Collections.Array(); arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _v.ToArray(); arrays[(int)Mesh.ArrayType.Normal] = _n.ToArray(); arrays[(int)Mesh.ArrayType.TexUV] = _uv.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV2] = _uv2.ToArray(); arrays[(int)Mesh.ArrayType.Color] = _c.ToArray(); arrays[(int)Mesh.ArrayType.Index] = _i.ToArray();
            am.Surface(Mesh.PrimitiveType.Triangles, arrays); System.GC.KeepAlive(arrays);
            am.SurfaceSetMaterial(am.GetSurfaceCount() - 1, Mat);
        }
    }

    /// <summary>The plaza as one far mesh. Its still pieces (the static batches, the merged dressing) take the far mesh as their
    /// visibility parent, so all of them give way to it at once; small loose things end at their own distance.</summary>
    public static MeshInstance3D Cover(Node3D root)
    {
        if (Off || root == null || root.GetNodeOrNull("Skyline") != null) return null;
        var sheet = new Sheet(); var into = root.GlobalTransform.AffineInverse(); var hidden = new List<GeometryInstance3D>();
        foreach (var g in root.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>())
        {
            if (g.VisibilityRangeEnd > 0f || g.VisibilityRangeBegin > 0f || g.Layers == 0 || !g.VisibilityParent.IsEmpty) continue;
            bool still = g.GetParent()?.Name == "StaticBatches" || g.GetParent()?.Name == Remiris.Art.BlockLook.PlazaRoot || g.GetParent()?.GetParent()?.Name == Remiris.Art.BlockLook.PlazaRoot || g.Name.ToString().StartsWith("MergedDressing") || g.GetParent()?.Name.ToString().StartsWith("MergedDressing") == true;
            if (still && g is MeshInstance3D { Mesh: not null } m && g.IsVisibleInTree())
            {
                if (m.CastShadow == GeometryInstance3D.ShadowCastingSetting.ShadowsOnly) { hidden.Add(m); continue; }
                var mats = Enumerable.Range(0, m.Mesh.GetSurfaceCount()).Select(i => m.MaterialOverride ?? m.GetActiveMaterial(i)).ToArray();
                if (!mats.All(Fits)) continue;
                for (int i = 0; i < mats.Length; i++) sheet.Take(m.Mesh, i, mats[i], into * m.GlobalTransform);
                hidden.Add(m);
                continue;
            }
            if (g is Label3D) g.VisibilityRangeEnd = LabelRange;
            else if (g is MeshInstance3D && g.GetScript().VariantType == Variant.Type.Nil && !Creature(g, root) && (g.GlobalTransform.Basis.Scale.Abs() * g.GetAabb().Size).Length() < SmallSize) g.VisibilityRangeEnd = SmallRange;
        }
        if (sheet.Vertices == 0) return null;
        var am = new ArrayMesh(); sheet.Commit(am);
        var far = new MeshInstance3D { Name = "Skyline", Mesh = am, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeBegin = PlazaRange };
        root.AddChild(far);
        foreach (var g in hidden) g.VisibilityParent = g.GetPathTo(far);
        if (OS.GetCmdlineUserArgs().Contains("--batch-debug")) GD.Print($"[skyline] {root.Name}: {hidden.Count} pieces give way to one mesh ({sheet.Vertices} vertices)");
        return far;
    }

    /// <summary>Part of something that walks or is posed: its own rules say when it stops drawing.</summary>
    static bool Creature(Node n, Node root)
    {
        for (; n != null && n != root; n = n.GetParent()) if (n is CharacterBody3D or Skeleton3D or AnimatableBody3D || n.IsInGroup("player") || n.IsInGroup("enemy") || WorldBatcher.Animated(n)) return true;
        return false;
    }
}
