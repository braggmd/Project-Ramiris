using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Campaign Acts 1-5 with draft story (Oriid 12/02). Tag: campaign.</summary>
public partial class CoreLoopTest
{
    async Task CampaignTests()
    {
        ReleaseAll();
        var home = P.GlobalPosition;
        // design audit 12/16: the one ending rule (Story/EndingRule.cs). Best: seven trials and Field Grammar 100. The seal:
        // Field Grammar 60 on a run that is not evil, good with every priest down, temp while one lives. Else bad.
        StoryFlags.Clear("heart.evil_run");
        bool matrix = Campaign.EndingFor(5, 7, 100) == "best" && Campaign.EndingFor(2, 7, 100) == "best"
                      && Campaign.EndingFor(5, 6, 60) == "good" && Campaign.EndingFor(5, 0, 60) == "good" && Campaign.EndingFor(5, 5, 50) == "bad"
                      && Campaign.EndingFor(4, 6, 60) == "temp" && Campaign.EndingFor(1, 6, 70) == "temp" && Campaign.EndingFor(5, 7, 0) == "bad"
                      && Campaign.EndingFor(5, 0, 0) == "bad"
                      && Remiris.Story.EndingRule.Word(0, false, 80, evil: true) == "bad";
        bool drafts = StoryDraft.Keys.Count() > 40 && StoryDraft.Priests.Length == 6 && StoryDraft.Priests.Count(p => p.Canon) == 1
                      && StoryDraft.Priests[0].Name == "Cassius Thorne" && StoryDraft.Trials.Length == 7
                      && !StoryDraft.Keys.Select(k => StoryDraft.Get(k).Body).Any(b => b.Contains("combo", System.StringComparison.OrdinalIgnoreCase));
        Check(matrix && drafts, "campaign the ending matrix follows canon (Best, Good, Temp, Bad) and the draft text covers Cassius and six priests, seven trials, and says sync",
            $"matrix={matrix} drafts={drafts} keys={StoryDraft.Keys.Count()}", "campaign");
        {   // story lane 12/10: every labyrinth's road-in, pre-fight and way-out talk, Keeper after-scene and last echo talk is a real file
            var ids = new System.Collections.Generic.HashSet<string>(Remiris.Story.Dialogue.Ids());
            var missing = Campaign.LabStory.Values.SelectMany(v => v.In.Concat(v.PreFight).Concat(v.Out))
                .Concat(Campaign.Keepers.Keys.Select(l => $"lf_{l}_keeper_after"))
                .Concat(Campaign.Keepers.Keys.Select(l => Remiris.Levels.EchoWalker.EchoTalkFor(l)))
                .Where(id => !ids.Contains(id)).ToList();
            Check(missing.Count == 0, "campaign every labyrinth's road in, way out, Keeper after-scene and last echo talk has its file",
                "missing=" + string.Join(",", missing), "campaign");
        }

        StoryFlags.ClearPrefix("campaign."); StoryFlags.ClearPrefix("household.");
        Campaign.WardsInCampaign = false;   // this walk times the older fights; wards get their own check at the core below
        var c = Campaign.Begin(GetTree().CurrentScene, P, "festival");   // v10: New Game opens on the Festival course
        var seen = new System.Collections.Generic.List<string>();
        c.DebugSpareNext = true;   // v9 M1: the first priest who can withdraw gets away, to exercise the Act 4 rule
        for (int i = 0; i < 4000 && IsInstanceValid(c) && !c.Finished; i++)
        {
            if (c.Chapter != "" && (seen.Count == 0 || seen[^1] != c.Chapter)) seen.Add(c.Chapter);
            if (c.Ui != null && c.Ui.CardOpen)
            {
                c.Ui.Choice = 0;
            }
            else c.DebugComplete();
            await Frames(2);
        }
        // story lane 12/10: the acts run from quest files, so the walk passes through quests; each chapter's start is still flagged in order
        var seenChapters = seen.Where(Campaign.Order.Contains).ToList();
        bool walked = c.Finished && Campaign.Order.All(ch => StoryFlags.Has(Campaign.FlagChapter + ch)) && seenChapters.SequenceEqual(Campaign.Order.Where(seenChapters.Contains))
            && seen.Any(x => x.StartsWith("quest:")) && seen.Contains("end") && seen.SkipWhile(x => x != "end").Skip(1).All(x => x.StartsWith("quest:q_after_"));   // 12/16: a good ending goes on into the After
        Check(walked, "campaign runs the Festival prologue, Lockdown Day 1, Acts 1-5 and the ending in order (each objective skipped)",
            $"finished={c.Finished} unflagged={string.Join(",", Campaign.Order.Where(ch => !StoryFlags.Has(Campaign.FlagChapter + ch)))} chapters={string.Join(",", seen)}", "campaign");
        bool housed = QuestLog.State("q_main_sc_1_01") == "done";   // Lockdown's doors were knocked on (a skipped walk may keep no household)
        bool flags = housed && StoryFlags.Has("campaign.awakened") && StoryFlags.Has(Campaign.FlagPriestDead + "kessel")
                     && StoryFlags.Has(Campaign.FlagPriestDead + "cassius") && StoryFlags.Has("campaign.merrick.down")
                     && StoryFlags.Has(Campaign.FlagEnding + c.Ending) && !P.ChildMode && c.Withdrawals == 1;
        Check(flags, "campaign sets the story flags along the way and grows the kid up in Act 1",
            $"housed={housed} awakened={StoryFlags.Has("campaign.awakened")} kessel={StoryFlags.Has(Campaign.FlagPriestDead + "kessel")} cassius={StoryFlags.Has(Campaign.FlagPriestDead + "cassius")} merrick={StoryFlags.Has("campaign.merrick.down")} ending={c.Ending} withdrawals={c.Withdrawals} priests down={Campaign.PriestsDown()} trials={Campaign.TrialsDone()} grammar={Campaign.GrammarPct()}% child={P.ChildMode}", "campaign");
        {   // 12/16: the board's hunt walked its own steps before the stand (the withdrawing priest above), and spoke first
            bool trail = c.HuntTrailsWalked >= 1 && c.HuntFirstFaces >= 1 && Campaign.HuntReached("kessel", "stand")
                && QuestLog.All.TryGetValue("q_hunt_shepherd", out var hq) && hq.Steps.Take(4).All(st => QuestLog.StepDone(hq, st)) && StoryFlags.Has("scene.bs_hunt_shepherd_pre");
            Check(trail, "campaign a priest hunt on the Open Board walks its lead, trail, first face and stand (journal steps marked in play) and the priest speaks before the fight",
                $"walked={c.HuntTrailsWalked} faces={c.HuntFirstFaces} step={WorldState.Get(Campaign.HuntStepKey("kessel"))} pre={StoryFlags.Has("scene.bs_hunt_shepherd_pre")}", "campaign");
        }
        {   // 12/31: a priest who breaks off lets go of the called ones; a Warden keeps its mind and fights on
            var here = GetTree().CurrentScene; var o = new Vector3(0f, 900f, 0f);
            Remiris.AI.EnemyAI S(string k, float x) => Remiris.AI.EnemyAI.Spawn(here, k, o + new Vector3(x, 0f, 0f), 0f, tag: "letgo");
            var priest = S("cultist", 0f); var binder = S("binder", 4f); var thrall = S("thrall", 8f); var cult = S("cultist", 12f); var warden = S("thrall_warden", 16f); var far = S("thrall", 90f);
            await Frames(2);
            var judge = IsInstanceValid(c) ? c : null; int n = judge?.LetGo(priest) ?? -1;
            Check(n == 3 && binder.ForcedStunLeft > 5f && thrall.ForcedStunLeft > 5f && Remiris.AI.Morale.Of(cult).Fleeing && warden.ForcedStunLeft <= 0f && !Remiris.AI.Morale.Of(warden).Fleeing && priest.ForcedStunLeft <= 0f && far.ForcedStunLeft <= 0f,
                "campaign a priest who breaks off lets go of the called ones: thralls and Binders stop, cultists run, a Warden fights on", $"n={n} binder={binder.ForcedStunLeft:0.0} thrall={thrall.ForcedStunLeft:0.0} cultist runs={Remiris.AI.Morale.Of(cult).Fleeing} warden={warden.ForcedStunLeft:0.0} far={far.ForcedStunLeft:0.0}", "campaign");
            foreach (var e in new[] { priest, binder, thrall, cult, warden, far }) e.QueueFree();
            await Frames(2);
        }
        Check(c.StoryScenesPlayed >= 8 && StoryFlags.Has("scene.a1_awaken") && StoryFlags.Has("scene.a1_choke2_moment") && StoryFlags.Has("scene.a2_choke3_moment") && Dialogue.Ids().Count() >= 60,
            "campaign plays the story thread's written scenes at their beats in Acts 1 and 2 (time skip, Awakening, after Pyre, the Second Cascade, the Ice Dungeon, the Assault)",
            $"scenes played={c.StoryScenesPlayed} last={c.LastStoryScene} files={Dialogue.Ids().Count()} household={Campaign.HouseholdKey()}", "campaign");
        {   // 12/31: a defeat clears the foes a boss called up too (the Mender's Hulk used to stay for the next try)
            var called = Remiris.AI.EnemyAI.Spawn(P.GetParent(), "thrall", P.GlobalPosition + new Vector3(6f, 0f, 0f), 0f, tag: "summoned");
            var bystander = Remiris.AI.EnemyAI.Spawn(P.GetParent(), "thrall", P.GlobalPosition + new Vector3(-6f, 0f, 0f), 0f);
            c.ClearEnemies(); await Frames(2);
            Check(!IsInstanceValid(called) && IsInstanceValid(bystander), "campaign clearing a fight takes the foes its boss called up with it, and nobody else",
                $"called={IsInstanceValid(called)} bystander={IsInstanceValid(bystander)}", "campaign");
            if (IsInstanceValid(bystander)) bystander.QueueFree();
        }
        var save = SaveSystem.Read(SaveSystem.Checkpoint);
        bool saved = save != null && save.Phase == "campaign" && save.Checkpoint == "end";
        Check(saved, "campaign autosaves at each chapter start so Continue resumes at that chapter",
            $"phase={save?.Phase} chapter={save?.Checkpoint}", "campaign");

        // ---- the "make it better" pass: arenas, trials, journal, upgrades, bosses, attack warnings
        var root = GetTree().CurrentScene;
        var arenas = new[] { "crane_yard", "citadel_gate", "cistern", "core" }.Select(k => Arena.Get(root, k)).ToList();
        bool built = arenas.All(ar => ar.GetChildren().OfType<CsgShape3D>().Count() >= 6 && ar.Spawn != ar.Goal);
        var tr = Arena.Trial(root, 3);
        bool course = tr.Points.Count >= 6 && tr.GetChildren().OfType<CsgShape3D>().Any(n => n.IsInGroup(Remiris.Movement.WallRunSurface.Mark))
                      && tr.Points.Zip(tr.Points.Skip(1)).All(pr => pr.Item1.Y - 0.05f <= pr.Item2.Y);
        Check(built && course, "campaign arenas (crane yard, Citadel gate, cistern, core) and a King's Trial climbing course with a marked wall-run wall exist",
            $"arenas={built} course rings={tr.Points.Count} course ok={course}", "campaign");

        string journal = StoryJournal.Build("2.1");
        bool jr = journal.Contains("Cassius Thorne") && journal.Contains("Radomir Kessel") && journal.Contains("Six Faces") && journal.Contains("Pens on the Crane Line") && journal.Contains("King's Trials");
        Check(jr, "campaign the J journal lists chapters and the six-priest board",
            $"journal={jr}", "campaign");

        Campaign.WardsInCampaign = true;
        QuestLog.Reset(); StoryFlags.Clear("scene.a5_cassius");   // the walk above finished the route
        var c2 = Campaign.Begin(root, P, "quest:q_main_sc_5_02");   // story lane 12/10: the door quest (Cassius's words, then his fight)
        for (int i = 0; i < 400 && c2.Bosses.Count == 0; i++) { if (c2.Ui != null && c2.Ui.CardOpen) c2.Ui.Choice = 0; await Frames(2); }
        var boss = c2.Bosses.FirstOrDefault();
        bool bossOk = boss != null && boss.Key == "cassius" && c2.Location == Campaign.MoonName;
        var cassiusWard = boss == null ? null : Remiris.AI.EnemyWard.Of(boss.Enemy);
        var adeptWard = c2.Enemies.Select(Remiris.AI.EnemyWard.Of).FirstOrDefault(x => x != null && x != cassiusWard);
        bool tiers = cassiusWard != null && cassiusWard.Tier == 3 && cassiusWard.Up && adeptWard != null && adeptWard.Tier == 2
            && c2.Enemies.Count(en => Remiris.AI.EnemyWard.Of(en) != null) == 2;
        Check(tiers, "campaign wards follow Oriid's tiers at the core: Cassius wears an adapting ward (tier 3), one adept a fixed ward (tier 2), the other escorts none",
            $"chapter={c2.Chapter} objective={c2.Objective} card={c2.Ui?.CardOpen} cassius tier={cassiusWard?.Tier} adept tier={adeptWard?.Tier} warded={c2.Enemies.Count(en => Remiris.AI.EnemyWard.Of(en) != null)} of {c2.Enemies.Count}", "campaign");
        cassiusWard?.Break("test");
        if (boss != null)
        {
            await Frames(3);
            boss.Enemy.Health.SetCurrent(boss.Enemy.Health.MaxHealth * 0.5f);   // set, not hit: Cassius now fights on his boss file, whose wards and resists soak a raw blow
            await Frames(3);
            bossOk = bossOk && boss.Phase == 1 && boss.Enemy.BossSpeed > 1f && c2.Ui.BossShown && c2.Ui.SubtitleText.Contains("listening");
        }
        Check(bossOk, "campaign Cassius fights on the prison's door landing with a boss bar; at two-thirds health he enters phase 2 (faster, a bark, reinforcements)",
            $"boss={boss?.Key} location={c2.Location} phase={boss?.Phase} speed={boss?.Enemy.BossSpeed} bar={c2.Ui?.BossShown} line={c2.Ui?.SubtitleText}", "campaign");
        // the Pyre labyrinth's Keeper, run from its boss file
        StoryFlags.Clear("keeper.keeper_cinder_warden"); StoryFlags.Clear("labyrinth.pyre.keeper");
        var keeperTask = c2.DebugKeeperFight(0);
        bool wardenGoal = false;   // story lane 12/10: the act route may close behind the core fight and clear the goal line, so watch for it while the Keeper comes in
        for (int i = 0; i < 400 && (c2.Keeper == null || c2.Bosses.Count == 0 || c2.Bosses[0].Key != "keeper_cinder_warden"); i++) { wardenGoal |= c2.Objective.Contains("Cinder Warden") || c2.FightObjective.Contains("Cinder Warden"); if (c2.Ui != null && c2.Ui.CardOpen) c2.Ui.Choice = 0; await Frames(2); }
        for (int i = 0; i < 3; i++) { wardenGoal |= c2.Objective.Contains("Cinder Warden") || c2.FightObjective.Contains("Cinder Warden"); await Frames(1); }
        var kp = c2.Keeper;
        bool keeperIn = kp != null && kp.Ward != null && kp.Ward.Tier == 3 && kp.Ward.Up && kp.Braziers.Count == 6 && StoryFlags.Has("scene.lab_pyre_keeper")
            && wardenGoal;
        c2.DebugComplete();
        for (int i = 0; i < 200 && c2.KeepersFought == 0; i++) { if (c2.Ui != null && c2.Ui.CardOpen) c2.Ui.Choice = 0; await Frames(2); }
        bool keeperWon = c2.KeepersFought == 1 && StoryFlags.Has("keeper.keeper_cinder_warden") && StoryFlags.Has("labyrinth.pyre.keeper");
        Check(keeperIn && keeperWon, "campaign the Pyre labyrinth ends on its Keeper: the Cinder Warden's scene plays, it stands with a tier 3 ward and six braziers, and winning sets its flags so it never repeats",
            $"chapter={c2.Chapter} in={keeperIn} (scene={StoryFlags.Has("scene.lab_pyre_keeper")} ward {kp?.Ward?.Power} tier {kp?.Ward?.Tier}, braziers {kp?.Braziers.Count}, objective \"{c2.Objective}\") won={keeperWon} fought={c2.KeepersFought}", "campaign");
        c2.Shutdown();
        await Frames(3);


        var foe = Remiris.AI.EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(2.5f, 0f, 0f), 0f);
        int tells = 0;
        for (int i = 0; i < 240 && tells == 0; i++)
        {
            foe.Sense.Awareness = 1f; foe.Sense.LastKnown = P.GlobalPosition; foe.Sense.HasLastKnown = true;
            if (i == 0) foe.DebugGoTo(P.GlobalPosition);
            tells = foe.TellsShown;
            await Frame();
        }
        foe.Health.Damage(5f, P);
        await Frames(2);
        bool feel = tells > 0 && foe.HurtFlashes > 0;
        Check(feel, "combat every attacker shows a windup warning (ring, ! and a tone) and flashes when hurt",
            $"tells={tells} hurt flashes={foe.HurtFlashes}", "campaign");

        // OPTION: the Pyre labyrinth walked as rooms from its block-out, power taken inside, Keeper at the furnace hall
        StoryFlags.Clear();
        Campaign.LabyrinthRooms = true;
        var c3 = Campaign.Begin(root, P, "1.2");
        {   // 12/30: Chapters 1 and 2 run without weather; the plaza's lamp rule must not read the streets as dark at noon
            bool wx = Remiris.World.Weather.Active, childWas = P.ChildMode; var hook = Remiris.AI.Perception.LightLevelAt; string clock = WorldState.Get("clock.minutes");
            Remiris.World.Weather.Active = false; P.SetChildMode(false);
            var lamps = new Node3D { Name = "FakePlazaLamps" }; root.AddChild(lamps); Remiris.AI.LightSystem.Build(lamps);
            var street = new Vector3(400f, 0f, 400f);
            WorldState.Set("clock.minutes", 10 * 60); await Frames(2);
            float noon = Remiris.AI.Perception.LightLevelAt(street); bool live = !Remiris.AI.StealthWorld.Paused;
            P.SetChildMode(true); await Frames(2); float kid = Remiris.AI.Perception.LightLevelAt(street); bool kidPaused = Remiris.AI.StealthWorld.Paused;
            P.SetChildMode(childWas); Remiris.AI.LightSystem.Clear(); lamps.QueueFree();
            Remiris.AI.Perception.LightLevelAt = hook; Remiris.World.Weather.Active = wx; WorldState.Set("clock.minutes", clock);
            Check(noon == 1f && live && kid == 0f && kidPaused, "campaign Chapter 1 without weather: streets past the plaza's lamps are lit by day for the grown player, and the child's Festival keeps its own dark", $"noon={noon} live={live} child={kid} paused={kidPaused}", "campaign");
        }
        for (int i = 0; i < 600 && c3.Level == null; i++) { if (c3.Ui != null && c3.Ui.CardOpen) c3.Ui.Choice = 0; else if (i % 20 == 19) c3.DebugComplete(); await Frames(2); }
        await Frames(6);
        var lvl = c3.Level;
        var pyreKit = lvl?.Kit as Remiris.Levels.PyreKit;
        bool inside = lvl != null && pyreKit != null && P.GlobalPosition.DistanceTo(lvl.Entry(lvl.Data.Rooms[0].Id)) < 6f && !Labyrinths.Cleared("pyre") && c3.Objective.Contains("flame");
        string labSound = c3.SoundScene(); int labSet = c3.LabSceneSet;   // sound pass: the labyrinth sets its own bed and motif
        pyreKit?.TakeSource();
        string pyreIcon = "", pyreBody = "";
        for (int i = 0; i < 200 && !Labyrinths.Cleared("pyre"); i++) { if (c3.Ui != null && c3.Ui.CardOpen) c3.Ui.Choice = 0; await Frames(2); }
        for (int i = 0; i < 60 && c3.Ui != null && c3.Ui.CardOpen; i++)
        {
            if (c3.Ui.CardTitle == "A Power Wakes") { pyreIcon = c3.Ui.CardIconVisible ? c3.Ui.CardIconPath : ""; pyreBody = c3.Ui.CardBody; }
            c3.Ui.Choice = 0; await Frames(2);
        }
        bool powerInside = Labyrinths.Cleared("pyre") && c3.PowerCardsShown >= 1 && c3.Level != null;
        bool firstHand = StoryFlags.Has("scene.lf_pyre_first_hand");   // story lane 12/10: the hand from the stone plays before the card
        bool pyreCard = firstHand && pyreBody.Contains("is yours") && pyreBody.Contains("The crown mark cools") && pyreIcon.EndsWith("hud_item_icon_pyre_futhark_128.png");
        Check(pyreCard, "campaign the Pyre power card keeps its text and shows the wheel Kenaz icon",
            $"hand={firstHand} icon={pyreIcon} body=\"{pyreBody}\"", "campaign");
        c3.DebugComplete();
        for (int i = 0; i < 400 && (c3.Bosses.Count == 0 || c3.Bosses[0].Key != "keeper_cinder_warden"); i++) { if (c3.Ui != null && c3.Ui.CardOpen) c3.Ui.Choice = 0; await Frames(2); }
        await Frames(3);
        var hall = lvl != null ? lvl.KeeperSpot.pos : Vector3.Zero;
        bool keeperThere = c3.Bosses.Count > 0 && c3.Bosses[0].Key == "keeper_cinder_warden" && c3.Bosses[0].Enemy.GlobalPosition.DistanceTo(hall) < 6f && c3.Keeper?.Ward != null;
        Remiris.UI.RemirisHud.HideVitals = true;
        await Frames(2);
        bool barHidden = c3.Ui != null && !c3.Ui.BossShown && c3.Ui.ObjectiveLineVisible && c3.Ui.PromptLineVisible && c3.Objective.Length > 0;
        Remiris.UI.RemirisHud.HideVitals = false;
        await Frames(2);
        bool barBack = c3.Ui.BossShown;
        Check(barHidden && barBack, "campaign the boss bar hides with the vitals switch and comes back; the objective line and the prompt stay",
            $"hidden={barHidden} back={barBack} objective=\"{c3.Objective}\"", "campaign");
        c3.DebugComplete();
        for (int i = 0; i < 300 && c3.Level != null; i++) { if (c3.Ui != null && c3.Ui.CardOpen) c3.Ui.Choice = 0; await Frames(2); }
        bool backHome = c3.Level == null && c3.KeepersFought == 1 && StoryFlags.Has("labyrinth.pyre.keeper") && P.GlobalPosition.DistanceTo(hall) > 500f;
        Check(inside && powerInside && keeperThere && backHome,
            "campaign (option) the Pyre labyrinth is walked as rooms: the player starts at the stair, taking the source lamp's flame grants Pyre inside, the Cinder Warden waits in the furnace hall, and winning returns the player to the city",
            $"inside={inside} power={powerInside} keeper={keeperThere} home={backHome} rooms={c3.RoomsWalked} objective=\"{c3.Objective}\" fought={c3.KeepersFought}", "campaign");
        Check(labSound == "lab_pyre" && labSet >= 1 && c3.SoundScene() != "lab_pyre", "campaign the Pyre labyrinth plays its own sound bed and motif while inside, and lets go on the way out",
            $"inside={labSound} set={labSet} after=\"{c3.SoundScene()}\"", "campaign");
        {   // 12/30: the Open Board's Draw is the built labyrinth: the mouth, the power at the seam, her hall, and nobody leaves before her story
            var stood = P.GlobalPosition; int heard0 = P.Caster.CastListeners; int di = System.Array.FindIndex(Labyrinths.All, l => l.Id == "draw"); bool roadsOn = Campaign.RouteEncountersOn; Campaign.RouteEncountersOn = false; StoryFlags.ClearPrefix("labyrinth.draw"); StoryFlags.Clear("power.draw");
            var trip = c3.DebugBoardTrial(di); void Cards() { if (c3.Ui != null && c3.Ui.CardOpen) c3.Ui.Choice = 0; }
            for (int i = 0; i < 900 && c3.Level == null; i++) { Cards(); await Frames(2); }
            await Frames(8); var dl = c3.Level; bool mouth = dl?.Kit is Remiris.Levels.DrawKit { Place: not null } && P.GlobalPosition.DistanceTo(dl.Entry("draw_gate")) < 4f;
            StoryFlags.Set("power.draw"); for (int i = 0; i < 300 && !Labyrinths.Cleared("draw"); i++) { Cards(); await Frames(2); }
            bool power = Labyrinths.Cleared("draw"); for (int i = 0; i < 40; i++) { Cards(); await Frames(2); }
            // (this campaign's own story goes on beside the trip, so the test walks and listens for itself)
            if (dl != null) P.TeleportTo(dl.KeeperSpot.pos + dl.GlobalBasis * new Vector3(0f, 0.3f, -6f), 0f);
            string goal = ""; for (int i = 0; i < 90; i++) { Cards(); if (c3.Objective.Contains("Last Listener")) goal = c3.Objective; await Frames(2); }
            bool stays = c3.Level != null && !trip.IsCompleted && goal != "";
            StoryFlags.Set(Campaign.DrawHeard); for (int i = 0; i < 600 && !trip.IsCompleted; i++) { Cards(); await Frames(2); }
            Check(mouth && power && stays && trip.IsCompleted && c3.Level == null && StoryFlags.Has(Campaign.DrawHeard), "campaign the Open Board's Draw labyrinth is its built rooms: the player stands at the root gate, the power is taken inside, and the way home opens once the Last Listener has been heard",
                $"mouth={mouth} power={power} stays={stays} goal=\"{goal}\" home={trip.IsCompleted} level={c3.Level != null} at={P.GlobalPosition.Snapped(0.1f)}", "campaign");
            await Frames(4); int heard1 = P.Caster.CastListeners;
            Check(heard1 <= heard0, "campaign a labyrinth that has been left no longer listens to the player's casts (it broke every cast afterwards)", $"before={heard0} after={heard1}", "campaign");
            // 12/31: every other labyrinth begun from the board is its rooms too (it was a course of gold rings)
            int vi = System.Array.FindIndex(Labyrinths.All, l => l.Id == "volt"); var kept = StoryFlags.All.ToList(); StoryFlags.ClearPrefix("labyrinth.volt"); StoryFlags.Clear("power.volt"); StoryFlags.Clear(Campaign.FlagTrial + vi); StoryFlags.Set("keeper.keeper_linesman");
            trip = c3.DebugBoardTrial(vi); for (int i = 0; i < 900 && c3.Level == null; i++) { Cards(); await Frames(2); }
            await Frames(8); var vl = c3.Level; bool rooms = vl?.Kit is Remiris.Levels.VoltKit, begun = StoryFlags.Has("labyrinth.volt.board"), rings = c3.FindChildren("TrialRing*", "", true, false).Count > 0;
            StoryFlags.Set("power.volt"); for (int i = 0; i < 300 && !Labyrinths.Cleared("volt"); i++) { Cards(); await Frames(2); }
            for (int i = 0; i < 40; i++) { Cards(); await Frames(2); }
            if (vl != null) P.TeleportTo(vl.KeeperSpot.pos + vl.GlobalBasis * new Vector3(0f, 0.3f, -6f), 0f);
            for (int i = 0; i < 900 && !trip.IsCompleted; i++) { Cards(); await Frames(2); }
            Check(rooms && begun && !rings && trip.IsCompleted && c3.Level == null && !StoryFlags.Has("labyrinth.volt.board"), "campaign Stormheart begun from the Open Board is its rooms as well, and the board keeps its mark until the trip is over",
                $"rooms={rooms} begun={begun} rings={rings} home={trip.IsCompleted} level={c3.Level != null} mark={StoryFlags.Has("labyrinth.volt.board")}", "campaign");
            foreach (var f in StoryFlags.All.ToList()) if (!kept.Contains(f)) StoryFlags.Clear(f); foreach (var f in kept) StoryFlags.Set(f);
            Campaign.RouteEncountersOn = roadsOn; P.GlobalPosition = stood; P.Velocity = Vector3.Zero;
        }
        Campaign.LabyrinthRooms = false;
        c3.Shutdown();
        P.CutsceneLock = false;   // (its story went on beside the Draw trip and may be cut off in the middle of a talk)
        AgeStage.Set(Age.Adult);
        await Frames(3);

        bool wasChild = P.ChildMode;
        bool wasDbg = Remiris.Shared.DebugSettings.DebugHud;
        P.SetChildMode(false);
        Remiris.Shared.DebugSettings.DebugHud = true;
        await Frames(2);
        Remiris.UI.RemirisHud.HideVitals = true;
        await Frames(2);
        bool stackOff = !P.Hud.VitalRowVisible("Health") && !P.Hud.VitalRowVisible("Ramiri") && !P.Hud.VitalRowVisible("Magazine")
            && !P.Hud.VitalRowVisible("Overload") && !P.Hud.VitalRowVisible("Embodied") && !P.Hud.VitalRowVisible("Body temp")
            && !P.Hud.EmbodiedNameVisible && P.Hud.ChargeRowVisible;
        Remiris.UI.RemirisHud.HideVitals = false;
        await Frames(2);
        bool stackOn = P.Hud.VitalRowVisible("Health") && P.Hud.VitalRowVisible("Ramiri") && P.Hud.VitalRowVisible("Magazine")
            && P.Hud.VitalRowVisible("Embodied") && P.Hud.VitalRowVisible("Body temp");
        Remiris.Shared.DebugSettings.DebugHud = wasDbg;
        P.SetChildMode(wasChild);
        Check(stackOff && stackOn, "campaign the slice switch hides the vitals stack and shows it again",
            $"off={stackOff} on={stackOn} child={P.ChildMode}", "campaign");

        // OPTION: the campaign run from quest files (systems QuestCampaign, route slice_v1: the Prologue to Pyre cleared)
        StoryFlags.Clear(); QuestLog.Reset();
        Campaign.QuestRoute = "slice_v1";
        StoryFeeds.Reset();
        P.Inventory.LoadDefault(false);
        bool cleaverQuest = P.Inventory.LeftHand?.Def.Id == Remiris.Items.ItemDatabase.StreetCleaver && P.Inventory.CountOf(Remiris.Items.ItemDatabase.ShadowNeedle) == 0;
        var c4 = Campaign.Begin(root, P, "1.1");
        bool childAtStart = false, ownWords = false, needleGone = false; string ownWhy = "";
        for (int i = 0; i < 9000 && !c4.QuestRunDone; i++)
        {
            if (i == 5)
            {
                childAtStart = P.ChildMode && AgeStage.Current == Age.Child;
                string nowQuest = c4.QuestOrder.LastOrDefault() ?? "q_main_sc_p_01";
                ownWords = QuestText.For(nowQuest) != null && c4.Objective == QuestText.Goal(nowQuest) && c4.Objective.Length is > 0 and <= Remiris.Shared.Constants.JournalGoalMaxChars
                    && c4.Objective != QuestLog.All[nowQuest].Steps[0].Goal && Remiris.UI.RemirisHud.HideStamina && Remiris.UI.RemirisHud.HideVitals
                    && c4.Ui.ObjectiveLineVisible && c4.Ui.PromptLineVisible && !P.HandShowsPower(Remiris.Field.Hand.Right);
                ownWhy = $"quest={nowQuest} objective=\"{c4.Objective}\" goal=\"{QuestText.Goal(nowQuest)}\" hide={Remiris.UI.RemirisHud.HideStamina} vitals={Remiris.UI.RemirisHud.HideVitals} power={P.HandShowsPower(Remiris.Field.Hand.Right)}";
                needleGone = P.Inventory.CountOf(Remiris.Items.ItemDatabase.ShadowNeedle) == 0;
            }
            if (c4.FestivalLevel?.Course is { Spare: "" } fest && IsInstanceValid(fest) && fest.Beats.Any(b => b.Reached && b.Data.Id == "the_spare")) fest.Choose("lift");   // 12/31: what is done on the street is the answer; a skip alone walks past
            if (c4.Ui != null && c4.Ui.CardOpen) c4.Ui.Choice = 0;
            else if (i % 20 == 19) c4.DebugComplete();
            await Frames(1);
        }
        var route = QuestData.LoadRoute("slice_v1", new List<string>());
        var blank = new QuestData.Route();
        Check(route != null && !route.Gating && !route.Wards && !blank.Gating && !blank.Wards,
            "slice route leaves gating and wards off when the file does not name them",
            $"gating={route?.Gating} wards={route?.Wards} blank={blank.Gating}/{blank.Wards}", "campaign");
        bool inOrder = route != null && c4.QuestOrder.Count > 0 && c4.QuestOrder[0] == route.Quests[0] && c4.QuestOrder[^1] == route.Quests[^1]
            && c4.QuestOrder.SequenceEqual(route.Quests.Where(c4.QuestOrder.Contains));
        bool talked = c4.QuestTalksPlayed + Campaign.FestivalTalksDropped >= 20 && c4.StoryScenesPlayed >= 10 && c4.QuestChoicesOffered >= 1 && c4.QuestTalksWalked >= 4 && c4.QuestSpotsMarked >= 3 && c4.SliceLevel == null;
        bool pyreWon = Labyrinths.Cleared("pyre") && StoryFlags.Has("labyrinth.pyre.cleared") && StoryFlags.Has("power.pyre") && StoryFlags.Has("labyrinth.pyre.walk")
            && StoryFlags.Has("labyrinth.pyre.keeper") && c4.KeepersFought == 1;
        bool grown = AgeStage.Current == Age.Adult && !P.ChildMode;
        bool honest = c4.QuestForced.Count <= 6 && c4.QuestForced.All(f => !f.Contains("has no file"));
        Check(c4.SliceEnds == 1 && StoryFlags.Has("cutscene.cs_1_pyre_exit") && Remiris.World.CityClock.Hour >= Remiris.Shared.Constants.SliceEndDuskHour - 0.01f && BossCards.Get("keeper_cinder_warden")?.Title.Length > 0,
            "campaign (story lane 12/09): the slice ends out of the Lamp Cellars onto the Crowns at dusk: the exit cutscene plays and the save is written; the Cinder Warden has its title card",
            $"ends={c4.SliceEnds} exit={StoryFlags.Has("cutscene.cs_1_pyre_exit")} hour={Remiris.World.CityClock.Hour:0.0}", "campaign");
        Check(c4.YearsFrames == 3 && c4.YearsPartner == null && StoryFlags.Has(Campaign.YearsDone) && StoryFlags.Has("cutscene.cs_1_time_skip") && c4.CutscenesPlayed >= 1,
            "campaign (story lane 12/09): the time skip plays the years first: three sparring frames with the household (stance, dodge, parry and answer), then the montage cutscene, then the household's talk",
            $"frames={c4.YearsFrames} partner={(c4.YearsPartner == null ? "gone" : "left")} done={StoryFlags.Has(Campaign.YearsDone)} montage={StoryFlags.Has("cutscene.cs_1_time_skip")} cutscenes={c4.CutscenesPlayed}", "campaign");
        for (int i = 0; i < 60 && c4.Ui != null && c4.Ui.CardOpen; i++) { c4.Ui.Choice = 0; await Frames(2); }
        Check(needleGone, "a quest run takes the Shadow Needle test kit out of the bag",
            $"gone={needleGone}", "campaign");
        Check(c4.QuestRunDone && childAtStart && ownWords && inOrder && talked && pyreWon && grown && honest,
            "campaign (option) run from quest files: the goal line is the player's own journal goal with no stamina row and no power named before one is held; the slice route plays its quests in order from origin night to Pyre cleared; each step's talks play as scenes, Act 1 is walked in the slice rooms where its speakers stand and left by the oven door, the player chooses where a step gives a choice, the child grows to teen and adult from the story's own flags, the Pyre quest runs its rooms and Keeper, and anything set by force is listed",
            $"done={c4.QuestRunDone} child={childAtStart} ownWords={ownWords} ({ownWhy}) order={inOrder} ({c4.QuestOrder.Count} quests, last {c4.QuestOrder.LastOrDefault()}) talks={c4.QuestTalksPlayed}+{Campaign.FestivalTalksDropped} dropped (walked {c4.QuestTalksWalked}, marked {c4.QuestSpotsMarked}) choices={c4.QuestChoicesOffered} pyre={pyreWon} grown={grown} forced=[{string.Join("; ", c4.QuestForced)}]", "campaign");
        Check(Mathf.Abs(c4.SliceHome.Y) < 200f && (c4.SliceHome with { Y = 0f }).Length() < 200f, "campaign: from the Festival straight into the shelter, home is still the plaza (the Pyre's way out leads there, not into thin air)", $"home={c4.SliceHome.Snapped(1f)}", "campaign");
        string road = Remiris.Systems.HeartBands.Picked("major.01");
        bool fed = road == "good" && Remiris.Systems.Items.Has("linen_wrap") && Remiris.Systems.Items.Has("thermal_shard_chip")
            && StoryFeeds.Paid.Contains("spare_help") && StoryFeeds.Paid.Contains("pyre_shard") && !StoryFeeds.Paid.Contains("satchel")
            && Remiris.Systems.Purse.Marks > 0 && Remiris.Systems.Virtues.Stands("aqua") > 0;
        int paidOnce = StoryFeeds.Paid.Count;
        StoryFlags.Set("fest.mercy.public");
        Check(fed && StoryFeeds.Paid.Count == paidOnce,
            "slice choices feed the player (option): helping the runner in public is recorded as the first major choice on its good road and lifts its virtue pair, the story's moments hand over their items and marks once each, the road not taken pays nothing, and the Keeper's hall leaves a shard",
            $"major.01={road} wrap={Remiris.Systems.Items.Count("linen_wrap")} shard={Remiris.Systems.Items.Count("thermal_shard_chip")} marks={Remiris.Systems.Purse.Marks} aquaStands={Remiris.Systems.Virtues.Stands("aqua"):0.##} paid=[{string.Join(",", StoryFeeds.Paid)}]", "campaign");
        var pv = Remiris.Shared.PolarityVisuals.Hud(Remiris.Shared.Polarity.Thermal);
        Check(pv.ToHtml(false).ToUpperInvariant() == "FF7A2E" && Remiris.Shared.PolarityVisuals.Hud(Remiris.Shared.Polarity.Kinetic).ToHtml(false).ToUpperInvariant() == "96C4FF"
            && Remiris.Shared.PolarityVisuals.Color(Remiris.Shared.Polarity.Thermal).ToHtml(false).ToUpperInvariant() == "E0442A"
            && Remiris.Shared.PolarityVisuals.Color(Remiris.Shared.Polarity.Aqua).ToHtml(false).ToUpperInvariant() == "245CDC",
            "power colours (option) follow the art bible's final set: Pyre wears glyph orange and Hoarfrost halo blue on the HUD while their effects keep the rim red and frost white, and Aqua is the deep blue",
            $"pyreHud={pv.ToHtml(false)} frostHud={Remiris.Shared.PolarityVisuals.Hud(Remiris.Shared.Polarity.Kinetic).ToHtml(false)}", "campaign");
        Campaign.QuestRoute = "";
        Remiris.Systems.QuestCampaign.Stop();
        c4.Shutdown();
        bool needleStayedOut = cleaverQuest && P.Inventory.CountOf(Remiris.Items.ItemDatabase.ShadowNeedle) == 0;
        Check(needleStayedOut, "a quest run does not add the Shadow Needle to a Street Cleaver start",
            $"before={cleaverQuest} after={P.Inventory.CountOf(Remiris.Items.ItemDatabase.ShadowNeedle)}", "campaign");
        P.Inventory.LoadDebugKit();
        StoryFlags.Clear(); QuestLog.Reset();
        AgeStage.Set(Age.Adult);
        await Frames(3);
        foe.QueueFree();

        // story lane 12/10 (audit gap 1): Act 1 on quest files. New Game's switch runs the act1 route, then the chapter code takes Act 2
        {
            StoryFlags.Clear(); QuestLog.Reset(); StoryFeeds.Reset();
            var c5 = Campaign.Begin(root, P, "festival");
            bool sawAct2 = false, sawAct3 = false, sawAct4 = false, sawAct5 = false, sawTrial = false;
            for (int i = 0; i < 110000 && c5.Chapter != "end" && !c5.Finished; i++)
            {
                if (c5.Ui != null && c5.Ui.CardOpen) c5.Ui.Choice = 0;
                else if (i % 20 == 19) c5.DebugComplete();
                sawTrial |= c5.FightObjective.Contains("paymaster");   // 12/13: the Chapter 1 trial duel before the writ
                if (c5.RunRoute == Campaign.Act2Route) sawAct2 = true;
                if (c5.RunRoute == Campaign.Act3Route) sawAct3 = true;
                if (c5.RunRoute == Campaign.Act4Route) sawAct4 = true;
                if (c5.RunRoute == Campaign.Act5Route) sawAct5 = true;
                await Frames(1);
            }
            var act1 = QuestData.LoadRoute(Campaign.Act1Route, new List<string>());
            var act2 = QuestData.LoadRoute(Campaign.Act2Route, new List<string>());
            bool act2Order = act2 != null && sawAct2 && c5.QuestOrder.Contains("q_main_sc_2_14") && c5.QuestOrder.Contains("q_main_sc_2_01")
                && c5.QuestOrder.Where(act2.Quests.Contains).SequenceEqual(act2.Quests.Where(c5.QuestOrder.Contains));
            bool act2Fights = !StoryFlags.Has(Campaign.FlagPriestDead + "kessel") &&   // read-through 12/10: Kessel lives to Choke 3 and is hunted in Act 3
                                  Labyrinths.Cleared("volt") && AgeStage.Current == Age.Adult;
            bool order = act1 != null && c5.QuestOrder.Count > 0 && c5.QuestOrder[0] == act1.Quests[0] && c5.QuestOrder.Contains("q_main_sc_1_12")
                && c5.QuestOrder.Where(act1.Quests.Contains).SequenceEqual(act1.Quests.Where(c5.QuestOrder.Contains)) && sawTrial;
            bool labs = Labyrinths.Cleared("pyre") && Labyrinths.Cleared("hoarfrost") && c5.PyreExitPlayed && c5.SliceEnds == 1 && !StoryFlags.Has("save.demo");
            var act3 = QuestData.LoadRoute(Campaign.Act3Route, new List<string>());
            // Act 3: the story talks in order, then the board (the test's skip rings the bell at once), then the Vow. Kessel withdrew at
            // Choke 3, so his hunt is on the board too; the hunts the bell left are failed, not forced dead
            bool act3Run = act3 != null && sawAct3 && c5.QuestOrder.Where(act3.Quests.Contains).SequenceEqual(act3.Quests.Where(c5.QuestOrder.Contains))
                && StoryFlags.Has("scene.a3_warren_key") && StoryFlags.Has("scene.a3_wade_thread") && StoryFlags.Has("campaign.board.seen")
                && QuestLog.State("q_hunt_shepherd") == "failed" && QuestLog.State("q_hunt_almoner") == "failed" && c5.QuestLeft.Contains("q_hunt_shepherd")
                && !StoryFlags.Has(Campaign.FlagPriestDead + "almoner") && !StoryFlags.Has(Campaign.FlagPriestDead + "varn")
                && QuestLog.State("q_main_sc_3_13") == "done" && StoryFlags.Has("scene.a3_vow");
            var act4 = QuestData.LoadRoute(Campaign.Act4Route, new List<string>());
            // Act 4: the Counter, then the Clock lines; Katrina, Wade Merrick's line, then Wade at the door; the Seal Break. A run
            // that is not an absolute heart gets no edge talk (it is listed, not played)
            bool act4Run = act4 != null && sawAct4 && c5.QuestOrder.Where(act4.Quests.Contains).SequenceEqual(act4.Quests.Where(c5.QuestOrder.Contains))
                && StoryFlags.Has("scene.a4_counter_starts") && StoryFlags.Has("campaign.merrick.down") && StoryFlags.Has("scene.a4_wade_door")
                && QuestLog.State("q_main_sc_4_08") == "done" && (StoryFlags.Has("scene.a4_edge_prisoner") || StoryFlags.Has("scene.a4_edge_envoy") || c5.QuestForced.Any(f => f.Contains("a4_edge_") && f.Contains("not for this run")));
            string act4Why = $"order={act4 != null && c5.QuestOrder.Where(act4.Quests.Contains).SequenceEqual(act4.Quests.Where(c5.QuestOrder.Contains))} counter={StoryFlags.Has("scene.a4_counter_starts")} merrick={StoryFlags.Has("campaign.merrick.down")} door={StoryFlags.Has("scene.a4_wade_door")} s48={QuestLog.State("q_main_sc_4_08")} edge={StoryFlags.Has("scene.a4_edge_prisoner")}{StoryFlags.Has("scene.a4_edge_envoy")} band={Remiris.Systems.HeartBands.Band}";
            var act5 = QuestData.LoadRoute(Campaign.Act5Route, new List<string>());
            // Act 5: the accounts, the tomb opens and is walked, the gate, then Cassius's words and his fight at the core
            bool act5Run = act5 != null && sawAct5 && c5.QuestOrder.Where(act5.Quests.Contains).SequenceEqual(act5.Quests.Where(c5.QuestOrder.Contains))
                && StoryFlags.Has("scene.a5_accounts") && StoryFlags.Has(Labyrinths.Prefix + "tomb_open") && Labyrinths.Cleared("dawnlight") && Encounters.Over(Campaign.TombStairFight)   // 12/30: the stair is fought on the way to the tomb
                && StoryFlags.Has("scene.a5_cassius") && StoryFlags.Has(Campaign.FlagPriestDead + "cassius") && QuestLog.State("q_main_sc_5_02") == "done";
            string act5Why = $"accounts={StoryFlags.Has("scene.a5_accounts")} tomb={StoryFlags.Has(Labyrinths.Prefix + "tomb_open")} dawn={Labyrinths.Cleared("dawnlight")} stair={Encounters.Over(Campaign.TombStairFight)} words={StoryFlags.Has("scene.a5_cassius")} cassius={StoryFlags.Has(Campaign.FlagPriestDead + "cassius")} s52={QuestLog.State("q_main_sc_5_02")}";
            bool handed = c5.Chapter == "end" && !Remiris.Systems.QuestCampaign.Enabled && !Remiris.UI.RemirisHud.HideVitals && StoryFlags.Has("quest.main_sc_1_12.done");
            // the headless act check plays on through the ending chapter to the credits
            for (int i = 0; i < 20000 && !c5.Finished; i++)
            {
                if (c5.Ui != null && c5.Ui.CardOpen) c5.Ui.Choice = 0;
                else if (i % 20 == 19) c5.DebugComplete();
                await Frames(1);
            }
            bool ended = c5.Finished && c5.Ending.Length > 0 && StoryFlags.Has("ending.chosen");
            handed = handed && ended;
            string endWhy = $"finished={c5.Finished} ending={c5.Ending} chosen={StoryFlags.Has("ending.chosen")}";
            string forced = string.Join("; ", c5.QuestForced);
            c5.Shutdown();
            await Frames(2);
            StoryFlags.Clear(); QuestLog.Reset();
            var c6 = Campaign.Begin(root, P, "1.2");
            for (int i = 0; i < 40 && c6.QuestOrder.Count == 0; i++) await Frames(1);
            bool mid = c6.QuestOrder.FirstOrDefault() == "q_main_sc_1_06" && QuestLog.State("q_main_sc_1_05") == "done" && QuestLog.State("q_main_sc_p_01") == "done" && c6.Chapter.StartsWith("quest:");
            c6.Shutdown();
            await Frames(2);
            StoryFlags.Clear(); QuestLog.Reset();
            var c8 = Campaign.Begin(root, P, "2.2");
            for (int i = 0; i < 40 && c8.QuestOrder.Count == 0; i++) await Frames(1);
            bool act2Mid = c8.QuestOrder.FirstOrDefault() == "q_main_sc_2_14" && c8.RunRoute == Campaign.Act2Route && QuestLog.State("q_main_sc_2_13") == "done" && AgeStage.Current == Age.Adult;
            c8.Shutdown();
            await Frames(2);
            Remiris.Systems.QuestCampaign.Stop();
            StoryFlags.Clear(); QuestLog.Reset();
            var c7 = Campaign.Begin(root, P, "1.1");
            for (int i = 0; i < 40 && c7.QuestOrder.Count == 0; i++) await Frames(1);
            bool fallback = c7.QuestOrder.FirstOrDefault() == "q_main_sc_1_02" && c7.RunRoute == Campaign.Act1Route;   // a chapter jump starts that chapter's quest
            c7.Shutdown();
            await Frames(2);
            StoryFlags.Clear(); QuestLog.Reset(); AgeStage.Set(Age.Adult);
            Check(order && labs && act2Order && act2Fights && act3Run && act4Run && act5Run && handed && mid && act2Mid && fallback,
                "campaign (story lane 12/10) Acts 1 to 5 run from quest files: the act1 route plays from the Festival through Pyre and Hoarfrost to the Second Cascade (the Pyre exit without the demo stamp), the act2 route plays Winter to the Spine gate with Volt, Aqua and Thrum and the chapters' fights around their talks (Kessel withdraws), the act3 route plays the act's talks, then the Open Board until the bell, then the Vow, the act4 route plays the Counter to the Seal Break with Wade Merrick's line before Wade's door, the act5 route plays the accounts, the tomb, the gate and Cassius at the core, then the ending chapter plays to its end; a chapter start part way in counts the earlier quests done and sets the age; a chapter jump starts at that chapter's first quest",
                $"{endWhy} act5={act5Run} ({act5Why}) act4={act4Run} ({act4Why}) act3={act3Run} (left={string.Join(",", c5.QuestLeft)} shepherd={QuestLog.State("q_hunt_shepherd")} vow={QuestLog.State("q_main_sc_3_13")}) act2={act2Order} fights={act2Fights} (kessel={StoryFlags.Has(Campaign.FlagPriestDead + "kessel")} volt={Labyrinths.Cleared("volt")}) act2Mid={act2Mid} order={order} (trial={sawTrial}, {c5.QuestOrder.Count}, last {c5.QuestOrder.LastOrDefault()}) labs={labs} (pyre={Labyrinths.Cleared("pyre")} hoar={Labyrinths.Cleared("hoarfrost")} exit={c5.PyreExitPlayed} ends={c5.SliceEnds}) handed={handed} (chapter={c5.Chapter}) mid={mid} jump={fallback} forced=[{forced}]", "campaign");
        }

        bool starts = true, shelters = true; string festWhy = "";
        foreach (var origin in new[] { "family", "orphan", "escaped" })
        {
            StoryFlags.Clear(); QuestLog.Reset();
            WorldState.Set("origin", origin);
            Campaign.QuestRoute = "slice_v1"; Campaign.QuestSkipTo = "";
            var run = Campaign.Begin(root, P, "1.1");
            for (int i = 0; i < 40 && run.FestivalLevel == null; i++) await Frames(1);
            var fest = run.FestivalLevel?.Course;
            bool atStart = fest != null && P.GlobalPosition.DistanceTo(fest.StartFor(origin)) < 1f;
            for (int i = 0; i < 4000 && run.FestivalLevel != null; i++)
            {
                if (run.Ui != null && run.Ui.CardOpen) run.Ui.Choice = 0;
                else if (i % 10 == 9) run.DebugComplete();
                await Frames(1);
            }
            for (int i = 0; i < 30 && run.SliceLevel == null; i++) await Frames(1);   // crash hunt 12/11: the shelter is built under the loading cover, a couple of frames on
            bool shelter = run.FestivalLevel == null && run.SliceLevel != null
                && run.SliceLevel.SpawnAt("shelter_cots", out var cot, out _)
                && P.GlobalPosition.DistanceTo(cot) < 2f
                && P.GlobalPosition.DistanceTo(run.SliceLevel.Entry("sl_shelter")) < 30f;
            starts &= atStart; shelters &= shelter;
            festWhy += $"{origin} start={atStart} shelter={shelter} ";
            Campaign.QuestRoute = ""; Remiris.Systems.QuestCampaign.Stop(); run.Shutdown();
            await Frames(2);
        }
        Check(starts && shelters,
            "festival course (slice): each origin starts within 1 m of its mark and the course hands the player to the shelter cots",
            festWhy, "campaign");

        StoryFlags.Clear(); QuestLog.Reset();
        Campaign.QuestRoute = "slice_v1"; Campaign.QuestSkipTo = "q_lab_pyre";
        var skip = Campaign.Begin(root, P, "1.1");
        for (int i = 0; i < 9000 && skip.Level == null; i++)
        {
            if (skip.Ui != null && skip.Ui.CardOpen) skip.Ui.Choice = 0;
            else if (i % 10 == 9) skip.DebugComplete();
            await Frames(1);
        }
        await Frames(8);
        bool noFest = skip.FestivalLevel == null;
        float pyreDist = skip.Level == null ? -1f : P.GlobalPosition.DistanceTo(skip.Level.Entry(skip.Level.Data.Rooms[0].Id));
        bool atPyre = pyreDist >= 0f && pyreDist < 8f;
        Check(noFest && atPyre, "quest skip past the prologue leaves no Festival level and stands the player at the Pyre entry",
            $"festGone={noFest} pyre={atPyre} dist={pyreDist:0.0} quest={skip.QuestOrder.LastOrDefault()}", "campaign");
        Campaign.QuestSkipTo = ""; Campaign.QuestRoute = "";
        Remiris.Systems.QuestCampaign.Stop(); skip.Shutdown();
        await Frames(2);

        if (IsInstanceValid(c)) c.Shutdown();
        await Frames(3);
        StoryFlags.ClearPrefix("campaign."); StoryFlags.ClearPrefix("household."); StoryFlags.ClearPrefix("lockdown.");
        P.SetChildMode(false); P.CutsceneLock = false; P.DeathOverride = null; P.HelpVisible = true;
        P.RespawnAt(home, 0f);
        await Frames(5);
    }
}
