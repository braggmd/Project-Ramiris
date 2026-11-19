using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Audio;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V75AiLive()
    {
        GymMind.Clear();
        int yields0 = AudioHooks.Count("ai.sfx.guard.yield");
        int lapsePack = AudioHooks.Count("ai.sfx.pack.lapse");
        int lapseHulk = AudioHooks.Count("ai.sfx.hulk.lapse");
        int missing0 = AudioHooks.Missing;
        var guard = GymMind.Spawn(AiFaction.GymA, "guard");
        var kid = GymMind.Spawn(AiFaction.GymB, "guard", kid: true);
        var warden = GymMind.Spawn(AiFaction.GymWild, "warden");
        var pack = GymMind.Spawn(AiFaction.GymA, "pack");
        var hulk = GymMind.Spawn(AiFaction.GymB, "hulk");
        guard.Offer(YieldChoice.Spare);
        var disarmed = GymMind.Spawn(AiFaction.GymA, "guard");
        disarmed.Offer(YieldChoice.Disarm);
        var killed = GymMind.Spawn(AiFaction.GymB, "guard");
        killed.Offer(YieldChoice.Kill);
        kid.Offer(YieldChoice.Spare);
        warden.Offer(YieldChoice.Kill);
        await Frames(8);
        pack.Tick(4f);
        hulk.Tick(4f);
        warden.Tick(4f);
        float lost = LiveTuningGet();
        bool yield = guard.Yielded && guard.Choice == YieldChoice.Spare && guard.Posture > 0.8f && !guard.Attacking && !guard.FakeSurrender
                     && disarmed.Disarmed && disarmed.Posture > 0.8f
                     && killed.Dead && !killed.Attacking
                     && !kid.Yielded && kid.Attacking && !kid.FakeSurrender
                     && !warden.Yielded;
        bool lapse = pack.Lapse == "scatter" && pack.Position.Length() > 0.2f && !pack.Attacking
                     && hulk.Lapse == "rampage" && hulk.Attacking
                     && warden.Lapse == "fighting" && warden.Attacking;
        GymMind.Clear();
        Check(yield && lapse && GymMind.Enabled,
            "v7.5 N1 Gym factions yield or lapse for real: spare, disarm, kill, no kid, no Warden yield, instinct only",
            $"yield={yield} lapse={lapse} packZ={pack.Position.Z:0.00} lost={lost:0.00}", "ai");

        var foe = EnemyAI.Spawn(_main, "thrall", P.GlobalPosition + new Vector3(6f, 0.05f, 4f), 0f);
        await Frames(2);
        foe.Parried(1.2f);
        await Frames(2);
        bool paid = foe.State == AiState.Staggered && foe.ParriedCount == 1 && foe.PostureShown > 0.5f;
        foe.QueueFree();
        Check(paid, "v7.5 N1 A parry staggers the body and drops the weapon",
            $"state={foe.State} posture={foe.PostureShown:0.00}", "ai");

        LeaderOrder.Duel();
        bool told = LeaderOrder.Tell >= LeaderOrder.TellMin && LeaderOrder.Parryable;
        LeaderOrder.Stagger();
        bool cancelled = LeaderOrder.Cancelled;
        LeaderOrder.Flank();
        LeaderOrder.Progress = 0f;
        await Frames(40);
        bool flank = LeaderOrder.Flankers == 1 && LeaderOrder.Aborted;
        LeaderOrder.Burst(harsh: true, adult: true, vsKid: false);
        bool burst = LeaderOrder.ExtraSlots == 1;
        LeaderOrder.Burst(harsh: true, adult: true, vsKid: true);
        bool noKid = LeaderOrder.ExtraSlots == 0;
        LeaderOrder.Burst(harsh: false, adult: true, vsKid: false);
        bool noEasy = LeaderOrder.ExtraSlots == 0;
        LeaderOrder.Retreat(human: true);
        bool heal = LeaderOrder.Healing;
        LeaderOrder.Retreat(human: false);
        bool noThrallHeal = !LeaderOrder.Healing;
        LeaderOrder.Clear();
        Check(told && cancelled && flank && burst && noKid && noEasy && heal && noThrallHeal,
            "v7.5 N4 A duel tell is parryable, a flank is one and aborts, burst is Harsh adults only, heal is humans only",
            $"tell={told} cancel={cancelled} flank={flank} burst={burst} kid={noKid} easy={noEasy} heal={heal}", "ai");

        StoryFlags.Clear();
        bool bare = !StoryFlags.Has(StoryFlags.FestivalAttackSeen);
        StoryFlags.SeeFestivalAttack();
        bool set = StoryFlags.Has(StoryFlags.FestivalAttackSeen);
        StoryFlags.Clear();
        EncounterSpike.ResolveFestival();
        bool through = StoryFlags.Has(EncounterSpike.Done) && StoryFlags.Has(StoryFlags.FestivalAttackSeen);
        StoryFlags.Clear();
        Check(bare && set && through,
            "v7.5 N2 festival_attack_seen has a setter, and the encounter path sets it",
            $"bare={bare} set={set} through={through}", "debug");

        bool bands = HumanMorale.Band(1.4f, 1f, 0f) == MoraleBand.Reckless
                     && HumanMorale.Band(1.3f, 1f, 0f) == MoraleBand.Reckless
                     && HumanMorale.Band(1.0f, 1f, 0f) == MoraleBand.Steady
                     && HumanMorale.Band(0.9f, 1f, 0f) == MoraleBand.Steady
                     && HumanMorale.Band(0.7f, 1f, 0f) == MoraleBand.Defensive
                     && HumanMorale.Band(0.6f, 1f, 0f) == MoraleBand.Defensive
                     && HumanMorale.Band(0.4f, 1f, 0f) == MoraleBand.Broken;
        bool hunt = AiRelations.MayHuntCivilian(AiFaction.GymWild)
                    && !AiRelations.MayHuntCivilian(AiFaction.GymA)
                    && !AiRelations.MayHuntCivilian(AiFaction.GymB)
                    && AiRelations.Between(AiFaction.GymA, AiFaction.GymB) == AiStanding.Enemy;
        bool delay = Mathf.IsEqualApprox(Remiris.Tuning.LiveTuning.Get("ai.despawn_delay"), Constants.AiDespawnDelay);
        bool silent = AudioHooks.Count("ai.sfx.guard.yield") >= yields0 + 3
                      && AudioHooks.Count("ai.sfx.pack.lapse") >= lapsePack + 1
                      && AudioHooks.Count("ai.sfx.hulk.lapse") >= lapseHulk + 1
                      && AudioHooks.Missing == missing0;
        Check(bands && hunt && delay && silent,
            "v7.5 N1 Morale is Reckless, Steady, Defensive, Broken. Only Gym-Wild hunts civilians. Despawn delay is 5 s. Audio stays a silent hook",
            $"bands={bands} hunt={hunt} delay={Remiris.Tuning.LiveTuning.Get("ai.despawn_delay"):0.0} silent={silent}", "ai");

        var hunter = EnemyAI.Spawn(_main, "thrall_pack", P.GlobalPosition + new Vector3(5f, 0.05f, 3f), 0f);
        await Frames(2);
        int tell0 = AudioHooks.Count("ai.sfx.pack.tell");
        LiveBrain.Command(hunter, "duel");
        bool toldPack = AudioHooks.Count("ai.sfx.pack.tell") == tell0 + 1;
        int tell1 = AudioHooks.Count("ai.sfx.pack.tell");
        hunter.Enter(AiState.Windup);
        bool pounce = hunter.Kind == EnemyAI.ThrallKind.PackHunter && hunter.State == AiState.Windup
                      && AudioHooks.Count("ai.sfx.pack.tell") == tell1 + 1;
        var basic = EnemyAI.Spawn(_main, "thrall", P.GlobalPosition + new Vector3(7f, 0.05f, 3f), 0f);
        await Frames(1);
        int tell2 = AudioHooks.Count("ai.sfx.pack.tell");
        basic.Enter(AiState.Windup);
        bool notBasic = AudioHooks.Count("ai.sfx.pack.tell") == tell2;
        hunter.QueueFree();
        basic.QueueFree();
        Check(toldPack && pounce && notBasic,
            "v7.5 N6 ai.sfx.pack.tell fires on a Pack Hunter duel order and on the pounce windup",
            $"duel={toldPack} pounce={pounce} basic={notBasic} count={AudioHooks.Count("ai.sfx.pack.tell")}", "ai");
        await Frames(1);
    }

    static float LiveTuningGet() => Remiris.Tuning.LiveTuning.Get("ai.lapse_lost", Remiris.Shared.Constants.AiLapseLost);
}
