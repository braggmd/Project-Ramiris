using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Field;

/// <summary>
/// Who Draw may touch. Static architecture, frozen bodies, and the player are never eligible.
/// Lightweight objects use the yard's 8 kg crate. Heavy actors use the hulk's 320 kg. Neither cutoff is a new ruling.
/// </summary>
public static class DrawRules
{
    public static float LightMass => LiveTuning.Get("draw.light_object_mass", Constants.DrawLightObjectMass);
    public static float HeavyActorMass => LiveTuning.Get("draw.heavy_actor_mass", Constants.DrawHeavyActorMass);
    public static float PullRadius => LiveTuning.Get("draw.pull_radius", Constants.DrawPullRadius);
    public static float BlastRadius => LiveTuning.Get("draw.blast_radius", Constants.DrawBlastRadius);

    public static bool IsActor(Node3D n) => n is TrainingDummy or EnemyAI || (StatusHost.FindOn(n)?.Living ?? false);

    public static bool Blocked(RigidBody3D rb, Node3D owner)
    {
        if (rb == null || !GodotObject.IsInstanceValid(rb) || rb.Freeze) return true;
        if (owner != null && (rb == owner || owner.IsAncestorOf(rb))) return true;
        return false;
    }

    public static bool HeavyActor(RigidBody3D rb) => IsActor(rb) && rb.Mass >= HeavyActorMass - 0.01f;

    public static bool LightObject(RigidBody3D rb) => !IsActor(rb) && rb.Mass <= LightMass + 0.01f;

    /// <summary>Dual-light pull: light objects and actors below the heavy-actor mass. Heavyweight props stay put.</summary>
    public static bool CanPull(RigidBody3D rb, Node3D owner)
    {
        if (Blocked(rb, owner)) return false;
        if (IsActor(rb)) return !HeavyActor(rb);
        return LightObject(rb);
    }

    /// <summary>Single heavy: a lightweight object only. Actors are refused.</summary>
    public static bool CanLiftLight(RigidBody3D rb, Node3D owner) => !Blocked(rb, owner) && !IsActor(rb) && LightObject(rb);

    /// <summary>Dual heavy: any body the light lift may not refuse. Actors, heavy props, and light props. Still not the floor, a frozen body, or the player.</summary>
    public static bool CanLiftStrong(RigidBody3D rb, Node3D owner) => !Blocked(rb, owner);
}
