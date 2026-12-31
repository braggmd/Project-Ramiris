using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Debugging;

/// <summary>
/// 12/30: party mode. Story fights (data/encounters) on a bare floor, each fought several times over with and without a
/// companion, to see how much of the fight the companion takes:
///   godot --headless --path . --fixed-fps 60 -- --level=pyre --level-nofoes --party-bot=enc_3_01,enc_3_12 [--party-with=none,kaelin] [--party-tries=4] [--party-hp=1.5] [--fight-bot-skill=0.7] [--fight-bot-report=PATH]
/// A row per fight and company: won, seconds of a win, damage taken by the player, the companion's share of the damage dealt,
/// times the companion went down. "kaelin-old" stands her where she stood before 12/30 (out of her own reach), for comparison;
/// --charge-row=captives,saiya_cart [--charge-gap=3.2] [--charge-off=-1]: no fight; who and what fights keep whole, side by side.
/// "kaelin-free" may knock a foe out of its swing with every blow, as she could before 12/30.
/// </summary>
public sealed partial class FightBot
{
    public List<string> PartyQueue;
    List<string> _with = new() { "none", "kaelin" };
    readonly Queue<(string enc, string with, int go)> _bouts = new();
    readonly Dictionary<string, (int won, int tries, float secs, float hurt, float hers, float all, int downs, int slow)> _table = new();
    readonly HashSet<ulong> _heard = new();
    (string enc, string with, int go) _bout;
    EncounterStage _stage;
    int _partyTries = 4; float _flinchEvery, _elite2, _partyHp = 1f, _boutHurt, _boutHers, _boutAll; bool _boutOn, _wasDown, _row; readonly Dictionary<ulong, (int w, int f, int r, int b, bool now)> _seen = new(); int _h0, _boutDowns, _boutHits, _p0, _d0, _m0;

    static string Arg(string name) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(name + "=")) is { } a ? a[(name.Length + 1)..] : "";
    static float Num(string s, float or) => float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : or;

    void PartyTick(SceneTree tree, float dt)
    {
        RunSeconds += dt;
        var p = DevTools.FindPlayer(tree);
        if (p == null) return;
        if (p.ChildMode) p.SetChildMode(false);
        if (!_keeperInit)
        {
            KeeperInit(p); BuildBareFloor(tree, p); SetPowersFor("aqua", p);
            if (Arg("--party-with") is { Length: > 0 } w) _with = w.Split(',').ToList();
            _partyTries = (int)Num(Arg("--party-tries"), 4f); _flinchEvery = Num(Arg("--party-flinch"), Constants.CompanionFlinchEvery); _elite2 = Num(Arg("--party-break"), Constants.CompanionElitePosture); _partyHp = Num(Arg("--party-hp"), 1f);
            p.Health.Rescale(p.Health.MaxHealth * _partyHp);
            foreach (var e in PartyQueue) for (int i = 0; i < _partyTries; i++) for (int k = 0; k < _with.Count; k++) _bouts.Enqueue((e, _with[(i + k) % _with.Count], i));   // turn about: skills learnt on the way help every company alike
            _setupT = 0.5f;
        }
        if (_hooked != p.Health)
        {
            _hooked = p.Health;
            p.Health.OnDamaged += (amt, src) => { if (!_boutOn) return; _boutHurt += amt; _boutHits++; var k = (src as EnemyAI)?.Def.Id ?? src?.Name.ToString() ?? "none"; _hurtBy[k] = _hurtBy.GetValueOrDefault(k) + amt; };
        }
        if (_row) return;
        if (_setupT >= 0f)
        {
            if (p.Health.IsDead || p.IsStone) return;
            if ((_setupT -= dt) > 0f) return;
            if (Arg("--charge-row") is { Length: > 0 } row)
            {   // 12/30: a look at who and what fights keep whole (Story/Charges.cs), side by side, with no fight
                _row = true; int n = 0; var ids = row.Split(','); p.RespawnAt(_home + new Vector3(0f, 0.1f, 5f), 0f);
                foreach (var id in ids) Charges.Raise(tree.CurrentScene, "enc_look", id, _home + new Vector3((n++ - (ids.Length - 1) * 0.5f) * Num(Arg("--charge-gap"), 3.2f), 0f, Num(Arg("--charge-off"), -1f)), p, () => new List<EnemyAI>(), () => false);
                return;
            }
            _setupT = -1f;
            if (_bouts.Count == 0) { PartyFinish(tree); return; }
            _bout = _bouts.Dequeue();
            BoutBegin(tree, p);
            return;
        }
        _attemptT += dt;
        foreach (var e in _stage.Spawned.Append(_stage.Captain))
            if (e != null && GodotObject.IsInstanceValid(e) && _heard.Add(e.GetInstanceId()))
                e.Health.OnDamaged += (amt, src) => { _boutAll += amt; if (src is Companion) _boutHers += amt; };
        foreach (var e in _stage.Spawned) if (GodotObject.IsInstanceValid(e))
        {
            var v = _seen.GetValueOrDefault(e.GetInstanceId());
            _seen[e.GetInstanceId()] = (e.Windups, e.Flinches, e.Reels, v.b + (e.PostureBroken && !v.now ? 1 : 0), e.PostureBroken);
        }
        bool down = Companion.Instance is { } c && GodotObject.IsInstanceValid(c) && c.Down;
        if (down && !_wasDown) _boutDowns++;
        _wasDown = down;
        if (p.Health.IsDead || p.IsStone) { BoutEnd(p, false, false); return; }
        if (_stage.Ended) { BoutEnd(p, _stage.Outcome != "lost", false); return; }
        if (_attemptT > Constants.FightBotKeeperAttemptSeconds) { BoutEnd(p, false, true); return; }
        _inFight = true;
        var foes = _stage.Spawned.Append(_stage.Captain).Where(Alive).Distinct().OrderBy(e => e.GlobalPosition.DistanceSquaredTo(p.GlobalPosition)).ToList();
        if (foes.Count == 0) { ReleaseAll(); return; }
        Pilot(p, foes, dt);
    }

    void BoutBegin(SceneTree tree, PlayerController p)
    {
        GD.Seed((ulong)(7001 + _bout.go * 101)); _rng.Seed = (ulong)(9001 + _bout.go * 101);
        p.RespawnAt(_home + Vector3.Up * 0.1f, 0f);
        p.SetReturnPoint(_home + Vector3.Up * 0.1f, 0f);
        p.Health.SetCurrent(p.Health.MaxHealth);
        if (Companion.Instance != null && GodotObject.IsInstanceValid(Companion.Instance)) Companion.Instance.Free();
        CompanionCombat.Marks.Clear();
        CompanionCombat.OldPlace = _bout.with.EndsWith("-old");
        Constants.CompanionElitePosture = _bout.with.Contains('-') ? 1f : _elite2;
        Constants.CompanionFlinchEvery = _bout.with.Contains('-') ? 0f : _flinchEvery;
        if (_bout.with != "none")
        {
            StoryFlags.Set(Companion.FlagRecruited); StoryFlags.ClearPrefix(Companion.FlagDead); StoryFlags.ClearPrefix(Companion.FlagSoul);
            if (Companion.SpawnBeside(tree.CurrentScene, p) is { } c) c.Who = _bout.with.Split('-')[0];
        }
        StoryFlags.ClearPrefix("warden.");
        DefeatRules.NewFight();
        _stage = EncounterStage.Begin(tree.CurrentScene, _bout.enc, _home + new Vector3(0f, 0f, -3f), p);
        if (_stage == null) { Note($"party: no encounter {_bout.enc}"); Done = true; tree.Quit(1); return; }
        _stage.Quiet = true;
        _attemptT = 0f; _boutHurt = _boutHers = _boutAll = 0f; _boutDowns = _boutHits = 0; _p0 = Parries; _d0 = Dodges; _m0 = Missed; _hurtBy.Clear(); _seen.Clear(); _h0 = p.Combat?.HitsLanded ?? 0; _wasDown = false; _boutOn = true;
        _stuckT = 0f; _bestGap = 99f;
    }

    readonly Dictionary<string, (float sum, int lost)> _keptBy = new();
    void BoutEnd(PlayerController p, bool won, bool slow)
    {
        CastRelease(); ReleaseAll(); _boutOn = false; _inFight = false;
        p.Lock?.Release("party bot: bout over");
        foreach (var e in _stage.Spawned.Append(_stage.Captain)) if (e != null && GodotObject.IsInstanceValid(e)) e.QueueFree();
        string kept = _stage.Kept is { } k0 ? $"kept {k0.Kept}% of {k0.Of.Id} (raids {k0.Raids}, driven off {k0.DrivenOff}, blows {k0.Blows}); " : "";
        if (_stage.Kept is { } k1) { var q = _keptBy.GetValueOrDefault(_bout.enc + " " + _bout.with); _keptBy[_bout.enc + " " + _bout.with] = (q.sum + k1.Kept, q.lost + (k1.Lost ? 1 : 0)); if (!k1.Settled) k1.Settle(false); }
        _stage.QueueFree();
        string key = _bout.enc + " " + _bout.with;
        var t = _table.GetValueOrDefault(key);
        _table[key] = (t.won + (won ? 1 : 0), t.tries + 1, t.secs + (won ? _attemptT : 0f), t.hurt + _boutHurt, t.hers + _boutHers, t.all + _boutAll, t.downs + _boutDowns, t.slow + (slow ? 1 : 0));
        Note($"  {_bout.enc} {_bout.with} #{_bout.go}: {(won ? "won" : slow ? "too long" : "lost")} in {_attemptT:0} s, hurt {_boutHurt / p.Health.MaxHealth:0.00} of a bar, {kept}companion's share {(_boutAll > 0f ? _boutHers / _boutAll : 0f):0.00}, downs {_boutDowns}; swings {_seen.Values.Sum(v => v.w)}, flinched {_seen.Values.Sum(v => v.f)}, reels {_seen.Values.Sum(v => v.r)}, broken {_seen.Values.Sum(v => v.b)}, bot blows {p.Combat.HitsLanded - _h0}, hits taken {_boutHits}, parried {Parries - _p0}, dodged {Dodges - _d0}, misread {Missed - _m0}, casts {_stage.Spawned.Where(GodotObject.IsInstanceValid).Select(e => e.GetNodeOrNull<EnemyCaster>("EnemyCaster")).Where(c => c != null).Aggregate("", (a, c) => a + $"{c.Casts}/{c.Fired}/{c.Landed} ")}by {string.Join(" ", _hurtBy.OrderByDescending(h => h.Value).Take(3).Select(h => $"{h.Key}={h.Value:0}"))}");
        if (_table[key].tries == _partyTries) Note(Line(key, p));
        _setupT = 0.5f;
    }

    string Line(string key, PlayerController p)
    {
        var t = _table[key];
        return $"= {key,-26} won {t.won}/{t.tries}{(t.slow > 0 ? $" ({t.slow} too long)" : "")}, {(t.won > 0 ? t.secs / t.won : 0f):0} s a win, hurt {t.hurt / t.tries / p.Health.MaxHealth:0.00} bars, companion {(t.all > 0f ? t.hers / t.all : 0f):P0}, downs {t.downs}{(_keptBy.TryGetValue(key, out var kp) ? $", kept {kp.sum / t.tries:0}%, lost all {kp.lost}" : "")}";
    }

    void PartyFinish(SceneTree tree)
    {
        Done = true; ReleaseAll();
        using (var f = FileAccess.Open(ReportPath, FileAccess.ModeFlags.Write)) f?.StoreString(string.Join("\n", _table.Keys.Select(k => Line(k, DevTools.FindPlayer(tree)))) + "\n");
        tree.Quit(0);
    }
}
