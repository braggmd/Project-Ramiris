using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>
/// Boss fight lines v2 (story thread 12/04, data/text/boss_fight_lines.json "bosses") [DRAFT - Claude]: the five priests
/// and Cassius, keyed by BossRunner.Data.Id. "lines" are the plain pools (event → strings); "choice" holds event →
/// [{line, need}], and a choice line whose need holds and that has not played this fight goes before the plain pool
/// ("taunt" is choice only). Need uses the dialogue flag forms plus count:&lt;name&gt;&gt;=N on the fight counters
/// (<see cref="BossRunner"/>: tries, parries, player_downs, priests_dead, priests_spared). "companions" holds
/// companion → start / phase / withdraw / killed / let_go, sent through the callout gap.
/// </summary>
public static partial class CombatBarks
{
    public sealed record Choice(string Line, string[] Need);
    static readonly Dictionary<string, Dictionary<string, string[]>> _bosses = new();
    static readonly Dictionary<string, Dictionary<string, List<Choice>>> _bossChoice = new();
    static readonly Dictionary<string, Dictionary<string, Dictionary<string, string[]>>> _bossComp = new();
    static readonly HashSet<string> _choicePlayed = new();

    static string[] Strings(JsonElement v) => v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()).ToArray()
        : v.ValueKind == JsonValueKind.String ? new[] { v.GetString() } : System.Array.Empty<string>();

    static void FillBosses(JsonElement root)
    {
        if (!root.TryGetProperty("bosses", out var group) || group.ValueKind != JsonValueKind.Object) return;
        foreach (var b in group.EnumerateObject())
        {
            var lines = new Dictionary<string, string[]>();
            if (b.Value.TryGetProperty("lines", out var ls) && ls.ValueKind == JsonValueKind.Object)
                foreach (var ev in ls.EnumerateObject()) lines[ev.Name] = Strings(ev.Value);
            _bosses[b.Name] = lines;
            var choice = new Dictionary<string, List<Choice>>();
            if (b.Value.TryGetProperty("choice", out var cs) && cs.ValueKind == JsonValueKind.Object)
                foreach (var ev in cs.EnumerateObject())
                    choice[ev.Name] = ev.Value.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Object && x.TryGetProperty("line", out _))
                        .Select(x => new Choice(x.GetProperty("line").GetString(), x.TryGetProperty("need", out var n) ? Strings(n) : System.Array.Empty<string>())).ToList();
            _bossChoice[b.Name] = choice;
            var comp = new Dictionary<string, Dictionary<string, string[]>>();
            if (b.Value.TryGetProperty("companions", out var cps) && cps.ValueKind == JsonValueKind.Object)
                foreach (var c in cps.EnumerateObject())
                    comp[c.Name] = c.Value.ValueKind == JsonValueKind.Object ? c.Value.EnumerateObject().ToDictionary(x => x.Name, x => Strings(x.Value)) : new();
            _bossComp[b.Name] = comp;
        }
    }

    public static int BossCount { get { Ensure(); return _bosses.Count; } }
    public static bool HasBoss(string id, string ev) { Ensure(); return _bosses.TryGetValue(id, out var d) && d.ContainsKey(ev) || _bossChoice.TryGetValue(id, out var c) && c.ContainsKey(ev); }

    /// <summary>The v2 boss key for a body (its BossRunner's data id when the lines file has it), or null.</summary>
    public static string BossOf(EnemyAI e)
    {
        var r = e?.GetNodeOrNull<BossRunner>("BossRunner");
        if (r == null) return null;
        Ensure();
        return _bosses.ContainsKey(r.Data.Id) ? r.Data.Id : null;
    }

    /// <summary>A new fight: choice lines may play again.</summary>
    public static void BossFightBegins(string id) { foreach (var k in _choicePlayed.Where(k => k.StartsWith(id + "|")).ToList()) _choicePlayed.Remove(k); }

    /// <summary>Does every need entry hold? Flag forms go to QuestCheck; count:&lt;name&gt;&gt;=N reads the fight counters.</summary>
    public static bool NeedHolds(IEnumerable<string> need, System.Func<string, int> count)
    {
        foreach (var raw in need)
        {
            var n = raw.Trim();
            if (n.StartsWith("count:"))
            {
                var body = n[6..];
                int at = body.IndexOf(">=");
                if (at < 0 || !int.TryParse(body[(at + 2)..], out var want) || (count?.Invoke(body[..at]) ?? 0) < want) return false;
                continue;
            }
            if (!QuestCheck.Holds(n)) return false;
        }
        return true;
    }

    /// <summary>A priest's or Cassius's line on an event: an unplayed choice whose need holds first, then the plain pool
    /// ("taunt" is choice only). The Keeper gap applies.</summary>
    public static bool Boss(string id, string ev, Node3D body, BossRunner runner = null)
    {
        Ensure();
        if (!_bosses.TryGetValue(id, out var set)) return false;
        runner ??= (body as EnemyAI)?.GetNodeOrNull<BossRunner>("BossRunner");
        if (_bossChoice.TryGetValue(id, out var ch) && ch.TryGetValue(ev, out var opts))
        {
            var pick = opts.FirstOrDefault(o => !_choicePlayed.Contains(id + "|" + o.Line) && NeedHolds(o.Need, k => runner?.Count(k) ?? BossRunner.CountStatic(k)));
            if (pick != null)
            {
                var one = new Dictionary<string, string[]> { [ev] = new[] { pick.Line } };
                if (Say("boss:" + id, one, ev, body, Constants.KeeperLineGap, true)) { _choicePlayed.Add(id + "|" + pick.Line); return true; }
                return false;
            }
        }
        if (ev == "taunt") return false;
        return Say("boss:" + id, set, ev, body, Constants.KeeperLineGap, true);
    }

    /// <summary>The companion's reaction to a priest or Cassius (start / phase / withdraw / killed / let_go), with the callout gap.</summary>
    public static bool BossCompanion(string id, string ev)
    {
        Ensure();
        var c = Remiris.Story.Companion.Instance;
        if (c == null || !GodotObject.IsInstanceValid(c) || !c.IsInsideTree()) return false;
        if (Remiris.Core.CombatAssists.FightChatter == 2) return false;
        string who = c.Who;
        if (!_bossComp.TryGetValue(id, out var comp) || !comp.TryGetValue(who, out var set)) return false;
        if (who == "wade") set = set.ToDictionary(k => k.Key, k => k.Value.Select(x => x.StartsWith("[") ? x : "[" + x + "]").ToArray());
        return Say("call:" + who, set, ev, c, Constants.CompanionCalloutGap * Remiris.Core.CombatAssists.ChatterGapMult, false);
    }
}
