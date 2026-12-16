using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Story;
using Remiris.Systems;
using Remiris.UI;
using Remiris.World;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>12/13 saves lane (Oriid's 12/13 notes and cards): save almost anywhere and come back as it was, never into a
    /// fight, zone autosaves on three rotating slots, quick save, the boss door and Retreat, Remember and Clean load with the
    /// knowledge ledger and the 25% vessel cap, and the six hidden meters folded into three.</summary>
    async Task Saves1213Tests()
    {
        var flags0 = StoryFlags.All.ToList();
        string act0 = QuestLog.Act, route0 = Campaign.QuestRoute;
        float xp0 = Remiris.Skills.SoulProgress.Xp;
        bool auto0 = GameOptions.AutoSave; GameOptions.AutoSave = true;
        SaveSystem.DeleteAll();

        // ---- the campaign save carries the character sheet, the ledger mark and the spot; a save mid-fight writes the moment before it
        var age0 = AgeStage.Current; bool child0 = P.ChildMode;
        StoryFlags.Clear(); QuestLog.Reset();
        var p0 = P.GlobalPosition;   // the test yard has no plaza signs, so the campaign's centre is where the player stands at Begin
        var c = Campaign.Begin(GetTree().CurrentScene, P, "festival");
        await Frames(10);
        bool wasLock = P.CutsceneLock; P.CutsceneLock = false;
        Remiris.Skills.SoulProgress.Restore(Vessel.XpFor(4) + 20f);
        string why = SaveSystem.SaveHere("slot3");
        var manual = SaveSystem.Read("slot3");
        bool sheet = why == "" && manual != null && manual.Character.Length > 0 && manual.Exact && manual.Kind == "manual"
                     && manual.Checkpoint.StartsWith("quest:") && manual.Character.Contains("\"Xp\"");
        var before = P.GlobalPosition;
        c.DebugFighting(true);
        P.GlobalPosition = before + new Vector3(6f, 0f, 0f);
        string whyFight = SaveSystem.SaveHere("slot2");
        var mid = SaveSystem.Read("slot2");
        bool safe = whyFight == "" && SaveSystem.LastNote == SaveRules.SafeMoment && mid?.Kind == "safe"
                    && new Vector3(mid.X, mid.Y, mid.Z).DistanceTo(before) < 0.5f && mid.Slot == "slot2";
        int autos0 = SaveSystem.AutoSaves;
        typeof(Campaign).GetMethod("Autosave", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(c, null);
        bool noAutoInFight = SaveSystem.AutoSaves == autos0;
        c.DebugFighting(false);
        P.GlobalPosition = before;
        string q = SaveSystem.QuickSave();
        bool quick = q == "" && SaveSystem.Read(SaveSystem.Quick)?.Kind == "quick";
        P.CutsceneLock = wasLock;
        Check(sheet && safe && noAutoInFight && quick,
            "saves 12/13 the campaign save carries Soul XP, skills and the pack (and the spot), a save mid-fight writes the moment before it, no autosave lands in a fight, and quick save writes its own slot",
            $"sheet={sheet} ({why}; kind={manual?.Kind} at={manual?.Checkpoint}) safe={safe} ({whyFight}; note={SaveSystem.LastNote} kind={mid?.Kind}) noAuto={noAutoInFight} quick={quick} ({q})", "saves13");

        // ---- exact reload: the spot comes back once the quest's place is built
        var spot = before + new Vector3(3f, 0f, 2f);
        string chapter = c.Chapter;
        c.Shutdown(); await Frames(3);
        Campaign.PendingPlace = (spot, 0.5f, chapter);
        P.GlobalPosition = p0;
        c = Campaign.Begin(GetTree().CurrentScene, P, chapter);
        await Frames(12);
        bool placed = c.PlacesRestored == 1 && P.GlobalPosition.DistanceTo(spot + Vector3.Up * 0.05f) < 1.5f && Campaign.PendingPlace == null;
        // zones: the player's level and room count as a zone, its first visit a respawn point
        for (int i = 0; i < 150 && WorldState.GetInt(Campaign.ZoneKey + c.Zone) == 0; i++) { P.CutsceneLock = false; await Frames(1); }
        bool zone = c.Zone.StartsWith("festival") && WorldState.GetInt(Campaign.ZoneKey + c.Zone) == 1;
        Check(placed && zone,
            "saves 12/13 a save made in free play comes back on its spot, and walking into a new zone makes it a respawn point with an autosave",
            $"placed={placed} ({c.PlacesRestored}, {P.GlobalPosition} vs {spot}) zone={zone} ({c.Zone}, saves {c.ZoneSaves})", "saves13");

        // ---- the boss door save and Retreat: two defeats offer it, XP waits in the statue, winning gives it back
        P.CutsceneLock = false;
        Remiris.Skills.SoulProgress.Restore(Vessel.XpFor(5) + 50f);
        float xpBefore = Remiris.Skills.SoulProgress.Xp;
        int doors0 = c.DoorSaves;
        Campaign.DebugRetreatPick = 1; Campaign.DebugWalkBack = true;
        var fight = c.DebugBossFight("test_boss");
        await Frames(8);
        bool door = c.DoorSaves == doors0 + 1 && SaveSystem.Read(SaveSystem.Checkpoint)?.Kind == "door";
        for (int d = 0; d < 2; d++)
        {
            await Frames(4);
            P.Health.Damage(1e6f);
            for (int i = 0; i < 400 && P.Health.IsDead; i++) await Frames(1);
            await Frames(10);
        }
        for (int i = 0; i < 120 && c.Retreats == 0; i++) await Frames(1);
        float statue = WorldState.GetInt(Campaign.StatueKey + "test_boss");
        bool retreated = c.Retreats == 1 && statue == 5 && Mathf.IsEqualApprox(Remiris.Skills.SoulProgress.Xp, xpBefore - 5f);
        await Frames(10);
        for (int i = 0; i < 300 && !fight.IsCompleted; i++)
        {   // win: the boss goes down (the Festival course would take a skip for itself)
            foreach (var e in c.Enemies.Where(IsInstanceValid)) if (!e.Health.IsDead) e.Health.Damage(1e6f);
            await Frames(1);
        }
        bool back = fight.IsCompleted && WorldState.GetInt(Campaign.StatueKey + "test_boss") == 0 && Mathf.IsEqualApprox(Remiris.Skills.SoulProgress.Xp, xpBefore);
        Campaign.DebugRetreatPick = -1; Campaign.DebugWalkBack = false;
        Check(door && retreated && back,
            "saves 12/13 a boss writes a safe save at the door; after two defeats Retreat takes the player back with 10% of the XP toward the next level left in the statue, and the win gives it back",
            $"door={door} retreated={retreated} (retreats={c.Retreats} statue={statue} xp {xpBefore} -> {Remiris.Skills.SoulProgress.Xp}) back={back} done={fight.IsCompleted}", "saves13");
        Remiris.Systems.QuestCampaign.Stop(); c.Shutdown(); await Frames(3);   // the campaign's quest driver would keep moving QuestLog.Act for later tests
        AgeStage.Set(age0); P.SetChildMode(child0);

        // ---- rotating autosaves
        SaveSystem.DeleteAll();
        StoryFlags.Clear();
        for (int i = 1; i <= 4; i++) SaveSystem.WriteAuto(new SaveData { Phase = "campaign", Checkpoint = "quest:q" + i, Location = "zone " + i, SavedUnix = i });
        bool rotate = SaveSystem.Read(SaveSystem.Checkpoint)?.Location == "zone 4" && SaveSystem.Read(SaveSystem.Auto2)?.Location == "zone 3"
                      && SaveSystem.Read(SaveSystem.Auto3)?.Location == "zone 2" && SaveSystem.Read(SaveSystem.Auto2)?.Slot == SaveSystem.Auto2;
        SaveSystem.Delete(SaveSystem.Auto2);
        bool autoKept = SaveSystem.Exists(SaveSystem.Auto2);
        Check(rotate && autoKept, "saves 12/13 three rotating autosaves (newest, earlier, earliest), and autosaves can't be deleted",
            $"rotate={rotate} kept={autoKept}", "saves13");

        // ---- the knowledge ledger: Clean load trims the broken branch, Remember recalls it
        Knowledge.Hook();
        StoryFlags.Set("know.test.first");
        long mark = Knowledge.Mark;
        StoryFlags.Set("know.test.second");
        bool learned = Knowledge.Knows("know.test.first") && Knowledge.Knows("know.test.second") && Knowledge.Mark == mark + 1;
        var keep = StoryFlags.All.ToList();
        StoryFlags.Load(keep.Where(f => f != "know.test.second"));
        int recalled = Knowledge.Recall();
        bool recall = recalled == 1 && StoryFlags.Has("know.test.second");
        int gone = Knowledge.TrimTo(mark);
        bool trimmed = gone == 1 && !Knowledge.Knows("know.test.second") && Knowledge.Knows("know.test.first") && Knowledge.BrokenBranches == 1;
        Check(learned && recall && trimmed,
            "saves 12/13 the knowledge ledger: facts (know.*) are numbered as learned, Remember puts them back, Clean load trims the ones learned after the save (a broken branch)",
            $"learned={learned} recall={recall} ({recalled}) trimmed={trimmed} ({gone}, branches {Knowledge.BrokenBranches})", "saves13");

        // ---- the vessel limit and the Echo; the Remember choice waits for the end of Chapter 1
        int cap10 = Vessel.Cap(10, "1"), cap1 = Vessel.Cap(1, "prologue"), capLow = Vessel.Cap(2, "3");
        bool caps = cap10 == 13 && cap1 == 3 && capLow == 33;
        // a Remember load from far ahead: the body at level 4 holds up to 6; the rest is Echo
        var save = new SaveData { Slot = "slot1", Phase = "campaign", Checkpoint = "quest:q_test", KnowMark = Knowledge.Mark };
        save.Flags = StoryFlags.All.Where(f => f != "know.test.first").ToList();
        save.Flags.Add(WorldState.ValuePrefix + "act=0");
        Knowledge.Learn(StoryChapters.FlagRemember);
        bool open = Knowledge.RememberOpenFor(save) && Knowledge.RememberUnlocked;
        Remiris.Skills.SoulProgress.Restore(Vessel.XpFor(20));
        StoryFlags.Set("labyrinth.pyre.known");   // a story-lane fact (data/story/knowledge.json) learned in the life being left
        Rewind.Pending = Rewind.Mode.Remember;
        Rewind.Prepare();
        StoryFlags.Load(save.Flags);
        Remiris.Skills.SoulProgress.Restore(Vessel.XpFor(4));   // the save's own sheet
        Rewind.Finish(save);
        int lvl = Remiris.Skills.SoulProgress.Level;
        float echo = Vessel.Echo;
        bool remember = lvl == Vessel.Cap(4, "prologue") && echo > 0f && StoryFlags.Has("know.test.first") && Rewind.LastRemember.Levels == lvl - 4
                        && StoryFlags.Has(KnowledgeLedger.Prefix + "pyre_cellars") && !StoryFlags.Has("labyrinth.pyre.known");   // the knowing comes back, not the event
        float xpE = Remiris.Skills.SoulProgress.Xp;
        Remiris.Skills.SoulProgress.NoteUse(10f);
        bool doubled = Mathf.IsEqualApprox(Remiris.Skills.SoulProgress.Xp, xpE + 20f) && Mathf.IsEqualApprox(Vessel.Echo, echo - 10f);
        Vessel.SetEcho(0f);
        // a Clean load from the same place: nothing comes along and the facts after the save go
        Remiris.Skills.SoulProgress.Restore(Vessel.XpFor(20));
        Rewind.Pending = Rewind.Mode.Clean;
        Rewind.Prepare();
        StoryFlags.Load(save.Flags);
        Remiris.Skills.SoulProgress.Restore(Vessel.XpFor(4));
        Rewind.Finish(save);
        bool clean = Remiris.Skills.SoulProgress.Level == 4 && !StoryFlags.Has("know.test.first") && Vessel.Echo == 0f;
        var fresh = new SaveData { Flags = new() { WorldState.ValuePrefix + Knowledge.IdKey + "=nobody_" + GD.Randi() } };
        bool lockedEarly = !Knowledge.RememberOpenFor(fresh);
        Check(caps && open && remember && doubled && clean && lockedEarly,
            "saves 12/13 Remember carries power up to 25% over normal for the save's point (the rest becomes Echo XP, paid double until used), Clean load keeps nothing, and Remember is offered only once Chapter 1 has ended",
            $"caps={caps} ({cap10},{cap1},{capLow}) open={open} remember={remember} (lvl {lvl}, echo {echo}, levels {Rewind.LastRemember.Levels}) doubled={doubled} clean={clean} lockedEarly={lockedEarly}", "saves13");

        // ---- the Load screen: autosaves and quick save listed, the Remember / Clean choice
        SaveSystem.DeleteAll();
        save.Flags.Add(StoryChapters.FlagRemember);
        var full = save.CopyTo("slot1");
        SaveSystem.WriteAuto(full.CopyTo(SaveSystem.Checkpoint));
        var qs = full.CopyTo(SaveSystem.Quick);
        typeof(SaveSystem).GetMethod("Write", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.Invoke(null, new object[] { qs, null });
        var slots = SaveSlotsScreen.Make(); AddChild(slots); await Frames(1);
        slots.Open(SaveSlotsScreen.Mode.Load); await Frames(1);
        bool rows = slots.VisibleRows == 5;   // newest autosave, quick save, three slots
        int qi = System.Array.IndexOf(SaveSystem.Slots, SaveSystem.Quick);
        SaveSystem.DryRunLoad = true;
        slots.Activate(qi);
        bool choice = slots.ChoiceOpen && slots.RememberButton.HasFocus();
        slots.RememberButton.EmitSignal(BaseButton.SignalName.Pressed);
        bool chose = SaveSystem.Pending?.Slot == SaveSystem.Quick && Rewind.Pending == Rewind.Mode.Remember;
        SaveSystem.Pending = null; Rewind.Pending = Rewind.Mode.Clean; SaveSystem.DryRunLoad = false;
        slots.QueueFree();
        Check(rows && choice && chose, "saves 12/13 the Load screen lists the autosaves and the quick save, and a save past the end of Chapter 1 asks Remember or Clean load",
            $"rows={rows} ({slots.VisibleRows}) choice={choice} chose={chose}", "saves13");

        // ---- three meters: City standing folds group standing, the compass and the law; it drifts and leans prices
        StoryFlags.Clear();
        int c0 = Meters.CityStanding();
        Standing.Add("guard", 2);
        int c1 = Meters.CityStanding();
        Meters.MoveCity(10);   // 22 with the guard's 12: the warm band (talk_ring.json crowd.bands, 12/16)
        string warm = Meters.CityWord();
        Meters.Drift();
        int drifted = Meters.CityBase();
        float lean = Meters.PriceLean();
        var lines = Meters.Lines().ToList();
        bool meters = c0 == 0 && c1 == 12 && warm == "Warm" && drifted == 10 - (int)Remiris.Shared.Constants.CityStandingDrift && lean < 1f
                      && lines.Count == 3 && lines[0].StartsWith("City standing") && lines[1].StartsWith("Bonds") && lines[2].StartsWith("Heart");
        Meters.MoveCity(-200);
        bool hostile = Meters.CityWord() == "Hostile" && Meters.PriceLean() > 1f;
        // 12/16 (audit job 13): one city number. The crowd reads it, greeting moves it, prices lean once, old saves fold in
        StoryFlags.Clear();
        WorldState.Set(Meters.OldCrowdKey + "lucendra", -40);   // a save from before 12/16
        int folded = Meters.CityBase("lucendra");
        bool oldGone = WorldState.Get(Meters.OldCrowdKey + "lucendra", null) == null;
        string band = TalkRing.CrowdBand();
        int shop = Purse.BuyPrice(100) ?? 0;
        TalkRing.Greet("Tam", "labourer");
        int greeted = Meters.CityBase("lucendra");
        hostile = hostile && folded == -40 && oldGone && band == "hostile" && Meters.CityWord() == "Hostile"
                  && shop > 100 && greeted == -40 + TalkRing.CrowdGreet;
        StoryFlags.Clear();
        Check(meters && hostile, "saves 12/13 the six hidden meters fold into three the player can feel (City standing, Bonds, Heart); City standing drifts to Neutral and leans prices",
            $"meters={meters} (c0={c0} c1={c1} warm={warm} drift={drifted} lean={lean} lines={string.Join(" | ", lines)}) hostile+one store={hostile} (folded={folded} gone={oldGone} band={band} shop={shop} greeted={greeted})", "saves13");

        // ---- pass time: waits and sleep move the city clock forward only; none in a fight; shops shut at night
        StoryFlags.Clear();
        bool wt0 = WorldTime.Enabled;
        PassTime.Who = null;
        int m0 = CityClock.Minutes;
        string w1 = PassTime.Hours(3);
        int m1 = CityClock.Minutes;
        string w2 = PassTime.UntilHour(6f);
        int m2 = CityClock.Minutes;
        string w3 = PassTime.Sleep();
        int m3 = CityClock.Minutes;
        bool forward = w1 == "" && w2 == "" && w3 == "" && m1 == m0 + 180 && m2 > m1 && m2 % 1440 == 360 && m3 > m2 && m3 % 1440 == 420
                       && m3 - m2 >= (int)Remiris.Shared.Constants.SleepMinMinutes && StoryFlags.Has("time.slept");
        var camp = Campaign.Instance;
        bool refused = true;
        if (camp != null && GodotObject.IsInstanceValid(camp))
        {
            camp.DebugFighting(true);
            int mf = CityClock.Minutes;
            refused = PassTime.Hours(2) != "" && CityClock.Minutes == mf;
            camp.DebugFighting(false);
        }
        WorldTime.Enabled = true;
        PassTime.UntilHour(22f);
        bool shut = PassTime.ShopShut(false) && !PassTime.ShopShut(true);
        PassTime.UntilHour(12f);
        bool dayOpen = !PassTime.ShopShut(false);
        WorldTime.Enabled = wt0;
        Check(forward && refused && shut && dayOpen, "saves 12/13 waiting and sleeping move the city clock forward (never back), not in a fight, and ordinary shops shut at night",
            $"forward={forward} ({m0}->{m1}->{m2}->{m3}) refused={refused} shut={shut} open={dayOpen}", "saves13");

        SaveSystem.DeleteAll();
        Remiris.Systems.QuestCampaign.Stop(); Campaign.QuestRoute = route0;
        StoryFlags.Load(flags0); QuestLog.Act = act0; Remiris.Skills.SoulProgress.Restore(xp0); GameOptions.AutoSave = auto0; Vessel.SetEcho(0f);
        await Frames(2);
    }
}
