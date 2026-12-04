using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.AI;

/// <summary>v5.5: one-off world noises (a thrown rock hitting stone). Every EnemyAI in the "enemy" group is told; each one
/// decides by its own rules (EnemyAI.HearNoise): every Thrall type and the cult handlers travel to the spot, look round
/// for StealthTuning.RockSearchTime (4 s), then return to their task; a leashed Hulk only reacts inside its leash.</summary>
public static class WorldNoise
{
    public readonly record struct NoiseEvent(Vector3 At, float Radius, string Kind, int Reacted);
    public static readonly List<NoiseEvent> Log = new();
    public static event Action<NoiseEvent> Emitted;
    public static NoiseEvent? Last => Log.Count > 0 ? Log[^1] : null;

    public static int Emit(SceneTree tree, Vector3 at, float radius, string kind)
    {
        int n = 0;
        if (!StealthWorld.Paused) radius *= Remiris.World.Weather.HearMultAt(at);   // v9 world chemistry: rain and wind mask a noise as they mask footsteps (1 when no weather; the prologue and festival keep their tuned radii)
        if (tree != null)
            foreach (var e in tree.GetNodesInGroup("enemy").OfType<EnemyAI>().ToList())
                if (GodotObject.IsInstanceValid(e) && e.IsInsideTree() && e.HearNoise(at, radius, kind)) n++;
        if (n > 0) AiClaims.Post(at, kind, 1);
        var ev = new NoiseEvent(at, radius, kind, n);
        Log.Add(ev); if (Log.Count > 64) Log.RemoveAt(0);
        Emitted?.Invoke(ev);
        return n;
    }
}
