using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Story;
using Remiris.World;

namespace Remiris.AI;

/// <summary>v9 living world r8 (OPTION, 12/04): the four guarded places' "slip past" back way (data/places/gates.json
/// back.sneak), through the stealth layer. The quests thread's Back Way step completes on at:&lt;place&gt; (clean) or the
/// gate.&lt;x&gt;.heard flag (heard, which brings the reckoning on the way out).
///
/// A refused player (ws.gate.&lt;x&gt; = refused, not forced) who comes within Approach of a gate in the dark (dusk, night,
/// dawn, or inside a Shroud) while sneaking has begun a slip. Reaching InsideReach of the gate's centre still sneaking:
/// - no guard ever noticed: <b>clean</b>, ws.place = the gate's inside place, ws.gate.&lt;x&gt;.route = sneak, no reckoning;
/// - a guard round the gate grew suspicious on the way (awareness HeardAware or more, or searching) but never gave chase:
///   <b>heard</b>, gate.&lt;x&gt;.heard (the heard talk and the reckoning follow, as the quests thread wrote it);
/// - a guard gave chase: the slip failed; the forcing fight is what is left (GateFights). Leaving past Far resets it.
/// Standing up or stepping into light mid-slip is allowed: the guards' own sight is the judge. All numbers PROTOTYPE.</summary>
public static class StealthGates
{
    public static float Approach = 60f, InsideReach = 10f, GuardReach = 60f, Far = 120f, HeardAware = 0.5f;
    /// <summary>gate id to the place the Back Way step waits on (gates.json "place").</summary>
    public static readonly Dictionary<string, string> Inside = new()
    {
        ["windborne"] = "windborne_camp", ["reefborn"] = "reefborn_village", ["flame"] = "old_castle_halls", ["vaults"] = "council_vaults",
    };

    sealed class Slip { public bool On, Heard, Failed; }
    static readonly Dictionary<string, Slip> _slips = new();
    public static int Clean { get; private set; }
    public static int Heard { get; private set; }
    public static int Failed { get; private set; }
    public static string Last(string gate) => _slips.TryGetValue(gate, out var s) ? (s.Failed ? "failed" : s.Heard ? "heard" : s.On ? "on" : "") : "";

    public static void Reset() { _slips.Clear(); Clean = Heard = Failed = 0; }

    static bool Open(string gate) => WorldState.Get("gate." + gate) == "refused" && !StoryFlags.Has($"gate.{gate}.forced")
                                     && !StoryFlags.Has($"gate.{gate}.heard") && WorldState.Get("gate." + gate + ".route") != "sneak";

    public static bool Dark(Vector3 at) => CityClock.Part != DayPart.Day || StealthWorld.Shrouded(at);

    /// <summary>Each frame for each gate (RegionKit.GateTick): the gate's centre in world space, the player.</summary>
    public static void Tick(string gate, Vector3 centre, Remiris.Player.PlayerController p)
    {
        if (p == null || !GodotObject.IsInstanceValid(p) || !Inside.ContainsKey(gate)) return;
        float dist = Flat(p.GlobalPosition - centre).Length();
        if (!_slips.TryGetValue(gate, out var s)) _slips[gate] = s = new Slip();
        if (dist > Far) { s.On = s.Heard = s.Failed = false; return; }
        if (!Open(gate)) return;
        bool sneaking = CompanionCombat.Sneaking(p);
        if (!s.On)
        {
            if (dist <= Approach && sneaking && Dark(p.GlobalPosition) && !s.Failed) { s.On = true; s.Heard = false; AiDecisionLog.Note("stealth", $"slip past {gate}: begun"); }
            return;
        }
        // the guards round the gate judge it
        foreach (var n in p.GetTree().GetNodesInGroup("enemy"))
        {
            if (n is not EnemyAI e || !GodotObject.IsInstanceValid(e) || e.Dormant || e.Health == null || e.Health.IsDead) continue;
            if (Flat(e.GlobalPosition - centre).Length() > GuardReach) continue;
            if (e.Target?.Body == p && e.State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover)
            {
                s.On = false; s.Failed = true; Failed++;
                AiDecisionLog.Note("stealth", $"slip past {gate}: seen");
                return;
            }
            if (e.Sense.Awareness >= HeardAware || e.State is AiState.Suspicious or AiState.Search) s.Heard = true;
        }
        if (StealthWorld.LevelAt(centre) >= StealthWorld.Level.Searching) s.Heard = true;
        if (dist > InsideReach || !sneaking) return;
        s.On = false;
        WorldState.Set("gate." + gate + ".route", "sneak");
        if (s.Heard)
        {
            StoryFlags.Set($"gate.{gate}.heard");
            Heard++;
            AiDecisionLog.Note("stealth", $"slip past {gate}: in, but heard");
        }
        else
        {
            WorldState.Set("place", Inside[gate]);
            Clean++;
            AiDecisionLog.Note("stealth", $"slip past {gate}: clean");
        }
    }

    static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);
}
