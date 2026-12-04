using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V41AiGym()
    {
        AttackToken.Reset();
        TokenGrid.Reset();
        AiRegistry.Clear();
        AiClaims.Reset();
        AiSquads.Reset();
        StruckList.Reset();

        float ms = AiGym.TimeRegistry(20, 40);
        bool was = AttackToken.Enabled;
        AttackToken.Enabled = true;
        var a = EnemyAI.Spawn(_main, "thrall", P.GlobalPosition + new Vector3(40f, 0.05f, 40f), 0f);
        var b = EnemyAI.Spawn(_main, "thrall", P.GlobalPosition + new Vector3(41f, 0.05f, 40f), 0f);
        await Frames(2);
        bool first = AttackToken.TryTake(a);
        a.DebugForceWindup();
        bool second = AttackToken.TryTake(b);
        AttackToken.Release(a);
        bool again = AttackToken.TryTake(b);
        a.QueueFree(); b.QueueFree(); AttackToken.Reset();
        AttackToken.Enabled = was;
        bool kidCap = first && !second;
        Check(kidCap && again && ms >= 0f && AiGym.LastCsv.Contains("registry"),
            "v4.1 G0 The registry times 20 agents and the kid token cap stays 1",
            $"registry {ms:0.000} ms (guess was 1.0). kid={kidCap} again={again}", "ai");

        ulong kid = 11;
        var p1 = new object();
        var p2 = new object();
        var p3 = new object();
        bool one = TokenGrid.TryTake(p1, kid, true) && !TokenGrid.TryTake(p2, kid, true) && !TokenGrid.TryTake(p3, kid, true) && TokenGrid.Cap(true) == 1;
        TokenGrid.Reset();
        Check(one, "v4.1 G1 Three Pack Hunters on the kid: only one gets the token", $"cap={TokenGrid.Cap(true)}", "ai");

        LiveTuning.Set("ai.attack_token_cap", 2f, "menu");
        ulong adult = 22;
        var w1 = new object();
        var w2 = new object();
        var w3 = new object();
        bool two = TokenGrid.TryTake(w1, adult, false) && TokenGrid.TryTake(w2, adult, false) && !TokenGrid.TryTake(w3, adult, false);
        var slot = TokenGrid.RingSlot(1, Vector3.Zero, Vector3.Forward);
        bool ring = slot.Length() > 2f && slot.Length() < 3.2f;
        LiveTuning.Reset("ai.attack_token_cap", "menu");
        TokenGrid.Reset();
        Check(two && ring, "v4.1 G2 An adult cap of 2 is respected and a waiter takes a front-arc slot",
            $"two={two} slot={slot}", "ai");

        int held = AiScore.Choose(0, 2f, 2.1f, 0.5f);
        int later = AiScore.Choose(0, 2f, 3f, 2.1f);
        var rel = AiRelations.Between(AiFaction.GymA, AiFaction.GymB);
        StruckList.Note(1, 2);
        var relAfter = AiRelations.Between(AiFaction.GymA, AiFaction.GymB);
        bool stable = held == 0 && later == 1 && rel == AiStanding.Enemy && relAfter == rel;
        StruckList.Reset();
        Check(stable, "v4.1 G3 No target flip inside 2 s, and Gym-A versus Gym-B does not drift",
            $"held={held} later={later} rel={rel}", "ai");

        AiClaims.Post(Vector3.Zero, "rock", 7);
        bool during = AiClaims.Investigators() == 1;
        AiClaims.Tick(LiveTuning.Get("ai.claim_seconds", Constants.AiClaimSeconds));
        bool gone = AiClaims.Investigators() == 0;
        AiClaims.Reset();
        Check(during && gone, "v4.1 G4 One investigator holds a claim, and it is gone after its life",
            $"during={during} gone={gone}", "ai");

        var squad = AiSquads.Author("gym", 1, 2, 3);
        string pack = ControlLapse.Phase("pack", LiveTuning.Get("ai.lapse_lost", Constants.AiLapseLost) + LiveTuning.Get("ai.lapse_stall", Constants.AiLapseStall) + 0.1f);
        string hulk = ControlLapse.Phase("hulk", 4f);
        string warden = ControlLapse.Phase("warden", 9f);
        var human = HumanYield.Offer(true, false, "guard", YieldChoice.Spare);
        var kidYield = HumanYield.Offer(true, true, "guard", YieldChoice.Spare);
        var wardenYield = HumanYield.Offer(false, false, "warden", YieldChoice.Kill);
        bool g5 = squad.Members.Count == 3 && pack == "feral" && hulk == "rampage" && warden == "fighting"
                  && human.Yielded && human.SafeFromNpcs && !human.FakeSurrender && !kidYield.Allowed && !wardenYield.Allowed;
        AiSquads.Reset();
        Check(g5, "v4.1 G5 A leader's squad breaks by type: Pack Hunters go feral (Oriid 12/04), Hulks rampage, Wardens keep fighting, and only a human can yield",
            $"pack={pack} hulk={hulk} warden={warden} human={human.Yielded} kid={kidYield.Allowed}", "ai");

        bool joined = AiSquads.TryRally(AiSquads.Author("solo", 9), 10, 3f, 0.2f) == false;
        var alone = AiSquads.All[^1];
        bool g6 = joined && alone.Members.Count == 1;
        AiSquads.Reset();
        Check(g6, "v4.1 G6 A solo stays a solo when nobody has stood in the rally long enough",
            $"members={alone.Members.Count}", "ai");

        bool harshHidden = !StealthTuning.Difficulties[0].NoiseRingAuto && StealthTuning.EasierNoiseRing
                           && StealthTuning.Difficulties[1].NoiseRingAuto;
        Check(harshHidden, "v4.1 S3 The kid noise ring stays hidden on Harsh and shown on Easier",
            $"harsh={StealthTuning.Difficulties[0].NoiseRingAuto} easier={StealthTuning.Difficulties[1].NoiseRingAuto}", "ai");
        await Frames(1);
    }
}
