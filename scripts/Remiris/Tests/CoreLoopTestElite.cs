using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Oriid 12/03-04: Wardens as proud leaders with a mind (challenge, rally, contempt, respect and a duel, rage). Tag: elite.</summary>
public partial class CoreLoopTest
{
    async Task EliteTests()
    {
        ReleaseAll();
        await AliveAgain();
        if (OS.GetCmdlineUserArgs().Contains("--elite-squeeze")) { await EliteSqueeze(); return; }
        if (OS.GetCmdlineUserArgs().Contains("--elite-overlap")) { await EliteOverlap(); return; }
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 8);
        var floor = EliteFloor(home, 60f);   // a floor under the test spot, so no foe falls out of the world mid-check (AI thread's fall guard, 12/04)
        P.Health.SetCurrent(P.Health.MaxHealth);
        CombatBarks.ResetTimers();
        var w = EnemyAI.Spawn(_main, "thrall_warden", home + new Vector3(0f, 0f, -7f), Mathf.Pi);
        var h1 = EnemyAI.Spawn(_main, "thrall_pack", home + new Vector3(-3f, 0f, -12f), Mathf.Pi);
        var h2 = EnemyAI.Spawn(_main, "thrall_pack", home + new Vector3(3f, 0f, -12f), Mathf.Pi);
        var hulk = EnemyAI.Spawn(_main, "thrall_hulk", home + new Vector3(0f, 0f, -16f), Mathf.Pi);
        await Frames(3);
        Morale.Link(h1, w); Morale.Link(h2, w);
        hulk.ChainedTo = w;
        hulk.Freeze_(true);

        // ---- leader: on first sight it calls its pack in (rally); it speaks from its own lines
        w.Target = P; w.Enter(AiState.Chase);
        await Frames(4);
        bool voice = CombatBarks.FoeVoice(w) == "thrall_warden" && CombatBarks.HasFoe("thrall_warden", "challenge");
        bool rally = w.Challenges == 1 && CombatBarks.LastEvent == "rally" && h1.Target == (IStealthTarget)P && h1.State is AiState.Chase or AiState.Approach or AiState.Circle;
        Check(voice && rally, "elite A Warden speaks (it keeps a mind) and on first sight calls its pack onto the player",
            $"voice={CombatBarks.FoeVoice(w)} challenges={w.Challenges} event={CombatBarks.LastEvent} h1={h1.State}/{h1.Target?.Body?.Name}", "elite");

        // ---- honour: two parries in a row earn its respect, and the pack holds back while it duels
        CombatBarks.ResetTimers();
        w.Parried(0.05f); w.Parried(0.05f);
        await Frames(2);
        bool respect = w.Dueling && w.Duels == 1 && CombatBarks.LastEvent == "respect";
        h1.GlobalPosition = P.GlobalPosition + new Vector3(-1.4f, 0f, -0.8f); h2.GlobalPosition = P.GlobalPosition + new Vector3(1.4f, 0f, -0.8f);
        bool packStruck = false;
        for (int i = 0; i < 120; i++)
        {
            await Frame();
            if (h1.State is AiState.Windup or AiState.Strike || h2.State is AiState.Windup or AiState.Strike) packStruck = true;
        }
        Check(respect && !packStruck && w.Dueling, "elite Two parries in a row earn its respect: it calls a duel and its pack holds back",
            $"duel={w.Dueling} duels={w.Duels} event={CombatBarks.LastEvent} packStruck={packStruck}", "elite");

        // ---- contempt: a failing player is mocked
        CombatBarks.ResetTimers();
        P.Health.SetCurrent(P.Health.MaxHealth * 0.2f);
        await Frames(3);
        bool contempt = CombatBarks.LastEvent == "contempt";
        P.Health.SetCurrent(P.Health.MaxHealth);
        Check(contempt, "elite It mocks a player under a quarter health", $"event={CombatBarks.LastEvent}", "elite");

        // ---- rage: under half health it ends the duel, slips its Hulk, and rushes (a perilous thrust)
        CombatBarks.ResetTimers();
        hulk.Freeze_(false);
        await Place(home, 0f, 1);
        w.GlobalPosition = home + new Vector3(0f, 0.05f, -6f);
        w.Health.Damage(w.Health.MaxHealth * 0.6f, P);
        await Frames(3);
        bool rage = w.Raging && !w.Dueling && w.RageRushes == 1 && CombatBarks.LastEvent == "wounded_rage" && hulk.ChainedTo == null && !hulk.Unleashed;
        bool peril = w.PerilTellShown;
        float hp0 = P.Health.Current;
        for (int i = 0; i < 150 && w.RageRushHits == 0; i++) await Frame();
        Check(rage && peril && w.RageRushHits == 1 && P.Health.Current < hp0, "elite Under half health it rages: the duel ends, it slips its Hulk's chain, and it rushes with a perilous tell",
            $"rage={w.Raging} duel={w.Dueling} rushes={w.RageRushes} event={CombatBarks.LastEvent} hulkFree={hulk.ChainedTo == null} peril={peril} rushHits={w.RageRushHits} dmg={hp0 - P.Health.Current:0}", "elite");

        bool grounded = new[] { w, h1, h2, hulk }.Where(IsInstanceValid).All(e => e.GlobalPosition.Y > home.Y - 2f);
        Check(grounded, "elite every foe in the Warden fight stayed on the ground (no check read a foe mid-fall)",
            string.Join(" ", new[] { w, h1, h2, hulk }.Where(IsInstanceValid).Select(e => $"{e.Name}:{e.State} {(e.GlobalPosition - home).Snapped(Vector3.One * 0.1f)}")) + $" floor={IsInstanceValid(floor)} player={(P.GlobalPosition - home).Snapped(Vector3.One * 0.1f)}", "elite");
        foreach (var e in new[] { w, h1, h2, hulk }) if (IsInstanceValid(e)) e.QueueFree();
        await Frames(3);
        var lap = await EliteOverlap(12);
        Check(lap.Speed < Constants.OverlapThrow && lap.Far < 12f, "elite a player set down on top of a foe parts from it gently, and the foe stays in the fight", $"fastest={lap.Speed:0.0} m/s farthest={lap.Far:0.0} m", "elite");
        await Place(home, 0f, 2);
        P.Health.SetCurrent(P.Health.MaxHealth);
        CombatBarks.ResetTimers();

        // ---- story hooks (Act 1 Warden scenes, the Pack Law)
        Remiris.Core.StoryFlags.ClearPrefix("warden.test_");
        async Task<(EnemyAI w, EnemyAI a, EnemyAI b)> Squad(string id)
        {
            await Place(home, 0f, 2);
            var ww = EnemyAI.Spawn(_main, "thrall_warden", home + new Vector3(0f, 0f, -3.5f), Mathf.Pi);
            var aa = EnemyAI.Spawn(_main, "thrall_pack", home + new Vector3(-2.6f, 0f, -3.5f), Mathf.Pi);
            var bb = EnemyAI.Spawn(_main, "thrall_pack", home + new Vector3(2.6f, 0f, -3.5f), Mathf.Pi);
            await Frames(3);
            Morale.Link(aa, ww); Morale.Link(bb, ww);
            ww.WardenId = id; ww.Target = P; aa.Target = P; bb.Target = P;
            ww.Enter(AiState.Chase); aa.Enter(AiState.Chase); bb.Enter(AiState.Chase);
            return (ww, aa, bb);
        }
        bool PackSwung(EnemyAI a, EnemyAI b) => a.State is AiState.Windup or AiState.Strike || b.State is AiState.Windup or AiState.Strike;

        // talk, then strike while it talks: no duel, the whole pack, and the flag remembers
        var (t1, ta, tb) = await Squad("test_road");
        t1.BeginTalk(3f);
        bool calmTalk = true;
        for (int i = 0; i < 40; i++) { await Frame(); if (PackSwung(ta, tb) || t1.State is AiState.Windup) calmTalk = false; }
        t1.Health.Damage(5f, P);
        await Frames(2);
        bool struck = t1.StruckFirst && !t1.Talking && !t1.Dueling && Remiris.Core.StoryFlags.Has("warden.test_road.struck_first") && Remiris.Core.StoryFlags.Has("warden.test_road.spoke");
        bool packOn = false;
        for (int i = 0; i < 240 && !packOn; i++) { await Frame(); packOn = PackSwung(ta, tb); }
        Check(calmTalk && struck && packOn, "elite While a Warden talks the pack stands off; strike it mid-speech and there is no duel: the whole pack comes (warden.<id>.struck_first)",
            $"calm={calmTalk} struck={struck} packOn={packOn}", "elite");
        foreach (var e in new[] { t1, ta, tb }) if (IsInstanceValid(e)) e.QueueFree();
        await Frames(2);

        // an answered challenge: the honour duel has no clock and the pack never joins
        P.Health.SetCurrent(P.Health.MaxHealth);
        var (d1, da, db) = await Squad("test_cascade");
        d1.BeginTalk(0.3f);
        bool packJoined = false;
        for (int i = 0; i < 60 * 8; i++) { P.Health.SetCurrent(P.Health.MaxHealth); await Frame(); if (PackSwung(da, db)) packJoined = true; }
        Check(d1.HonourDuel && d1.Dueling && !packJoined && Remiris.Core.StoryFlags.Has("warden.test_cascade.dueled"), "elite An answered challenge is an honour duel: no clock, and the pack never joins (warden.<id>.dueled)",
            $"honour={d1.HonourDuel} dueling={d1.Dueling} packJoined={packJoined}", "elite");

        // the one mercy: the blow that would kill spares the player once; it leaves with its pack
        P.Health.SetCurrent(3f);
        int sp0 = d1.Spares;
        for (int i = 0; i < 400 && d1.Spares == sp0; i++) { await Frame(); }
        bool spared = d1.Spares == 1 && !P.Health.IsDead && P.Health.Current >= 1f && d1.Leaving && Remiris.Core.StoryFlags.Has("warden.test_cascade.spared_player");
        for (int i = 0; i < 60 * 5 && IsInstanceValid(d1); i++) await Frame();
        bool gone = !IsInstanceValid(d1) && !IsInstanceValid(da);
        Check(spared && gone, "elite A Warden's one mercy: the blow that would kill spares the player instead, and it leaves with its pack (warden.<id>.spared_player)",
            $"spares={(IsInstanceValid(d1) ? d1.Spares : 1)} alive={!P.Health.IsDead} hp={P.Health.Current:0} gone={gone}", "elite");
        P.Health.SetCurrent(P.Health.MaxHealth);

        // no blow on the fallen, and no blow on a turned back
        var (f1, fa, fb) = await Squad("test_law");
        P.Stun(3f);
        bool hitDown = false;
        for (int i = 0; i < 150; i++) { await Frame(); if (f1.State is AiState.Windup or AiState.Strike || PackSwung(fa, fb)) hitDown = true; }
        Check(!hitDown && f1.HeldBackFromFallen > 0, "elite The Pack Law: a Warden and its pack never strike a downed player",
            $"swung={hitDown} heldBack={f1.HeldBackFromFallen}", "elite");
        foreach (var e in new[] { f1, fa, fb }) if (IsInstanceValid(e)) e.QueueFree();
        f1 = null;
        await Frames(2);
        P.Stun(0f);

        // the Pack Law, no child (story ruling 12/04, the Prologue corner): a Warden seizes a child by the collar, never strikes
        P.SetChildMode(true);
        await Place(home, 0f, 4);
        P.Health.SetCurrent(P.Health.MaxHealth);
        var cw = EnemyAI.Spawn(_main, "thrall_warden", home + new Vector3(0f, 0f, -2.5f), Mathf.Pi);
        await Frames(3);
        cw.Target = P; cw.Sense.Awareness = 1f; cw.Enter(AiState.Chase);
        float kidHp = P.Health.Current;
        for (int i = 0; i < 300 && cw.Captures == 0; i++) await Frame();
        Check(cw.Captures > 0 && cw.LastAttackKind == ThrallAttack.Grab && cw.Bites == 0 && P.Health.Current >= kidHp,
            "elite The Pack Law, no child: a Warden seizes a child by the collar (a capture), never a strike or bite",
            $"captures={cw.Captures} kind={cw.LastAttackKind} bites={cw.Bites} dmg={kidHp - P.Health.Current:0}", "elite");
        cw.QueueFree();
        await Frames(2);
        P.SetChildMode(false);
        Remiris.Core.StoryFlags.ClearPrefix("warden.test_");
        P.Health.SetCurrent(P.Health.MaxHealth);
        // ---- v10 clean-up: a stream of light blows keeps a Warden guarding for WardenGuardMaxHold at most; then it drops the guard and swings
        {
            P.DebugIFrames(30f);
            var gw = EnemyAI.Spawn(_main, "thrall_warden", P.GlobalPosition + new Vector3(0f, 0f, -1.6f), Mathf.Pi);
            await Frames(3);
            gw.Health.MaxHealth = 9000f; gw.Health.Heal(9000f);
            gw.Target = P; gw.Enter(AiState.Chase);
            float run = 0f, longest = 0f; bool swung = false;
            for (int f = 0; f < 60 * 8; f++)
            {
                if (f % 18 == 0) gw.Health.Damage(4f, P);   // a light blow every 0.3 s
                await Frame();
                run = gw.Stance == EnemyAI.WardenStance.Defense ? run + 1f / 60f : 0f;
                longest = Mathf.Max(longest, run);
                swung |= gw.State is AiState.Windup or AiState.Strike;
            }
            Check(longest > 0.5f && longest <= StealthTuning.WardenGuardMaxHold + 0.3f && swung,
                "elite under a stream of light blows a Warden guards a beat, then drops its guard and swings (no endless turtle)",
                $"longest guard={longest:0.0}s cap={StealthTuning.WardenGuardMaxHold}s swung={swung}", "elite");
            gw.QueueFree();
            P.DebugIFrames(0f);
            await Frames(2);
        }
        floor.QueueFree();
    }

    /// <summary>`--elite-squeeze`: the Warden's rush into its own pack pressed round the player, forty times from slightly different places. Prints
    /// whoever goes through the floor and the frames before it (one full run in many read two of the pack four metres down).</summary>
    async Task EliteSqueeze()
    {
        var home = new Vector3(30f, 0.05f, -55f); var floor = EliteFloor(home, 60f); var rng = new RandomNumberGenerator { Seed = 7 }; int through = 0;
        for (int n = 0; n < 40; n++)
        {
            await Place(home, 0f, 2); P.Health.SetCurrent(P.Health.MaxHealth);
            var w = EnemyAI.Spawn(_main, "thrall_warden", home + new Vector3(0f, 0f, -6f), Mathf.Pi); var pack = new[] { -1f, 1f }.Select(k => EnemyAI.Spawn(_main, "thrall_pack", home + new Vector3(k * rng.RandfRange(0.3f, 1.4f), 0f, rng.RandfRange(-1.6f, 0f)), Mathf.Pi)).ToArray();
            await Frames(2); foreach (var h in pack) { Morale.Link(h, w); h.Target = P; h.Enter(AiState.Chase); } w.Target = P; w.Enter(AiState.Chase); await Frames(rng.RandiRange(4, 60)); w.Health.Damage(w.Health.MaxHealth * 0.6f, P);
            var trail = pack.Select(_ => new System.Collections.Generic.List<string>()).ToArray(); bool fell = false;
            for (int i = 0; i < 170 && !fell; i++) { await Frame(); for (int k = 0; k < 2; k++) if (IsInstanceValid(pack[k])) { var h = pack[k]; trail[k].Add($"{i}:{h.State} {h.GlobalPosition - home:0.00} v={h.LinearVelocity:0.0}"); if (h.GlobalPosition.Y < home.Y - 1f) { fell = true; through++; GD.Print($"[squeeze] {n} {h.Name} went through, warden {w.State} {w.GlobalPosition - home:0.00}\n   " + string.Join("\n   ", trail[k].TakeLast(45))); } } }
            foreach (var e in pack.Append(w)) if (IsInstanceValid(e)) e.QueueFree(); await Frames(2);
        }
        GD.Print($"[squeeze] {through} of 40 went through"); floor.QueueFree();
    }

    /// <summary>The player is set down on top of a foe, forty times from slightly different places (a load, a teleport, a scene's start). Returns the
    /// fastest a foe ever left at and the farthest it went.</summary>
    async Task<(float Speed, float Far)> EliteOverlap(int runs = 40)
    {
        var home = new Vector3(30f, 0.05f, -55f); var floor = EliteFloor(home, 60f); var rng = new RandomNumberGenerator { Seed = 11 }; float speed = 0f, far = 0f;
        for (int n = 0; n < runs; n++)
        {
            await Place(home + Vector3.Right * 9f, 0f, 2); P.Health.SetCurrent(P.Health.MaxHealth);
            var at = new[] { -1f, 1f }.Select(k => home + new Vector3(k * rng.RandfRange(0f, 0.35f), 0f, rng.RandfRange(-0.35f, 0.35f))).ToArray();
            var pack = at.Select((a, k) => EnemyAI.Spawn(_main, "thrall_pack", home + new Vector3(k * 3f - 1.5f, 0f, -4f), Mathf.Pi)).ToArray();
            await Frames(3); foreach (var h in pack) { h.Target = P; h.Enter(AiState.Chase); }
            for (int k = 0; k < 2; k++) pack[k].GlobalPosition = at[k];
            await Place(home, 0f, 1);
            float top = 0f;
            for (int i = 0; i < 60; i++) { await Frame(); foreach (var h in pack) if (IsInstanceValid(h)) { top = Mathf.Max(top, h.LinearVelocity.Length()); far = Mathf.Max(far, (h.GlobalPosition - home).Length()); } }
            if (top > 12f) GD.Print($"[overlap] {n}: {top:0.0} m/s from {at[0] - home:0.00} {at[1] - home:0.00}");
            speed = Mathf.Max(speed, top);
            foreach (var e in pack) if (IsInstanceValid(e)) e.QueueFree(); await Frames(2);
        }
        GD.Print($"[overlap] fastest {speed:0.0} m/s, farthest {far:0.0} m in {runs}"); floor.QueueFree();
        return (speed, far);
    }

    StaticBody3D EliteFloor(Vector3 at, float size)
    {
        var b = new StaticBody3D { Name = "EliteFloor" };
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(size, 1f, size) } });
        _main.AddChild(b); b.GlobalPosition = new Vector3(at.X, at.Y - 0.55f, at.Z);
        return b;
    }
}
