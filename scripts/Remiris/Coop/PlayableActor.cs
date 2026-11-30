using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;

namespace Remiris.Coop;

public enum ActorSlot { P1, P2 }
public enum ControllerKind { Human, AI }

/// <summary>A body a person can play. P2 may be the companion or a character of their own. Not a camera and not a device.</summary>
public interface IPlayableActor : IStealthTarget
{
    ActorSlot Slot { get; }
    ControllerKind Control { get; }
    /// <summary>In the world and still a legal target. A dead body is not.</summary>
    bool ValidTarget { get; }
}

public static class PlayableRoster
{
    static readonly List<IPlayableActor> _all = new();
    public static IReadOnlyList<IPlayableActor> All => _all;

    public static void Register(IPlayableActor actor)
    {
        if (actor == null || _all.Contains(actor)) return;
        _all.Add(actor);
    }

    public static void Unregister(IPlayableActor actor) => _all.Remove(actor);

    /// <summary>Nearest registered body that is still a target. Null when nobody is registered.</summary>
    public static IPlayableActor Nearest(Vector3 from)
    {
        IPlayableActor best = null;
        float bestD = float.MaxValue;
        foreach (var a in _all)
        {
            if (a == null || a.Body == null || !GodotObject.IsInstanceValid(a.Body) || !a.ValidTarget) continue;
            float d = Flat(a.Body.GlobalPosition - from).LengthSquared();
            if (d < bestD) { bestD = d; best = a; }
        }
        return best;
    }

    static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);
}

/// <summary>The companion. A human in this slot locks the romance with P1. The flag is data only.</summary>
public partial class CompanionActor : Node3D, IPlayableActor
{
    public ActorSlot Slot => ActorSlot.P2;
    public ControllerKind Control { get; set; } = ControllerKind.AI;
    public bool Alive { get; set; } = true;
    public bool RomanceWithP1Locked => Control == ControllerKind.Human;
    public bool ValidTarget => IsInsideTree() && Alive;
    public Node3D Body => this;
    public Vector3 SensePoint => GlobalPosition + Vector3.Up * 1.1f;
    public float NoiseRadius => 0f;
    public bool Hidden => false;
    public bool Catchable => true;
    public override void _EnterTree() => PlayableRoster.Register(this);
    public override void _ExitTree() => PlayableRoster.Unregister(this);
    public void DragOut(Vector3 from) { }
    public void TakeHit(float damage, Vector3 knockback, Node source) { }
}

/// <summary>P2's own character. Not the companion, so the romance flag does not apply.</summary>
public partial class GuestActor : Node3D, IPlayableActor
{
    public ActorSlot Slot => ActorSlot.P2;
    public ControllerKind Control { get; set; } = ControllerKind.Human;
    public bool Alive { get; set; } = true;
    public bool IsCompanion => false;
    public bool ValidTarget => IsInsideTree() && Alive;
    public Node3D Body => this;
    public Vector3 SensePoint => GlobalPosition + Vector3.Up * 1.2f;
    public float NoiseRadius => 0f;
    public bool Hidden => false;
    public bool Catchable => true;
    public override void _EnterTree() => PlayableRoster.Register(this);
    public override void _ExitTree() => PlayableRoster.Unregister(this);
    public void DragOut(Vector3 from) { }
    public void TakeHit(float damage, Vector3 knockback, Node source) { }
}
