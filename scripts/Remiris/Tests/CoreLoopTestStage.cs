using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Staging the quest thread's encounters (data/encounters): bodies for every kind, waves, cues, chains,
/// captains and the win rules. Tag: stage.</summary>
public partial class CoreLoopTest
{
    async Task StageTests()
    {
        ReleaseAll();
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 8);
        P.Health.SetCurrent(P.Health.MaxHealth);
        P.Health.GodMode = true;
        Encounters.Reset();
        var talks = new List<string>();
        EncounterStage.PlayTalk = id => talks.Add(id);
        EncounterStage st = null;
        async Task Done()
        {
            if (st != null) { foreach (var e in st.Spawned) if (IsInstanceValid(e)) e.QueueFree(); st.QueueFree(); st = null; }
            await Frames(3); await Place(home, 0f, 3);
            P.Health.SetCurrent(P.Health.MaxHealth);
        }
        void Hold() { foreach (var e in st.Spawned) if (IsInstanceValid(e) && !e.Health.IsDead) e.Freeze_(true); }
        void Kill(IEnumerable<EnemyAI> list) { foreach (var e in list.ToList()) if (IsInstanceValid(e) && !e.Health.IsDead) e.Health.Damage(99999f, P); }
        Encounters.Def Synth(string id, string json)
        {
            var errs = new List<string>();
            var d = Encounters.Parse(id, json, errs);
            Encounters.All[id] = d;
            return d;
        }

        // ---- every kind the quest data names has a body
        foreach (var id in Encounters.Ids().ToList()) Encounters.Get(id);
        var missing = Encounters.All.Values.SelectMany(d => d.Waves.Concat(d.Variants.SelectMany(v => v.Waves)))
            .SelectMany(w => w.Foes).Select(f => f.Kind).Distinct()
            .Where(k => !EnemyDefs.Table.ContainsKey(EncounterStage.BodyFor(k).def)).ToList();
        Check(Encounters.All.Count > 40 && missing.Count == 0, "stage Every foe kind in the quest encounters maps onto a body",
            $"encounters={Encounters.All.Count} missing={string.Join(",", missing)}", "stage");

        // ---- enc_2_06: a Herald's wave rides its horn; the boss Hulk comes when the field thins, chained to the Herald
        st = EncounterStage.Begin(_main, "enc_2_06", home + new Vector3(0f, 0f, -4f), P);
        await Frames(3); Hold();
        var herald = st.Spawned.FirstOrDefault(e => e.Rank == WardenRank.Herald);
        int first = st.Spawned.Count;
        bool riding = herald != null && herald.WaveCaller != null && herald.WavesLeft == 1;
        var early = st.Spawned.Where(e => e.Def.Id == "thrall_pack").ToList(); Kill(early);
        for (int i = 0; i < 20; i++) await Frame();
        bool hornFirst = st.Bosses.Count == 0;   // 1/1: the pack is down and the horn still to come
        int called = herald?.WaveCaller?.Invoke(herald, 1).Count() ?? 0; if (herald != null) herald.WavesLeft = 0;
        Kill(st.Spawned.Where(e => e.Def.Id == "thrall_pack"));
        for (int i = 0; i < 20 && st.Bosses.Count == 0; i++) await Frame();
        Hold();
        var hulk = st.Bosses.FirstOrDefault();
        bool chained = hulk != null && hulk.ChainedTo == herald;
        bool notYet = !st.Ended;
        Kill(st.Bosses);
        for (int i = 0; i < 10 && !st.Ended; i++) await Frame();
        Check(first == 5 && riding && hornFirst && called == 4 && chained && notYet && st.Outcome == "won" && Encounters.Won("enc_2_06"),
            "stage enc_2_06: the Herald's wave rides its horn, the boss Hulk comes chained to it once the horn has blown and the field is clear; the Hulk down wins",
            $"first={first} riding={riding} hornFirst={hornFirst} called={called} chained={chained} notYet={notYet} outcome={st.Outcome} won={Encounters.Won("enc_2_06")}", "stage");
        await Done();

        // ---- all_down with mixed kinds and a cue wave
        var mix = Synth("enc_test_mix", """
            { "id": "enc_test_mix", "title": "t", "act": "1", "win": "all_down", "waves": [
              { "foes": [ { "kind": "thrall_pack", "count": 2 }, { "kind": "beast_brinejaw", "count": 1 }, { "kind": "wl_grey_wolf", "count": 1 },
                          { "kind": "cult_adept", "count": 1 }, { "kind": "paviser", "count": 1 } ] },
              { "foes": [ { "kind": "thrall", "count": 2 } ], "when": "mains_out" } ] }
            """);
        st = EncounterStage.Begin(_main, mix, home + new Vector3(0f, 0f, -4f), P);
        await Frames(3); Hold();
        var defs = st.Spawned.Select(e => e.Def.Id).OrderBy(x => x).ToList();
        bool bodies = string.Join(",", defs) == "beast,cultist,thrall_pack,thrall_pack,thrall_paviser,wl_wolf"
            && st.Spawned.Any(e => e.Tag == "eco:beast_brinejaw") && st.Spawned.Any(e => e.Tag == "adept");
        Kill(st.Spawned);
        await Frames(10);
        bool waits = !st.Ended && st.WavesSpawned == 1;
        st.Cue("mains_out");
        await Frames(3); Hold();
        bool second = st.WavesSpawned == 2 && st.Spawned.Count(e => e.Def.Id == "thrall" && !e.Health.IsDead) == 2;
        Kill(st.Spawned);
        for (int i = 0; i < 10 && !st.Ended; i++) await Frame();
        Check(bodies && waits && second && st.Outcome == "won",
            "stage all_down: each kind gets its body; a cue wave waits for its cue; the field cleared wins",
            $"defs={string.Join(",", defs)} waits={waits} second={second} outcome={st.Outcome}", "stage");
        await Done();

        // ---- 12/30 the temple stair: its elites come in turns, each pair to an empty stair
        st = EncounterStage.Begin(_main, "enc_5_01", home + new Vector3(0f, 0f, -4f), P);
        await Frames(3); Hold();
        var turns = new List<int> { st.Spawned.Count };
        var firstWave = st.Spawned.ToList();
        Kill(firstWave.Skip(1)); await Frames(8); Hold();
        bool stairWaits = st.WavesSpawned == 1;   // one foe standing: nobody joins it
        P.Health.GodMode = false; P.Health.Damage(P.Health.Current - 5f, null); P.Health.GodMode = true; Kill(firstWave.Take(1)); await Frames(4); float breath = P.Health.Current / P.Health.MaxHealth; Hold(); turns.Add(st.Spawned.Count);
        Kill(st.Spawned.Where(e => !e.Health.IsDead).ToList()); await Frames(4); Hold(); turns.Add(st.Spawned.Count);
        Kill(st.Spawned.Where(e => !e.Health.IsDead).ToList()); await Frames(4); Hold(); turns.Add(st.Spawned.Count);
        Check(stairWaits && string.Join(",", turns) == "4,5,6,8" && st.Bosses.Count == 2, "stage enc_5_01: the temple stair's Wardens and Hulks each wait for an empty stair",
            $"waits={stairWaits} turns={string.Join(",", turns)} bosses={st.Bosses.Count}", "stage");
        Check(breath > Constants.TurnBreath - 0.02f && breath < 0.99f, "stage enc_5_01: whoever is worn down gets their breath before the next pair comes", $"{breath:0.00}", "stage");
        int lastTurn = st.Turn;
        await Done();
        st = EncounterStage.BeginAt(_main, Encounters.Get("enc_5_01"), home + new Vector3(0f, 0f, -4f), P, lastTurn);
        await Frames(3); Hold();
        bool onlyHulks = lastTurn == 3 && st.Spawned.Count == 2 && st.Bosses.Count == 2;
        Kill(st.Spawned); for (int i = 0; i < 10 && !st.Ended; i++) await Frame();
        Check(onlyHulks && st.Outcome == "won", "stage enc_5_01: a defeat at the Hulks is taken up again at the Hulks", $"turn={lastTurn} foes={st.Spawned.Count} outcome={st.Outcome}", "stage");
        await Done();

        // ---- 12/30 the Reader's adepts: they cast, one after another, and keep their distance; the cultists do not
        st = EncounterStage.Begin(_main, "enc_3_08_reader", home + new Vector3(0f, 0f, -4f), P);
        await Frames(3); Hold();
        var casters = st.Spawned.Select(e => e.GetNodeOrNull<EnemyCaster>("EnemyCaster")).Where(c => c != null).ToList();
        bool apart = casters.Select(c => c.Cooldown).Zip(casters.Skip(1).Select(c => c.Cooldown)).All(x => x.Second > x.First + 1f);
        bool far = st.Spawned.All(e => e.StandOff > 0f == (e.Tag == "adept"));
        bool trail = Campaign.HuntLines("ruhl").SelectMany(w => w).Count(f => f.CastPower == "volt") > 0;
        Check(casters.Count == 3 && casters.All(c => c.Power == Remiris.Shared.Polarity.Electrostatic) && apart && far && trail, "stage enc_3_08_reader: three adepts cast Volt one after another from behind their cultists, on the hunt's trail too",
            $"casters={casters.Count} apart={apart} far={far} trail={trail}", "stage");
        await Done();

        // ---- spar (enc_1_09): break the partner's guard or wear it down; under 15% the player yields, unhurt beyond that
        st = EncounterStage.Begin(_main, "enc_1_09", home + new Vector3(0f, 0f, -3f), P);
        await Frames(3); Hold();
        var partner = st.Spawned.FirstOrDefault(e => e.Tag == "spar");
        partner?.Health.SetCurrent(partner.Health.MaxHealth * 0.3f);
        for (int i = 0; i < 10 && !st.Ended; i++) await Frame();
        bool sparWon = partner != null && st.Outcome == "won" && Encounters.Won("enc_1_09") && !partner.Health.IsDead;
        await Done();
        Encounters.Reset();
        st = EncounterStage.Begin(_main, "enc_1_09", home + new Vector3(0f, 0f, -3f), P);
        await Frames(3); Hold();
        P.Health.SetCurrent(P.Health.MaxHealth * 0.1f);
        for (int i = 0; i < 10 && !st.Ended; i++) await Frame();
        bool sparLost = st.Outcome == "lost" && !P.Health.IsDead && P.Health.Current >= P.Health.MaxHealth * Constants.EncounterSparLoseAt - 0.5f;
        Check(sparWon && sparLost, "stage spar: the partner worn under 40% yields (won); the player under 15% yields (lost, no death)",
            $"won={sparWon} lost={sparLost} hp={P.Health.Current:0}", "stage");
        await Done();

        // ---- a dueling captain: it is on the field with its name; its spare ends the fight as spared
        StoryFlags.ClearPrefix("warden.test_cap.");
        var duel = Synth("enc_test_duel", """
            { "id": "enc_test_duel", "title": "t", "act": "2", "win": "boss_down", "waves": [ { "foes": [ { "kind": "thrall_pack", "count": 2 } ] } ],
              "captain": { "warden_id": "test_cap", "role": "duel" } }
            """);
        st = EncounterStage.Begin(_main, duel, home + new Vector3(0f, 0f, -4f), P);
        await Frames(3); Hold();
        bool cap = st.Captain != null && st.Captain.WardenId == "test_cap" && st.Captain.Kind == EnemyAI.ThrallKind.Warden;
        StoryFlags.Set("warden.test_cap.spared_player");
        for (int i = 0; i < 10 && !st.Ended; i++) await Frame();
        Check(cap && st.Outcome == "spared" && Encounters.Spared("enc_test_duel"),
            "stage A dueling captain takes the field by name; when it spares the player the encounter ends spared",
            $"cap={cap} outcome={st.Outcome}", "stage");
        await Done();

        // ---- 12/16: Ysgar's only duel (Second Cascade) is his last (Oriid: Wardens never flee); the "bested" switch still
        // lets an encounter end with a captain walking off; a dead captain is at no later fight
        StoryFlags.ClearPrefix("warden.ysgar.");
        Encounters.Reset();
        st = EncounterStage.Begin(_main, "enc_1_12", home + new Vector3(0f, 0f, -4f), P);
        await Frames(3); Hold();
        var ys = st.Captain;
        bool ysLast = ys != null && ys.WardenId == "ysgar" && ys.LastDuel;
        ys?.Health.Damage(99999f, P);
        for (int i = 0; i < 10 && !st.Ended; i++) await Frame();
        bool died = StoryFlags.Has("warden.ysgar.dead") && st.Outcome == "won";
        await Done();
        var later = new[] { "enc_2_06", "enc_4_06" }.Select(Encounters.Get).ToList();
        bool goneLater = later.All(d => d != null && !Encounters.CaptainPresent(d)) && CaptainDuel.IsLast("enc_2_11", "korrund");
        StoryFlags.ClearPrefix("warden.test_best.");
        var bd = Synth("enc_test_bested", """
            { "id": "enc_test_bested", "title": "t", "act": "2", "win": "boss_down", "waves": [ { "foes": [ { "kind": "thrall_pack", "count": 1 } ] } ],
              "captain": { "warden_id": "test_best", "role": "duel", "bested": true } }
            """);
        st = EncounterStage.Begin(_main, bd, home + new Vector3(0f, 0f, -4f), P);
        await Frames(3); Hold();
        var tb = st.Captain;
        tb?.Health.Damage(99999f, P);
        for (int i = 0; i < 10 && !st.Ended; i++) await Frame();
        bool bestedWorks = tb != null && IsInstanceValid(tb) && tb.Bested && !tb.Health.IsDead && st.Outcome == "won";
        await Done();
        StoryFlags.ClearPrefix("warden.ysgar."); StoryFlags.ClearPrefix("warden.test_best.");
        Check(ysLast && died && goneLater && bestedWorks,
            "stage 12/16 Ysgar's duel at the Second Cascade is his last, to the death, and later fights no longer field him; Korrund's in Who You House likewise; an encounter marked bested still ends with its captain walking off",
            $"last={ysLast} died={died} goneLater={goneLater} bested={bestedWorks}", "stage");
        Encounters.Reset();

        // ---- NG+ wards (quests thread's Encounters.Remix marks foes Ward n): 1 = one fixed shell, more = an adapting ward
        var wd = new Encounters.Def { Id = "enc_test_ward", Title = "t", Act = "2", Win = "all_down" };
        wd.Waves.Add(new Encounters.Wave(new List<Encounters.Foe> {
            new("thrall", 1, false, "", "", 1), new("thrall_warden", 1, false, "", "", 3), new("thrall_hulk", 1, true, "", "", 2), new("thrall_pack", 1, false, "", "") }, "", ""));
        Encounters.All[wd.Id] = wd;
        bool wardsWere = EnemyWard.Enabled; EnemyWard.Enabled = true;
        st = EncounterStage.Begin(_main, wd, home + new Vector3(0f, 0f, -4f), P);
        await Frames(3); Hold();
        EnemyWard W(string def) => EnemyWard.Of(st.Spawned.First(e => e.Def.Id == def));
        var one = W("thrall"); var three = W("thrall_warden");
        bool wards = one != null && !one.Adaptive && three != null && three.Adaptive && three.ReformMax == 2 && W("thrall_hulk") == null && W("thrall_pack") == null;
        Check(wards, "stage NG+ wards: Ward 1 is one shell, Ward 3 an adapting ward that re-forms twice; bosses and unmarked foes get none",
            $"one={(one == null ? "none" : one.Tier.ToString())} three={(three == null ? "none" : $"{three.Tier}/{three.ReformMax}")} boss={W("thrall_hulk") != null} pack={W("thrall_pack") != null}", "stage");
        EnemyWard.Enabled = wardsWere;
        await Done();

        // ---- NG+ boss rules (NgPlus.Rule) and the remixed kinds
        var runWas = Remiris.Systems.NgPlus.RunNow;
        var errs2 = new List<string>();
        var keeper = BossData.Load("keeper_linesman", errs2); var priest = BossData.Load("hunt_almoner", errs2); var cass = BossData.Load("archon_cassius", errs2);
        Remiris.Systems.NgPlus.RunNow = () => 0;
        bool none = BossMoves.NgPlusStageBonus(keeper) == 0 && BossMoves.NgPlusStageBonus(priest) == 0 && BossMoves.NgPlusStageBonus(cass) == 0;
        Remiris.Systems.NgPlus.RunNow = () => 4;
        bool run4 = BossMoves.NgPlusStageBonus(keeper) == 0 && BossMoves.NgPlusStageBonus(priest) == 1;
        Remiris.Systems.NgPlus.RunNow = () => 6;
        bool run6 = BossMoves.NgPlusStageBonus(keeper) == 1 && BossMoves.NgPlusStageBonus(cass) == cass.MaxStage;
        // a Keeper on run 1 starts warded against the power that finished the last boss; tier 3 re-forms once more
        Remiris.Systems.NgPlus.RunNow = () => 1;
        bool wardsWere2 = EnemyWard.Enabled; EnemyWard.Enabled = true;
        WorldState.Set(BossRunner.LastFinishKey, (int)Remiris.Shared.Polarity.Aqua + 1);
        var kb = EnemyAI.Spawn(_main, "thrall_warden", home + new Vector3(0f, 0f, -8f), Mathf.Pi);
        await Frames(2); kb.Freeze_(true);
        var kr = BossRunner.Attach(kb, keeper, P, _ => true);
        await Frames(2);
        bool notAqua = kr.Ward != null && !EnemyWard.Answers[kr.Ward.Power].Contains(Remiris.Shared.Polarity.Aqua) && kr.Ward.ReformMax == keeper.ReformMax + 1;
        string kw = kr.Ward == null ? "none" : $"{kr.Ward.Power}/{kr.Ward.ReformMax} file={keeper.ReformMax}";
        kb.QueueFree();
        EnemyWard.Enabled = wardsWere2;
        WorldState.Set(BossRunner.LastFinishKey, 0);
        var remixKinds = Encounters.All.Values.Where(d => !d.Id.StartsWith("enc_test")).SelectMany(d => Remiris.Systems.NgPlus.RemixFor(d, Encounters.Plan(d.Id), 5).Concat(Remiris.Systems.NgPlus.RemixFor(d, Encounters.Plan(d.Id), 2)))
            .SelectMany(w => w.Foes).Select(x => x.Kind).Distinct().Where(k => !EnemyDefs.Table.ContainsKey(EncounterStage.BodyFor(k).def)).ToList();
        Remiris.Systems.NgPlus.RunNow = runWas;
        Check(errs2.Count == 0 && none && run4 && run6 && notAqua && remixKinds.Count == 0,
            "stage NG+ boss rules: priests gain a pattern (run 4), Keepers a phase (run 5), Cassius every pattern (run 6); a Keeper wards against the last finishing power and tier 3 re-forms once more; remixed kinds all have bodies",
            $"errs={errs2.Count} none={none} run4={run4} run6={run6} keeperWard={kw} missing={string.Join(",", remixKinds)}", "stage");
        await Frames(2);

        // ---- the gate guards: the Back Way's forcing fight (quiet) and the reckoning (reported) both set gate.<x>.forced
        WorldState.Set("gate.flame", "refused"); StoryFlags.ClearPrefix("gate.flame.");
        st = GateFights.Stage(_main, "flame", home + new Vector3(0f, 0f, -4f), P);
        await Frames(3); Hold();
        bool backQuiet = st != null && st.Quiet;
        for (int i = 0; i < 6 && st != null && !st.Ended; i++) { Kill(st.Spawned); await Frames(3); }
        bool backForced = GateFights.Forced("flame") && !Encounters.Won(GateFights.EncounterOf("flame"));
        await Done();
        bool noAgain = GateFights.Stage(_main, "flame", home, P) == null;
        WorldState.Set("gate.flame", "hostile"); StoryFlags.ClearPrefix("gate.flame.");
        st = GateFights.Stage(_main, "flame", home + new Vector3(0f, 0f, -4f), P);
        await Frames(3); Hold();
        for (int i = 0; i < 6 && st != null && !st.Ended; i++) { Kill(st.Spawned); await Frames(3); }
        bool reck = st != null && !st.Quiet && GateFights.Forced("flame") && Encounters.Won(GateFights.EncounterOf("flame")) && !GateFights.ReckoningDue("flame");
        await Done();
        WorldState.Set("gate.flame", ""); StoryFlags.ClearPrefix("gate.flame.");
        Check(backQuiet && backForced && noAgain && reck, "stage Gate guards: forcing a refused gate or winning the reckoning (cue ws.gate.<x>=hostile) sets gate.<x>.forced",
            $"backQuiet={backQuiet} backForced={backForced} noAgain={noAgain} reckoning={reck}", "stage");

        Encounters.All.Remove("enc_test_ward"); Encounters.All.Remove("enc_test_mix"); Encounters.All.Remove("enc_test_duel");
        StoryFlags.ClearPrefix("warden.test_cap.");
        Encounters.Reset();
        EncounterStage.PlayTalk = null;
        P.Health.GodMode = false;
    }
}
