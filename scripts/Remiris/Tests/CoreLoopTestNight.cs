using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Field;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/30 the city at night: the watch's rules (Systems/NightRules), its patrols (Levels/NightWatch), people who run for
/// help (Story/LawWitness), and the four effects of the city's works that nothing read (rail, night crime, fires, being taken
/// in). Tag: nightwatch.</summary>
public partial class CoreLoopTest
{
    async Task NightWatchTests()
    {
        if (P == null) return;
        ReleaseAll();
        await AliveAgain();
        P.CutsceneLock = false;
        var flags0 = StoryFlags.All.ToList(); var pos0 = P.GlobalPosition; float yaw0 = P.GlobalRotation.Y; bool child0 = P.ChildMode; var guard0 = P.Health.LethalGuard;
        var clock0 = CityClock.StartOverride; bool wx0 = Weather.Active; int cap0 = LawDriver.CapLevel; bool time0 = WorldTime.Enabled;
        if (child0) P.SetChildMode(false);
        Weather.Active = false; LawDriver.CapLevel = 2;
        var errs = NightRules.Validate();
        void Fresh(float hour, int day = 4) { StoryFlags.Load(new List<string>()); WorldState.Set("act", 1); WorldState.Set(Purse.MoneyKey, 200); CityClock.Reset(); CityClock.StartOverride = (day - 1) * 1440 + (int)(hour * 60f); }
        const string War = "warrenrow";
        try
        {
            // ---- the curfew: a warning, then a fine, the night counted over midnight, a nod from a street that likes you
            Fresh(21.5f); bool early = !NightRules.Curfew;
            Fresh(23f); bool late = NightRules.Curfew;
            var a = NightRules.Stopped(War); int m1 = Purse.Marks;
            CityClock.StartOverride = 4 * 1440 + 60;   // one in the morning, the same night
            var b = NightRules.Stopped("inkward"); bool fined = b == (NightRules.Stop.Fined, Constants.NightFine) && Purse.Marks == m1 - Constants.NightFine && LawDriver.Heat > 0f && LawDriver.Wanted == 0;
            CityClock.StartOverride = 4 * 1440 + 22 * 60 + 30; bool next = NightRules.Stopped(War).What == NightRules.Stop.Warned;
            WorldState.Set(Deeds.OpKey + War, Constants.DeedWarm); bool nod = NightRules.Stopped(War) == (NightRules.Stop.Waved, 0);
            Check(errs.Count == 0 && early && late && a == (NightRules.Stop.Warned, 0) && m1 == 200 && fined && next && nod,
                "nightwatch from ten to five the watch warns once a night, fines after that, and waves on somebody the street likes",
                $"errs=[{string.Join("; ", errs.Take(4))}] early={early} late={late} first={a} second={b} next={next} nod={nod}", "nightwatch");

            // ---- what a guard saw is learnt at dawn, for three nights, in that district; told once
            Fresh(23f, 4);
            NightRules.Saw(War, "lamp"); NightRules.Saw("dustveil", "lamp");
            bool notYet = !NightRules.Knows(War, "lamp") && NightRules.News(War) == "";
            CityClock.StartOverride = 4 * 1440 + 23 * 60; NightRules.Dawn(5);
            bool learnt = NightRules.Knows(War, "lamp") && !NightRules.Knows("inkward", "lamp") && !NightRules.Knows("dustveil", "lamp");
            string news = NightRules.News(War); bool once = news.Contains("Warrenrow") && NightRules.News(War) == "";
            CityClock.StartOverride = 6 * 1440 + 23 * 60; bool third = NightRules.Knows(War, "lamp");
            CityClock.StartOverride = 7 * 1440 + 23 * 60; bool over = !NightRules.Knows(War, "lamp");
            bool cut = NightRules.CutBell(War, 0) && NightRules.BellCut(War, 0) && !NightRules.CutBell(War, 0) && !NightRules.BellCut(War, 1);
            CityClock.StartOverride = 8 * 1440 + 23 * 60; cut &= !NightRules.BellCut(War, 0);
            NightRules.Saw(War, "bell"); NightRules.Dawn(9); cut &= !NightRules.CutBell(War, 0);
            StoryFlags.Set("night.met"); bool book = NightRules.Lines().Count() > NightRules.Book.Count && StoryJournal.Build("").Contains("The streets at night");
            Check(notYet && learnt && once && third && over && cut && book,
                "nightwatch what a guard saw is learnt at dawn and answered for three nights in that district, told once and written down; a cut bell has a new rope by morning, and a chain once they have seen it cut",
                $"notYet={notYet} learnt={learnt} once={once} third={third} over={over} cut={cut} book={book}", "nightwatch");

            // ---- a face in the dark
            Fresh(23f);
            float close = LawDriver.Recognition(NightRules.Cover(Vector3.Zero, 4f, false)), off = LawDriver.Recognition(NightRules.Cover(Vector3.Zero, 10f, false)), lamp = LawDriver.Recognition(NightRules.Cover(Vector3.Zero, 10f, true));
            Fresh(12f); float noon = LawDriver.Recognition(NightRules.Cover(Vector3.Zero, 10f, false));
            Check(close >= LawDriver.UnknownBelow && off < LawDriver.UnknownBelow && lamp >= LawDriver.UnknownBelow && noon == 1f,
                "nightwatch at night, out of the light and a few steps off, nobody can swear to a face; close by, under a lamp or by day they can", $"close={close:0.00} off={off:0.00} lamp={lamp:0.00} noon={noon:0.00}", "nightwatch");

            // ---- the works' four effects
            Fresh(12f);
            int fare0 = CityRail.Fare(170f); bool all = Enumerable.Range(0, 40).All(n => NightRules.PackOut("ring_cellars", n));
            float crime0 = CityWorks.Mult("night_crime"), rail0 = CityWorks.Mult("rail");
            void Finish(string key) { foreach (var w in CityWorks.Works.Where(w => w.Stages.Any(st => st.Effect.ContainsKey(key)))) WorldState.Set($"works.{w.Id}.stage", w.Stages.Count); }
            Finish("rail"); Finish("night_crime");
            float crime = CityWorks.Mult("night_crime"); int fare1 = CityRail.Fare(170f);
            var packs = new[] { "ring_cellars", "warren_night", "vein_night", "ink_night" };
            int home = packs.Sum(p => Enumerable.Range(0, 100).Count(n => !NightRules.PackOut(p, n)));
            bool steady = packs.All(p => NightRules.PackOut(p, 7) == NightRules.PackOut(p, 7));
            Check(crime0 == 1f && rail0 == 1f && all && fare1 < fare0 && crime < 0.9f && steady && Mathf.Abs(home / 400f - (1f - crime)) < 0.08f,
                "nightwatch works that make the rail cheaper lower the fare, and works that make the nights safer keep that share of the night's packs at home",
                $"fare {fare0}->{fare1} crime x{crime:0.00} home {home}/400 all={all}", "nightwatch");
            var grid = new ElementGrid();
            grid.PaintRegion(new Rect2(-20f, -20f, 40f, 40f), 0f, Surface.Grass, true);
            float Burn(float scale, Vector3 at)
            {
                grid.DouseIn(Vector3.Zero, 10f, scale);
                var c = grid.At(at); c.Now = c.Base; c.Fuel = Stimuli.Fuel(c.Base); c.Regrow = 0f; grid.Ignite(c, null);
                float t = 0f; while (c.Burning && t < 60f) { grid.Step(0.1f); t += 0.1f; }
                return t;
            }
            float slow = Burn(1f, new Vector3(0.2f, 0f, 0.2f)), fast = Burn(2f, new Vector3(-6f, 0f, -6f)), outside = Burn(2f, new Vector3(17f, 0f, 17f));
            Check(fast < slow * 0.7f && Mathf.Abs(outside - slow) < slow * 0.25f, "nightwatch works that put fires out faster shorten a fire inside the city's walls and leave the land as it was",
                $"plain={slow:0.0} city={fast:0.0} land={outside:0.0}", "nightwatch");

            await NightStreetTests(Fresh);
        }
        finally
        {
            LawDriver.Clean(); LawDriver.CapLevel = cap0; Weather.Active = wx0; CityClock.StartOverride = clock0; WorldTime.Enabled = time0;
            StoryFlags.Load(flags0);
            P.Health.LethalGuard = guard0; P.Health.Revive(); P.TeleportTo(pos0, yaw0);
            if (child0) P.SetChildMode(true);
        }
        await Frames(2);
    }

    /// <summary>In the streets, with real guards and real people.</summary>
    async Task NightStreetTests(System.Action<float, int> fresh)
    {
        const string War = "warrenrow";
        fresh(23f, 4); Campaign.OpenedThisRun.Clear();
        var at = new Vector3(-3000f, 300f, 3000f);
        var plaza = TestPlaza(at);
        await Frames(2);
        P.TeleportTo(at + Vector3.Up * 0.3f, 0f);
        WorldHome.Quiet = false;
        WorldHome.Build(plaza, P);
        await Frames(3);
        var k = WorldHome.Kit;
        if (k == null) { Check(false, "nightwatch the city stands", "no kit", "nightwatch"); WorldHome.Quiet = true; plaza.QueueFree(); return; }
        k.FreezeFoes = true;
        bool busy = false;
        var s = StreetDangers.Attach(k, P, (def, tag, p, yaw, loop) => EnemyAI.Spawn(k.Level, def, p, yaw, loop, tag), () => busy);
        s.SetPhysicsProcess(false);
        var w = NightWatch.Instance;
        var rail = CityRail.Attach(k, () => busy);
        await Frames(40);

        // ---- laid out: a round and bells on clear ground in every district with a watch, stops up every line
        var bad = new List<string>();
        foreach (var d in NightRules.Districts) if (w.Patrols.All(p => p.District != d)) bad.Add(d + ":no patrol");
        foreach (var p in w.Patrols)
        {
            int hit = p.Round.Count(q => Campaign.StreetBlocked(q + Vector3.Up * 0.1f, 0.5f));
            if (hit > 0) bad.Add($"{p.District}:{hit}/{p.Round.Count} blocked");
            if (w.Bells.Count(b => b.District == p.District) < 1) bad.Add(p.District + ":no bell");
        }
        bool lines = rail.Stops.Count == 10 && rail.Stops.All(x => x.Other != null && x.At.DistanceTo(x.Other.At) > 60f);
        Check(bad.Count == 0 && lines, "nightwatch each district with a watch has its round on clear street and bells beside it, and a rail stop stands at both ends of every high street",
            $"bad=[{string.Join(",", bad)}] bells={w.Bells.Count} stops={rail.Stops.Count}", "nightwatch");

        w.Always = true;
        var war = w.Patrols.First(p => p.District == War);
        var foes = new List<EnemyAI>();
        async Task Out(float from = 48f)
        {   // the patrol steps out ahead of the player, well off
            fresh(23f, 4); LawDriver.Clean();
            foreach (var q in w.Patrols) { q.Post.Beaten = -99; if (q.Guards.Count > 0) { foreach (var g in q.Guards) if (NightWatch.Up(g.E)) g.E.QueueFree(); q.Guards.Clear(); q.Post.Live.Clear(); } q.Now = NightWatch.Doing.Round; q.NoiseWait = 0f; q.SeenAgo = 99f; q.Hunted = false; q.Post.Angry = 0f; q.Notice = 0f; }
            war.At = war.Len * 0.5f; war.Back = false;
            P.Health.Heal(9999f); P.Velocity = Vector3.Zero;
            P.TeleportTo(RegionKit.PathPoint(war.Path, war.At + from, 0f) + Vector3.Up * 0.2f, 0f);
            typeof(NightWatch).GetField("_letBe", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(w, 0f);
            for (int i = 0; i < 60 && war.Guards.Count == 0; i++) await Frame();
            await Frames(3);
        }
        async Task<bool> Until(System.Func<bool> done, int frames) { for (int i = 0; i < frames; i++) { if (done()) return true; await Frame(); } return done(); }
        EnemyAI Lead() => war.Up.First().E;
        void Beside(float ahead, float side = 0f) { var e = Lead(); P.TeleportTo(e.GlobalPosition + e.Forward * ahead + e.Forward.Cross(Vector3.Up) * side + Vector3.Up * 0.15f, 0f); }

        // ---- a stop: seen, spoken to, reached, warned; nobody strikes
        await Out();
        bool pair = war.Guards.Count == 2 && war.Guards.Count(g => g.Lit) == 1 && war.Up.All(g => g.E.Blind && StreetDangers.IsGuard(g.E));
        var from0 = pair ? Lead().GlobalPosition : Vector3.Zero; await Frames(120); bool walks = pair && Lead().GlobalPosition.DistanceTo(from0) > 2f;
        float hp = P.Health.Current; w.LastStop.ToString();
        if (pair) Beside(9f);
        bool spoke = await Until(() => war.Now == NightWatch.Doing.Stopping, 240);
        bool stopped = await Until(() => w.Stops == 1, 900);
        await Frames(60);
        bool calm = P.Health.Current >= hp && w.LastStop == NightRules.Stop.Warned && war.Now == NightWatch.Doing.Round && LawDriver.Wanted == 0;
        await Frames(120); calm &= w.Stops == 1;
        busy = true; if (pair) Beside(9f); await Frames(120); bool aside = war.Now == NightWatch.Doing.Round; busy = false;
        Check(pair && walks && spoke && stopped && calm && aside, "nightwatch two guards with one lantern walk the high street; somebody out late is told to stand, walked up to and warned, then let be; a story talk holds them off",
            $"pair={pair} walks={walks} spoke={spoke} stopped={stopped} calm={calm} aside={aside} last={w.LastSaid} now={war.Now} hp={P.Health.Current:0}/{hp:0}", "nightwatch");

        // ---- slipping them: out of sight long enough and they have lost you, and learn it
        await Out(); Beside(12f);
        await Until(() => war.Now == NightWatch.Doing.Stopping, 240);
        P.TeleportTo(k.CityCentre + new Vector3(0f, 0.4f, 60f), 0f);
        // stay within the patrol's keep: behind its back on the same street
        P.TeleportTo(Lead().GlobalPosition - Lead().Forward * 75f + Vector3.Up * 0.2f, 0f);
        bool lost = await Until(() => w.Lost == 1, 1200);
        NightRules.Dawn(5); CityClock.StartOverride = 4 * 1440 + 23 * 60; bool third = NightRules.Knows(War, "slip");
        Check(lost && third, "nightwatch out of their sight for a few seconds and they have lost you; having seen you go, they walk with a third guard the next nights", $"lost={lost} third={third} now={war.Now}", "nightwatch");

        // ---- the lantern: out, they see five steps; put out unseen it was the wind, in their sight it is learnt
        await Out();
        var g0 = war.Guards.First(g => g.Lamp != null);
        ElementWorld.ApplyStimulusAt(g0.Lamp.GlobalPosition, Stimulus.Wet, 0.3f, 1f, P);
        bool dark = !g0.Lit && !g0.Lamp.Visible && war.Dark;
        Beside(14f); await Frames(90); bool blind = war.Now == NightWatch.Doing.Round && !war.Sees;
        NightRules.Dawn(5); bool wind = !NightRules.Knows(War, "lamp");
        bool relit = await Until(() => g0.Lit, (int)(Constants.NightLampOut * 60f) + 120);
        await Out(); g0 = war.Guards.First(g => g.Lamp != null);
        Beside(10f); await Until(() => war.Sees, 200); w.Snuff(war, g0);
        NightRules.Dawn(5); CityClock.StartOverride = 4 * 1440 + 23 * 60; bool two = NightRules.Knows(War, "lamp");
        Check(dark && blind && wind && relit && two, "nightwatch water puts the lantern out: they see a few steps until it is lit again and blame the wind, unless they had just seen you, and then they learn",
            $"dark={dark} blind={blind} wind={wind} relit={relit} two={two}", "nightwatch");

        // ---- learnt: two lanterns, one lit from the other; both out and they stand and listen, for less long than the old one took
        await Out(); w.DebugFree(war); NightRules.Saw(War, "lamp"); NightRules.Dawn(CityClock.Day);
        war.At = war.Len * 0.5f; war.Back = false; w.DebugStepOut(war); await Frames(5);
        var pairLit = war.Guards.Where(g => g.Lit).ToList(); bool bothLit = pairLit.Count == 2; if (!bothLit) { Check(false, "nightwatch a watch that has learnt the lantern trick carries two", $"lit={pairLit.Count}", "nightwatch"); return; }
        float apart = bothLit ? pairLit[0].E.GlobalPosition.DistanceTo(pairLit[1].E.GlobalPosition) : 0f;
        ElementWorld.ApplyStimulusAt(pairLit[0].Lamp.GlobalPosition, Stimulus.Wet, 0.3f, 1f, P);
        bool oneOnly = !pairLit[0].Lit && pairLit[1].Lit && war.Now == NightWatch.Doing.Round;
        bool shared = await Until(() => pairLit[0].Lit, (int)(Constants.NightLampShare * 60f) + 30);
        foreach (var g in pairLit) { ElementWorld.ApplyStimulusAt(g.Lamp.GlobalPosition, Stimulus.Wet, 0.3f, 1f, P); await Frames(30); }
        bool stand = await Until(() => war.Now == NightWatch.Doing.Waiting, 60);
        await Frames(240); float faces = pairLit[0].E.Forward.Dot(pairLit[1].E.Forward); bool stillDark = war.Dark;
        Beside(0f, 9f); await Frames(60); bool passes = war.Now == NightWatch.Doing.Waiting && !war.Sees;   // still feet to one side, nine metres off
        bool again = await Until(() => war.Guards.All(g => g.Lamp == null || g.Lit) && war.Now != NightWatch.Doing.Waiting, (int)(Constants.NightLampStrike * 60f));
        Check(bothLit && apart > 4f && oneOnly && shared && stand && stillDark && faces < -0.5f && passes && again, "nightwatch a watch that has learnt the lantern trick carries two, lights one from the other, and with both out stands back to back until a new light is struck; the dark still hides who goes round them",
            $"both={bothLit} apart={apart:0.0} one={oneOnly} shared={shared} stand={stand} dark={stillDark} faces={faces:0.00} passes={passes} again={again}", "nightwatch");

        // ---- roofs, noises
        await Out(); Beside(8f, 0f); var up = P.GlobalPosition + Vector3.Up * 6f;
        P.SetPhysicsProcess(false); P.GlobalPosition = up; await Frames(60); bool above = !war.Sees && war.Now == NightWatch.Doing.Round;
        P.SetPhysicsProcess(true);
        await Out(); var thrown = Lead().GlobalPosition + Lead().Forward.Cross(Vector3.Up) * 7f - Lead().Forward * 4f;
        WorldNoise.Emit(GetTree(), thrown, 14f, "rock");
        bool goes = war.Now == NightWatch.Doing.Looking && war.Going >= 0;
        var stays = war.Guards[1 - Mathf.Max(0, war.Going)].E; var was = stays.GlobalPosition;
        bool there = await Until(() => (war.Guards[Mathf.Max(0, war.Going)].E.GlobalPosition - thrown).Length() < 3f, 600);
        bool waits = stays.GlobalPosition.DistanceTo(was) < 1.5f;
        bool back = await Until(() => war.Now == NightWatch.Doing.Round, 900);
        war.NoiseWait = 0f; WorldNoise.Emit(GetTree(), thrown, 14f, "rock"); await Until(() => war.Now == NightWatch.Doing.Round, 1800);
        NightRules.Dawn(5); CityClock.StartOverride = 4 * 1440 + 23 * 60; war.NoiseWait = 0f;
        WorldNoise.Emit(GetTree(), Lead().GlobalPosition, 14f, "rock"); bool tired = war.Now == NightWatch.Doing.Round && NightRules.Knows(War, "noise");
        Check(above && goes && there && waits && back && tired, "nightwatch they don't look up; one goes to a noise while the other waits, and after two for nothing in one night they stop going",
            $"above={above} goes={goes} there={there} waits={waits} back={back} tired={tired}", "nightwatch");

        // ---- fair to somebody running (12/30, measured with Debug/NightBot): called from well off, with a moment to answer; feet behind them turn a head
        await Out(); Beside(24f); await Frames(10);
        float callAt = 0f, callT = 0f, stopT = 0f; int was0 = w.Stops;
        for (int i = 0; i < 900 && w.Stops == was0; i++)
        {
            var lead = Lead(); var to = (lead.GlobalPosition - P.GlobalPosition) with { Y = 0f };
            if (to.Length() > 1.5f) P.TeleportTo(P.GlobalPosition + to.Normalized() * 8f / 60f, 0f);   // a run, straight at them
            await Frame();
            if (war.Now == NightWatch.Doing.Stopping && callAt == 0f) { callAt = to.Length(); callT = i / 60f; }
            stopT = i / 60f;
        }
        bool fair = callAt > 9f && w.Stops == was0 + 1 && stopT - callT >= Constants.NightGrace - 0.05f;
        await Out(); P.TeleportTo(Lead().GlobalPosition - Lead().Forward * 7f + Vector3.Up * 0.2f, 0f); await Frames(30);
        bool quiet = war.Now == NightWatch.Doing.Round;   // standing still behind them
        Beside(0f); await Out(); P.TeleportTo(Lead().GlobalPosition - Lead().Forward * 7f + Vector3.Up * 0.2f, Mathf.Atan2(-Lead().Forward.X, -Lead().Forward.Z));
        Input.ActionPress(InputActions.MoveForward); bool heard = await Until(() => war.Now == NightWatch.Doing.Looking && war.Steps || war.Now == NightWatch.Doing.Stopping, 90); Input.ActionRelease(InputActions.MoveForward);
        // gone after the call: that was the warning
        fresh(23f, 4); NightRules.Ran(); bool spent = NightRules.Stopped(War).What == NightRules.Stop.Fined; fresh(23f, 4);
        Check(fair && quiet && heard && spent, "nightwatch somebody running at them is called from ten steps and more and has a moment before the hand on the shoulder; running feet behind them turn a head; getting away spends the night's warning",
            $"fair={fair} call={callAt:0.0} m grace={stopT - callT:0.0} s quiet={quiet} heard={heard} spent={spent}", "nightwatch");

        // ---- a lit lantern shows somebody crouched in the open; a stone from the heap by the bell holds both their eyes
        await Out(); P.TeleportTo(Lead().GlobalPosition + Lead().Forward * 11f + Vector3.Up * 0.2f, 0f);
        if (!P.CrouchLatched) { Input.ActionPress(InputActions.Duck); await Frames(6); Input.ActionRelease(InputActions.Duck); }
        bool low = await Until(() => P.Movement.IsCrouching, 60);
        bool shown = await Until(() => war.Sees, 40);
        w.Snuff(war, war.Guards.First(x => x.Lamp != null)); await Frames(12); bool gone = !war.Sees;
        P.ClearCrouch();
        await Out(); var heap = w.Bells.Where(b => b.District == War && b.Heap != Vector3.Zero).OrderBy(b => b.At.DistanceTo(Lead().GlobalPosition)).First();
        w.DebugFree(war); P.TeleportTo(heap.Heap + new Vector3(0.6f, 0.2f, 0f), 0f); await Until(() => heap.Stones.Count > 0, 90);
        int lay = heap.Stones.Count, had0 = P.Rocks; bool took = P.TryPickUp() && P.Rocks == had0 + 1;
        await Out(); P.TeleportTo(Lead().GlobalPosition - Lead().Forward * 8f + Vector3.Up * 0.2f, Mathf.Atan2(-Lead().Forward.X, -Lead().Forward.Z) + 1f);   // from behind them, past them to one side
        war.NoiseWait = 0f; bool threw = P.ThrowRock(); bool drawn = await Until(() => war.Now == NightWatch.Doing.Looking && war.Going >= 0 && !war.Steps, 150);
        bool eyes = false;
        if (drawn) { var o = war.Guards[0].E; var toN = (war.Goal - o.GlobalPosition) with { Y = 0f }; P.TeleportTo(o.GlobalPosition + toN.Normalized().Cross(Vector3.Up) * 6f + Vector3.Up * 0.2f, 0f); await Frames(20); eyes = !war.Sees && war.Now == NightWatch.Doing.Looking; }
        Check(low && shown && gone && lay == Constants.NightStones && took && threw && drawn && eyes, "nightwatch a lit lantern shows somebody crouched in the open and a dead one doesn't; the cobbles by a bell can be picked up and thrown, and the noise has both guards' eyes",
            $"low={low} shown={shown} gone={gone} stones={lay} took={took} threw={threw} drawn={drawn} eyes={eyes}", "nightwatch");

        // ---- a bell brings them, a cut rope can't
        await Out();
        var bell = w.Bells.Where(b => b.District == War).OrderBy(b => b.At.DistanceTo(Lead().GlobalPosition)).First();
        bool rang = w.Ring(bell) && war.Now == NightWatch.Doing.ToBell;
        bool came = await Until(() => war.Up.Any(g => (g.E.GlobalPosition - bell.At).Length() < 4f), 1500);
        P.TeleportTo(bell.At + new Vector3(0.8f, 0.2f, 0f), 0f); w.CutNow(bell); await Frames(3);
        bool dumb = !w.Ring(bell) && !bell.Rope.Visible;
        // struck, they fight, and the one they beat is taken in for less once the works stand
        await Out(); Beside(3f); var struck = Lead(); struck.Health.Damage(3f, P); await Frames(10);
        bool angry = war.Up.All(g => !g.E.Blind);
        int min0 = CityClock.Minutes; P.Health.SetCurrent(3f); P.Health.Damage(80f, struck); await Frames(3);
        bool taken = !P.Health.IsDead && s.LastTaken == War && CityClock.Minutes == min0 + Constants.TakenInMinutes && P.Health.Current < P.Health.MaxHealth * 0.6f;
        foreach (var x in CityWorks.Works.Where(x => x.Stages.Any(st => st.Effect.ContainsKey("death_cost")))) WorldState.Set($"works.{x.Id}.stage", x.Stages.Count);
        float cost = CityWorks.Mult("death_cost"); min0 = CityClock.Minutes; P.Health.SetCurrent(3f);
        s.TakeIn(war.Post); await Frames(2);
        bool less = cost < 1f && CityClock.Minutes == min0 + Mathf.RoundToInt(Constants.TakenInMinutes * cost) && P.Health.Current > P.Health.MaxHealth * 0.62f;
        Check(rang && came && dumb && angry && taken && less, "nightwatch a bell brings the patrol running and a cut one is dumb; struck, they fight and take a beaten player in, which costs less time and health once the city's works stand",
            $"rang={rang} came={came} dumb={dumb} angry={angry} taken={taken} last={s.LastTaken} less={less} cost={cost:0.00} hp={P.Health.Current:0}/{P.Health.MaxHealth:0}", "nightwatch");

        await WitnessTests(k, w, fresh, Until);

        // ---- the rail: a ride by day, none after eleven, none with a warrant, dearer the longer the line
        fresh(12f, 4); LawDriver.Clean();
        var stop = rail.Stops.First(x => x.Ring && x.District == War);
        P.TeleportTo(stop.At + Vector3.Up * 0.3f, 0f); rail.Tick(0.1f);
        bool asks = rail.Prompt.Contains("Warrenrow") && rail.Prompt.Contains(CityRail.Fare(stop.Metres).ToString());
        int had = Purse.Marks, min = CityClock.Minutes;
        bool rode = rail.Ride(stop) && P.GlobalPosition.DistanceTo(stop.Other.At) < 4f && had - Purse.Marks == CityRail.Fare(stop.Metres) && CityClock.Minutes == min + Constants.RailMinutes;
        rail.Ride(stop.Other); rode &= P.GlobalPosition.DistanceTo(stop.At) < 4f;
        LawDriver.Report("assault", War, 4); LawDriver.Report("assault", "inkward", 4); bool refused = LawDriver.Wanted >= 2 && !rail.Ride(stop); LawDriver.Clean();
        bool residents = !rail.Ride(rail.Stops.First(x => x.Ring && x.District == "crown_terraces"));
        fresh(23.5f, 4); bool last = !rail.Ride(stop) && P.LastMessage.Contains("last car");
        Check(asks && rode && refused && residents && last, "nightwatch the rail takes a fare up a high street and back, not after eleven, not with a warrant, and not into a shut district",
            $"asks={asks} ({rail.Prompt}) rode={rode} refused={refused} residents={residents} last={last}", "nightwatch");

        // ---- a car on every line: it runs by day, over people's heads, and sleeps at the Ring after eleven
        fresh(12f, 4); var car = rail.Cars.First(c => c.District == War); car.Wait = 0f; float from = car.At, top = 0f; bool ends = false;
        for (int i = 0; i < 1200; i++) { rail.Tick(0.1f); if (car.At > 25f && car.At < car.Len - 25f) top = Mathf.Max(top, car.Body.GlobalPosition.Y - stop.At.Y); ends |= car.At >= car.Len; }
        bool lampsOn = car.Lamps.Visible;
        fresh(23.5f, 4); for (int i = 0; i < 1500; i++) rail.Tick(0.1f);
        bool asleep = car.At <= 0f && !car.Lamps.Visible;
        Check(rail.Cars.Count * 2 == rail.Stops.Count && ends && top > 5f && lampsOn && asleep, "nightwatch a car runs each line by day over the street and sleeps dark at the Ring after the last ride", $"cars={rail.Cars.Count} stops={rail.Stops.Count} ends={ends} top={top:0.0} lamps={lampsOn} asleep={asleep} at={car.At:0}", "nightwatch");

        rail.QueueFree(); s.QueueFree(); await Frames(2);
        WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true;
        await Frames(3);
    }

    async Task WitnessTests(RegionKit k, NightWatch w, System.Action<float, int> fresh, System.Func<System.Func<bool>, int, Task<bool>> until)
    {
        const string War = "warrenrow";
        var law = Law.Attach(this, P);
        async Task<Vector3> Crowd()
        {   // noon in Warrenrow, beside somebody who is out
            fresh(12f, 4); LawDriver.Clean(); law.DebugForget();
            P.TeleportTo(RegionKit.PathPoint(k.WatchPath(War), RegionKit.PathLength(k.WatchPath(War)) * 0.85f) + Vector3.Up * 0.2f, 0f);
            await Frames(120);
            var n = k.Npcs.Where(n => n.District == War && n.Body != null && !(n.Job ?? "").Contains("guard")).OrderBy(n => n.Pos.DistanceTo(P.GlobalPosition)).FirstOrDefault();
            if (n == null) return P.GlobalPosition;
            P.TeleportTo(n.Pos + new Vector3(4f, 0.2f, 0f), 0f); await Frames(5);
            return P.GlobalPosition;
        }
        // ---- they run, arrive, and the report lands in that district
        var at = await Crowd();
        bool seen = law.Commit("theft", at); var r = law.Running; string saw1 = $"{law.Last} body={r?.Body?.Name} npc={r?.Npc?.Id} d={r?.District} goal={r?.Goal - r?.Body?.GlobalPosition}";
        bool runs = seen && r is { Npc: not null } && r.District == War;
        float d0 = runs ? r.Body.GlobalPosition.DistanceTo(r.Goal) : 0f; await Frames(60);
        bool nearer = runs && (law.Running == null || r.Body.GlobalPosition.DistanceTo(r.Goal) < d0 - 2f);
        P.TeleportTo(at + new Vector3(0f, 0f, 0f), 0f);
        bool told = await until(() => law.Reports == 1, 3000);
        bool filed = LawDriver.Heat > 0f && Deeds.Log().Any(e => e.District == War && e.Kind == "theft" && e.State == Deeds.Know.Known);
        // ---- paid
        at = await Crowd(); law.Commit("theft", at); r = law.Running; int m = Purse.Marks;
        bool paid = r != null && law.PayOff(r) && Purse.Marks == m - LawDriver.Hush("theft") && law.Pending == 0 && r.Npc?.Errand == null && LawDriver.Heat == 0f && Deeds.Log().Single().State == Deeds.Know.Secret;
        // ---- in their way
        at = await Crowd(); law.Commit("theft", at); r = law.Running; bool stood = false;
        for (int i = 0; i < 900 && r != null && !stood; i++)
        {
            var dir = ((r.Goal - r.Body.GlobalPosition) with { Y = 0f }).Normalized();
            P.TeleportTo((r.Body.GlobalPosition + dir * 1.2f) with { Y = at.Y }, 0f); await Frame(); stood = law.Cornered == 1;
        }
        bool wakes = stood && law.Pending == 0 && Deeds.Log().Single().State == Deeds.Know.Wakes && LawDriver.Heat == 0f;
        Check(runs && nearer && told && filed && paid && wakes, "nightwatch whoever sees a crime in the open city runs for a guard or a bell and the report lands there; paid, they saw nothing; stood in the way of, they tell at dawn",
            $"runs={runs} nearer={nearer} told={told} filed={filed} paid={paid} stood={stood} wakes={wakes} first={saw1} last={law.Last}", "nightwatch");

        // ---- every bell cut near them: they run further, or stand there; and in the dark nobody knows who
        at = await Crowd(); law.Commit("theft", at); r = law.Running; bool farther = false; string first = "";
        if (r?.Bell is { } b1) { first = b1.District + b1.Index; w.CutNow(b1); await Frames(3); farther = law.Running == null || r.Bell != b1; }
        else farther = r != null;
        at = await Crowd(); CityClock.StartOverride = 3 * 1440 + 23 * 60; await Frames(40);
        var late = k.Npcs.Where(n => n.Body != null && n.Word != "home").OrderBy(n => n.Pos.DistanceTo(at)).FirstOrDefault();
        bool dark = late != null;
        if (dark) { var to = late.Pos;
            for (int i = 0; i < 48; i++)
            {   // ten steps off this one and no nearer to anybody
                var q = late.Pos + new Vector3(Mathf.Cos(i * 0.4f), 0f, Mathf.Sin(i * 0.4f)) * (9.5f + i / 16 * 1.5f);
                if (k.Npcs.All(n => n.Body == null || n.Pos.DistanceTo(q) > 9f) && !Campaign.StreetBlocked(q + Vector3.Up * 0.2f, 0.5f)) { to = q; break; }
            }
            P.TeleportTo(to + Vector3.Up * 0.2f, 0f); await Frames(4); bool lit = StealthWorld.Lit(P.GlobalPosition, GetTree()); bool saw = law.Commit("theft", P.GlobalPosition); dark = !saw || lit || law.Pending == 0 && LawDriver.Heat == 0f; }
        Check(farther && dark, "nightwatch a cut bell sends the runner on, and a crime ten steps off in the dark is nobody's by name", $"farther={farther} first={first} dark={dark} last={law.Last}", "nightwatch");
        law.DebugForget(); law.QueueFree(); await Frames(2);
    }
}
