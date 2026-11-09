using Godot;
using Remiris.Characters;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Field;

/// <summary>Metal that Volt can pull. Weapons, armor, and metal props carry one of these.</summary>
public partial class Magnetic : Node3D
{
    public static readonly System.Collections.Generic.List<Magnetic> All = new();
    public bool Captured;
    public bool Armor;
    public bool Weapon;
    public TrainingDummy GearBody;
    public float CapturedAge;
    public Node3D Subject => GetParent() as Node3D;
    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);

    public static Magnetic Mark(Node3D body, bool armor = false, bool weapon = false)
    {
        var mark = new Magnetic { Name = "Magnetic", Armor = armor, Weapon = weapon };
        body.AddChild(mark);
        return mark;
    }

    public static Magnetic Find(Node3D body)
    {
        if (body == null || !GodotObject.IsInstanceValid(body)) return null;
        return body.GetNodeOrNull<Magnetic>("Magnetic");
    }
}

/// <summary>Volt embodiment halts a projectile that reaches the player.</summary>
public static class VoltField
{
    public static bool Halt(Node3D shot, Vector3 at, Node owner)
    {
        var tree = shot.GetTree();
        if (tree == null) return false;
        foreach (var n in tree.GetNodesInGroup("player"))
        {
            if (n is not PlayerController player || owner == player || !player.Embodied.StopsProjectiles) continue;
            float radius = LiveTuning.Get("volt.embody_radius", Constants.VoltEmbodyRadius);
            if (at.DistanceTo(player.GlobalPosition + Vector3.Up * 1.1f) > radius) continue;
            player.Caster?.NoteDeflect();
            return true;
        }
        return false;
    }
}

/// <summary>The rail ball. Pierce count is the number of metal pieces that were compressed into it.</summary>
public partial class RailShot : Node3D
{
    public Vector3 Velocity;
    public float Damage;
    public int Pierce = 1;
    public Node OwnerBody;
    public bool VisualOnly;
    public float Range = Constants.VoltRailRange;
    public int Hits { get; private set; }
    float _travel;

    public override void _Ready()
    {
        AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.16f + 0.05f * Pierce, Height = 0.32f + 0.1f * Pierce },
            MaterialOverride = PolarityFx.Glow(PolarityVisuals.Color(Polarity.Electrostatic), 2.6f, 0.95f),
        });
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        if (VoltField.Halt(this, GlobalPosition, OwnerBody)) { QueueFree(); return; }
        var step = Velocity * d;
        var to = GlobalPosition + step;
        var space = GetWorld3D()?.DirectSpaceState;
        if (space == null) { QueueFree(); return; }
        var q = PhysicsRayQueryParameters3D.Create(GlobalPosition, to);
        if (OwnerBody is CollisionObject3D body) q.Exclude = new Godot.Collections.Array<Rid> { body.GetRid() };
        var hit = space.IntersectRay(q);
        if (!VisualOnly && hit.Count > 0 && Hits < Pierce)
        {
            var collider = hit["collider"].AsGodotObject() as Node;
            var hp = HealthComponent.FindOn(collider);
            var host = StatusHost.FindOn(collider);
            if (hp != null && !hp.IsDead && host?.IsAlly != true)
            {
                hp.Damage(Damage, OwnerBody);
                Hits++;
            }
            if (Hits >= Pierce) { QueueFree(); return; }
        }
        if (VisualOnly && hit.Count > 0) { QueueFree(); return; }
        GlobalPosition = to;
        _travel += step.Length();
        if (_travel >= Range || Hits >= Pierce) QueueFree();
    }
}
