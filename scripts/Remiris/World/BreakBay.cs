using System;
using System.Collections.Generic;
using Godot;
using Remiris.AI;
using Remiris.Audio;
using Remiris.Characters;
using Remiris.Combat;
using Remiris.Debugging;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.World;

public enum BreakKind { None, Light, Bump, HeavyMelee, ChargedMelee, ThrownHeavy, Force }

public enum MassClass { Light, Medium, Heavy }

public enum DebrisKind { Crate, Pillar }

/// <summary>What may break an authored prop. Light hits and bumps never do. The span is not in this list:
/// it fails only when its support graph runs out of pillars.</summary>
public static class BreakRules
{
    public static bool Legal(BreakKind kind) =>
        kind is BreakKind.HeavyMelee or BreakKind.ChargedMelee or BreakKind.ThrownHeavy or BreakKind.Force;

    public static BreakKind FromMelee(StanceCombat.MaulSwing swing, float damageMult)
    {
        if (swing == StanceCombat.MaulSwing.Heavy && damageMult > 0f) return BreakKind.HeavyMelee;
        if (damageMult > 1.001f) return BreakKind.ChargedMelee;
        return BreakKind.Light;
    }

    public static BreakKind FromThrow(float damage, bool markedHeavy) =>
        markedHeavy || damage >= Constants.BreakThrownHeavyDamage ? BreakKind.ThrownHeavy : BreakKind.Light;

    /// <summary>Knockdown plus a moderate hit. Leaves at least 1 HP, so a crush is never an instant kill.</summary>
    public static void CrushPlayer(PlayerController player, Node source)
    {
        if (player?.Health == null || player.Health.IsDead) return;
        player.Stagger(Constants.BreakCrushStagger, Vector3.Up * 1.2f);
        float room = player.Health.Current - 1f;
        float dmg = Mathf.Min(Constants.BreakPlayerCrush, Mathf.Max(0f, room));
        if (dmg > 0f) player.Health.Damage(dmg, source, DamageKind.Force);
    }

    /// <summary>Co-op: the other player is knocked down and takes no damage. No second body required to call this.</summary>
    public static void FriendlyKnock(PlayerController ally)
    {
        if (ally == null) return;
        ally.Stagger(Constants.BreakCrushStagger, Vector3.Zero);
    }
}

/// <summary>Cap on live falling bodies. A piece that has settled on the pad freezes static and leaves this count.
/// Sleeping alone does not count: a sleeping body can still wake. Nothing settled is despawned here.</summary>
public static class BreakDebris
{
    public static int LiveColliding { get; private set; }
    public static int Spawned { get; private set; }
    public static int Rejected { get; private set; }
    static readonly List<RigidBody3D> Live = new();

    public static int PillarLive { get; private set; }
    public static int CrateLive { get; private set; }

    public static void Clear()
    {
        foreach (var b in Live.ToArray())
            if (GodotObject.IsInstanceValid(b)) b.QueueFree();
        Live.Clear();
        LiveColliding = 0;
        Spawned = 0;
        Rejected = 0;
        PillarLive = 0;
        CrateLive = 0;
    }

    /// <summary>Pillar slots stay open. A crate piece is refused before those slots are spent.</summary>
    public static bool Room(DebrisKind kind)
    {
        if (LiveColliding >= Constants.BreakShardCap) return false;
        if (kind == DebrisKind.Pillar) return PillarLive < Constants.BreakPillarReserve;
        int held = Math.Max(0, Constants.BreakPillarReserve - PillarLive);
        return CrateLive < Constants.BreakCrateShards && LiveColliding + held < Constants.BreakShardCap;
    }

    public static RigidBody3D Spawn(Node parent, Vector3 size, Vector3 at, Vector3 impulse, Material mat, DebrisKind kind = DebrisKind.Crate, Vector3 exterior = default)
    {
        Spawned++;
        if (!Room(kind)) { Rejected++; return null; }
        var body = new RigidBody3D
        {
            Name = kind == DebrisKind.Pillar ? "Rubble" : "Shard",
            Mass = 8f,
            CanSleep = true,
            ContinuousCd = true,
            LinearDamp = 1.6f,
            AngularDamp = 2f,
            PhysicsMaterialOverride = new PhysicsMaterial { Friction = 1f, Bounce = 0f },
        };
        parent.AddChild(body);
        body.GlobalPosition = at;
        body.SetMeta("break_kind", (int)kind);
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        if (kind == DebrisKind.Pillar && exterior.LengthSquared() > 0.01f)
        {
            body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = BreakTell.Fill });
            var n = exterior.Normalized();
            var face = new Vector3(
                Mathf.Abs(n.X) > 0.5f ? 0.04f : size.X,
                Mathf.Abs(n.Y) > 0.5f ? 0.04f : size.Y,
                Mathf.Abs(n.Z) > 0.5f ? 0.04f : size.Z);
            float along = Mathf.Abs(n.X) * size.X + Mathf.Abs(n.Y) * size.Y + Mathf.Abs(n.Z) * size.Z;
            body.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = face },
                MaterialOverride = BreakTell.Mark,
                Position = n * (along * 0.5f),
            });
        }
        else body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = mat });
        if (impulse.LengthSquared() > 0.01f) body.ApplyCentralImpulse(impulse);
        TagPad(body, parent);
        if (kind == DebrisKind.Pillar) PillarLive++; else CrateLive++;
        Live.Add(body);
        LiveColliding = Live.Count;
        body.TreeExiting += () =>
        {
            if (!Live.Remove(body)) return;
            if ((int)body.GetMeta("break_kind") == (int)DebrisKind.Pillar) PillarLive = Math.Max(0, PillarLive - 1);
            else CrateLive = Math.Max(0, CrateLive - 1);
            LiveColliding = Live.Count;
        };
        return body;
    }

    public static bool IsLive(RigidBody3D b) => b != null && Live.Contains(b);

    public static void TagPad(RigidBody3D body, Node parent)
    {
        if (parent is not BreakBay bay) return;
        body.SetMeta("pad_y", bay.FloorTop);
        float plane = bay.GetParent()?.GetNodeOrNull<Node3D>("YardGround")?.GlobalPosition.Y ?? bay.FloorTop - 1f;
        body.SetMeta("plane_y", plane);
    }

    /// <summary>True when the body is at rest and supported on the pad. Mid-air and under the yard plane stay live.</summary>
    public static bool ReadyToFreeze(RigidBody3D b)
    {
        if (!GodotObject.IsInstanceValid(b) || b.Freeze) return false;
        if (!b.HasMeta("pad_y") || !b.HasMeta("plane_y")) return false;
        float plane = b.GetMeta("plane_y").AsSingle();
        if (b.GlobalPosition.Y < plane + 0.25f) return false;
        float speed = Constants.BreakSettleSpeed;
        bool slow = b.LinearVelocity.LengthSquared() < speed * speed
                    && b.AngularVelocity.LengthSquared() < 0.08f;
        if (!slow && !b.Sleeping) return false;
        return Supported(b, plane);
    }

    static bool Supported(RigidBody3D b, float plane)
    {
        var space = b.GetWorld3D()?.DirectSpaceState;
        if (space == null) return false;
        float halfY = 0.2f;
        if (b.GetChildCount() > 0 && b.GetChild(0) is CollisionShape3D cs && cs.Shape is BoxShape3D box)
            halfY = box.Size.Y * 0.5f;
        var basis = b.GlobalTransform.Basis;
        var samples = new List<Vector3> { Vector3.Zero };
        if (b.Name == "SpanBody")
        {
            samples.Add(new Vector3(-2.4f, 0f, 0f));
            samples.Add(new Vector3(2.4f, 0f, 0f));
        }
        foreach (var local in samples)
        {
            var origin = b.GlobalPosition + basis * new Vector3(local.X, 0.05f, local.Z);
            using var q = PhysicsRayQueryParameters3D.Create(origin, origin + Vector3.Down * (halfY + Constants.BreakSettleGap));
            q.Exclude = new Godot.Collections.Array<Rid> { b.GetRid() };
            var hit = space.IntersectRay(q);
            if (hit.Count == 0) continue;
            if (hit["position"].AsVector3().Y < plane + 0.05f) continue;
            var col = hit["collider"].AsGodotObject();
            if (col is RigidBody3D other && !other.Freeze) continue;
            if (col is StaticBody3D or RigidBody3D) return true;
        }
        return false;
    }

    /// <summary>Static from here on. A bump or a footstep does not wake it, and it no longer spends the live cap.</summary>
    public static void FreezeNow(RigidBody3D b)
    {
        if (!GodotObject.IsInstanceValid(b) || b.Freeze) return;
        b.LinearVelocity = Vector3.Zero;
        b.AngularVelocity = Vector3.Zero;
        b.FreezeMode = RigidBody3D.FreezeModeEnum.Static;
        b.Freeze = true;
        if (!Live.Remove(b)) return;
        if (b.HasMeta("break_kind") && (int)b.GetMeta("break_kind") == (int)DebrisKind.Pillar)
            PillarLive = Math.Max(0, PillarLive - 1);
        else if (b.HasMeta("break_kind"))
            CrateLive = Math.Max(0, CrateLive - 1);
        LiveColliding = Live.Count;
    }

    public static void Settle()
    {
        foreach (var b in Live.ToArray())
        {
            if (!GodotObject.IsInstanceValid(b) || b.Freeze) continue;
            if (ReadyToFreeze(b)) FreezeNow(b);
        }
    }
}

/// <summary>Authored solid prop. Stays one mesh until a legal hit, then the prepared shards.</summary>
public partial class BreakPiece : StaticBody3D
{
    public bool Broken { get; private set; }
    public bool Crumbled { get; private set; }
    public float CrackLeft { get; private set; }
    public bool DustOn { get; private set; }
    public BreakBay Bay;
    public int ShardCount = Constants.BreakCrateShards;
    public Vector3 PieceSize = Vector3.One;
    CpuParticles3D _dust;

    public static BreakPiece Find(Node n)
    {
        for (var x = n; x != null; x = x.GetParent())
            if (x is BreakPiece p) return p;
        return null;
    }

    /// <summary>True when <paramref name="n"/> is a breakable piece (broken or refused). False when it is ordinary anchored world.</summary>
    public static bool Offer(Node n, BreakKind kind, Vector3 at, Vector3 push)
    {
        var piece = Find(n);
        if (piece == null || piece.Broken) return piece != null;
        if (!BreakRules.Legal(kind)) return true;
        piece.Break(at, push);
        return true;
    }

    public void Break(Vector3 at, Vector3 push)
    {
        if (Broken) return;
        Broken = true;
        bool pillar = Bay != null && (this == Bay.Left || this == Bay.Right);
        if (pillar) BeginCrack();
        else
        {
            CollisionLayer = 0;
            CollisionMask = 0;
            foreach (var c in GetChildren())
                if (c is Node3D d) d.Visible = false;
            var parent = GetParent() ?? this;
            var step = Vector3.One * Constants.BreakRubble;
            int n = Mathf.Max(1, ShardCount);
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) * 0.5f) * 0.55f;
                var offset = new Vector3(x, 0f, -0.35f);
                BreakDebris.Spawn(parent, step, GlobalPosition + offset + Vector3.Up * 0.2f, Vector3.Down * 0.1f, BreakTell.Shard, DebrisKind.Crate);
            }
            Bay?.SupportFailed(this);
        }
    }

    /// <summary>Default failure is a short crack, then a stump and walkable rubble. A shear cut is not this path.</summary>
    void BeginCrack()
    {
        CrackLeft = Constants.BreakCrack;
        DustOn = true;
        _dust = new CpuParticles3D
        {
            Name = "CrackDust",
            Emitting = true,
            Amount = 12,
            Lifetime = Constants.BreakCrack,
            OneShot = true,
            Explosiveness = 0.6f,
            Direction = Vector3.Up,
            Spread = 40f,
            InitialVelocityMin = 0.2f,
            InitialVelocityMax = 0.8f,
            Gravity = new Vector3(0f, -1.2f, 0f),
            Color = new Color("D9D3C8"),
            Mesh = new SphereMesh { Radius = 0.05f, Height = 0.1f, RadialSegments = 6, Rings = 2 },
        };
        AddChild(_dust);
        for (int i = 0; i < 3; i++)
        {
            AddChild(new MeshInstance3D
            {
                Name = "Crack",
                Mesh = new BoxMesh { Size = new Vector3(PieceSize.X + 0.05f, 0.045f, PieceSize.Z + 0.05f) },
                MaterialOverride = BreakTell.Fill,
                Position = new Vector3(0f, -0.55f + i * 0.5f, 0f),
            });
        }
        SetPhysicsProcess(true);
        Bay?.SupportFailed(this);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (CrackLeft <= 0f) { SetPhysicsProcess(false); return; }
        CrackLeft -= (float)delta;
        if (CrackLeft > 0f) return;
        FinishCrumble();
    }

    void FinishCrumble()
    {
        if (Crumbled) return;
        Crumbled = true;
        CrackLeft = 0f;
        DustOn = false;
        if (_dust != null) _dust.Emitting = false;
        CollisionLayer = 0;
        CollisionMask = 0;
        foreach (var c in GetChildren())
            if (c is Node3D d) d.Visible = false;
        DropRubble(GetParent() ?? this);
        Bay?.LeaveStump(this);
        SetPhysicsProcess(false);
    }

    /// <summary>A few boxes fall onto the pad. The count is a prototype, not a locked number.
    /// They are live while they fall, then freeze once they rest. The player on the span is above them.</summary>
    void DropRubble(Node parent)
    {
        int n = Mathf.Clamp(ShardCount, 1, Constants.BreakPillarReserve);
        var size = Vector3.One * Constants.BreakRubble;
        float floor = Bay?.FloorTop ?? GlobalPosition.Y;
        for (int i = 0; i < n; i++)
        {
            var offset = new Vector3((i - (n - 1) * 0.5f) * 0.5f, 0f, 1.2f);
            var at = new Vector3(GlobalPosition.X, floor + 0.95f, GlobalPosition.Z) + offset;
            BreakDebris.Spawn(parent, size, at, offset.Normalized() * 0.45f, BreakTell.Fill, DebrisKind.Pillar, offset);
        }
    }
}

/// <summary>Stand-in under a span. Crush is by mass class. Heavy is a likely kill. The player is not this class.</summary>
public partial class CrushStand : StaticBody3D
{
    public MassClass Class = MassClass.Heavy;
    public bool Crushed { get; private set; }
    public bool Knocked { get; private set; }
    public bool Dead { get; private set; }
    public float Damage { get; private set; }

    public void Apply(Node source)
    {
        if (Crushed) return;
        Crushed = true;
        Damage = Class switch
        {
            MassClass.Light => Constants.BreakCrushLight,
            MassClass.Medium => Constants.BreakCrushMedium,
            _ => Constants.BreakCrushHeavy,
        };
        Knocked = Class != MassClass.Light;
        Dead = Class == MassClass.Heavy;
        if (KeepTell) return;
        foreach (var c in GetChildren())
            if (c is MeshInstance3D m) m.MaterialOverride = Greybox.Flat(new Color("2A2A2A"));
        if (Knocked) RotateZ(0.4f);
    }
    /// <summary>A failed-pillar stump keeps the breakable tell. It does not turn into another prop.</summary>
    public bool KeepTell;
}

/// <summary>The beam. Hits do not break it. One support: it stays level and standable. None: telegraph, then one dynamic body.</summary>
public partial class SupportSpan : StaticBody3D
{
    public int Supports { get; private set; } = 2;
    public bool Sagging { get; private set; }
    public bool Standable { get; private set; } = true;
    public bool Released { get; private set; }
    public float Telegraph { get; private set; }
    public RigidBody3D Body { get; private set; }
    public CpuParticles3D Dust { get; private set; }
    public bool DustOn { get; private set; }
    public int CreakCount { get; private set; }
    public Vector3 Size { get; private set; }
    public Vector3 Home => _home;
    Vector3 _home;
    bool _crushPlayer;
    bool _homeSet;

    public void Arm(Vector3 size)
    {
        Size = size;
        _home = GlobalPosition;
        _homeSet = true;
        Dust = new CpuParticles3D
        {
            Name = "Dust",
            Emitting = false,
            Amount = 18,
            Lifetime = 0.8f,
            OneShot = false,
            Explosiveness = 0.35f,
            Direction = Vector3.Up,
            Spread = 50f,
            InitialVelocityMin = 0.3f,
            InitialVelocityMax = 1.4f,
            Gravity = new Vector3(0f, -1.5f, 0f),
            Color = new Color("D9D3C8"),
            Mesh = new SphereMesh { Radius = 0.07f, Height = 0.14f, RadialSegments = 6, Rings = 3 },
        };
        AddChild(Dust);
        Dust.Position = new Vector3(0f, -size.Y * 0.5f, 0f);
    }

    public void SetSupports(int n, float tilt = 0f)
    {
        Supports = n;
        if (!_homeSet) _home = GlobalPosition;
        if (n >= 2 || Released) return;
        if (n == 1)
        {
            float drop = Constants.BreakSpanSettle;
            float lean = Constants.BreakSpanLean;
            if (drop > 0.001f) SagTo(drop);
            if (lean > 0.001f) Rotation = new Vector3(0f, 0f, tilt >= 0f ? lean : -lean);
            Sagging = drop > 0.001f || lean > 0.001f;
            Standable = true;
            return;
        }
        Sagging = true;
        if (Telegraph <= 0f && Body == null)
        {
            Telegraph = Constants.BreakTelegraph;
            DustOn = true;
            if (Dust != null) Dust.Emitting = true;
            AudioHooks.Play("break_creak", GlobalPosition);
            CreakCount = AudioHooks.Count("break_creak");
            WorldNoise.Emit(GetTree(), GlobalPosition, Constants.BreakNoiseRadius, "collapse");
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Telegraph > 0f && !Released)
        {
            Telegraph -= (float)delta;
            float k = 1f - Mathf.Clamp(Telegraph / Constants.BreakTelegraph, 0f, 1f);
            SagTo(Constants.BreakSag + Constants.BreakTelegraphSag * k);
            if (Telegraph <= 0f) Release();
        }
        if (Released && Body != null && GodotObject.IsInstanceValid(Body))
        {
            GlobalPosition = Body.GlobalPosition;
            GlobalRotation = Body.GlobalRotation;
            if (!Body.Freeze) CrushScan();
            if (BreakDebris.ReadyToFreeze(Body)) BreakDebris.FreezeNow(Body);
        }
        BreakDebris.Settle();
    }

    void SagTo(float drop)
    {
        GlobalPosition = _home + Vector3.Down * drop;
    }

    void Release()
    {
        if (Released) return;
        Released = true;
        Standable = false;
        Telegraph = 0f;
        var pos = GlobalPosition;
        CollisionLayer = 0;
        CollisionMask = 0;
        foreach (var c in GetChildren())
            if (c is CollisionShape3D col) col.Disabled = true;
        var body = new RigidBody3D
        {
            Name = "SpanBody",
            Mass = 180f,
            ContinuousCd = true,
            CanSleep = true,
            LinearDamp = 1.2f,
            AngularDamp = 1.5f,
        };
        GetParent().AddChild(body);
        body.GlobalPosition = pos;
        body.Sleeping = false;
        body.LinearVelocity = Vector3.Down * 0.4f;
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = Size } });
        BreakDebris.TagPad(body, GetParent());
        Body = body;
    }

    void CrushScan()
    {
        if (Body == null || !GodotObject.IsInstanceValid(Body)) return;
        var space = Body.GetWorld3D()?.DirectSpaceState;
        if (space == null) return;
        using var q = new PhysicsShapeQueryParameters3D
        {
            Shape = new BoxShape3D { Size = Size + new Vector3(0.3f, 1.1f, 0.3f) },
            Transform = Body.GlobalTransform,
            Exclude = new Godot.Collections.Array<Rid> { Body.GetRid() },
            CollideWithBodies = true,
        };
        foreach (var hit in space.IntersectShape(q, 12))
        {
            if (hit["collider"].AsGodotObject() is not Node n) continue;
            if (n is CrushStand stand) stand.Apply(Body);
            else if (!_crushPlayer && n is PlayerController player)
            {
                _crushPlayer = true;
                BreakRules.CrushPlayer(player, Body);
            }
        }
    }
}

/// <summary>Greybox tell: a pale grid, not the hazard hatch and not the vault stripe.</summary>
public static class BreakTell
{
    public static Material Mark { get; } = Make(new Color("F3E6D0"), new Color("3E3A34"), 0.22f);
    public static Material Fill { get; } = Greybox.Flat(new Color("3E3A34"));
    public static Material Shard { get; } = Greybox.Flat(new Color("8A8174"));

    static Material Make(Color line, Color fill, float cell)
    {
        var img = Image.CreateEmpty(2, 1, false, Image.Format.Rgb8);
        img.SetPixel(0, 0, fill);
        img.SetPixel(1, 0, line);
        var tex = ImageTexture.CreateFromImage(img);
        var mat = new ShaderMaterial { Shader = new Shader { Code = Code } };
        mat.SetShaderParameter("colors", tex);
        mat.SetShaderParameter("cell_m", cell);
        return mat;
    }

    const string Code = """
        shader_type spatial;
        render_mode unshaded;
        varying vec3 wpos;
        uniform sampler2D colors : filter_nearest, repeat_disable;
        uniform float cell_m = 0.18;
        void vertex() {
            wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
        }
        void fragment() {
            float c = max(cell_m, 0.05);
            float gx = abs(fract(wpos.x / c) - 0.5);
            float gz = abs(fract(wpos.z / c) - 0.5);
            float crack = step(0.42, max(gx, gz));
            ALBEDO = texture(colors, vec2(crack * 0.5 + 0.25, 0.5)).rgb;
        }
        """;
}

/// <summary>A short static remnant in the pillar's footprint. It keeps the striped tell. It is not a stand-in prop.</summary>
public partial class PillarStump : CrushStand
{
}

/// <summary>Side bay on the Feel Yard walk. Two pillars, a span, stumps where pillars fail, and one swap-break crate.
/// The course line is not a child of this node.</summary>
public partial class BreakBay : Node3D
{
    public static BreakBay Live { get; private set; }
    public BreakPiece Left { get; private set; }
    public BreakPiece Right { get; private set; }
    public BreakPiece Crate { get; private set; }
    public SupportSpan Span { get; private set; }
    public PillarStump LeftStump { get; private set; }
    public PillarStump RightStump { get; private set; }
    public StaticBody3D Floor { get; private set; }
    public float FloorTop => Floor == null ? GlobalPosition.Y : Floor.GlobalPosition.Y + 0.2f;

    public static BreakBay Build(Node parent, Vector3 at)
    {
        BreakDebris.Clear();
        var bay = new BreakBay { Name = "BreakBay" };
        parent.AddChild(bay);
        bay.GlobalPosition = at;
        bay.Lay();
        return bay;
    }

    public override void _EnterTree() => Live = this;
    public override void _ExitTree() { if (Live == this) Live = null; }

    public void SupportFailed(BreakPiece piece)
    {
        int n = (Left != null && !Left.Broken ? 1 : 0) + (Right != null && !Right.Broken ? 1 : 0);
        float tilt = piece == Left ? 1f : -1f;
        Span?.SetSupports(n, tilt);
    }

    public PillarStump LeaveStump(BreakPiece pillar)
    {
        if (pillar != Left && pillar != Right) return null;
        if ((pillar == Left ? LeftStump : RightStump) != null) return pillar == Left ? LeftStump : RightStump;
        var stump = new PillarStump { Name = pillar.Name + "Stump", Class = MassClass.Heavy, KeepTell = true };
        AddChild(stump);
        float h = Constants.BreakStump;
        stump.GlobalPosition = new Vector3(pillar.GlobalPosition.X, FloorTop + h * 0.5f, pillar.GlobalPosition.Z);
        var size = new Vector3(0.7f, h, 0.7f);
        stump.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        stump.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = BreakTell.Mark });
        stump.AddChild(new MeshInstance3D
        {
            Name = "Cut",
            Mesh = new BoxMesh { Size = new Vector3(size.X, 0.04f, size.Z) },
            MaterialOverride = BreakTell.Fill,
            Position = new Vector3(0f, h * 0.5f, 0f),
        });
        if (pillar == Left) LeftStump = stump; else RightStump = stump;
        return stump;
    }

    void Lay()
    {
        Floor = Block("BayFloor", new Vector3(12f, 0.4f, 10f), new Vector3(0f, -0.2f, 0.4f), Greybox.Walk);
        Left = Pillar("PillarL", new Vector3(-2.4f, 1.3f, 0f));
        Right = Pillar("PillarR", new Vector3(2.4f, 1.3f, 0f));
        var spanSize = new Vector3(6.2f, 0.35f, 1.4f);
        Span = new SupportSpan { Name = "Span" };
        AddChild(Span);
        Span.Position = new Vector3(0f, 2.6f + spanSize.Y * 0.5f, 0f);
        Span.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = spanSize } });
        Span.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = spanSize }, MaterialOverride = Greybox.Walk });
        Span.Arm(spanSize);

        var crateSize = new Vector3(1.15f, 1.15f, 1.15f);
        Crate = new BreakPiece { Name = "BreakCrate", Bay = this, ShardCount = Constants.BreakCrateShards, PieceSize = crateSize };
        AddChild(Crate);
        Crate.Position = new Vector3(0f, crateSize.Y * 0.5f, 2.2f);
        Crate.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = crateSize } });
        Crate.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = crateSize }, MaterialOverride = BreakTell.Mark });
    }

    BreakPiece Pillar(string name, Vector3 at)
    {
        var size = new Vector3(0.7f, 2.6f, 0.7f);
        var p = new BreakPiece { Name = name, Bay = this, ShardCount = Constants.BreakPillarShards, PieceSize = size };
        AddChild(p);
        p.Position = at;
        p.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        p.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = BreakTell.Mark });
        p.SetPhysicsProcess(false);
        return p;
    }

    StaticBody3D Block(string name, Vector3 size, Vector3 at, Material mat)
    {
        var body = new StaticBody3D { Name = name };
        AddChild(body);
        body.Position = at;
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = mat });
        return body;
    }
}
