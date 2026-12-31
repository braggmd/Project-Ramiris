using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Levels;

/// <summary>12/31: a street built for one short piece of story, far from the city (PorterLane.cs, FifthCart.cs). A line of points
/// is the middle of the street; houses and yard walls close both sides of it, whatever way it bends. Local axes: it starts going -z.</summary>
public abstract partial class BackStreet : Node3D
{
    public bool Live { get; protected set; }
    public bool Won { get; protected set; }
    public float Seconds { get; protected set; }
    public Func<string, Vector3, string, EnemyAI> SpawnFoe;
    public Action<string> Tell, Prompt;
    public bool DebugUse;
    protected PlayerController _p; protected Vector3[] _way; protected float _half;
    bool _useWas; protected bool UsePressed, UseHeld;

    public Vector3 W(Vector3 l) => ToGlobal(l);
    public Vector3 L(Node3D n) => ToLocal(n.GlobalPosition);
    protected Vector3 Me => L(_p);
    protected static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    protected static bool Up(EnemyAI e) => e != null && IsInstanceValid(e) && !e.Health.IsDead;

    public float Length => Enumerable.Range(1, _way.Length - 1).Sum(i => _way[i].DistanceTo(_way[i - 1]));
    /// <summary>The spot this far along the street.</summary>
    public Vector3 Along(float s)
    {
        for (int i = 1; i < _way.Length; i++) { float n = _way[i].DistanceTo(_way[i - 1]); if (s <= n || i == _way.Length - 1) return _way[i - 1].Lerp(_way[i], Mathf.Clamp(s / n, 0f, 1f)); s -= n; }
        return _way[^1];
    }
    public Vector3 Heading(float s) { for (int i = 1; i < _way.Length; i++) { float n = _way[i].DistanceTo(_way[i - 1]); if (s < n || i == _way.Length - 1) return (_way[i] - _way[i - 1]).Normalized(); s -= n; } return Vector3.Forward; }
    /// <summary>How far along the street a spot is.</summary>
    public float On(Vector3 l)
    {
        float best = 1e9f, at = 0f, run = 0f; l.Y = 0f;
        for (int i = 1; i < _way.Length; i++)
        {
            var a = _way[i - 1]; var d = _way[i] - a; float n = d.Length(), t = Mathf.Clamp((l - a).Dot(d) / (n * n), 0f, 1f), off = l.DistanceTo(a + d * t);
            if (off < best - 0.01f) { best = off; at = run + n * t; }
            run += n;
        }
        return at;
    }
    /// <summary>A spot beside the middle line: + is the right hand of somebody walking along.</summary>
    public Vector3 Beside(float s, float side) { var h = Heading(s); return Along(s) + new Vector3(-h.Z, 0f, h.X) * side; }

    // ------------------------------------------------------------------ building
    protected StaticBody3D Solid(string name, Vector3 size, Vector3 at, Material m, float yaw = 0f)
    {
        var b = new StaticBody3D { Name = name, Position = at, Rotation = new(0f, yaw, 0f) }; AddChild(b); b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        if (m != null) b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = m } });
        return b;
    }
    Rect2 Lane(int i, float wide) { var a = _way[i - 1]; var b = _way[i]; return new Rect2(Mathf.Min(a.X, b.X) - wide, Mathf.Min(a.Z, b.Z) - wide, Mathf.Abs(a.X - b.X) + wide * 2f, Mathf.Abs(a.Z - b.Z) + wide * 2f); }

    /// <summary>Paving, houses and the walls between them. The style is the district's own (Art/BlockLook.cs).</summary>
    protected void Street(string district, int seed, Vector3[] way, float half)
    {
        _way = way; _half = half;
        var style = BlockLook.Of(district); var m = new Mason(seed);
        float x0 = way.Min(p => p.X) - 16f, x1 = way.Max(p => p.X) + 16f, z0 = way.Min(p => p.Z) - 16f, z1 = way.Max(p => p.Z) + 16f;
        Solid("Ground", new(x1 - x0, 1f, z1 - z0), new((x0 + x1) * 0.5f, -0.5f, (z0 + z1) * 0.5f), Mason.Wall(new Color(style.Pave), Pat.Setts));
        var lanes = Enumerable.Range(1, way.Length - 1).Select(i => Lane(i, half)).ToList(); bool Free(Rect2 r) => !lanes.Any(l => l.Intersects(r));
        var built = new List<Rect2>(); int no = seed;
        // houses, facing the street
        for (int i = 1; i < way.Length; i++)
        {
            var d = (way[i] - way[i - 1]); float n = d.Length(); d /= n; var right = new Vector3(-d.Z, 0f, d.X);
            foreach (float side in new[] { -1f, 1f })
                for (float s = -half; s < n + half; s += 0.5f)
                {
                    var at = way[i - 1] + d * s + right * side * (half + 0.12f + 4.5f); bool ns = Mathf.Abs(d.Z) > 0.5f; var size = ns ? new Vector2(9f, 10f) : new Vector2(10f, 9f);
                    var r = new Rect2(at.X - size.X * 0.5f, at.Z - size.Y * 0.5f, size.X, size.Y); if (!Free(r.Grow(0.05f)) || built.Any(b => b.Grow(-0.02f).Intersects(r))) continue;
                    built.Add(r); no += 50; float tall = BlockLook.Tall(style, no); var face = -right * side; float yaw = Mathf.Atan2(face.X, face.Z);
                    m.Frame(at, yaw, () => BlockLook.House(m, style, no, tall)); Solid("House", new(10f, tall, 9f), at + Vector3.Up * tall * 0.5f, null, yaw);
                    if (district == "lumen_ring") for (int q = 0; q <= 3; q++) Solid("Pillar", new(0.5f, 3f, 0.55f), at + new Basis(Vector3.Up, yaw) * new Vector3(-4.75f + 9.5f * q / 3f, 1.5f, 5.45f), null, yaw);   // the arcade's (BlockLook.Signature)
                }
        }
        // the yard walls that close what is left: along every edge of the street that is not another piece of it
        var wall = Mason.Wall(new Color(style.Low).Darkened(0.1f), Pat.Ashlar); const float h = 4.2f, step = 0.5f;
        foreach (var l in lanes)
            for (int q = 0; q < 4; q++)
            {
                bool alongX = q < 2; float run = alongX ? l.Size.X : l.Size.Y, from = -1f;
                for (float t = 0f; t <= run + 0.01f; t += step)
                {
                    float c = t + step * 0.5f, o = 0.2f; var p = q switch { 0 => new Vector2(l.Position.X + c, l.Position.Y - o), 1 => new(l.Position.X + c, l.End.Y + o), 2 => new(l.Position.X - o, l.Position.Y + c), _ => new(l.End.X + o, l.Position.Y + c) };
                    bool open = c < run && !lanes.Any(k => k.HasPoint(p)); if (open && from < 0f) from = t; if (open || from < 0f) continue;
                    float mid = (from + t) * 0.5f, len = t - from; from = -1f;
                    var at = q switch { 0 => new Vector3(l.Position.X + mid, 0f, l.Position.Y - 0.25f), 1 => new(l.Position.X + mid, 0f, l.End.Y + 0.25f), 2 => new(l.Position.X - 0.25f, 0f, l.Position.Y + mid), _ => new(l.End.X + 0.25f, 0f, l.Position.Y + mid) };
                    Solid("YardWall", alongX ? new(len + 0.5f, h, 0.24f) : new(0.24f, h, len + 0.5f), at + Vector3.Up * h * 0.5f, wall);
                }
            }
        m.Build(this);
    }

    /// <summary>A stack of crates to stand or crouch behind. High = a grown person can stand behind it.</summary>
    protected void Stack(Vector3 at, float yaw, bool high, int seed)
    {
        float h = high ? 2.1f : 1.12f; var m = new Mason(seed); var wood = new Color("#7A5C3C"); var body = Solid("Stack", new(1.7f, h, 1.2f), at + Vector3.Up * h * 0.5f, null, yaw); body.AddToGroup("cover");
        void Crate(Vector3 a, float s, float turn) => m.Frame(a, turn, () => { m.Box(Vector3.One * s * 0.94f, Vector3.Up * s * 0.5f, wood, Pat.Planks, 0.75f); foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) m.Box(new(s * 0.1f, s, s * 0.1f), new(x * s * 0.46f, s * 0.5f, z * s * 0.46f), wood.Darkened(0.25f)); foreach (float y in new[] { 0.05f, 0.95f }) m.Box(new(s, s * 0.09f, s), new(0f, s * y, 0f), wood.Darkened(0.2f)); });
        m.Frame(at, yaw, () =>
        {
            Crate(new(-0.42f, 0f, 0f), 0.84f, 0.06f); Crate(new(0.44f, 0f, 0.05f), 0.8f, -0.1f); Crate(new(-0.05f, 0.83f, 0f), high ? 0.72f : 0.3f, 0.2f); if (high) { Crate(new(0.02f, 1.55f, 0.02f), 0.56f, -0.25f); Crate(new(0.6f, 0.8f, -0.1f), 0.42f, 0.5f); }
            else m.Ball(new(0.36f, 0.18f, 0.3f), new(0.48f, 0.94f, 0f), new Color("#C4B08A"), rough: 0.06f);
        });
        m.Build(this, 90f);
    }

    protected void Lamp(Vector3 at, float energy = 2.2f)
    {
        var m = new Mason(7); var iron = new Color("#26282D"); m.Frame(at, 0f, () => { m.Drum(0.14f, 0.09f, 0.5f, Vector3.Zero, iron, Pat.Metal, 8); m.Drum(0.06f, 0.05f, 2.5f, Vector3.Up * 0.5f, iron, Pat.Metal, 6); m.Box(new(0.34f, 0.06f, 0.34f), new(0f, 3.02f, 0f), iron); m.Box(new(0.4f, 0.08f, 0.4f), new(0f, 3.48f, 0f), iron); m.Lamp(new(0.24f, 0.36f, 0.24f), new(0f, 3.24f, 0f), new Color("#FFC777")); });
        m.Build(this, 160f); Solid("LampPost", new(0.24f, 3f, 0.24f), at + Vector3.Up * 1.5f, null);
        AddChild(new OmniLight3D { Position = at + Vector3.Up * 3.1f, LightColor = new Color("#FFC27A"), LightEnergy = energy, OmniRange = 13f, OmniAttenuation = 0.9f });
    }

    // ------------------------------------------------------------------ who sees and hears what
    /// <summary>Nothing solid between these eyes and the player's middle.</summary>
    protected bool Clear(EnemyAI e)
    {
        using var ray = PhysicsRayQueryParameters3D.Create(e.Eye, _p.SensePoint, 1); ray.Exclude = new Godot.Collections.Array<Rid> { e.GetRid(), _p.GetRid() };
        return !_p.Hidden && GetWorld3D().DirectSpaceState.IntersectRay(ray).Count == 0;
    }
    /// <summary>The player is in front of it, inside this reach, and nothing hides them.</summary>
    protected bool Sees(EnemyAI e, float reach, float cosine = 0.35f)
    {
        var to = (_p.GlobalPosition - e.GlobalPosition) with { Y = 0f }; if (to.Length() > reach) return false;
        return (to.Length() < 0.6f || e.Forward.Dot(to.Normalized()) > cosine) && Clear(e);
    }
    protected bool Hears(EnemyAI e, float mult = 1f) => _p.GlobalPosition.DistanceTo(e.GlobalPosition) < _p.NoiseRadius * mult;

    protected EnemyAI Foe(string def, Vector3 at, float yaw, string tag)
    {
        var e = SpawnFoe != null ? SpawnFoe(def, W(at + Vector3.Up * 0.05f), tag) : EnemyAI.Spawn(this, def, W(at + Vector3.Up * 0.05f), yaw, null, tag);
        e.Target = _p; e.SetYawForTest(yaw); return e;
    }
    protected static float YawOf(Vector3 h) => Mathf.Atan2(-h.X, -h.Z);
    /// <summary>It keeps to the job in hand and sees only what this street's rules let it see.</summary>
    protected static void Mind(EnemyAI e) { e.Enter(AiState.Idle); e.Sense.Reset(); e.Blind = true; }
    protected void Wake(EnemyAI e)
    {
        if (!Up(e)) return;
        e.DropErrand(); e.Freeze_(false); e.Blind = false; e.Sense.Awareness = 1f; e.Sense.LastKnown = _p.GlobalPosition; e.Sense.HasLastKnown = true; e.Sense.SinceSeen = 0f; if (!e.Hunting && e.State is not (AiState.Stunned or AiState.Staggered)) e.Enter(AiState.Chase);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_p == null || !IsInstanceValid(_p) || !Live || Won || _p.CutsceneLock) return;
        float d = (float)delta; Seconds += d; UseHeld = DebugUse || Input.IsActionPressed(InputActions.Use); UsePressed = UseHeld && !_useWas; _useWas = UseHeld;
        Tick(d);
    }
    protected abstract void Tick(float d);
    public abstract void DebugSettle();
}
