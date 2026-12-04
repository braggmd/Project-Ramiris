using System;
using Godot;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] quests thread 12/04: where the four guarded places' guards stand on the world level, and the
/// hook that stages them. The combat thread's GateFights.Stage(root, gate, centre, player) decides what to stage (the
/// reckoning when ws.gate.&lt;x&gt; is hostile, the forcing fight when the gate was refused and not yet forced, else
/// nothing) and sets gate.&lt;x&gt;.forced on a win or spare. Combat wires <see cref="Stage"/> to it; Levels/RegionKit
/// calls it once each time the player comes within <see cref="Near"/> of a gate (again after leaving past <see cref="Far"/>).</summary>
public static class GateStage
{
    /// <summary>(level root, gate id, the gate's world position, player) to whatever the stage returns (null: nothing staged).</summary>
    public static Func<Node, string, Vector3, Node3D, object> Stage;
    public const float Near = 60f, Far = 120f;
    /// <summary>gate id (data/places/gates.json) to the world-level site or district it sits at.</summary>
    public static readonly (string Gate, string Site)[] Places =
    {
        ("windborne", "windborne_camp"), ("reefborn", "reefborn_village"), ("flame", "w_old_castle"), ("vaults", "civic_heart"),
    };
    public static int Calls { get; private set; }
    public static object Call(Node root, string gate, Vector3 at, Node3D player) { Calls++; return Stage?.Invoke(root, gate, at, player); }
}
