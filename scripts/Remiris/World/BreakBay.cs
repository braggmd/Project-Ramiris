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

/// <summary>Hard cap on colliding shards. Extra pieces are not given a body. Sleeping rubble stays a box, then freezes.</summary>
public static class BreakDebris
{
    public static int LiveColliding { get; private set; }
    public static int Spawned { get; private set; }
    public static int Rejected { get; private set; }
    static readonly List<RigidBody3D> Live = new();

    public static void Clear()
    {
        foreach (var b in Live.ToArray())
            if (GodotObject.IsInstanceValid(b)) b.QueueFree();
        Live.Clear();
        LiveColliding = 0;
        Spawned = 0;
        Rejected = 0;
    }

    public static RigidBody3D Spawn(Node parent, Vector3 size, Vector3 at, Vector3 impulse, Material mat)
    {
        Spawned++;
        if (LiveColliding >= Constants.BreakShardCap) { Rejected++; return null; }
        var body = new RigidBody3D
        {
            Name = "Shard",
            Mass = 8f,
            CanSleep = true,
            ContinuousCd = true,
            LinearDamp = 0.4f,
            AngularDamp = 0.6f,
        };
        parent.AddChild(body);
        body.GlobalPosition = at;
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = mat });
        if (impulse.LengthSquared() > 0.01f) body.ApplyCentralImpulse(impulse);
        Live.Add(body);
        LiveColliding = Live.Count;
        body.TreeExiting += () => { Live.Remove(body); LiveColliding = Live.Count; };
        return body;
    }

    public static void Settle()
    {
        foreach (var b in Live)
        {
            if (!GodotObject.IsInstanceValid(b) || b.Freeze) continue;
            if (b.Sleeping) b.Freeze = true;
        }
    }
}

/// <summary>Authored solid prop. Stays one mesh until a legal hit, then the prepared shards.</summary>
public partial class BreakPiece : StaticBody3D
{
    public bool Broken { get; private set; }
    public BreakBay Bay;
    public int ShardCount = Constants.BreakCrateShards;
    public Vector3 PieceSize = Vector3.One;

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
        CollisionLayer = 0;
        CollisionMask = 0;
        foreach (var c in GetChildren())
            if (c is Node3D d) d.Visible = false;
        var parent = GetParent() ?? this;
        var mat = BreakTell.Shard;
        var step = PieceSize / 2f;
        int n = Mathf.Max(1, ShardCount);
        for (int i = 0; i < n; i++)
        {
            var jitter = new Vector3((i % 3 - 1) * step.X * 0.45f, (i % 2) * 0.15f, ((i / 3) - 1) * step.Z * 0.45f);
            var kick = push.LengthSquared() > 0.01f ? push.Normalized() * (40f + i * 6f) : new Vector3((i - n / 2) * 12f, 30f, 8f);
            BreakDebris.Spawn(parent, step, GlobalPosition + jitter, kick + Vector3.Up * 20f, mat);
        }
        Bay?.SupportFailed(this);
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
        foreach (var c in GetChildren())
            if (c is MeshInstance3D m) m.MaterialOverride = Greybox.Flat(new Color("2A2A2A"));
        if (Knocked) RotateZ(0.4f);
    }
}

/// <summary>The beam. Hits do not break it. One support: sag, still static. None: telegraph, then one dynamic body.</summary>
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

    public void SetSupports(int n)
    {
        Supports = n;
        if (!_homeSet) _home = GlobalPosition;
        if (n >= 2 || Released) return;
        Sagging = true;
        if (n == 1)
        {
            SagTo(Constants.BreakSag);
            Standable = true;
            return;
        }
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
            CrushScan();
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
        {
            if (c is CollisionShape3D col) col.Disabled = true;
            if (c is MeshInstance3D mesh) mesh.MaterialOverride = Greybox.Climb();
        }
        var body = new RigidBody3D
        {
            Name = "SpanBody",
            Mass = 180f,
            ContinuousCd = true,
            CanSleep = true,
        };
        GetParent().AddChild(body);
        body.GlobalPosition = pos;
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = Size } });
        Body = body;
    }

    void CrushScan()
    {
        if (Body == null || !GodotObject.IsInstanceValid(Body)) return;
        var space = Body.GetWorld3D()?.DirectSpaceState;
        if (space == null) return;
        var q = new PhysicsShapeQueryParameters3D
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

/// <summary>Side bay off the Feel Yard dummy. Two pillars, a span, a crush stand-in, and one swap-break crate.
/// The course line is not a child of this node.</summary>
public partial class BreakBay : Node3D
{
    public static BreakBay Live { get; private set; }
    public BreakPiece Left { get; private set; }
    public BreakPiece Right { get; private set; }
    public BreakPiece Crate { get; private set; }
    public SupportSpan Span { get; private set; }
    public CrushStand Stand { get; private set; }
    public StaticBody3D Floor { get; private set; }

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
        Span?.SetSupports(n);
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

        Stand = new CrushStand { Name = "CrushStand", Class = MassClass.Heavy };
        AddChild(Stand);
        var standSize = new Vector3(0.9f, 0.9f, 0.9f);
        Stand.Position = new Vector3(0f, standSize.Y * 0.5f, 0.55f);
        Stand.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = standSize } });
        Stand.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = standSize }, MaterialOverride = Greybox.Flat(new Color("C4B49A")) });

        var crateSize = new Vector3(1.15f, 1.15f, 1.15f);
        Crate = new BreakPiece { Name = "BreakCrate", Bay = this, ShardCount = Constants.BreakCrateShards, PieceSize = crateSize };
        AddChild(Crate);
        Crate.Position = new Vector3(0f, crateSize.Y * 0.5f, 2.6f);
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
