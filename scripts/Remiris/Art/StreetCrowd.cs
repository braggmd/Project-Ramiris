using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Characters;

namespace Remiris.Art;

/// <summary>
/// 12/30: draws a street's people (City/DistrictLife) as real townsfolk for about a dozen draws, however many are out.
/// A <see cref="Kind"/> is one person from CrowdLooks (job, district, variant): their crowd mesh with the bones packed
/// into the vertices, and their walk, run and stand baked once from the same rig every other townsperson uses. One
/// MultiMesh per kind; art/toon/street_crowd.gdshader poses each instance on the GPU, so nobody here costs a skeleton.
/// Height, dye and the place in the stride vary per person. Kinds are built off the main thread, and nobody is drawn as
/// a kind that is not ready yet. A close-up, talking person still wants a real rig (LivingBodies.Folk).
/// </summary>
public partial class StreetCrowd : Node3D
{
    public const int KindsMax = 12;       // PROTOTYPE: person-kinds in one street (one draw each, plus shadows)
    public const int WalkFrames = 16, RunFrames = 12, IdleFrames = 24;
    const int StepsPerFrame = 10;         // rig poses baked per drawn frame while a kind is being made
    public const int NearKinds = 5;       // PROTOTYPE: kinds drawn whole at once (a second draw for each)
    public const float NearReach = 10f;   // PROTOTYPE m from the camera: whole mesh inside, the lighter one past it
    const float RunSpeed = 2.8f;          // rig m/s the run is baked at (the NPC gait's full sprint)

    /// <summary>Real bodies in the street (off with --old-folk or --peg-crowd: the capsules).</summary>
    public static bool On => LivingBodies.Crowd && !Pegs;
    static readonly bool Pegs = Array.IndexOf(OS.GetCmdlineUserArgs(), "--peg-crowd") >= 0;

    /// <summary>One person of the crowd: who they are and where they are in their step.</summary>
    public struct Walker
    {
        public Kind Kind;
        public float Height, Phase, Move, Run, Who;
        public Vector3 Facing;
    }

    public sealed class Kind
    {
        public string Job, District; public int Variant;
        public CrowdLooks.Person Person;
        /// <summary>Up close, and past <see cref="NearReach"/> (the same person at a level of detail; a MultiMesh picks one level for everybody).</summary>
        public ArrayMesh Mesh, Far;
        public ShaderMaterial Mat;
        public ImageTexture Poses;
        public bool Ready;
        /// <summary>Metres one full cycle (two steps) covers at height 1.83.</summary>
        public float WalkCycle, RunCycle;
        public float IdleLength = 3f;
        /// <summary>Tests: how far the feet travel under the body in one step of the baked walk (m).</summary>
        public float WalkReach;
        volatile ArrayMesh _made; ArrayMesh _madeFar; volatile bool _making, _failed;
        Baker _baker;

        public void Prepare(Node3D under, int steps)
        {
            if (Ready || _failed) return;
            if (Mesh == null)
            {
                if (_made != null) { Far = _madeFar; Mesh = _made; }
                else
                {
                    if (_making) return;
                    if (!LivingBodies.Immediate && !SkinnedBody.CrowdReady(Person.Look, Person.Shape)) return;
                    var src = SkinnedBody.CrowdMeshOf(Person.Look, Person.Shape);
                    if (src == null) return;
                    _making = true;
                    var look = Person.Look;
                    void Work()
                    {
                        try { var (near, far) = Pack(src, look); _madeFar = far; _made = near; }
                        catch (Exception e) { _failed = true; GD.PushWarning($"[street crowd] {Job} {Variant}: {e.Message}"); }
                        _making = false;
                    }
                    if (LivingBodies.Immediate) Work(); else Remiris.Core.Workers.Run(Work);
                    return;
                }
            }
            _baker ??= new Baker(this, under);
            if (!_baker.Step(steps)) return;
            _baker = null;
            Mat = new ShaderMaterial { Shader = Shader };
            Mat.SetShaderParameter("poses", Poses);
            Mat.SetShaderParameter("idle_len", IdleLength);
            Mat.SetShaderParameter("frames", new Vector3I(WalkFrames, RunFrames, IdleFrames));
            Mesh.SurfaceSetMaterial(0, Mat); Far.SurfaceSetMaterial(0, Mat);
            Ready = true;
        }
        public void Drop() { _baker?.Free(); _baker = null; }
    }

    static Shader _shader;
    static Shader Shader => _shader ??= GD.Load<Shader>("res://art/toon/street_crowd.gdshader");
    static readonly Dictionary<string, Kind> Cache = new();

    public static Kind KindFor(string job, string district, int variant)
    {
        variant = (variant % CrowdLooks.Variants + CrowdLooks.Variants) % CrowdLooks.Variants;
        string key = $"{job}|{district}|{variant}";
        if (Cache.TryGetValue(key, out var k)) return k;
        if (Cache.Count > 72) Cache.Clear();   // the street in use keeps its own
        return Cache[key] = new Kind { Job = job, District = district, Variant = variant, Person = CrowdLooks.For(job, district, variant) };
    }

    // ---------------------------------------------------------------- the street
    public readonly List<Kind> Kinds = new();
    readonly Dictionary<(Kind, bool near), MultiMeshInstance3D> _draw = new();
    readonly Dictionary<(Kind, bool near), int> _n = new();
    readonly HashSet<Kind> _near = new(), _nearNow = new();   // who holds a place among the whole ones, and who used it this frame
    Vector3 _cam; bool _hasCam;
    int _cap;

    public static StreetCrowd Make(IEnumerable<Kind> kinds, int most)
    {
        var s = new StreetCrowd { Name = "StreetCrowd", TopLevel = true, _cap = most };
        s.Kinds.AddRange(kinds.Distinct().Take(KindsMax));
        return s;
    }

    public override void _Ready() => GlobalTransform = Transform3D.Identity;
    public override void _ExitTree() { foreach (var k in Kinds) k.Drop(); }

    public int ReadyKinds => Kinds.Count(k => k.Ready);
    /// <summary>People drawn now, and the draws they take (tests).</summary>
    public int Shown { get; private set; }
    public int Draws => _draw.Values.Count(m => m.Visible);

    /// <summary>Build a little more of the next kind, and start a new frame of people.</summary>
    public void Begin()
    {
        foreach (var k in Kinds)
        {
            if (k.Ready) continue;
            k.Prepare(this, LivingBodies.Immediate ? int.MaxValue : StepsPerFrame);
            if (LivingBodies.Immediate) k.Prepare(this, int.MaxValue);
            else if (k.Mesh != null) break;   // one at a time on the main thread; meshes are made on workers
        }
        _n.Clear();
        Shown = 0;
        _hasCam = IsInsideTree() && GetViewport().GetCamera3D() is { } cam && (_cam = cam.GlobalPosition) == _cam;
    }

    /// <summary>Move a person's step on by the ground they covered.</summary>
    public static void Advance(ref Walker w, float d, float speed, Vector3 facing)
    {
        if (d <= 0f || w.Kind == null) return;
        float ease = 1f - Mathf.Exp(-8f * d);
        w.Move = Mathf.Lerp(w.Move, speed > 0.1f ? 1f : 0f, ease);
        w.Run = Mathf.Lerp(w.Run, Mathf.Clamp((speed - 1.9f) / 0.9f, 0f, 1f), ease);
        float cycle = Mathf.Lerp(w.Kind.WalkCycle, w.Kind.RunCycle, w.Run) * w.Height / 1.83f;
        if (cycle > 0.1f) w.Phase = Mathf.PosMod(w.Phase + speed * d / cycle, 1f);
        facing.Y = 0f;
        if (facing.LengthSquared() < 1e-6f) return;
        facing = facing.Normalized();
        if (w.Facing.LengthSquared() < 0.5f) { w.Facing = facing; return; }
        float a = w.Facing.SignedAngleTo(facing, Vector3.Up);
        w.Facing = w.Facing.Rotated(Vector3.Up, a * (1f - Mathf.Exp(-7f * d))).Normalized();
    }

    public void Put(in Walker w, Vector3 at)
    {
        if (w.Kind is not { Ready: true } k) return;
        bool near = _hasCam && _cam.DistanceSquaredTo(at) < NearReach * NearReach;
        if (near && !_near.Contains(k)) { if (_near.Count >= NearKinds) near = false; else _near.Add(k); }
        if (near) _nearNow.Add(k);
        int i = _n.GetValueOrDefault((k, near));
        if (i >= _cap) return;
        if (!_draw.TryGetValue((k, near), out var mi))
        {
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, UseColors = true, Mesh = near ? k.Mesh : k.Far, InstanceCount = _cap, VisibleInstanceCount = 0 };
            for (int c = 0; c < _cap; c++) mm.SetInstanceColor(c, Colors.White);   // the Compatibility renderer multiplies COLOR by the instance's own, which is black until it is set
            _draw[(k, near)] = mi = new MultiMeshInstance3D { Name = $"{k.Job}_{k.Variant}{(near ? "_near" : "")}", Multimesh = mm, ExtraCullMargin = 0.6f };
            mi.AddToGroup("no_batch");
            AddChild(mi);
        }
        var f = w.Facing.LengthSquared() > 0.5f ? w.Facing : Vector3.Forward;
        mi.Multimesh.SetInstanceTransform(i, new Transform3D(Basis.LookingAt(f, Vector3.Up).Scaled(Vector3.One * (w.Height / 1.83f)), at));
        mi.Multimesh.SetInstanceCustomData(i, new Color(w.Phase, w.Move, w.Run, w.Who));
        _n[(k, near)] = i + 1; Shown++;
    }

    public void End()
    {
        _near.IntersectWith(_nearNow); _nearNow.Clear();
        foreach (var (k, mi) in _draw)
        {
            int n = _n.GetValueOrDefault(k);
            mi.Multimesh.VisibleInstanceCount = n;
            mi.Visible = n > 0;
        }
    }

    public static Walker Person(Kind k, Random rng)
    {
        float spread = (float)rng.NextDouble();
        return new Walker { Kind = k, Height = (k?.Person.Height ?? 1.7f) + (spread - 0.5f) * 0.1f, Phase = (float)rng.NextDouble(), Who = (float)rng.NextDouble() };
    }

    // ---------------------------------------------------------------- making a kind
    /// <summary>The crowd mesh as one surface with its bones in CUSTOM0 (first bone, second bone, the second's weight, and
    /// 0 = skin and hair, 0.5 = cloth that takes a dye, 1 = glows), with its levels of detail made again.</summary>
    static (ArrayMesh near, ArrayMesh far) Pack(ArrayMesh src, HumanRig.Look look)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var cu = new List<byte>(); var idx = new List<int>();
        var cloth = new HashSet<uint>();
        var skin = look.Skin ?? new Color(0.86f, 0.68f, 0.54f);
        static bool OnSkinBone(int b) => b is SkinnedBody.BHead or SkinnedBody.BNeck or SkinnedBody.BHandL or SkinnedBody.BHandR or SkinnedBody.BFingersL or SkinnedBody.BFingersR;
        static bool Near(Color a, Color b) => Mathf.Abs(a.R - b.R) + Mathf.Abs(a.G - b.G) + Mathf.Abs(a.B - b.B) < 0.12f;
        for (int pass = 0; pass < 2; pass++)
            for (int s = 0; s < src.GetSurfaceCount(); s++)
            {
                var arr = src.SurfaceGetArrays(s);
                var sv = arr[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
                var sn = arr[(int)Godot.Mesh.ArrayType.Normal].AsVector3Array();
                var scv = arr[(int)Godot.Mesh.ArrayType.Color]; var sc = scv.VariantType == Variant.Type.Nil ? null : scv.AsColorArray();
                var sb = arr[(int)Godot.Mesh.ArrayType.Bones].AsInt32Array();
                var sw = arr[(int)Godot.Mesh.ArrayType.Weights].AsFloat32Array();
                var mat = src.SurfaceGetMaterial(s) as BaseMaterial3D;
                bool glow = mat is { EmissionEnabled: true };
                int per = sb.Length / sv.Length;
                Color Col(int i) => sc != null && sc.Length > i && !glow ? sc[i] : mat?.AlbedoColor ?? Colors.White;
                if (pass == 0)
                {
                    if (!glow) for (int i = 0; i < sv.Length; i++) if (!OnSkinBone(sb[i * per]) && !Near(Col(i), skin)) cloth.Add(Col(i).ToRgba32());
                    continue;
                }
                int o = v.Count;
                v.AddRange(sv); n.AddRange(sn);
                for (int i = 0; i < sv.Length; i++)
                {
                    int a = 0, b = -1;   // the two bones that pull hardest
                    for (int k = 1; k < per; k++) if (sw[i * per + k] > sw[i * per + a]) a = k;
                    for (int k = 0; k < per; k++) if (k != a && sw[i * per + k] > 0.002f && (b < 0 || sw[i * per + k] > sw[i * per + b])) b = k;
                    float wa = sw[i * per + a], wb = b < 0 ? 0f : sw[i * per + b];
                    var col = Col(i);
                    c.Add(col);
                    cu.Add((byte)sb[i * per + a]); cu.Add((byte)(b < 0 ? sb[i * per + a] : sb[i * per + b]));
                    cu.Add((byte)Mathf.RoundToInt(255f * wb / Mathf.Max(0.001f, wa + wb)));
                    cu.Add((byte)(glow ? 255 : cloth.Contains(col.ToRgba32()) ? 128 : 0));
                }
                foreach (var k in arr[(int)Godot.Mesh.ArrayType.Index].AsInt32Array()) idx.Add(k + o);
                System.GC.KeepAlive(arr);
            }
        var outA = new Godot.Collections.Array(); outA.Resize((int)Godot.Mesh.ArrayType.Max);
        outA[(int)Godot.Mesh.ArrayType.Vertex] = v.ToArray(); outA[(int)Godot.Mesh.ArrayType.Normal] = n.ToArray();
        outA[(int)Godot.Mesh.ArrayType.Color] = c.ToArray(); outA[(int)Godot.Mesh.ArrayType.Custom0] = cu.ToArray();
        outA[(int)Godot.Mesh.ArrayType.Index] = idx.ToArray();
        ulong fmt = (ulong)Godot.Mesh.ArrayCustomFormat.Rgba8Unorm << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift;
        var im = new ImporterMesh();
        im.AddSurface(Godot.Mesh.PrimitiveType.Triangles, outA, null, null, null, "crowd", fmt); System.GC.KeepAlive(outA);
        if (!SkinnedBody.NoCrowdLods) im.GenerateLods(25f, 60f, new Godot.Collections.Array());
        var whole = im.GetMesh(null);
        // the lighter body: the same vertices, the triangles of the level nearest a quarter of them
        int[] few = null;
        for (int l = 0; l < im.GetSurfaceLodCount(0); l++)
            if (im.GetSurfaceLodIndices(0, l) is { Length: > 0 } li && li.Length > idx.Count * 0.14f && (few == null || Math.Abs(li.Length - idx.Count * 0.25f) < Math.Abs(few.Length - idx.Count * 0.25f))) few = li;
        if (few == null) return (whole, whole);
        // only the vertices those triangles use
        var map = new Dictionary<int, int>(); var fi = new int[few.Length];
        var fv = new List<Vector3>(); var fn = new List<Vector3>(); var fc = new List<Color>(); var fu = new List<byte>();
        for (int i = 0; i < few.Length; i++)
        {
            int o = few[i];
            if (!map.TryGetValue(o, out int m)) { map[o] = m = fv.Count; fv.Add(v[o]); fn.Add(n[o]); fc.Add(c[o]); for (int k = 0; k < 4; k++) fu.Add(cu[o * 4 + k]); }
            fi[i] = m;
        }
        var fa = new Godot.Collections.Array(); fa.Resize((int)Godot.Mesh.ArrayType.Max);
        fa[(int)Godot.Mesh.ArrayType.Vertex] = fv.ToArray(); fa[(int)Godot.Mesh.ArrayType.Normal] = fn.ToArray();
        fa[(int)Godot.Mesh.ArrayType.Color] = fc.ToArray(); fa[(int)Godot.Mesh.ArrayType.Custom0] = fu.ToArray(); fa[(int)Godot.Mesh.ArrayType.Index] = fi;
        var far = new ArrayMesh();
        far.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, fa, null, null, (Godot.Mesh.ArrayFormat)fmt); System.GC.KeepAlive(fa);
        return (whole, far);
    }

    /// <summary>Walks, runs and stands one hidden rig of this kind, writing every bone's matrix into a small texture.</summary>
    sealed class Baker
    {
        readonly Kind _k; readonly Node3D _hold; readonly HumanRig _rig; readonly Image _img;
        readonly IEnumerator<bool> _run;
        float _footMin = 99f, _footMax = -99f;

        public Baker(Kind k, Node3D under)
        {
            _k = k;
            _hold = new Node3D { Name = "Baking", Visible = false, ProcessMode = ProcessModeEnum.Disabled };
            under.AddChild(_hold);
            var p = k.Person;
            _rig = HumanRig.MakeCrowd(_hold, 1.83f, p.Look, p.Shape);
            _rig.NpcStride = p.Stride; _rig.NpcArmAmp = p.ArmAmp; _rig.NpcHunch = p.Hunch; _rig.NpcSway = p.Sway; _rig.NpcCarry = p.Carry;
            _rig.NpcIdleClip = p.Idle;
            _img = Image.CreateEmpty(SkinnedBody.BoneCount * 3, WalkFrames + RunFrames + IdleFrames, false, Image.Format.Rgbaf);
            _run = Work().GetEnumerator();
        }
        public void Free() { if (IsInstanceValid(_hold)) _hold.QueueFree(); }

        /// <summary>Up to <paramref name="steps"/> rig poses. True when the kind is baked.</summary>
        public bool Step(int steps)
        {
            for (int i = 0; i < steps; i++)
                if (!_run.MoveNext())
                {
                    _k.Poses = ImageTexture.CreateFromImage(_img);
                    _k.WalkReach = _footMax - _footMin;
                    _k.WalkCycle = _k.WalkReach * 2f * 1.08f;   // the ground a foot really covers, and a little for the roll onto the toes
                    Free();
                    return true;
                }
            return false;
        }

        void Tick(float d, float speed)
        {
            _hold.Position += Vector3.Forward * speed * d;   // coats trail the body
            _rig._Process(d);
            _rig.Skinned.Pose(d);
        }

        void Write(int row)
        {
            var sb = _rig.Skinned; var root = _rig.Transform * sb.Transform;
            for (int b = 0; b < SkinnedBody.BoneCount; b++)
            {
                var m = root * sb.Skeleton.GetBoneGlobalPose(b) * new Transform3D(Basis.Identity, -sb.RestGlobal(b));
                var bs = m.Basis;
                _img.SetPixel(b * 3, row, new Color(bs.X.X, bs.Y.X, bs.Z.X, m.Origin.X));
                _img.SetPixel(b * 3 + 1, row, new Color(bs.X.Y, bs.Y.Y, bs.Z.Y, m.Origin.Y));
                _img.SetPixel(b * 3 + 2, row, new Color(bs.X.Z, bs.Y.Z, bs.Z.Z, m.Origin.Z));
            }
        }

        IEnumerable<bool> Work()
        {
            int row = 0;
            foreach (var (speed, frames, stride) in new[] { (1.4f, WalkFrames, Remiris.Shared.Constants.HumanStrideWalk * 0.8f), (RunSpeed, RunFrames, Remiris.Shared.Constants.HumanStrideSprint) })
            {
                bool run = speed > 2f;
                _rig.NpcGaitSpeed = speed;
                _rig.NpcPanic = run && _k.Person.Class != "guard";
                float cycle = 2f * stride * _k.Person.Stride, dt = cycle / frames / speed / 2f;
                if (run) _k.RunCycle = cycle; else _k.WalkCycle = cycle;
                for (float t = 0f; t < 1f; t += dt) { Tick(dt, speed); yield return true; }   // settle into the gait
                for (int g = 0; g < 80 && _rig.GaitPhase < Mathf.Tau * 0.96f; g++) { Tick(dt, speed); yield return true; }
                Tick((Mathf.Tau - _rig.GaitPhase) / Mathf.Tau * cycle / speed, speed);   // both gaits start on the same foot, so they mix
                for (int f = 0; f < frames; f++)
                {
                    Write(row++);
                    if (!run)
                    {
                        float z = _rig.Skinned.Skeleton.GetBoneGlobalPose(SkinnedBody.BFootL).Origin.Z;
                        _footMin = Mathf.Min(_footMin, z); _footMax = Mathf.Max(_footMax, z);
                    }
                    Tick(dt, speed); Tick(dt, speed);
                    yield return true;
                }
            }
            _rig.NpcGaitSpeed = 0f; _rig.NpcPanic = false;
            float len = _k.Person.Idle != null && HumanRig.Clips.TryGetValue(_k.Person.Idle, out var ic) && ic.Length > 0.3f ? ic.Length : Mathf.Tau / 2.1f;
            _k.IdleLength = len;
            for (int i = 0; i < 40; i++) { Tick(0.04f, 0f); if (i % 2 == 0) yield return true; }
            int sub = Mathf.CeilToInt(len / IdleFrames / 0.045f);
            for (int f = 0; f < IdleFrames; f++)
            {
                Write(row++);
                for (int i = 0; i < sub; i++) Tick(len / IdleFrames / sub, 0f);
                yield return true;
            }
        }
    }
}
