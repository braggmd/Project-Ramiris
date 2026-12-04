using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// The raider and settlement cycle from data/world/overworld.json "raiders" (systems thread 12/02, DRAFT; Oriid 17:36 ET
/// map note). Each living raider party works round its target settlements: thriving -> watched -> raided -> burned ->
/// rebuilding -> thriving, advancing at dawn on the city clock. Wiping out a party ends the cycle for good: its settlements
/// go safe, then growing. Pure rules, no nodes: the world calls <see cref="Dawn"/> once per in-game day, <see cref="RaidNight"/>
/// when the raid night comes (live or off screen), and <see cref="Wipe"/>, <see cref="Defended"/>, <see cref="Help"/> on
/// the player's deeds. State lives in the world state, so it saves with everything else:
/// world value settle.&lt;id&gt;.state, settle.&lt;id&gt;.days (days left in the step), raid.&lt;party&gt; (wiped),
/// raid.&lt;party&gt;.target; story flag raid.&lt;party&gt;.ended for the achievements.
/// </summary>
public static class RaidCycle
{
    public const string DataPath = "res://data/world/overworld.json";
    public sealed record Party(string Id, string Kind, string[] Targets, int SizeMin, int SizeMax, int FromAct, string Leader);
    public sealed record Settlement(string Id, string Name, string Region, int People);

    public static readonly List<Party> Parties = new();
    public static readonly List<Settlement> Settlements = new();
    public static int ThrivingMin = 3, ThrivingMax = 5, WatchedDays = 1, BurnedDays = 2, RebuildDays = 3, SafeDays = 2, LiveRadius = 300, WaveMax = 6;
    public static event Action<string, string> StateChanged;   // (settlement, new state)

    static bool _loaded;

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true; Parties.Clear(); Settlements.Clear();
        if (!Godot.FileAccess.FileExists(DataPath)) { errs.Add("raids: " + DataPath + " not found"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(DataPath));
            var r = doc.RootElement.GetProperty("raiders");
            foreach (var p in r.GetProperty("parties").EnumerateArray())
            {
                var size = p.GetProperty("size");
                Parties.Add(new Party(p.GetProperty("id").GetString(), p.GetProperty("kind").GetString(),
                    p.GetProperty("targets").EnumerateArray().Select(x => x.GetString()).ToArray(), size[0].GetInt32(), size[1].GetInt32(),
                    p.TryGetProperty("activeFromAct", out var a) ? a.GetInt32() : 2, p.GetProperty("leader").GetProperty("name").GetString()));
            }
            foreach (var s in r.GetProperty("settlements").EnumerateArray())
                Settlements.Add(new Settlement(s.GetProperty("id").GetString(), s.GetProperty("name").GetString(), s.GetProperty("region").GetString(),
                    s.TryGetProperty("people", out var pp) ? pp.GetInt32() : 0));
            var steps = r.GetProperty("cycle").GetProperty("steps");
            var th = steps.GetProperty("thriving").GetProperty("days"); ThrivingMin = th[0].GetInt32(); ThrivingMax = th[1].GetInt32();
            WatchedDays = steps.GetProperty("watched").GetProperty("days").GetInt32();
            BurnedDays = steps.GetProperty("burned").GetProperty("days").GetInt32();
            RebuildDays = steps.GetProperty("rebuilding").GetProperty("days").GetInt32();
            SafeDays = r.GetProperty("cycle").GetProperty("afterWipe").GetProperty("safe").GetProperty("days").GetInt32();
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { errs.Add("raids: " + ex.Message); }
        foreach (var p in Parties) foreach (var t in p.Targets) if (!Settlements.Any(s => s.Id == t)) errs.Add($"raids: {p.Id} targets unknown settlement {t}");
        foreach (var s in Settlements) if (Parties.Count(p => p.Targets.Contains(s.Id)) > 1) errs.Add($"raids: {s.Id} is the target of two parties (never stacks)");
        return errs;
    }

    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[raids] " + e); }

    public static string StateOf(string settlement) { var s = WorldState.Get("settle." + settlement + ".state"); return s.Length == 0 ? "thriving" : s; }
    static int DaysLeft(string settlement) => WorldState.GetInt("settle." + settlement + ".days");
    public static bool Wiped(string party) => WorldState.Get("raid." + party) == "wiped";
    public static string TargetOf(string party) => WorldState.Get("raid." + party + ".target");
    public static Party PartyFor(string settlement) { Ensure(); return Parties.FirstOrDefault(p => p.Targets.Contains(settlement)); }

    static void SetState(string settlement, string state, int days)
    {
        if (StateOf(settlement) == state && DaysLeft(settlement) == days) return;
        bool changed = StateOf(settlement) != state;
        WorldState.Set("settle." + settlement + ".state", state);
        WorldState.Set("settle." + settlement + ".days", days);
        if (changed) StateChanged?.Invoke(settlement, state);
    }

    static int ThrivingDays(string settlement, int day) => ThrivingMin + (int)((uint)HashCode.Combine(settlement, day) % (uint)(ThrivingMax - ThrivingMin + 1));

    /// <summary>Once a day at dawn. <paramref name="act"/> is the campaign act (1-5), <paramref name="day"/> the city day.
    /// Each living, active party keeps one target at a time and walks it round the cycle; wiped parties' settlements go safe
    /// then grow. Returns the settlements whose raid night is tonight (the world plays them live within 300 m).</summary>
    public static List<string> Dawn(int act, int day)
    {
        Ensure();
        var tonight = new List<string>();
        foreach (var s in Settlements)
        {
            var st = StateOf(s.Id);
            var party = PartyFor(s.Id);
            if (st is "growing") continue;
            if (st is "safe") { int left = DaysLeft(s.Id) - 1; if (left <= 0) SetState(s.Id, "growing", 0); else SetState(s.Id, "safe", left); continue; }
            if (party == null || Wiped(party.Id) || act < party.FromAct) continue;
            if (TargetOf(party.Id).Length == 0) WorldState.Set("raid." + party.Id + ".target", party.Targets[0]);
            bool isTarget = TargetOf(party.Id) == s.Id;
            int d = DaysLeft(s.Id) - 1;
            switch (st)
            {
                case "thriving":
                    if (!isTarget) break;
                    if (WorldState.Get("settle." + s.Id + ".days").Length == 0) { SetState(s.Id, "thriving", ThrivingDays(s.Id, day)); break; }
                    if (d <= 0) SetState(s.Id, "watched", WatchedDays); else SetState(s.Id, "thriving", d);
                    break;
                case "watched":
                    if (d <= 0) { SetState(s.Id, "raided", 0); tonight.Add(s.Id); } else SetState(s.Id, "watched", d);
                    break;
                case "raided":   // nobody resolved the night: off screen, always burned
                    RaidNight(s.Id, live: false, defended: false);
                    break;
                case "burned":
                    if (d <= 0) SetState(s.Id, "rebuilding", Math.Max(1, RebuildDays - CityWorks.AddUp("rebuild_days")));   // 12/04: the city's builders' crews
                    else SetState(s.Id, "burned", d);
                    break;
                case "rebuilding":
                    if (d <= 0) { SetState(s.Id, "thriving", ThrivingDays(s.Id, day)); NextTarget(party, s.Id); } else SetState(s.Id, "rebuilding", d);
                    break;
            }
        }
        return tonight;
    }

    static void NextTarget(Party party, string done)
    {
        int i = Array.IndexOf(party.Targets, done);
        WorldState.Set("raid." + party.Id + ".target", party.Targets[(i + 1) % party.Targets.Length]);
    }

    /// <summary>The raid night resolves. Live and defended (half the raiders down or the leader wounded): the settlement
    /// skips burned and goes back to thriving, Kindness +1. Its fires all doused (ws.settle.&lt;id&gt;.doused, elements 12/04):
    /// rebuilding a day short, Kindness +1 once. Anything else: burned.</summary>
    public static void RaidNight(string settlement, bool live, bool defended)
    {
        Ensure();
        if (StateOf(settlement) != "raided") return;
        var party = PartyFor(settlement);
        if (live && defended)
        {
            SetState(settlement, "thriving", ThrivingMax);
            if (party != null) NextTarget(party, settlement);
            Virtues.Act("aqua", 1f, "raid defended " + settlement);   // Kindness +1 (Aqua's virtue)
        }
        else if (WorldState.Get("settle." + settlement + ".doused").Length > 0)
        {   // elements 12/04 (LevelChemistryVerge): the raid's house fires were all put out before they burned down. A lesser
            // save than defended: no burned days, straight to rebuilding a day short; Kindness +1 once per settlement
            WorldState.Set("settle." + settlement + ".doused", "");
            SetState(settlement, "rebuilding", Math.Max(0, RebuildDays - 1));
            string once = "settle." + settlement + ".doused_once";
            if (!StoryFlags.Has(once)) { StoryFlags.Set(once); Virtues.Act("aqua", 1f, once); }
        }
        else SetState(settlement, "burned", BurnedDays);
        WorldState.Set("settle." + settlement + ".doused", "");
    }

    /// <summary>The live raid: how many raiders and in how many waves (at most 6 live at once; the leader stays back).</summary>
    public static (int Raiders, int[] Waves) LiveRaid(string settlement, int seed = 1)
    {
        var party = PartyFor(settlement);
        int n = party == null ? 6 : Math.Clamp(6 + seed % 5, 6, 10);
        var waves = new List<int>();
        for (int left = n; left > 0; left -= WaveMax) waves.Add(Math.Min(WaveMax, left));
        return (n, waves.ToArray());
    }

    /// <summary>Rebuilding help (timber, stone or a guard night): a day off; Kindness +1 once per cycle.</summary>
    public static void Help(string settlement)
    {
        if (StateOf(settlement) != "rebuilding") return;
        SetState(settlement, "rebuilding", Math.Max(0, DaysLeft(settlement) - 1));
        string once = "settle." + settlement + ".helped";
        if (!StoryFlags.Has(once)) { StoryFlags.Set(once); Virtues.Act("aqua", 1f, once); }
    }

    /// <summary>Leader dead and camp cleared: the cycle ends for good. Its settlements go safe (then growing).</summary>
    public static void Wipe(string party)
    {
        Ensure();
        var p = Parties.FirstOrDefault(x => x.Id == party);
        if (p == null || Wiped(party)) return;
        WorldState.Set("raid." + party, "wiped");
        StoryFlags.Set("raid." + party + ".ended");
        foreach (var t in p.Targets) if (StateOf(t) != "growing") SetState(t, "safe", SafeDays);
        Achievements.Note("raid_wiped", party);
    }

    /// <summary>Settlements to show as burned for the director's refugees nudge.</summary>
    public static IEnumerable<string> Burned() { Ensure(); return Settlements.Where(s => StateOf(s.Id) == "burned").Select(s => s.Id); }

    // ------------------------------------------------------------------ self-test

    public static List<string> Validate()
    {
        var errs = Load();
        var saved = StoryFlags.All.ToList();
        try
        {
            foreach (var s in Settlements) { StoryFlags.ClearPrefix(WorldState.ValuePrefix + "settle." + s.Id + "."); }
            foreach (var p in Parties) StoryFlags.ClearPrefix(WorldState.ValuePrefix + "raid." + p.Id);
            var party = Parties.FirstOrDefault(p => p.Id == "ash_hounds") ?? Parties.FirstOrDefault();
            if (party == null) { errs.Add("raids self-test: no parties"); return errs; }
            string first = party.Targets[0];
            // act 1: nothing moves
            for (int d = 1; d <= 6; d++) Dawn(1, d);
            if (StateOf(first) != "thriving") errs.Add("raids self-test: a settlement changed in act 1");
            // act 2: thriving -> watched -> raided within 3-5 + 1 days
            var seen = new List<string>(); int raidDay = -1;
            for (int d = 7; d <= 20 && raidDay < 0; d++) { var t = Dawn(2, d); seen.Add(StateOf(first)); if (t.Contains(first)) raidDay = d; }
            if (raidDay < 0) errs.Add($"raids self-test: {first} was never raided ({string.Join(",", seen.Distinct())})");
            else if (!seen.Contains("watched")) errs.Add("raids self-test: the raid came without a watched day");
            // off screen: burned, then rebuilding, then thriving and the party moves on
            Dawn(2, raidDay + 1);
            if (StateOf(first) != "burned") errs.Add($"raids self-test: an off-screen raid left {first} {StateOf(first)}, not burned");
            for (int d = raidDay + 2; d <= raidDay + 2 + BurnedDays + RebuildDays && StateOf(first) != "thriving"; d++) Dawn(2, d);
            if (StateOf(first) != "thriving") errs.Add($"raids self-test: {first} did not rebuild ({StateOf(first)})");
            if (party.Targets.Length > 1 && TargetOf(party.Id) == first) errs.Add("raids self-test: the party did not move to its next target");
            // a defended live raid skips burned
            string second = TargetOf(party.Id);
            int day = 100; List<string> tn;
            do { tn = Dawn(2, day++); } while (!tn.Contains(second) && day < 130);
            RaidNight(second, live: true, defended: true);
            if (StateOf(second) != "thriving") errs.Add("raids self-test: a defended raid did not leave the settlement thriving");
            // wipe: safe, then growing, never raided again
            Wipe(party.Id);
            if (!StoryFlags.Has("raid." + party.Id + ".ended") || party.Targets.Any(t => StateOf(t) != "safe")) errs.Add("raids self-test: wiping the party did not make its settlements safe");
            for (int d = 200; d < 230; d++) Dawn(4, d);
            if (party.Targets.Any(t => StateOf(t) != "growing")) errs.Add("raids self-test: a wiped party's settlements did not grow");
            var live = LiveRaid(first, 9);
            if (live.Raiders < 6 || live.Raiders > 10 || live.Waves.Any(w => w > WaveMax)) errs.Add("raids self-test: a live raid broke 6-10 raiders in waves of at most 6");
        }
        finally { StoryFlags.Load(saved); }
        return errs;
    }
}
