using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Debugging;

/// <summary>
/// v10 job 7 (12/10): Keeper mode. The bot fights each Keeper on its own, on a bare test floor, as the campaign's Keeper
/// fight sets it up (the boss file's health and ward, its arena pieces, every move). A defeat is the real one: stone, the
/// 3 s restart, the fight reset (a fresh Keeper). It stops a Keeper at a win or after FightBotKeeperTries attempts and
/// writes one row per Keeper: won, attempts, the winning attempt's seconds, damage taken, tells read, parries, dodges.
///   godot --headless --path . --fixed-fps 60 -- --keeper-bot=all|pyre,hoarfrost,... [--fight-bot-skill=0.6]
/// The report goes to the path in --fight-bot-report=PATH (default user://keeper_bot.json).
/// The bot uses only steel, parries and dodges: a Keeper that needs a power to open is reported as such.
/// </summary>
public sealed partial class FightBot
{
    public List<string> KeeperQueue;
    readonly Godot.Collections.Array _keeperRows = new();
    string _keeper = "";
    EnemyAI _boss;
    int _attempt, _attemptDeaths;
    float _attemptT, _keeperDmg, _setupT = -1f;
    int _tells0, _parries0, _dodges0, _missed0, _casts0, _wardCasts0, _bellCasts0, _postCasts0, _known0, _unknown0;
    Vector3 _home;

    static string KeeperReportPath()
    {
        foreach (var a in OS.GetCmdlineUserArgs()) if (a.StartsWith("--fight-bot-report=")) return a["--fight-bot-report=".Length..];
        return "user://keeper_bot.json";
    }

    static List<string> KeeperList(string arg)
        => arg == "all" ? Campaign.Keepers.Keys.ToList() : arg == "trials" ? Campaign.Keepers.Keys.Select(k => "trial_" + k).ToList()
        : arg.Split(',').Select(x => x.Trim()).Where(x => Campaign.Keepers.ContainsKey(x) || FileAccess.FileExists(BossData.Folder + x + ".json")).ToList();
    /// <summary>12/31: a queue entry is a Keeper's labyrinth ("pyre"), a King's Trial ("trial_pyre", in the same hall) or any other boss file
    /// ("hunt_thunderhoof", in the Linesman's yard, with the powers held by then).</summary>
    static string HallOf(string entry) => Campaign.Keepers.ContainsKey(entry) ? entry : entry.StartsWith("trial_") ? entry["trial_".Length..] : "volt";

    void KeeperTick(SceneTree tree, float dt)
    {
        RunSeconds += dt;
        var p = DevTools.FindPlayer(tree);
        if (p == null) return;
        if (p.ChildMode) p.SetChildMode(false);
        if (!_keeperInit) KeeperInit(p);

        // deaths and damage (and who dealt it: a move, the arena, the ground)
        if (_hooked != p.Health)
        {
            _hooked = p.Health;
            p.Health.OnDamaged += (amt, src) =>
            {
                var mv = (src as EnemyAI)?.GetNodeOrNull<BossRunner>("BossRunner")?.Moves;
                var k = src is EnemyAI ? (mv?.Current?.Id ?? (src as EnemyAI).Def.Id) + "/" + (mv?.Now.ToString() ?? "") : src?.Name.ToString() ?? "none";
                _hurtBy[k] = _hurtBy.GetValueOrDefault(k) + amt;
            };
        }
        bool dead = p.Health.IsDead;
        if (dead && !_wasDead) { Deaths++; _attemptDeaths++; }
        _wasDead = dead;
        if (_lastHp >= 0f && p.Health.Current < _lastHp) { DamageTaken += _lastHp - p.Health.Current; _keeperDmg += _lastHp - p.Health.Current; }
        _lastHp = p.Health.Current;

        if (_keeper.Length == 0)
        {
            if (KeeperQueue.Count == 0) { KeeperFinish(tree); return; }
            _keeper = KeeperQueue[0]; KeeperQueue.RemoveAt(0);
            _attempt = 0; _keeperDmg = 0f; _casts0 = Casts; _wardCasts0 = WardCasts; _bellCasts0 = BellCasts; _postCasts0 = PostCasts; _known0 = WardsKnown; _unknown0 = WardsMissed; _tells0 = BossTells; _parries0 = BossParries; _dodges0 = BossDodges; _missed0 = Missed;
            _setupT = 0.5f;
            return;
        }
        if (_setupT >= 0f)
        {   // between attempts: a fresh Keeper once the player stands again
            if (p.Health.IsDead || p.IsStone) return;
            if ((_setupT -= dt) > 0f) return;
            _setupT = -1f;
            if (!BuildHall(tree, p) || !SpawnKeeper(tree, p)) { Row(false, "no boss file, hall or fight"); _keeper = ""; }
            return;
        }
        if (_boss == null || !GodotObject.IsInstanceValid(_boss) || _boss.Health.IsDead)
        {   // the Keeper fell
            Row(true, ""); ClearBoss(); _keeper = ""; return;
        }
        _attemptT += dt;
        if (p.Health.IsDead || p.IsStone)
        {   // a defeat: the restart puts the player back; the fight resets with a fresh Keeper
            ReleaseAll();
            if (_boss != null) Note($"keeper {_keeper}: attempt {_attempt} down after {_attemptT:0} s; Keeper at {_boss.Health.Current:0}/{_boss.Health.MaxHealth:0}{BellNote()}");
            if (_boss != null) { ClearBoss(); if (_attempt >= Constants.FightBotKeeperTries) { Row(false, "out of tries"); _keeper = ""; } else _setupT = 0.5f; }
            return;
        }
        if (_attemptT - dt < _standoffAt && _attemptT >= _standoffAt)
        {   // 12/31: nobody has hurt anybody for a while: say where both stand, so a stall can be told from a hard fight
            if (_boss.Health.Current >= _boss.Health.MaxHealth && p.Health.Current >= p.Health.MaxHealth)
                Note($"keeper {_keeper}: a stand-off after {_attemptT:0} s; player at {p.GlobalPosition - _home:0.0} floor={p.IsOnFloor()}, Keeper at {_boss.GlobalPosition - _home:0.0} state={_boss.State} v={_boss.LinearVelocity:0.0}, target={(_boss.Target?.Body as Node)?.Name}, in the way: {InTheWay(p)}, move {_boss.GetNodeOrNull<BossRunner>("BossRunner")?.Moves?.Now}");
            _standoffAt += 20f;
        }
        if (_attemptT > Constants.FightBotKeeperAttemptSeconds)
        {   // too long: count it as a loss (the bot can't open this one)
            ClearBoss(); p.RespawnAt(_home + Vector3.Up * 0.1f, 0f);
            if (_attempt >= Constants.FightBotKeeperTries) { Row(false, "too long"); _keeper = ""; } else _setupT = 0.5f;
            return;
        }
        _inFight = true;
        Pilot(p, new List<EnemyAI> { _boss }, dt);
    }

    string BellNote()
    {
        var f = Arena != null && GodotObject.IsInstanceValid(Arena) ? Arena.GetNodeOrNull<Remiris.Levels.BellFight>("BellFight") : null;
        var mv = _boss != null && GodotObject.IsInstanceValid(_boss) ? _boss.GetNodeOrNull<BossRunner>("BossRunner")?.Moves : null;
        string waves = mv == null ? "" : $", waves hit {mv.WaveHits} jumped {mv.WaveJumped}";
        return f == null ? waves : $"; bells answered {f.Stuns}, missed {f.Misses}, patterns run {f.Opens}{waves}";
    }

    static string InTheWay(PlayerController p)
    {
        var s = string.Join(" | ", Enumerable.Range(0, p.GetSlideCollisionCount()).Select(i => p.GetSlideCollision(i).GetCollider() as Node).Where(n => n != null).Select(n => n.GetPath().ToString()).Distinct());
        return s.Length > 0 ? s : "nothing";
    }

    bool _keeperInit;
    float _standoffAt = 20f;
    Remiris.Levels.Blockout _hall;

    void KeeperInit(PlayerController p)
    {
        _keeperInit = true;
        EnemyWard.Enabled = true;
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            if (a.StartsWith("--keeper-tune=") && a["--keeper-tune=".Length..].Split(',') is { Length: 2 } kt)
            {   // try numbers without a rebuild
                BossRunner.KeeperHealthTry = float.Parse(kt[0], System.Globalization.CultureInfo.InvariantCulture);
                BossRunner.KeeperDamageTry = float.Parse(kt[1], System.Globalization.CultureInfo.InvariantCulture);
                Note($"keeper tune: health x{kt[0]}, damage x{kt[1]}");
            }
            if (a.StartsWith("--keeper-powers=")) PowerMode = a["--keeper-powers=".Length..];
        }
        Remiris.Player.StanceMode.ArmCombat();
    }

    /// <summary>The Keeper's own labyrinth hall, built fresh for each attempt far from the start level (its arena pieces,
    /// kit and dais as the campaign has them), with the powers the player holds there.</summary>
    bool BuildHall(SceneTree tree, PlayerController p)
    {
        if (_hall != null && GodotObject.IsInstanceValid(_hall)) { _hall.QueueFree(); }
        _hall = Remiris.Levels.Blockout.Build(tree.CurrentScene, HallOf(_keeper), new Vector3(4000f, 400f, 4000f), p, spawnFoes: false);
        if (_hall?.Data?.Keeper == null) return false;
        _home = _hall.Entry(_hall.Data.Keeper.Id);
        Arena = Campaign.Keepers.ContainsKey(_keeper) ? _hall.Arena : null;   // a King's Trial meets its beast at the sides, away from the Keeper's bells and posts
        SetPowersFor(HallOf(_keeper), p);
        return true;
    }

    bool SpawnKeeper(SceneTree tree, PlayerController p)
    {
        var errs = new List<string>();
        var data = BossData.Load(Campaign.Keepers.TryGetValue(_keeper, out var k) ? k.Boss : _keeper, errs);
        if (data == null || errs.Count > 0 || data.NoFight) return false;
        var (spot, _) = _hall.KeeperSpot;
        p.RespawnAt(_home + Vector3.Up * 0.1f, 0f);
        p.SetReturnPoint(_home + Vector3.Up * 0.1f, 0f);
        p.Health.SetCurrent(p.Health.MaxHealth);
        Campaign.EnsureRamiriCrystal(p);   // 12/16: as past the Awakening in the story (the old magazines stopped the bot's casts for good after fifteen)
        p.Energy?.Restore(p.Energy.MaxEnergy);
        _boss = EnemyAI.Spawn(tree.CurrentScene, data.Body, spot, 0f);
        _boss.TakesTurns = false;
        var runner = BossRunner.Attach(_boss, data, p, pol => PowersHeld.Contains(pol));
        if (Arena != null) Campaign.AttachKeeperFight(_hall, runner);
        if (Arena != null && GodotObject.IsInstanceValid(Arena)) { Arena.PlaceDais(spot, _home); Arena.Wake(); }
        DefeatRules.NewFight();
        _attempt++; _attemptT = 0f; _standoffAt = 20f; _attemptDeaths = 0; _brazier = null; _bossInWindup = false; _wardRoll = -1; _bellCast = -1;
        Note($"keeper {_keeper}: attempt {_attempt} (health {data.Health}, skill {Skill:0.00}, powers {string.Join("/", PowersHeld.Select(Remiris.Story.Affinity.Name))})");
        return true;
    }

    void ClearBoss()
    {
        if (_boss != null && GodotObject.IsInstanceValid(_boss)) _boss.QueueFree();
        CastRelease();
        _boss = null;
        foreach (var b in Brazier.All.ToList()) if (GodotObject.IsInstanceValid(b)) b.QueueFree();
        ReleaseAll();
    }

    void Row(bool won, string why)
    {
        var row = new Godot.Collections.Dictionary
        {
            ["keeper"] = _keeper, ["won"] = won, ["attempts"] = _attempt, ["seconds"] = won ? _attemptT : 0f, ["damage_taken"] = _keeperDmg,
            ["tells"] = BossTells - _tells0, ["parries"] = BossParries - _parries0, ["dodges"] = BossDodges - _dodges0, ["missed_on_purpose"] = Missed - _missed0,
            ["skill"] = Skill, ["why"] = why, ["powers"] = string.Join("/", PowersHeld.Select(Remiris.Story.Affinity.Name)),
            ["casts"] = Casts - _casts0, ["ward_casts"] = WardCasts - _wardCasts0, ["bell_casts"] = BellCasts - _bellCasts0, ["post_casts"] = PostCasts - _postCasts0,
            ["wards_known"] = WardsKnown - _known0, ["wards_missed"] = WardsMissed - _unknown0,
        };
        row["hurt_by"] = string.Join(", ", _hurtBy.OrderByDescending(h => h.Value).Select(h => $"{h.Key} {h.Value:0}"));
        _keeperRows.Add(row);
        Note($"keeper {_keeper}: {(won ? "WON" : "lost")} after {_attempt} attempt(s){(won ? $", last {_attemptT:0} s" : "")}, damage {_keeperDmg:0}, tells {BossTells - _tells0}, parries {BossParries - _parries0}, dodges {BossDodges - _dodges0}{(why.Length > 0 ? " (" + why + ")" : "")}; hurt by {row["hurt_by"]}");
        _hurtBy.Clear();
    }

    void KeeperFinish(SceneTree tree)
    {
        Done = true; ReleaseAll();
        var report = new Godot.Collections.Dictionary { ["skill"] = Skill, ["keepers"] = _keeperRows, ["run_seconds"] = RunSeconds };
        using (var f = FileAccess.Open(ReportPath, FileAccess.ModeFlags.Write)) f?.StoreString(EngineCalls.Json(report, "  "));
        Note($"keeper run done: {_keeperRows.Count} keepers, report {ReportPath}");
        tree.Quit(0);
    }
}
