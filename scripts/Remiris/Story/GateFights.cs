using Godot;
using Remiris.Core;
using Remiris.Player;

namespace Remiris.Story;

/// <summary>
/// The four faction gates' guard fights (quests thread 12/04) [DRAFT - Claude]. Gates: flame, reefborn, vaults, windborne.
///   Reckoning  "Run." in the face-them talk sets ws.gate.&lt;x&gt;=hostile; that is the cue for enc_sq_gate_&lt;x&gt;_reckoning.
///   Back Way   a refused player (ws.gate.&lt;x&gt;=refused) may force the gate: the same guards, not reported as the reckoning.
/// Either fight won (or spared) sets gate.&lt;x&gt;.forced, which both gate quests read. The gate's level calls
/// <see cref="Stage"/> where the guards stand.
/// </summary>
public static class GateFights
{
    public static readonly string[] Gates = { "flame", "reefborn", "vaults", "windborne" };
    public static string EncounterOf(string gate) => $"enc_sq_gate_{gate}_reckoning";
    public static bool Hostile(string gate) => WorldState.Get("gate." + gate) == "hostile";
    public static bool Refused(string gate) => WorldState.Get("gate." + gate) == "refused";
    public static bool Forced(string gate) => StoryFlags.Has($"gate.{gate}.forced");
    /// <summary>The reckoning is due: the talk turned hostile and the fight is not over.</summary>
    public static bool ReckoningDue(string gate) => Hostile(gate) && !Encounters.Over(EncounterOf(gate));

    /// <summary>Stages the gate's guards round <paramref name="centre"/>: the reckoning when it is due, else (refused,
    /// not forced yet) the Back Way's forcing fight. Null when neither is open.</summary>
    public static EncounterStage Stage(Node root, string gate, Vector3 centre, PlayerController p)
    {
        bool reckoning = ReckoningDue(gate);
        if (!reckoning && (!Refused(gate) || Forced(gate))) return null;
        var s = EncounterStage.Begin(root, EncounterOf(gate), centre, p);
        if (s == null) return null;
        s.GateId = gate;
        s.Quiet = !reckoning;
        return s;
    }
}
