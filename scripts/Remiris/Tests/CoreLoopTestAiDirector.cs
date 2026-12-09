using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 AI director and living world (12/04): factions, weighted attack tickets, squads and slots, shouts, fallen
/// kin, the leaderless pack (Oriid's card and Halo-Grunt refinement), the encounter director, frightened townsfolk and
/// wildlife that fears the Corrupted. Tag: aidir.</summary>
public partial class CoreLoopTest
{
    async Task AiDirectorTests()
    {
        ReleaseAll();
        Squads.Reset(); PacingDirector.Fight.Reset(); WorldStimuli.Reset(); AttackTickets.ResetCounts();
        var home = new Vector3(-60f, 0.05f, 60f);
        await Place(home, 0f, 8);
        P.Health.Heal(999f); P.DebugIFrames(120f);
        var made = new List<EnemyAI>();
        EnemyAI Foe(string def, Vector3 off) { var e = EnemyAI.Spawn(_main, def, home + off, 0f); made.Add(e); return e; }
        async Task Clear() { foreach (var e in made) if (IsInstanceValid(e)) e.QueueFree(); made.Clear(); await Frames(3); Squads.Reset(); }

        // ---- factions: no beast works with humans; Wardens never flee; only minds shout
        var cult = Foe("cultist", new Vector3(30f, 0f, 0f));
        var hunter = Foe("thrall_pack", new Vector3(34f, 0f, 0f));
        var warden = Foe("thrall_warden", new Vector3(38f, 0f, 0f));
        var skirler = Foe("skirler", new Vector3(42f, 0f, 0f));
        await Frames(3);
        bool sides = Factions.Of(cult) == WorldSide.Cult && Factions.Of(hunter) == WorldSide.Corrupted && Factions.Of(skirler) == WorldSide.Corrupted
            && !Factions.Cooperate(cult, hunter) && Factions.Cooperate(hunter, warden)
            && Factions.Toward(WorldSide.Corrupted, WorldSide.Cult) == Regard.Ignore && Factions.Toward(WorldSide.Wild, WorldSide.Corrupted) == Regard.Fear;
        bool minds = Factions.Minded(cult) && Factions.Minded(warden) && !Factions.Minded(hunter) && !Factions.Minded(skirler)
            && Factions.MayFlee(cult) && !Factions.MayFlee(warden) && !Factions.MayFlee(hunter) && !Factions.MayFlee(skirler);
        Check(sides && minds, "aidir factions: Cult and Corrupted never cooperate (the corruption only spares cultists), wildlife fears the Corrupted, only cultists and Wardens have minds, and only cultists may flee",
            $"sides={sides} minds={minds}", "aidir");
        await Clear();

        // ---- weighted tickets: one Hulk fills what two cultists would; Skirlers come four at a time; a veto refuses
        var hulk = Foe("thrall_hulk", new Vector3(3f, 0f, 0f));
        var c1 = Foe("cultist", new Vector3(-3f, 0f, 0f));
        var sk = Enumerable.Range(0, 5).Select(i => Foe("skirler", new Vector3(Mathf.Cos(i) * 4f, 0f, Mathf.Sin(i) * 4f))).ToList();
        await Frames(4);
        foreach (var e in made) { e.Target ??= e.ChooseTarget(); e.Freeze_(true); }
        bool hasTarget = made.All(e => e.Target?.Body == P);
        hulk.Enter(AiState.Windup);
        bool hulkFills = !AttackTickets.TryTake(c1) && Mathf.IsEqualApprox(AttackTickets.Weight(hulk), 2f);
        hulk.Enter(AiState.Recover); hulk.Enter(AiState.Circle);
        int took = 0;
        foreach (var s in sk) if (AttackTickets.TryTake(s)) { s.Enter(AiState.Approach); took++; }
        foreach (var s in sk) s.Enter(AiState.Circle);
        AttackTickets.Veto.Add(e => e == c1);
        bool vetoed = !AttackTickets.TryTake(c1) && AttackTickets.Vetoed > 0;
        AttackTickets.Veto.Clear();
        bool free = AttackTickets.TryTake(c1);
        Check(hasTarget && hulkFills && took == 4 && vetoed && free,
            "aidir attack tickets are weighted per target: a Hulk swinging fills the budget two cultists would, four Skirlers may come at once (not five), and another thread's veto refuses one",
            $"target={hasTarget} hulkFills={hulkFills} skirlersIn={took} vetoed={vetoed} free={free}", "aidir");

        // ---- the director moves the budget only: Peak +0.5, Breather -1 (never under one), Relax holds new hostiles
        PacingDirector.Fight.Force(PacingDirector.Fight.Phase.Peak);
        float peak = AttackTickets.Budget(P);
        PacingDirector.Fight.Force(PacingDirector.Fight.Phase.Breather);
        float breather = AttackTickets.Budget(P);
        bool holdInBreath = PacingDirector.Fight.HoldHostiles;
        PacingDirector.Fight.Force(PacingDirector.Fight.Phase.Build);
        float build = AttackTickets.Budget(P);
        PacingDirector.Fight.Tick(GetTree(), new List<EnemyAI>(), 1f / 60f);   // nobody fighting: the fight is over
        bool relax = PacingDirector.Fight.Now == PacingDirector.Fight.Phase.Relax && PacingDirector.Fight.HoldHostiles;
        PacingDirector.Fight.Reset();
        Check(Mathf.IsEqualApprox(peak, Constants.AiTicketBudget + Constants.AiDirectorPeakBonus) && Mathf.IsEqualApprox(breather, 1f) && Mathf.IsEqualApprox(build, Constants.AiTicketBudget) && holdInBreath && relax,
            "aidir the encounter director paces with tickets only: Peak adds half a ticket, a Breather takes one (never under one attacker), and after a fight the world sends no new hostiles for a while",
            $"peak={peak} breather={breather} build={build} hold={holdInBreath} relax={relax}", "aidir");
        await Clear();

        // ---- squads: a Cult squad sends a flanker behind you; a Warden's pack spreads over your front and sides, never your back
        var cs = new[] { Foe("cultist", new Vector3(0f, 0f, -4f)), Foe("cultist", new Vector3(3f, 0f, -3f)), Foe("cultist", new Vector3(-3f, 0f, -3f)), Foe("cultist", new Vector3(0f, 0f, 4f)) };
        var wd = Foe("thrall_warden", new Vector3(7f, 0f, -6f));
        var pk = new[] { Foe("thrall_pack", new Vector3(9f, 0f, -6f)), Foe("thrall_pack", new Vector3(5f, 0f, -8f)), Foe("thrall_pack", new Vector3(8f, 0f, -9f)) };
        await Frames(4);
        foreach (var e in made) { e.Target ??= e.ChooseTarget(); e.Freeze_(true); e.Enter(AiState.Circle); }
        await Frames(20);
        var cSquad = Squads.Of(cs[0]); var pSquad = Squads.Of(pk[0]);
        bool split = cSquad != null && pSquad != null && cSquad != pSquad && cs.All(c => Squads.Of(c) == cSquad) && Squads.Of(wd) == pSquad;
        bool cultBack = cs.Any(c => Squads.SlotOf(c) is float a && Mathf.Abs(a) > 2.5f) && cSquad?.Leader != null;
        bool packFront = pSquad?.Leader == wd && Squads.SlotOf(wd) == 0f && pk.All(h => Squads.SlotOf(h) is float a && Mathf.Abs(a) < 2f);
        bool steer = Squads.TangentFor(pk[0], P.GlobalPosition, out _);
        Check(split && cultBack && packFront && steer,
            "aidir squads form by side (never Cult with Corrupted): a Cult squad sends someone round your back, a Warden takes your front and its pack spreads over your front and sides only, and the circle steers to those slots",
            $"split={split} cultBack={cultBack} ({string.Join(",", cs.Select(c => Squads.SlotOf(c)?.ToString("0.0") ?? "-"))}) packFront={packFront} ({string.Join(",", pk.Select(h => Squads.SlotOf(h)?.ToString("0.0") ?? "-"))}) steer={steer}", "aidir");

        // ---- the leaderless pack: Warden dies -> Hunters panic then (few) run; the Hulk goes berserk; escaped runners despawn
        var bigHulk = Foe("thrall_hulk", new Vector3(6f, 0f, -10f));
        await Frames(3);
        bigHulk.Target ??= bigHulk.ChooseTarget(); bigHulk.Freeze_(true); bigHulk.Enter(AiState.Circle);
        await Frames(16);
        pk[2].Health.Damage(10000f, P);   // two Hunters left
        await Frames(16);
        int routs0 = Squads.Routs;
        int falls0 = Remiris.Audio.AudioHooks.Count("ai.sfx.warden.falls"), berserk0 = Remiris.Audio.AudioHooks.Count("ai.sfx.hulk.berserk");
        wd.Health.Damage(10000f, P);
        await Frames(2);
        bool panic = pk[0].SlackT > 0f && pk[1].SlackT > 0f && Squads.IsFeral(pk[0]);
        bool ran = Squads.IsRouted(pk[0]) && Squads.IsRouted(pk[1]) && Squads.Routs >= routs0 + 2;
        bool berserk = bigHulk.Unleashed && Squads.IsFeral(bigHulk) && !Squads.IsRouted(bigHulk) && AttackTickets.TryTake(bigHulk);
        bool cues = Remiris.Audio.AudioHooks.Count("ai.sfx.warden.falls") > falls0 && Remiris.Audio.AudioHooks.Count("ai.sfx.hulk.berserk") > berserk0
            && Squads.AnyBerserk && Remiris.Audio.AiSfx.Never("warden", "retreat") && Remiris.Audio.AiSfx.Never("pack", "yield") && !Remiris.Audio.AiSfx.Never("pack", "retreat");
        int esc0 = Squads.Escaped;
        pk[0].GlobalPosition = P.GlobalPosition + new Vector3(60f, 0.05f, 0f);
        await Frames(24);
        bool gone = !IsInstanceValid(pk[0]) || pk[0].IsQueuedForDeletion();
        bool escaped = Squads.Escaped > esc0 && gone && IsInstanceValid(pk[1]) && !pk[1].IsQueuedForDeletion();
        Check(panic && ran && berserk && escaped && cues,
            "aidir a Warden's death (Oriid 12/04, Halo's Grunts): its Pack Hunters panic a moment then, being few, run, and one that gets clear despawns; its Hulk goes berserk and no longer waits its turn; the music hears it fall, and no Warden, Hulk or thrall yield or retreat sound can ever play",
            $"cues={cues} panic={panic} ran={ran} berserk={berserk} escaped={escaped} (routs={Squads.Routs} escaped={Squads.Escaped})", "aidir");
        await Clear();

        // ---- a bigger pack stays to fight (feral) until it thins to a few
        var wd2 = Foe("thrall_warden", new Vector3(0f, 0f, -8f));
        var big = Enumerable.Range(0, 4).Select(i => Foe("thrall_pack", new Vector3(-3f + i * 2f, 0f, -10f))).ToList();
        await Frames(4);
        foreach (var e in made) { e.Target ??= e.ChooseTarget(); e.Freeze_(true); e.Enter(AiState.Circle); }
        await Frames(16);
        wd2.Health.Damage(10000f, P);
        await Frames(12);
        bool stays = big.All(h => Squads.IsFeral(h) && !Squads.IsRouted(h));
        big[0].Health.Damage(10000f, P); big[1].Health.Damage(10000f, P);
        await Frames(24);
        bool thinRun = Squads.IsRouted(big[2]) && Squads.IsRouted(big[3]);
        Check(stays && thinRun, "aidir a leaderless pack of four breaks formation and fights on feral; once only two are left they run",
            $"stays={stays} thinRun={thinRun}", "aidir");
        await Clear();

        // ---- shouts: a spotter shouts to its own side only; cut it down mid-shout and nobody hears; a body is news
        var far = new Vector3(0f, 0f, 60f);
        var spot = Foe("cultist", far);
        var mate = Foe("cultist", far + new Vector3(10f, 0f, 0f));
        var beast = Foe("thrall_pack", far + new Vector3(-8f, 0f, 0f));
        var cut = Foe("cultist", far + new Vector3(0f, 0f, 30f));
        var cutMate = Foe("cultist", far + new Vector3(8f, 0f, 30f));
        await Frames(4);
        foreach (var e in made) e.Freeze_(true);
        spot.Sense.LastKnown = P.GlobalPosition; spot.Sense.HasLastKnown = true; spot.Enter(AiState.Chase);
        cut.Sense.LastKnown = P.GlobalPosition; cut.Sense.HasLastKnown = true; cut.Enter(AiState.Chase);
        await Frames(2);
        cut.StunFor(2f); cut.Enter(AiState.Stunned);
        await Frames(60);
        bool heard = spot.Callouts == 1 && mate.CalloutsHeard == 1 && mate.State == AiState.Search && beast.CalloutsHeard == 0;
        bool cutOff = cut.Callouts == 0 && cut.CalloutsCut == 1 && cutMate.CalloutsHeard == 0;
        var watcher = Foe("cultist", far + new Vector3(0f, 0f, 60f));
        var victim = Foe("cultist", far + new Vector3(0f, 0f, 55f));   // 5 m in front (foes face -Z at yaw 0)
        await Frames(4);
        watcher.Freeze_(true); victim.Freeze_(true);
        watcher.Enter(AiState.Idle);
        victim.Health.Damage(10000f, P);
        await Frames(20);
        bool body = watcher.CorpsesFound == 1 && watcher.State == AiState.Search && Squads.Corpses.Count > 0;
        Check(heard && cutOff && body,
            "aidir shouts: a cultist who spots you shouts and its kin come at once (the Pack Hunter beside it does not: no beast works with humans), stunning a spotter before it shouts keeps the rest unaware, and a cultist who sees a fallen kin goes to look",
            $"heard={heard} (calls={spot.Callouts} mate={mate.CalloutsHeard}/{mate.State} beast={beast.CalloutsHeard}) cutOff={cutOff} ({cut.Callouts}/{cut.CalloutsCut}/{cutMate.CalloutsHeard}) body={body} ({watcher.CorpsesFound}/{watcher.State})", "aidir");
        await Clear();

        // ---- round 2: a fog ambush (weather thread's event) sends the nearest unaware squad of one side, unshouted
        var amb = new[] { Foe("cultist", new Vector3(20f, 0f, 0f)), Foe("cultist", new Vector3(22f, 0f, 3f)), Foe("cultist", new Vector3(24f, 0f, -3f)) };
        var other = Foe("thrall_pack", new Vector3(-40f, 0f, 0f));
        await Frames(4);
        foreach (var e in made) { e.Freeze_(true); e.Enter(AiState.Idle); }
        int sent = PacingDirector.Fight.Ambush(made, P.GlobalPosition);
        bool ambush = sent == 3 && amb.All(e => e.State == AiState.Search && e.CalloutsHeard == 1) && other.CalloutsHeard == 0 && PacingDirector.Fight.Ambushes == 1;
        bool text = Remiris.Story.LivingWorldText.Count("townsfolk.fire.flee") > 0 && Remiris.Story.LivingWorldText.Count("guard.body") > 0
            && Remiris.Story.LivingWorldText.Next("nope.none") == "";
        Check(ambush && text,
            "aidir a fog ambush sends the nearest unaware squad (one side only) closing in without a shout, and the story thread's crowd lines load",
            $"ambush={ambush} sent={sent} other={other.CalloutsHeard} text={text}", "aidir");
        await Clear();
        P.DebugIFrames(0f);

        // ---- the living world: townsfolk run from fire and go indoors shaken; wildlife fears the Corrupted, bolts from a fight, grazes by day
        CityClock.Reset(); CityClock.Advance(5 * 60);   // mid-morning
        Remiris.Art.LivingBodies.Immediate = true;   // these checks need townsfolk bodies on the first life step (0013 makes them over a few steps in play)
        var lv = Blockout.Build(this, "world", new Vector3(-60000f, 0f, -60000f), null, spawnFoes: false);
        await Frames(3);
        var k = (RegionKit)lv.Kit;
        k.FreezeFoes = true;
        Vector3 L(float x, float z) => lv.ToGlobal(new Vector3(x, 0, z));
        k.LifeStep(L(0, 0), 0.25f);
        var person = k.Npcs.FirstOrDefault(n => n.Body != null && !(n.Job ?? "").Contains("guard"));
        bool townOk = false; string townWhy = "no person";
        if (person != null)
        {
            var fire = person.Body.GlobalPosition + new Vector3(3f, 0f, 0f);
            float d0 = ((person.Body.GlobalPosition - fire) with { Y = 0 }).Length();
            int cries0 = k.Cries;
            WorldStimuli.Emit(StimKind.Fire, fire, 12f);
            for (int i = 0; i < 6; i++) k.LifeStep(L(0, 0), 0.25f);
            float d1 = ((person.Pos - fire) with { Y = 0 }).Length();
            bool fled = k.Panicking(person) && person.Word == "fleeing" && d1 > d0 + 3f && k.Cries > cries0;
            for (int i = 0; i < 30; i++) k.LifeStep(L(0, 0), 0.25f);
            bool inside = k.Shaken(person) && person.Word == "home";
            bool said = k.LastLine != "";
            // a storm: people go indoors, the Guard keeps its post (weather thread's WeatherState.Shelter)
            bool wasActive = Weather.Active; var wasForced = Weather.Forced;
            Weather.Active = true; Weather.Forced = WeatherKind.Storm;
            bool stormShelter = Weather.StateAt(person.Pos).Shelter;
            for (int i = 0; i < 40; i++) k.LifeStep(L(0, 0), 0.25f);
            bool indoors = !stormShelter || k.Sheltering > 0 && k.Npcs.Where(n => !(n.Job ?? "").Contains("guard")).All(n => n.Word == "home" || n.Word == "fleeing");
            Weather.Active = wasActive; Weather.Forced = wasForced;
            k.LifeStep(L(0, 0), 0.25f);
            townOk = fled && inside && said && stormShelter && indoors;
            townWhy = $"fled={fled} ({d0:0.0}->{d1:0.0} cries={k.Cries}) inside={inside} word={person.Word} said={said} ('{k.LastLine}') storm={stormShelter} indoors={indoors} ({k.Sheltering})";
        }
        var lc = lv.Chemistry;
        RegionKit.Wild Animal(string creature, Vector3 at)
        {
            var b = new MeshInstance3D { Name = "AiDirWild_" + creature, Mesh = new BoxMesh() };
            k.AddChild(b);
            b.GlobalPosition = at + Vector3.Up * 0.45f;
            LevelChemistry.GiveHost(b);
            var w = new RegionKit.Wild { Creature = creature, Body = b, Home = b.GlobalPosition };
            k.Wilds.Add(w);
            return w;
        }
        var meadow = L(1400f, 1400f);
        var near = Animal("bison", meadow);
        var grazer = Animal("bison", meadow + new Vector3(80f, 0f, 0f));
        var listener = Animal("bison", meadow + new Vector3(0f, 0f, 80f));
        var puppet = EnemyAI.Spawn(lv, "thrall_pack", meadow + new Vector3(6f, 0f, 0f), 0f);
        await Frames(3);
        puppet.Freeze_(true);
        int cb0 = lc.CorruptBolts, lb0 = lc.LifeBolts;
        for (int i = 0; i < 40; i++) await Frame();
        bool fears = lc.CorruptBolts > cb0 && (lc.Bolting(near.Body) || near.Body.GlobalPosition.DistanceTo(near.Home) > 1f);
        WorldStimuli.Emit(StimKind.Fight, listener.Body.GlobalPosition + new Vector3(5f, 0f, 0f), 15f);
        await Frames(4);
        bool hears = lc.LifeBolts > lb0 && lc.Bolting(listener.Body);
        var g0 = grazer.Body.GlobalPosition;
        for (int i = 0; i < 300; i++) await Frame();
        bool grazes = grazer.Body.GlobalPosition.DistanceTo(g0) > 0.5f && grazer.Body.GlobalPosition.DistanceTo(grazer.Home) <= LevelChemistry.GrazeRadius + 0.5f;
        string wildWhy = $"(moved={grazer.Body.GlobalPosition.DistanceTo(g0):0.00} fromHome={grazer.Body.GlobalPosition.DistanceTo(grazer.Home):0.00} n={lc.Grazing} part={CityClock.Part} mode={lc.ModeOf(grazer.Body)} bolt={lc.Bolting(grazer.Body)})";
        puppet.QueueFree();
        lv.QueueFree(); await Frames(2);
        Remiris.Art.LivingBodies.Immediate = false;
        CityClock.Reset(); PacingDirector.Fight.Reset(); Squads.Reset();
        Check(townOk && fears && hears && grazes,
            "aidir the living world: a townsperson runs from a fire crying out (story thread lines), then goes indoors shaken; in a storm people go indoors; a bison bolts from a Corrupted thrall and from a fight it hears, and grazes round its home by day",
            $"town: {townWhy} fears={fears} hears={hears} grazes={grazes} {wildWhy}", "aidir");
    }
}
