using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.AI;

public enum AiFaction { GymA, GymB, GymWild }
public enum AiStanding { Ally, Friend, Neutral, Fear, Enemy, AllHostile }
public enum LapseKind { None, Scatter, Rampage, Feral }
public enum MoraleBand { Reckless, Steady, Defensive, Broken }
public enum YieldChoice { Spare, Disarm, Kill }

/// <summary>One row of the archetype table. Scare, token shape, hearing, lapse, and threat. No HP edits.</summary>
public readonly record struct AiArchetype(string Type, float Scare, int TokenShape, float Hearing, LapseKind Lapse, float Threat, bool Human);

public static class AiArchetypes
{
    public static readonly AiArchetype[] All =
    {
        new("kid", 1f, 1, 8f, LapseKind.None, 1f, false),
        new("guard", 2f, 1, 12f, LapseKind.None, 2f, true),
        new("pack", 2f, 1, 14f, LapseKind.Feral, 2f, false),
        new("warden", 3f, 1, 14f, LapseKind.None, 3f, false),
        new("hulk", 6f, 1, 12f, LapseKind.Rampage, 6f, false),
    };
    public static AiArchetype Of(string type) => All.FirstOrDefault(a => a.Type == type);
}

public sealed class AiEntry
{
    public ulong Id;
    public string Type = "guard";
    public AiFaction Faction = AiFaction.GymA;
    public string Squad = "";
    public bool Lost;
    public Vector3 Position;
    public bool Human;
    public bool Yielded;
    public bool Kid;
}

/// <summary>P0 directory. Type, faction, squad, lost flag, and an 8 m spatial hash.</summary>
public static class AiRegistry
{
    public static readonly List<AiEntry> All = new();
    static readonly Dictionary<(int X, int Z), List<AiEntry>> _cells = new();

    public static void Clear() { All.Clear(); _cells.Clear(); }

    public static AiEntry Add(string type, Vector3 at, AiFaction faction = AiFaction.GymA, bool kid = false)
    {
        var arch = AiArchetypes.Of(type);
        var e = new AiEntry
        {
            Id = (ulong)(All.Count + 1),
            Type = type,
            Faction = faction,
            Position = at,
            Human = arch.Human,
            Kid = kid,
        };
        All.Add(e);
        Drop(e);
        return e;
    }

    public static void Rebuild()
    {
        _cells.Clear();
        foreach (var e in All) Drop(e);
    }

    public static List<AiEntry> Near(Vector3 at, float radius)
    {
        float cell = Mathf.Max(1f, LiveTuning.Get("ai.cell_size", Constants.AiCellSize));
        int r = Mathf.CeilToInt(radius / cell);
        var cx = Mathf.FloorToInt(at.X / cell);
        var cz = Mathf.FloorToInt(at.Z / cell);
        var found = new List<AiEntry>();
        for (int x = cx - r; x <= cx + r; x++)
            for (int z = cz - r; z <= cz + r; z++)
                if (_cells.TryGetValue((x, z), out var list))
                    foreach (var e in list)
                        if (e.Position.DistanceTo(at) <= radius) found.Add(e);
        return found;
    }

    static void Drop(AiEntry e)
    {
        float cell = Mathf.Max(1f, LiveTuning.Get("ai.cell_size", Constants.AiCellSize));
        var key = (Mathf.FloorToInt(e.Position.X / cell), Mathf.FloorToInt(e.Position.Z / cell));
        if (!_cells.TryGetValue(key, out var list)) _cells[key] = list = new List<AiEntry>();
        list.Add(e);
    }
}

/// <summary>P1 per-target token grid. The kid's cap is always 1, whatever the F3 adult row says.</summary>
public static class TokenGrid
{
    static readonly Dictionary<ulong, List<object>> _holders = new();
    static readonly Dictionary<object, ulong> _owner = new();

    public static int AdultCap()
    {
        bool easier = GameDifficulty.IsEasier;
        string key = easier ? "ai.attack_token_cap_easier" : "ai.attack_token_cap";
        float fallback = easier ? Constants.AiAttackTokenCapEasier : Constants.AiAttackTokenCap;
        return Mathf.Max(1, Mathf.RoundToInt(LiveTuning.Get(key, fallback)));
    }

    public static int Cap(bool kid) => kid ? 1 : AdultCap();

    public static bool Holds(object agent) => agent != null && _owner.ContainsKey(agent);

    public static bool TryTake(object agent, ulong target, bool kid)
    {
        if (agent == null) return false;
        if (Holds(agent) && _owner[agent] == target) return true;
        if (!_holders.TryGetValue(target, out var list)) _holders[target] = list = new List<object>();
        list.RemoveAll(a => a == null);
        if (list.Contains(agent)) { _owner[agent] = target; return true; }
        if (list.Count >= Cap(kid)) return false;
        list.Add(agent);
        _owner[agent] = target;
        return true;
    }

    public static void Release(object agent)
    {
        if (agent == null || !_owner.TryGetValue(agent, out var target)) return;
        _owner.Remove(agent);
        if (_holders.TryGetValue(target, out var list)) list.Remove(agent);
    }

    public static int Count(ulong target) => _holders.TryGetValue(target, out var list) ? list.Count : 0;

    public static Vector3 RingSlot(int index, Vector3 target, Vector3 forward)
    {
        float radius = LiveTuning.Get("ai.ring_radius", Constants.AiRingRadius);
        float arc = Mathf.DegToRad(LiveTuning.Get("ai.ring_arc", Constants.AiRingArc));
        float yaw = Mathf.Atan2(forward.X, forward.Z);
        float t = index == 0 ? 0f : (index % 2 == 0 ? 1 : -1) * (arc * 0.5f) * ((index + 1) / 2f) / 3f;
        var dir = new Vector3(Mathf.Sin(yaw + t), 0f, Mathf.Cos(yaw + t));
        return target + dir * radius;
    }

    public static void Reset() { _holders.Clear(); _owner.Clear(); }
}

public static class GameDifficulty
{
    public static bool IsEasier => StealthTuning.Mode == Difficulty.Easier;
}

/// <summary>P2 minimal scorer: target choice and a band. A switch waits out the hold unless the new score wins by the margin.</summary>
public static class AiScore
{
    public static float Score(Vector3 from, Vector3 target, float threat, bool struck, int tokenFree)
    {
        float dist = Mathf.Max(0.5f, from.DistanceTo(target));
        return threat * 2f + (struck ? 1.5f : 0f) + tokenFree - dist * 0.15f;
    }

    public static int Choose(int current, float currentScore, float challenger, float heldFor)
    {
        float margin = LiveTuning.Get("ai.switch_margin", Constants.AiSwitchMargin);
        float hold = LiveTuning.Get("ai.switch_hold", Constants.AiSwitchHold);
        if (current < 0) return 0;
        if (heldFor < hold) return current;
        if (challenger > currentScore * (1f + margin)) return 1;
        return current;
    }
}

public sealed class AiClaim
{
    public Vector3 At;
    public string Kind = "";
    public ulong Investigator;
    public float Life;
}

public static class AiClaims
{
    public static readonly List<AiClaim> Open = new();

    public static AiClaim Post(Vector3 at, string kind, ulong investigator)
    {
        var c = new AiClaim { At = at, Kind = kind, Investigator = investigator, Life = LiveTuning.Get("ai.claim_seconds", Constants.AiClaimSeconds) };
        Open.Add(c);
        return c;
    }

    public static void Tick(float d)
    {
        for (int i = Open.Count - 1; i >= 0; i--)
        {
            Open[i].Life -= d;
            if (Open[i].Life <= 0f) Open.RemoveAt(i);
        }
    }

    public static int Investigators() => Open.Select(c => c.Investigator).Distinct().Count();
    public static void Reset() => Open.Clear();
}

public sealed class StruckBy
{
    public ulong Attacker;
    public float Life;
}

public static class StruckList
{
    static readonly Dictionary<ulong, List<StruckBy>> _by = new();

    public static void Note(ulong victim, ulong attacker)
    {
        if (!_by.TryGetValue(victim, out var list)) _by[victim] = list = new List<StruckBy>();
        list.Add(new StruckBy { Attacker = attacker, Life = LiveTuning.Get("ai.struck_seconds", Constants.AiStruckSeconds) });
    }

    public static bool Remembers(ulong victim, ulong attacker)
        => _by.TryGetValue(victim, out var list) && list.Any(s => s.Attacker == attacker && s.Life > 0f);

    public static void Tick(float d)
    {
        foreach (var list in _by.Values)
            for (int i = list.Count - 1; i >= 0; i--)
            {
                list[i].Life -= d;
                if (list[i].Life <= 0f) list.RemoveAt(i);
            }
    }

    public static void Reset() => _by.Clear();
}

/// <summary>TEST-ONLY factions. The table does not drift.</summary>
public static class AiRelations
{
    public static AiStanding Between(AiFaction a, AiFaction b)
    {
        if (a == b) return AiStanding.Ally;
        if (a == AiFaction.GymWild || b == AiFaction.GymWild) return AiStanding.Enemy;
        return AiStanding.Enemy;
    }

    /// <summary>Only Gym-Wild hunts civilians. GymA and GymB do not.</summary>
    public static bool MayHuntCivilian(AiFaction faction) => faction == AiFaction.GymWild;
}

public sealed class AiSquad
{
    public string Id = "";
    public string Kind = "authored";
    public ulong Leader;
    public readonly List<ulong> Members = new();
}

public static class AiSquads
{
    public static readonly List<AiSquad> All = new();

    public static AiSquad Author(string id, ulong leader, params ulong[] members)
    {
        var s = new AiSquad { Id = id, Kind = "authored", Leader = leader };
        s.Members.Add(leader);
        foreach (var m in members) if (m != leader) s.Members.Add(m);
        All.Add(s);
        return s;
    }

    public static bool TryRally(AiSquad squad, ulong member, float distance, float together)
    {
        if (squad.Members.Contains(member)) return true;
        float radius = LiveTuning.Get("ai.rally_radius", Constants.AiRallyRadius);
        float need = LiveTuning.Get("ai.rally_seconds", Constants.AiRallySeconds);
        if (distance > radius || together < need) return false;
        squad.Members.Add(member);
        squad.Kind = "rally";
        return true;
    }

    public static AiSquad Cluster(ulong a, ulong b)
    {
        var s = new AiSquad { Id = "cluster", Kind = "cluster" };
        s.Members.Add(a);
        s.Members.Add(b);
        All.Add(s);
        return s;
    }

    public static void Reset() => All.Clear();
}

public static class HumanMorale
{
    public static MoraleBand Band(float scareSeen, float scareOwn, float witness)
    {
        float odds = scareOwn <= 0.1f ? 0f : scareSeen / scareOwn - witness;
        if (odds < 0.6f) return MoraleBand.Broken;
        if (odds < 0.9f) return MoraleBand.Defensive;
        if (odds < 1.3f) return MoraleBand.Steady;
        return MoraleBand.Reckless;
    }
}

public sealed class YieldResult
{
    public bool Allowed;
    public bool Yielded;
    public bool SafeFromNpcs;
    public YieldChoice Choice;
    public bool FakeSurrender;
}

/// <summary>Humans only. The kid is excluded. Wardens never yield. No fake surrender.</summary>
public static class HumanYield
{
    public static YieldResult Offer(bool human, bool kid, string type, YieldChoice choice)
    {
        bool warden = type == "warden";
        bool allowed = human && !kid && !warden;
        return new YieldResult
        {
            Allowed = allowed,
            Yielded = allowed,
            SafeFromNpcs = allowed,
            Choice = choice,
            FakeSurrender = false,
        };
    }
}

/// <summary>Instinct only. Pack Hunters go feral (Oriid 12/04: they break away, and run if few; AI/Squads.cs runs the rout),
/// Hulks rampage, Wardens never lapse.</summary>
public static class ControlLapse
{
    public static LapseKind KindFor(string type) => type switch
    {
        "pack" => LapseKind.Feral,
        "hulk" => LapseKind.Rampage,
        _ => LapseKind.None,
    };

    public static string Phase(string type, float lostFor)
    {
        if (KindFor(type) == LapseKind.None) return "fighting";
        if (KindFor(type) == LapseKind.Feral) return lostFor <= 0f ? "controlled" : "feral";
        float stall = LiveTuning.Get("ai.lapse_stall", Constants.AiLapseStall);
        float gate = LiveTuning.Get("ai.lapse_lost", Constants.AiLapseLost);
        if (lostFor < gate) return "controlled";
        if (lostFor < gate + stall) return "stall";
        return KindFor(type) == LapseKind.Rampage ? "rampage" : "scatter";
    }
}

public static class AiGym
{
    public static string LastCsv = "";
    public static float LastP95Ms;

    public static float TimeRegistry(int agents, int passes)
    {
        AiRegistry.Clear();
        var rng = new Random(1);
        for (int i = 0; i < agents; i++)
            AiRegistry.Add(i % 5 == 0 ? "hulk" : "pack", new Vector3(rng.Next(-40, 40), 0f, rng.Next(-40, 40)));
        var watch = Stopwatch.StartNew();
        for (int i = 0; i < passes; i++) AiRegistry.Rebuild();
        watch.Stop();
        float each = (float)watch.Elapsed.TotalMilliseconds / Mathf.Max(1, passes);
        LastP95Ms = each;
        LastCsv = "layer,ms\nregistry," + each.ToString("0.000");
        try
        {
            string path = System.IO.Path.Combine(OS.GetUserDataDir(), "ai_gym_timing.csv");
            System.IO.File.WriteAllText(path, LastCsv + "\n");
        }
        catch { /* the number is still in LastP95Ms */ }
        AiRegistry.Clear();
        return each;
    }
}
