using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/31: the end of Chapter 5 in the moon prison (Story/CampaignMoon.cs). Tag: moon. --moon-only=walk,story,ENDING picks parts.</summary>
public partial class CoreLoopTest
{
    async Task MoonTests()
    {
        var pick = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--moon-only="))?["--moon-only=".Length..].Split(',');
        bool On(string part) => pick == null || pick.Contains(part);
        ReleaseAll();
        if (On("tower")) await TowerOnFoot();
        if (On("walk")) await MoonOnFoot();
        if (On("heard")) await MoonHeard();
        if (On("story")) await MoonInTheStory();
        foreach (var e in new[] { "the_watch", "the_parting", "ascension", "saiyas_ascension", "the_final_king", "iron_seal", "damnation", "redemption", "the_unmaking" }) if (On(e)) await MoonEnding(e);
    }

    /// <summary>The prison from its gate to every place in the window room on the player's own feet.</summary>
    async Task MoonOnFoot()
    {
        var home = P.GlobalPosition;
        var lv = Blockout.Build(_main, "moon_prison", new Vector3(5200f, 400f, 5200f), P, spawnFoes: false); await Frames(6);
        {   // the look: few pieces, no box of the block-out drawn, and nothing of it left in the way
            var look = (MoonKit)lv.Kit; int meshes = look.Place?.FindChildren("*", "MeshInstance3D", true, false).Count ?? 0;
            var drawn = lv.FindChildren("*", "CSGShape3D", true, false).OfType<CsgShape3D>().Where(b => b.IsVisibleInTree() && b.Layers != 0 && b.Operation == CsgShape3D.OperationEnum.Union && b.GetParent() is not CsgShape3D).Select(b => b.Name.ToString()).ToList();
            Check(look.Place != null && meshes is > 8 and < 60 && look.PlaceTriangles < 120000 && drawn.Count <= 8, "moon the prison's look is a small number of pieces, with the plain blocks out of sight", $"meshes={meshes} tris={look.PlaceTriangles} drawn={drawn.Count}: {string.Join(",", drawn.Take(14))}", "moon");
        }
        string at = ""; int falls = lv.Respawns; var legs = new List<string>();
        Vector3 W(string room, float x, float y, float z) => lv.World(lv.Data.RoomById(room), new Vector3(x, y, z));
        async Task<bool> Go(string name, Vector3 to, bool leaps = false)
        {
            for (int tries = 0; tries < 3; tries++)
            {
                var path = BodyPath.Find(lv, P.GlobalPosition, to, new[] { P.GetRid() }, leaps: leaps);
                if (!path.Found) { at = $"{name}: no way at={lv.ToLocal(P.GlobalPosition).Snapped(0.1f)} nearest={lv.ToLocal(path.Nearest).Snapped(0.1f)} {path.Why(to)}"; return false; }
                var w = new StepWalker(path.Steps) { High = 0.5f }; bool ok = true;
                for (int i = 0; i < 60 * 120 && ok && !w.Done; i++) { ok = w.Tick(P, 1f / 60f); await Frames(1); }
                w.Release(); at = $"{name}: {w.Where(P)} at={lv.ToLocal(P.GlobalPosition).Snapped(0.1f)}";
                if (ok && w.Done) { legs.Add(name); return true; }
            }
            return false;
        }
        async Task<bool> Ladder(string id, Blockout.Ladder l)
        {   // at its foot, facing in: hold forward to the top
            for (int i = 0; i < 60 * 20; i++)
            {
                var to = lv.ToGlobal(l.Top) - P.GlobalPosition; to.Y = 0f; if (to.LengthSquared() > 0.04f) P.Rotation = new Vector3(0f, Mathf.Atan2(-to.X, -to.Z), 0f);
                Input.ActionPress(InputActions.MoveForward); await Frames(1);
                if (lv.ToLocal(P.GlobalPosition).Y >= l.Top.Y - 0.05f && lv.OnLadder == null) break;
            }
            Input.ActionRelease(InputActions.MoveForward); await Frames(8);
            at = $"{id}: at={lv.ToLocal(P.GlobalPosition).Snapped(0.1f)} top={l.Top.Snapped(0.1f)}";
            if (lv.ToLocal(P.GlobalPosition).Y < l.Top.Y - 0.5f) return false;
            legs.Add(id); return true;
        }
        async Task<bool> Walk()
        {
            P.TeleportTo(lv.Entry("moon_gate"), Mathf.Pi); await Frames(6);
            if (!await Go("the cold wall", W("moon_hall1", 0f, 0f, 36f))) return false;
            var k = (MoonKit)lv.Kit;
            for (int i = 0; i < 60 * 6 && !k.WallOpen; i++) { if (i % 20 == 0) k.Hit(Polarity.Luminous, W("moon_hall1", 0f, 1f, 39.8f)); await Frames(1); }
            if (!k.WallOpen) { at = "the wall stayed shut"; return false; }
            var ladders = lv.Ladders.Where(l => l.Kind == "ladder").OrderBy(l => l.Bottom.Y).ToList();
            foreach (var l in ladders)
            {
                var foot = lv.ToGlobal(l.Bottom);
                if (!await Go("to " + l.Id, foot) && !await Go("near " + l.Id, foot + lv.GlobalBasis * new Vector3(0f, 0f, -1f))) return false;
                if (!await Ladder(l.Id, l)) return false;
            }
            var chain = lv.Ladders.First(l => l.Kind == "chain_climb"); P.TeleportTo(lv.ToGlobal(chain.Bottom) + Vector3.Up * 0.05f, Mathf.Pi); await Frames(6);   // the quick way up
            if (!await Ladder("the chains", chain)) return false;
            if (!await Go("the ramp's foot", W("moon_hall3", 0f, 0f, 2f)) || !await Go("the landing", W("moon_door_landing", 0f, 0f, 3f))) return false;
            lv.OpenDoor("c_door"); await Frames(4);
            if (!await Go("the window room", W("moon_last_room", 0f, 0f, 4f))) return false;
            var e = k.Endings;
            foreach (var (id, reach) in new[] { ("iron_ring", 1.5f), ("black_seam", 2f), ("seal_stone", 1.8f), ("tether_line", 1.8f) })
                if (!await Go(id, e.Spots[id].At + (W("moon_last_room", 0f, 0f, 30f) - e.Spots[id].At).Normalized() * reach * 0.8f)) return false;
            foreach (int i in Enumerable.Range(0, 7)) if (!await Go($"stair {i + 1}", e.Sockets[i], true)) return false;
            return true;
        }
        bool all = await Walk();
        Check(all && lv.Respawns == falls, "moon the prison can be walked: the gate, the cold wall opened with Dawnlight, both ladders of the scaffold, the ramp, the landing, and every one of the five places up to the stair's top step",
            $"all={all} falls={lv.Respawns - falls} legs={legs.Count} last=\"{at}\"", "moon");
        lv.QueueFree(); await Frames(3); P.TeleportTo(home, 0f); await Frames(3);
    }

    /// <summary>12/31: every power cast with the player's own button is heard where it lands (Dawnlight, Draw and Aqua never were), and the
    /// cold wall opens to Dawnlight from the hand.</summary>
    async Task MoonHeard()
    {
        var home = P.GlobalPosition; string note = ""; int heard = 0;
        var lv = Blockout.Build(_main, "moon_prison", new Vector3(5200f, 400f, 5200f), P, spawnFoes: false); await Frames(6);
        var wall = lv.World(lv.Data.RoomById("moon_hall1"), new Vector3(0f, 1.2f, 39.8f)); var k = (MoonKit)lv.Kit;
        P.TeleportTo(lv.World(lv.Data.RoomById("moon_hall1"), new Vector3(0f, 0f, 35f)), Mathf.Pi); await Frames(10);
        var bot = new Remiris.Debugging.FightBot(); var ear = new Node(); _main.AddChild(ear); Polarity? got = null; float off = 99f;
        P.Caster.HearCasts(ear, (pol, _, end, _, _) => { got = pol; off = Mathf.Min(off, end.DistanceTo(wall)); });
        foreach (var pol in new[] { Polarity.Thermal, Polarity.Kinetic, Polarity.Electrostatic, Polarity.Aqua, Polarity.Resonant, Polarity.Gravitational, Polarity.Luminous })
        {
            P.Energy.DebugRefill(); got = null; off = 99f; bool stream = pol == Polarity.Aqua;
            for (int i = 0; i < (stream ? 240 : 150) && got != pol; i++) { bot.ThrowAt(P, pol, wall, 1f / 60f, stream ? 3.5f : 0.25f, stream ? 4f : 1.2f); await Frames(1); }
            bot.RingDone(); await Frames(30);
            if (got == pol && off < 4f) heard++; else note += $"{pol} heard={got} off={off:0.0} ";
        }
        P.Energy.DebugRefill(); int f = 0, casts = 0; float most = 0f; string gaps = ""; int lastF = 0; P.Caster.HearCasts(ear, (pol, _, end, _, _) => { casts++; gaps += $"{(f - lastF) / 60f:0.00}@{end.DistanceTo(wall):0.0} "; lastF = f; });
        for (; f < 60 * 12 && !k.WallOpen; f++) { bot.ThrowAt(P, Polarity.Luminous, wall, 1f / 60f, 6f, 7f); await Frames(1); most = Mathf.Max(most, k.LightHeld); }
        bot.RingDone();
        Check(heard == 7 && k.WallOpen, "moon all seven powers are heard where the player's hand sends them, and Dawnlight held on the cold wall opens it", $"heard={heard} wall={k.WallOpen} after {f / 60f:0.0}s light={most:0.0} casts={casts} {gaps} {note}", "moon");
        ear.QueueFree(); lv.QueueFree(); await Frames(3); P.TeleportTo(home, 0f); await Frames(3);
    }

    void MoonClean() { StoryFlags.Clear(); QuestLog.Reset(); StoryFeeds.Reset(); EndingPlaces.Reset(); EndingPlaces.Load(new List<string>()); }

    /// <summary>The route's last two quests: the Flame's goodbye in the city, the halls with their foes, Cassius on the landing, the window.</summary>
    async Task MoonInTheStory()
    {
        MoonClean();
        var fg = Virtues.GrammarPct; Virtues.GrammarPct = () => 70;
        bool restarts = Campaign.AfterRestarts; Campaign.AfterRestarts = false;
        var c = Campaign.Begin(GetTree().CurrentScene, P, "quest:q_main_sc_5_04");
        bool cityTalk = false, foes = false, stood = false, back = false, landing = false, core = false; string order = "";
        for (int i = 0; i < 20000 && !c.Finished && c.Ending.Length == 0; i++)
        {
            if (c.Ui != null && c.Ui.CardOpen) c.Ui.Choice = 0; else if (i % 40 == 39) c.DebugComplete();
            if (StoryFlags.Has("scene." + Campaign.GateTalk) && c.Moon == null && c.MoonBuilds == 0) cityTalk = true;
            if (c.Moon != null && GodotObject.IsInstanceValid(c.Moon))
            {
                if (c.Moon.CurrentRoom is { Length: > 0 } r && !order.EndsWith(r)) order += ">" + r;
                if (!stood && c.Moon.CurrentRoom is "moon_gate" or "moon_hall1" && !P.CutsceneLock) { stood = true; P.TeleportTo(c.Moon.Entry("moon_hall2") + Vector3.Up * 0.05f, 0f); }   // the second hall is the scaffold
                if (c.Works is { Live: true } w && GodotObject.IsInstanceValid(w)) foes |= w.Foes.Count == 8 && c.Moon.FoesByRoom["moon_hall2"].Count == 0;
                back |= foes && c.Works == null && c.Moon.CurrentRoom == "moon_hall3";
                if (c.FinaleBossesLoaded.ContainsKey("cassius") && c.Fighting) landing |= c.Moon.CurrentRoom == "moon_door_landing";
            }
            core |= c.Location.Contains("core", System.StringComparison.OrdinalIgnoreCase);
            await Frames(1);
        }
        bool ended = c.Ending.Length > 0 && StoryFlags.Has("ending.chosen");
        Check(cityTalk && foes && back && landing && ended && !core && c.MoonBuilds == 1 && StoryFlags.Has(Campaign.FlagPriestDead + "cassius") && Encounters.Over(Campaign.ScaffoldFight) && order.EndsWith("moon_last_room"),
            "moon the story's last stretch happens in the prison: the Flame's goodbye in the city, the halls with the scaffold's eight foes and out onto the ramp, Cassius on the door landing, then the window room, all in one building",
            $"cityTalk={cityTalk} foes={foes} back={back} landing={landing} core={core} builds={c.MoonBuilds} ended={ended} ending={c.Ending} rooms={order}", "moon");
        c.Shutdown(); QuestCampaign.Stop(); await Frames(3);
        Check(c.Moon == null || !GodotObject.IsInstanceValid(c.Moon), "moon the prison is gone when the campaign is", "", "moon");
        // a jump into the story arrives with the level a whole game has by then, and never lowers one
        float[] souls = new[] { "festival", "quest:q_main_sc_1_12", "2.1", "3", "quest:q_main_sc_3_05", "4", "quest:q_main_sc_4_07", "quest:q_main_sc_5_04", "end" }.Select(LateStart.SoulFor).ToArray();
        float soulWas = Remiris.Skills.SoulProgress.Xp;
        Remiris.Skills.SoulProgress.Restore(0f); LateStart.Soul("festival"); bool newGame = Remiris.Skills.SoulProgress.Xp == 0f;
        LateStart.Soul("quest:q_main_sc_5_04"); int late = Remiris.Skills.SoulProgress.Level;
        Remiris.Skills.SoulProgress.Restore(5000f); LateStart.Soul("4"); bool kept = Remiris.Skills.SoulProgress.Xp == 5000f; Remiris.Skills.SoulProgress.Restore(soulWas);
        Check(souls[0] == 0f && souls.Zip(souls.Skip(1)).All(z => z.Second > z.First) && newGame && late >= 8 && kept, "moon a jump to a later chapter arrives with the soul level of a whole game, a New Game with none", $"soul xp {string.Join(", ", souls.Select(x => x.ToString("0")))}, the moon at level {late}", "moon");
        Virtues.GrammarPct = fg; Campaign.AfterRestarts = restarts; MoonClean(); P.Inventory.LoadDebugKit(); AgeStage.Set(Age.Adult);
    }

    /// <summary>One ending by its own act at its own place, with the player's body and buttons (casts are handed to the pieces).</summary>
    async Task MoonEnding(string want)
    {
        MoonClean();
        var fg = Virtues.GrammarPct; Virtues.GrammarPct = () => want == "the_unmaking" ? 30 : 70;
        float wait = Campaign.UnmakingWait; Campaign.UnmakingWait = 3f; bool restarts = Campaign.AfterRestarts; Campaign.AfterRestarts = false; bool soul = Campaign.WritesSoul; Campaign.WritesSoul = false;
        WorldState.Set("seal_break.priests_alive", 0);
        if (want is "ascension" or "saiyas_ascension" or "the_final_king") StoryFlags.Set(EndingRule.FlagBestReady);
        if (want is "iron_seal" or "damnation" or "redemption") StoryFlags.Set(EndingRule.FlagEvilRun);
        if (want is "the_parting" or "saiyas_ascension" or "iron_seal") { StoryFlags.Set("companion.saiya.met"); StoryFlags.Set("companion.saiya.oath"); }
        if (want == "saiyas_ascension") StoryFlags.Set("saiya.mastered");
        if (want == "the_final_king") foreach (var id in new[] { "ascension", "saiyas_ascension", "the_watch", "the_parting", "redemption", "iron_seal", "damnation" }) StoryFlags.Set("ngplus.seen." + id);
        if (want == "ascension") { StoryFlags.Set("companion.saiya.met"); StoryFlags.Set("companion.rhen.recruited"); StoryFlags.Set("companion.kaelin.oath"); StoryFlags.Set("companion.kaelin.dead"); StoryFlags.Set("romance.saiya"); }
        var c = Campaign.Begin(GetTree().CurrentScene, P, "end");
        async Task Cards(int n) { for (int i = 0; i < n; i++) { if (c.Ui != null && c.Ui.CardOpen) c.Ui.Choice = 0; await Frames(1); } }
        async Task<bool> Until(System.Func<bool> done, int n) { for (int i = 0; i < n && !done(); i++) await Cards(1); return done(); }
        async Task Tap(string a) { Input.ActionPress(a); await Frames(4); Input.ActionRelease(a); await Frames(4); }
        bool room = await Until(() => c.MoonSpots != null && (c.Objective.Contains("Five places") || c.Objective.Contains("Nothing in this room")), 4000);
        var e = c.MoonSpots; string acted = ""; bool restHeard = true;
        Vector3 Beside(string place, float d) => e.Spots[place].At + c.Moon.GlobalBasis * new Vector3(0f, 0.05f, -d);
        if (room)
            switch (want)
            {
                case "the_watch":
                case "damnation":
                {
                    string place = want == "the_watch" ? "seal_stone" : "tether_line";
                    if (want == "the_watch") { P.TeleportTo(Beside("tether_line", 1.2f), 0f); await Tap(InputActions.Use); restHeard = await Until(() => c.EndingRefusals == 1, 200) && e.Hint() == ""; }   // the wrong place says so, and asks for nothing more
                    Input.ActionPress(InputActions.Use);
                    P.TeleportTo(Beside(place, 1.3f), 0f); await Until(() => e.SealHeld + e.TetherHeld > 0.5f, 200);
                    Input.ActionRelease(InputActions.Use); await Cards(60); bool kept = e.SealHeld + e.TetherHeld > 0f; Input.ActionPress(InputActions.Use);   // a hand off for a second is not letting go
                    restHeard &= kept;
                    if (kept)
                    {   // 12/31: thrown off twice in a row costs one step, and only one
                        await Until(() => e.SealHeld + e.TetherHeld > 4.5f, 600); float h0 = e.SealHeld + e.TetherHeld; e.Caught(); float h1 = e.SealHeld + e.TetherHeld; e.Caught(); float h2 = e.SealHeld + e.TetherHeld;
                        restHeard &= h1 < h0 - 1f && h2 >= h1 && h2 > 0f;
                    }
                    for (int i = 0; i < 60 * 60 && EndingPlaces.Chosen == ""; i++) { if (i % 30 == 0) P.TeleportTo(Beside(place, 1.3f), 0f); await Cards(1); }
                    Input.ActionRelease(InputActions.Use); acted = $"held caught={c.Celestial?.Games?.CaughtBy}"; break;
                }
                case "the_parting":
                    P.TeleportTo(c.WindowBody("saiya").Value + c.Moon.GlobalBasis * new Vector3(0f, 0.05f, -1f), 0f); await Frames(5);
                    await Tap(InputActions.Use); restHeard = await Until(() => StoryFlags.Has("scene.a5c_saiya_window") && !c.Talking, 1200); await Cards(20);
                    await Tap(InputActions.Use); await Cards(10); acted = "ring=" + e.CompanionInRing;
                    P.TeleportTo(Beside("seal_stone", 12f), 0f); await Until(() => EndingPlaces.Chosen != "", 200); break;
                case "ascension":
                case "saiyas_ascension":
                case "the_final_king":
                    bool waiting = e.StairLit == (want == "the_final_king"); restHeard = waiting;   // on the last run the stair is lit before anybody casts
                    var pols = new[] { Polarity.Thermal, Polarity.Kinetic, Polarity.Electrostatic, Polarity.Aqua, Polarity.Resonant, Polarity.Gravitational, Polarity.Luminous };
                    for (int i = 0; i < 200 && !e.StairLit; i++) { P.TeleportTo(e.Sockets[e.SocketsLit] + Vector3.Up * 0.1f, 0f); e.Hit(pols[e.SocketsLit], e.Sockets[e.SocketsLit]); await Cards(3); }
                    acted = "lit=" + e.SocketsLit;
                    if (want == "saiyas_ascension")
                    {
                        await Cards(5); P.TeleportTo(c.WindowBody("saiya").Value + c.Moon.GlobalBasis * new Vector3(0f, 0.05f, -1f), 0f); await Frames(5);
                        await Tap(InputActions.Use); await Until(() => StoryFlags.Has("scene.a5c_saiya_window") && !c.Talking, 1200); await Cards(20); await Tap(InputActions.Use);
                    }
                    else { P.TeleportTo(e.Sockets[^1] + Vector3.Up * 0.1f, 0f); await Cards(10); e.Hit(Polarity.Thermal, e.Sockets[^1]); e.Hit(Polarity.Aqua, e.Sockets[^1]); }
                    await Until(() => EndingPlaces.Chosen != "", 120); break;
                case "iron_seal":
                    P.TeleportTo(Beside("iron_ring", 1f), 0f); await Frames(5); await Tap(InputActions.Use); await Until(() => EndingPlaces.Chosen != "", 200); break;
                case "redemption":
                    var s = e.Spots["black_seam"]; P.TeleportTo(s.At.Lerp(s.To, -0.1f) + Vector3.Up * 0.05f, 0f); await Frames(5);
                    P.TeleportTo(s.At.Lerp(s.To, 0.1f) + Vector3.Up * 0.05f, 0f); await Frames(5); bool pushed = e.PushedOut == 1;   // armed: pushed back out
                    foreach (var h in new[] { Remiris.Inventory.EquipSlot.LeftHand, Remiris.Inventory.EquipSlot.RightHand }) P.Inventory.Unequip(h);
                    foreach (var t in new[] { 0.1f, 0.3f, 0.55f, 0.8f }) { P.TeleportTo(s.At.Lerp(s.To, t) + Vector3.Up * 0.05f, 0f); await Frames(5); }
                    restHeard = pushed; acted = $"pushed={e.PushedOut} steps={e.SeamSteps}"; await Until(() => EndingPlaces.Chosen != "", 100); break;
                case "the_unmaking": restHeard = await Until(() => c.Objective == StoryDraft.Get("5.moon_none").Body, 60); await Until(() => EndingPlaces.Chosen != "", 1200); break;   // the room says that nothing will answer
                default: await Until(() => EndingPlaces.Chosen != "", 1200); break;
            }
        bool chose = EndingRun.Cycle == want; bool tier2 = false, tier3 = false, owed = false;
        for (int i = 0; i < 6000 && c.Ending.Length == 0; i++)
        {
            if (!tier2 && c.Celestial?.Now == CelestialFight.Phase.Tier2) { await Frames(2); owed = StoryFlags.Has(Campaign.FlagCelestialOwed) && P.GlobalPosition.DistanceTo(c.Celestial.Body.GlobalPosition) < 14f; }   // a save made now comes back to the fight, and the player stands in it
            tier2 |= c.Celestial?.Now == CelestialFight.Phase.Tier2; tier3 |= c.Celestial?.Now == CelestialFight.Phase.Tier3;
            if (i % 90 == 89) c.DebugComplete();
            await Cards(1);
        }
        bool fought = want is not ("ascension" or "saiyas_ascension" or "the_final_king" or "damnation") || tier2 && owed && !StoryFlags.Has(Campaign.FlagCelestialOwed);
        bool open = Campaign.OpensAfter(want), after = await Until(() => c.Finished || c.Chapter.StartsWith("quest:q_after"), 6000);
        bool on = open ? c.Chapter.StartsWith("quest:q_after") : c.Finished;
        bool out_ = c.Moon == null;
        // 12/31: what the ones at the window saw. Saiya lent Ramiris her shape, Rhen didn't, and the dead say nothing.
        bool Said(string who) => StoryFlags.Has("scene.a5c_" + who);
        bool blinked = want switch
        {
            "ascension" => Said("saiya_after_self") && Said("rhen_after") && !Said("saiya_after") && !Said("kaelin_after") && !Said("saiya_ascend_after"),
            "saiyas_ascension" => Said("saiya_ascend_after") && !Said("saiya_after"),
            _ => !Said("saiya_after") && !Said("saiya_ascend_after"),
        };
        Check(room && restHeard && chose && fought && after && on && out_ && blinked, $"moon the ending {want}: done by its own act at its own place, " + (open ? "then the After begins back in the city" : "and the run ends there"),
            $"blinked={blinked} room={room} rest={restHeard} acted=\"{acted}\" chosen={EndingPlaces.Chosen} cycle={EndingRun.Cycle} tier2={tier2} owed={owed} tier3={tier3} ending={c.Ending} chapter={c.Chapter} finished={c.Finished} out={out_} objective=\"{c.Objective}\"", "moon");
        c.Shutdown(); QuestCampaign.Stop(); await Frames(3); ReleaseAll();
        Virtues.GrammarPct = fg; Campaign.UnmakingWait = wait; Campaign.AfterRestarts = restarts; Campaign.WritesSoul = soul; MoonClean(); P.Inventory.LoadDebugKit(); AgeStage.Set(Age.Adult);
    }
}
