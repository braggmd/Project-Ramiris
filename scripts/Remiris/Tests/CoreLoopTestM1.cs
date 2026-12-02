using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>v9 M1, canon alignment: age stages, the Q01 to Q51 journal, the hint ladder, seven Cult leaders. Tag: m1.</summary>
public partial class CoreLoopTest
{
    async Task M1Tests()
    {
        var keep = StoryFlags.All.ToList();
        StoryFlags.Clear();

        // ---- age stages, and the romance gate fails closed
        bool unset = AgeStage.Current == Age.Child && !AgeStage.RomanceAllowed();
        AgeStage.Set(Age.Teen);
        bool teen = AgeStage.Current == Age.Teen && !AgeStage.RomanceAllowed() && AgeStage.Label == "teen";
        AgeStage.Set(Age.Adult);
        bool adult = AgeStage.Current == Age.Adult && AgeStage.RomanceAllowed() && StoryFlags.All.Count(f => f.StartsWith(AgeStage.Prefix)) == 1;
        StoryFlags.Set(AgeStage.Prefix + "teen");   // a muddled save with two stages must not open the gate
        bool muddled = !AgeStage.RomanceAllowed();
        StoryFlags.ClearPrefix(AgeStage.Prefix);
        Check(unset && teen && adult && muddled && !AgeStage.RomanceAllowed(),
            "m1 the age stage is child, teen or adult, and romance is allowed only for a clean adult stage (unset, teen or muddled saves all say no)",
            $"unset={unset} teen={teen} adult={adult} muddled={muddled}", "m1");

        // ---- the quest list is the vault's Q01 to Q51, and the journal shows only what has been reached
        bool list = Quests.All.Count == 51 && Quests.All.Select(q => q.Id).Distinct().Count() == 51 && Quests.All[0].Title == "The Morning After"
                    && Quests.All.Single(q => q.Hidden).Id == "Q51" && Quests.All.Single(q => q.Id == "Q28").Title == "Six Faces";
        StoryFlags.Set("household.brin");
        var early = Quests.Visible("lockdown").Select(x => x.Q.Id).ToList();
        bool start = early.SequenceEqual(new[] { "Q01", "Q02" }) && Quests.StateOf("Q01", "lockdown") == Quests.State.Active;
        StoryFlags.Set(LockdownDay1.FlagNomad);
        bool whistle = Quests.Visible("lockdown").Any(x => x.Q.Id == "Q51");
        StoryFlags.Clear(LockdownDay1.FlagNomad);
        foreach (var ch in new[] { "lockdown", "1.1", "1.2", "1.3", "2.1", "2.2" }) StoryFlags.Set(Campaign.FlagChapter + ch);
        var mid = Quests.Visible("3").ToList();
        bool later = mid.Any(x => x.Q.Id == "Q01" && x.S == Quests.State.Done) && mid.Any(x => x.Q.Id == "Q28" && x.S == Quests.State.Active)
                     && mid.All(x => x.Q.Id != "Q03") && mid.All(x => x.Q.Id != "Q51") && mid.All(x => x.Q.Id != "Q42");
        string journal = StoryJournal.Build("3");
        bool shown = journal.Contains("Q01 The Morning After") && journal.Contains("Q28 Six Faces") && !journal.Contains("The Fourth Parent") && !journal.Contains("Q45");
        Check(list && start && whistle && later && shown,
            "m1 the journal lists quests by their Q01 to Q51 titles, only once reached, by household, with the hidden Q51 shown only after the whistle",
            $"list={list} start={string.Join(",", early)} whistle={whistle} later={later} journal={shown} wired={Quests.WiredCount}/51", "m1");

        // ---- seven leaders: Cassius plus six priests; old save flags carry over; the ending counts the six
        StoryFlags.Clear();
        StoryFlags.Set(Campaign.FlagPriestDead + "veyl"); StoryFlags.Set(Campaign.FlagPriestSpared + "maud"); StoryFlags.Set(Campaign.FlagPriestDead + "cassius");
        Campaign.MigratePriestFlags();
        bool moved = StoryFlags.Has(Campaign.FlagPriestDead + "kessel") && StoryFlags.Has(Campaign.FlagPriestSpared + "ondrak")
                     && !StoryFlags.Has(Campaign.FlagPriestDead + "veyl") && Campaign.PriestsDown() == 1;
        bool seven = StoryDraft.Priests.Length == 7 && StoryDraft.Priests.Count(p => p.Id != "cassius") == 6
                     && StoryDraft.Priests.All(p => StoryDraft.PriestPowers.ContainsKey(p.Id) && StoryDraft.HasBark(p.Id))
                     && StoryDraft.Priests.All(p => p.Id != "merrick") && !StoryDraft.Bark("merrick").Item1.Contains('"');
        string[] yield = { "mercy", "surrender", "spare me", "please", "don't" };
        bool idealists = StoryDraft.CultistBarks.Length >= 5 && StoryDraft.CultistBarks.All(b => !yield.Any(w => b.ToLowerInvariant().Contains(w)));
        Check(moved && seven && idealists,
            "m1 the Cult has seven leaders (Cassius and six priests, each with a power and lines), Wade is silent and not a priest, old saves keep priest progress, and no cultist line is a plea",
            $"migrated={moved} seven={seven} idealists={idealists} barks={StoryDraft.CultistBarks.Length}", "m1");

        // ---- the hint ladder climbs: world tell, then a voice, then a journal sketch
        StoryFlags.Clear();
        var h = new StuckHints();
        _main.AddChild(h);
        await Frames(1);
        h.SetProcess(false);
        for (int i = 0; i < (int)Constants.StuckHintFails; i++) h.NoteFail();
        h.Step(0.1f);
        bool t1 = h.Tier == 1 && h.BeaconShown && h.VoiceLine == "";
        h.Step(Constants.StuckHintVoiceAfter);
        bool t2 = h.Tier == 2 && h.VoiceLine.Contains("the way out") && StuckHints.Sketch == "";
        h.Step(Constants.StuckHintSketchAfter);
        bool t3 = h.Tier == 3 && StuckHints.Sketch != "" && StoryFlags.Has(StuckHints.FlagPrefix + "goal.3") && StoryJournal.Build("lockdown").Contains("scrawl");
        h.Reset();
        bool cleared = h.Tier == 0 && StuckHints.Sketch == "" && !h.Stuck;
        h.QueueFree();
        Check(t1 && t2 && t3 && cleared,
            "m1 the hint ladder climbs from the world tell to a voice naming the goal to a journal sketch, records each step, and a checkpoint clears it",
            $"tell={t1} voice={t2} sketch={t3} cleared={cleared}", "m1");

        // ---- world state: values, one change event, and records read out of the flags the game already sets
        StoryFlags.Clear();
        WorldState.Hook();
        var heard = new List<string>();
        System.Action<string, string> listen = (k, v) => heard.Add(k + "=" + v);
        WorldState.Changed += listen;
        WorldState.Set("days", 2); WorldState.Add("days"); WorldState.Set("days", 3);   // the repeat is silent
        StoryFlags.Set(PublicSpareBeat.Ledger);
        StoryFlags.Set(Campaign.FlagPriestSpared + "varn");
        StoryFlags.Set(Campaign.FlagPriestSpared + "krenn");
        StoryFlags.Set(Campaign.FlagPriestDead + "krenn");
        Records.Promise("pell_home", "walk Pell home"); Records.Keep("pell_home"); Records.Break("pell_home");
        Records.Promise("tovik_lamp", "bring Tovik a lamp"); Records.Break("tovik_lamp");
        WorldState.Changed -= listen;
        var rec = Records.All.ToList();
        bool values = WorldState.GetInt("days") == 3 && heard.Count(x => x.StartsWith("days=")) == 2 && heard.Contains(PublicSpareBeat.Ledger + "=1");
        bool records = Records.Count(Records.Kind.Spared) == 1 && Records.Count(Records.Kind.LetGo) == 1 && Records.Count(Records.Kind.Killed) == 1
            && Records.Count(Records.Kind.Kept) == 1 && Records.Count(Records.Kind.Broke) == 1
            && rec.Any(e => e.Kind == Records.Kind.LetGo && e.Who.Contains("Varn"));
        var save = StoryFlags.All.ToList(); StoryFlags.Clear(); StoryFlags.Load(save);
        bool survives = WorldState.GetInt("days") == 3 && Records.All.Count() == rec.Count;
        string page = StoryJournal.Build("act3");
        bool listed = page.Contains("What you did") && page.Contains("Spared the Cult runner") && page.Contains("Kept a promise: walk Pell home");
        Check(values && records && survives && listed,
            "m1 the world state keeps named values and one change event, records every spare, kill, escape and promise from the flags the game already sets, survives a save, and the journal lists it",
            $"values={values} records={records} ({string.Join("; ", rec.Select(Records.Line))}) save={survives} journal={listed}", "m1");

        // ---- Cult fights take turns: four cultists ring the player, no more than two come in at once
        ReleaseAll();
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 8);
        P.Health.Heal(999f); P.DebugIFrames(60f);
        EnemyAI.ResetTurns();
        var ringFoes = new List<EnemyAI>();
        for (int i = 0; i < 4; i++)
        {
            var e = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(Mathf.Cos(i * 1.57f), 0.02f, Mathf.Sin(i * 1.57f)) * 4f, 0f);
            e.TakesTurns = true; ringFoes.Add(e);
        }
        await Frames(4);
        foreach (var e in ringFoes) e.DebugGoTo(P.GlobalPosition);
        int peak = 0, frames = 0;
        for (; frames < 1200 && ringFoes.Sum(e => e.Windups) < 4; frames++)
        {
            await Frame();
            peak = Mathf.Max(peak, ringFoes.Count(e => e.Attacking));
        }
        int waits = ringFoes.Sum(e => e.TurnWaits), swings = ringFoes.Sum(e => e.Windups), took = ringFoes.Count(e => e.Windups > 0);
        foreach (var e in ringFoes) e.QueueFree();
        P.DebugIFrames(0f);
        await Frames(2);
        Check(peak >= 1 && peak <= Constants.CultFightAttackers && waits > 0 && swings >= 4 && took >= 2,
            "m1 Cult fights take turns: with four cultists around the player no more than two come in at once, the others keep circling, and more than one of them gets a turn",
            $"peak={peak} cap={Constants.CultFightAttackers} waits={waits} swings={swings} foes that swung={took} frames={frames}", "m1");

        // ---- dialogue runner and standing
        StoryFlags.Clear();
        var dErr = new List<string>();
        foreach (var id in Dialogue.Ids()) Dialogue.Load(id, dErr);
        var talk = Dialogue.Parse("t", """
            { "id": "t", "start": "a", "nodes": [
              { "id": "a", "who": "{speaker}", "line": "Will you carry it?", "options": [
                { "text": "I will.", "goto": "b", "promise": { "id": "carry", "text": "carry the lamp" }, "standing": { "{household}": 2, "guard": 1 }, "set": ["t.said_yes"] },
                { "text": "Later, when we are grown.", "goto": "b", "adult": true },
                { "text": "Only for the Guard.", "goto": "b", "need": ["t.guard_friend"] } ] },
              { "id": "b", "who": "{speaker}", "line": "Then go.", "next": "c" },
              { "id": "c", "who": "{speaker}", "line": "Quickly." } ] }
            """, dErr);
        var sess = new Dialogue.Session(talk, new Dictionary<string, string> { ["speaker"] = "Brin", ["household"] = "shelter" });
        bool gated = sess.Who == "Brin" && sess.Options.Count == 1;   // child: no adult line; flag not set: no Guard line
        AgeStage.Set(Age.Adult); StoryFlags.Set("t.guard_friend");
        bool opened = sess.Options.Count == 3;
        sess.Choose(0);
        bool effects = StoryFlags.Has("t.said_yes") && Standing.Of("shelter") == 2 && Standing.Of("guard") == 1 && Records.Count(Records.Kind.Promised) == 1;
        sess.Choose(0); sess.Choose(0);
        bool walked = sess.Done && string.Join(">", sess.Path) == "a>b>c";
        var bad = new List<string>();
        Dialogue.Parse("x", """{ "id": "x", "start": "nope", "nodes": [ { "id": "a", "line": "Hi.", "options": [ { "text": "Go", "goto": "zz", "standing": { "pirates": 1 } } ] } ] }""", bad);
        bool caught = bad.Count == 3;
        Standing.Add("guard", 99);
        bool capped = Standing.Of("guard") == Constants.StandingCap && Standing.Word(Standing.Of("guard")) == "trusted" && Standing.Compass() == 0
            && StoryJournal.Build("1.1").Contains("The Ring Guard: trusted");
        Check(dErr.Count == 0 && gated && opened && effects && walked && caught && capped,
            "m1 dialogue files load clean, options hide behind flags and the adult stage, a choice sets flags, moves standing and records a promise, bad files are reported in plain words, and standing is capped and shown in the journal",
            $"errors={dErr.Count} ({string.Join(" | ", dErr.Take(2))}) gated={gated} opened={opened} effects={effects} walked={walked} caught={caught} ({bad.Count}) capped={capped}", "m1");

        // ---- no blood: a clean body lets out pale light, the Cult's runs black, and the dead turn to white stone
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 4);
        var clean = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(3f, 0.02f, 3f), 0f);
        var cult = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(-3f, 0.02f, 3f), 0f);
        clean.CorruptedOverride = false;
        await Frames(3);
        clean.Freeze_(true); cult.Freeze_(true);
        clean.Health.Damage(20f, P); await Frames(1);
        bool glow = EnemyAI.LastWoundKind == "glow" && clean.WoundsShown == 1 && _main.GetNodeOrNull("WoundGlow") != null;
        cult.Health.Damage(20f, P); await Frames(1);
        bool black = EnemyAI.LastWoundKind == "black" && cult.Corrupted && _main.FindChildren("WoundBlack*", "Node3D", false, false).Count > 0;
        int stoneBefore = GetTree().GetNodesInGroup("calcified").Count;
        var fellAt = cult.GlobalPosition;
        cult.Freeze_(false);
        cult.Health.Damage(9999f, P);
        for (int i = 0; i < 90 && !cult.Calcified; i++) await Frame();
        bool flash = cult.GetNodeOrNull("SoulFlash") != null;
        var stones = GetTree().GetNodesInGroup("calcified").OfType<Node3D>().ToList();
        var statue = stones.LastOrDefault();
        bool stone = cult.Calcified && stones.Count == stoneBefore + 1 && statue != null && statue.GetChildCount() > 0
            && statue.GetChildren().OfType<MeshInstance3D>().All(m => m.MaterialOverride is StandardMaterial3D sm && sm.AlbedoColor.R > 0.85f && sm.AlbedoColor.B > 0.8f);
        for (int i = 0; i < 200 && IsInstanceValid(cult); i++) await Frame();
        bool stays = !IsInstanceValid(cult) && statue != null && IsInstanceValid(statue)
            && statue.GetChildren().OfType<MeshInstance3D>().Any(m => m.GlobalPosition.DistanceTo(fellAt) < 3f);
        clean.QueueFree();
        foreach (var st in stones) if (IsInstanceValid(st)) st.QueueFree();
        await Frames(2);
        Check(glow && black && flash && stone && stays,
            "m1 no blood: a clean body lets out pale light when hit, a Cult body runs black, and a death gives a flash of light and leaves a white stone body where it fell after the foe is gone",
            $"glow={glow} black={black} flash={flash} stone={stone} stays={stays} kind={EnemyAI.LastWoundKind}", "m1");

        // ---- labyrinths: seven, one per power; gating is off unless asked for
        StoryFlags.Clear();
        bool labSeven = Labyrinths.All.Length == 7 && Labyrinths.All.Select(d => d.Power).Distinct().Count() == 7 && StoryDraft.Trials.Length == 7;
        bool open = !Labyrinths.Gating && Labyrinths.Holds(Polarity.Gravitational);
        Labyrinths.Gating = true;
        bool sealedNow = !Labyrinths.Allow(Polarity.Thermal, out string why) && why.Contains("Pyre") && Labyrinths.Refusals >= 1;
        bool known2 = Labyrinths.All.Count(Labyrinths.Known) == 2;
        Labyrinths.ClearTrial(0); Labyrinths.ClearTrial(1);
        bool held = Labyrinths.Holds(Polarity.Thermal) && Labyrinths.Holds(Polarity.Kinetic) && !Labyrinths.Holds(Polarity.Electrostatic);
        bool known5 = Labyrinths.All.Count(Labyrinths.Known) == 5 && !Labyrinths.Known(Labyrinths.Of(Polarity.Luminous)) && !Labyrinths.Known(Labyrinths.Of(Polarity.Gravitational));
        string lab = StoryJournal.Build("3");
        bool labJournal = lab.Contains("Labyrinths[/b]  (2/7)") && lab.Contains("nobody has told you of") && lab.Contains("sealed in the Volt labyrinth");
        StoryFlags.Clear();
        Campaign.CatchUpLabyrinths("1.1");
        bool fresh = Labyrinths.ClearedCount == 0;
        Campaign.CatchUpLabyrinths("3");
        bool caughtUp = Labyrinths.ClearedCount == 2 && Labyrinths.Holds(Polarity.Thermal) && Labyrinths.Holds(Polarity.Kinetic) && !Labyrinths.Holds(Polarity.Luminous)
            && Labyrinths.Of(Polarity.Luminous).How == Labyrinths.Found.FirstKingsTomb && Labyrinths.Of(Polarity.Gravitational).How == Labyrinths.Found.RabbitFolk;
        Labyrinths.Gating = false;
        Check(fresh && caughtUp,
            "m1 a campaign started fresh holds no powers, one joined at Act 3 holds the two story powers, Dawnlight waits in the First King's tomb and Draw with the Rabbit Folk",
            $"fresh={fresh} caught up={caughtUp} cleared={Labyrinths.ClearedCount}", "m1");
        Check(labSeven && open && sealedNow && known2 && held && known5 && labJournal,
            "m1 seven labyrinths, one per power: with gating on a power is sealed until its Trial is cleared, the two story ones are known from the start, three more after the second, the hidden two stay unknown, and the journal shows it",
            $"seven={labSeven} open by default={open} sealed={sealedNow} known2={known2} held={held} known5={known5} journal={labJournal}", "m1");

        // ---- the city clock, weather and people who keep hours
        StoryFlags.Clear();
        Remiris.World.CityClock.Reset(); Remiris.World.Weather.Reset();
        var parts = new List<Remiris.World.DayPart>();
        System.Action<Remiris.World.DayPart> onPart = parts.Add;
        Remiris.World.CityClock.PartChanged += onPart;
        bool starts = Remiris.World.CityClock.Day == 1 && Remiris.World.CityClock.Part == Remiris.World.DayPart.Day && Remiris.World.CityClock.Label == "Day 1, 09:00";
        Remiris.World.CityClock.Tick(30f / Constants.ClockMinutesPerSecond);
        bool ticks = Remiris.World.CityClock.Minutes == Constants.ClockStartMinute + 30;
        Remiris.World.CityClock.SkipTo(19f); Remiris.World.CityClock.SkipTo(22f); Remiris.World.CityClock.SkipTo(6f);
        bool cycles = parts.SequenceEqual(new[] { Remiris.World.DayPart.Dusk, Remiris.World.DayPart.Night, Remiris.World.DayPart.Dawn }) && Remiris.World.CityClock.Day == 2;
        var saveC = StoryFlags.All.ToList(); int minsC = Remiris.World.CityClock.Minutes; StoryFlags.Clear(); StoryFlags.Load(saveC);
        bool clockSaved = Remiris.World.CityClock.Minutes == minsC;
        var kinds = Enumerable.Range(1, 30).SelectMany(dy => Enumerable.Range(0, 6).Select(b => Remiris.World.Weather.At(dy, b * 4f))).ToList();
        bool mix = kinds.Distinct().Count() == 4 && kinds.Count(k => k == Remiris.World.WeatherKind.Clear) > kinds.Count / 3
            && Remiris.World.Weather.At(3, 9f) == Remiris.World.Weather.At(3, 10f);
        // rain soaks, a storm arms the sky strike, fog shortens sight; none of it happens while weather is off
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 4);
        var wetFoe = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(0f, 0.02f, 6f), 0f);
        await Frames(3);
        wetFoe.Freeze_(true);
        Remiris.World.Weather.Forced = Remiris.World.WeatherKind.Storm;
        Remiris.World.Weather.Tick(Constants.WeatherSoakEvery + 0.1f);
        bool offQuiet = !wetFoe.Host.Has(Remiris.World.StatusIds.Wet) && !Remiris.Field.WeatherHooks.Raining && Mathf.IsEqualApprox(Remiris.World.Weather.SightMult, 1f);
        Remiris.World.Weather.Active = true;
        Remiris.World.Weather.Tick(Constants.WeatherSoakEvery + 0.1f);
        bool storm = wetFoe.Host.Has(Remiris.World.StatusIds.Wet) && Remiris.Field.WeatherHooks.Raining && Remiris.Field.WeatherHooks.Thunderstorm;
        Remiris.World.Weather.Forced = Remiris.World.WeatherKind.Fog;
        Remiris.World.Weather.Tick(0.1f);
        bool fog = Mathf.IsEqualApprox(Remiris.World.Weather.SightMult, Constants.WeatherFogSight) && !Remiris.Field.WeatherHooks.Raining;
        // the sky follows, and the Ring folk keep hours
        Remiris.World.Weather.Forced = Remiris.World.WeatherKind.Rain;
        Remiris.World.CityClock.SkipTo(12f);
        var skyD = Remiris.World.SkyDriver.Attach(_main, P);
        var folk = RingFolk.Build(_main, P.GlobalPosition);
        await Frames(3);
        skyD.Apply(1f);
        float noon = skyD.SunEnergy; bool raining = skyD.RainFalling; int outNoon = folk.OutNow;
        Remiris.World.Weather.Forced = Remiris.World.WeatherKind.Clear;
        Remiris.World.CityClock.SkipTo(23f);
        await Frames(3);
        skyD.Apply(1f);
        bool sky = raining && !skyD.RainFalling && skyD.SunEnergy < noon;
        bool hours = outNoon >= 6 && folk.OutNow < outNoon && folk.OutNow >= 2 && folk.NamesOut.Contains("Dace") && !folk.NamesOut.Contains("Old Marn");
        int outNight = folk.OutNow;
        skyD.QueueFree(); folk.QueueFree(); wetFoe.QueueFree();
        Remiris.World.CityClock.PartChanged -= onPart;
        Remiris.World.Weather.Reset(); Remiris.World.CityClock.Reset();
        await Frames(2);
        Check(starts && ticks && cycles && clockSaved && mix && offQuiet && storm && fog && sky && hours,
            "m1 the city clock runs through dawn, day, dusk and night and survives a save; weather is a repeatable mix, rain soaks foes, a storm arms the sky strike, fog shortens sight, and none of it happens while weather is off; the sky dims at night and rain falls; the Ring folk keep hours with the Guard out at night",
            $"starts={starts} ticks={ticks} cycles={cycles} saved={clockSaved} mix={mix} off={offQuiet} storm={storm} fog={fog} sky={sky} (noon {noon:0.00}) hours={hours} (noon {outNoon}, night {outNight})", "m1");

        // ---- companion: follows, fights, dies for good without the oath, and can be claimed back with it
        StoryFlags.Clear();
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 4);
        bool noneYet = Companion.SpawnBeside(_main, P) == null;
        StoryFlags.Set(Companion.FlagRecruited);
        var wren = Companion.SpawnBeside(_main, P);
        await Frames(3);
        var cFoe = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(0f, 0.02f, 7f), 0f);
        await Frames(3);
        cFoe.DebugGoTo(P.GlobalPosition);
        float foeHp = cFoe.Health.Current;
        for (int i = 0; i < 400 && wren.Strikes < 2; i++) await Frame();
        bool fights = wren.Strikes >= 2 && cFoe.Health.Current < foeHp && wren.Foe == cFoe && wren.IsInGroup("ally");
        cFoe.QueueFree(); await Frames(2);
        await Place(P.GlobalPosition + new Vector3(12f, 0f, 0f), 0f, 2);
        for (int i = 0; i < 300 && Flat(wren.GlobalPosition - P.GlobalPosition).Length() > Constants.CompanionFollow + 0.5f; i++) await Frame();
        bool follows = Flat(wren.GlobalPosition - P.GlobalPosition).Length() <= Constants.CompanionFollow + 0.5f;
        wren.DebugKill();
        bool final = !wren.Alive && Companion.LostForGood && !Companion.SoulWaiting && !Companion.CanWalkBeside && Records.Count(Records.Kind.Lost) == 1
            && Companion.SpawnBeside(_main, P) == wren && wren.IsInGroup("calcified");
        wren.QueueFree(); await Frames(2);
        StoryFlags.Clear();
        StoryFlags.Set(Companion.FlagRecruited); StoryFlags.Set(Companion.FlagOath);
        var wren2 = Companion.SpawnBeside(_main, P);
        await Frames(2);
        wren2.DebugKill();
        bool soul = Companion.SoulWaiting && !Companion.LostForGood && StoryJournal.Build("3").Contains("Her soul waits");
        var back = Companion.ClaimSoul(_main, P);
        await Frames(2);
        bool returned = back != null && back != wren2 && back.Alive && !Companion.SoulWaiting && Companion.CanWalkBeside && WorldState.GetInt("companion.wren.returns") == 1;
        back?.QueueFree(); await Frames(2);
        Check(noneYet && fights && follows && final && soul && returned,
            "m1 the companion follows and fights beside the player; without the oath a death is final and turns to stone; with the oath the soul waits, the journal says so, and claiming it brings the companion back",
            $"none before recruit={noneYet} fights={fights} (strikes {wren.Strikes}) follows={follows} final={final} soul={soul} returned={returned}", "m1");

        StoryFlags.Load(keep);
        await Frames(1);
    }

    /// <summary>Runs inside the plaza block (the yard scene has no Prologue director), right after the dais check has started the lead-in.</summary>
    async Task FestivalSpeechCheck(PrologueDirector pd)
    {
        PrologueDirector.SpeechLeadIn = true;
        for (int i = 0; i < 400 && !pd.SpeechRunning; i++) await Frame();
        await Frames(3);
        var cs = Cutscene.Instance;
        bool speechOk = pd.SpeechRunning && pd.SpeechPlayed && cs != null && cs.Playing && cs.Data.Id == "festival_speech"
            && pd.Phase == RunPhase.Festival && P.CutsceneLock && !pd.FestivalNpcs.Any();
        cs?.DebugSkip();
        for (int i = 0; i < 200 && pd.Phase == RunPhase.Festival; i++) await Frame();
        bool onward = pd.Phase == RunPhase.Cutscene && !pd.SpeechRunning && Cutscene.Instance == null && P.CutsceneLock;
        PrologueDirector.SpeechLeadIn = false;
        Check(speechOk && onward,
            "m1 the Festival speech plays after the lamps gutter with the crowd cleared and the child held, and the attack follows when it ends or is skipped",
            $"speech={speechOk} then attack={onward} phase={pd.Phase} lock={P.CutsceneLock}", "m1");
        // leave the Festival as the dais check left it (lead-in just begun)
        pd.Start(intro: false, festival: true); await Frames(4);
        await Place(FestivalTuning.DaisTriggerCenter + new Vector3(0f, 0.1f, -1f), 0f, 6);
    }
}
