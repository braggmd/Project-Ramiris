using Godot;

namespace Remiris.Shared;

/// <summary>Anything that is not a RigidBody3D but can be shoved (the player). Impulse in N*s.</summary>
public interface IKnockbackable
{
    void ApplyKnockback(Vector3 impulse);
}

/// <summary>v5.2: a rigid body that reacts to a power's push beyond plain physics (enemies stagger and get a readable
/// shove even when heavy). Called right after the impulse is applied.</summary>
public interface IPushReactive
{
    void OnPushed(Vector3 impulse, string source);
}
