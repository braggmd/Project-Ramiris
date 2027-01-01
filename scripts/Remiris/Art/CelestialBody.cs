using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.AI;
using Remiris.Player;
using Remiris.Story;

namespace Remiris.Art;

/// <summary>[DRAFT - Claude] 12/31: the Celestial's own body for the last two tiers, after the art note Final_boss_Celestial_art_v1 (it fought in a
/// cultist's stand-in). A dark violet mass of several lobes hung in the air, about twenty limbs of different weights that droop and curl and are never
/// spread like a spider's, a crescent of pale eyes over the top with more scattered below, and a gaunt grey face, half swallowed, that comes and goes.
/// The limbs' ends are moved here one by one, in the world, so they drag behind it; the skin follows in the shader. Every attack is told by the limbs
/// and the eyes, and the face is out when it can be hurt freely. Looks only: the hit body, the numbers and the moves are the boss file's.</summary>
public partial class CelestialBody : Node3D
{
    public const int Limbs = 27, Heavy = 13, Trunk = 5, Sides = 9, Rings = 18, CrescentEyes = 15, OtherEyes = 17;
    public const float High = 5.9f, Big = 1.28f;   // the middle of the mass over the ground
    static readonly Color Grey = new("#77717A"), GreyLow = new("#3A3340"), Pale = new("#EFE9F6");
    public EnemyAI Foe { get; private set; }
    public BossMoves Moves { get; private set; }
    /// <summary>0 swallowed, 1 all the way out.</summary>
    public float Face { get; private set; }
    /// <summary>0 as it hangs, 1 as high as its limbs go (the middle of the front ones).</summary>
    public float Raised { get; private set; }
    public string Pose { get; private set; } = "idle";
    public int Triangles { get; private set; }
    public float Blinked { get; private set; }

    sealed class Limb
    {
        public Vector3 Root, Out, Rest; public float Long, Thick, Turn, Own; public bool Stands, Front;
        public Vector3 Tip, Speed, Foot; public float Step = 1f, Lift; public Vector3 From;
    }
    readonly List<Limb> _limbs = new();
    readonly Vector3[] _ctrl = new Vector3[112];
    ShaderMaterial _skin; MeshInstance3D _face; MultiMesh _eyes; OmniLight3D _glow; readonly List<(Vector3 At, Vector3 Out, float Size, float Own)> _eyeAt = new();
    Node3D _hang; Vector3 _brow; float _t, _limp, _flinch, _drop, _faceIn = 6f, _shut; bool _placed;
    static Shader _skinShader, _eyeShader; static ArrayMesh _flesh, _faceMesh; static List<Vector3> _roots;

    public static bool Is(string boss) => boss is "celestial_sky" or "celestial_land";

    /// <summary>Put it on the foe in place of the stand-in.</summary>
    public static CelestialBody Dress(EnemyAI e)
    {
        foreach (var n in e.GetChildren()) if (n is ProxyFoe || n is Remiris.Combat.CombatAnimDriver || n is CelestialBody) { e.RemoveChild(n); n.QueueFree(); }
        var b = ProxyArt.Mark(new CelestialBody { Name = ProxyArt.LookName, Foe = e }); e.AddChild(b);
        ProxyArt.HideGreybox(e, n => n == b || n is Remiris.World.StatusHost || n.Name.ToString() is var s && (s.Contains("Chain") || s.Contains("Ward") || s.Contains("Tell") || s == "SightCone"));
        // a shot at the mass hits it as well as one at the trunk
        e.AddChild(new CollisionShape3D { Name = "Mass", Shape = new SphereShape3D { Radius = 1.9f }, Position = new Vector3(0f, High, 0f) });
        return b;
    }

    // ------------------------------------------------------------------ the shape
    static readonly (Vector3 At, Vector3 R)[] Lobes =
    {
        (new(0f, 0f, 0f), new(1.35f, 1.15f, 1.25f)), (new(-1.15f, 0.3f, 0.3f), new(0.85f, 0.75f, 0.85f)), (new(1.05f, -0.25f, 0.5f), new(0.95f, 0.95f, 0.85f)), (new(0.35f, 1.1f, 0.45f), new(0.95f, 0.8f, 0.85f)),
        (new(-0.55f, 0.95f, 0.75f), new(0.7f, 0.65f, 0.7f)), (new(-0.5f, -0.75f, -0.45f), new(0.8f, 0.7f, 0.75f)), (new(0.7f, -0.8f, -0.1f), new(0.7f, 0.8f, 0.75f)), (new(-0.25f, 0f, 1.35f), new(0.9f, 0.8f, 0.7f)), (new(0.75f, 0.35f, -0.65f), new(0.65f, 0.6f, 0.6f)),
    };
    /// <summary>How far outside the mass a point is (below 0 inside): the lobes melted into each other.</summary>
    static float Away(Vector3 p)
    {
        float s = 0f; p /= Big; foreach (var (at, r) in Lobes) s += Mathf.Exp(-((p - at) / r).Length() * 9f + 9f);
        return -Mathf.Log(Mathf.Max(1e-9f, s)) / 9f;
    }
    static Vector3 Skin(Vector3 way, out Vector3 n)
    {
        float a = 0f, b = 5f; for (int i = 0; i < 22; i++) { float m = (a + b) * 0.5f; if (Away(way * m) < 0f) a = m; else b = m; }
        var p = way * a; const float e = 0.03f;
        n = new Vector3(Away(p + Vector3.Right * e) - Away(p - Vector3.Right * e), Away(p + Vector3.Up * e) - Away(p - Vector3.Up * e), Away(p + Vector3.Back * e) - Away(p - Vector3.Back * e)).Normalized(); return p;
    }
    static ArrayMesh Lay(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<Vector2> uv2, List<Color> c, List<int> ix)
    {
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max);
        a[(int)Mesh.ArrayType.Vertex] = v.ToArray(); a[(int)Mesh.ArrayType.Normal] = n.ToArray(); if (uv != null) a[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); if (uv2 != null) a[(int)Mesh.ArrayType.TexUV2] = uv2.ToArray(); if (c != null) a[(int)Mesh.ArrayType.Color] = c.ToArray(); a[(int)Mesh.ArrayType.Index] = ix.ToArray();
        var m = new ArrayMesh(); m.Surface(Mesh.PrimitiveType.Triangles, a); GC.KeepAlive(a); return m;
    }
    static void Grid(List<int> ix, int from, int rows, int cols)
    {   // rows x cols quads over (rows + 1) x (cols + 1) points
        for (int j = 0; j < rows; j++) for (int i = 0; i < cols; i++) { int a = from + j * (cols + 1) + i, b = a + 1, c = a + cols + 2, d = a + cols + 1; ix.AddRange(new[] { a, b, c, a, c, d }); }
    }

    static (float Long, float Thick) Weigh(int i) => i < Heavy ? (6.1f, 0.5f - 0.045f * (i * 3 % 7)) : (2.8f + (i * 7 % 9) * 0.36f, 0.13f + 0.026f * (i * 5 % 7));

    static ArrayMesh Flesh()
    {
        if (_flesh != null) return _flesh;
        List<Vector3> v = new(), n = new(); List<Vector2> uv = new(), u2 = new(); var ix = new List<int>(); const int A = 60, T = 36;
        for (int j = 0; j <= T; j++) for (int i = 0; i <= A; i++) { float t = Mathf.Pi * j / T, a = Mathf.Tau * i / A; v.Add(Skin(new Vector3(Mathf.Sin(t) * Mathf.Sin(a), -Mathf.Cos(t), Mathf.Sin(t) * Mathf.Cos(a)), out var nn)); n.Add(nn); uv.Add(Vector2.Zero); u2.Add(new Vector2(-1f, 0f)); }
        Grid(ix, 0, T, A); for (int k = 0; k < ix.Count; k += 3) (ix[k + 1], ix[k + 2]) = (ix[k + 2], ix[k + 1]);   // Godot's front faces run clockwise
        for (int l = 0; l < Limbs; l++)
        {
            int from = v.Count; float thick = Weigh(l).Thick;
            for (int j = 0; j <= Rings; j++) for (int i = 0; i <= Sides; i++)
            {
                float t = j / (float)Rings, a = Mathf.Tau * i / Sides, r = thick * (Mathf.Pow(1f - t, 0.8f) * 0.94f + 0.06f) * (1f + 0.9f * Mathf.Exp(-t * 14f)) * (j == Rings ? 0.05f : 1f);
                v.Add(new Vector3(Mathf.Cos(a), -t * 3f, Mathf.Sin(a)) * 0.5f); n.Add(Vector3.Up); uv.Add(new Vector2(t, a)); u2.Add(new Vector2(l, r));
            }
            Grid(ix, from, Rings, Sides);
        }
        _flesh = Lay(v, n, uv, u2, null, ix); _flesh.CustomAabb = new Aabb(new Vector3(-9f, -9f, -9f), new Vector3(18f, 18f, 18f)); return _flesh;
    }

    /// <summary>A gaunt face, faces -Z, about a metre high: brow, sunk eyes, a long nose, hollow cheeks, a mouth a little open.</summary>
    static ArrayMesh FaceMesh()
    {
        if (_faceMesh != null) return _faceMesh;
        const int W = 38, H = 52; List<Vector3> v = new(), n = new(); var c = new List<Color>(); var ix = new List<int>();
        static float G(float x, float y, float cx, float cy, float sx, float sy) => Mathf.Exp(-((x - cx) * (x - cx) / (sx * sx) + (y - cy) * (y - cy) / (sy * sy)));
        static float Deep(float x, float y)
        {   // x -1..1 across, y -1..1 up; how far the skin stands out
            float m = Mathf.Abs(x), jaw = y < -0.1f ? 1f - 0.36f * Mathf.Pow((-0.1f - y) / 0.9f, 1.3f) : 1f, d = Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / (jaw * jaw) * 0.98f - y * y * 0.9f)) * 0.62f;
            d += 0.07f * G(m, y, 0.34f, 0.27f, 0.3f, 0.075f) - 0.26f * G(m, y, 0.36f, 0.08f, 0.185f, 0.13f);            // brow, sockets
            d += 0.23f * G(x, y, 0f, -0.16f, 0.1f, 0.13f) + 0.12f * G(x, y, 0f, 0.05f, 0.075f, 0.2f);                    // nose
            d += 0.09f * G(m, y, 0.6f, -0.09f, 0.17f, 0.075f) - 0.17f * G(m, y, 0.52f, -0.42f, 0.17f, 0.24f);            // cheekbone, hollow
            d += 0.05f * G(x, y, 0f, -0.46f, 0.22f, 0.05f) + 0.06f * G(x, y, 0f, -0.66f, 0.2f, 0.05f) - 0.16f * G(x, y, 0f, -0.555f, 0.19f, 0.042f);   // lips and the dark between
            d += 0.08f * G(x, y, 0f, -0.86f, 0.18f, 0.09f) - 0.05f * G(m, y, 0.72f, 0.42f, 0.14f, 0.22f); return d;       // chin, temples
        }
        static Vector3 On(float x, float y) => new(x * 0.4f * (y < -0.1f ? 1f - 0.36f * Mathf.Pow((-0.1f - y) / 0.9f, 1.3f) : 1f), y * 0.6f, -Deep(x * (y < -0.1f ? 1f - 0.36f * Mathf.Pow((-0.1f - y) / 0.9f, 1.3f) : 1f), y) * 0.5f);
        for (int j = 0; j <= H; j++) for (int i = 0; i <= W; i++)
        {
            float x = Mathf.Lerp(-1f, 1f, i / (float)W), y = Mathf.Lerp(-1f, 1f, j / (float)H), r = Mathf.Sqrt(x * x + y * y), m = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)); if (r > 0f) { x *= m / r; y *= m / r; }   // the square bent round
            v.Add(On(x, y)); const float e = 0.012f; var nn = (On(x, y + e) - On(x, y - e)).Cross(On(x + e, y) - On(x - e, y)).Normalized(); n.Add(nn.Z > 0f ? -nn : nn);
            float edge = Mathf.SmoothStep(0.62f, 0.95f, m + 0.1f * Mathf.Sin(Mathf.Atan2(y, x) * 5f)), dark = 0.85f * G(Mathf.Abs(x), y, 0.36f, 0.07f, 0.17f, 0.11f) + 0.95f * G(x, y, 0f, -0.555f, 0.2f, 0.035f) + 0.35f * G(Mathf.Abs(x), y, 0.52f, -0.42f, 0.17f, 0.24f);
            c.Add(Grey.Lerp(new Color("#120A18"), Mathf.Clamp(dark, 0f, 1f)).Lerp(GreyLow, 0.25f * Mathf.Abs(Mathf.Sin(x * 9f + y * 4f))).Lerp(new Color("#1E1430"), edge));   // its edge is the flesh it lies in
        }
        Grid(ix, 0, H, W); _faceMesh = Lay(v, n, null, null, c, ix); return _faceMesh;
    }

    public override void _Ready()
    {
        _hang = ProxyArt.Mark(new Node3D { Name = "Hang", Position = new Vector3(0f, High, 0f) }); AddChild(_hang);
        _skinShader ??= EngineCalls.Load<Shader>("res://art/toon/celestial.gdshader"); _eyeShader ??= EngineCalls.Load<Shader>("res://art/toon/celestial_eye.gdshader");
        _skin = new ShaderMaterial { Shader = _skinShader };
        var flesh = Flesh(); _hang.AddChild(ProxyArt.Mark(new MeshInstance3D { Name = "Flesh", Mesh = flesh, MaterialOverride = _skin }));
        _face = ProxyArt.Mark(new MeshInstance3D { Name = "Face", Mesh = FaceMesh(), MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = 0.62f, CullMode = BaseMaterial3D.CullModeEnum.Disabled, EmissionEnabled = true, Emission = new Color("#6A606E"), EmissionEnergyMultiplier = 0.3f } }); _hang.AddChild(_face);
        _glow = new OmniLight3D { Name = "FaceLight", LightColor = new Color("#CFC4DC"), OmniRange = 4.5f, LightEnergy = 0f, LightSpecular = 0.2f, Position = new Vector3(0.3f, 0.5f, -4f) }; _hang.AddChild(_glow);   // with the light behind it the face would be lost
        // the crescent, ear to ear over the brow, largest in the middle; the rest wherever the flesh let them through
        _brow = Skin(new Vector3(0.12f, -0.12f, -1f).Normalized(), out _); var rng = new RandomNumberGenerator { Seed = 41 };
        void Eye(Vector3 way, float size) { var at = Skin(way.Normalized(), out var o); _eyeAt.Add((at - o * size * 0.25f, o, size, rng.RandfRange(0f, 30f))); }
        for (int i = 0; i < CrescentEyes; i++) { float u = i / (CrescentEyes - 1f) * 2f - 1f, a = u * 1.45f; Eye(new Vector3(Mathf.Sin(a), 0.62f - 0.42f * u * u, -Mathf.Cos(a)), Mathf.Lerp(0.2f, 0.09f, Mathf.Abs(u)) * new[] { 1f, 0.55f, 0.8f, 0.62f }[i % 4]); }
        for (int i = 0; i < OtherEyes; i++) { float a = rng.RandfRange(0f, Mathf.Tau), y = rng.RandfRange(-0.55f, 0.95f); if (Mathf.Abs(Mathf.Wrap(a - Mathf.Pi, -Mathf.Pi, Mathf.Pi)) < 0.5f && y < 0.35f) a += 1.2f; Eye(new Vector3(Mathf.Sin(a), y, Mathf.Cos(a)), rng.RandfRange(0.05f, 0.13f)); }
        _eyes = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = new SphereMesh { Radius = 1f, Height = 2f, RadialSegments = 12, Rings = 8 }, InstanceCount = _eyeAt.Count };
        _hang.AddChild(ProxyArt.Mark(new MultiMeshInstance3D { Name = "Eyes", Multimesh = _eyes, MaterialOverride = new ShaderMaterial { Shader = _eyeShader }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }));
        for (int i = 0; i < Limbs; i++)
        {
            var (lng, thick) = Weigh(i); bool heavy = i < Heavy; float own = i * 2.39f, a;
            var l = new Limb { Long = lng, Thick = thick, Own = own, Turn = Mathf.Sin(own) };
            if (i < Trunk) { a = i * Mathf.Tau / Trunk + 0.3f; l.Root = new Vector3(Mathf.Sin(a) * 0.5f, -1.2f, Mathf.Cos(a) * 0.5f); a += 0.9f; l.Rest = new Vector3(Mathf.Sin(a) * 0.62f, -High + 0.08f + (i == 3 ? 0.9f : 0f), Mathf.Cos(a) * 0.62f); }   // the trunk: a few that hang together to the ground
            else
            {
                int q = i - Trunk; a = heavy ? Mathf.Pi + (q % 2 == 0 ? -1f : 1f) * (0.75f + q / 2 * 0.62f + 0.16f * (q * 5 % 3)) : i * 2.399f;   // the front stays open enough to see the face through
                float y = heavy ? -0.55f + 0.32f * (q * 3 % 4) : -0.75f + 0.8f * (i * 5 % 11) / 10f; l.Root = Skin(new Vector3(Mathf.Sin(a), y, Mathf.Cos(a)).Normalized(), out _) * 0.86f;
                float reach = heavy ? new[] { 2.2f, 3.9f, 2.7f, 2.1f, 4.6f, 2.5f, 3.3f, 1.9f }[q % 8] : 1.7f + lng * 0.16f; l.Rest = new Vector3(Mathf.Sin(a) * reach, heavy ? -High + 0.08f : l.Root.Y - lng * 0.82f, Mathf.Cos(a) * reach);
            }
            l.Out = (l.Root with { Y = 0f }).Normalized(); l.Stands = heavy; l.Front = l.Out.Z < -0.15f && i >= Trunk; _limbs.Add(l);
        }
        Triangles = flesh.SurfaceGetArrayIndexLen(0) / 3 + _faceMesh.SurfaceGetArrayIndexLen(0) / 3;
        if (Foe?.Health != null) Foe.Health.OnDamaged += Hurt;
        Settle();
    }
    public override void _ExitTree() { if (Foe != null && IsInstanceValid(Foe) && Foe.Health != null) Foe.Health.OnDamaged -= Hurt; }
    void Hurt(float amount, Node _) { if (amount > 0.5f) { _flinch = 1f; _shut = 0.16f; } }

    void Settle() { if (!IsInsideTree()) return; foreach (var l in _limbs) { l.Tip = l.Foot = l.From = _hang.ToGlobal(l.Rest); l.Speed = Vector3.Zero; } _placed = true; }

    // ------------------------------------------------------------------ how it moves
    static float Ease(float t) => t * t * (3f - 2f * t);

    /// <summary>Tests and pictures: hold a pose, how far into it (0..1 the tell, 1..2 the blow).</summary>
    public (string Pose, float At)? Hold;

    (string, float) Read()
    {
        if (Hold is { } h) return h;
        if (Foe == null || !IsInstanceValid(Foe) || Foe.Health == null || Foe.Health.IsDead) return ("still", 1f);
        if (Moves == null || !IsInstanceValid(Moves)) Moves = Foe.GetNodeOrNull<BossRunner>("BossRunner")?.Moves;
        if (Moves == null) return ("idle", 0f);
        if (Moves.PulledDown) return ("fall", 1f);
        if (Moves.Withdrawn) return ("still", 1f);
        if (Moves.CalmLeft > 0f) return ("open", 1f);
        if (Moves.Current is not { } m || Moves.Now == BossMoves.Step.Idle) return ("idle", 0f);
        string pose = m.Id switch { "sky_tear" => "tear", "sin_orbs" => "gather", "sin_storm" => "gather", "horizon_fold" => "fold", "mirror_flight" => "face", "pull_down" => "fall", "paper_ground" => "lift", "grasp" => "grasp", "its_edge" => "edge", _ => "tear" };
        return Moves.Now switch { BossMoves.Step.Windup => (pose, 1f - Mathf.Clamp(Moves.WindupLeft / Mathf.Max(0.01f, m.Windup), 0f, 1f)), BossMoves.Step.Active => (pose, 2f), _ => ("open", 1f) };
    }

    public override void _Process(double delta) => Tick((float)delta);

    public void Tick(float d)
    {
        if (!IsInsideTree() || _skin == null || d <= 0f) return; d = Mathf.Min(d, 0.05f);
        if (!_placed || _limbs[0].Tip.DistanceTo(_hang.GlobalPosition) > 14f) Settle();   // put somewhere else at once: no limb is left behind
        _t += d; (Pose, float at) = Read(); float tell = Ease(Mathf.Clamp(at, 0f, 1f)); bool blow = at > 1f, soft = Pose is "open" or "still";
        _limp = Mathf.MoveToward(_limp, soft ? 1f : 0f, d * 2.4f); _flinch = Mathf.MoveToward(_flinch, 0f, d * 3.5f); _shut -= d;
        _drop = Mathf.MoveToward(_drop, Pose switch { "open" => 0.75f, "still" => 1.5f, "lift" => 0.5f * tell, "grasp" => 0.35f * tell, _ => 0f }, d * 2.6f);
        _hang.Position = new Vector3(Mathf.Sin(_t * 0.43f) * 0.12f, High - _drop + Mathf.Sin(_t * 0.8f) * 0.14f * (1f - _limp), 0f) + Vector3.Back * _flinch * 0.16f;
        _hang.Rotation = new Vector3(Mathf.Sin(_t * 0.37f) * 0.03f + (soft ? -0.16f * _limp : 0f) + 0.1f * _flinch, Mathf.Sin(_t * 0.29f) * 0.05f, Mathf.Sin(_t * 0.51f) * 0.035f);
        // the face: out for the player to see when it is open to be hurt, and when it means to strike as a man would; else it surfaces now and then
        _faceIn -= d; if (_faceIn < -3f) _faceIn = 7f; float want = Pose switch { "open" or "still" or "edge" or "face" => 1f, "idle" => _faceIn < 0f ? 0.72f : 0f, _ => 0.1f };
        Face = Mathf.MoveToward(Face, want, d * (want > Face ? 1.9f : 0.8f)); float f = Ease(Face);
        _face.Position = _brow + new Vector3(0f, 0f, Mathf.Lerp(0.6f, 0.16f, f)); _face.Rotation = new Vector3(Mathf.Lerp(0.35f, 0.1f, f), Mathf.Sin(_t * 0.33f) * 0.1f, 0.13f); _face.Scale = Vector3.One * 1.4f; _face.Visible = f > 0.02f; _glow.LightEnergy = f * 1.5f; _glow.Visible = f > 0.02f;
        Vector3 target = Foe?.Target?.Body is { } b && IsInstanceValid(b) ? _hang.ToLocal(b.GlobalPosition + Vector3.Up) : new Vector3(0f, -High + 1f, -6f); var flat = (target with { Y = 0f }).Normalized();
        for (int i = 0; i < Limbs; i++) Move(_limbs[i], i, d, tell, blow, target, flat);
        _skin.SetShaderParameter("ctrl", _ctrl); _skin.SetShaderParameter("limp", _limp); _skin.SetShaderParameter("breath", 1f + _flinch * 2.2f + (Pose == "gather" ? tell : 0f));
        float up = 0f; int front = 0; foreach (var l in _limbs) if (l.Front) { front++; up += Mathf.Clamp((_hang.ToLocal(l.Tip).Y + High) / (High * 1.6f), 0f, 1f); } Raised = up / Mathf.Max(1, front);
        Look(d, target, tell, blow);
    }

    void Move(Limb l, int i, float d, float tell, bool blow, Vector3 target, Vector3 flat)
    {
        var rest = l.Rest + new Vector3(0f, l.Stands ? _drop : 0f, 0f); float stiff = l.Stands ? 26f : 13f, raise = 0f; var goal = rest; bool plant = l.Stands && i >= Trunk;
        if (!l.Stands) goal += new Vector3(Mathf.Sin(_t * 0.7f + l.Own) * 0.45f, Mathf.Sin(_t * 0.5f + l.Own * 2f) * 0.3f, Mathf.Cos(_t * 0.6f + l.Own) * 0.45f) * (1f - _limp);
        bool trunk = i < Trunk; Vector3 side = new(-flat.Z, 0f, flat.X);
        if (!trunk) switch (Pose)
        {
            case "tear":   // both hands of it go up over its head, and come down apart
                if (!l.Front && !l.Stands) break; plant = false; float s = l.Out.X >= 0f ? 1f : -1f; stiff = blow ? 60f : 20f;
                goal = blow ? new Vector3(s * (3f + l.Long * 0.35f), -High + 0.9f + i % 3, -1.9f) : rest.Lerp(new Vector3(s * (0.25f + 0.12f * (i % 4)), 3.2f + 0.45f * (i % 5), -1.1f), tell); raise = blow ? 0.3f : tell; break;
            case "gather":   // everything folds in round it while the seven colours light
                plant = false; goal = rest.Lerp(new Vector3(l.Out.X * 1.9f, -0.5f + 0.4f * (i % 4), l.Out.Z * 1.9f), tell * (blow ? 0.85f : 1f)); if (blow) goal += l.Out * (0.7f + 0.5f * Mathf.Sin(_t * 5f + l.Own)); raise = tell * 0.7f; stiff = 18f; break;
            case "fold":   // the limbs take hold of the horizon on both sides and lift it
                plant = false; float h = l.Out.X >= 0f ? 1f : -1f; goal = rest.Lerp(new Vector3(h * (4f + l.Long * 0.35f), blow ? 3.4f : -2.4f + 1.6f * tell, l.Out.Z * 1.2f), tell); raise = blow ? 0.8f : tell * 0.3f; stiff = blow ? 7f : 18f; break;
            case "lift":   // down into the ground, and up with it
                plant = false; goal = blow ? rest + new Vector3(0f, 1.9f + 0.2f * (i % 3), 0f) : rest + l.Out * 0.9f * tell; stiff = blow ? 22f : 30f; raise = blow ? 0.35f : 0f; break;
            case "grasp":   // one hand made of many, open, then shut on whoever is there
                if (!l.Front) break; plant = false; stiff = blow ? 80f : 22f; float fan = (i * 0.77f % 2f - 1f);
                goal = blow ? target + side * fan * 0.35f + Vector3.Down * (0.3f + 0.2f * (i % 3)) : rest.Lerp(flat * 2.4f + side * fan * 2.3f + new Vector3(0f, -0.6f + 1.1f * Mathf.Cos(fan * 1.5f), 0f), tell); raise = blow ? 0.1f : tell * 0.8f; break;
            case "edge":   // one limb straight as a blade, the rest hold still
                if (i != Trunk) break; plant = false; stiff = blow ? 95f : 24f; goal = blow ? target + flat * 0.4f : rest.Lerp(-flat * 0.6f + side * 1.6f + new Vector3(0f, 1.7f, 0f), tell); raise = blow ? 0f : tell; break;
            case "fall":   // it hangs on to nothing: everything streams up past it
                plant = false; goal = rest.Lerp(l.Root + l.Out * (0.8f + 0.2f * (i % 3)) + Vector3.Up * l.Long * (0.7f + 0.1f * (i % 3)), tell); raise = tell; stiff = 9f; break;
            case "open" or "still": plant = false; if (l.Stands) goal = rest + l.Out * 1.1f; else goal = l.Root + l.Out * 0.5f + Vector3.Down * Mathf.Min(l.Long * 0.95f, High - 0.1f - _drop + l.Root.Y); stiff = 11f; break;
        }
        l.Lift = Mathf.MoveToward(l.Lift, raise, d * 4f);
        var world = _hang.ToGlobal(goal);
        if (plant)
        {   // a heavy one stays where it was put down until the body has gone on, then it is dragged after
            if (l.Step >= 1f && (world - l.Foot with { Y = world.Y }).Length() > 1.15f + 0.12f * (i % 4)) { l.Step = 0f; l.From = l.Foot; }
            if (l.Step < 1f) { l.Step = Mathf.Min(1f, l.Step + d * 2.4f); l.Foot = l.From.Lerp(world, Ease(l.Step)) + Vector3.Up * Mathf.Sin(l.Step * Mathf.Pi) * 0.45f; }
            world = l.Foot; stiff = 60f;
        }
        else { l.Foot = l.Tip; l.Step = 1f; }
        // a weight on a spring: it lags, swings past and comes back
        float damp = 2f * Mathf.Sqrt(stiff) * (l.Stands || raise > 0f ? 0.9f : 0.55f); l.Speed += ((world - l.Tip) * stiff - l.Speed * damp) * d; l.Tip += l.Speed * d;
        if (Foe != null) l.Tip = l.Tip with { Y = Mathf.Max(l.Tip.Y, Foe.GlobalPosition.Y + 0.04f) };
        Vector3 p0 = l.Root, p3 = _hang.ToLocal(l.Tip), across = p3 - p0; float len = across.Length(), slack = Mathf.Max(0f, l.Long * 1.12f - len);
        // hanging it bellies out and curls under; raised it arches over and the end droops
        var curl = new Vector3(-l.Out.Z, 0f, l.Out.X) * l.Turn * (0.35f + slack * 0.5f);
        Vector3 p1 = p0 + l.Out * (0.75f + slack * 0.35f) + Vector3.Up * Mathf.Lerp(0.1f, l.Long * 0.5f, l.Lift), p2 = p3 + Vector3.Up * Mathf.Lerp(len * 0.34f, 0.9f + slack * 0.3f, l.Lift) + l.Out * Mathf.Lerp(0.35f + slack * 0.3f, 0.2f, l.Lift) + curl;
        if (trunk) { p1 = p0 + Vector3.Down * 1.2f + l.Out * 0.25f; p2 = p3 + Vector3.Up * 1.1f - l.Out * 0.2f; }
        int k = i * 4; _ctrl[k] = p0; _ctrl[k + 1] = p1; _ctrl[k + 2] = p2; _ctrl[k + 3] = p3;
    }

    static readonly Color[] Sins = CelestialSins.Seven.Select(s => Remiris.Shared.PolarityVisuals.Color(s.Pol)).ToArray();
    void Look(float d, Vector3 target, float tell, bool blow)
    {
        Blinked = 0f;
        for (int i = 0; i < _eyeAt.Count; i++)
        {
            var (at, o, size, own) = _eyeAt[i]; float beat = Mathf.PosMod(_t + own, 5f + own % 3f), lid = beat < 0.16f ? Mathf.Abs(beat - 0.08f) / 0.08f : 1f;
            if (_shut > 0f) lid = 0.12f; if (Pose == "still") lid = Mathf.Min(lid, 0.35f); if (lid < 0.5f) Blinked++;
            var see = (target - at).Normalized(); var way = (o + see * Mathf.Clamp(o.Dot(see) + 0.35f, 0f, 1f) * 1.3f).Normalized();   // each follows the player as far as it can turn
            var basis = Basis.LookingAt(way, Mathf.Abs(way.Y) > 0.97f ? Vector3.Right : Vector3.Up); float wide = 1f + (Pose is "tear" or "fold" or "grasp" ? 0.25f * tell : 0f);
            _eyes.SetInstanceTransform(i, new Transform3D(basis * Basis.FromScale(new Vector3(size, size * Mathf.Max(0.06f, lid), size) * wide), at));
            var c = Pale; if (Pose == "gather") c = Pale.Lerp(Sins[i % 7], tell); else if (Pose is "tear" or "grasp" or "edge" or "fold" && blow) c = new Color(1f, 1f, 1f);
            _eyes.SetInstanceColor(i, c);
        }
    }
}
