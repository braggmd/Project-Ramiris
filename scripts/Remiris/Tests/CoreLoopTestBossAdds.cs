using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 AI r9 (OPTION, 12/04): the boss and captain fights' adds keep the group rules and the Warden canon. Tag bossai.</summary>
public partial class CoreLoopTest
{
    async Task BossAddsTests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        StealthWorld.Install(); StealthWorld.Reset();
        var home = new Vector3(70f, 0.05f, 95f);
        await Place(home + new Vector3(0f, 0f, 3f), 0f, 10);
        P.DebugIFrames(900f);
        P.CombatOverride = () => true;
        var made = new List<Node> { PerfFloor(home, 90f) };   // r10: part of this spot had no ground (foes fell out)
        int fell0 = EnemyAI.FellOut;
        bool wardenFled = false;
        void Watch(IEnumerable<EnemyAI> foes) { foreach (var e in foes) if (IsInstanceValid(e) && Factions.IsWarden(e) && !e.Health.IsDead && (e.FleeingNow || e.Leaving || LiveBrain.Yielded(e))) wardenFled = true; }
        try
        {
            // ---- a captain's fight: no alarm (the fight is declared); a fallen Herald's pack falls in behind the captain; the captain falls, the pack breaks
            var stage = EncounterStage.Begin(_main, "enc_3_10", home + new Vector3(0f, 0f, -14f), P);
            made.Add(stage);
            await Frames(3);
            var spawned = stage.Spawned.Where(IsInstanceValid).ToList();
            foreach (var e in spawned) e.Freeze_(true);
            var captain = stage.Captain;
            var herald = spawned.FirstOrDefault(e => e.Def.Id == "thrall_herald" && e != captain);   // Hessa herself wears a Herald body (combat 12/04)
            var pack = spawned.Where(e => e.Kind == EnemyAI.ThrallKind.PackHunter).ToList();
            int a0 = StealthWorld.Alarms;
            if (captain != null && herald != null) captain.GlobalPosition = herald.GlobalPosition + new Vector3(2f, 0f, 0f);
            for (int i = 0; i < 120; i++) { await Frame(); Watch(spawned); }
            bool noHorn = StealthWorld.Alarms == a0;
            bool linked = pack.Count > 0 && pack.All(e => Morale.Of(e).Warden == herald);
            int r0 = Squads.Rallied;
            herald?.Health.Damage(99999f, P);
            for (int i = 0; i < 30; i++) { await Frame(); Watch(spawned); }
            bool rallied = Squads.Rallied > r0 && pack.Where(IsInstanceValid).All(e => !Squads.IsFeral(e) && Morale.Of(e).Warden == captain);
            captain?.Health.Damage(99999f, P);
            for (int i = 0; i < 30; i++) { await Frame(); Watch(spawned); }
            bool breaks = pack.Where(e => IsInstanceValid(e) && !e.Health.IsDead).All(Squads.IsFeral);
            Check(captain != null && herald != null && noHorn && linked && rallied && breaks && !wardenFled,
                "boss adds a captain's fight raises no alarm horn (the fight is declared); when the Herald falls its pack falls in behind the captain, and only when the captain falls does the pack break; no Warden ever flees",
                $"captain={captain != null} herald={herald != null} noHorn={noHorn} linked={linked} rallied={rallied} (n={Squads.Rallied - r0}) breaks={breaks} wardenFled={wardenFled}", "bossai");
            foreach (var e in stage.Spawned) if (IsInstanceValid(e)) e.QueueFree();
            stage.QueueFree(); made.Remove(stage);
            await Frames(3);

            // ---- a captain's own pack (a wave with no Warden rank) follows the captain: its fall unchains the Hulk
            var w = EnemyAI.Spawn(_main, "thrall_warden", home + new Vector3(10f, 0f, -10f), 0f, null, "captain");
            var hulk = EnemyAI.Spawn(_main, "thrall_hulk", home + new Vector3(12f, 0f, -10f), 0f);
            made.Add(w); made.Add(hulk);
            w.Freeze_(true); hulk.Freeze_(true);
            await Frames(2);
            Morale.Link(hulk, w);   // as EncounterStage now links a Warden-less wave to its captain
            w.Target = P; w.Enter(AiState.Chase); hulk.Target = P; hulk.Enter(AiState.Chase);
            await Frames(30);
            int b0 = Squads.Berserks;
            w.Health.Damage(99999f, P);
            await Frames(20);
            bool berserk = Squads.Berserks > b0 || hulk.Unleashed || Squads.IsFeral(hulk);
            Check(berserk, "boss adds a captain's Hulk goes berserk when the captain falls", $"berserks={Squads.Berserks - b0} unleashed={hulk.Unleashed} feral={Squads.IsFeral(hulk)}", "bossai");

            // ---- the Shepherd's pens: the released Warden leads the chained Hulk, never the priest; the priest's shout moves neither
            var errs = new List<string>();
            var d = BossData.Load("hunt_shepherd", errs);
            var body = EnemyAI.Spawn(_main, d.Body, home + new Vector3(-12f, 0f, -6f), 0f);
            made.Add(body);
            body.Health.MaxHealth = d.Health; body.Health.Heal(d.Health);
            await Frames(3);
            body.Freeze_(true);
            var run = BossRunner.Attach(body, d, P, _ => true);
            var mv = run.Moves;
            mv.Calm(999f);
            await Frames(3);
            async Task Rest() { for (int i = 0; i < 300 && mv.Now != BossMoves.Step.Idle; i++) await Frame(); await Frames(3); }
            mv.DebugStart("release_warden"); await Rest();
            mv.DebugStart("chain_hulk"); await Rest();
            var sw = mv.Summoned.FirstOrDefault(e => IsInstanceValid(e) && Factions.IsWarden(e));
            var sh = mv.Summoned.FirstOrDefault(e => IsInstanceValid(e) && e.Kind == EnemyAI.ThrallKind.Hulk);
            foreach (var e in mv.Summoned) if (IsInstanceValid(e)) e.Freeze_(true);
            bool led = sw != null && sh != null && Morale.Of(sh).Warden == sw;
            bool apart = sw != null && !Factions.Cooperate(body, sw) && Factions.Toward(Factions.Of(sw), Factions.Of(body)) == Regard.Ignore;
            int heard = sw?.CalloutsHeard ?? 0, hheard = sh?.CalloutsHeard ?? 0;
            Squads.Callout(body, P.GlobalPosition);
            bool deaf = sw != null && sw.CalloutsHeard == heard && sh.CalloutsHeard == hheard;
            bool noYield = sw == null || !LiveBrain.Offer(sw, YieldChoice.Spare) || !LiveBrain.Enabled;
            Watch(mv.Summoned);
            int b1 = Squads.Berserks;
            sw?.Health.Damage(99999f, P);
            await Frames(20);
            bool unchained = sh != null && (Squads.Berserks > b1 || sh.Unleashed || Squads.IsFeral(sh));
            Check(led && apart && deaf && noYield && unchained && !wardenFled,
                "boss adds the Shepherd's released Warden leads the Hulk from the pens, not the priest: they ignore him, his shout moves neither, the Warden never yields, and its fall unchains the Hulk",
                $"led={led} apart={apart} deaf={deaf} noYield={noYield} unchained={unchained} wardenFled={wardenFled}", "bossai");
            foreach (var e in mv.Summoned) if (IsInstanceValid(e)) e.QueueFree();
            Check(EnemyAI.FellOut == fell0, "boss adds every foe in these fights stood on ground (none fell out of the world)", $"fell={EnemyAI.FellOut - fell0}", "bossai");
        }
        finally
        {
            P.DebugIFrames(0f);   // r10: no i-frames left on the player for later checks
            P.CombatOverride = null;
            foreach (var n in made) if (IsInstanceValid(n)) n.QueueFree();
            StealthWorld.Reset();
            await Frames(3);
        }
    }
}
