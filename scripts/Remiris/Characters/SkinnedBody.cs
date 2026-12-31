using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Shared;

namespace Remiris.Characters;

/// <summary>
/// Rigged player body (12/13, Oriid's card: "a new rigged player model" in place of the ~30 primitive pieces). One
/// skinned mesh on a real <see cref="Skeleton3D"/> (25 bones), built in code so it can never go missing from a build
/// (no LFS asset to fetch). The <see cref="HumanRig"/> keeps doing all the posing (movement, combat, clips, emotes,
/// overlays: everything that drives its 20 joint channels), and every frame this body copies those joints onto its
/// bones, then adds what the old pieces never had:
/// - clavicles that lift and reach when the arm goes high or forward;
/// - wrists that lag and snap through a swing (and the weapon follows: the hand joint turns with them);
/// - hands that close on whatever they hold;
/// - feet that stay flat on the ground while planted and roll onto the ball, toes that bend;
/// - a neck that shares the head's turn;
/// - coat tails on springs that trail a run and kick off the thighs.
/// The look (proportions, girth, coat) comes from a <see cref="BodyShape"/>. The final silhouette waits on Oriid's pick
/// from the three-silhouette sheet: the presets here are placeholders (DRAFT), and the bone lengths still match the
/// HumanRig joints so the weapons, power orbs and props that ride the joints line up.
/// <c>--old-body</c> gives the primitive pieces back.
/// </summary>
public partial class SkinnedBody : Node3D
{
    public static bool On => _on ??= !OS.GetCmdlineUserArgs().Contains("--old-body");
    static bool? _on;

    // ---- bones ----
    public static readonly string[] BoneNames =
    {
        "Hips", "Spine", "Chest", "Neck", "Head",
        "ClavicleL", "UpperArmL", "LowerArmL", "HandL", "FingersL",
        "ClavicleR", "UpperArmR", "LowerArmR", "HandR", "FingersR",
        "UpperLegL", "LowerLegL", "FootL", "ToesL",
        "UpperLegR", "LowerLegR", "FootR", "ToesR",
        "TailL", "TailR",
    };
    public const int BHips = 0, BSpine = 1, BChest = 2, BNeck = 3, BHead = 4;
    public const int BClavL = 5, BUpperArmL = 6, BLowerArmL = 7, BHandL = 8, BFingersL = 9;
    public const int BClavR = 10, BUpperArmR = 11, BLowerArmR = 12, BHandR = 13, BFingersR = 14;
    public const int BUpperLegL = 15, BLowerLegL = 16, BFootL = 17, BToesL = 18;
    public const int BUpperLegR = 19, BLowerLegR = 20, BFootR = 21, BToesR = 22;
    public const int BTailL = 23, BTailR = 24;
    static readonly int[] Parent = { -1, 0, 1, 2, 3, 2, 5, 6, 7, 8, 2, 10, 11, 12, 13, 0, 15, 16, 17, 0, 19, 20, 21, 0, 0 };

    // rig frame (metres; feet at y = 0, facing -Z, the character's right is +X); matches HumanRig's joints
    const float HipY = 0.94f, HipHalfW = 0.095f, ThighLen = 0.44f, ShinLen = 0.38f;
    const float SpineLen = 0.26f, ChestLen = 0.24f, NeckLen = 0.08f;
    const float ShoulderHalfW = 0.19f, UpperArmLen = 0.28f, ForearmLen = 0.25f, ClavIn = 0.04f;

    static readonly Vector3[] Off = RestOffsets();

    /// <summary>Rest offsets for a body shape's proportions (null: the base frame the mesh is modelled in). Legs keep the
    /// ankle at 8 cm, so a shorter leg lowers the hips; the arms hang from the shape's shoulder width.</summary>
    static Vector3[] RestOffsets(BodyShape p = null)
    {
        float leg = p?.LegLen ?? 1f, arm = p?.ArmLen ?? 1f, sw = p?.ShoulderW ?? ShoulderHalfW, nk = p?.NeckLen ?? 1f, hand = p?.Hand ?? 1f, foot = p?.Boot ?? 1f;
        var o = new Vector3[BoneNames.Length];
        o[BHips] = new(0, 0.12f + (ThighLen + ShinLen) * leg, 0); o[BSpine] = new(0, 0.06f, 0); o[BChest] = new(0, SpineLen, 0);
        o[BNeck] = new(0, ChestLen, 0); o[BHead] = new(0, NeckLen * nk, 0);
        foreach (var (s, cl, ua, la, ha, fi) in new[] { (-1f, BClavL, BUpperArmL, BLowerArmL, BHandL, BFingersL), (1f, BClavR, BUpperArmR, BLowerArmR, BHandR, BFingersR) })
        {
            o[cl] = new(ClavIn * s, ChestLen - 0.04f, 0); o[ua] = new((sw - ClavIn) * s, 0, 0);
            o[la] = new(0, -UpperArmLen * arm, 0); o[ha] = new(0, -ForearmLen * arm, 0); o[fi] = new(0, -0.085f * (p == null ? 1f : hand), 0);
        }
        foreach (var (s, ul, ll, ft, to) in new[] { (-1f, BUpperLegL, BLowerLegL, BFootL, BToesL), (1f, BUpperLegR, BLowerLegR, BFootR, BToesR) })
        {
            o[ul] = new(HipHalfW * s * (p?.Hip ?? 1f) * (p?.Stance ?? 1f), -0.04f, 0); o[ll] = new(0, -ThighLen * leg, 0);
            o[ft] = new(0, -ShinLen * leg, 0); o[to] = new(0, -0.07f, -0.13f * (p == null ? 1f : foot));
        }
        o[BTailL] = new(-0.08f, -0.01f, 0.12f); o[BTailR] = new(0.08f, -0.01f, 0.12f);
        return o;
    }

    Vector3[] _off = Off;

    public Skeleton3D Skeleton { get; private set; }
    public MeshInstance3D Mesh { get; private set; }
    public BodyShape Shape { get; private set; }
    HumanRig _rig;
    Node3D _neckJoint;
    int _shirtSurface = -1;
    Material _shirt;

    public Material ShirtMaterial => _shirt;
    public int ShirtSurface => _shirtSurface;

    /// <summary>The live shirt material (the rig swaps condition tints in through this).</summary>
    public void SetShirt(Material m)
    {
        if (m == null || m == _shirt || Mesh == null) return;
        _shirt = m;
        if (_shirtSurface >= 0) Mesh.SetSurfaceOverrideMaterial(_shirtSurface, m);
    }

    /// <summary>Build the body under <paramref name="rig"/>. <paramref name="shirt"/> is the shirt material the rig keeps
    /// swapping (linen, condition tints).</summary>
    public static SkinnedBody Make(HumanRig rig, HumanRig.Look look, Material shirt, BodyShape shape = null, bool crowd = false)
    {
        var b = new SkinnedBody { Name = "SkinnedBody", _rig = rig, Shape = shape ?? BodyShape.Current, _crowd = crowd };
        b._shirt = crowd ? null : shirt;
        b._off = RestOffsets(b.Shape);
        b.BuildSkeleton();
        (ArrayMesh mesh, Skin skin, int verts) cached = default;
        bool hit = false;
        b._skirt = look?.Skirt;
        if (crowd && look?.CrowdKey != null) lock (_crowdLock) hit = _crowdMeshes.TryGetValue(look.CrowdKey + "|" + b.Shape.Id, out cached);
        if (hit)
        {   // 12/13 crowd: the same person-kind shares one mesh and skin (each body keeps its own skeleton)
            b.Mesh = new MeshInstance3D { Name = "Body", Mesh = cached.mesh, Skin = cached.skin, CustomAabb = new Aabb(new Vector3(-1.2f, -0.6f, -1.2f), new Vector3(2.4f, 2.8f, 2.4f)) };
            b.Skeleton.AddChild(b.Mesh);
            b.Mesh.Skeleton = b.Mesh.GetPathTo(b.Skeleton);
            b.VertexCount = cached.verts;
            CrowdMeshHits++;
        }
        else
        {
            if (crowd) CrowdMats();
            b.BuildMesh(look ?? HumanRig.PlayerLook(), b._shirt);
            if (crowd && b.Mesh.Mesh is ArrayMesh am && !NoCrowdLods) b.Mesh.Mesh = WithLods(am);   // a street away: fewer triangles, shadows too
            if (crowd && look?.CrowdKey != null) Keep(look.CrowdKey + "|" + b.Shape.Id, ((ArrayMesh)b.Mesh.Mesh, b.Mesh.Skin, b.VertexCount));
        }
        rig.AddChild(b);
        b._neckJoint = rig.Chest?.GetNodeOrNull<Node3D>("Neck");
        b.FitRig(rig);
        b.Pose(0f);
        return b;
    }

    /// <summary>Move the rig's joints to this body's proportions (rotations stay the rig's): shoulders, elbows, hands, knees,
    /// hip height, head size and neck. Weapons, orbs and props ride those joints, so they stay in the hands.</summary>
    bool _crowd;
    static readonly Dictionary<string, (ArrayMesh mesh, Skin skin, int verts)> _crowdMeshes = new();
    static readonly HashSet<string> _crowdPending = new();
    static readonly object _crowdLock = new();
    /// <summary>Crowd meshes being built on worker threads at once.</summary>
    public const int CrowdBuildersMax = 2;
    static void Keep(string key, (ArrayMesh, Skin, int) m)
    {
        lock (_crowdLock)
        {
            if (_crowdMeshes.Count >= CrowdMeshCap) _crowdMeshes.Clear();   // a long run through many districts: start the cache over
            _crowdMeshes[key] = m;
            _crowdPending.Remove(key);
            CrowdMeshBuilds++;
        }
    }
    // the crowd's materials are made on the main thread before any worker builds (HumanRig.Mat keeps a shared cache)
    static StandardMaterial3D _crowdTinted;
    static void CrowdMats()
    {
        if (_crowdTinted != null) return;
        var t = (StandardMaterial3D)HumanRig.Mat(Colors.White, 0.78f).Duplicate();
        t.VertexColorUseAsAlbedo = true; t.VertexColorIsSrgb = true;
        _ = GlowMat;
        _crowdTinted = t;
    }

    /// <summary>12/13 crowd: true when this person-kind's mesh is built. Otherwise its build starts on a worker thread (the
    /// geometry, skin and levels of detail cost ~20 ms, which a life step cannot spend) and this says false until it lands.</summary>
    public static bool CrowdReady(HumanRig.Look look, BodyShape shape)
    {
        if (look?.CrowdKey == null) return true;
        string key = look.CrowdKey + "|" + shape.Id;
        lock (_crowdLock)
        {
            if (_crowdMeshes.ContainsKey(key)) return true;
            if (_crowdPending.Contains(key) || _crowdPending.Count >= CrowdBuildersMax) return false;
            _crowdPending.Add(key);
        }
        CrowdMats();
        Remiris.Core.Workers.Run(() =>
        {
            SkinnedBody tmp = null;
            try
            {
                tmp = new SkinnedBody { Name = "SkinnedBody", Shape = shape, _crowd = true };
                tmp._off = RestOffsets(shape);
                tmp.BuildSkeleton();
                tmp.BuildMesh(look, null);
                var m = tmp.Mesh.Mesh is ArrayMesh am && !NoCrowdLods ? WithLods(am) : (ArrayMesh)tmp.Mesh.Mesh;
                Keep(key, (m, tmp.Mesh.Skin, tmp.VertexCount));
                CrowdAsyncBuilds++;
            }
            catch (System.Exception e)
            {
                GD.PushWarning($"[crowd] worker build of {key} failed ({e.Message}); it is built on the main thread");
                lock (_crowdLock) { _crowdPending.Remove(key); _crowdFailed.Add(key); }
            }
            finally { if (tmp != null) Callable.From(tmp.Free).CallDeferred(); }
        });
        return false;
    }
    /// <summary>12/30: this person-kind's shared mesh (Art/StreetCrowd packs it for the GPU crowd); built here if no worker has.</summary>
    public static ArrayMesh CrowdMeshOf(HumanRig.Look look, BodyShape shape)
    {
        string key = look.CrowdKey + "|" + shape.Id;
        lock (_crowdLock) if (_crowdMeshes.TryGetValue(key, out var hit)) return hit.mesh;
        CrowdMats();
        var tmp = new SkinnedBody { Name = "SkinnedBody", Shape = shape, _crowd = true };
        tmp._off = RestOffsets(shape);
        tmp.BuildSkeleton();
        tmp.BuildMesh(look, null);
        var m = NoCrowdLods ? (ArrayMesh)tmp.Mesh.Mesh : WithLods((ArrayMesh)tmp.Mesh.Mesh);
        Keep(key, (m, tmp.Mesh.Skin, tmp.VertexCount));
        tmp.Free();
        return m;
    }
    public static int BoneCount => BoneNames.Length;
    static readonly HashSet<string> _crowdFailed = new();
    /// <summary>Crowd meshes built on worker threads (tests).</summary>
    public static int CrowdAsyncBuilds;
    /// <summary>12/13 crowd: shared meshes kept at once (each is one person-kind in one build, ~0.3 MB).</summary>
    public const int CrowdMeshCap = 96;
    /// <summary>For tests and the street sheet: crowd meshes built and reused.</summary>
    public static int CrowdMeshBuilds, CrowdMeshHits;
    public static int CrowdMeshesCached { get { lock (_crowdLock) return _crowdMeshes.Count; } }
    /// <summary>--no-crowd-lods: crowd meshes without the level-of-detail chain (for comparison).</summary>
    public static bool NoCrowdLods => System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--no-crowd-lods") >= 0;
    /// <summary>The same mesh with generated levels of detail (meshoptimizer, as the glTF import does); bones and weights kept.</summary>
    static ArrayMesh WithLods(ArrayMesh m)
    {
        var im = new ImporterMesh();
        for (int i = 0; i < m.GetSurfaceCount(); i++)
        {
            var a = m.SurfaceGetArrays(i);
            im.AddSurface(m.SurfaceGetPrimitiveType(i), a, null, null, m.SurfaceGetMaterial(i), m.SurfaceGetName(i), 0UL); System.GC.KeepAlive(a);
        }
        im.GenerateLods(25f, 60f, new Godot.Collections.Array());
        var lm = im.GetMesh(null);
        if (lm == null || lm.GetSurfaceCount() != m.GetSurfaceCount()) return m;
        CrowdLodMeshes++;
        return lm;
    }
    public static int CrowdLodMeshes;
    /// <summary>Mean vertices of the cached crowd meshes.</summary>
    public static int CrowdMeshVertsMean { get { lock (_crowdLock) return _crowdMeshes.Count == 0 ? 0 : (int)_crowdMeshes.Values.Average(v => v.verts); } }

    void FitRig(HumanRig rig)
    {
        var o = _off;
        void At(Node3D n, Vector3 p) { if (n != null) n.Position = p; }
        At(rig.ShoulderL, RestGlobal(BUpperArmL) - RestGlobal(BChest)); At(rig.ShoulderR, RestGlobal(BUpperArmR) - RestGlobal(BChest));
        At(rig.ElbowL, o[BLowerArmL]); At(rig.ElbowR, o[BLowerArmR]);
        At(rig.HandL, o[BHandL]); At(rig.HandR, o[BHandR]);
        At(rig.ThighL, o[BUpperLegL]); At(rig.ThighR, o[BUpperLegR]);
        At(rig.KneeL, o[BLowerLegL]); At(rig.KneeR, o[BLowerLegR]);
        if (rig.Head != null)
        {
            rig.Head.Position = o[BHead];
            rig.Head.Scale = Vector3.One * Shape.Head;
        }
        rig.FitLegs(o[BHips].Y, -o[BFootL].Y + 0.1f);
        rig.ArmOut = Shape.ArmOut;
        rig.ResyncMirror();
    }

    void BuildSkeleton()
    {
        Skeleton = new Skeleton3D { Name = "Skeleton" };
        AddChild(Skeleton);
        var off = _off;
        for (int i = 0; i < BoneNames.Length; i++)
        {
            Skeleton.AddBone(BoneNames[i]);
            if (Parent[i] >= 0) Skeleton.SetBoneParent(i, Parent[i]);
            Skeleton.SetBoneRest(i, new Transform3D(Basis.Identity, off[i]));
        }
        Skeleton.ResetBonePoses();
    }

    /// <summary>A bone's rest position in the rig frame.</summary>
    public Vector3 RestGlobal(int bone) => RestGlobal(bone, _off);

    static Vector3 RestGlobal(int bone, Vector3[] off)
    {
        var p = Vector3.Zero;
        for (int i = bone; i >= 0; i = Parent[i]) p += off[i];
        return p;
    }

    // ================================================================= posing
    readonly Quaternion[] _q = new Quaternion[25];
    Quaternion _wristLagL = Quaternion.Identity, _wristLagR = Quaternion.Identity;
    float _tailL, _tailR, _tailVL, _tailVR, _fingersL = 0.35f, _fingersR = 0.35f;
    Vector3 _lastPos; bool _hasLast;
    /// <summary>For tests: the last frame's foot sole tilt from flat (radians, left/right) and the planted weights.</summary>
    /// <summary>Hip to knee and knee to ankle of the built skeleton (m), for the rig's planted-leg solve.</summary>
    public float ThighLength => _off[BLowerLegL].Length();
    public float ShinLength => _off[BFootL].Length();
    public float SoleTiltL { get; private set; }
    public float SoleTiltR { get; private set; }
    public float PlantL { get; private set; }
    public float PlantR { get; private set; }
    public float TailSwing => Mathf.Max(Mathf.Abs(_tailL), Mathf.Abs(_tailR));

    public override void _Process(double delta)
    {
        if (!_crowd) { Pose(Mathf.Min((float)delta, 0.05f)); return; }
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        Pose(Mathf.Min((float)delta, 0.05f));
        HumanRig.CrowdTicks += System.Diagnostics.Stopwatch.GetTimestamp() - t0;
    }

    static Quaternion Q(Node3D n) => n != null && IsInstanceValid(n) ? n.Quaternion : Quaternion.Identity;
    static Quaternion Rx(float a) => new(Vector3.Right, a);
    static Quaternion Ry(float a) => new(Vector3.Up, a);
    static Quaternion Rz(float a) => new(Vector3.Back, a);

    /// <summary>Copy the rig's joints onto the bones, then the secondary layer. d = 0 snaps (no springs).</summary>
    public void Pose(float d)
    {
        var r = _rig;
        if (r == null || !IsInstanceValid(r) || Skeleton == null || r.Hips == null) return;
        if (r.Frozen) return;   // stone: the bones keep the last pose (no tail sway on a statue)
        var sk = Skeleton;
        for (int i = 0; i < _q.Length; i++) _q[i] = Quaternion.Identity;

        // torso and head: the neck takes 40 % of the head's turn
        _q[BHips] = Q(r.Hips); _q[BSpine] = Q(r.Spine); _q[BChest] = Q(r.Chest);
        var head = Unit((_neckJoint != null ? Q(_neckJoint) : Quaternion.Identity) * Q(r.Head));
        _q[BNeck] = Quaternion.Identity.Slerp(head, 0.4f);
        _q[BHead] = _q[BNeck].Inverse() * head;

        // arms: clavicle lift and reach, then the arm keeps the rig's direction exactly
        ArmChain(-1f, r.ShoulderL, r.ElbowL, BClavL, BUpperArmL, BLowerArmL);
        ArmChain(1f, r.ShoulderR, r.ElbowR, BClavR, BUpperArmR, BLowerArmR);

        // wrists: lag behind the forearm and catch up (follow-through), clamped
        float kw = d <= 0f ? 1f : 1f - Mathf.Exp(-Constants.SkinWristFollow * d);
        _q[BHandL] = Wrist(BLowerArmL, ref _wristLagL, kw, r.HandL);
        _q[BHandR] = Wrist(BLowerArmR, ref _wristLagR, kw, r.HandR);

        // hands close on what they hold
        float kf = d <= 0f ? 1f : 1f - Mathf.Exp(-12f * d);
        _fingersL = Mathf.Lerp(_fingersL, r.GripsWith(true) ? 1.35f : 0.35f, kf);
        _fingersR = Mathf.Lerp(_fingersR, r.GripsWith(false) ? 1.35f : 0.35f, kf);
        _q[BFingersL] = Rz(_fingersL);
        _q[BFingersR] = Rz(-_fingersR);

        // legs, then feet flat while planted
        _q[BUpperLegL] = Q(r.ThighL); _q[BLowerLegL] = Q(r.KneeL);
        _q[BUpperLegR] = Q(r.ThighR); _q[BLowerLegR] = Q(r.KneeR);
        (SoleTiltL, PlantL) = Foot(BUpperLegL, BLowerLegL, BFootL, BToesL);
        (SoleTiltR, PlantR) = Foot(BUpperLegR, BLowerLegR, BFootR, BToesR);

        Tails(d);

        sk.SetBonePosePosition(BHips, r.Hips.Position);
        for (int i = 0; i < _q.Length; i++) sk.SetBonePoseRotation(i, _q[i]);
    }

    void ArmChain(float s, Node3D shoulder, Node3D elbow, int cl, int ua, int la)
    {
        var sh = Q(shoulder);
        var e = shoulder != null ? shoulder.Rotation : Vector3.Zero;
        float fwd = e.X, abd = e.Z * s;   // forward swing, sideways raise (both positive away from the body)
        float lift = Mathf.Clamp(Mathf.Max(fwd - 1.1f, 0f) * 0.22f + Mathf.Max(abd - 0.9f, 0f) * 0.3f, 0f, 0.3f);
        float reach = Mathf.Clamp(Mathf.Max(fwd - 0.4f, 0f) * 0.18f, 0f, 0.22f) - Mathf.Clamp(-fwd - 0.3f, 0f, 0.5f) * 0.2f;
        var clav = Rz(lift * s) * Ry(reach * s);
        _q[cl] = clav;
        _q[ua] = clav.Inverse() * sh;
        _q[la] = Q(elbow);
    }

    Quaternion Wrist(int forearm, ref Quaternion lag, float k, Node3D handJoint)
    {
        var fq = RigRot(forearm);
        lag = Unit(Unit(lag).Slerp(fq, k));
        var rel = Unit(fq.Inverse() * lag);
        float ang = rel.GetAngle();
        float max = 0.55f;
        if (ang > max) rel = Quaternion.Identity.Slerp(rel, max / ang);
        if (handJoint != null && IsInstanceValid(handJoint)) handJoint.Quaternion = rel;   // the weapon rides the hand joint
        return rel;
    }

    /// <summary>A bone's rotation in the rig frame from this frame's _q (walks the parents).</summary>
    Quaternion RigRot(int bone)
    {
        var q = Quaternion.Identity;
        for (int i = bone; i >= 0; i = Parent[i]) q = _q[i] * q;
        return Unit(q);   // a chain of products drifts off unit length, and Slerp throws on a quaternion that is not normalized
    }

    /// <summary>The quaternion at unit length (identity when it has collapsed), safe to hand to Slerp.</summary>
    public static Quaternion Unit(Quaternion q)
    {
        float l = q.LengthSquared();
        if (!(l > 1e-8f) || float.IsInfinity(l)) return Quaternion.Identity;
        return q.IsNormalized() ? q : q.Normalized();
    }

    Vector3 RigPos(int bone)
    {
        // rest offsets rotated by the parents' poses; the hips carry the rig's hip drop
        // walk up from the bone: p = parent.rot * p + offset (no allocation)
        var p = Vector3.Zero;
        for (int i = bone; i >= 0; i = Parent[i])
        {
            var o = i == BHips && _rig?.Hips != null ? _rig.Hips.Position : _off[i];
            p = _q[i] * p + o;
        }
        return p;
    }

    (float tilt, float plant) Foot(int ul, int ll, int ft, int to)
    {
        var shin = Unit(RigRot(ll));   // 12/31: a long chain drifts off length one, and turning a vector with it then threw
        var ankle = RigPos(ft);
        // planted: ankle near its standing height (8 cm); lifted: let the foot hang a little toe-down
        float plant = Mathf.Clamp(1f - (ankle.Y - 0.08f) / 0.14f, 0f, 1f);
        var flat = shin.Inverse();   // local rotation that turns the foot back to the rig's level
        var hang = shin.Inverse() * Rx(-0.32f);   // in the air: toes a little down from level, not dragged by the shin
        var fq = Unit(Unit(hang).Slerp(Unit(flat), plant));
        float ang = fq.GetAngle();
        if (ang > 0.9f) fq = Quaternion.Identity.Slerp(fq, 0.9f / ang);
        _q[ft] = fq;
        // toes: bend back to flat when the ball is on the ground and the heel is up
        var footWorld = Unit(shin * fq);
        var toeDown = footWorld * new Vector3(0, -0.07f, -0.13f);
        float heelUp = Mathf.Clamp(-(footWorld * Vector3.Forward).Y * 3f, 0f, 1f);   // the sole points down: heel is up
        _q[to] = Rx(Mathf.Clamp(Mathf.Asin(Mathf.Clamp(-(footWorld * Vector3.Forward).Y, -1f, 1f)), 0f, 0.7f) * heelUp * plant);
        _ = toeDown;
        var up = footWorld * Vector3.Up;
        return (Mathf.Acos(Mathf.Clamp(up.Dot(Vector3.Up), -1f, 1f)), plant);
    }

    Color? _skirt; Node3D _lapCloth; bool _lapOn;
    /// <summary>12/31: a long skirt is stiff from hip to hem, so the knees of a seated body came through it. Seated, the hanging one is folded
    /// away and one that goes over the lap and down past the knees is worn instead.</summary>
    void Lap(Color cloth, bool sits)
    {
        if (sits == _lapOn) return; _lapOn = sits; var size = sits ? new Vector3(0.05f, 0.05f, 0.05f) : Vector3.One; Skeleton.SetBonePoseScale(BTailL, size); Skeleton.SetBonePoseScale(BTailR, size);
        if (sits && _lapCloth == null)
        {
            float up = Mathf.Max(0.01f, _rig.GlobalBasis.Scale.Y), hip = (Constants.SeatHigh + 0.1f) / up, th = ThighLength; var (hx, hz) = HipClear(Shape); var m = new Remiris.Art.Mason(5); const int n = 18, rows = 13;
            Vector3 On(int row, int k)
            {   // a tube along the thighs that bends down at the knee: its ring turns with it
                float u = row / (float)(rows - 1), a = k * Mathf.Tau / n, bend = Mathf.SmoothStep(0.42f, 0.66f, u) * Mathf.Pi * 0.5f; Vector3 mid;
                if (u < 0.5f) mid = new(0f, hip + 0.01f, Mathf.Lerp(0.05f, -th + 0.02f, u / 0.5f)); else mid = new(0f, Mathf.Lerp(hip - 0.02f, 0.15f, (u - 0.5f) / 0.5f), -th + 0.02f - 0.04f * Mathf.Sin((u - 0.5f) * Mathf.Pi));
                float w = Mathf.Lerp(hx, hx + 0.07f, u), h = u < 0.5f ? Mathf.Lerp(hz * 0.95f, 0.115f, u / 0.5f) : Mathf.Lerp(0.115f, 0.16f, (u - 0.5f) / 0.5f); float fold = 1f + 0.035f * Mathf.Sin(a * 6f) * u;
                var along = new Vector3(0f, Mathf.Cos(bend), -Mathf.Sin(bend));   // the ring's own up: up on the lap, forward at the shins
                return mid + new Vector3(Mathf.Cos(a) * w * fold, 0f, 0f) + along * (Mathf.Sin(a) * h * fold);
            }
            for (int i = 0; i + 1 < rows; i++) for (int k = 0; k < n; k++) { m.Quad(On(i, k), On(i + 1, k), On(i + 1, k + 1), On(i, k + 1), cloth, Remiris.Art.Pat.Plaster); if (i > rows / 2) m.Quad(On(i, k + 1), On(i + 1, k + 1), On(i + 1, k), On(i, k), cloth.Darkened(0.35f), Remiris.Art.Pat.Plaster); }
            _lapCloth = new Node3D { Name = "LapCloth" }; AddChild(_lapCloth); m.Build(_lapCloth, 60f);
        }
        if (_lapCloth != null) _lapCloth.Visible = sits;
    }

    void Tails(float d)
    {
        var r = _rig;
        // the body's forward speed (m/s) from its own movement
        float fwd = 0f;
        if (IsInsideTree())
        {
            var p = GlobalPosition;
            if (_hasLast && d > 0f) fwd = ((p - _lastPos) / d).Dot(-GlobalBasis.Z.Normalized());
            _lastPos = p; _hasLast = true;
        }
        float thL = r.ThighL != null ? r.ThighL.Rotation.X : 0f, thR = r.ThighR != null ? r.ThighR.Rotation.X : 0f;
        // tails trail a run (swing back, +Z) and get kicked up by a thigh swinging forward under them
        float drag = Mathf.Clamp(Mathf.Abs(fwd) * 0.11f, 0f, 0.7f);
        float tgtL = Mathf.Clamp(Mathf.Max(thL, 0f) * 0.55f, 0f, 1.1f) - drag;
        float tgtR = Mathf.Clamp(Mathf.Max(thR, 0f) * 0.55f, 0f, 1.1f) - drag;
        if (d <= 0f) { _tailL = tgtL; _tailR = tgtR; _tailVL = _tailVR = 0f; }
        else
        {
            Spring(ref _tailL, ref _tailVL, tgtL, d);
            Spring(ref _tailR, ref _tailVR, tgtR, d);
        }
        // positive X swings the bottom forward; the tail sits behind the thigh, so it only follows, never cuts through
        _q[BTailL] = Rx(_tailL) * Rz(-0.05f);
        _q[BTailR] = Rx(_tailR) * Rz(0.05f);
        if (_skirt is { } cloth) Lap(cloth.Darkened(0.25f), r.NpcSit > 0 && r.Pose == "sit");
    }

    static void Spring(ref float x, ref float v, float target, float d)
    {
        float k = Constants.SkinTailStiffness, c = Constants.SkinTailDamping;
        v += ((target - x) * k - v * c) * d;
        x += v * d;
        x = Mathf.Clamp(x, -1.2f, 1.2f);
    }

    // ================================================================= the mesh
    sealed class Surf
    {
        public readonly List<Vector3> V = new(), N = new();
        public readonly List<int> B = new(), I = new();
        public readonly List<float> W = new();
        public Material Mat;
        /// <summary>Drawn in the shared vertex-colour surface with this colour (null: its own surface).</summary>
        public Color? Tint;
        /// <summary>Per-vertex colours (the crowd's merged head); used in place of Tint when set.</summary>
        public List<Color> C;
        public bool Shirt;
        /// <summary>Drawn on its own emissive surface (the Flame armor's lit seams).</summary>
        public bool Glow;
    }

    /// <summary>One cross-section of a loft: centre, two axes (a = width, b = depth), radii (a, b toward -b, b toward
    /// +b) and up to two bones with weights.</summary>
    struct Ring
    {
        public Vector3 C, A, Bx;
        public float Ra, Rneg, Rpos;
        public int B0, B1; public float W1;
    }

    static Ring R(Vector3 c, float ra, float rneg, float rpos, int b0, int b1 = -1, float w1 = 0f, bool horizontal = false) => new()
    {
        C = c, A = Vector3.Right, Bx = horizontal ? Vector3.Up : Vector3.Back,
        Ra = ra, Rneg = rneg, Rpos = rpos, B0 = b0, B1 = b1 < 0 ? b0 : b1, W1 = b1 < 0 ? 0f : w1,
    };

    static void Vert(Surf s, Vector3 p, Vector3 n, int b0, int b1, float w1)
    {
        s.V.Add(p); s.N.Add(n);
        if (b0 == b1 || w1 <= 0f) { s.B.Add(b0); s.B.Add(0); s.B.Add(0); s.B.Add(0); s.W.Add(1f); s.W.Add(0f); s.W.Add(0f); s.W.Add(0f); }
        else if (w1 >= 1f) { s.B.Add(b1); s.B.Add(0); s.B.Add(0); s.B.Add(0); s.W.Add(1f); s.W.Add(0f); s.W.Add(0f); s.W.Add(0f); }
        else { s.B.Add(b0); s.B.Add(b1); s.B.Add(0); s.B.Add(0); s.W.Add(1f - w1); s.W.Add(w1); s.W.Add(0f); s.W.Add(0f); }
    }

    /// <summary>Godot's front faces wind clockwise: flip a triangle whose cross product points out.</summary>
    static void Tri(Surf s, int a, int b, int c, Vector3 outward)
    {
        var n = (s.V[b] - s.V[a]).Cross(s.V[c] - s.V[a]);
        if (n.Dot(outward) > 0f) { s.I.Add(a); s.I.Add(c); s.I.Add(b); }
        else { s.I.Add(a); s.I.Add(b); s.I.Add(c); }
    }

    static void Loft(Surf s, IList<Ring> rings, int seg, bool capStart = true, bool capEnd = true)
    {
        int start = s.V.Count;
        foreach (var r in rings)
            for (int k = 0; k < seg; k++)
            {
                float a = Mathf.Tau * k / seg, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                float rb = sa < 0f ? r.Rneg : r.Rpos;
                var off = r.A * (ca * r.Ra) + r.Bx * (sa * rb);
                var nrm = (r.A * (ca / Mathf.Max(r.Ra, 1e-3f)) + r.Bx * (sa / Mathf.Max(rb, 1e-3f))).Normalized();
                Vert(s, r.C + off, nrm, r.B0, r.B1, r.W1);
            }
        for (int i = 0; i + 1 < rings.Count; i++)
            for (int k = 0; k < seg; k++)
            {
                int k1 = (k + 1) % seg;
                int a = start + i * seg + k, b = start + i * seg + k1, c = start + (i + 1) * seg + k, e = start + (i + 1) * seg + k1;
                var o = s.N[a] + s.N[b];
                Tri(s, a, b, c, o); Tri(s, b, e, c, o);
            }
        SmoothLoftNormals(s, start, rings.Count, seg);
        if (capStart) Cap(s, rings[0], rings.Count > 1 ? (rings[0].C - rings[1].C).Normalized() : Vector3.Down, start, seg);
        if (capEnd) Cap(s, rings[^1], rings.Count > 1 ? (rings[^1].C - rings[^2].C).Normalized() : Vector3.Up, start + (rings.Count - 1) * seg, seg);
    }

    /// <summary>Normals along the loft follow the surface's slope too (a cone's normals tilt), not just the ring.</summary>
    static void SmoothLoftNormals(Surf s, int start, int n, int seg)
    {
        if (n < 2) return;
        var acc = new Vector3[n * seg];
        for (int i = 0; i + 1 < n; i++)
            for (int k = 0; k < seg; k++)
            {
                int k1 = (k + 1) % seg;
                int a = start + i * seg + k, b = start + i * seg + k1, c = start + (i + 1) * seg + k;
                var fn = (s.V[b] - s.V[a]).Cross(s.V[c] - s.V[a]);
                if (fn.Dot(s.N[a]) < 0f) fn = -fn;
                acc[i * seg + k] += fn; acc[i * seg + k1] += fn; acc[(i + 1) * seg + k] += fn; acc[(i + 1) * seg + k1] += fn;
            }
        for (int j = 0; j < acc.Length; j++)
            if (acc[j].LengthSquared() > 1e-12f) s.N[start + j] = acc[j].Normalized();
    }

    static void Cap(Surf s, Ring r, Vector3 outward, int ringStart, int seg)
    {
        int c = s.V.Count;
        Vert(s, r.C + outward * Mathf.Min(r.Ra, Mathf.Min(r.Rneg, r.Rpos)) * 0.45f, outward, r.B0, r.B1, r.W1);
        for (int k = 0; k < seg; k++) Tri(s, c, ringStart + k, ringStart + (k + 1) % seg, outward);
    }

    /// <summary>A curved panel (coat tails): rows top to bottom, each a list of points; two-sided.</summary>
    static void Panel(Surf s, List<Vector3[]> rows, List<(int b0, int b1, float w1)> rowBones, Vector3 outHint)
    {
        for (int side = 0; side < 2; side++)
        {
            int start = s.V.Count; int cols = rows[0].Length;
            for (int i = 0; i < rows.Count; i++)
                for (int j = 0; j < cols; j++)
                {
                    var p = rows[i][j];
                    var rad = new Vector3(p.X, 0f, p.Z);
                    var nOut = (rad.LengthSquared() > 1e-6f ? rad.Normalized() : Vector3.Back) * (side == 0 ? 1f : -1f);
                    Vert(s, p - nOut * (side == 0 ? 0f : -0.006f), nOut, rowBones[i].b0, rowBones[i].b1, rowBones[i].w1);
                }
            for (int i = 0; i + 1 < rows.Count; i++)
                for (int j = 0; j + 1 < cols; j++)
                {
                    int a = start + i * cols + j, b = a + 1, c = a + cols, e = c + 1;
                    var o = s.N[a];
                    Tri(s, a, b, c, o); Tri(s, b, e, c, o);
                }
        }
        _ = outHint;
    }

    static void Box(Surf s, Vector3 c, Vector3 half, int bone, Basis? rot = null)
    {
        var bs = rot ?? Basis.Identity;
        var faces = new[] { Vector3.Right, Vector3.Left, Vector3.Up, Vector3.Down, Vector3.Back, Vector3.Forward };
        foreach (var f in faces)
        {
            var u = Mathf.Abs(f.Y) > 0.5f ? Vector3.Right : Vector3.Up;
            var v = f.Cross(u);
            int st = s.V.Count;
            var n = bs * f;
            foreach (var (a, b) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                Vert(s, c + bs * ((f + u * a + v * b) * half), n, bone, bone, 0f);
            Tri(s, st, st + 1, st + 2, n); Tri(s, st, st + 2, st + 3, n);
        }
    }

    void BuildMesh(HumanRig.Look look, Material shirt)
    {
        var sh = Shape;
        string fit = look.Flame != null || look.FlameCloak > 0 ? "period" : sh.Outfit;   // the Flame armor sits over the plain period cut
        var coatC = fit switch { "coat" => new Color("#5C4634"), "scout" => new Color("#8A4A2A"), "cape" => new Color("#CFC3A8"), _ => look.Coat ?? new Color("#4A3A2C") };
        var emerald = new Color("#1F7A5A");
        var wrapC = new Color("#BFA77A");
        var surfs = new List<Surf>();
        Surf S(Material m, bool isShirt = false) { var x = new Surf { Mat = m, Shirt = isShirt }; surfs.Add(x); return x; }
        Surf T(Color c) { var x = new Surf { Tint = c }; surfs.Add(x); return x; }
        // perf (12/13): everything but the shirt draws as ONE vertex-coloured surface (2 draws a view, not 7)
        var coat = T(coatC);
        var linen = _crowd ? T(look.Shirt ?? new Color("#D8CDB4")) : S(shirt ?? HumanRig.Mat(new Color("#D8CDB4"), 0.9f), true);   // crowd: the shirt joins the one vertex-coloured draw
        var trousers = T(fit switch { "coat" => new Color("#2E2C33"), "scout" => new Color("#4A4A3A"), "cape" => new Color("#5C5248"), _ => look.Pants ?? new Color(0.25f, 0.24f, 0.30f) });
        var leatherC = look.Barefoot ? look.Skin ?? new Color(0.86f, 0.68f, 0.54f) : fit == "period" ? look.Boots ?? new Color(0.22f, 0.15f, 0.10f) : new Color("#4A3226");
        var leather = T(leatherC);
        var leatherWorn = T(look.Barefoot ? leatherC : leatherC.Lightened(0.16f).Lerp(new Color("#8A6A4A"), 0.15f));   // 12/13 detail pass: boot cuffs and toe caps worn paler
        var sole = T(look.Barefoot ? leatherC.Darkened(0.12f) : leatherC.Darkened(0.55f));
        var seam = T(coatC.Darkened(0.32f));
        var skin = T(look.Skin ?? new Color(0.86f, 0.68f, 0.54f));
        var brass = T(new Color("#B08A4A"));
        var cloth = T(fit == "period" ? look.NeckCloth ?? coatC.Darkened(0.35f) : emerald);
        var longCoat = T(new Color("#3A404C"));
        var cape = T(new Color("#2E3A55"));
        var wrap = T(wrapC);
        var steel = T(new Color("#9AA0A8"));
        var gold = T(new Color("#E8C060"));
        // sleeves: the linen shirt (period, half-cape tunic) or the coat / jacket cloth
        var sleeve = fit switch { "coat" => longCoat, "scout" => coat, _ => linen };
        bool vest = fit != "period" || look.Coat != null;   // 12/13: a cast member with no coat wears the shirt to the collar (Wade, Holm, Kaelin)
        bool openFront = (fit is "period" or "coat") && vest;
        if (!vest) coat = linen;

        float ch = sh.Chest, wa = sh.Waist, hp = sh.Hip, lb = sh.Limb, th = sh.Thigh, nk = sh.Neck;
        float cw = 1f + (ch - 1f) * 0.45f;   // a heavier chest deepens more than it widens (the arms need room)
        // ---- pelvis (trousers) and the waistcoat torso (coat cloth), one loft each
        Loft(trousers, new[]
        {
            R(new(0, 0.825f, 0.016f), 0.04f * hp, 0.028f * hp, 0.05f * hp, BHips),
            R(new(0, 0.85f, 0.01f), 0.1f * hp, 0.062f * hp, 0.092f * hp, BHips),
            R(new(0, 0.885f, 0.005f), 0.152f * hp, 0.094f * hp, 0.11f * hp, BHips),
            R(new(0, 0.95f, 0.005f), 0.156f * wa, 0.097f * wa, 0.107f * wa, BHips),
        }, 20, true, false);
        float hem = vest ? 0f : 0.062f;   // 12/29: a plain shirt is tucked in at the belt; a waistcoat hangs over it
        Loft(coat, new[]
        {
            R(new(0, 0.872f + hem, 0.004f), 0.158f * hp, 0.1f * hp, 0.114f * hp, BHips),
            R(new(0, 0.878f + hem, 0.004f), 0.166f * Mathf.Lerp(hp, wa, vest ? 0f : 0.35f), 0.106f * hp, 0.12f * hp, BHips),
            R(new(0, Mathf.Max(0.92f, 0.885f + hem), 0.004f), 0.166f * Mathf.Lerp(hp, wa, 0.3f), 0.106f * hp, 0.118f * hp, BHips),
            R(new(0, 1.00f, 0.004f), 0.16f * wa, 0.104f * wa, 0.112f * wa, BHips, BSpine, 0.5f),
            R(new(0, 1.10f, 0.004f), 0.152f * wa, 0.104f * wa, 0.106f * wa, BSpine),
            R(new(0, 1.20f, 0.004f), 0.166f * cw, 0.116f * ch, 0.11f * ch, BSpine, BChest, 0.5f),
            R(new(0, 1.30f, 0.0f), 0.182f * cw, 0.126f * ch, 0.115f * ch, BChest),
            R(new(0, 1.40f, 0.004f), 0.192f * Mathf.Lerp(1f, sh.Shoulder, 0.6f), 0.118f * ch, 0.112f * ch, BChest),
            R(new(0, 1.46f, 0.008f), 0.176f * sh.Shoulder, 0.098f * cw, 0.096f * cw, BChest),
            R(new(0, 1.50f, 0.01f), 0.115f, 0.072f, 0.07f, BChest, BNeck, 0.2f),
        }, 20, false, true);   // no bottom cap: its point poked below the hem (the trousers fill the inside)
        // the shirt down the open front of the waistcoat, three brass buttons on its edge
        if (openFront)
        {
            int st = linen.V.Count;
            float[] ys = { 1.22f, 1.31f, 1.40f, 1.48f }; float[] hw = { 0.012f, 0.035f, 0.05f, 0.045f };
            float[] zs = { -0.119f * ch - 0.005f, -0.127f * ch - 0.005f, -0.119f * ch - 0.006f, -0.1f * cw - 0.004f };
            for (int i = 0; i < ys.Length; i++)
            {
                int bone = ys[i] < 1.25f ? BSpine : BChest;
                Vert(linen, new(-hw[i], ys[i], zs[i]), Vector3.Forward, bone, bone, 0f);
                Vert(linen, new(hw[i], ys[i], zs[i]), Vector3.Forward, bone, bone, 0f);
            }
            for (int i = 0; i + 1 < ys.Length; i++)
            {
                int a = st + i * 2; Tri(linen, a, a + 1, a + 2, Vector3.Forward); Tri(linen, a + 1, a + 3, a + 2, Vector3.Forward);
            }
            for (int i = 0; i < 3; i++)
                Box(brass, new(0.03f, 1.02f + 0.075f * i, -0.108f * wa - 0.006f), new(0.008f, 0.008f, 0.005f), i == 0 ? BSpine : BSpine);
        }
        // seams (12/13 detail pass): centre back and both sides, and the pocket welts
        if (openFront)
        {
            Box(seam, new(0, 1.12f, 0.104f * wa + 0.001f), new(0.0025f, 0.2f, 0.002f), BSpine);
            foreach (var sx in new[] { -1f, 1f })
            {
                Box(seam, new(sx * 0.158f * wa, 1.1f, 0.012f), new(0.002f, 0.18f, 0.0025f), BSpine, new Basis(Vector3.Forward, sx * 0.05f));
                Box(seam, new(sx * 0.085f, 1.03f, -0.106f * wa - 0.002f), new(0.028f, 0.003f, 0.002f), BSpine, new Basis(Vector3.Up, sx * 0.25f));   // pocket welt
            }
        }
        // belt and buckle
        Loft(leather, new[]
        {
            R(new(0, 0.935f, 0.004f), 0.176f * Mathf.Lerp(hp, wa, 0.35f), 0.112f * hp, 0.126f * hp, BHips),
            R(new(0, 0.975f, 0.004f), 0.168f * wa, 0.11f * wa, 0.118f * wa, BHips),
        }, 20, false, false);
        Box(brass, new(0, 0.955f, -0.112f * hp - 0.006f), new(0.024f, 0.018f, 0.006f), BHips);

        // ---- neck, collar and neck cloth
        Loft(skin, new[]
        {
            R(new(0, 1.45f, 0.012f), 0.05f * nk, 0.048f * nk, 0.05f * nk, BNeck),
            R(new(0, 1.55f, 0.012f), 0.048f * nk, 0.046f * nk, 0.048f * nk, BNeck, BHead, 0.3f),
            R(new(0, 1.64f, 0.02f), 0.046f * nk, 0.044f * nk, 0.046f * nk, BHead),
        }, 12, false, false);
        Loft(fit == "scout" ? cloth : linen, new[]
        {
            R(new(0, 1.47f, 0.01f), (fit == "scout" ? 0.085f : 0.074f) * nk, (fit == "scout" ? 0.085f : 0.074f) * nk, (fit == "scout" ? 0.08f : 0.072f) * nk, BNeck),
            R(new(0, 1.545f, 0.012f), (fit == "scout" ? 0.072f : 0.066f) * nk, (fit == "scout" ? 0.072f : 0.066f) * nk, 0.066f * nk, BNeck),
        }, 14, false, false);
        if (openFront)
        {
            Box(cloth, new(0, 1.49f, -0.062f * nk - 0.012f), new(0.034f, 0.026f, 0.014f), BNeck);
            Box(cloth, new(0, 1.445f, -0.1f * cw - 0.004f), new(0.018f, 0.035f, 0.008f), BChest, new Basis(Vector3.Right, 0.15f));
        }

        // ---- arms: linen sleeves, coat-cloth cuffs, hands
        foreach (var (s, cl, ua, la, ha, fi) in new[] { (-1f, BClavL, BUpperArmL, BLowerArmL, BHandL, BFingersL), (1f, BClavR, BUpperArmR, BLowerArmR, BHandR, BFingersR) })
        {
            float x = ShoulderHalfW * s;
            Loft(sleeve, new[]
            {
                R(new(x - 0.03f * s, 1.497f, 0.004f), 0.034f * lb, 0.038f * lb, 0.038f * lb, cl, ua, 0.15f),
                R(new(x + 0.004f * s, 1.455f, 0.0f), 0.06f * lb, 0.06f * lb, 0.06f * lb, ua, cl, 0.35f),
                R(new(x + 0.004f * s, 1.35f, 0.0f), 0.058f * lb, 0.058f * lb, 0.058f * lb, ua),
                R(new(x, 1.25f, 0.0f), 0.052f * lb, 0.052f * lb, 0.052f * lb, ua),
                // folds bunch in the crook of the elbow (12/13 detail pass)
                R(new(x, 1.215f, 0.001f), 0.053f * lb, 0.054f * lb, 0.05f * lb, ua, la, 0.3f),
                R(new(x, 1.195f, 0.0f), 0.049f * lb, 0.048f * lb, 0.049f * lb, ua, la, 0.5f),
                R(new(x, 1.175f, 0.001f), 0.052f * lb, 0.053f * lb, 0.05f * lb, ua, la, 0.6f),
                R(new(x, 1.13f, 0.0f), 0.049f * lb, 0.049f * lb, 0.049f * lb, la, ua, 0.15f),
                R(new(x, 1.07f, 0.0f), 0.046f * lb, 0.046f * lb, 0.046f * lb, la),
                // the sleeve gathers above the cuff
                R(new(x, 1.035f, 0.0f), 0.047f * lb, 0.047f * lb, 0.047f * lb, la),
                R(new(x, 1.02f, 0.0f), 0.044f * lb, 0.044f * lb, 0.044f * lb, la),
                R(new(x, 1.005f, 0.0f), 0.045f * lb, 0.045f * lb, 0.045f * lb, la),
                R(new(x, 0.985f, 0.0f), 0.041f * lb, 0.041f * lb, 0.041f * lb, la),
            }, 16, true, false);
            Loft(coat, new[]
            {
                R(new(x, 0.998f, 0.0f), 0.043f * lb, 0.043f * lb, 0.043f * lb, la),
                R(new(x, 0.992f, 0.0f), 0.0465f * lb, 0.0465f * lb, 0.0465f * lb, la),
                R(new(x, 0.958f, 0.0f), 0.0475f * lb, 0.0475f * lb, 0.0475f * lb, la),
                R(new(x, 0.952f, 0.0f), 0.043f * lb, 0.043f * lb, 0.043f * lb, la),
            }, 16, false, false);
            // hand (12/13 detail pass): wrist, palm and the knuckle ridge on the hand bone; four fingers and a thumb in two
            // and three joints on the finger bone (it curls them round a grip). The palm faces the thigh; the thumb is forward (-Z).
            float hx = x;
            float hs = sh.Hand;
            Loft(skin, new[]
            {
                R(new(hx, 0.965f, 0.0f), 0.03f * hs, 0.032f * hs, 0.032f * hs, la, ha, 0.6f),
                R(new(hx, 0.935f, 0.0f), 0.021f * hs, 0.038f * hs, 0.038f * hs, ha),
                R(new(hx + 0.001f * s, 0.895f, 0.001f), 0.02f * hs, 0.045f * hs, 0.043f * hs, ha),
                R(new(hx + 0.002f * s, 0.862f, 0.001f), 0.018f * hs, 0.046f * hs, 0.042f * hs, ha),   // the knuckle line
                R(new(hx + 0.001f * s, 0.85f, 0.001f), 0.013f * hs, 0.042f * hs, 0.038f * hs, ha, fi, 0.3f),
            }, 12, false, true);
            var fz = new[] { -0.029f, -0.0098f, 0.0098f, 0.028f };
            var fl = new[] { 0.062f, 0.07f, 0.066f, 0.053f };
            var fr = new[] { 0.0104f, 0.0108f, 0.0102f, 0.0092f };
            for (int f = 0; f < 4; f++)
            {
                float z = fz[f] * hs, l = fl[f] * hs, r = fr[f] * hs, top = 0.858f;
                float curl = 0.004f * hs;   // a relaxed hand: fingertips drift toward the palm
                Loft(skin, new[]
                {
                    R(new(hx + 0.002f * s, top, z), r * 1.05f, r * 1.05f, r * 1.05f, ha, fi, 0.6f),
                    R(new(hx + 0.001f * s, top - l * 0.42f, z * 1.03f), r * 1.08f, r, r, fi),   // middle knuckle
                    R(new(hx - curl * 0.5f * s, top - l * 0.7f, z * 1.04f), r * 0.9f, r * 0.9f, r * 0.9f, fi),
                    R(new(hx - curl * s, top - l * 0.95f, z * 1.05f), r * 0.78f, r * 0.75f, r * 0.75f, fi),
                }, 8, false, true);
            }
            // thumb: out of the palm's heel, forward and down
            Loft(skin, new[]
            {
                R(new(hx - 0.004f * s, 0.93f, -0.03f * hs), 0.016f * hs, 0.016f * hs, 0.016f * hs, ha),
                R(new(hx - 0.007f * s, 0.9f, -0.046f * hs), 0.0125f * hs, 0.0125f * hs, 0.0125f * hs, ha),
                R(new(hx - 0.01f * s, 0.872f, -0.053f * hs), 0.011f * hs, 0.011f * hs, 0.011f * hs, ha, fi, 0.4f),
                R(new(hx - 0.013f * s, 0.85f, -0.054f * hs), 0.0085f * hs, 0.0085f * hs, 0.0085f * hs, fi),
            }, 8, false, true);
        }

        // ---- legs: trousers to mid-shin, tall boots, feet on their own bones
        foreach (var (s, ul, ll, ft, to) in new[] { (-1f, BUpperLegL, BLowerLegL, BFootL, BToesL), (1f, BUpperLegR, BLowerLegR, BFootR, BToesR) })
        {
            float x = HipHalfW * s;
            // 12/29: the top of the thigh meets the hip (it stood out past the belt like a shelf on the thicker builds)
            float hipR = Mathf.Clamp(0.166f * hp + 0.018f - (0.101f + 0.5f * HipHalfW * (hp * sh.Stance - 1f)), 0.05f, 0.086f * hp * th);
            if (look.Skirt != null) hipR *= 0.8f;   // under a skirt: the striding thigh stays inside it
            float bootR = Mathf.Min(lb, sh.Boot * 1.04f);   // the cloth goes into the boot, not over it
            Loft(trousers, new[]
            {
                R(new(x + 0.002f * s, 0.94f, 0.005f), hipR * 0.72f, 0.074f * hp, 0.078f * hp, BHips, ul, 0.4f),
                R(new(x + 0.006f * s, 0.9f, 0.005f), hipR, 0.088f * hp * Mathf.Lerp(1f, th, 0.5f), 0.094f * hp * Mathf.Lerp(1f, th, 0.5f), BHips, ul, 0.5f),
                R(new(x + 0.005f * s, 0.855f, 0.004f), Mathf.Lerp(hipR, 0.08f * th, 0.62f) + 0.002f, 0.084f * Mathf.Lerp(1f, th, 0.8f), 0.089f * Mathf.Lerp(1f, th, 0.8f), ul, BHips, 0.2f),
                R(new(x + 0.004f * s, 0.8f, 0.004f), 0.08f * th, 0.08f * th, 0.084f * th, ul),
                R(new(x, 0.66f, 0.0f), 0.068f * th, 0.068f * th, 0.07f * th, ul),
                R(new(x, 0.55f, -0.002f), 0.06f * lb, 0.062f * lb, 0.058f * lb, ul, ll, 0.2f),
                // the knee: cloth pulled over the front, creased behind
                R(new(x, 0.515f, -0.004f), 0.058f * lb, 0.063f * lb, 0.054f * lb, ul, ll, 0.4f),
                R(new(x, 0.495f, 0.0f), 0.057f * lb, 0.06f * lb, 0.05f * lb, ul, ll, 0.55f),
                R(new(x, 0.475f, 0.0f), 0.056f * lb, 0.058f * lb, 0.055f * lb, ll, ul, 0.3f),
                // stacked folds where the trousers go into the boot
                R(new(x, 0.43f, 0.0f), 0.058f * bootR, 0.06f * bootR, 0.06f * bootR, ll),
                R(new(x, 0.415f, 0.0f), 0.055f * bootR, 0.056f * bootR, 0.056f * bootR, ll),
                R(new(x, 0.4f, 0.0f), 0.059f * bootR, 0.06f * bootR, 0.061f * bootR, ll),
                R(new(x, 0.38f, 0.0f), 0.054f * bootR, 0.054f * bootR, 0.058f * bootR, ll),
            }, 16, false, false);
            float bt = sh.Boot;
            Loft(leatherWorn, new[]
            {
                R(new(x, 0.375f, 0.0f), 0.064f * bt, 0.065f * bt, 0.067f * bt, ll),
                R(new(x, 0.395f, 0.0f), 0.07f * bt, 0.071f * bt, 0.073f * bt, ll),
                R(new(x, 0.445f, 0.0f), 0.071f * bt, 0.072f * bt, 0.074f * bt, ll),
                R(new(x, 0.45f, 0.0f), 0.066f * bt, 0.067f * bt, 0.069f * bt, ll),
            }, 16, false, false);
            Loft(leather, new[]
            {
                R(new(x, 0.40f, 0.0f), 0.063f * bt, 0.064f * bt, 0.066f * bt, ll),
                R(new(x, 0.30f, 0.002f), 0.058f * bt, 0.058f * bt, 0.062f * bt, ll),
                R(new(x, 0.18f, 0.006f), 0.05f * bt, 0.05f * bt, 0.054f * bt, ll),
                R(new(x, 0.11f, 0.01f), 0.047f * bt, 0.048f * bt, 0.05f * bt, ll, ft, 0.5f),
            }, 12, false, false);
            // the foot, along -Z: heel to toe
            Loft(leather, new[]
            {
                R(new(x, 0.05f, 0.055f), 0.04f * bt, 0.05f, 0.04f, ft, -1, 0f, true),
                R(new(x, 0.055f, 0.0f), 0.047f * bt, 0.055f, 0.05f, ft, -1, 0f, true),
                R(new(x, 0.042f, -0.085f), 0.05f * bt, 0.042f, 0.036f, ft, -1, 0f, true),
                R(new(x, 0.032f, -0.13f), 0.048f * bt, 0.032f, 0.026f, ft, to, 0.5f, true),
                R(new(x, 0.026f, -0.175f), 0.042f * bt, 0.026f, 0.02f, to, -1, 0f, true),
                R(new(x, 0.022f, -0.2f), 0.03f * bt, 0.02f, 0.016f, to, -1, 0f, true),
            }, 12, true, true);
            // sole and heel, a darker band round the bottom of the foot
            Loft(sole, new[]
            {
                R(new(x, 0.012f, 0.06f), 0.044f * bt, 0.012f, 0.012f, ft, -1, 0f, true),
                R(new(x, 0.012f, 0.0f), 0.051f * bt, 0.012f, 0.012f, ft, -1, 0f, true),
                R(new(x, 0.012f, -0.13f), 0.052f * bt, 0.012f, 0.012f, ft, to, 0.5f, true),
                R(new(x, 0.012f, -0.2f), 0.034f * bt, 0.012f, 0.012f, to, -1, 0f, true),
            }, 10, true, true);

        }

        // ---- coat tails: two curved panels behind, hip to knee (the front stays open so a stride never cuts them)
        if (fit == "period" && vest && CastTails(look.Cast ?? look.Folk))
        foreach (var (s, tb) in new[] { (-1f, BTailL), (1f, BTailR) })
        {
            var rows = new List<Vector3[]>(); var rb = new List<(int, int, float)>();
            float len = 0.46f * sh.CoatLen;
            int nr = 6, nc = 5;
            for (int i = 0; i < nr; i++)
            {
                float u = i / (float)(nr - 1);
                float y = 0.93f - u * len;
                float flare = 1f + u * 0.18f;
                var row = new Vector3[nc];
                for (int j = 0; j < nc; j++)
                {
                    float v = j / (float)(nc - 1);              // 0 = centre back, 1 = the side
                    float a = Mathf.Lerp(0.04f, 1.38f, v);       // angle round the body from the back
                    float rx = 0.178f * hp * flare, rz = 0.128f * hp * flare;
                    row[j] = new Vector3(Mathf.Sin(a) * rx * s, y, Mathf.Cos(a) * rz + 0.006f);
                }
                rows.Add(row);
                rb.Add(u < 0.08f ? (BHips, BHips, 0f) : (BHips, tb, Mathf.Clamp(u * 1.6f, 0f, 1f)));
            }
            Panel(coat, rows, rb, Vector3.Back);
        }

        Outfit(fit, sh, longCoat, cape, cloth, wrap, steel, gold, leather);
        CastKit(look, sh, surfs);
        if (_crowd) CrowdHead(look, sh, surfs);
        if (look.Flame != null || look.FlameCloak > 0) FlameKit(look, sh, surfs);
        foreach (var x in surfs) { Swell(x); Warp(x); }

        // ---- commit: the shirt on its own surface (it swaps tints), the rest merged with vertex colours
        var am = new ArrayMesh();
        int si = 0;
        void Commit(List<Surf> group, Material mat, bool shirtSurf)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var b = new List<int>(); var w = new List<float>(); var idx = new List<int>(); var col = new List<Color>();
            foreach (var s in group)
            {
                int o = v.Count;
                v.AddRange(s.V); n.AddRange(s.N); b.AddRange(s.B); w.AddRange(s.W);
                foreach (var k in s.I) idx.Add(k + o);
                var c = s.Tint ?? Colors.White;
                if (s.C != null) col.AddRange(s.C);
                else for (int k = 0; k < s.V.Count; k++) col.Add(c);
            }
            if (v.Count == 0) return;
            var arr = new Godot.Collections.Array();
            arr.Resize((int)Godot.Mesh.ArrayType.Max);
            arr[(int)Godot.Mesh.ArrayType.Vertex] = v.ToArray();
            arr[(int)Godot.Mesh.ArrayType.Normal] = n.ToArray();
            if (!shirtSurf) arr[(int)Godot.Mesh.ArrayType.Color] = col.ToArray();
            arr[(int)Godot.Mesh.ArrayType.Bones] = b.ToArray();
            arr[(int)Godot.Mesh.ArrayType.Weights] = w.ToArray();
            arr[(int)Godot.Mesh.ArrayType.Index] = idx.ToArray();
            am.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arr); System.GC.KeepAlive(arr);
            am.SurfaceSetMaterial(si, mat);
            if (shirtSurf) _shirtSurface = si;
            si++;
        }
        Commit(surfs.FindAll(x => x.Tint == null && x.C == null && !x.Glow), linen.Mat, true);
        if (surfs.Exists(x => x.Glow)) { Commit(surfs.FindAll(x => x.Glow), GlowMat, false); GlowSurface = si - 1; }
        StandardMaterial3D tinted;
        if (_crowd && _crowdTinted != null) tinted = _crowdTinted;
        else { tinted = HumanRig.Mat(Colors.White, 0.78f); tinted.VertexColorUseAsAlbedo = true; tinted.VertexColorIsSrgb = true; }
        Commit(surfs.FindAll(x => x.Tint != null || x.C != null), tinted, false);
        var skinRes = new Skin();
        for (int i = 0; i < BoneNames.Length; i++)
            skinRes.AddNamedBind(BoneNames[i], new Transform3D(Basis.Identity, RestGlobal(i)).AffineInverse());
        Mesh = new MeshInstance3D
        {
            Name = "Body", Mesh = am, Skin = skinRes,
            CustomAabb = new Aabb(new Vector3(-1.2f, -0.6f, -1.2f), new Vector3(2.4f, 2.8f, 2.4f)),   // posed limbs reach past the rest box
        };
        Skeleton.AddChild(Mesh);
        Mesh.Skeleton = Mesh.GetPathTo(Skeleton);
        VertexCount = 0; foreach (var s in surfs) VertexCount += s.V.Count;
        if (_shirtSurface >= 0 && _shirt != null) Mesh.SetSurfaceOverrideMaterial(_shirtSurface, _shirt);
    }

    /// <summary>12/29 body variety: how far the belly and the bust push a torso point forward (m) at (x, y) of the base
    /// frame. <paramref name="hang"/>: cloth on the tail bones falls from the belly's edge instead of tucking back under it.</summary>
    float SwellAt(float x, float y, bool hang)
    {
        static float Bell(float d, float s) => Mathf.Exp(-d * d / (2f * s * s));
        float b = 0f;
        if (Shape.Belly > 0f)
        {
            float f = y >= 1.05f ? Bell(y - 1.05f, 0.115f) : Bell(y - 1.05f, 0.085f);
            if (hang && y < 1.0f) f = Mathf.Max(f, 0.8f * Mathf.Clamp((y - 0.1f) / 0.9f, 0f, 1f));
            b += Shape.Belly * f * Bell(x, 0.16f);
        }
        if (Shape.Bust > 0f) b += Shape.Bust * Bell(y - 1.3f, 0.06f) * Bell(Mathf.Max(0f, Mathf.Abs(x) - 0.055f), 0.055f);
        return b;
    }

    /// <summary>12/29 body variety: round the front of the torso out (Belly, Bust) through every layer at once, so any
    /// outfit, apron, belt or plate sits on the body under it. Runs in the base frame, before <see cref="Warp"/>.</summary>
    void Swell(Surf s)
    {
        if (Shape.Belly <= 0f && Shape.Bust <= 0f) return;
        for (int i = 0; i < s.V.Count; i++)
        {
            int b0 = s.B[i * 4], b1 = s.W[i * 4 + 1] > 0f ? s.B[i * 4 + 1] : b0;
            bool hang = b0 is BTailL or BTailR || b1 is BTailL or BTailR;
            if (!(hang || b0 is BHips or BSpine or BChest)) continue;
            var v = s.V[i];
            float front = Mathf.Clamp((0.02f - v.Z) / 0.09f, 0f, 1f);   // the back stays, the sides carry a little
            if (front <= 0f) continue;
            front = front * front * (3f - 2f * front);
            const float e = 0.01f;
            float d = SwellAt(v.X, v.Y, hang);
            float dx = (SwellAt(v.X + e, v.Y, hang) - SwellAt(v.X - e, v.Y, hang)) / (2f * e) * front;
            float dy = (SwellAt(v.X, v.Y + e, hang) - SwellAt(v.X, v.Y - e, hang)) / (2f * e) * front;
            s.V[i] = v with { Z = v.Z - d * front };
            var n = s.N[i];
            n = new Vector3(n.X + dx * n.Z, n.Y + dy * n.Z, n.Z);   // the normal of z' = z - d(x, y)
            if (n.LengthSquared() > 1e-8f) s.N[i] = n.Normalized();
        }
    }

    /// <summary>Re-proportion the modelled mesh (base frame) to this body's bones: each vertex goes with its bones, limb
    /// pieces stretch along their own length (linear blend of the per-bone moves, like skinning the rest change).</summary>
    void Warp(Surf s)
    {
        if (ReferenceEquals(_off, Off)) return;
        var oldG = new Vector3[BoneNames.Length]; var newG = new Vector3[BoneNames.Length]; var len = new float[BoneNames.Length];
        for (int b = 0; b < BoneNames.Length; b++) { oldG[b] = RestGlobal(b, Off); newG[b] = RestGlobal(b, _off); len[b] = 1f; }
        foreach (var (b, child) in new[] { (BUpperArmL, BLowerArmL), (BLowerArmL, BHandL), (BUpperArmR, BLowerArmR), (BLowerArmR, BHandR), (BHandL, BFingersL), (BHandR, BFingersR),
                     (BUpperLegL, BLowerLegL), (BLowerLegL, BFootL), (BUpperLegR, BLowerLegR), (BLowerLegR, BFootR), (BNeck, BHead) })
            len[b] = _off[child].Length() / Mathf.Max(Off[child].Length(), 1e-4f);
        float fingers = Shape.Hand;
        len[BFingersL] = len[BFingersR] = fingers;
        for (int i = 0; i < s.V.Count; i++)
        {
            var v = s.V[i]; var acc = Vector3.Zero; float wsum = 0f;
            for (int k = 0; k < 4; k++)
            {
                float w = s.W[i * 4 + k]; if (w <= 0f) continue;
                int b = s.B[i * 4 + k];
                var local = v - oldG[b];
                local.Y *= len[b];
                if (b is BFootL or BFootR or BToesL or BToesR) local.Z *= Shape.Boot;
                acc += (newG[b] + local) * w; wsum += w;
            }
            if (wsum > 0f) s.V[i] = acc / wsum;
        }
    }

    /// <summary>A cloth sheet wrapped round the body: angle a from the back (0, +Z) toward the sides (sin a picks the side,
    /// + = the character's right), rows top to bottom; radius and bones per row.</summary>
    static void Wrap(Surf s, float[] ys, float a0, float a1, int cols, System.Func<float, (float rx, float rz, float zc)> radius, System.Func<float, (int, int, float)> bones)
    {
        var rows = new List<Vector3[]>(); var rb = new List<(int, int, float)>();
        foreach (var y in ys)
        {
            var (rx, rz, zc) = radius(y);
            var row = new Vector3[cols];
            for (int j = 0; j < cols; j++)
            {
                float a = Mathf.Lerp(a0, a1, j / (float)(cols - 1));
                row[j] = new Vector3(Mathf.Sin(a) * rx, y, Mathf.Cos(a) * rz + zc);
            }
            rows.Add(row); rb.Add(bones(y));
        }
        Panel(s, rows, rb, Vector3.Back);
    }

    static (int, int, float) TorsoBones(float y, int tail) =>
        y >= 1.25f ? (BChest, BChest, 0f) : y >= 1.08f ? (BSpine, BChest, Mathf.Clamp((y - 1.08f) / 0.17f, 0f, 1f))
        : y >= 0.92f ? (BHips, BSpine, Mathf.Clamp((y - 0.92f) / 0.16f, 0f, 1f)) : (BHips, tail, Mathf.Clamp((0.92f - y) / 0.28f, 0f, 1f));

    static float[] Steps(float top, float bottom, int n)
    {
        var a = new float[n];
        for (int i = 0; i < n; i++) a[i] = Mathf.Lerp(top, bottom, i / (float)(n - 1));
        return a;
    }

    /// <summary>The three silhouettes on the 12/13 sheet (A coat and ring, B scout, C half-cape runner). DRAFT until the
    /// pick; "period" adds nothing (the 12/09 clothes).</summary>
    void Outfit(string fit, BodyShape sh, Surf longCoat, Surf cape, Surf cloth, Surf wrap, Surf steel, Surf gold, Surf leather)
    {
        float hp = sh.Hip, wa = sh.Waist, ch = sh.Chest, lb = sh.Limb;
        void Forearm(Surf m, float side, float top, float bottom, float r)
        {
            int la = side < 0 ? BLowerArmL : BLowerArmR;
            Loft(m, new[] { R(new(ShoulderHalfW * side, top, 0f), r * lb, r * lb, r * lb, la), R(new(ShoulderHalfW * side, bottom, 0f), (r + 0.004f) * lb, (r + 0.004f) * lb, (r + 0.004f) * lb, la) }, 12, false, false);
        }
        switch (fit)
        {
            case "coat":
            {
                // long open coat to the knee, flaring; the front stays open over the waistcoat
                (float, float, float) Rad(float y) => y > 1.3f ? (0.212f * sh.Shoulder, 0.138f * ch, 0.004f)
                    : y > 1.0f ? (Mathf.Lerp(0.182f * wa, 0.212f * sh.Shoulder, (y - 1.0f) / 0.3f), 0.13f, 0.004f)
                    : y > 0.9f ? (0.186f * hp, 0.134f * hp, 0.004f) : (Mathf.Lerp(0.26f, 0.186f * hp, (y - 0.42f) / 0.48f), Mathf.Lerp(0.2f, 0.134f * hp, (y - 0.42f) / 0.48f), 0.01f);
                foreach (var (s, tail) in new[] { (-1f, BTailL), (1f, BTailR) })
                    Wrap(longCoat, Steps(1.47f, 0.42f, 11), 0.03f * s, (Mathf.Pi - 0.42f) * s, 9, Rad, y => TorsoBones(y, tail));
                // high standing collar round the back of the neck
                Wrap(longCoat, new[] { 1.62f, 1.44f }, -2.3f, 2.3f, 11, y => y > 1.5f ? (0.098f, 0.1f, 0.03f) : (0.112f, 0.105f, 0.015f), y => y > 1.5f ? (BNeck, BNeck, 0f) : (BChest, BChest, 0f));
                // the wrapped casting forearm (left), a gold ring where the Flame armour will close
                Forearm(wrap, -1f, 1.11f, 0.97f, 0.056f);
                Forearm(gold, -1f, 1.015f, 0.995f, 0.062f);
                break;
            }
            case "scout":
            {
                // steel plate over the left shoulder
                float x = -ShoulderHalfW - 0.02f;
                Loft(steel, new[]
                {
                    R(new(x + 0.02f, 1.545f, 0f), 0.03f, 0.03f, 0.03f, BClavL),
                    R(new(x, 1.51f, 0f), 0.08f, 0.082f, 0.085f, BClavL, BUpperArmL, 0.5f),
                    R(new(x - 0.008f, 1.43f, 0f), 0.093f, 0.092f, 0.096f, BUpperArmL),
                    R(new(x - 0.01f, 1.385f, 0f), 0.09f, 0.088f, 0.092f, BUpperArmL),
                }, 14, true, false);
                // the scarf's long tail, trailing out to the right
                {
                    var rows = new List<Vector3[]>(); var rb = new List<(int, int, float)>();
                    int n = 9;
                    for (int r = 0; r < 2; r++)
                    {
                        var row = new Vector3[n];
                        for (int j = 0; j < n; j++)
                        {
                            float u = j / (float)(n - 1);
                            float y = Mathf.Lerp(1.5f, 1.35f, u * u) - r * Mathf.Lerp(0.06f, 0.085f, u);
                            row[j] = new Vector3(Mathf.Lerp(0.05f, 0.44f, u), y, Mathf.Lerp(-0.075f, 0.07f, u) + Mathf.Sin(u * 6f) * 0.015f);
                        }
                        rows.Add(row); rb.Add((BChest, BChest, 0f));
                    }
                    Panel(cloth, rows, rb, Vector3.Forward);
                }
                Forearm(wrap, -1f, 1.1f, 0.965f, 0.056f);
                Forearm(wrap, 1f, 1.1f, 0.965f, 0.056f);
                // wide belt with pouches
                Loft(leather, new[] { R(new(0, 0.9f, 0.004f), 0.182f * hp, 0.118f * hp, 0.13f * hp, BHips), R(new(0, 0.985f, 0.004f), 0.172f * wa, 0.114f * wa, 0.122f * wa, BHips) }, 20, false, false);
                foreach (var sx in new[] { -1f, 1f }) Box(leather, new(0.13f * sx * hp, 0.9f, -0.07f), new(0.035f, 0.045f, 0.03f), BHips);
                break;
            }
            case "cape":
            {
                // hood down, bunched at the back of the neck
                Loft(cape, new[]
                {
                    R(new(0, 1.45f, 0.02f), 0.16f, 0.105f, 0.13f, BChest),
                    R(new(0, 1.55f, 0.05f), 0.125f, 0.06f, 0.13f, BChest, BNeck, 0.5f),
                    R(new(0, 1.64f, 0.08f), 0.09f, 0.03f, 0.1f, BNeck),
                }, 16, false, true);
                // half cape over the left shoulder, down past the hip
                (float, float, float) Rad(float y) => y > 1.3f ? (0.26f * sh.Shoulder, 0.15f * ch, 0f) : (Mathf.Lerp(0.24f, 0.27f, (1.3f - y) / 0.6f), Mathf.Lerp(0.15f, 0.17f, (1.3f - y) / 0.6f), 0f);
                Wrap(cape, Steps(1.5f, 0.66f, 10), 0.35f, -2.3f, 11, Rad, y => TorsoBones(y, BTailL));
                // emerald sash with a hanging end, forearm and shin wraps
                Loft(cloth, new[] { R(new(0, 0.985f, 0.004f), 0.172f * wa, 0.112f * wa, 0.12f * wa, BHips), R(new(0, 1.05f, 0.004f), 0.162f * wa, 0.108f * wa, 0.114f * wa, BSpine) }, 20, false, false);
                Box(cloth, new(0.12f * wa, 0.9f, -0.085f), new(0.03f, 0.09f, 0.008f), BHips, new Basis(Vector3.Back, 0.15f));
                Forearm(wrap, -1f, 1.1f, 0.965f, 0.054f);
                Forearm(wrap, 1f, 1.1f, 0.965f, 0.054f);
                foreach (var (sx, ll) in new[] { (-1f, BLowerLegL), (1f, BLowerLegR) })
                    Loft(wrap, new[] { R(new(HipHalfW * sx, 0.38f, 0f), 0.062f * lb, 0.062f * lb, 0.065f * lb, ll), R(new(HipHalfW * sx, 0.22f, 0.004f), 0.058f * lb, 0.058f * lb, 0.062f * lb, ll) }, 12, false, false);
                break;
            }
        }
    }

    /// <summary>12/13: build the mesh again in another look (the player putting on their Flame suit). Same skeleton.</summary>
    public void Rebuild(HumanRig.Look look)
    {
        if (Mesh != null) { Skeleton.RemoveChild(Mesh); Mesh.QueueFree(); Mesh = null; }
        _shirtSurface = -1; GlowSurface = -1;
        if (look.Flame != null) _shirt = HumanRig.Mat(look.Shirt ?? HumanRig.FlameUnder);   // the dark underlayer under the plates
        BuildMesh(look, _shirt);
    }

    /// <summary>For the perf budget and tests.</summary>
    public int VertexCount { get; private set; }
    /// <summary>The surface of the Flame armor's lit seams, or -1.</summary>
    public int GlowSurface { get; private set; } = -1;

    /// <summary>Ramiri teal (the Ramiri bar's colour), lit: the Flame armor's seams, nodes and visor.</summary>
    // ---- 12/13 the named cast on the rigged body (Claude DRAFT): each keeps their look (HumanRig.CastLook colours,
    // bible and canon notes) and gets pieces that make their shape read apart at a distance.
    /// <summary>12/13 crowd: the sculpted head (a lighter grid) merged into the body's one mesh on the head bone, so a
    /// townsperson is one draw (and one shadow draw).</summary>
    void CrowdHead(HumanRig.Look look, BodyShape sh, List<Surf> surfs)
    {
        bool underHelm = look.Folk is "f_guard" || (look.FlameCloak == 1) || look.FlameHelm;
        var (v, n, c, idx) = SculptHead.Arrays(look, look.HairCap && !look.FlameHelm, underHelm);
        var head = new Surf { C = new List<Color>() };
        var at = RestGlobal(BHead, Off);
        for (int k = 0; k < v.Count; k++) { Vert(head, at + v[k] * sh.Head, n[k], BHead, BHead, 0f); head.C.Add(c[k]); }
        head.I.AddRange(idx);
        surfs.Add(head);
    }

    /// <summary>Which cast members keep the period coat tails (the rest wear a long coat, cloak, robe or jacket instead).</summary>
    static bool CastTails(string cast) => cast is null or "lirael" or "mirela" or "f_busker";

    /// <summary>Half-width and half-depth that clear both thighs at the hip (the skirts and long coats start out from here).</summary>
    static (float rx, float rz) HipClear(BodyShape sh) =>
        (HipHalfW * sh.Hip * sh.Stance + 0.004f + 0.08f * sh.Thigh + 0.016f, 0.094f * sh.Hip * Mathf.Lerp(1f, sh.Thigh, 0.6f) + 0.03f);

    void CastKit(HumanRig.Look look, BodyShape sh, List<Surf> surfs)
    {
        string kit = look.Cast ?? look.Folk;
        if (kit == "f_flame" && look.FlameCloak == 1)
        {   // a Flame member about the city (12/13 crowd): the cloak closes in front; only a hand's width of plate and seam shows
            var cl = T(new Color("#4A4944"));
            foreach (var sg in new[] { -1f, 1f })
                Wrap(cl, new[] { 1.5f, 1.38f, 1.2f, 1.0f, 0.8f, 0.55f, 0.3f, 0.08f }, 1.6f * sg, (Mathf.Pi - 0.13f) * sg, 6,
                    y => { float u = (1.5f - y) / 1.42f, fl = 1f + u * 0.55f; return (0.215f * fl, 0.165f * fl + 0.012f, 0.01f); },
                    y => y > 1.18f ? (BChest, BChest, 0f) : y > 0.98f ? (BSpine, BChest, 0.3f) : y > 0.9f ? (BHips, BHips, 0f) : (BHips, sg > 0 ? BTailR : BTailL, Mathf.Clamp((0.9f - y) * 1.6f, 0f, 1f)));
            return;
        }
        if (kit == null || look.Flame != null || look.FlameCloak > 0) return;
        Surf T(Color c) { var x = new Surf { Tint = c }; surfs.Add(x); return x; }
        float ch = sh.Chest, wa = sh.Waist, hp = sh.Hip, lb = sh.Limb, bt = sh.Boot, shd = sh.Shoulder;
        var (hx0, hz0) = HipClear(sh);

        // a skirt (or a coat's skirts) from the waist down: two halves on the tail bones, so a stride opens a slit
        void Skirt(Surf m, float bottom, float flare, float a0 = 0f, float a1 = Mathf.Pi, float top = 0.975f, float extra = 0f)
        {
            if (a1 >= Mathf.Pi - 0.001f) { a0 -= 0.12f; a1 += 0.24f; }   // 12/29: a closed skirt's halves overlap, front and back
            foreach (var (s, tail) in new[] { (-1f, BTailL), (1f, BTailR) })
                Wrap(m, Steps(top, bottom, 12), a0 * s, a1 * s, 15, y =>
                {
                    // 12/29: out over the hip in one curve (it stepped out flat below the belt on wide hips)
                    float k = Mathf.Clamp((y - 0.8f) / 0.175f, 0f, 1f), u = Mathf.Clamp((0.9f - y) / (0.9f - bottom), 0f, 1f), lap = s > 0f ? 0.004f : 0f;
                    k *= k;
                    float bx = y < 0.965f ? 0.178f * Mathf.Lerp(hp, wa, 0.35f) + 0.006f : 0f, bz = y < 0.965f ? 0.128f * hp + 0.004f : 0f;   // never inside the belt
                    return (Mathf.Max(bx, Mathf.Lerp(hx0, 0.172f * wa + 0.008f, k)) + flare * u + extra + lap, Mathf.Max(bz, Mathf.Lerp(hz0, 0.116f * wa + 0.008f, k)) + flare * 0.8f * u + extra + lap, 0.006f);
                }, y => TorsoBones(y, tail));
        }
        // a band round the waist (belt, sash)
        void Band(Surf m, float y0, float y1, float grow = 0f)
        {
            Loft(m, new[]
            {
                R(new(0, y0, 0.004f), 0.178f * hp + grow, 0.114f * hp + grow, 0.128f * hp + grow, BHips),
                R(new(0, y1, 0.004f), 0.17f * wa + grow, 0.112f * wa + grow, 0.12f * wa + grow, BHips, BSpine, 0.3f),
            }, 20, false, false);
        }
        // a front or back panel (tabard): centred on the back (+Z) when back, else the front; below the hips it rides both tails
        void Tabard(Surf m, bool back, float halfAngle, float bottom)
        {
            float c = back ? 0f : Mathf.Pi;
            var ys = new[] { 1.47f, 1.40f, 1.30f, 1.20f, 1.10f, 1.0f, 0.93f, 0.84f, 0.74f, bottom };
            Wrap(m, ys, c - halfAngle, c + halfAngle, 6, y => y > 1.25f ? (0.19f * ch + 0.012f, 0.134f * ch + 0.012f, 0f)
                : y > 0.95f ? (Mathf.Lerp(0.172f * wa, 0.19f * ch, (y - 0.95f) / 0.3f) + 0.014f, Mathf.Lerp(0.118f * wa, 0.134f * ch, (y - 0.95f) / 0.3f) + 0.014f, 0f)
                : (hx0 + 0.01f, hz0 + 0.012f + (0.93f - y) * 0.06f, 0f),
                y => y >= 0.92f ? TorsoBones(y, BTailL) : (BTailL, BTailR, 0.5f));
        }
        // a dome of plates over a shoulder (pauldron), stacked lames
        void Pauldron(Surf m, Surf m2, float s, int ua, float size)
        {
            float x = ShoulderHalfW * s;
            Loft(m, new[]
            {
                R(new(x - 0.03f * s, 1.545f, 0f), 0.05f * size, 0.06f * size, 0.06f * size, ua),
                R(new(x + 0.005f * s, 1.51f, 0f), 0.088f * size, 0.092f * size, 0.094f * size, ua),
                R(new(x + 0.014f * s, 1.455f, 0f), 0.1f * size, 0.1f * size, 0.102f * size, ua),
            }, 16, true, false);
            for (int i = 0; i < 2; i++)
                Loft(m2, new[]
                {
                    R(new(x + (0.016f + 0.004f * i) * s, 1.44f - i * 0.045f, 0f), 0.098f * size - i * 0.006f, 0.098f * size - i * 0.006f, 0.1f * size - i * 0.006f, ua),
                    R(new(x + (0.02f + 0.004f * i) * s, 1.405f - i * 0.045f, 0f), 0.095f * size - i * 0.008f, 0.095f * size - i * 0.008f, 0.097f * size - i * 0.008f, ua),
                }, 16, false, false);
        }
        // a plate or cloth sleeve over the forearm, top to bottom
        void Forearm(Surf m, float s, float top, float bottom, float rTop, float rBot)
        {
            int la = s < 0 ? BLowerArmL : BLowerArmR;
            float x = ShoulderHalfW * s;
            Loft(m, new[] { R(new(x, top, 0f), rTop * lb, rTop * lb, rTop * lb, la), R(new(x, bottom, 0f), rBot * lb, rBot * lb, rBot * lb, la) }, 14, false, false);
        }
        // over the shin, knee to ankle (greaves, wraps)
        void Shin(Surf m, float s, float top, float bottom, float r)
        {
            int ll = s < 0 ? BLowerLegL : BLowerLegR;
            float x = HipHalfW * s;
            Loft(m, new[] { R(new(x, top, 0f), (r + 0.004f) * bt, (r + 0.006f) * bt, (r + 0.004f) * bt, ll), R(new(x, bottom, 0.004f), r * 0.86f * bt, r * 0.86f * bt, r * 0.9f * bt, ll) }, 14, false, false);
        }
        // a mantle or shawl round the shoulders
        void Mantle(Surf m, float drop, float bulk)
        {
            Loft(m, new[]
            {
                R(new(0, 1.555f, 0.012f), 0.1f + bulk * 0.3f, 0.09f + bulk * 0.3f, 0.095f + bulk * 0.3f, BNeck, BChest, 0.5f),
                R(new(0, 1.5f, 0.01f), 0.2f * shd + bulk, 0.13f * ch + bulk, 0.13f * ch + bulk, BChest),
                R(new(0, 1.44f, 0.01f), 0.27f * shd + bulk, 0.16f * ch + bulk, 0.16f * ch + bulk, BChest),
                R(new(0, 1.44f - drop, 0.01f), 0.275f * shd + bulk, 0.165f * ch + bulk, 0.165f * ch + bulk, BChest),
            }, 22, false, false);
        }

        // 12/13 crowd: pieces on the head, in the sculpted head's own frame (scaled with the head)
        var headAt = RestGlobal(BHead, Off); float hs = sh.Head;
        Vector3 HeadAt(float x, float y, float z) => headAt + new Vector3(x, y, z) * hs;
        // rings round the skull (y up the head, x half-width, z half-depth), from the bottom ring up; closed at the top
        void HeadLoft(Surf m, (float y, float rx, float rz)[] rings, bool capTop = false)
        {
            var rs = new Ring[rings.Length];
            for (int i = 0; i < rings.Length; i++) rs[i] = R(HeadAt(0f, rings[i].y, 0.004f), rings[i].rx * hs, rings[i].rz * hs, rings[i].rz * hs, BHead);
            Loft(m, rs, 18, false, capTop);
        }
        // two long ears from high on the sides, back and down behind the head; the hollow turned out and forward
        void KinEars(Surf fur, Surf inner)
        {
            static (Vector3 at, float half)[] Smooth((Vector3 at, float half)[] p, int per)
            {
                var l = new List<(Vector3, float)>();
                for (int i = 0; i + 1 < p.Length; i++)
                    for (int k = 0; k < per; k++)
                    {
                        var a = p[Mathf.Max(i - 1, 0)]; var b = p[i]; var c = p[i + 1]; var e = p[Mathf.Min(i + 2, p.Length - 1)]; float t = k / (float)per;
                        l.Add((b.at.CubicInterpolate(c.at, a.at, e.at, t), Mathf.CubicInterpolate(b.half, c.half, a.half, e.half, t)));
                    }
                l.Add(p[^1]);
                return l.ToArray();
            }
            foreach (float s in new[] { -1f, 1f })
            {
                var path = new (Vector3 at, float half)[] { (new(0.066f, 0.142f, 0.0f), 0.014f), (new(0.09f, 0.166f, 0.035f), 0.023f), (new(0.108f, 0.158f, 0.085f), 0.031f), (new(0.12f, 0.115f, 0.128f), 0.034f), (new(0.126f, 0.05f, 0.15f), 0.03f), (new(0.126f, -0.012f, 0.152f), 0.018f), (new(0.124f, -0.045f, 0.148f), 0.004f) };
                path = Smooth(path, 3);
                var o = new Ring[path.Length]; var n = new Ring[path.Length - 1];
                for (int i = 0; i < path.Length; i++)
                {
                    var go = (path[Mathf.Min(i + 1, path.Length - 1)].at - path[Mathf.Max(i - 1, 0)].at).Normalized();
                    var side = new Vector3(0.86f, 0.1f, -0.5f);   // the way the hollow faces
                    side = (side - go * side.Dot(go)).Normalized(); var wide = go.Cross(side).Normalized();
                    Vector3 M(Vector3 v) => new(v.X * s, v.Y, v.Z);
                    var c = path[i].at; float h = path[i].half * hs;
                    o[i] = new Ring { C = headAt + M(c) * hs, A = M(wide), Bx = M(side), Ra = h, Rneg = h * 0.34f, Rpos = h * 0.2f, B0 = BHead, B1 = BHead };
                    if (i < n.Length) n[i] = new Ring { C = headAt + (M(c) + M(side) * path[i].half * 0.16f) * hs, A = M(wide), Bx = M(side), Ra = h * (i == 0 ? 0.3f : 0.62f), Rneg = h * 0.05f, Rpos = h * 0.1f, B0 = BHead, B1 = BHead };
                }
                Loft(fur, o, 12); Loft(inner, n, 10);
            }
        }
        void FlatCap(Surf m)
        {
            HeadLoft(m, new[] { (0.155f, 0.124f, 0.13f), (0.205f, 0.13f, 0.136f), (0.235f, 0.08f, 0.09f) }, true);
            Box(m, HeadAt(0f, 0.16f, -0.13f), new Vector3(0.075f, 0.006f, 0.04f) * hs, BHead, new Basis(Vector3.Right, -0.2f));   // the peak
        }
        void StrawHat(Surf m)
        {
            HeadLoft(m, new[] { (0.165f, 0.26f, 0.26f), (0.175f, 0.24f, 0.24f) });
            HeadLoft(m, new[] { (0.17f, 0.12f, 0.125f), (0.26f, 0.1f, 0.106f), (0.275f, 0.04f, 0.04f) }, true);
        }
        // a pole held in the right hand: <down> metres below the grip, <up> above; tilted back by the carry pose's arm pitch
        // (NpcCarry 4 raises the forearm ~1.1 rad), so it stands upright in the street
        var gripR = RestGlobal(BHandR, Off) + new Vector3(0f, -0.06f, 0f);
        void Pole(Surf m, float down, float up, float half, float tilt = 1.1f)
        {
            var bs = new Basis(Vector3.Right, -tilt);
            Box(m, gripR + bs * new Vector3(0f, (up - down) * 0.5f, 0f), new Vector3(half, (up + down) * 0.5f, half), BHandR, bs);
        }
        Vector3 PoleAt(float y, float tilt = 1.1f) => gripR + new Basis(Vector3.Right, -tilt) * new Vector3(0f, y, 0f);
        void Kerchief(Surf m)
        {   // 12/29: tied above the brow with a knot at the nape (it used to come down over the eyes)
            HeadLoft(m, new[] { (0.158f, 0.124f, 0.13f), (0.2f, 0.12f, 0.126f), (0.235f, 0.08f, 0.086f), (0.248f, 0.03f, 0.03f) }, true);
            Box(m, HeadAt(0f, 0.12f, 0.125f), new(0.03f, 0.045f, 0.012f), BHead, new Basis(Vector3.Right, 0.2f));
        }
        // an apron from the waist (or the chest, a bib) to <bottom>; width as a share of the front
        void Apron(Surf m, float bottom, float width, bool bib = false)
        {
            float half = 0.55f * width + 0.25f;
            var ys = new List<float>();
            if (bib) ys.AddRange(new[] { 1.38f, 1.28f, 1.15f, 1.02f });
            ys.AddRange(new[] { 0.95f, 0.86f, 0.74f, 0.62f });
            if (bottom < 0.55f) ys.Add(0.5f);
            if (bottom < 0.42f) ys.Add(0.4f);
            ys.Add(bottom);
            Wrap(m, ys.ToArray(), Mathf.Pi - half, Mathf.Pi + half, 6, y => y > 1.25f ? (0.19f * ch + 0.012f, 0.134f * ch + 0.012f, 0f)
                : y > 0.95f ? (Mathf.Lerp(0.172f * wa, 0.19f * ch, (y - 0.95f) / 0.3f) + 0.014f, Mathf.Lerp(0.118f * wa, 0.134f * ch, (y - 0.95f) / 0.3f) + 0.014f, 0f)
                : (hx0 + 0.02f + (0.93f - y) * 0.1f, hz0 + 0.022f + (0.93f - y) * 0.08f, 0f),
                y => y >= 0.92f ? TorsoBones(y, BTailL) : (BTailL, BTailR, 0.5f));
        }

        switch (kit)
        {
            case "wade":
            {   // canon: worn dark plate over leather, the Cult's grey only as a tabard; old Guard plate, crest filed off (DRAFT)
                var plate = T(new Color("#41434A")); var plate2 = T(new Color("#55585F")); var grey = T(new Color("#5E5C5A")); var strap = T(new Color("#2E2420"));
                Loft(plate, new[]
                {
                    R(new(0, 1.12f, 0.004f), 0.17f * wa * 1.06f, 0.118f * ch * 1.08f, 0.114f * ch * 1.04f, BSpine, BChest, 0.4f),
                    R(new(0, 1.30f, 0.0f), 0.19f * ch * 1.04f, 0.136f * ch * 1.07f, 0.122f * ch * 1.05f, BChest),
                    R(new(0, 1.42f, 0.004f), 0.198f * shd * 1.04f, 0.128f * ch * 1.06f, 0.12f * ch * 1.05f, BChest),
                    R(new(0, 1.475f, 0.008f), 0.16f * shd, 0.1f, 0.1f, BChest),
                }, 22, false, false);
                Box(plate2, new(0, 1.33f, -0.146f * ch), new(0.03f, 0.03f, 0.004f), BChest, new Basis(Vector3.Back, Mathf.Pi / 4f));   // the filed-off crest: a bright scar on the plate
                Loft(plate2, new[] { R(new(0, 1.47f, 0.01f), 0.1f, 0.098f, 0.096f, BChest, BNeck, 0.3f), R(new(0, 1.53f, 0.012f), 0.084f, 0.084f, 0.082f, BNeck) }, 16, false, false);   // gorget
                foreach (var (s, ua) in new[] { (-1f, BUpperArmL), (1f, BUpperArmR) }) Pauldron(plate, plate2, s, ua, 1.28f);
                Tabard(grey, false, 0.4f, 0.56f); Tabard(grey, true, 0.5f, 0.5f);
                Band(strap, 0.93f, 0.975f, 0.02f);
                Box(T(new Color("#8A7A5A")), new(0, 0.952f, -0.13f * hp - 0.024f), new(0.03f, 0.022f, 0.006f), BHips);
                foreach (var s in new[] { -1f, 1f })
                {
                    Forearm(plate, s, 1.13f, 0.98f, 0.058f, 0.054f);
                    Forearm(plate2, s, 0.985f, 0.955f, 0.062f, 0.064f);
                    Shin(plate, s, 0.47f, 0.13f, 0.074f);
                    Box(plate2, new(HipHalfW * s, 0.5f, -0.07f * lb), new(0.04f, 0.04f, 0.014f), s < 0 ? BLowerLegL : BLowerLegR);   // knee cop
                }
                // the baldric: a strap across the chest from the left shoulder to the right hip (the sword rides the back)
                Box(strap, new(0, 1.24f, -0.15f * ch), new(0.022f, 0.26f, 0.006f), BChest, new Basis(Vector3.Back, -0.62f));
                Box(strap, new(0, 1.24f, 0.142f * ch), new(0.022f, 0.26f, 0.006f), BChest, new Basis(Vector3.Back, 0.62f));
                break;
            }
            case "holm":
            {   // Oriid card 12/09: kettle helm (head pieces), the city tabard with a crest, belt over mail sleeves
                var navy = T(look.Tabard ?? new Color("#2E4A6B")); var steel = T(new Color("#6A6E74")); var mail = T(new Color("#6A6E76")); var crest = T(new Color("#D8C08A")); var belt = T(new Color("#3A2A20"));
                Tabard(navy, false, 0.62f, 0.6f); Tabard(navy, true, 0.7f, 0.58f);
                Box(crest, new(0, 1.3f, -0.15f * ch - 0.008f), new(0.04f, 0.04f, 0.004f), BChest, new Basis(Vector3.Back, Mathf.Pi / 4f));
                Box(crest, new(0, 1.3f, -0.15f * ch - 0.011f), new(0.012f, 0.055f, 0.003f), BChest);
                Skirt(mail, 0.7f, 0.02f, 0f, Mathf.Pi, 0.94f);   // the mail's hem below the tabard
                foreach (var (s, ua) in new[] { (-1f, BUpperArmL), (1f, BUpperArmR) }) Pauldron(steel, steel, s, ua, 1.0f);
                Band(belt, 0.93f, 0.975f, 0.024f);
                Box(T(new Color("#B08A4A")), new(0, 0.952f, -0.13f * hp - 0.028f), new(0.026f, 0.02f, 0.006f), BHips);
                foreach (var s in new[] { -1f, 1f }) Forearm(T(new Color("#4A3A2C")), s, 1.06f, 0.96f, 0.054f, 0.058f);   // leather bracers over the mail
                break;
            }
            case "aldric":
            {   // canon style D: the sun cuirass and the red cape
                var metal = T((look.Cuirass ?? new Color("#B8B4AA")).Darkened(0.32f)); var metal2 = T((look.Cuirass ?? new Color("#B8B4AA")).Darkened(0.45f));
                var sun = T(new Color("#E8C060")); var red = T(look.Cape ?? new Color("#8A2424"));   // vertex colour has no metal sheen: a shade darker reads as steel
                Loft(metal, new[]
                {
                    R(new(0, 1.1f, 0.004f), 0.17f * wa * 1.06f, 0.12f * ch * 1.08f, 0.114f * ch * 1.04f, BSpine, BChest, 0.4f),
                    R(new(0, 1.30f, 0.0f), 0.19f * ch * 1.04f, 0.14f * ch * 1.07f, 0.122f * ch * 1.05f, BChest),
                    R(new(0, 1.42f, 0.004f), 0.198f * shd * 1.04f, 0.128f * ch * 1.06f, 0.12f * ch * 1.05f, BChest),
                    R(new(0, 1.475f, 0.008f), 0.16f * shd, 0.1f, 0.1f, BChest),
                }, 22, false, false);
                Box(sun, new(0, 1.32f, -0.15f * ch - 0.006f), new(0.038f, 0.038f, 0.005f), BChest);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.Tau / 8f;
                    Box(sun, new(Mathf.Sin(a) * 0.062f, 1.32f + Mathf.Cos(a) * 0.062f, -0.15f * ch - 0.004f), new(0.008f, 0.02f, 0.004f), BChest, new Basis(Vector3.Back, -a));
                }
                foreach (var (s, ua) in new[] { (-1f, BUpperArmL), (1f, BUpperArmR) }) Pauldron(metal, metal2, s, ua, 1.12f);
                // the cape: from the shoulders round the back to the calves
                foreach (var (s, tail) in new[] { (-1f, BTailL), (1f, BTailR) })
                    Wrap(red, new[] { 1.5f, 1.4f, 1.25f, 1.1f, 0.95f, 0.8f, 0.6f, 0.4f, 0.28f }, 0f, 1.45f * s, 7,
                        y => y > 1.3f ? (0.27f * shd, 0.17f * ch, 0.01f) : (0.27f * shd + (1.3f - y) * 0.08f, 0.17f * ch + (1.3f - y) * 0.06f, 0.012f),
                        y => y >= 1.25f ? (BChest, BChest, 0f) : y > 0.95f ? (BSpine, BChest, 0.4f) : (BHips, tail, Mathf.Clamp((0.95f - y) * 1.4f, 0f, 1f)));
                Loft(red, new[] { R(new(0, 1.47f, 0.02f), 0.2f * shd, 0.11f * ch, 0.15f * ch, BChest), R(new(0, 1.53f, 0.02f), 0.13f, 0.09f, 0.12f, BChest, BNeck, 0.4f) }, 18, false, false);   // folded collar
                break;
            }
            case "katrina":
            {   // DRAFT: the Guard clerk's long coat with ink-stained cuffs, a skirt, the ledger key on a cord
                var coat = T(look.Coat ?? new Color("#3A4658")); var ink = T(new Color("#1A1C28")); var brass = T(new Color("#B08A4A"));
                Skirt(T(look.Skirt ?? new Color("#3A3034")), 0.16f, 0.07f);
                Skirt(coat, 0.34f, 0.08f, 0.04f, Mathf.Pi - 0.5f, 0.92f, 0.014f);   // the coat's skirts over it, open at the front
                foreach (var s in new[] { -1f, 1f }) { Forearm(coat, s, 1.02f, 0.95f, 0.056f, 0.06f); Forearm(ink, s, 0.968f, 0.948f, 0.061f, 0.062f); }
                Loft(coat, new[] { R(new(0, 1.44f, 0.012f), 0.118f, 0.1f, 0.112f, BChest), R(new(0, 1.6f, 0.03f), 0.098f, 0.07f, 0.1f, BNeck) }, 14, false, false);   // a high collar
                Box(brass, new(0.035f, 1.3f, -0.128f * ch - 0.012f), new(0.009f, 0.016f, 0.003f), BChest);
                Box(T(new Color("#3A2A20")), new(0.02f, 1.4f, -0.12f * ch - 0.006f), new(0.002f, 0.09f, 0.002f), BChest, new Basis(Vector3.Back, 0.35f));
                break;
            }
            case "saiya":
            {   // canon v1.1: full-length charcoal hooded travel cloak, indigo lining, gold crescent pin at the collarbone,
                // a merchant's pack frame that hides the shoulder shape
                var cloak = T(look.Coat ?? new Color("#2A2C36")); var lining = T(new Color("#33356A")); var gold = T(new Color("#E0B850"));
                var wood = T(new Color("#6A4E34")); var bundle = T(new Color("#7A6A50")); var roll = T(new Color("#5A4A3A"));
                Skirt(T(look.Skirt ?? new Color("#3A3D4A")), 0.12f, 0.06f);
                var ys = new[] { 1.545f, 1.5f, 1.45f, 1.36f, 1.22f, 1.06f, 0.92f, 0.74f, 0.52f, 0.3f, 0.12f };
                (float, float, float) Rad(float y) => y > 1.45f ? (Mathf.Lerp(0.27f * shd, 0.11f, (y - 1.45f) / 0.095f), Mathf.Lerp(0.17f * ch, 0.1f, (y - 1.45f) / 0.095f), 0.01f)
                    : y > 0.92f ? (0.28f * shd, 0.17f * ch, 0.01f) : (0.28f * shd + (0.92f - y) * 0.06f, 0.17f * ch + (0.92f - y) * 0.06f, 0.012f);
                (int, int, float) Bones(float y, int tail) => y >= 1.25f ? (BChest, BChest, 0f) : y > 0.92f ? (BSpine, BChest, 0.4f) : (BHips, tail, Mathf.Clamp((0.92f - y) * 1.3f, 0f, 1f));
                foreach (var (s, tail) in new[] { (-1f, BTailL), (1f, BTailR) })
                {
                    Wrap(cloak, ys, 0f, (Mathf.Pi - 0.26f) * s, 13, Rad, y => Bones(y, tail));
                    Wrap(lining, ys, (Mathf.Pi - 0.5f) * s, (Mathf.Pi - 0.27f) * s, 3, y => { var (rx, rz, zc) = Rad(y); return (rx - 0.006f, rz - 0.006f, zc); }, y => Bones(y, tail));   // the lining shows at the open edge
                }
                Loft(cloak, new[]
                {   // the hood up, deep, set back so the face shows in its shadow
                    R(new(0, 1.56f, 0.04f), 0.13f, 0.1f, 0.13f, BNeck, BHead, 0.5f),
                    R(new(0, 1.70f, 0.03f), 0.142f, 0.125f, 0.15f, BHead),
                    R(new(0, 1.84f, 0.035f), 0.124f, 0.11f, 0.135f, BHead),
                    R(new(0, 1.915f, 0.05f), 0.062f, 0.05f, 0.075f, BHead),
                }, 18, false, true);
                Box(gold, new(-0.075f, 1.44f, -0.16f * ch - 0.006f), new(0.016f, 0.016f, 0.004f), BChest, new Basis(Vector3.Back, 0.6f));
                // the pack frame on her back: two rails, cross bars, a bundle and a bedroll on top
                float z = 0.17f * ch + 0.045f;
                foreach (var sx in new[] { -1f, 1f }) Box(wood, new(0.13f * sx, 1.34f, z), new(0.012f, 0.4f, 0.012f), BChest);
                foreach (var y in new[] { 1.05f, 1.42f, 1.68f }) Box(wood, new(0, y, z), new(0.142f, 0.011f, 0.011f), BChest);
                Box(bundle, new(0, 1.26f, z + 0.06f), new(0.115f, 0.15f, 0.06f), BChest);
                Loft(roll, new[] { R(new(-0.17f, 1.74f, z + 0.02f), 0.05f, 0.05f, 0.05f, BChest, -1, 0f, true), R(new(0.17f, 1.74f, z + 0.02f), 0.05f, 0.05f, 0.05f, BChest, -1, 0f, true) }, 12, true, true);
                break;
            }
            case "kaelin":
            {   // bible DRAFT: small, grey-green robes, bare feet, a string of Whisper Shards at the wrist (head pieces)
                var robe = T(look.Skirt ?? new Color("#5E6C5C")); var top = T(look.Shirt ?? new Color("#6E7C6C")); var sash = T(new Color("#8A7A5A")); var satchel = T(new Color("#6B5236"));
                Skirt(robe, 0.22f, 0.07f);
                foreach (var s in new[] { -1f, 1f }) Forearm(top, s, 1.12f, 0.97f, 0.052f, 0.082f);   // wide sleeves
                Band(sash, 0.93f, 1.0f, 0.014f);
                Box(sash, new(0.1f, 0.84f, -0.11f * hp), new(0.026f, 0.09f, 0.006f), BHips, new Basis(Vector3.Back, 0.12f));
                Box(satchel, new(0.2f * hp, 0.86f, 0.0f), new(0.025f, 0.06f, 0.07f), BHips);
                Box(satchel, new(0, 1.22f, -0.14f * ch), new(0.012f, 0.3f, 0.004f), BChest, new Basis(Vector3.Back, 0.66f));
                Box(satchel, new(0, 1.22f, 0.13f * ch), new(0.012f, 0.3f, 0.004f), BChest, new Basis(Vector3.Back, -0.66f));
                break;
            }
            case "rhen":
            {   // bible DRAFT: a lean rider in layered hides, a braid with storm-glass beads (head pieces), wind-burned
                var hide = T(look.Coat ?? new Color("#5A4230")); var fur = T(new Color("#8A765A")); var sash = T(new Color("#A5533A")); var wrap = T(new Color("#7A6A50"));
                Skirt(hide, 0.66f, 0.05f, 0.05f, Mathf.Pi - 0.32f, 0.96f, 0.01f);   // the hide coat's skirts, split at the front
                for (int i = 0; i < 14; i++)
                {   // the ragged hem: tabs cut into the hide
                    float a = Mathf.Lerp(-2.7f, 2.7f, i / 13f);
                    Box(hide, new(Mathf.Sin(a) * (hx0 + 0.05f), 0.63f, Mathf.Cos(a) * (hz0 + 0.04f) + 0.006f), new(0.018f, 0.03f, 0.004f), a < 0 ? BTailL : BTailR, new Basis(Vector3.Up, a));
                }
                Mantle(fur, 0.11f, 0.02f);
                for (int i = 0; i < 18; i++)
                {   // fur tufts round the mantle's edge
                    float a = i * Mathf.Tau / 18f;
                    Box(fur, new(Mathf.Sin(a) * 0.29f * shd, 1.33f, Mathf.Cos(a) * 0.18f * ch + 0.01f), new(0.03f, 0.03f, 0.012f), BChest, new Basis(Vector3.Up, a) * new Basis(Vector3.Right, 0.4f));
                }
                Band(sash, 0.94f, 1.0f, 0.02f);
                Box(sash, new(-0.12f, 0.84f, -0.12f * hp), new(0.024f, 0.1f, 0.006f), BHips, new Basis(Vector3.Back, -0.15f));
                foreach (var s in new[] { -1f, 1f }) { Forearm(wrap, s, 1.1f, 0.965f, 0.054f, 0.052f); Shin(wrap, s, 0.45f, 0.2f, 0.07f); }
                break;
            }
            case "lirael":
            {   // bible DRAFT: tall, moss-dyed leathers, living vines grown into the seams, a pruning knife on a cord
                var moss = T(new Color("#4F6B3A")); var vine = T(new Color("#3E6A2E")); var leaf = T(new Color("#5E8A3E")); var cord = T(new Color("#5A4A32")); var blade = T(new Color("#A8ACB0"));
                // the hood down at the nape and a short capelet over the shoulders, its hem cut like leaves
                Loft(moss, new[] { R(new(0, 1.45f, 0.02f), 0.16f, 0.105f, 0.13f, BChest), R(new(0, 1.55f, 0.05f), 0.125f, 0.06f, 0.13f, BChest, BNeck, 0.5f), R(new(0, 1.64f, 0.08f), 0.09f, 0.03f, 0.1f, BNeck) }, 16, false, true);
                Mantle(moss, 0.12f, 0.008f);
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.Tau / 16f;
                    Box(moss, new(Mathf.Sin(a) * 0.278f * shd, 1.3f, Mathf.Cos(a) * 0.168f * ch + 0.01f), new(0.022f, 0.032f, 0.004f), BChest, new Basis(Vector3.Up, a) * new Basis(Vector3.Back, 0.785f));
                }
                // vines up the left sleeve and down the right side seam, small leaves along them
                for (int i = 0; i < 10; i++)
                {
                    float u = i / 9f, y = Mathf.Lerp(1.44f, 1.0f, u), a = u * 7f;
                    int bone = y > 1.2f ? BUpperArmL : BLowerArmL;
                    var p = new Vector3(-ShoulderHalfW + Mathf.Sin(a) * 0.058f * lb, y, Mathf.Cos(a) * 0.058f * lb);
                    Box(vine, p, new(0.006f, 0.026f, 0.006f), bone, new Basis(Vector3.Up, a) * new Basis(Vector3.Back, 0.6f));
                    if (i % 2 == 0) Box(leaf, p + new Vector3(0f, 0.012f, 0f), new(0.012f, 0.004f, 0.008f), bone, new Basis(Vector3.Up, a));
                }
                for (int i = 0; i < 9; i++)
                {
                    float y = Mathf.Lerp(1.28f, 0.66f, i / 8f);
                    int bone = y > 1.1f ? BChest : y > 0.93f ? BSpine : BTailR;
                    Box(vine, new(0.172f * wa + 0.012f + Mathf.Sin(i * 1.7f) * 0.006f, y, 0.01f), new(0.005f, 0.04f, 0.005f), bone);
                    if (i % 2 == 1) Box(leaf, new(0.172f * wa + 0.022f, y, 0.0f), new(0.006f, 0.012f, 0.01f), bone);
                }
                Box(cord, new(-0.13f * hp, 0.9f, -0.1f * hp), new(0.002f, 0.06f, 0.002f), BHips);
                Box(blade, new(-0.13f * hp, 0.83f, -0.1f * hp - 0.004f), new(0.006f, 0.03f, 0.014f), BHips, new Basis(Vector3.Back, 0.3f));
                foreach (var s in new[] { -1f, 1f }) Forearm(T(new Color("#3A4A2A")), s, 1.08f, 0.97f, 0.053f, 0.055f);
                break;
            }
            case "irena":
            {   // old Rabbit Folk elder: long skirt, a shawl over the shoulders, hood with the ears (head pieces), a stick
                var shawl = T(new Color("#7A6A54")); var wood = T(new Color("#5A4632"));
                Skirt(T(look.Skirt ?? new Color("#6A5A48")), 0.1f, 0.06f);
                Mantle(shawl, 0.16f, 0.012f);
                Box(shawl, new(0.0f, 1.25f, -0.17f * ch), new(0.04f, 0.05f, 0.008f), BChest, new Basis(Vector3.Back, Mathf.Pi / 4f));   // the knot
                Box(wood, new(ShoulderHalfW + 0.004f, 0.48f, -0.02f), new(0.012f, 0.46f, 0.012f), BHandR);   // the walking stick, held at the top
                Box(wood, new(ShoulderHalfW + 0.004f, 0.94f, -0.02f), new(0.02f, 0.02f, 0.03f), BHandR);
                break;
            }
            case "mirela":
                break;   // the period clothes and her cap (head piece) already read
            // ---- 12/13 crowd (tier 1, DRAFT): a class's outfit, hat and the thing in their hands (all in the one mesh)
            case "f_noble":
            {
                var coat = T(look.Coat ?? new Color("#5A1E2E")); var trim = T(new Color("#C8A050")); var black = T(new Color("#1E1C20")); var wood = T(new Color("#3A2A1E"));
                if (look.Skirt is Color sk)
                {   // a full gown to the floor, a short fitted jacket, a hat with a brim and a ribbon
                    Skirt(T(sk), 0.06f, 0.13f);
                    Band(trim, 0.955f, 0.975f, 0.016f);
                    HeadLoft(T(sk.Darkened(0.2f)), new[] { (0.165f, 0.2f, 0.19f), (0.172f, 0.2f, 0.19f) });   // the brim
                    HeadLoft(T(sk.Darkened(0.2f)), new[] { (0.17f, 0.118f, 0.122f), (0.26f, 0.1f, 0.1f), (0.275f, 0.05f, 0.05f) }, true);
                    HeadLoft(trim, new[] { (0.175f, 0.12f, 0.124f), (0.195f, 0.118f, 0.122f) });
                }
                else
                {   // a frock coat to the knee with a gilt edge, a top hat
                    Skirt(coat, 0.5f, 0.05f, 0.06f, Mathf.Pi - 0.42f, 0.94f, 0.012f);
                    foreach (var s in new[] { -1f, 1f }) { Forearm(coat, s, 1.02f, 0.95f, 0.056f, 0.06f); Forearm(trim, s, 0.962f, 0.952f, 0.061f, 0.062f); }
                    HeadLoft(black, new[] { (0.165f, 0.17f, 0.17f), (0.172f, 0.17f, 0.17f) });   // brim
                    HeadLoft(black, new[] { (0.17f, 0.112f, 0.118f), (0.34f, 0.108f, 0.112f), (0.35f, 0.1f, 0.104f) }, true);
                    HeadLoft(trim, new[] { (0.18f, 0.116f, 0.12f), (0.2f, 0.115f, 0.119f) });
                }
                Pole(wood, 0.86f, 0.04f, 0.01f);   // cane
                Box(trim, PoleAt(0.05f), new(0.016f, 0.016f, 0.016f), BHandR);
                break;
            }
            case "f_scholar":
            {   // Inkward: a gown to the calf with ink-dark cuffs, a soft cap, a book under the arm
                var gown = T(look.Coat ?? new Color("#2C3448")); var ink = T(new Color("#14161E")); var book = T(new Color("#6A2A2A")); var page = T(new Color("#E8DCC0"));
                if (look.Skirt is Color sk) Skirt(T(sk), 0.1f, 0.06f);
                Skirt(gown, 0.24f, 0.08f, 0.05f, Mathf.Pi - 0.36f, 0.94f, 0.014f);
                Mantle(gown, 0.05f, 0.004f);
                foreach (var s in new[] { -1f, 1f }) { Forearm(gown, s, 1.1f, 0.97f, 0.06f, 0.075f); Forearm(ink, s, 0.975f, 0.962f, 0.076f, 0.077f); }
                HeadLoft(ink, new[] { (0.16f, 0.12f, 0.124f), (0.22f, 0.118f, 0.122f), (0.25f, 0.06f, 0.06f) }, true);   // soft cap
                Box(book, new(-ShoulderHalfW - 0.03f, 0.95f, -0.04f), new(0.022f, 0.08f, 0.06f), BHandL);
                Box(page, new(-ShoulderHalfW - 0.03f, 0.95f, -0.04f), new(0.017f, 0.075f, 0.062f), BHandL);
                break;
            }
            case "f_clerk":
            {   // the civic heart: a frock coat to the knee, a ledger
                var coat = T(look.Coat ?? new Color("#2E3A50")); var book = T(new Color("#3A2A1E"));
                if (look.Skirt is Color sk) Skirt(T(sk), 0.1f, 0.06f);
                Skirt(coat, 0.48f, 0.04f, 0.06f, Mathf.Pi - 0.4f, 0.94f, 0.012f);
                foreach (var s in new[] { -1f, 1f }) Forearm(coat, s, 1.02f, 0.95f, 0.056f, 0.06f);
                Box(book, new(-ShoulderHalfW - 0.03f, 0.95f, -0.04f), new(0.02f, 0.09f, 0.07f), BHandL);
                break;
            }
            case "f_runner":
            {   // a short jacket, a satchel on a strap, a flat cap
                var bag = T(new Color("#6B5236")); var cap = T(look.Pants?.Darkened(0.1f) ?? new Color("#3A3A3A"));
                foreach (var s in new[] { -1f, 1f }) Shin(T(new Color("#8A7A5A")), s, 0.4f, 0.2f, 0.066f);
                Box(bag, new(0.2f * hp, 0.88f, 0.02f), new(0.03f, 0.07f, 0.09f), BHips);
                Box(bag, new(0, 1.22f, -0.142f * ch), new(0.012f, 0.3f, 0.004f), BChest, new Basis(Vector3.Back, 0.66f));
                Box(bag, new(0, 1.22f, 0.132f * ch), new(0.012f, 0.3f, 0.004f), BChest, new Basis(Vector3.Back, -0.66f));
                FlatCap(cap);
                break;
            }
            case "f_lamplighter":
            {   // a long coat, a cap and the trimming pole with its hook
                var coat = T(look.Coat ?? new Color("#2A3448")); var pole = T(new Color("#4A3A2A")); var brass = T(new Color("#B08A4A"));
                if (look.Skirt is Color sk) Skirt(T(sk), 0.1f, 0.06f);
                Skirt(coat, 0.3f, 0.07f, 0.05f, Mathf.Pi - 0.4f, 0.94f, 0.014f);
                foreach (var s in new[] { -1f, 1f }) Forearm(coat, s, 1.02f, 0.95f, 0.056f, 0.06f);
                FlatCap(T(new Color("#24242A")));
                Pole(pole, 0.6f, 1.5f, 0.01f);
                Box(brass, PoleAt(1.5f) + new Vector3(0.025f, 0f, 0f), new(0.03f, 0.008f, 0.008f), BHandR);
                break;
            }
            case "f_sweeper":
            {   // a long apron, a kerchief, the broom
                var apron = T(new Color("#8A8270")); var stick = T(new Color("#5A4632")); var straw = T(new Color("#C8A860"));
                if (look.Skirt is Color sk) Skirt(T(sk), 0.1f, 0.05f);
                Apron(apron, 0.36f, 0.5f);
                Pole(stick, 0.8f, 0.3f, 0.01f);
                Box(straw, PoleAt(-0.84f), new(0.06f, 0.08f, 0.03f), BHandR, new Basis(Vector3.Right, -1.1f));
                Kerchief(T(new Color("#7A3A2A")));
                break;
            }
            case "f_porter" or "f_porter_off":
            {   // Veinworks and the docks: braces, a leather shoulder pad, a knit cap, a sack on the shoulder
                var braces = T(new Color("#3A2A20")); var pad = T(new Color("#5A4030")); var sack = T(new Color("#7E6A48")); var cap = T(new Color("#4A3E36"));
                foreach (var sx in new[] { -1f, 1f })
                {
                    for (int k = 0; k < 8; k++)   // 12/29: short lengths, so they follow a chest or a belly
                        Box(braces, new(sx * 0.07f, 0.98f + 0.0625f * k, -0.128f * ch), new(0.012f, 0.0325f, 0.004f), BChest);
                    Box(braces, new(sx * 0.07f, 1.2f, 0.12f * ch), new(0.012f, 0.25f, 0.004f), BChest);
                }
                Box(pad, new(0.17f * shd, 1.47f, 0f), new(0.07f, 0.014f, 0.08f), BChest, new Basis(Vector3.Back, -0.3f));
                HeadLoft(cap, new[] { (0.152f, 0.124f, 0.13f), (0.205f, 0.12f, 0.125f), (0.245f, 0.06f, 0.07f) }, true);
                if (look.Folk == "f_porter") Loft(sack, new[] { R(new(0.19f * shd, 1.55f, -0.24f), 0.08f, 0.07f, 0.07f, BChest, -1, 0f, true), R(new(0.19f * shd, 1.62f, -0.02f), 0.14f, 0.12f, 0.12f, BChest, -1, 0f, true), R(new(0.19f * shd, 1.6f, 0.22f), 0.11f, 0.1f, 0.1f, BChest, -1, 0f, true) }, 12, true, true);
                foreach (var s in new[] { -1f, 1f }) Shin(T(new Color("#6A5A44")), s, 0.42f, 0.2f, 0.068f);
                break;
            }
            case "f_smith":
            {   // a leather bib apron, heavy gloves, the hammer
                var leather = T(new Color("#4A3226")); var iron = T(new Color("#4A4C52")); var haft = T(new Color("#5A4632"));
                Apron(leather, 0.46f, 1.0f, true);
                foreach (var s in new[] { -1f, 1f }) Forearm(leather, s, 1.04f, 0.93f, 0.06f, 0.07f);
                Box(haft, new(ShoulderHalfW + 0.004f, 0.72f, -0.02f), new(0.012f, 0.16f, 0.012f), BHandR);
                Box(iron, new(ShoulderHalfW + 0.004f, 0.57f, -0.02f), new(0.03f, 0.035f, 0.06f), BHandR);
                break;
            }
            case "f_servant":
            {   // the great houses: a dark dress or waistcoat under a white bib apron, a cap for the maids
                var white = T(new Color("#F0ECE2"));
                if (look.Skirt is Color sk) Skirt(T(sk.Darkened(0.3f)), 0.08f, 0.07f);
                Apron(white, 0.3f, 0.55f, look.Skirt != null);
                if (look.Skirt != null) HeadLoft(white, new[] { (0.17f, 0.118f, 0.122f), (0.22f, 0.11f, 0.115f), (0.24f, 0.06f, 0.06f) }, true);
                break;
            }
            case "f_gardener":
            {   // a canvas apron, a wide straw hat
                var canvas = T(new Color("#A89A78")); var straw = T(new Color("#C8B070"));
                if (look.Skirt is Color sk) Skirt(T(sk), 0.12f, 0.06f);
                Apron(canvas, 0.5f, 0.5f);
                StrawHat(straw);
                break;
            }
            case "f_trader":
            {   // a market apron, a headscarf or a cap, a basket on the arm
                var apron = T(new Color("#D8CCB0")); var basket = T(new Color("#9A7A4A"));
                if (look.Skirt is Color sk) Skirt(T(sk), 0.1f, 0.07f);
                Apron(apron, 0.46f, 0.5f);
                if (look.Skirt != null) Kerchief(T(new Color("#8A4A3A").Lerp(look.Pants ?? Colors.Gray, 0.3f))); else FlatCap(T(new Color("#3A3430")));
                Loft(basket, new[] { R(new(-ShoulderHalfW - 0.05f, 0.98f, -0.05f), 0.08f, 0.06f, 0.06f, BLowerArmL), R(new(-ShoulderHalfW - 0.05f, 1.06f, -0.05f), 0.1f, 0.075f, 0.075f, BLowerArmL) }, 12, true, false);
                break;
            }
            case "f_kin":
            {   // the Warrenkin at home (12/30, Claude DRAFT): people, changed a little. Long ears laid back through the hair,
                // a felt coat to the knee with a broad collar and the hood down, wrapped shins, long feet (their BodyShape)
                var felt = T(look.Coat ?? new Color("#7A6E5C")); var edge = T((look.Coat ?? new Color("#7A6E5C")).Darkened(0.3f)); var wrapC = T(new Color("#B0A284")); var cord = T(new Color("#4A3A2A")); var bone = T(new Color("#D8CDB4"));
                if (look.Skirt is Color sk) { Skirt(T(sk), 0.3f, 0.07f); Skirt(felt, 0.62f, 0.09f, 0.08f, Mathf.Pi - 0.3f, 0.95f, 0.014f); }
                else Skirt(felt, 0.5f, 0.055f, 0.06f, Mathf.Pi - 0.4f, 0.95f, 0.012f);
                Mantle(felt, 0.12f, 0.028f); Mantle(edge, 0.135f, 0.023f);
                Box(cord, new(-0.13f * hp, 0.9f, -0.1f * hp - 0.01f), new(0.035f, 0.045f, 0.022f), BHips);
                Box(bone, new(0f, 1.46f, -0.16f * ch - 0.03f), new(0.022f, 0.006f, 0.006f), BChest);   // the toggle
                Loft(felt, new[] { R(new(0, 1.42f, 0.13f * ch), 0.07f, 0.02f, 0.03f, BChest), R(new(0, 1.49f, 0.11f), 0.12f, 0.03f, 0.055f, BChest), R(new(0, 1.55f, 0.075f), 0.115f, 0.03f, 0.04f, BChest, BNeck, 0.4f) }, 14);
                foreach (var s in new[] { -1f, 1f }) { Shin(wrapC, s, 0.46f, 0.15f, 0.07f); for (int i = 0; i < 3; i++) Shin(cord, s, 0.4f - i * 0.1f, 0.388f - i * 0.1f, 0.0735f - i * 0.003f); Forearm(edge, s, 1.02f, 0.95f, 0.054f, 0.057f); }
                var fur = (look.Hair ?? new Color("#4A3020")).Lerp(look.Skin ?? new Color("#DBB08E"), 0.3f); var inner = (look.Skin ?? new Color("#DBB08E")).Lerp(new Color("#B0605A"), 0.18f);
                KinEars(T(fur), T(inner));
                break;
            }
            case "f_kinhood":
            {   // one of them in the city: the poor's hooded cloak, and a cloth over the face to the eyes. No ears to be seen
                HeadLoft(T((look.Shirt ?? new Color("#6A5E48")).Darkened(0.32f)), new[] { (-0.03f, 0.07f, 0.082f), (0.02f, 0.084f, 0.103f), (0.07f, 0.092f, 0.117f), (0.088f, 0.088f, 0.112f) });
                goto case "f_beggar";
            }
            case "f_beggar":
            {   // Dustveil and the Warrenrow: a ragged hooded cloak, patched, a torn hem
                var rag = T((look.Shirt ?? new Color("#6A5E48")).Darkened(0.15f)); var patch = T(new Color("#8A7A5A")); var patch2 = T(new Color("#5A4A3A"));
                if (look.Skirt is Color sk) Skirt(T(sk.Darkened(0.2f)), 0.1f, 0.05f);
                foreach (var (s, tail) in new[] { (-1f, BTailL), (1f, BTailR) })
                    Wrap(rag, new[] { 1.545f, 1.5f, 1.45f, 1.3f, 1.1f, 0.92f, 0.7f, 0.5f }, 0f, (Mathf.Pi - 0.5f) * s, 9,
                        y => y > 1.45f ? (Mathf.Lerp(0.26f * shd, 0.11f, (y - 1.45f) / 0.095f), Mathf.Lerp(0.16f * ch, 0.1f, (y - 1.45f) / 0.095f), 0.01f) : (0.265f * shd + (1.45f - y) * 0.04f, 0.165f * ch + (1.45f - y) * 0.03f, 0.012f),
                        y => y >= 1.25f ? (BChest, BChest, 0f) : y > 0.92f ? (BSpine, BChest, 0.4f) : (BHips, tail, Mathf.Clamp((0.92f - y) * 1.3f, 0f, 1f)));
                for (int i = 0; i < 12; i++)
                {
                    float a = Mathf.Lerp(-2.5f, 2.5f, i / 11f);
                    Box(rag, new(Mathf.Sin(a) * 0.29f * shd, 0.47f, Mathf.Cos(a) * 0.19f * ch + 0.012f), new(0.022f, 0.035f + 0.015f * (i % 3), 0.004f), a < 0 ? BTailL : BTailR, new Basis(Vector3.Up, a));
                }
                Box(patch, new(-0.12f, 1.15f, 0.2f * ch), new(0.04f, 0.035f, 0.004f), BSpine);
                Box(patch2, new(0.16f, 0.8f, -0.16f), new(0.035f, 0.04f, 0.004f), BTailR, new Basis(Vector3.Up, 2.3f));
                Loft(rag, new[] { R(new(0, 1.56f, 0.04f), 0.13f, 0.1f, 0.13f, BNeck, BHead, 0.5f), R(new(0, 1.70f, 0.03f), 0.14f, 0.12f, 0.148f, BHead), R(new(0, 1.84f, 0.035f), 0.122f, 0.105f, 0.134f, BHead), R(new(0, 1.91f, 0.05f), 0.06f, 0.05f, 0.075f, BHead) }, 14, false, true);
                break;
            }
            case "f_busker":
            {   // a bright short cape over one shoulder, a feathered hat, a lute on the back
                var cape = T((look.Coat ?? new Color("#8A3A2A")).Lightened(0.1f)); var wood = T(new Color("#8A5A30")); var feather = T(new Color("#D8D0B0"));
                if (look.Skirt is Color sk) Skirt(T(sk), 0.12f, 0.08f);
                Wrap(cape, new[] { 1.5f, 1.4f, 1.25f, 1.1f, 1.0f }, 0.2f, -2.0f, 7, y => (0.26f * shd + (1.5f - y) * 0.05f, 0.16f * ch + (1.5f - y) * 0.04f, 0.01f), y => y >= 1.25f ? (BChest, BChest, 0f) : (BSpine, BChest, 0.4f));
                HeadLoft(cape, new[] { (0.165f, 0.16f, 0.16f), (0.172f, 0.16f, 0.16f) });
                HeadLoft(cape, new[] { (0.17f, 0.115f, 0.12f), (0.25f, 0.1f, 0.106f), (0.27f, 0.04f, 0.04f) }, true);
                Box(feather, HeadAt(0.07f, 0.28f, 0.06f), new(0.006f, 0.08f, 0.012f), BHead, new Basis(Vector3.Back, -0.5f));
                Loft(wood, new[] { R(new(0.05f, 1.0f, 0.2f * ch + 0.05f), 0.09f, 0.04f, 0.04f, BChest), R(new(0.05f, 1.14f, 0.2f * ch + 0.05f), 0.11f, 0.045f, 0.045f, BChest), R(new(0.05f, 1.26f, 0.2f * ch + 0.05f), 0.06f, 0.035f, 0.035f, BChest) }, 12, true, true);
                Box(wood, new(0.05f, 1.48f, 0.2f * ch + 0.05f), new(0.014f, 0.2f, 0.01f), BChest);
                break;
            }
            case "f_fence":
            {   // a long dark coat with the collar up, a low hat brim over the eyes
                var coat = T(look.Coat ?? new Color("#2A2A2E")); var hat = T(new Color("#1E1C1C"));
                if (look.Skirt is Color sk) Skirt(T(sk), 0.1f, 0.06f);
                Skirt(coat, 0.28f, 0.07f, 0.05f, Mathf.Pi - 0.3f, 0.94f, 0.014f);
                foreach (var s in new[] { -1f, 1f }) Forearm(coat, s, 1.04f, 0.95f, 0.058f, 0.062f);
                Loft(coat, new[] { R(new(0, 1.44f, 0.01f), 0.122f, 0.1f, 0.114f, BChest), R(new(0, 1.62f, 0.035f), 0.11f, 0.075f, 0.106f, BNeck) }, 14, false, false);   // collar up
                HeadLoft(hat, new[] { (0.16f, 0.2f, 0.2f), (0.168f, 0.2f, 0.2f) });
                HeadLoft(hat, new[] { (0.165f, 0.116f, 0.122f), (0.25f, 0.1f, 0.108f), (0.26f, 0.05f, 0.05f) }, true);
                break;
            }
            case "f_guard":
            {   // the city Guard: kettle helm, tabard with the crest over mail, the spear
                var navy = T(new Color("#2E4A6B")); var steel = T(new Color("#6A6E74")); var mail = T(new Color("#5A5E66")); var crest = T(new Color("#D8C08A")); var belt = T(new Color("#3A2A20")); var haft = T(new Color("#5A4632"));
                Tabard(navy, false, 0.6f, 0.6f); Tabard(navy, true, 0.68f, 0.58f);
                Box(crest, new(0, 1.3f, -0.15f * ch - 0.008f), new(0.035f, 0.035f, 0.004f), BChest, new Basis(Vector3.Back, Mathf.Pi / 4f));
                Skirt(mail, 0.72f, 0.02f, 0f, Mathf.Pi, 0.94f);
                Band(belt, 0.93f, 0.975f, 0.024f);
                foreach (var (s, ua) in new[] { (-1f, BUpperArmL), (1f, BUpperArmR) }) Pauldron(steel, steel, s, ua, 0.9f);
                HeadLoft(steel, new[] { (0.135f, 0.19f, 0.19f), (0.15f, 0.185f, 0.185f) });   // the kettle's brim
                HeadLoft(steel, new[] { (0.14f, 0.124f, 0.128f), (0.2f, 0.122f, 0.126f), (0.25f, 0.085f, 0.09f), (0.268f, 0.02f, 0.02f) }, true);
                Pole(haft, 0.85f, 1.05f, 0.011f);
                Box(steel, PoleAt(1.12f), new(0.014f, 0.07f, 0.004f), BHandR, new Basis(Vector3.Right, -1.1f));
                break;
            }
            case "f_farm":
            {   // the outskirts and the farms: a smock, a straw hat
                var smock = T((look.Shirt ?? new Color("#C0B090")).Darkened(0.08f));
                if (look.Skirt is Color sk) Skirt(T(sk), 0.12f, 0.06f); else Skirt(smock, 0.7f, 0.04f, 0f, Mathf.Pi, 0.95f, 0.006f);
                StrawHat(T(new Color("#C8B070")));
                break;
            }
        }
    }

    public static readonly Color FlameGlow = new("#9CD8CF");
    static StandardMaterial3D _glowMat;
    static StandardMaterial3D GlowMat => _glowMat ??= new StandardMaterial3D
    {
        AlbedoColor = FlameGlow, EmissionEnabled = true, Emission = FlameGlow, EmissionEnergyMultiplier = 1.6f, Roughness = 0.3f,
    };

    /// <summary>
    /// 12/13 lane C: the Veiled Flame armor (concept v1, vault Claude/art/Flame_armor_concept_2026-12-13_v1_OPTION.md),
    /// skinned into the body so it moves with it. Slim plates over the underlayer: a two-part cuirass with a lit centre
    /// seam, three abdomen bands, layered pauldrons, forearm plates with a lit node, thigh plates, greaves with a lit
    /// seam and knee nodes, a high collar the helm folds out of. One signature part per suit (scout: forearm fins;
    /// bulwark: a shield forearm and a wide left pauldron). The cloak hangs worn (hood up) or thrown back.
    /// </summary>
    void FlameKit(HumanRig.Look look, BodyShape sh, List<Surf> surfs)
    {
        Surf T(Color c) { var x = new Surf { Tint = c }; surfs.Add(x); return x; }
        var glow = new Surf { Glow = true }; surfs.Add(glow);
        float ch = sh.Chest, wa = sh.Waist, lb = sh.Limb, bt = sh.Boot;
        if (look.Flame != null)
        {
            var plate = T(new Color("#5D636C"));
            var plate2 = T(new Color("#7C838C"));
            // cuirass: open top and bottom, a touch proud of the torso, lit seam down the front
            Loft(plate, new[]
            {
                R(new(0, 1.16f, 0.004f), 0.172f * wa * 1.08f, 0.118f * ch * 1.1f, 0.114f * ch * 1.06f, BSpine, BChest, 0.5f),
                R(new(0, 1.30f, 0.0f), 0.188f * ch * 1.07f, 0.134f * ch * 1.08f, 0.121f * ch * 1.06f, BChest),
                R(new(0, 1.41f, 0.004f), 0.196f * sh.Shoulder * 1.06f, 0.126f * ch * 1.08f, 0.118f * ch * 1.06f, BChest),
                R(new(0, 1.47f, 0.008f), 0.17f * sh.Shoulder, 0.1f, 0.098f, BChest),
            }, 20, false, false);
            Box(glow, new(0, 1.30f, -0.145f * ch - 0.004f), new(0.006f, 0.1f, 0.004f), BChest);
            for (int i = 0; i < 3; i++)
            {
                float y = 1.03f + 0.05f * i;
                int b0 = y < 1.06f ? BHips : BSpine, b1 = BSpine;
                Loft(plate2, new[]
                {
                    R(new(0, y - 0.018f, 0.004f), 0.164f * wa * 1.1f, 0.112f * wa * 1.12f, 0.112f * wa * 1.06f, b0, b1, 0.5f),
                    R(new(0, y + 0.018f, 0.004f), 0.16f * wa * 1.1f, 0.11f * wa * 1.12f, 0.11f * wa * 1.06f, b1),
                }, 20, false, false);
            }
            // high collar (the helm folds out of it)
            Loft(plate2, new[]
            {
                R(new(0, 1.465f, 0.01f), 0.092f, 0.088f, 0.086f, BChest, BNeck, 0.3f),
                R(new(0, 1.535f, 0.012f), 0.082f, 0.08f, 0.08f, BNeck),
            }, 14, false, false);
            foreach (var (s, ua, la, ul, ll) in new[] { (-1f, BUpperArmL, BLowerArmL, BUpperLegL, BLowerLegL), (1f, BUpperArmR, BLowerArmR, BUpperLegR, BLowerLegR) })
            {
                float x = ShoulderHalfW * s, hx = HipHalfW * s;
                bool wide = (look.Flame == "bulwark" && s < 0f) || (look.Flame == "mantle" && s > 0f);   // the mantle's wide pauldron is on the sword side
                bool light = look.Flame is "scout" or "runner";
                if (!light)
                    Box(plate, new(s * 0.205f, 1.478f, 0.0f), wide ? new(0.1f, 0.03f, 0.1f) : new(0.075f, 0.028f, 0.085f), ua, new Basis(Vector3.Back, -s * (wide ? 0.45f : 0.38f)));
                Box(plate2, new(s * 0.232f, 1.432f, 0.0f), new(0.055f, 0.022f, 0.075f), ua, new Basis(Vector3.Back, -s * 0.6f));
                // forearm plate with its lit node
                Loft(plate, new[]
                {
                    R(new(x, 0.985f, 0.0f), 0.053f * lb, 0.055f * lb, 0.055f * lb, la),
                    R(new(x, 1.10f, 0.0f), 0.061f * lb, 0.063f * lb, 0.063f * lb, la),
                }, 12, true, true);
                Box(glow, new(x + s * 0.06f * lb, 1.045f, 0.0f), new(0.004f, 0.016f, 0.016f), la);
                if (look.Flame == "scout")
                    Box(plate2, new(x + s * 0.075f, 1.05f, 0.0f), new(0.008f, 0.075f, 0.03f), la, new Basis(Vector3.Forward, s * 0.25f));
                if (wide && look.Flame == "bulwark")
                {
                    Box(plate, new(x - 0.075f, 1.04f, 0.0f), new(0.018f, 0.12f, 0.08f), la);
                    Box(glow, new(x - 0.095f, 1.04f, 0.0f), new(0.003f, 0.1f, 0.006f), la);
                }
                if (look.Flame == "lantern")
                {   // the player's suit A: a lit ring at each wrist where the hand circles form (the powers' focus)
                    Loft(glow, new[]
                    {
                        R(new(x, 0.965f, 0.0f), 0.058f * lb, 0.06f * lb, 0.06f * lb, la),
                        R(new(x, 0.978f, 0.0f), 0.058f * lb, 0.06f * lb, 0.06f * lb, la),
                    }, 12, false, false);
                }
                if (look.Flame == "mantle")
                {   // the player's suit B (Oriid's pick 12/13): two lit cuff bands at each wrist so the hand circles still read
                    // as coming from the armor, as the lantern's ring did
                    foreach (float y in new[] { 0.958f, 0.985f })
                        Loft(glow, new[]
                        {
                            R(new(x, y, 0.0f), 0.056f * lb, 0.058f * lb, 0.058f * lb, la),
                            R(new(x, y + 0.008f, 0.0f), 0.056f * lb, 0.058f * lb, 0.058f * lb, la),
                        }, 12, false, false);
                }
                if (look.Flame == "runner")
                {   // the player's suit C: calf fins for the rooftop run, lit heel nodes
                    Box(plate2, new(hx + s * 0.06f * bt, 0.3f, 0.03f), new(0.008f, 0.12f, 0.035f), ll, new Basis(Vector3.Forward, -s * 0.12f));
                    Box(glow, new(hx, 0.06f, 0.06f), new(0.02f, 0.012f, 0.004f), ll);
                }
                // thigh plate, greave with a lit seam, knee node
                Loft(plate, new[]
                {
                    R(new(hx, 0.64f, 0.0f), 0.075f * lb, 0.079f * lb, 0.073f * lb, ul),
                    R(new(hx, 0.82f, 0.004f), 0.089f * lb, 0.093f * lb, 0.091f * lb, ul),
                }, 12, false, false);
                Loft(plate, new[]
                {
                    R(new(hx, 0.13f, 0.008f), 0.057f * bt, 0.057f * bt, 0.059f * bt, ll),
                    R(new(hx, 0.27f, 0.002f), 0.067f * bt, 0.069f * bt, 0.069f * bt, ll),
                    R(new(hx, 0.43f, 0.0f), 0.071f * bt, 0.073f * bt, 0.071f * bt, ll),
                }, 12, false, false);
                Box(glow, new(hx, 0.28f, -0.07f * bt - 0.004f), new(0.004f, 0.11f, 0.003f), ll);
                Box(glow, new(hx, 0.50f, -0.066f), new(0.015f, 0.015f, 0.004f), ll);
            }
            if (look.FlameHelm)
            {
                Loft(plate, new[]
                {
                    R(new(0, 1.575f, 0.02f), 0.108f, 0.15f, 0.12f, BHead),   // deep in front: the shell closes over the face
                    R(new(0, 1.70f, 0.015f), 0.128f, 0.162f, 0.135f, BHead),
                    R(new(0, 1.80f, 0.02f), 0.12f, 0.142f, 0.125f, BHead),
                    R(new(0, 1.885f, 0.02f), 0.075f, 0.08f, 0.08f, BHead),
                }, 16, false, true);
                Box(glow, new(0, 1.735f, -0.162f), new(0.07f, 0.008f, 0.004f), BHead);
            }
            if (look.Flame == "lantern")
                Box(glow, new(0, 1.28f, 0.142f * ch + 0.004f), new(0.006f, 0.16f, 0.004f), BChest);   // suit A: a lit seam down the spine plate too
            if (look.Flame == "mantle")
            {   // the player's suit B: a short half-cape off the left shoulder, cut at the hip so it never fouls a stride
                var cape = T(new Color("#3C3E44"));
                var rows = new List<Vector3[]>(); var rb = new List<(int, int, float)>();
                for (int i = 0; i < 5; i++)
                {
                    float u = i / 4f, y = 1.49f - u * 0.5f;
                    var row = new Vector3[4];
                    for (int j = 0; j < 4; j++)
                    {
                        float a = Mathf.Lerp(-1.6f, -0.1f, j / 3f), flare = 1f + u * 0.25f;
                        row[j] = new Vector3(Mathf.Sin(a) * 0.215f * flare, y, Mathf.Cos(a) * 0.15f * flare + 0.02f);
                    }
                    rows.Add(row);
                    rb.Add(y > 1.18f ? (BChest, BChest, 0f) : (BSpine, BChest, 0.3f));
                }
                Panel(cape, rows, rb, Vector3.Back);
                Box(glow, new(-0.12f, 1.0f, 0.2f), new(0.16f, 0.004f, 0.004f), BSpine);   // a lit hem line
            }
        }
        if (look.FlameCloak > 0)
        {
            var cloak = T(new Color("#4A4944"));
            var rows = new List<Vector3[]>(); var rb = new List<(int, int, float)>();
            bool worn = look.FlameCloak == 1;
            int nr = 8, nc = worn ? 9 : 5;
            for (int i = 0; i < nr; i++)
            {
                float u = i / (float)(nr - 1);
                float y = 1.5f - u * (worn ? 1.42f : 1.2f);
                var row = new Vector3[nc];
                for (int j = 0; j < nc; j++)
                {
                    float v = j / (float)(nc - 1);
                    if (worn)
                    {   // round the back and both sides, the front left open; flares toward the hem
                        float a = Mathf.Lerp(-1.75f, 1.75f, v), flare = 1f + u * 0.55f;
                        row[j] = new Vector3(Mathf.Sin(a) * 0.21f * flare, y, Mathf.Cos(a) * 0.15f * flare + 0.01f);
                    }
                    else
                    {   // thrown back: off the left shoulder, hanging down the back on that side
                        float a = Mathf.Lerp(-1.45f, 0.15f, v), flare = 1f + u * 0.3f;
                        row[j] = new Vector3(Mathf.Sin(a) * 0.215f * flare, y, Mathf.Cos(a) * 0.15f * flare + 0.02f);
                    }
                }
                rows.Add(row);
                rb.Add(y > 1.18f ? (BChest, BChest, 0f) : y > 0.98f ? (BSpine, BChest, 0.3f) : y > 0.9f ? (BHips, BHips, 0f) : (BHips, worn ? BTailR : BTailL, Mathf.Clamp((0.9f - y) * 1.6f, 0f, 1f)));
            }
            Panel(cloak, rows, rb, Vector3.Back);
            if (worn)
                Loft(cloak, new[]
                {   // the hood, set back so the face shows in its shadow
                    R(new(0, 1.56f, 0.05f), 0.13f, 0.1f, 0.13f, BNeck, BHead, 0.5f),
                    R(new(0, 1.70f, 0.04f), 0.14f, 0.12f, 0.145f, BHead),
                    R(new(0, 1.84f, 0.04f), 0.12f, 0.1f, 0.13f, BHead),
                    R(new(0, 1.9f, 0.05f), 0.06f, 0.05f, 0.07f, BHead),
                }, 16, false, true);
            else
                Box(cloak, new(-0.17f, 1.5f, 0.03f), new(0.075f, 0.022f, 0.1f), BChest);   // the fold over the left shoulder
        }
    }
}

/// <summary>Body proportions for <see cref="SkinnedBody"/>. The player is Sturdy by default (Oriid 12/21) and moves toward
/// Nimble or Heavy with training (<see cref="PlayerBuild"/>); <c>--body=sturdy|heavy|nimble|athletic|draft|a|b|c</c> previews one.</summary>
public sealed class BodyShape
{
    public string Id = "draft";
    public float Shoulder = 1f, Chest = 1f, Waist = 1f, Hip = 1f, Limb = 1f, Hand = 1f, CoatLen = 1f, Boot = 1f;

    /// <summary>"period" (the 12/09 clothes), "coat", "scout" or "cape" (the 12/13 silhouette sheet).</summary>
    public string Outfit = "period";
    public string Hair;
    public float Head = 1f;
    /// <summary>Proportions (12/13 rethink): leg and arm length, shoulder half-width (m), neck length, arms hung out (rad).</summary>
    public float Stance = 1f, LegLen = 1f, ArmLen = 1f, ShoulderW = 0.19f, NeckLen = 1f, ArmOut = 0f, Neck = 1f, Thigh = 1f;

    /// <summary>12/29 body variety: a belly and a bust, metres pushed forward (<c>SkinnedBody.Swell</c>).</summary>
    public float Belly, Bust;

    public static readonly BodyShape Draft = new();

    // ---- 12/13 rethink after Oriid's note ("lanky, really thin and stringy"; stylized but detailed and believable).
    // Three proportion sets (DRAFT, Oriid picks one); any outfit can go on any of them (With).
    /// <summary>[DRAFT] Sturdy hero: ~7 heads, shorter legs, broad shoulders, thick limbs, big hands and boots.</summary>
    public static readonly BodyShape Sturdy = new() { Id = "sturdy", Stance = 1.18f, LegLen = 0.9f, ArmLen = 0.97f, ShoulderW = 0.224f, Shoulder = 1.18f, Chest = 1.3f, Waist = 1.06f, Hip = 1.08f, Limb = 1.4f, Thigh = 1.3f, Neck = 1.32f, NeckLen = 0.7f, Hand = 1.28f, Boot = 1.24f, Head = 1.14f, ArmOut = 0.07f };
    /// <summary>[DRAFT] Heavy brawler: Wade-like weight, thick through the middle, short neck.</summary>
    public static readonly BodyShape Heavy = new() { Id = "heavy", Stance = 1.3f, LegLen = 0.86f, ArmLen = 0.98f, ShoulderW = 0.24f, Shoulder = 1.28f, Chest = 1.5f, Waist = 1.36f, Hip = 1.2f, Limb = 1.62f, Thigh = 1.48f, Neck = 1.5f, NeckLen = 0.58f, Hand = 1.34f, Boot = 1.3f, Head = 1.1f, ArmOut = 0.1f };
    /// <summary>[DRAFT] Athletic runner: lighter, V-shaped, narrow waist, still big hands and feet.</summary>
    public static readonly BodyShape Athletic = new() { Id = "athletic", Stance = 1.1f, LegLen = 0.94f, ArmLen = 0.97f, ShoulderW = 0.218f, Shoulder = 1.16f, Chest = 1.2f, Waist = 0.86f, Hip = 0.98f, Limb = 1.22f, Thigh = 1.16f, Neck = 1.2f, NeckLen = 0.78f, Hand = 1.22f, Boot = 1.2f, Head = 1.18f, ArmOut = 0.05f };

    /// <summary>12/29 the player's light end (never thin or stringy, Oriid 12/21): a dancer's or knife fighter's body, trim
    /// at the waist and long in the leg, but with real shoulders and muscle on the limbs.</summary>
    public static readonly BodyShape Nimble = new() { Id = "nimble", Stance = 1.1f, LegLen = 0.95f, ArmLen = 0.97f, ShoulderW = 0.214f, Shoulder = 1.13f, Chest = 1.2f, Waist = 0.88f, Hip = 1.0f, Limb = 1.28f, Thigh = 1.22f, Neck = 1.22f, NeckLen = 0.78f, Hand = 1.22f, Boot = 1.2f, Head = 1.15f, ArmOut = 0.05f };

    // ---- 12/29 townsfolk types (Oriid 12/21: heavy, light, thin, fast, slow; PS2-era shapes you know at a glance).
    // Each pushes one idea well past the player's range, so a street reads as different people in black silhouette.
    /// <summary>Round: a big belly on short legs, small feet, hardly any neck.</summary>
    public static readonly BodyShape Stout = new() { Id = "stout", Stance = 1.22f, LegLen = 0.83f, ArmLen = 0.93f, ShoulderW = 0.226f, Shoulder = 1.14f, Chest = 1.4f, Waist = 1.46f, Hip = 1.3f, Limb = 1.42f, Thigh = 1.42f, Neck = 1.5f, NeckLen = 0.5f, Hand = 1.16f, Boot = 1.1f, Head = 1.16f, ArmOut = 0.17f, Belly = 0.1f };
    /// <summary>Hulking: a wall of shoulder and arm over a smaller waist (docks, forge, Guard).</summary>
    public static readonly BodyShape Burly = new() { Id = "burly", Stance = 1.24f, LegLen = 0.9f, ArmLen = 1.05f, ShoulderW = 0.262f, Shoulder = 1.44f, Chest = 1.56f, Waist = 1.2f, Hip = 1.1f, Limb = 1.72f, Thigh = 1.36f, Neck = 1.62f, NeckLen = 0.5f, Hand = 1.46f, Boot = 1.3f, Head = 1.02f, ArmOut = 0.13f, Belly = 0.02f };
    /// <summary>Lanky: all leg and arm, narrow, a long neck.</summary>
    public static readonly BodyShape Lanky = new() { Id = "lanky", Stance = 0.96f, LegLen = 1.1f, ArmLen = 1.09f, ShoulderW = 0.186f, Shoulder = 0.96f, Chest = 0.96f, Waist = 0.82f, Hip = 0.9f, Limb = 0.98f, Thigh = 0.94f, Neck = 0.96f, NeckLen = 1.25f, Hand = 1.16f, Boot = 1.16f, Head = 1.04f, ArmOut = 0.02f };
    /// <summary>Gaunt: worn thin, narrow-shouldered, the head large on the frame.</summary>
    public static readonly BodyShape Gaunt = new() { Id = "gaunt", Stance = 0.94f, LegLen = 0.97f, ArmLen = 1.02f, ShoulderW = 0.176f, Shoulder = 0.9f, Chest = 0.86f, Waist = 0.74f, Hip = 0.86f, Limb = 0.86f, Thigh = 0.84f, Neck = 0.86f, NeckLen = 1.08f, Hand = 1.14f, Boot = 1.08f, Head = 1.18f, ArmOut = 0.03f };
    /// <summary>Stocky: short and square.</summary>
    public static readonly BodyShape Stocky = new() { Id = "stocky", Stance = 1.24f, LegLen = 0.8f, ArmLen = 0.94f, ShoulderW = 0.24f, Shoulder = 1.26f, Chest = 1.4f, Waist = 1.18f, Hip = 1.14f, Limb = 1.5f, Thigh = 1.38f, Neck = 1.5f, NeckLen = 0.55f, Hand = 1.34f, Boot = 1.28f, Head = 1.18f, ArmOut = 0.1f, Belly = 0.025f };
    /// <summary>Matronly: broad hips, a full bust and a soft middle.</summary>
    public static readonly BodyShape Matron = new() { Id = "matron", Stance = 1.12f, LegLen = 0.86f, ArmLen = 0.93f, ShoulderW = 0.206f, Shoulder = 1.08f, Chest = 1.26f, Waist = 1.26f, Hip = 1.42f, Limb = 1.34f, Thigh = 1.4f, Neck = 1.18f, NeckLen = 0.64f, Hand = 1.08f, Boot = 1.06f, Head = 1.16f, ArmOut = 0.13f, Belly = 0.055f, Bust = 0.055f };
    /// <summary>Full-figured: a waist between a bust and wide hips.</summary>
    public static readonly BodyShape Curvy = new() { Id = "curvy", Stance = 1.08f, LegLen = 0.92f, ArmLen = 0.95f, ShoulderW = 0.196f, Shoulder = 1.02f, Chest = 1.12f, Waist = 0.94f, Hip = 1.28f, Limb = 1.18f, Thigh = 1.28f, Neck = 1.04f, NeckLen = 0.82f, Hand = 1.06f, Boot = 1.06f, Head = 1.16f, ArmOut = 0.07f, Bust = 0.045f };
    /// <summary>Willowy: tall, long-legged and slim.</summary>
    public static readonly BodyShape Willow = new() { Id = "willow", Stance = 0.96f, LegLen = 1.07f, ArmLen = 1.03f, ShoulderW = 0.178f, Shoulder = 0.94f, Chest = 0.94f, Waist = 0.76f, Hip = 0.98f, Limb = 0.94f, Thigh = 0.96f, Neck = 0.88f, NeckLen = 1.15f, Hand = 1.06f, Boot = 1.04f, Head = 1.1f, ArmOut = 0.03f, Bust = 0.02f };
    /// <summary>A strong working woman: shoulders and arms on a full hip.</summary>
    public static readonly BodyShape Strong = new() { Id = "strong", Stance = 1.12f, LegLen = 0.91f, ArmLen = 0.98f, ShoulderW = 0.216f, Shoulder = 1.18f, Chest = 1.22f, Waist = 1.02f, Hip = 1.2f, Limb = 1.38f, Thigh = 1.3f, Neck = 1.2f, NeckLen = 0.72f, Hand = 1.2f, Boot = 1.16f, Head = 1.12f, ArmOut = 0.08f, Bust = 0.035f };

    /// <summary>Part of the way from this body to another (0 = this one, 1 = the other), under its own id.</summary>
    public BodyShape Toward(BodyShape o, float t, string id) => Tuned(id, b =>
    {
        float M(float x, float y) => Mathf.Lerp(x, y, t);
        b.Shoulder = M(Shoulder, o.Shoulder); b.Chest = M(Chest, o.Chest); b.Waist = M(Waist, o.Waist); b.Hip = M(Hip, o.Hip); b.Limb = M(Limb, o.Limb);
        b.Hand = M(Hand, o.Hand); b.CoatLen = M(CoatLen, o.CoatLen); b.Boot = M(Boot, o.Boot); b.Head = M(Head, o.Head); b.Stance = M(Stance, o.Stance);
        b.LegLen = M(LegLen, o.LegLen); b.ArmLen = M(ArmLen, o.ArmLen); b.ShoulderW = M(ShoulderW, o.ShoulderW); b.NeckLen = M(NeckLen, o.NeckLen);
        b.ArmOut = M(ArmOut, o.ArmOut); b.Neck = M(Neck, o.Neck); b.Thigh = M(Thigh, o.Thigh); b.Belly = M(Belly, o.Belly); b.Bust = M(Bust, o.Bust);
    });

    /// <summary>This body in another outfit (and that outfit's hair).</summary>
    public BodyShape With(string outfit, string hair = null)
    {
        var b = (BodyShape)MemberwiseClone();
        b.Outfit = outfit; b.Hair = hair ?? b.Hair; b.Id = Id + "-" + outfit;
        return b;
    }

    // The 12/13 silhouette sheet's outfits (DRAFT), first on the old thin body; now worn by the proportion sets above.
    /// <summary>[DRAFT] A coat and ring.</summary>
    public static readonly BodyShape A = Sturdy.With("coat", "tied");
    /// <summary>[DRAFT] B scout.</summary>
    public static readonly BodyShape B = Sturdy.With("scout", "spiky");
    /// <summary>[DRAFT] C half-cape runner.</summary>
    public static readonly BodyShape C = Sturdy.With("cape", "short");

    // ---- 12/13 the named cast on the rigged body (DRAFT, Claude's calls): one build each so the silhouettes read apart.
    /// <summary>[DRAFT] Slight: narrower shoulders and waist, fuller hip, a little bigger head (Katrina, Saiya, Kaelin, Mirela).</summary>
    public static readonly BodyShape Slight = new() { Id = "slight", Stance = 1.0f, LegLen = 0.95f, ArmLen = 0.96f, ShoulderW = 0.19f, Shoulder = 1.0f, Chest = 1.06f, Waist = 0.84f, Hip = 1.1f, Limb = 1.1f, Thigh = 1.14f, Neck = 1.0f, NeckLen = 0.86f, Hand = 1.08f, Boot = 1.06f, Head = 1.17f, ArmOut = 0.04f };

    /// <summary>The build for a cast id (<see cref="HumanRig.CastKey"/>); null for anyone else.</summary>
    public static BodyShape ForCast(string cast) => cast switch
    {
        "wade" => Heavy.Tuned("wade", b => { b.Shoulder = 1.36f; b.ShoulderW = 0.25f; b.Waist = 1.22f; b.Chest = 1.52f; }),   // Guts-like: the biggest frame in the cast
        "holm" => Sturdy.Tuned("holm", b => { b.Waist = 1.24f; b.Chest = 1.38f; b.Hip = 1.14f; b.NeckLen = 0.62f; }),          // a sergeant going thick at the middle
        "aldric" => Sturdy.Tuned("aldric", b => { b.Shoulder = 1.26f; b.ShoulderW = 0.232f; b.LegLen = 0.95f; }),               // the Captain: broad, upright
        "rhen" => Athletic.Tuned("rhen", b => { b.Waist = 0.9f; b.Limb = 1.26f; }),                                            // lean rider
        "lirael" => Athletic.Tuned("lirael", b => { b.LegLen = 1.0f; b.ArmLen = 1.0f; b.Shoulder = 1.08f; b.Chest = 1.1f; b.Waist = 0.84f; b.Hip = 1.06f; b.Limb = 1.12f; b.Thigh = 1.1f; }),   // tall and long-limbed
        "vale" => Athletic.Tuned("vale", b => { b.Hip = 1.04f; }),
        "katrina" => Slight.Tuned("katrina", b => { b.Waist = 0.88f; }),
        "saiya" => Slight.Tuned("saiya", b => { b.Shoulder = 0.98f; b.Limb = 1.04f; }),   // small and composed
        "kaelin" => Slight.Tuned("kaelin", b => { b.Hip = 1.04f; b.Head = 1.2f; }),
        "irena" => Slight.Tuned("irena", b => { b.Head = 1.3f; b.Waist = 1.02f; b.Hip = 1.12f; b.LegLen = 0.88f; b.Limb = 1.0f; b.NeckLen = 0.7f; }),   // old Rabbit Folk elder, small
        "mirela" => Slight,
        _ => null,
    };

    /// <summary>A copy of this build with a few numbers changed and its own id.</summary>
    public BodyShape Tuned(string id, System.Action<BodyShape> change)
    {
        var b = (BodyShape)MemberwiseClone();
        b.Id = id;
        change(b);
        return b;
    }

    static readonly BodyShape _forced = ReadForced();
    static BodyShape ReadForced()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
            if (a.StartsWith("--body="))
                return a[7..].ToLowerInvariant() switch { "a" => A, "b" => B, "c" => C, "heavy" => Heavy, "nimble" => Nimble, "athletic" => Athletic, "draft" => Draft, _ => Sturdy };
        return null;
    }
    /// <summary>The player's body now: Sturdy, moved toward Nimble or Heavy by training (<see cref="PlayerBuild"/>), or the --body preview.</summary>
    public static BodyShape Current => _forced ?? PlayerBuild.Shape;
}
