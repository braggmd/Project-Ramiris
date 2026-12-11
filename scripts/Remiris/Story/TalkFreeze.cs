using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;

namespace Remiris.Story;

/// <summary>Festival scenes lane (12/11, scripting audit of the Festival, Lockdown and Lamp Cellars scenes): nobody swings
/// while a talk is up. The campaign's cards froze only the campaign's own fighters, so a level's foes (the Lamp Cellars'
/// rooms, the Festival course, a slice room) kept walking and attacking under a talk. <see cref="Hold"/> freezes every
/// live enemy in the tree that is not frozen already and returns them; <see cref="Release"/> thaws only those, so it
/// stacks with any other hold (the first surge, a director freeze).</summary>
public static class TalkFreeze
{
    public const string EnemyGroup = "enemy";
    /// <summary>Holds open now (tests).</summary>
    public static int Open { get; private set; }

    public static List<EnemyAI> Hold(SceneTree tree)
    {
        var held = new List<EnemyAI>();
        if (tree == null) return held;
        foreach (var e in tree.GetNodesInGroup(EnemyGroup).OfType<EnemyAI>())
            if (GodotObject.IsInstanceValid(e) && !e.FrozenByDirector) { e.Freeze_(true); held.Add(e); }
        Open++;
        return held;
    }

    public static void Release(List<EnemyAI> held)
    {
        if (held == null) return;
        foreach (var e in held) if (GodotObject.IsInstanceValid(e)) e.Freeze_(false);
        held.Clear();
        if (Open > 0) Open--;
    }
}
