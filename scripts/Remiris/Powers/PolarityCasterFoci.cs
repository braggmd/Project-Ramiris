using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Characters;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Field;

/// <summary>Foci (plan phase 2, 12/10): a focus held for Pyre reshapes the released fireball (Systems/Foci). It only bends
/// the Ramiri held: the cast costs what the plain fireball costs and its damage starts from the same impact. The full-bar
/// flame stream and the dual casts are untouched. Shapes: scatter (a cone of small shots), lob (an arcing bomb that bursts
/// and leaves burning ground), lance (one line through every body in it, stopped by walls), mine (set on the ground,
/// bursts when a foe walks in). A shaped cast that hits a foe is one use toward the focus's next level.</summary>
public partial class PolarityCaster
{
    /// <summary>The shape of the last focused cast ("" when none yet) and the foes it hit (lob and mine count when they burst).</summary>
    public string LastFocusShape { get; private set; } = "";
    public int LastFocusHits { get; private set; }
    public int FocusCasts { get; private set; }
    readonly List<FocusMine> _mines = new();
    public IReadOnlyList<FocusMine> Mines => _mines;

    /// <summary>Called first by the plain Pyre release; true when a focus shaped the cast (the plain fireball is skipped).</summary>
    bool FocusShape(HandState h, float potency)
    {
        var f = Foci.Equipped("pyre");
        if (f == null || _owner == null || !IsInsideTree() || !_owner.IsInsideTree()) return false;
        if (!Spend(Polarity.Thermal, potency)) return true;   // no Ramiri: nothing comes out, as with the plain cast
        CastsFired++;
        CastsByPolarity[Polarity.Thermal]++;
        FocusCasts++;
        var aim = Aim(potency, f.Range);
        // aim assist can lock the end point onto a foe off the camera's line: shape along the line to that point
        if (aim.Hit && (aim.End - aim.From).LengthSquared() > 0.01f) aim.Dir = (aim.End - aim.From).Normalized();
        float dmg = ScalePower(PyreImpactAmount(potency)) * f.Damage * Foci.LevelMult(f.Id);
        var muzzle = CircleCenter(h.Hand);
        LastCastFrom = muzzle;
        LastFocusShape = f.Shape;
        LastFocusHits = 0;
        switch (f.Shape)
        {
            case "scatter": FocusLanded(f, Scatter(f, aim, dmg, muzzle)); FocusTouchWorld(aim.Collider as Node, aim.End, aim.Normal, potency); break;
            case "lance": FocusLanded(f, Lance(f, aim, dmg, muzzle)); FocusTouchWorld(aim.Collider as Node, aim.End, aim.Normal, potency); break;
            case "lob":
            {
                var lob = new FocusLob { Caster = this, Def = f, Damage = dmg, Potency = potency, Target = aim.Hit ? aim.End : aim.From + aim.Dir * f.Range, TopLevel = true };
                World.AddChild(lob);
                lob.Launch(muzzle);
                break;
            }
            case "mine":
            {
                var at = aim.Hit && aim.Normal.Y > 0.5f ? aim.End : GroundBelow(aim.Hit ? aim.End - aim.Dir * 0.3f : aim.From + aim.Dir * Mathf.Min(6f, f.Range));
                _mines.RemoveAll(m => !IsInstanceValid(m));
                while (_mines.Count >= Mathf.Max(1, f.Count)) { var old = _mines[0]; _mines.RemoveAt(0); old.QueueFree(); }
                var mine = new FocusMine { Caster = this, Def = f, Damage = dmg, TopLevel = true };
                World.AddChild(mine);
                mine.GlobalPosition = at;
                _mines.Add(mine);
                break;
            }
        }
        OnCast?.Invoke(Polarity.Thermal, potency, aim.End, aim.Normal, aim.Hit);
        LastHand = h.Hand;
        return true;
    }

    /// <summary>A shaped cast landed (now, or when a lob or a mine bursts).</summary>
    internal void FocusLanded(Foci.Def f, int hits)
    {
        LastFocusHits = hits;
        if (hits <= 0) return;
        if (Foci.Used(f.Id)) (_owner as PlayerController)?.Post($"{f.Name} reached level {Foci.Level(f.Id)}.");
    }

    Vector3 GroundBelow(Vector3 p)
    {
        var q = PhysicsRayQueryParameters3D.Create(p + Vector3.Up * 1.5f, p + Vector3.Down * 6f);
        q.Exclude = new Godot.Collections.Array<Rid> { _owner.GetRid() };
        var hit = _owner.GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count > 0 ? (Vector3)hit["position"] : p;
    }

    /// <summary>Hurts one body if it is a foe (not the caster, not an ally). True when it took the hit.</summary>
    internal bool FocusHurt(Node body, float dmg)
    {
        if (body == null || body == _owner || !IsInstanceValid(body)) return false;
        var host = StatusHost.FindOn(body);
        if (host != null && host.IsAlly) return false;
        var hp = host != null ? HealthComponent.FindOn(host.Body) : HealthComponent.FindOn(body);
        if (hp == null || hp.IsDead) return false;
        hp.Damage(dmg, _owner);
        if (host != null)
        {
            host.Apply(StatusIds.HeatWrite, Steps(0.4f));
            if (host.Profile.Flammable) host.Apply(StatusIds.HeatWrite);
        }
        return true;
    }

    /// <summary>Every foe body whose chest is within <paramref name="r"/> of <paramref name="at"/>.</summary>
    internal List<Node3D> FociFoesNear(Vector3 at, float r)
    {
        var list = new List<Node3D>();
        foreach (var h in StatusHost.All.ToArray())
        {
            if (!IsInstanceValid(h) || h.Body == null || h.Body == _owner || h.IsAlly) continue;
            if (HealthComponent.FindOn(h.Body) is not { IsDead: false }) continue;
            if ((h.Body.GlobalPosition + Vector3.Up * 0.9f).DistanceTo(at) <= r || h.Body.GlobalPosition.DistanceTo(at) <= r) list.Add(h.Body);
        }
        return list;
    }

    internal Node WorldNode => World;

    /// <summary>A shaped cast still does what the plain fireball does to the world where it lands on something that is not a
    /// foe: lights sconces and fuses, breaks lamps, burns rope (puzzles keep working with any focus held). Foes are left to
    /// the shape's own damage.</summary>
    internal void FocusTouchWorld(Node collider, Vector3 at, Vector3 normal, float potency)
    {
        if (collider == null || !IsInstanceValid(collider) || !IsInsideTree()) return;
        var host = StatusHost.FindOn(collider);
        if (host != null && !host.IsAlly && HealthComponent.FindOn(host.Body) is { IsDead: false }) return;
        if (HealthComponent.FindOn(collider) is { IsDead: false }) return;
        if (Remiris.AI.BreakableLamp.HitCollider(collider, GetTree(), "power")) LampBreaks++;
        DeliverFireball(new PyreShot { Charge = potency, Bar = potency, Point = at, OwnerBody = _owner, Source = this }, collider, normal);
    }

    // ---------------------------------------------------------------- scatter
    int Scatter(Foci.Def f, Ctx aim, float dmg, Vector3 muzzle)
    {
        int n = Mathf.Max(1, f.Count);
        float each = dmg / n;
        var space = _owner.GetWorld3D().DirectSpaceState;
        var right = aim.Dir.Cross(Vector3.Up); right = right.LengthSquared() > 1e-4f ? right.Normalized() : Vector3.Right;
        var up = right.Cross(aim.Dir).Normalized();
        var struck = new HashSet<Node>();
        for (int i = 0; i < n; i++)
        {
            // a fixed fan: the centre shot, then a ring at the spread angle (readable, no luck in it)
            float ang = i == 0 ? 0f : Mathf.DegToRad(f.Spread);
            float around = i == 0 ? 0f : (i - 1) * Mathf.Tau / (n - 1);
            var dir = (aim.Dir * Mathf.Cos(ang) + (right * Mathf.Cos(around) + up * Mathf.Sin(around) * 0.5f) * Mathf.Sin(ang)).Normalized();
            var q = PhysicsRayQueryParameters3D.Create(aim.From, aim.From + dir * f.Range);
            q.Exclude = new Godot.Collections.Array<Rid> { _owner.GetRid() };
            var hit = space.IntersectRay(q);
            var end = hit.Count > 0 ? (Vector3)hit["position"] : aim.From + dir * f.Range;
            if (hit.Count > 0 && hit["collider"].AsGodotObject() is Node body && FocusHurt(body, each)) struck.Add(StatusHost.FindOn(body)?.Body ?? body);
            var ember = new PyreShot { Charge = 0.15f, Bar = 0.15f, VisualOnly = true, OwnerBody = _owner, Velocity = (end - muzzle).Normalized() * Constants.PyreFireballSpeed * 1.2f, Range = muzzle.DistanceTo(end), TopLevel = true, Point = end };
            World.AddChild(ember);
            ember.GlobalPosition = muzzle + dir * 0.3f;
        }
        LastComboName = f.Name;
        return struck.Count;
    }

    // ---------------------------------------------------------------- lance
    int Lance(Foci.Def f, Ctx aim, float dmg, Vector3 muzzle)
    {
        var space = _owner.GetWorld3D().DirectSpaceState;
        var ex = new Godot.Collections.Array<Rid> { _owner.GetRid() };
        var end = aim.From + aim.Dir * f.Range;
        // walk the line: bodies with health are passed through, the first solid without health stops it
        for (int k = 0; k < 8; k++)
        {
            var q = PhysicsRayQueryParameters3D.Create(aim.From, aim.From + aim.Dir * f.Range);
            q.Exclude = ex;
            var hit = space.IntersectRay(q);
            if (hit.Count == 0) break;
            var col = hit["collider"].AsGodotObject();
            if (col is Node n && (HealthComponent.FindOn(n) != null || StatusHost.FindOn(n) != null) && col is CollisionObject3D co) { ex.Add(co.GetRid()); continue; }
            end = (Vector3)hit["position"];
            break;
        }
        var struck = 0;
        foreach (var h in StatusHost.All.ToArray())
        {
            if (!IsInstanceValid(h) || h.Body == null || h.Body == _owner || h.IsAlly) continue;
            var chest = h.Body.GlobalPosition + Vector3.Up * 0.9f;
            if (DistanceToSegment(chest, aim.From, end) > 0.9f) continue;
            if (FocusHurt(h.Body, dmg)) struck++;
        }
        var beam = new MeshInstance3D { Name = "FocusLance", Mesh = new BoxMesh { Size = Vector3.One }, MaterialOverride = PolarityFx.Glow(PolarityVisuals.Color(Polarity.Thermal), 2.2f, 0.95f), TopLevel = true, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        World.AddChild(beam);
        OrientSegment(beam, muzzle, end, 0.22f);
        beam.CreateTween().TweenProperty(beam, "scale", new Vector3(0.05f, 0.05f, beam.Scale.Z), 0.25f).Finished += beam.QueueFree;
        LastComboName = f.Name;
        return struck;
    }
}

/// <summary>A lob focus's bomb: a heavy arc to the aim point, a burst on landing, burning ground after.</summary>
public partial class FocusLob : Node3D
{
    public PolarityCaster Caster;
    public Foci.Def Def;
    public float Damage;
    public Vector3 Target;
    public float Potency;
    public Vector3 Velocity;
    Node _landedOn;
    Vector3 _landNormal = Vector3.Up;
    public bool Burst { get; private set; }
    float _life;

    public void Launch(Vector3 from)
    {
        GlobalPosition = from;
        float dist = (Target - from).Length();
        float t = Mathf.Clamp(dist / 12f, 0.45f, 1.3f);
        Velocity = (Target - from) / t + Vector3.Up * (0.5f * Constants.Gravity * t);
        AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.3f, Height = 0.6f }, MaterialOverride = PolarityFx.Glow(PolarityVisuals.Color(Polarity.Thermal), 2.4f, 0.95f) });
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        _life += d;
        Velocity += Vector3.Down * Constants.Gravity * d;
        var to = GlobalPosition + Velocity * d;
        var q = PhysicsRayQueryParameters3D.Create(GlobalPosition, to);
        if (Caster?.OwnerBody is { } ob) q.Exclude = new Godot.Collections.Array<Rid> { ob.GetRid() };
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(q);
        if (hit.Count > 0 || _life > 4f)
        {
            GlobalPosition = hit.Count > 0 ? (Vector3)hit["position"] : to;
            if (hit.Count > 0) { _landedOn = hit["collider"].AsGodotObject() as Node; _landNormal = (Vector3)hit["normal"]; }
            Explode(); return;
        }
        GlobalPosition = to;
    }

    void Explode()
    {
        if (Burst) return;
        Burst = true;
        int hits = 0;
        float r = Def.Radius * (1f + 0.05f * (Foci.Level(Def.Id) - 1));
        if (Caster != null && IsInstanceValid(Caster))
        {
            foreach (var b in Caster.FociFoesNear(GlobalPosition, r)) if (Caster.FocusHurt(b, Damage)) hits++;
            Caster.FocusTouchWorld(_landedOn, GlobalPosition, _landNormal, Potency);
            var patch = HeatWave.Spawn(Caster.WorldNode, GlobalPosition, Constants.PyreGroundRadius);
            patch.Life = Constants.PyreGroundSeconds;
            PolarityFx.Burst(Caster.WorldNode, GlobalPosition, Polarity.Thermal, false, 1.4f);
            Caster.FocusLanded(Def, hits);
        }
        QueueFree();
    }
}

/// <summary>A mine focus's snare: arms after a moment, bursts when a foe comes into its ring, goes out after a while.</summary>
public partial class FocusMine : Node3D
{
    public const float ArmSeconds = 0.6f;    // PROTOTYPE
    public const float LifeSeconds = 25f;    // PROTOTYPE
    public PolarityCaster Caster;
    public Foci.Def Def;
    public float Damage;
    public bool Burst { get; private set; }
    public float Age { get; private set; }

    public override void _Ready()
    {
        var ring = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 0.35f, OuterRadius = 0.5f }, MaterialOverride = PolarityFx.Glow(new Color("#3A2A22"), 0.6f, 1f) };
        AddChild(ring);
        ring.Position = Vector3.Up * 0.05f;
        var ember = new MeshInstance3D { Name = "Ember", Mesh = new SphereMesh { Radius = 0.12f, Height = 0.24f }, MaterialOverride = PolarityFx.Glow(PolarityVisuals.Color(Polarity.Thermal), 2.2f, 1f) };
        AddChild(ember);
        ember.Position = Vector3.Up * 0.12f;
    }

    public override void _PhysicsProcess(double delta)
    {
        Age += (float)delta;
        if (Age > LifeSeconds || Caster == null || !IsInstanceValid(Caster)) { QueueFree(); return; }
        if (Age < ArmSeconds) return;
        if (Caster.FociFoesNear(GlobalPosition, Def.Radius * 0.8f).Count > 0) Explode();
    }

    public void Explode()
    {
        if (Burst) return;
        Burst = true;
        int hits = 0;
        foreach (var b in Caster.FociFoesNear(GlobalPosition, Def.Radius)) if (Caster.FocusHurt(b, Damage)) hits++;
        var patch = HeatWave.Spawn(Caster.WorldNode, GlobalPosition, Constants.PyreGroundRadius);
        patch.Life = Constants.PyreGroundSeconds;
        PolarityFx.Burst(Caster.WorldNode, GlobalPosition, Polarity.Thermal, false, 1.6f);
        Caster.FocusLanded(Def, hits);
        QueueFree();
    }
}
