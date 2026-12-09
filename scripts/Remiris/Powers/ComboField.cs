using Godot;
using Remiris.Shared;

namespace Remiris.Field;

/// <summary>
/// v5.1 Gravitic pair combo (PolarityCaster.ComboCollapse). Two timed phases at one point:
///   Draw first  (Oriid): a strong well pulls everything in for PullTime, then an explosive outward blast.
///   Thrum first (GW proposal): the blast fires at once, then a well drags everything back in for PullTime x1.5.
/// Numbers PROTOTYPE (Constants "v5.1 pair combos").
/// </summary>
public partial class ComboField : Node3D
{
    public bool DrawFirst = true;
    public float Radius = 5f, PullTime = 0.8f, Push = 10f, Damage = 10f;
    public PolarityCaster Caster;

    public float Age { get; private set; }
    public bool Blasted { get; private set; }
    public float BlastAge { get; private set; } = -1f;
    public int BlastBodies { get; private set; }
    public FieldZone Well { get; private set; }
    bool _wellSpawned;

    public override void _Ready()
    {
        if (DrawFirst) SpawnWell(PullTime);
        else DoBlast();
    }

    void SpawnWell(float life)
    {
        _wellSpawned = true;
        Well = new FieldZone { Kind = FieldZoneKind.GravityWell, MuOverPi = 0.95f, Radius = Radius, Lifetime = life, Owner3D = Caster?.OwnerBody, TopLevel = true };
        Well.Position = GlobalPosition;
        GetParent().AddChild(Well);
    }

    void DoBlast()
    {
        Blasted = true; BlastAge = Age;
        var world = GetParent();
        PolarityFx.Burst(world, GlobalPosition, Polarity.Resonant, false, 1.6f);
        PolarityFx.Ripples(world, GlobalPosition, PolarityVisuals.Color(Polarity.Resonant), Radius, 4, 0.08f);
        var ring = PolarityFx.Ring(world, GlobalPosition, PolarityVisuals.Color(Polarity.Gravitational), Radius, 0.6f);
        ring.RotationDegrees = new Vector3(90, 0, 0);
        BlastBodies = Caster?.ComboBlast(GlobalPosition, Radius, Push, Damage) ?? 0;
    }

    public override void _PhysicsProcess(double delta)
    {
        Age += (float)delta;
        if (DrawFirst)
        {
            if (!Blasted && Age >= PullTime) DoBlast();
            if (Blasted && Age >= PullTime + 0.8f) QueueFree();
        }
        else
        {
            if (!_wellSpawned && Age >= 0.15f) SpawnWell(PullTime * 1.5f);
            if (Age >= 0.15f + PullTime * 1.5f + 0.2f) QueueFree();
        }
    }
}
