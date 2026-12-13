using System.Collections.Generic;
using Godot;
using Remiris.Shared;

namespace Remiris.Field;

/// <summary>
/// 12/13 power flair, round 6: the moon climb (the Stair of Seven). Each step lit flares in its power's colour and keeps
/// a small flame of that colour burning in its socket (one draw each, seven at most); the seventh lit sends a column of
/// light up the stair; a power given up at the top flares once and its socket's flame goes out.
/// Called by <c>EndingSpots.StairCast</c>. Sizes PROTOTYPE [GUESS], by eye.
/// </summary>
public static class StairFlair
{
    public static int Lit { get; private set; }
    public static int Columns { get; private set; }
    public static int GivenOut { get; private set; }
    static readonly Dictionary<Polarity, GpuParticles3D> _flames = new();

    public static void StepLit(Node3D world, Vector3 socket, Polarity p, bool last, Vector3 top)
    {
        if (world == null || !world.IsInsideTree()) return;
        PowerFlair.Release(world, socket + Vector3.Up * 0.3f, Vector3.Up, p, 1f);
        var flame = PowerFlair.Emitter(PowerFlair.Tint(p), 26, 1.1f, 0.09f, add: true, oneShot: false, local: false);
        flame.Name = $"StairFlame_{p}";
        var pm = (ParticleProcessMaterial)flame.ProcessMaterial;
        pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere; pm.EmissionSphereRadius = 0.25f;
        pm.Gravity = Vector3.Up * 1.4f; pm.InitialVelocityMin = 0.1f; pm.InitialVelocityMax = 0.4f;
        world.AddChild(flame);
        flame.GlobalPosition = socket + Vector3.Up * 0.2f;
        if (_flames.TryGetValue(p, out var old) && GodotObject.IsInstanceValid(old)) old.QueueFree();
        _flames[p] = flame;
        Lit++;
        if (!last) return;
        // all seven: a column of light up the stair to the top
        var col = PowerFlair.Emitter(new Color("#FFF1C9"), 90, 2.2f, 0.12f, add: true, oneShot: false, local: false);
        col.Name = "StairColumn";
        var cpm = (ParticleProcessMaterial)col.ProcessMaterial;
        cpm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box; cpm.EmissionBoxExtents = new Vector3(0.6f, 0.2f, 0.6f);
        cpm.Gravity = Vector3.Up * 6f; cpm.InitialVelocityMin = 2f; cpm.InitialVelocityMax = 4f;
        col.VisibilityAabb = new Aabb(new Vector3(-3, -1, -3), new Vector3(6, 30, 6));
        world.AddChild(col);
        col.GlobalPosition = top;
        PowerFlair.Release(world, top + Vector3.Up * 1.2f, Vector3.Up, Polarity.Luminous, 1f);
        Columns++;
    }

    public static void GiveUp(Node3D world, Vector3 top, Polarity p)
    {
        if (world == null || !world.IsInsideTree()) return;
        PowerFlair.Release(world, top + Vector3.Up * 1.2f, Vector3.Up, p, 1f);
        if (_flames.TryGetValue(p, out var f) && GodotObject.IsInstanceValid(f)) { f.Emitting = false; _flames.Remove(p); }
        GivenOut++;
    }

    public static bool Burning(Polarity p) => _flames.TryGetValue(p, out var f) && GodotObject.IsInstanceValid(f) && f.Emitting;
}
