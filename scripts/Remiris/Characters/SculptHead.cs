using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;

namespace Remiris.Characters;

/// <summary>12/13 detail pass (Claude DRAFT): one sculpted head for the rigged body, replacing the sphere-and-pieces head
/// (Oriid: the face read doll-like). One mesh, vertex-coloured, on the Head joint:
/// - a skull shaped by hand: a flatter face, brow ridge, set-in eye sockets, cheekbones, a jaw that narrows to a chin,
///   the back of the head tucking into the neck;
/// - a nose built out of the face (bridge to tip and wings), ears with a rim and a hollow;
/// - eyes set into the sockets with upper and lower lids and a lash line (eye size stays Oriid's 1.2), drawn brows, a mouth
///   line and lip colour;
/// - hair as a shell over the skull with a real hairline, clumps and strand light (style pieces from HumanRig.Hair sit on it).
/// --old-head brings back the old pieces. The face looks down -Z; the skull's centre sits at (0, HeadR, 0).</summary>
public static class SculptHead
{
    public static bool On = !OS.GetCmdlineUserArgs().Contains("--old-head");

    const float R = 0.115f;

    /// <summary>12/13: one face per cast member (Claude DRAFT): width, jaw, chin, brow, cheekbones, nose, face length,
    /// age lines, softness and stubble. 1 = the player's face.</summary>
    public sealed class Face
    {
        public float Wd = 1f, JawW = 0.8f, Jaw = 1f, Chin = 1f, Brow = 1f, Cheek = 1f, Nose = 1f, Long = 1.12f, Age = 0f, Soft = 0f, Stubble = 0f;
        public static readonly Face Default = new();
    }
    /// <summary>The face being built (the head builder runs on the main thread, one head at a time).</summary>
    [System.ThreadStatic] static Face _f;   // 12/13: crowd heads are built on worker threads too
    static Face F { get => _f ?? Face.Default; set => _f = value; }

    public static Face FaceFor(string cast) => cast switch
    {
        "wade" => new() { Wd = 1.06f, JawW = 0.9f, Jaw = 1.9f, Chin = 1.5f, Brow = 1.7f, Cheek = 1.1f, Nose = 1.15f, Long = 1.15f, Age = 0.3f, Stubble = 0.45f },
        "holm" => new() { Wd = 1.08f, JawW = 0.92f, Jaw = 1.4f, Chin = 1.1f, Brow = 1.4f, Cheek = 0.9f, Nose = 1.28f, Long = 1.1f, Age = 0.8f },
        "aldric" => new() { Wd = 1.0f, JawW = 0.88f, Jaw = 1.5f, Chin = 1.4f, Brow = 1.35f, Cheek = 1.1f, Nose = 1.18f, Long = 1.17f, Age = 0.4f },
        "rhen" => new() { Wd = 0.98f, JawW = 0.84f, Jaw = 1.25f, Chin = 1.1f, Brow = 1.15f, Cheek = 1.7f, Nose = 1.12f, Long = 1.13f, Age = 0.25f },
        "lirael" => new() { Wd = 0.95f, JawW = 0.79f, Jaw = 0.8f, Chin = 1.05f, Brow = 0.7f, Cheek = 1.35f, Nose = 1.02f, Long = 1.15f, Soft = 0.6f },
        "katrina" => new() { Wd = 0.97f, JawW = 0.77f, Jaw = 0.6f, Chin = 0.9f, Brow = 0.6f, Cheek = 1.1f, Nose = 0.94f, Long = 1.1f, Soft = 1f, Age = 0.15f },
        "saiya" => new() { Wd = 0.94f, JawW = 0.75f, Jaw = 0.5f, Chin = 0.8f, Brow = 0.5f, Cheek = 1.25f, Nose = 0.9f, Long = 1.08f, Soft = 1f },
        "kaelin" => new() { Wd = 1.0f, JawW = 0.78f, Jaw = 0.5f, Chin = 0.75f, Brow = 0.55f, Cheek = 0.9f, Nose = 0.9f, Long = 1.06f, Soft = 0.9f },
        "irena" => new() { Wd = 1.03f, JawW = 0.8f, Jaw = 0.6f, Chin = 0.95f, Brow = 0.75f, Cheek = 0.8f, Nose = 1.12f, Long = 1.08f, Age = 1f, Soft = 0.6f },
        "vale" => new() { Wd = 0.98f, JawW = 0.82f, Jaw = 1.05f, Chin = 1.15f, Brow = 0.85f, Cheek = 1.35f, Nose = 1.05f, Long = 1.13f, Soft = 0.5f, Age = 0.3f },
        "mirela" => new() { Soft = 0.9f, Jaw = 0.7f, Brow = 0.6f, JawW = 0.78f },
        _ => Face.Default,
    };
    static readonly Vector3 C = new(0f, R * 0.9f, 0.004f);

    sealed class B
    {
        public readonly List<Vector3> V = new(), N = new();
        public readonly List<Color> Col = new();
        public readonly List<int> I = new();
        public int Add(Vector3 p, Color c) { V.Add(p); N.Add(Vector3.Zero); Col.Add(c); return V.Count - 1; }
        /// <summary>Clockwise front faces (Godot): flip when the cross product points along the outward hint.</summary>
        public void Tri(int a, int b, int c, Vector3 outward)
        {
            var n = (V[b] - V[a]).Cross(V[c] - V[a]);
            if (n.Dot(outward) > 0f) { I.Add(a); I.Add(c); I.Add(b); } else { I.Add(a); I.Add(b); I.Add(c); }
        }
        /// <summary>Smooth normals from the faces (front faces wind clockwise, so the outward normal is -cross).</summary>
        public void Normals(int from = 0)
        {
            for (int k = 0; k + 2 < I.Count; k += 3)
            {
                int a = I[k], b = I[k + 1], c = I[k + 2];
                if (a < from) continue;
                var fn = -(V[b] - V[a]).Cross(V[c] - V[a]);
                N[a] += fn; N[b] += fn; N[c] += fn;
            }
            for (int i = from; i < N.Count; i++) N[i] = N[i].LengthSquared() > 1e-14f ? N[i].Normalized() : Vector3.Up;
        }
    }

    static float S(float x) => x <= 0f ? 0f : x >= 1f ? 1f : x * x * (3f - 2f * x);
    static float G(float t, float e, float t0, float e0, float st, float se) { float a = (t - t0) / st, b = (e - e0) / se; return Mathf.Exp(-(a * a + b * b)); }
    static float G2(float t, float e, float t0, float e0, float st, float se) => G(t, e, t0, e0, st, se) + G(t, e, -t0, e0, st, se);
    /// <summary>Direction for azimuth t (0 = the face, + toward +X) and elevation e (+ up).</summary>
    static Vector3 Dir(float t, float e) => new(Mathf.Sin(t) * Mathf.Cos(e), Mathf.Sin(e), -Mathf.Cos(t) * Mathf.Cos(e));

    /// <summary>A point on the skin of the skull at azimuth t, elevation e (head-joint space).</summary>
    public static Vector3 Surface(float t, float e)
    {
        var d = Dir(t, e);
        // smooth falloffs only (no clamps on the face): a clamp's edge showed as a crease from temple to jaw under side light
        float lower = S(-d.Y * 1.1f), front = Mathf.Pow(Mathf.Max(0f, -d.Z), 1.5f);
        var p = new Vector3(d.X * 0.094f * F.Wd * Mathf.Lerp(1f, F.JawW, lower * (0.4f + 0.6f * front)), d.Y * 0.12f, d.Z * (d.Z < 0f ? 0.103f : 0.112f));
        if (d.Z > 0f) p.Z *= Mathf.Lerp(1f, 0.58f, lower);            // the back of the lower head tucks into the neck
        if (d.Y < 0f) p.Y *= Mathf.Lerp(1f, F.Long, front * lower);     // a longer face than skull
        if (d.Z < 0f) p.Z *= 1f - 0.12f * d.X * d.X * front;   // the face is flatter across than a ball
        float off = 0.008f * F.Brow * G(t, e, 0f, 0.27f, 0.62f, 0.075f)        // brow ridge
                  - 0.011f * G2(t, e, 0.36f, 0.13f, 0.17f, 0.09f)     // eye sockets
                  + 0.004f * F.Cheek * G2(t, e, 0.62f, -0.05f, 0.3f, 0.16f)    // cheekbones
                  - 0.003f * F.Age * G2(t, e, 0.6f, -0.32f, 0.18f, 0.12f)    // age: the cheeks hollow under the bone
                  - 0.0f
                  + 0.004f * G(t, e, 0f, -0.42f, 0.55f, 0.18f)        // the mouth's muzzle
                  + 0.004f * G2(t, e, 0.55f, -0.45f, 0.35f, 0.28f)    // fills the cheek between muzzle and jaw (no valley under side light)
                  - 0.004f * G(t, e, 0f, -0.6f, 0.22f, 0.05f)         // under the lower lip
                  + 0.008f * F.Chin * G(t, e, 0f, -0.82f, 0.36f, 0.14f)        // chin, broad
                  - 0.006f * G2(t, e, 1.15f, 0.3f, 0.25f, 0.2f)       // temples
                  + 0.005f * F.Jaw * G2(t, e, 1.0f, -0.55f, 0.4f, 0.3f);    // jaw angle
        return C + p + d * off;
    }

    static Vector3 Normal(float t, float e)
    {
        const float h = 0.01f;
        var du = Surface(t + h, e) - Surface(t - h, e);
        var dv = Surface(t, e + h) - Surface(t, e - h);
        var n = du.Cross(dv).Normalized();
        return n.Dot(Dir(t, e)) < 0f ? -n : n;
    }

    /// <summary>The hairline's elevation by |azimuth| (forehead, temple corner, sideburn, over the ear, the nape).</summary>
    static float Hairline(float t, string style)
    {
        float a = Mathf.Abs(t);
        float[] at = { 0f, 0.5f, 0.85f, 1.15f, 1.27f, 1.36f, 1.46f, 1.78f, 2.15f, Mathf.Pi };
        float[] el = { 0.54f, 0.5f, 0.32f, 0.3f, -0.08f, -0.08f, 0.13f, 0.12f, -0.38f, -0.56f };
        float h = el[^1];
        for (int i = 0; i + 1 < at.Length; i++)
            if (a <= at[i + 1]) { h = Mathf.Lerp(el[i], el[i + 1], (a - at[i]) / (at[i + 1] - at[i])); break; }
        if (style == "short" && t < 0.15f && t > -0.75f) h -= 0.08f * Mathf.Sin((t + 0.75f) / 0.9f * Mathf.Pi);   // a fringe swept to one side
        if (style is "tied" or "pinned") h += 0.03f * (1f - S(a / 1.2f));                                   // pulled back off the face
        return h;
    }

    /// <summary>Build the head on <paramref name="head"/> (the rig's Head joint). The colours come from the look.</summary>
    public static MeshInstance3D Build(Node3D head, HumanRig.Look look, bool hairOn, bool underHelm)
    {
        var b = Make(look, hairOn, underHelm, false);
        return Attach(head, b);
    }

    /// <summary>12/13 crowd: the head's triangles in head-joint space (a lighter grid), for merging into a crowd body's
    /// one mesh: positions, normals, colours, indices.</summary>
    public static (List<Vector3> v, List<Vector3> n, List<Color> c, List<int> i) Arrays(HumanRig.Look look, bool hairOn, bool underHelm)
    {
        var b = Make(look, hairOn, underHelm, true);
        return (b.V, b.N, b.Col, b.I);
    }

    /// <summary>Crowd heads: fewer rows and columns (about a third of the hero head's triangles).</summary>
    [System.ThreadStatic] static bool Low;

    static B Make(HumanRig.Look look, bool hairOn, bool underHelm, bool low)
    {
        Low = low;
        var skin = look.Skin ?? new Color(0.86f, 0.68f, 0.54f);
        var hair = look.Hair ?? new Color(0.26f, 0.17f, 0.10f);
        var lip = skin.Darkened(0.2f).Lerp(new Color("#A0524A"), 0.3f);
        var shade = skin.Darkened(0.16f);
        F = look.FaceShape ?? FaceFor(look.Cast);
        if (F.Soft > 0f) lip = lip.Lerp(new Color("#B0605A"), 0.25f * F.Soft);
        var b = new B();
        Skull(b, skin, lip, shade, hair);
        Nose(b, skin, shade);
        if (look.Folk != "f_kin") foreach (var sx in new[] { -1f, 1f }) Ear(b, sx, skin);   // the Warrenkin have their own (SkinnedBody.KinEars)
        foreach (var sx in new[] { -1f, 1f }) Eye(b, sx, look, skin, hair);
        Mouth(b, lip);
        if (hairOn) HairShell(b, hair, underHelm ? "cropped" : look.HairStyle ?? "short");
        if (look.Beard != null) Beard(b, hair, look.Beard);
        F = Face.Default;
        Low = false;
        return b;
    }

    static MeshInstance3D Attach(Node3D head, B b)
    {

        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = b.V.ToArray();
        arr[(int)Mesh.ArrayType.Normal] = b.N.ToArray();
        arr[(int)Mesh.ArrayType.Color] = b.Col.ToArray();
        arr[(int)Mesh.ArrayType.Index] = b.I.ToArray();
        var mesh = new ArrayMesh();
        mesh.Surface(Mesh.PrimitiveType.Triangles, arr); System.GC.KeepAlive(arr);
        var mat = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 0.78f, RimEnabled = true, Rim = 0.25f, RimTint = 0.5f };
        // the face does not cast onto itself (a low-res shadow map turned the nose's shadow into a blotch on the cheek);
        // a plain egg inside the skull casts the head's shadow instead
        var mi = new MeshInstance3D { Name = "SculptHead", Mesh = mesh, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        head.AddChild(mi);
        head.AddChild(new MeshInstance3D
        {
            Name = "SculptHeadShadow", Mesh = new SphereMesh { Radius = 0.066f, Height = 0.19f, RadialSegments = 12, Rings = 6 },   // well inside the skin, or it shades the cheeks
            Position = C + new Vector3(0f, 0.004f, 0.006f), CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly,
        });
        return mi;
    }

    /// <summary>For tests: vertex count of the last head built.</summary>
    public static int LastVerts { get; private set; }

    static void Skull(B b, Color skin, Color lip, Color shade, Color hair)
    {
        int nt = Low ? 32 : 56, ne = Low ? 30 : 60;
        int st = b.V.Count;
        for (int j = 0; j <= ne; j++)
        {
            float e = Mathf.Lerp(-Mathf.Pi / 2f + 0.02f, Mathf.Pi / 2f - 0.02f, j / (float)ne);
            for (int i = 0; i < nt; i++)
            {
                float t = Mathf.Lerp(-Mathf.Pi, Mathf.Pi, i / (float)nt);
                var c = skin;
                c = c.Lerp(shade, 0.55f * S(G2(t, e, 0.36f, 0.12f, 0.2f, 0.1f) * 1.3f));          // the sockets read set in
                c = c.Lerp(shade, 0.35f * S(G2(t, e, 0.6f, -0.32f, 0.17f, 0.1f)));               // under the cheekbones
                c = c.Lerp(skin.Lerp(new Color("#C86A5A"), 0.25f), 0.35f * S(G2(t, e, 0.55f, -0.18f, 0.2f, 0.12f)));   // a little colour in the cheeks
                c = c.Lerp(lip, S(G(t, e, 0f, -0.45f, 0.16f, 0.05f * (1f + 0.35f * F.Soft)) * 1.6f));   // lips (fuller when soft)
                if (F.Age > 0f)
                {   // age lines: from the nose to the mouth's corners, under the eyes, crow's feet, across the brow
                    c = c.Lerp(shade.Darkened(0.12f), 0.45f * F.Age * S(G2(t, e, 0.25f, -0.32f, 0.04f, 0.12f) * 1.4f));
                    c = c.Lerp(shade, 0.35f * F.Age * S(G2(t, e, 0.38f, 0.02f, 0.12f, 0.03f) * 1.3f));
                    c = c.Lerp(shade, 0.3f * F.Age * S(G2(t, e, 0.72f, 0.12f, 0.05f, 0.06f) * 1.3f));
                    c = c.Lerp(shade, 0.22f * F.Age * Mathf.Abs(Mathf.Sin(e * 70f)) * S(G(t, e, 0f, 0.42f, 0.35f, 0.07f) * 1.3f));
                }
                if (F.Stubble > 0f)   // a shadow of beard over the jaw and the lip
                    c = c.Lerp(hair.Darkened(0.25f), F.Stubble * BeardMask(t, e, "beard") * (0.75f + 0.25f * Mathf.Sin(t * 90f) * Mathf.Sin(e * 80f)));
                c = c.Lerp(shade, 0.3f * S(G(t, e, 0f, -0.88f, 0.5f, 0.12f)));                    // under the jaw
                b.Add(Surface(t, e), c);
            }
        }
        for (int j = 0; j < ne; j++)
            for (int i = 0; i < nt; i++)
            {
                int i1 = (i + 1) % nt;
                int a = st + j * nt + i, bb = st + j * nt + i1, c = st + (j + 1) * nt + i, d = st + (j + 1) * nt + i1;
                var o = b.V[a] - C;
                b.Tri(a, bb, c, o); b.Tri(bb, d, c, o);
            }
        b.Normals(st);
        LastVerts = b.V.Count;
    }

    static void Nose(B b, Color skin, Color shade)
    {
        // stations top to bottom: elevation, how far it stands out, half width
        var st = new (float e, float p, float w)[] { (0.16f, 0.0f, 0.006f), (0.09f, 0.004f, 0.0062f), (0.0f, 0.009f, 0.0068f), (-0.1f, 0.016f, 0.0082f),
                                                    (-0.17f, 0.02f, 0.0115f), (-0.22f, 0.016f, 0.0145f), (-0.255f, 0.005f, 0.0135f) };
        const int k = 9;
        int s0 = b.V.Count;
        for (int i = 0; i < st.Length; i++)
        {
            var c = Surface(0f, st[i].e);
            for (int j = 0; j < k; j++)
            {
                float a = Mathf.Lerp(-Mathf.Pi / 2f, Mathf.Pi / 2f, j / (float)(k - 1));
                float side = Mathf.Sin(a), fwd = Mathf.Cos(a);
                var p = c + new Vector3(side * st[i].w * Mathf.Lerp(1f, F.Nose, 0.5f) * (1f + 0.25f * (1f - fwd)), 0f, -(fwd * st[i].p * F.Nose) + 0.004f * (1f - fwd));
                var col = i >= st.Length - 2 && Mathf.Abs(side) > 0.6f ? skin.Lerp(shade, 0.5f) : skin;   // the wings
                b.Add(p, col);
            }
        }
        for (int i = 0; i + 1 < st.Length; i++)
            for (int j = 0; j + 1 < k; j++)
            {
                int a = s0 + i * k + j, bb = a + 1, c = a + k, d = c + 1;
                var o = new Vector3(0f, 0f, -1f) + new Vector3(Mathf.Sin(Mathf.Lerp(-1.5f, 1.5f, j / (float)(k - 1))), 0f, 0f);
                b.Tri(a, bb, c, o); b.Tri(bb, d, c, o);
            }
        // underside, nostrils dark
        int last = s0 + (st.Length - 1) * k;
        int ctr = b.Add(Surface(0f, st[^1].e) + new Vector3(0f, 0.002f, 0.002f), shade.Darkened(0.35f));
        for (int j = 0; j + 1 < k; j++) b.Tri(ctr, last + j, last + j + 1, Vector3.Down);
        b.Normals(s0);
    }

    static void Ear(B b, float sx, Color skin)
    {
        var anchor = Surface(sx * Mathf.Pi * 0.5f + sx * 0.06f, 0.02f) + new Vector3(sx * 0.002f, 0f, 0f);
        var tilt = new Basis(Vector3.Right, 0.22f);
        const int nu = 14, nv = 5;
        int s0 = b.V.Count;
        for (int j = 0; j <= nv; j++)
        {
            float r = j / (float)nv;   // 0 = the centre (hollow), 1 = the rim
            for (int i = 0; i < nu; i++)
            {
                float a = Mathf.Tau * i / nu;
                float h = 0.028f, w = 0.017f;
                float lobe = Mathf.Sin(a) < 0f ? 1f - 0.15f * -Mathf.Sin(a) : 1f;
                var local = new Vector3(0f, Mathf.Sin(a) * h * r * lobe - 0.004f, Mathf.Cos(a) * w * r + 0.004f);
                float stand = r < 0.75f ? 0.002f + 0.004f * r : 0.007f + 0.004f * Mathf.Sin((r - 0.75f) / 0.25f * Mathf.Pi);   // a hollow, then the rim
                local.X = sx * stand;
                var c = skin.Lerp(skin.Darkened(0.25f).Lerp(new Color("#B0605A"), 0.2f), 0.6f * (1f - r));
                b.Add(anchor + tilt * local, c);
            }
        }
        for (int j = 0; j < nv; j++)
            for (int i = 0; i < nu; i++)
            {
                int i1 = (i + 1) % nu;
                int a = s0 + j * nu + i, bb = s0 + j * nu + i1, c = s0 + (j + 1) * nu + i, d = s0 + (j + 1) * nu + i1;
                b.Tri(a, bb, c, new Vector3(sx, 0f, 0f)); b.Tri(bb, d, c, new Vector3(sx, 0f, 0f));
            }
        b.Normals(s0);
        // the back of the ear (two-sided read from behind): a copy pushed in, facing the skull
        int s1 = b.V.Count;
        for (int v = s0 + nu * (nv - 1); v < s1; v++) b.Add(b.V[v] - new Vector3(sx * 0.004f, 0f, 0f), skin.Darkened(0.08f));
        for (int i = 0; i < nu; i++)
        {
            int i1 = (i + 1) % nu;
            int a = s1 + i, bb = s1 + i1, c = s1 + nu + i, d = s1 + nu + i1;
            b.Tri(a, bb, c, new Vector3(0f, 0f, 1f)); b.Tri(bb, d, c, new Vector3(0f, 0f, 1f));
        }
        b.Normals(s1);
    }

    static void Eye(B b, float sx, HumanRig.Look look, Color skin, Color hair)
    {
        float es = look.EyeScale;
        float re = 0.0128f * es;
        float t0 = 0.36f * sx, e0 = 0.13f;
        var surf = Surface(t0, e0);
        var centre = surf - Dir(t0, e0) * (re * 0.55f);
        var fwd = (Dir(t0, e0) * 0.2f + new Vector3(0f, 0f, -1f)).Normalized();   // both eyes look ahead
        var white = new Color("#E9E2D6");
        var iris = look.Eyes ?? new Color("#4A3426");
        var pupil = new Color("#141010");
        bool kin = look.Folk is "f_kin" or "f_kinhood";   // a wide dark iris, hardly any white
        Ball(b, centre, re, fwd, (dir, _) =>
        {
            float c = dir.Dot(fwd);
            return c > (kin ? 0.9f : 0.955f) ? pupil : c > (kin ? 0.66f : 0.83f) ? iris.Lerp(iris.Darkened(0.45f), S((0.9f - c) / 0.07f)) : white.Lerp(white.Darkened(0.2f), S((0.6f - c) / 0.6f));
        });
        // lids: shells round the ball, the upper one heavier, with a dark lash line on its edge
        var up = Vector3.Up;
        var lidC = skin.Darkened(0.06f);
        Ball(b, centre, re * 1.14f, fwd, (dir, _) => dir.Dot(up) > 0.42f - 0.15f * Mathf.Abs(dir.X) ? (dir.Dot(up) < 0.55f - 0.15f * Mathf.Abs(dir.X) ? pupil.Lerp(hair, 0.3f) : lidC) : (Color?)null);
        Ball(b, centre, re * 1.1f, fwd, (dir, _) => dir.Dot(up) < -0.62f ? skin.Darkened(0.1f) : (Color?)null);
        // brow: a strip above the socket following the skin, thick at the inside end
        int s0 = b.V.Count;
        const int n = 9;
        var browC = hair.Darkened(0.15f);
        for (int i = 0; i <= n; i++)
        {
            float u = i / (float)n;
            float t = sx * Mathf.Lerp(0.12f, 0.64f, u);
            float e = 0.285f + 0.035f * Mathf.Sin(u * Mathf.Pi * 0.9f) - 0.04f * u;
            float hgt = Mathf.Lerp(0.04f, 0.014f, u);
            b.Add(Surface(t, e + hgt * 0.5f) + Dir(t, e) * 0.0022f, browC);
            b.Add(Surface(t, e) + Dir(t, e) * 0.0042f, browC.Lightened(0.08f));
            b.Add(Surface(t, e - hgt * 0.5f) + Dir(t, e) * 0.0022f, browC);
        }
        for (int i = 0; i < n; i++)
            for (int r = 0; r < 2; r++)
            {
                int a = s0 + i * 3 + r, bb = a + 1, c = a + 3, d = c + 1;
                var o = b.V[a] - C;
                b.Tri(a, bb, c, o); b.Tri(bb, d, c, o);
            }
        b.Normals(s0);
    }

    /// <summary>A small UV ball; colour per direction (null leaves that patch out: lids are partial shells).</summary>
    static void Ball(B b, Vector3 centre, float r, Vector3 fwd, System.Func<Vector3, Vector3, Color?> colour)
    {
        int nu = Low ? 12 : 22, nv = Low ? 8 : 14;
        int s0 = b.V.Count;
        var basis = Basis.LookingAt(fwd, Vector3.Up);   // -Z of this basis = fwd
        var ids = new int[nv + 1, nu];
        for (int j = 0; j <= nv; j++)
            for (int i = 0; i < nu; i++)
            {
                float ph = Mathf.Pi * j / nv, th = Mathf.Tau * i / nu;
                var local = new Vector3(Mathf.Sin(ph) * Mathf.Cos(th), Mathf.Cos(ph), Mathf.Sin(ph) * Mathf.Sin(th));
                var dir = basis * local;
                var c = colour(dir, local);
                ids[j, i] = c.HasValue ? b.Add(centre + dir * r, c.Value) : -1;
            }
        for (int j = 0; j < nv; j++)
            for (int i = 0; i < nu; i++)
            {
                int i1 = (i + 1) % nu;
                int a = ids[j, i], bb = ids[j, i1], c = ids[j + 1, i], d = ids[j + 1, i1];
                if (a < 0 || bb < 0 || c < 0 || d < 0) continue;
                var o = b.V[a] - centre;
                b.Tri(a, bb, c, o); b.Tri(bb, d, c, o);
            }
        b.Normals(s0);
    }

    static void Mouth(B b, Color lip)
    {
        int s0 = b.V.Count;
        const int n = 8;
        var line = lip.Darkened(0.55f);
        for (int i = 0; i <= n; i++)
        {
            float u = i / (float)n, t = Mathf.Lerp(-0.17f, 0.17f, u);
            float e = -0.445f + 0.012f * (1f - Mathf.Cos((u - 0.5f) * Mathf.Pi)) * 0.5f;   // the corners turn up a touch
            float w = 0.0022f * (1f - 0.6f * Mathf.Abs(u - 0.5f) * 2f);
            var d = Dir(t, e);
            b.Add(Surface(t, e) + d * 0.0012f + Vector3.Up * w, line);
            b.Add(Surface(t, e) + d * 0.0012f - Vector3.Up * w, line);
        }
        for (int i = 0; i < n; i++) { int a = s0 + i * 2; b.Tri(a, a + 1, a + 2, Vector3.Forward); b.Tri(a + 1, a + 3, a + 2, Vector3.Forward); }
        b.Normals(s0);
    }

    /// <summary>How much of the skin at (t, e) a beard (or a moustache) covers, 0..1, soft at the edge.</summary>
    static float BeardMask(float t, float e, string kind)
    {
        float a = Mathf.Abs(t);
        float mou = S((0.3f - a) / 0.06f) * S((e + 0.44f) / 0.03f) * S((-0.3f - e) / 0.03f);   // over the upper lip
        if (kind == "moustache")
            return Mathf.Max(mou, S((0.32f - a) / 0.05f) * S((a - 0.17f) / 0.04f) * S((e + 0.54f) / 0.03f) * S((-0.38f - e) / 0.03f));   // and down past the corners
        float line = -0.32f + 0.3f * S((a - 0.35f) / 0.8f);   // the beard line climbs to the sideburns
        float beard = S((line - e) / 0.06f) * S((1.38f - a) / 0.1f) * S((e + 1.05f) / 0.1f);
        float lipGap = S((0.2f - a) / 0.04f) * S((e + 0.53f) / 0.025f) * S((-0.4f - e) / 0.025f);   // the mouth stays bare
        return Mathf.Max(mou, beard * (1f - lipGap));
    }

    /// <summary>A beard or moustache: a thin clumped shell over the lower face where <see cref="BeardMask"/> covers it.</summary>
    static void Beard(B b, Color hair, string kind)
    {
        int nt = Low ? 28 : 48, ne = Low ? 16 : 26;
        var ids = new int[ne + 1, nt + 1];
        var light = hair.Lightened(0.18f);
        int s0 = b.V.Count;
        for (int j = 0; j <= ne; j++)
            for (int i = 0; i <= nt; i++)
            {
                float t = Mathf.Lerp(-1.45f, 1.45f, i / (float)nt), e = Mathf.Lerp(-1.1f, -0.05f, j / (float)ne);
                float m = BeardMask(t, e, kind);
                if (m < 0.05f) { ids[j, i] = -1; continue; }
                float clump = 0.5f + 0.5f * Mathf.Sin(t * 23f + e * 11f);
                float h = (kind == "moustache" ? 0.003f : 0.0045f) * (0.4f + 0.6f * m) * (0.8f + 0.4f * clump) + 0.0008f;
                if (kind != "moustache") h += 0.004f * G(t, e, 0f, -0.86f, 0.4f, 0.14f);   // fuller at the chin
                ids[j, i] = b.Add(Surface(t, e) + Normal(t, e) * h, hair.Lerp(light, 0.3f * clump).Darkened(0.12f * (1f - m)));
            }
        for (int j = 0; j < ne; j++)
            for (int i = 0; i < nt; i++)
            {
                int a = ids[j, i], bb = ids[j, i + 1], c = ids[j + 1, i], d = ids[j + 1, i + 1];
                if (a < 0 || bb < 0 || c < 0 || d < 0) continue;
                var o = b.V[a] - C;
                b.Tri(a, bb, c, o); b.Tri(bb, d, c, o);
            }
        b.Normals(s0);
    }

    static void HairShell(B b, Color hair, string style)
    {
        int nt = Low ? 36 : 64, ne = Low ? 14 : 30;
        float thick = style switch { "cropped" => 0.004f, "tied" or "pinned" => 0.006f, "spiky" => 0.013f, "long" => 0.01f, _ => 0.008f };
        var light = hair.Lightened(0.22f);
        int s0 = b.V.Count;
        for (int j = 0; j <= ne; j++)
            for (int i = 0; i < nt; i++)
            {
                float t = Mathf.Lerp(-Mathf.Pi, Mathf.Pi, i / (float)nt);
                float hl = Hairline(t, style), top = Mathf.Pi / 2f - 0.02f;
                float v = j / (float)ne;
                float e = Mathf.Lerp(hl, top, v * v * 0.35f + v * 0.65f);   // rows crowd near the hairline (a clean edge)
                float k = S((e - hl) / 0.08f);
                float clump = 0.5f + 0.5f * Mathf.Sin(t * 13f + e * 5f + Mathf.Sin(e * 7f) * 1.5f);
                float h = 0.0012f + thick * (0.75f + 0.5f * clump) * k;
                if (style == "short") h += 0.01f * G(t, e, -0.3f, 0.5f, 0.35f, 0.14f) * k;   // the fringe's lift
                var p = Surface(t, e) + Normal(t, e) * h;
                var c = hair.Lerp(light, 0.3f * clump * k).Lerp(hair.Darkened(0.2f), 0.35f * (1f - k));
                b.Add(p, c);
            }
        for (int j = 0; j < ne; j++)
            for (int i = 0; i < nt; i++)
            {
                int i1 = (i + 1) % nt;
                int a = s0 + j * nt + i, bb = s0 + j * nt + i1, c = s0 + (j + 1) * nt + i, d = s0 + (j + 1) * nt + i1;
                var o = b.V[a] - C;
                b.Tri(a, bb, c, o); b.Tri(bb, d, c, o);
            }
        b.Normals(s0);
    }
}
