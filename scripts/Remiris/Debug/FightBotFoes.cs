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
/// v10 (12/10): foe mode and the Hulk's hands. One elite at a time on a bare floor, up to FightBotKeeperTries attempts,
/// a row per foe (as Keeper mode):
///   godot --headless --path . --fixed-fps 60 -- --level=pyre --level-nofoes --foe-bot=thrall_hulk,thrall_hulk_claw,thrall_hulk_shield,thrall_warden [--fight-bot-skill=0.75] [--fight-bot-report=PATH]
/// The bot holds Pyre (a player who meets these after the first labyrinth); --keeper-powers=none plays steel only.
/// How it fights a Hulk, as the codex teaches it (read the left hand first):
///   every hand  its front is plate: circle to the back (the neck, the knees) and strike only from there, or when it is
///               winded, jammed or posture-broken; step aside from the charge;
///   bare        the grab is perilous: dodge to the Hulk's left (the player's right);
///   claw        the snap crushes a guard: dodge it, then punish the jammed claw;
///   shield      the bash is blockable: parry it; a Pyre cast heats the iron until the shield drops.
/// </summary>
public sealed partial class FightBot
{
    public List<string> FoeQueue;
    string _foe = "";
    EnemyAI _elite;
    int _bruteTellSeen = -1;
    public int BruteAnswers, BruteParries, BruteDodges, ShieldCasts;

    void FoeTick(SceneTree tree, float dt)
    {
        RunSeconds += dt;
        var p = DevTools.FindPlayer(tree);
        if (p == null) return;
        if (p.ChildMode) p.SetChildMode(false);
        if (!_keeperInit) { KeeperInit(p); BuildBareFloor(tree, p); SetPowersFor("pyre", p); }

        if (_hooked != p.Health)
        {
            _hooked = p.Health;
            p.Health.OnDamaged += (amt, src) =>
            {
                var e = src as EnemyAI;
                var k = e != null ? e.Def.Id + "/" + (e.Kind == EnemyAI.ThrallKind.Hulk ? e.Brute.ToString() : e.State.ToString()) : src?.Name.ToString() ?? "none";
                _hurtBy[k] = _hurtBy.GetValueOrDefault(k) + amt;
            };
        }
        if (_lastHp >= 0f && p.Health.Current < _lastHp) { DamageTaken += _lastHp - p.Health.Current; _keeperDmg += _lastHp - p.Health.Current; }
        _lastHp = p.Health.Current;

        if (_foe.Length == 0)
        {
            if (FoeQueue.Count == 0) { FoeFinish(tree); return; }
            _foe = FoeQueue[0]; FoeQueue.RemoveAt(0);
            _attempt = 0; _keeperDmg = 0f; _tells0 = BruteAnswers; _parries0 = Parries; _dodges0 = Dodges; _missed0 = Missed; _casts0 = ShieldCasts;
            _setupT = 0.5f;
            return;
        }
        if (_setupT >= 0f)
        {
            if (p.Health.IsDead || p.IsStone) return;
            if ((_setupT -= dt) > 0f) return;
            _setupT = -1f;
            SpawnElite(tree, p);
            return;
        }
        if (_elite == null || !GodotObject.IsInstanceValid(_elite) || _elite.Health.IsDead) { FoeRow(true, ""); ClearElite(); _foe = ""; return; }
        _attemptT += dt;
        if (p.Health.IsDead || p.IsStone)
        {
            ReleaseAll();
            if (_elite != null) { ClearElite(); if (_attempt >= Constants.FightBotKeeperTries) { FoeRow(false, "out of tries"); _foe = ""; } else _setupT = 0.5f; }
            return;
        }
        if (_attemptT > Constants.FightBotKeeperAttemptSeconds)
        {
            ClearElite(); p.RespawnAt(_home + Vector3.Up * 0.1f, 0f);
            if (_attempt >= Constants.FightBotKeeperTries) { FoeRow(false, "too long"); _foe = ""; } else _setupT = 0.5f;
            return;
        }
        _inFight = true;
        if (Trace && (_traceT -= dt) <= 0f)
        {
            _traceT = OS.GetCmdlineUserArgs().Contains("--fight-bot-trace-fine") ? 0.1f : 0.5f;
            Note($"  t={_attemptT:0.0} {_elite.Def.Id} state={_elite.State} brute={_elite.Brute} hp={_elite.Health.Current:0}/{_elite.Health.MaxHealth:0} posture={_elite.Posture:0}/{_elite.PostureMax:0} gap={_elite.GlobalPosition.DistanceTo(p.GlobalPosition):0.0} player hp={p.Health.Current:0} react={_elite.LastReaction} [{string.Join(",", _elite.Reactions.Select(kv => kv.Key + ":" + kv.Value))}]");
        }
        Pilot(p, new List<EnemyAI> { _elite }, dt);
    }
    public static bool Trace => OS.GetCmdlineUserArgs().Contains("--fight-bot-trace");
    float _traceT;

    void BuildBareFloor(SceneTree tree, PlayerController p)
    {
        _home = new Vector3(4000f, 400f, 4000f);
        var body = new StaticBody3D { Name = "FoeBotFloor" };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(80f, 1f, 80f) } });
        body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(80f, 1f, 80f) } });
        tree.CurrentScene.AddChild(body);
        body.GlobalPosition = _home + Vector3.Down * 0.5f;
    }

    void SpawnElite(SceneTree tree, PlayerController p)
    {
        p.RespawnAt(_home + Vector3.Up * 0.1f, 0f);
        p.SetReturnPoint(_home + Vector3.Up * 0.1f, 0f);
        p.Health.SetCurrent(p.Health.MaxHealth);
        _elite = EnemyAI.Spawn(tree.CurrentScene, _foe is "lead" or "guard" || _foe.StartsWith("duel:") ? "cultist" : _foe, _home + new Vector3(0f, 0.1f, -10f), Mathf.Pi);   // facing the player: a fair fight, no sneak hits
        // 12/30: the streets' own elites, dressed as they stand there: lead, guard, duel:hale, duel:arkwright:1
        if (_foe is "lead" or "guard") Remiris.Levels.StreetDangers.Tough(_elite, _foe == "lead" ? Constants.StreetLeadHealth : Constants.StreetGuardHealth);
        else if (_foe.StartsWith("duel:")) { var f = _foe.Split(':'); Remiris.Levels.StreetDuels.Dress(_elite, Remiris.Levels.StreetDuels.Read()[f[1]].Leads[f.Length > 2 ? int.Parse(f[2]) : 0]); }
        _elite.Target = p;
        _elite.Enter(AiState.Chase);
        DefeatRules.NewFight();
        _attempt++; _attemptT = 0f; _bossInWindup = false; _bruteTellSeen = -1;
        Note($"foe {_foe}: attempt {_attempt} (health {_elite.Health.MaxHealth:0}, skill {Skill:0.00}, powers {string.Join("/", PowersHeld.Select(Affinity.Name))})");
    }

    void ClearElite()
    {
        CastRelease();
        if (_elite != null && GodotObject.IsInstanceValid(_elite)) _elite.QueueFree();
        _elite = null;
        ReleaseAll();
    }

    void FoeRow(bool won, string why)
    {
        var e = _elite;
        var row = new Godot.Collections.Dictionary
        {
            ["foe"] = _foe, ["won"] = won, ["attempts"] = _attempt, ["seconds"] = won ? _attemptT : 0f, ["damage_taken"] = _keeperDmg,
            ["tells_answered"] = BruteAnswers - _tells0, ["parries"] = Parries - _parries0, ["dodges"] = Dodges - _dodges0,
            ["missed_on_purpose"] = Missed - _missed0, ["shield_casts"] = ShieldCasts - _casts0, ["skill"] = Skill, ["why"] = why,
        };
        if (e != null && GodotObject.IsInstanceValid(e))
        {
            row["weak_spot_hits"] = e.WeakSpotHits; row["deflects"] = e.ArmourDeflects; row["jams"] = e.Jams; row["shield_dropped"] = e.ShieldDropped;
        }
        row["hurt_by"] = string.Join(", ", _hurtBy.OrderByDescending(h => h.Value).Select(h => $"{h.Key} {h.Value:0}"));
        _keeperRows.Add(row);
        Note($"foe {_foe}: {(won ? "WON" : "lost")} after {_attempt} attempt(s){(won ? $", last {_attemptT:0} s" : "")}, damage {_keeperDmg:0}, answered {BruteAnswers - _tells0}{(why.Length > 0 ? " (" + why + ")" : "")}; hurt by {row["hurt_by"]}");
        _hurtBy.Clear();
    }

    void FoeFinish(SceneTree tree)
    {
        Done = true; ReleaseAll();
        var report = new Godot.Collections.Dictionary { ["skill"] = Skill, ["foes"] = _keeperRows, ["run_seconds"] = RunSeconds };
        using (var f = FileAccess.Open(ReportPath, FileAccess.ModeFlags.Write)) f?.StoreString(EngineCalls.Json(report, "  "));
        Note($"foe run done: {_keeperRows.Count} foes, report {ReportPath}");
        tree.Quit(0);
    }

    /// <summary>A Hulk in reach: answer its tell by its hand, heat a shield, and work round to its back. True when it used
    /// the frame.</summary>
    bool BruteTick(PlayerController p, List<EnemyAI> foes, float dt)
    {
        var h = foes.FirstOrDefault(e => e.Kind == EnemyAI.ThrallKind.Hulk && !Boss(e) && e.GlobalPosition.DistanceTo(p.GlobalPosition) <= 14f);
        if (h == null) return false;
        if (h.Unleashed) return false;   // 1/1: berserk it has no smash, charge or plate to play round: read its swing like any foe's, and strike while it is bent over
        float dist = h.GlobalPosition.DistanceTo(p.GlobalPosition);
        // the tell: one answer per wind-up
        int tellId = h.BruteSmashes + h.BruteCharges + h.HandMoves + h.Stamps;
        if (h.BossTellLeft > 0f && tellId != _bruteTellSeen && dist <= 9f)
        {
            bool peril = h.BossPeril != Peril.None;
            if (h.BossTellLeft <= (peril ? Constants.FightBotDodgeLead : Constants.FightBotParryLead))
            {
                _bruteTellSeen = tellId;
                if (_rng.Randf() > Skill) { Missed++; return false; }
                BruteAnswers++;
                Hold(InputActions.MoveForward, false); Hold(InputActions.HandLeft, false);
                if (peril)
                {   // grab, snap, charge: step aside (to the Hulk's left = the player's right, which slips the grab)
                    _dodgeDir = InputActions.MoveRight;
                    Hold(_dodgeDir, true); Hold(InputActions.Dodge, true); _dodgeFrames = 6; Dodges++; BruteDodges++;
                }
                else { Hold(InputActions.Context, true); Parries++; BruteParries++; }
                return true;
            }
        }
        // a shield up and Pyre in hand: heat it until it drops
        if (h.Hand == EnemyAI.HulkHand.Shield && !h.ShieldDropped && PowersHeld.Contains(Polarity.Thermal) && Skill >= _rng.Randf() * 0.5f + 0.25f)
        {
            int before = Casts;
            bool used = CastAt(p, Polarity.Thermal, h.GlobalPosition, dt);
            if (Casts > before) ShieldCasts++;
            if (used) return true;
        }
        // open (winded, jammed, broken): strike from anywhere
        if (h.BruteOpen) { Steer(p, h.GlobalPosition, Constants.FightBotStrikeRange + h.Def.Radius, dt); return true; }
        // otherwise round to its back: step the angle round the Hulk toward behind it, strike only once there
        var from = (p.GlobalPosition - h.GlobalPosition) with { Y = 0f };
        if (from.LengthSquared() < 0.01f) from = -h.Forward;
        float aP = Mathf.Atan2(from.X, from.Z), aBack = Mathf.Atan2(-h.Forward.X, -h.Forward.Z);
        float diff = Mathf.Wrap(aBack - aP, -Mathf.Pi, Mathf.Pi);
        bool behind = Mathf.Abs(diff) < Mathf.DegToRad(50f);
        if (behind) { Steer(p, h.GlobalPosition, Constants.FightBotStrikeRange + h.Def.Radius, dt); return true; }
        float step = Mathf.Sign(diff) * Mathf.Min(Mathf.Abs(diff), Mathf.DegToRad(50f));
        float r = Mathf.Max(h.Def.Radius + 2.2f, Mathf.Min(from.Length(), 4f));
        var at = h.GlobalPosition + new Vector3(Mathf.Sin(aP + step), 0f, Mathf.Cos(aP + step)) * r;
        Steer(p, at, 0.6f, dt, swing: false);
        return true;
    }
}
