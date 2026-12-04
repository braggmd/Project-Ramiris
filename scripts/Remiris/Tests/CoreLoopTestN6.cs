using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V75LiveBrain()
    {
        LiveTuning.Reset("ai.live_brain");
        bool on = LiveBrain.Enabled && Mathf.IsEqualApprox(LiveTuning.Get("ai.live_brain"), 1f);

        var spare = EnemyAI.Spawn(_main, "handler", P.GlobalPosition + new Vector3(24f, 0.05f, 24f), 0f);
        var disarm = EnemyAI.Spawn(_main, "handler", P.GlobalPosition + new Vector3(26f, 0.05f, 24f), 0f);
        var killed = EnemyAI.Spawn(_main, "handler", P.GlobalPosition + new Vector3(28f, 0.05f, 24f), 0f);
        var kid = EnemyAI.Spawn(_main, "handler", P.GlobalPosition + new Vector3(30f, 0.05f, 24f), 0f);
        var warden = EnemyAI.Spawn(_main, "thrall_warden", P.GlobalPosition + new Vector3(32f, 0.05f, 24f), 0f);
        LiveBrain.SetKid(kid, true);
        bool spareOk = LiveBrain.Offer(spare, YieldChoice.Spare);
        bool disarmOk = LiveBrain.Offer(disarm, YieldChoice.Disarm);
        bool killOk = LiveBrain.Offer(killed, YieldChoice.Kill);
        bool kidNo = !LiveBrain.Offer(kid, YieldChoice.Spare) && !LiveBrain.Yielded(kid);
        bool wardenNo = !LiveBrain.Offer(warden, YieldChoice.Kill) && !LiveBrain.Yielded(warden);
        await Frames(8);
        bool yield = on && spareOk && LiveBrain.Yielded(spare) && LiveBrain.TagOf(spare).Contains("YIELD")
                     && disarmOk && LiveBrain.Disarmed(disarm) && !disarm.Health.IsDead
                     && killOk && (killed.Health.IsDead || LiveBrain.DeadFromYield(killed))
                     && kidNo && wardenNo;
        Check(yield,
            "v7.5 N6 A live handler yields to spare, disarm, or kill. A kid and a Warden are refused",
            $"spare={spareOk} disarm={disarmOk} kill={killOk} kid={kidNo} warden={wardenNo} tag={LiveBrain.TagOf(spare)}", "ai");

        LiveBrain.SetScare(spare, 1.4f, 1f, 0f);
        LiveBrain.SetScare(disarm, 1.0f, 1f, 0f);
        LiveBrain.SetScare(kid, 0.7f, 1f, 0f);
        LiveBrain.SetScare(warden, 0.4f, 1f, 0f);
        bool bands = LiveBrain.BandOf(spare) == MoraleBand.Reckless
                     && LiveBrain.BandOf(disarm) == MoraleBand.Steady
                     && LiveBrain.BandOf(kid) == MoraleBand.Defensive
                     && LiveBrain.BandOf(warden) == MoraleBand.Broken;
        Check(bands, "v7.5 N6 Live enemies show the four morale bands",
            $"reckless={LiveBrain.BandOf(spare)} steady={LiveBrain.BandOf(disarm)} defensive={LiveBrain.BandOf(kid)} broken={LiveBrain.BandOf(warden)}", "ai");

        var lead = EnemyAI.Spawn(_main, "thrall_warden", P.GlobalPosition + new Vector3(40f, 0.05f, -40f), 0f);
        var pack = EnemyAI.Spawn(_main, "thrall_pack", lead.GlobalPosition + new Vector3(2f, 0f, 0f), 0f);
        var hulk = EnemyAI.Spawn(_main, "thrall_hulk", lead.GlobalPosition + new Vector3(-2f, 0f, 0f), 0f);
        var hold = EnemyAI.Spawn(_main, "thrall_warden", lead.GlobalPosition + new Vector3(0f, 0f, 3f), 0f);
        pack.Lead = lead;
        hulk.ChainedTo = lead;
        await Frames(2);
        lead.Health.Damage(10000f, null);
        LiveBrain.DropController(pack);
        LiveBrain.DropController(hulk);
        var packAt = pack.GlobalPosition;
        await Frames(300);
        // v9 AI 12/04 (Oriid, Halo's Grunts): a lone leaderless Pack Hunter goes feral, runs, and despawns once clear
        bool packGone = !IsInstanceValid(pack) || pack.IsQueuedForDeletion();
        string packLapse = packGone ? "escaped" : LiveBrain.LapseOf(pack);
        float packMoved = packGone ? 99f : pack.GlobalPosition.DistanceTo(packAt);
        bool lapse = (packGone ? Squads.Escaped > 0 : packLapse == "feral" && Squads.IsRouted(pack) && packMoved > 1f)
                     && LiveBrain.LapseOf(hulk) == "rampage" && hulk.Unleashed
                     && LiveBrain.LapseOf(hold) == "fighting" && hold.State != AiState.Dead;
        Check(lapse,
            "v7.5 N6 Live Pack Hunters go feral and a lone one runs (Oriid 12/04), Hulks rampage, and Wardens hold",
            $"pack={packLapse} moved={packMoved:0.00} hulk={LiveBrain.LapseOf(hulk)} unleashed={hulk.Unleashed} warden={LiveBrain.LapseOf(hold)}", "ai");

        var tell = EnemyAI.Spawn(_main, "handler", P.GlobalPosition + new Vector3(-24f, 0.05f, 20f), 0f);
        LiveBrain.Command(tell, "duel");
        await Frames(8);
        bool told = LiveBrain.TellOf(tell) >= LeaderOrder.TellMin && LiveBrain.Parryable(tell) && tell.State == AiState.Windup;
        tell.Parried(1.2f);
        await Frames(2);
        bool cancelled = LiveBrain.Cancelled(tell) && tell.State == AiState.Staggered;

        var flanker = EnemyAI.Spawn(_main, "handler", P.GlobalPosition + new Vector3(-28f, 0.05f, 20f), 0f);
        LiveBrain.Command(flanker, "flank");
        await Frames(40);
        bool flank = LiveBrain.Flankers == 1 && LiveBrain.Aborted(flanker);

        var burster = EnemyAI.Spawn(_main, "handler", P.GlobalPosition + new Vector3(-32f, 0.05f, 20f), 0f);
        LiveBrain.Command(burster, "burst", harsh: true, adult: true, vsKid: false);
        bool burst = LiveBrain.ExtraSlots(burster) == 1;
        LiveBrain.Command(burster, "burst", harsh: false, adult: true, vsKid: false);
        bool noEasy = LiveBrain.ExtraSlots(burster) == 0;
        if (!P.ChildMode) P.DebugUi.SetChildMode(true);
        LiveBrain.Command(burster, "burst", harsh: true, adult: true, vsKid: true);
        bool noKid = LiveBrain.ExtraSlots(burster) == 0;
        if (P.ChildMode) P.DebugUi.SetChildMode(false);

        var healer = EnemyAI.Spawn(_main, "handler", P.GlobalPosition + new Vector3(-36f, 0.05f, 20f), 0f);
        float before = healer.Health.Current;
        healer.Health.Damage(10f, null);
        LiveBrain.Command(healer, "retreat");
        await Frames(4);
        bool heal = LiveBrain.Healing(healer) && healer.Health.Current > before - 9.5f;
        var beast = EnemyAI.Spawn(_main, "thrall_pack", P.GlobalPosition + new Vector3(-38f, 0.05f, 20f), 0f);
        float beastHp = beast.Health.Current;
        LiveBrain.Command(beast, "retreat");
        await Frames(4);
        bool noBeast = !LiveBrain.Healing(beast) && Mathf.IsEqualApprox(beast.Health.Current, beastHp);
        Check(told && cancelled && flank && burst && noEasy && noKid && heal && noBeast,
            "v7.5 N6 Live leader orders: a duel tell, one flanker, a Harsh burst, and retreat-to-heal for humans",
            $"tell={told} cancel={cancelled} flank={flank} burst={burst} easy={noEasy} kid={noKid} heal={heal} beast={noBeast}", "ai");

        var yard = YardActor.Spawn(_main, YardActor.Kind.Guard, P.GlobalPosition + new Vector3(18f, 0.05f, -18f), P);
        bool yardYield = LiveBrain.Offer(yard, YieldChoice.Spare) && LiveBrain.Yielded(yard);
        await Frames(6);
        bool yardHeld = yard.Phase == YardActor.Step.Idle || yard.Phase == YardActor.Step.Guard || LiveBrain.Yielded(yard);
        Check(yardYield && yardHeld && LiveBrain.Registered > 0,
            "v7.5 N6 The yard spawn path uses the same yield",
            $"yield={yardYield} phase={yard.Phase} registered={LiveBrain.Registered}", "ai");

        LiveTuning.Set("ai.live_brain", 0f, "menu");
        var old = EnemyAI.Spawn(_main, "handler", P.GlobalPosition + new Vector3(12f, 0.05f, -30f), 0f);
        var oldAt = old.GlobalPosition;
        bool refused = !LiveBrain.Offer(old, YieldChoice.Spare) && !LiveBrain.Yielded(old);
        LiveBrain.DropController(old);
        LiveBrain.Command(old, "duel");
        await Frames(20);
        bool legacy = !LiveBrain.Enabled && refused && old.State != AiState.Windup && old.GlobalPosition.DistanceTo(oldAt) < 3f && !old.Health.IsDead;
        LiveTuning.Reset("ai.live_brain");
        Check(legacy && LiveBrain.Enabled,
            "v7.5 N6 Turning ai.live_brain off restores the legacy tick",
            $"refused={refused} state={old.State} moved={old.GlobalPosition.DistanceTo(oldAt):0.00}", "ai");

        LiveBrain.ResetPerf();
        var crowd = new EnemyAI[20];
        for (int i = 0; i < crowd.Length; i++)
            crowd[i] = EnemyAI.Spawn(_main, "thrall", new Vector3(-20f + i * 1.5f, 0.05f, -55f), 0f);
        await Frames(30);
        float frameMs = LiveBrain.PeakFrameMs;
        foreach (var e in crowd) e.QueueFree();
        Check(frameMs >= 0f && frameMs < 8f,
            "v7.5 N6 Twenty live enemies stay under 8 ms of brain time on this machine",
            $"peak={frameMs:0.000} ms last={LiveBrain.LastFrameMs:0.000} ms. Steam Deck UNVERIFIED", "ai");

        foreach (var n in new Node[] { spare, disarm, killed, kid, warden, lead, pack, hulk, hold, tell, flanker, burster, healer, beast, yard, old })
            if (n != null && GodotObject.IsInstanceValid(n)) n.QueueFree();
        await Frames(2);
    }
}
