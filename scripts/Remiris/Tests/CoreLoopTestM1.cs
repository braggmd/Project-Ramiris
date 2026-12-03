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
        bool seven = StoryDraft.Priests.Length == 6 && Campaign.PriestCount == 5 && StoryDraft.Priests.All(p => p.Id != "krenn")
                     && StoryDraft.Priests.All(p => StoryDraft.PriestPowers.ContainsKey(p.Id) && StoryDraft.HasBark(p.Id))
                     && StoryDraft.Priests.All(p => p.Id != "merrick") && !StoryDraft.Bark("merrick").Item1.Contains('"');
        string[] yield = { "mercy", "surrender", "spare me", "please", "don't" };
        bool idealists = StoryDraft.CultistBarks.Length >= 5 && StoryDraft.CultistBarks.All(b => !yield.Any(w => b.ToLowerInvariant().Contains(w)));
        Check(moved && seven && idealists,
            "m1 the Cult has seven leaders (Cassius and six priests, each with a power and lines), Wade is silent and not a priest, old saves keep priest progress, and no cultist line is a plea",
            $"migrated={moved} seven={seven} idealists={idealists} barks={StoryDraft.CultistBarks.Length}", "m1");

        StoryFlags.ClearPrefix(Campaign.FlagPriestDead);
        StoryFlags.ClearPrefix(Campaign.FlagPriestSpared);
        var under = StoryDraft.Priests.Where(p => p.Id != "cassius").ToArray();
        for (int n = 0; n < under.Length - 1; n++) StoryFlags.Set(Campaign.FlagPriestDead + under[n].Id);
        bool shortOf = Quests.StateOf("Q28", "3") == Quests.State.Active && Campaign.PriestsDown() == under.Length - 1;
        StoryFlags.Set(Campaign.FlagPriestDead + under[^1].Id);
        bool byDeath = Quests.StateOf("Q28", "3") == Quests.State.Done && Campaign.PriestsDown() == Campaign.PriestCount;
        StoryFlags.ClearPrefix(Campaign.FlagPriestDead);
        foreach (var p in under) StoryFlags.Set(Campaign.FlagPriestSpared + p.Id);
        bool bySpare = Quests.StateOf("Q28", "3") == Quests.State.Done && Campaign.PriestsDown() == 0;
        Check(shortOf && byDeath && bySpare && Campaign.PriestCount == 5 && under.Length == 5,
            "m1 Q28 completes once the five priests under Cassius are down or spared",
            $"need={Campaign.PriestCount} short={shortOf} dead={byDeath} spared={bySpare}", "m1");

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
        StoryFlags.Set(Campaign.FlagPriestSpared + "saur");
        StoryFlags.Set(Campaign.FlagPriestDead + "saur");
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
        var hErr = new List<string>();
        var heartTalk = Dialogue.Parse("h", """
            { "id": "h", "start": "a", "nodes": [
              { "id": "a", "who": "Brin", "line": "The purse is on the step.", "options": [
                { "text": "Hand it back.", "goto": "a", "heart": "good", "set": ["h.returned"] },
                { "text": "Keep it.", "goto": "a", "heart": "evil", "need": ["!h.returned"] },
                { "text": "Walk on.", "goto": "a" } ] } ] }
            """, hErr);
        var hs = new Dialogue.Session(heartTalk, new Dictionary<string, string>());
        bool heartStart = hErr.Count == 0 && hs.Options.Count == 3 && Heart.Tagged == 0 && !Heart.Absolute(true);
        hs.Choose(1);
        bool evilNoted = Heart.Value == -1 && Heart.Evil == 1;
        hs.Choose(2);
        bool plainLeft = Heart.Tagged == 1;
        hs.Choose(0);
        bool negated = hs.Options.Count == 2 && Heart.Value == 0;   // "Keep it." is gone once the purse went back
        for (int i = 0; i < Constants.HeartMinChoices; i++) hs.Choose(0);
        bool absolute = Heart.Absolute(true) && !Heart.Absolute(false) && Heart.Share(true) >= Constants.HeartAbsoluteShare;
        var hBad = new List<string>();
        Dialogue.Parse("hb", """{ "id": "hb", "start": "a", "nodes": [ { "id": "a", "line": "Hi.", "options": [ { "text": "Go", "goto": "a", "heart": "kind" } ] } ] }""", hBad);
        Check(heartStart && evilNoted && plainLeft && negated && absolute && hBad.Count == 1,
            "m1 conversations carry a private Heart tag (good or evil, never shown) and needs that must NOT be set; enough tagged choices one way make an absolute route; a wrong tag is reported",
            $"start={heartStart} evil={evilNoted} plain={plainLeft} negated={negated} absolute={absolute} (good {Heart.Good}, evil {Heart.Evil}) bad={hBad.Count}", "m1");
        var bad = new List<string>();
        Dialogue.Parse("x", """{ "id": "x", "start": "nope", "nodes": [ { "id": "a", "line": "Hi.", "options": [ { "text": "Go", "goto": "zz", "standing": { "pirates": 1 } } ] } ] }""", bad);
        bool caught = bad.Count == 3;
        Standing.Add("guard", 99);
        bool capped = Standing.Of("guard") == Constants.StandingCap && Standing.Word(Standing.Of("guard")) == "trusted" && Standing.Compass() == 0
            && StoryJournal.Build("1.1").Contains("The Ring Guard: trusted");
        var goldOpts = new List<string>();
        int hmFiles = 0, markOpts = 0;
        foreach (var id in Dialogue.Ids().Where(id => id.StartsWith("hm_")))
        {
            hmFiles++;
            var home = Dialogue.Load(id, dErr);
            if (home == null) continue;
            foreach (var n in home.Nodes.Values)
                foreach (var o in n.Options)
                {
                    if (o.Text.Contains("gold")) goldOpts.Add(id + ": " + o.Text);
                    if (o.Text.Contains("marks")) markOpts++;
                }
        }
        Check(goldOpts.Count == 0 && markOpts == 12 && hmFiles == 6,
            "m1 home offers are priced in marks, and no hm_ option still says gold",
            $"files={hmFiles} marks={markOpts} gold=[{string.Join(" | ", goldOpts)}]", "m1");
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
        bool returned = back != null && back != wren2 && back.Alive && !Companion.SoulWaiting && Companion.CanWalkBeside && WorldState.GetInt("companion.kaelin.returns") == 1;
        back?.QueueFree(); await Frames(2);
        Check(noneYet && fights && follows && final && soul && returned,
            "m1 the companion follows and fights beside the player; without the oath a death is final and turns to stone; with the oath the soul waits, the journal says so, and claiming it brings the companion back",
            $"none before recruit={noneYet} fights={fights} (strikes {wren.Strikes}) follows={follows} final={final} soul={soul} returned={returned}", "m1");

        // ---- hybrid lines: a Skirler flock loses its nerve when thinned; a Binder seizes the companion until it is struck
        StoryFlags.Clear();
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 4);
        var birds = new List<EnemyAI>();
        for (int i = 0; i < 3; i++) birds.Add(EnemyAI.Spawn(_main, "skirler", P.GlobalPosition + new Vector3(i * 2f - 2f, 0.02f, 9f), 0f));
        await Frames(4);
        var r0 = EnemyRole.Of(birds[0]);
        bool flock = r0 != null && r0.Flock == 3 && r0.Brave && birds[0].Corrupted && birds[0].GetNodeOrNull("WingL") != null;
        birds[2].Health.Damage(9999f, P);
        await Frames(4);
        bool scatter = !r0.Brave && r0.Scatters == 1 && r0.ScatterT > 0f && Morale.Of(birds[0]).Fleeing;
        foreach (var b in birds) if (IsInstanceValid(b)) b.QueueFree();
        await Frames(2);
        StoryFlags.Set(Companion.FlagRecruited);
        var wrenH = Companion.SpawnBeside(_main, P);
        await Frames(2);
        var binder = EnemyAI.Spawn(_main, "binder", wrenH.GlobalPosition + new Vector3(0f, 0.02f, 1.5f), 0f);
        await Frames(2);
        binder.Target = P;
        var br = EnemyRole.Of(binder);
        for (int i = 0; i < 60 && br.Holding == null; i++) await Frame();
        float wrenHp = wrenH.Health; int wrenStrikes = wrenH.Strikes;
        bool seized = br.Holding == wrenH && wrenH.Held && br.Prey() == wrenH;
        for (int i = 0; i < 70; i++) await Frame();
        bool squeezed = wrenH.Health < wrenHp && wrenH.Strikes == wrenStrikes;
        binder.Health.Damage(Constants.BinderBreakDamage + 1f, P);
        await Frames(2);
        bool freed = br.Holding == null && !wrenH.Held && br.Broken == 1 && br.HoldCooldown > 0f;
        wrenH.QueueFree(); await Frames(2);
        for (int i = 0; i < 400 && br.Holding == null; i++) { binder.GlobalPosition = P.GlobalPosition + new Vector3(0f, 0f, 1.5f); await Frame(); }
        bool grips = br.Holding == P && P.HoldSpeedMult < 1f;
        binder.Health.Damage(99999f, P);
        await Frames(3);
        bool letGo = P.HoldSpeedMult == 1f;
        binder.QueueFree(); await Frames(2);
        Check(flock && scatter && seized && squeezed && freed && grips && letGo,
            "m1 hybrid lines: three Skirlers are a brave flock and scatter when one falls; a Binder seizes the companion, squeezes her and stops her fighting until it is struck hard, then grips the player and lets go when it dies",
            $"flock={flock} scatter={scatter} (scatters {r0.Scatters}) seized={seized} squeezed={squeezed} freed={freed} grips={grips} letGo={letGo}", "m1");

        // ---- street director trial: off by default; walking drains interest, standing does not; one nudge at a time, spaced out
        StoryFlags.Clear();
        Remiris.World.CityClock.Reset(); Remiris.World.CityClock.StartOverride = 12 * 60;
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 4);
        var ringD = RingFolk.Build(_main, P.GlobalPosition);
        await Frames(3);
        bool dirBusy = false;
        var dir = StreetDirector.Attach(_main, P, () => dirBusy);
        dir.Manual = true;
        await Frames(2);
        var walk = P.GlobalPosition; int pace = 0;
        void Walk(float seconds, bool moving)
        {   // quarter-second slices at a walking pace
            for (float t = 0f; t < seconds; t += 0.25f) { if (moving) walk += new Vector3((pace++ / 8) % 2 == 0 ? 0.5f : -0.5f, 0f, 0f); dir.Step(0.25f, walk); }
        }
        StreetDirector.Enabled = false;
        Walk(30f, true);
        bool offIdle = dir.Interest == 100f && dir.Ticks == 0 && dir.Offered == 0;
        StreetDirector.Enabled = true;
        Walk(15f, false);
        bool stillKept = dir.Interest == 100f && dir.Ticks == 3;
        walk = P.GlobalPosition;
        Walk(10f, true);
        bool drains = dir.Interest == 100f - 2f * Constants.DirectorDrop && dir.Active == null;
        dirBusy = true; Walk(5f, true); dirBusy = false;
        bool busyRefills = dir.Interest == 100f;
        Check(offIdle && stillKept && drains && busyRefills,
            "m1 street director: does nothing while off; once on, standing still costs no interest, walking with nothing happening drains it, and a fight or talk refills it",
            $"off={offIdle} still={stillKept} drains={drains} (interest {dir.Interest:0}) busy={busyRefills}", "m1");

        walk = P.GlobalPosition;
        WorldState.Set("wanted", 1);
        dir.DebugDrain(Constants.DirectorLow + 1f);
        Walk(10f, true);
        bool notWanted = dir.Active == null && dir.Offered == 0 && dir.Why.Contains("wanted");
        WorldState.Set("wanted", 0);
        walk = P.GlobalPosition;
        Walk(5f, true);
        bool fired = dir.Active == StreetDirector.Nudge.Thief && dir.Offered == 1 && dir.ActiveName != "" && ringD.Directed.Contains(dir.ActiveName);
        string firstNpc = dir.ActiveName;
        Walk(10f, true);
        bool oneAtATime = dir.Offered == 1;
        dir.DebugTimeOut();
        bool ignored = dir.Active == null && dir.Ignored == 1 && !ringD.Directed.Contains(firstNpc);
        dir.DebugDrain(0f);
        walk = P.GlobalPosition;
        Walk(30f, true);
        bool gapHeld = dir.Offered == 1 && dir.Why.Contains("gap");
        Walk(Constants.DirectorGapSeconds, true);
        bool second = dir.Offered == 2;
        Check(notWanted && fired && oneAtATime && ignored && gapHeld && second,
            "m1 street director: no nudge while wanted; at low interest one nudge goes to a person already near the player, only one runs at a time, and the next waits out the gap",
            $"wanted={notWanted} fired={fired} ({firstNpc}) one={oneAtATime} ignored={ignored} gap={gapHeld} second={second} (offered {dir.Offered}, why {dir.Why})", "m1");

        // two ignored in a row: the gap doubles
        if (dir.Active != null) dir.DebugTimeOut();
        bool doubled = dir.IgnoredRun == 2 && dir.Gap == Constants.DirectorGapSeconds * 2f;
        dir.DebugDrain(0f); walk = P.GlobalPosition;
        Walk(Constants.DirectorGapSeconds + 20f, true);
        doubled &= dir.Offered == 2;
        Check(doubled, "m1 street director: after two ignored nudges in a row the wait before the next one doubles", $"run={dir.IgnoredRun} gap={dir.Gap:0} offered={dir.Offered}", "m1");

        // drive each of the five to an engaged end
        int engagedKinds = 0; var seenKinds = new HashSet<StreetDirector.Nudge>();
        for (int k = 0; k < 5; k++)
        {
            dir.DebugDrain(0f);
            walk = P.GlobalPosition + new Vector3(0f, 0f, k);
            for (int i = 0; i < 480 && dir.Active == null; i++) Walk(0.25f, true);
            if (dir.Active == null) break;
            var kind = dir.Active.Value; seenKinds.Add(kind);
            int before = dir.Engaged;
            var body = ringD.NearestOut(walk, 200f);
            var who = ringD.GetNodeOrNull<Node3D>("Folk_" + dir.ActiveName.Replace(" ", ""));
            var parcel = _main.GetNodeOrNull<Node3D>("DroppedParcel");
            if (kind == StreetDirector.Nudge.Pickpocket) { walk += new Vector3(Constants.DirectorShake + 1f, 0f, 0f); dir.Step(0.1f, walk); }
            else
            {
                walk = kind == StreetDirector.Nudge.Parcel && parcel != null ? parcel.GlobalPosition : who.GlobalPosition;
                dir.Step(0.01f, walk + new Vector3(Constants.DirectorTeleport + 1f, 0f, 0f)); dir.Step(0.01f, walk);
                dir.Step(0.1f, walk);
            }
            bool owes = dir.TakeTalk();
            if (owes != (kind is StreetDirector.Nudge.Help or StreetDirector.Nudge.Argument)) engagedKinds = -99;   // only a help call or an argument leads to a written scene
            if (dir.Engaged == before + 1 && dir.Interest == 100f && dir.Active == null) engagedKinds++;
            else if (dir.Active != null) dir.DebugTimeOut();
        }
        bool note = true;
        dir.DebugDrain(10f); StreetDirector.Note("quest"); note = dir.Interest == 100f && dir.Refills >= 1;
        Check(engagedKinds == 5 && seenKinds.Count == 5 && note && Standing.Of("guard") >= 1 && WorldState.GetInt("director.parcels") == 1 && dir.OverlayText().Contains("DIRECTOR"),
            "m1 street director: all five nudges (thief, argument, parcel, help, pickpocket) can be taken up, each refills interest, and a quest step refills it too",
            $"engaged kinds={engagedKinds} seen={seenKinds.Count} note={note} guard={Standing.Of("guard")} parcels={WorldState.GetInt("director.parcels")} last={dir.Last}", "m1");
        StreetDirector.Enabled = false;
        dir.QueueFree(); ringD.QueueFree();
        Remiris.World.CityClock.StartOverride = null; Remiris.World.CityClock.Reset();
        await Frames(2);

        // ---- wards trial: off by default; a ward cuts damage, its answer breaks it, a wrong power does not, a clean parry does
        StoryFlags.Clear();
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 4);
        EnemyWard.ResetTrial();
        bool wardsOff = !EnemyWard.Enabled && !EnemyWard.FreeCastReady;
        EnemyWard.NoteParry(P.GlobalPosition);
        wardsOff &= !EnemyWard.FreeCastReady;
        EnemyWard.Enabled = true;
        var warded = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(0f, 0.02f, 4f), 0f);
        await Frames(3);
        var ward = EnemyWard.Attach(warded, Polarity.Thermal);
        await Frames(2);
        float hpW = warded.Health.Current;
        warded.Health.Damage(10f, P);
        bool cuts = Mathf.IsEqualApprox(hpW - warded.Health.Current, 10f * Constants.WardDamageMult) && ward.Up && ward.Integrity < 1f;
        warded.Host.Apply(Remiris.World.StatusIds.Charged);
        await Frames(2);
        bool wrongHolds = ward.Up;
        warded.Host.Apply(Remiris.World.StatusIds.Wet);
        await Frames(2);
        bool answered = !ward.Up && ward.BrokenBy == "Aqua" && warded.GetNodeOrNull("WardShell") == null;
        hpW = warded.Health.Current;
        warded.Health.Damage(10f, P);
        bool full = hpW - warded.Health.Current >= 10f - 0.01f;
        var warded2 = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(2f, 0.02f, 3f), 0f);
        await Frames(3);
        var ward2 = EnemyWard.Attach(warded2, Polarity.Aqua);
        await Frames(2);
        P.NoteParryLanded();
        bool parryBreaks = !ward2.Up && ward2.BrokenBy == "a clean parry" && EnemyWard.FreeCastReady;
        bool freeOnce = EnemyWard.TakeFreeCast() && !EnemyWard.TakeFreeCast() && EnemyWard.FreeCasts == 1;
        var warded3 = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(-2f, 0.02f, 30f), 0f);
        await Frames(3);
        var ward3 = EnemyWard.Attach(warded3, Polarity.Electrostatic);
        await Frames(2);
        for (int i = 0; i < 40 && ward3.Up; i++) warded3.Health.Damage(20f, P);
        bool wears = !ward3.Up && ward3.BrokenBy == "worn down" && !warded3.Health.IsDead;
        bool pick = EnemyWard.Answerable(Polarity.Thermal, p => p == Polarity.Kinetic) == Polarity.Thermal
            && EnemyWard.Answerable(Polarity.Luminous, p => p == Polarity.Thermal || p == Polarity.Kinetic) == Polarity.Luminous
            && EnemyWard.Answerable(Polarity.Resonant, p => p == Polarity.Thermal) is Polarity alt && EnemyWard.Answers[alt].Contains(Polarity.Thermal)
            && EnemyWard.Answerable(Polarity.Resonant, _ => false) == null
            && EnemyWard.Answers.Count == 7 && EnemyWard.Answers.All(kv => kv.Value.Length == 2 && !kv.Value.Contains(kv.Key));
        // Oriid's tiers: a tier 2 ward stays down once broken; a tier 3 ward comes back turned against the power that broke it
        bool tier2Stays = ward.Tier == 2 && !ward.Adaptive;
        ward.DebugReformNow(); await Frames(3);
        tier2Stays &= !ward.Up && ward.Reforms == 0;
        var priestly = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(4f, 0.02f, 6f), 0f);
        await Frames(3);
        priestly.Freeze_(true);
        bool allHeld(Polarity _) => true;
        EnemyWard.Holds = allHeld; EnemyWard.Favoured = () => Polarity.Kinetic;
        var ward4 = EnemyWard.Attach(priestly, Polarity.Thermal, 3);
        await Frames(2);
        priestly.Host.Apply(Remiris.World.StatusIds.Wet);   // Aqua answers a Pyre ward
        await Frames(2);
        bool openGap = !ward4.Up && ward4.LastBreaker == Polarity.Aqua && ward4.ReformT > 0f;
        ward4.DebugReformNow(); await Frames(3);
        var turned = ward4.Power;
        bool adapts = ward4.Up && ward4.Reforms == 1 && turned != Polarity.Thermal
            && !EnemyWard.Answers[turned].Contains(Polarity.Aqua) && !EnemyWard.Answers[turned].Contains(Polarity.Kinetic)
            && priestly.GetNodeOrNull("WardShell") != null;
        priestly.Host.Apply(Remiris.World.StatusIds.Wet);
        await Frames(2);
        bool oldTrickFails = ward4.Up;
        for (int r = 0; r < Constants.WardAdaptMax + 2; r++) { if (ward4.Up) ward4.Break("test"); ward4.DebugReformNow(); await Frames(2); }
        bool runsOut = !ward4.Up && ward4.Reforms == Constants.WardAdaptMax;
        // with only the first two powers held, the turned ward is still one the player can answer
        bool earlyHolds(Polarity p) => p is Polarity.Thermal or Polarity.Kinetic;
        var earlyWard = EnemyWard.Adapt(Polarity.Kinetic, Polarity.Thermal, Polarity.Thermal, earlyHolds);
        bool fair = EnemyWard.Answers[earlyWard].Any(earlyHolds) && earlyWard != Polarity.Kinetic && EnemyWard.Adapt(Polarity.Thermal, null, null, _ => false) == Polarity.Thermal;
        EnemyWard.Holds = _ => true; EnemyWard.Favoured = () => null;
        priestly.QueueFree();
        Check(tier2Stays && openGap && adapts && oldTrickFails && runsOut && fair,
            "m1 ward tiers: a tier 2 ward stays broken; a tier 3 ward leaves an opening, then comes back as one neither the power that broke it nor the player's favoured power can answer, a set number of times, and is always one the player can still break",
            $"tier2={tier2Stays} gap={openGap} adapts={adapts} (turned to {turned}) oldTrick={oldTrickFails} runsOut={runsOut} (reforms {ward4.Reforms}) fair={fair} (early {earlyWard})", "m1");

        // Keeper from data/bosses: the Cinder Warden against a player who holds only Pyre
        var bossErrs = new List<string>();
        var cinder = BossData.Load("keeper_cinder_warden", bossErrs);
        var badBoss = new List<string>();
        BossData.Parse("x", "{\"id\":\"x\",\"name\":\"\",\"body\":\"nobody\",\"health\":0,\"tier\":1,\"startWard\":\"Mud\",\"finalWard\":\"soup\"}", badBoss);
        bool pyreOnly(Polarity p) => p == Polarity.Thermal;
        EnemyWard.Holds = pyreOnly; EnemyWard.Favoured = () => Polarity.Thermal;
        var wardenBody = EnemyAI.Spawn(_main, cinder.Body, P.GlobalPosition + new Vector3(-3f, 0.02f, -3f), 0f);
        await Frames(3);
        wardenBody.Freeze_(true);
        var keeperRun = BossRunner.Attach(wardenBody, cinder, P, pyreOnly);
        await Frames(3);
        var kw = keeperRun.Ward;
        bool keeperUp = bossErrs.Count == 0 && kw != null && kw.Up && kw.Power == Polarity.Kinetic && kw.Tier == 3 && kw.ReformMax == 3
            && cinder.Health >= 900f && Mathf.IsEqualApprox(wardenBody.Health.MaxHealth, cinder.Health) && keeperRun.Braziers.Count == 6 && keeperRun.Lit == 6;
        // lit braziers mend the ward; putting them out stops it
        kw.Feed(-0.5f);
        float worn = kw.Integrity;
        await Frames(20);
        bool mends = kw.Integrity > worn;
        foreach (var bz in keeperRun.Braziers) bz.Set(false);
        float dark = kw.Integrity;
        await Frames(10);
        bool starved = Mathf.IsEqualApprox(kw.Integrity, dark) && keeperRun.Lit == 0;
        wardenBody.Host.Apply(Remiris.World.StatusIds.Burn);   // Pyre answers the frost ward
        await Frames(2);
        bool firstBreak = !kw.Up && kw.LastBreaker == Polarity.Thermal;
        kw.DebugReformNow(); await Frames(3);
        bool drinks = kw.Up && kw.BladeOnlyNow && kw.Power == Polarity.Thermal && keeperRun.Relights == 1 && keeperRun.Lit == 1;
        wardenBody.Host.Apply(Remiris.World.StatusIds.Burn);
        await Frames(2);
        bool fireFails = kw.Up;
        P.NoteParryLanded();
        bool parryOpens = !kw.Up && kw.BrokenBy == "a clean parry";
        // final ward from the file: celestial takes Dawnlight only
        kw.FinalCelestial = true; kw.ReformMax = 2;
        kw.DebugReformNow(); await Frames(3);
        bool celestial = kw.Up && kw.CelestialNow && !kw.Answered(Polarity.Gravitational) && !kw.Answered(Polarity.Thermal) && kw.Answered(Polarity.Luminous);
        EnemyWard.Holds = _ => true; EnemyWard.Favoured = () => null; EnemyWard.TakeFreeCast();
        wardenBody.QueueFree();
        await Frames(2);
        bool tidy = keeperRun.Braziers.All(bz => !IsInstanceValid(bz) || bz.IsQueuedForDeletion());
        Check(keeperUp && mends && starved && firstBreak && drinks && fireFails && parryOpens && celestial && tidy && badBoss.Count >= 6 && BossData.Ids().Count() >= 2,
            "m1 keeper from a boss file: the Cinder Warden loads with its health, tier 3 frost ward and six braziers; lit braziers mend the ward and dark ones do nothing; with only Pyre held the ward comes back as one only the blade or a clean parry opens and one brazier relights; a celestial final ward takes Dawnlight alone; a bad file is reported",
            $"up={keeperUp} errs=[{string.Join("; ", bossErrs)}] mends={mends} starved={starved} first={firstBreak} drinks={drinks} (power {kw.Power}, bladeOnly {kw.BladeOnlyNow}, relit {keeperRun.Relights}, lit {keeperRun.Lit}) fireFails={fireFails} parry={parryOpens} celestial={celestial} tidy={tidy} badFileErrors={badBoss.Count}", "m1");

        // boss fight blocks (systems Boss fights v1): moves open by ward breaks, each with a tell, a hit in range and a cooldown
        var lineErrs = new List<string>();
        var linesman = BossData.Load("keeper_linesman", lineErrs);
        var badFight = new List<string>();
        BossData.Parse("y", "{\"id\":\"y\",\"name\":\"Y\",\"body\":\"none\",\"tier\":0,\"fight\":{\"moves\":[{\"id\":\"a\",\"windup\":0,\"damage\":5}],\"phases\":[{\"stage\":0,\"addMove\":\"zz\"}]}}", badFight);
        bool fightData = lineErrs.Count == 0 && linesman.Moves.Count >= 4 && linesman.MaxStage >= 3 && linesman.MovesAt(0).Count() == 1
            && linesman.Moves.Any(m => m.Unblockable) && badFight.Count >= 3;
        EnemyWard.Holds = _ => true;
        var lineBody = EnemyAI.Spawn(_main, linesman.Body, P.GlobalPosition + new Vector3(3f, 0.02f, 0f), 0f);
        await Frames(3);
        lineBody.Freeze_(true);
        var lineRun = BossRunner.Attach(lineBody, linesman, P, _ => true);
        await Frames(2);
        var bm = lineRun.Moves;
        bm.SetPhysicsProcess(false);
        float hpBefore = P.Health.Current;
        bm.Tick(0.01f);
        bool winds = bm != null && bm.Stage == 0 && bm.Now == BossMoves.Step.Windup && bm.Current?.Id == "line_whip" && bm.LastTell.Length > 0;
        bm.Tick(bm.Current.Windup + 0.01f);
        bool lands = bm.Now == BossMoves.Step.Active && bm.Landed == 1 && (P.Health.Current < hpBefore || P.Parries > 0 || P.DodgedHits > 0);
        bm.Tick(5f); bm.Tick(5f);
        bm.Tick(0.01f);
        bool cools = bm.Now == BossMoves.Step.Idle && bm.Started == 1;
        lineRun.Ward?.Break("test");
        bm.Tick(0.01f);
        bool stageUp = bm.Breaks == 1 && bm.Stage == 1;
        bm.Tick(0.01f);
        bool newMove = bm.Current?.Id == "arc_jump";
        bm.Tick(5f); bm.Tick(5f); bm.Tick(5f);
        bm.ForceStage(linesman.MaxStage);
        for (int i = 0; i < 40 && !(bm.Current?.Unblockable ?? false); i++) bm.Tick(1f);
        bool white = bm.Current?.Unblockable ?? false;
        lineBody.QueueFree();
        P.Health.Heal(999f);
        EnemyWard.Holds = _ => true; EnemyWard.Favoured = () => null;
        await Frames(2);
        Check(fightData && winds && lands && cools && stageUp && newMove && white,
            "m1 boss fight blocks: a Keeper's moves load from its boss file and a bad move is reported; at the start only the first move is open; a move winds up with its tell, lands in range and then waits out its cooldown; each ward break opens the next stage and its newer move; the last stage brings the white unblockable move",
            $"data={fightData} errs=[{string.Join("; ", lineErrs)}] bad={badFight.Count} winds={winds} lands={lands} cools={cools} stage={stageUp} ({bm?.Stage}, breaks {bm?.Breaks}) newMove={newMove} white={white} used=[{string.Join(",", bm?.Used.Select(kv => kv.Key + ":" + kv.Value) ?? new string[0])}]", "m1");

        // finishers and ultimates (Oriid's card): the cast after a sync strike is free and bursts; Embodied makes it the ultimate, once
        Remiris.Field.PowerSync.Reset(); Remiris.Field.PowerFinishers.Reset();
        foreach (var en in GetTree().GetNodesInGroup("enemy")) if (en is EnemyAI old) old.QueueFree();
        await Frames(2);
        var finA = EnemyAI.Spawn(_main, "thrall_warden", P.GlobalPosition + new Vector3(0f, 0.05f, 2.2f), 0f);
        var finB = EnemyAI.Spawn(_main, "thrall_warden", P.GlobalPosition + new Vector3(2.5f, 0.05f, 3f), 0f);
        var finFar = EnemyAI.Spawn(_main, "thrall_warden", P.GlobalPosition + new Vector3(7f, 0.05f, 4f), 0f);
        await Frames(4);
        foreach (var f in new[] { finA, finB, finFar }) { f.Freeze_(true); f.Health.MaxHealth = 2000f; f.Health.Heal(2000f); }
        bool finClosed = !Remiris.Field.PowerFinishers.Ready(Polarity.Thermal) && !Remiris.Field.PowerFinishers.TryFinish(P, Polarity.Thermal);
        finA.Host.Apply(Remiris.World.StatusIds.Burn);
        string finSync = Remiris.Field.PowerSync.Strike(P, finA, 20f);
        bool finOpen = finSync == "flare" && Remiris.Field.PowerFinishers.Ready(Polarity.Thermal) && !Remiris.Field.PowerFinishers.Ready(Polarity.Aqua) && !Remiris.Field.PowerFinishers.TryFinish(P, Polarity.Aqua);
        float aHp = finA.Health.Current, bHp = finB.Health.Current, farHp = finFar.Health.Current;
        bool finDone = Remiris.Field.PowerFinishers.TryFinish(P, Polarity.Thermal) && Remiris.Field.PowerFinishers.Finished == 1 && Remiris.Field.PowerFinishers.Last == "Cinderburst";
        bool finHits = aHp - finA.Health.Current >= Constants.FinisherDamage - 0.5f && bHp - finB.Health.Current >= Constants.FinisherDamage * Constants.FinisherSplash - 0.5f
            && Mathf.IsEqualApprox(finFar.Health.Current, farHp) && finB.Host.Has(Remiris.World.StatusIds.Burn) && !Remiris.Field.PowerFinishers.Ready(Polarity.Thermal);
        finA.Host.Apply(Remiris.World.StatusIds.Burn);
        Remiris.Field.PowerSync.Strike(P, finA, 20f);
        for (int i = 0; i < 40; i++) Remiris.Field.PowerFinishers.Tick(0.1f);
        bool finLapses = !Remiris.Field.PowerFinishers.Ready(Polarity.Thermal);
        // Embodied in the same power: the finisher becomes the ultimate, once per Embodiment
        P.Caster.Select(Polarity.Thermal); P.Energy.Restore(9999f);
        bool emb = P.ActivateEmbodied();
        finA.Host.Apply(Remiris.World.StatusIds.Burn);
        Remiris.Field.PowerSync.Strike(P, finA, 20f);
        farHp = finFar.Health.Current;
        bool ultDone = emb && Remiris.Field.PowerFinishers.UltimateReady(P, Polarity.Thermal) && Remiris.Field.PowerFinishers.TryFinish(P, Polarity.Thermal)
            && Remiris.Field.PowerFinishers.UltimatesUsed == 1 && Remiris.Field.PowerFinishers.Last == "Kiln Heart" && Remiris.Field.PowerFinishers.LastHit == 3 && farHp - finFar.Health.Current >= Constants.UltimateDamage * Constants.FinisherSplash - 0.5f;
        finA.Host.Apply(Remiris.World.StatusIds.Burn);
        Remiris.Field.PowerSync.Strike(P, finA, 20f);
        bool ultOnce = !Remiris.Field.PowerFinishers.UltimateReady(P, Polarity.Thermal) && Remiris.Field.PowerFinishers.TryFinish(P, Polarity.Thermal) && Remiris.Field.PowerFinishers.UltimatesUsed == 1 && Remiris.Field.PowerFinishers.Finished == 2;
        P.EndEmbodied();
        Check(finClosed && finOpen && finDone && finHits && finLapses && ultDone && ultOnce && Remiris.Field.PowerFinishers.Finishers.Count == 7 && Remiris.Field.PowerFinishers.Ultimates.Count == 7,
            "m1 finishers and ultimates: nothing without a sync strike; the strike opens a short window for that power only; the cast inside it bursts on the struck foe, half on foes close by, and leaves the mark; the window lapses; Embodied in that power the same cast is the ultimate, far wider, once per Embodiment; seven of each",
            $"closed={finClosed} open={finOpen} (sync {finSync}) done={finDone} hits={finHits} lapses={finLapses} emb={emb} ult={ultDone} (last {Remiris.Field.PowerFinishers.Last}, hit {Remiris.Field.PowerFinishers.LastHit}) once={ultOnce}", "m1");
        foreach (var f in new[] { finA, finB, finFar }) f.QueueFree();
        Remiris.Field.PowerSync.Reset(); Remiris.Field.PowerFinishers.Reset();
        await Frames(2);

        // quest files: load, lint, walk one by play-like flags, walk a whole route by force
        StoryFlags.Clear(); QuestLog.Reset();
        var questErrs = new List<string>();
        QuestLog.Load(questErrs);
        var routeErrs = new List<string>();
        var mainRoute = QuestData.LoadRoute("main", routeErrs, new HashSet<string>(QuestLog.All.Keys), new HashSet<string>(Dialogue.Ids()));
        var evilRoute = QuestData.LoadRoute("evil", routeErrs, new HashSet<string>(QuestLog.All.Keys), new HashSet<string>(Dialogue.Ids()));
        bool questsLoad = questErrs.Count == 0 && routeErrs.Count == 0 && QuestLog.All.Count >= 100 && mainRoute != null && evilRoute != null && mainRoute.Quests.Length > 50;
        bool checkTalk = QuestCheck.Problem("scene:a|!flag.x") == null && QuestCheck.Problem("soup:x") != null && QuestCheck.Problem("time:teatime") != null && QuestCheck.Problem("") != null;
        Remiris.Story.WorldState.Set("district.lumen_ring.state", "locked_down");
        bool checkHolds = QuestCheck.Holds("ws.district.lumen_ring.state>=tense") && !QuestCheck.Holds("ws.district.lumen_ring.state>=lost") && QuestCheck.Holds("nope|!nope") && !QuestCheck.Holds("scene:never_played");
        var hoursQuest = QuestLog.All["q_sq_lumen_hours"];
        QuestLog.Act = "5"; QuestLog.Refresh();
        bool wrongAct = QuestLog.State(hoursQuest.Id) == "";
        QuestLog.Act = hoursQuest.Acts[0]; QuestLog.Refresh();
        bool questHeard = QuestLog.State(hoursQuest.Id) is "heard" or "active";
        foreach (var c in hoursQuest.Start) QuestCheck.Force(c);
        QuestLog.Refresh();
        bool questActive = QuestLog.State(hoursQuest.Id) is "active" or "done";   // its start check can also be its only step
        foreach (var st in hoursQuest.Steps) foreach (var c in st.Done) QuestCheck.Force(c);
        QuestLog.Refresh();
        bool questDone = QuestLog.State(hoursQuest.Id) == "done" && hoursQuest.DoneSets.All(f => StoryFlags.Has(f)) && QuestLog.Current(hoursQuest.Id) == null && QuestCheck.Holds("quest:" + hoursQuest.Id);
        StoryFlags.Clear(); QuestLog.Reset();
        var routeGaps = QuestLog.WalkRoute(mainRoute, "main");
        int routeDone = mainRoute.Quests.Count(id => QuestLog.State(id) == "done");
        var notSet = mainRoute.ExpectFlags.Where(f => !QuestCheck.Holds(f)).ToList();
        bool routeWalks = routeGaps.Count == 0 && routeDone >= mainRoute.Quests.Length - 5 && QuestLog.Forced.Count > 50;
        Check(questsLoad && checkTalk && checkHolds && wrongAct && questHeard && questActive && questDone && routeWalks,
            "m1 quest files: every quest and both bot routes load clean; checks read flags, scenes, world values and district order; a quest waits for its act, is heard, becomes active, steps in order and ends done with its flags; the main route walks end to end by force with every forced check logged",
            $"load={questsLoad} quests={QuestLog.All.Count} errs={questErrs.Count + routeErrs.Count} [{string.Join("; ", questErrs.Concat(routeErrs).Take(3))}] syntax={checkTalk} holds={checkHolds} wrongAct={wrongAct} heard={questHeard} active={questActive} done={questDone} route={routeWalks} (done {routeDone}/{mainRoute?.Quests.Length}, forced {QuestLog.Forced.Count}, expected flags not set by quests: {notSet.Count})", "m1");
        StoryFlags.Clear(); QuestLog.Reset();

        // Pyre labyrinth fire puzzles on the block-out
        StoryFlags.Clear();
        Remiris.Levels.PyreKit.Register();
        var pyreLevel = Remiris.Levels.Blockout.Build(_main, "pyre", new Vector3(600f, 40f, 600f), null, spawnFoes: false);
        await Frames(4);
        var pk = pyreLevel.Kit as Remiris.Levels.PyreKit;
        pk.SetPhysicsProcess(false);
        void PyreRun(float seconds) { for (float t = 0f; t < seconds; t += 0.25f) pk.Step(0.25f); }
        void Heat(Remiris.World.StatusHost h) => h.Apply(Remiris.World.StatusIds.Heated);
        bool pyreBuilt = pk != null && pk.Lamps.Count >= 11 && pk.Fuels.Count >= 7 && pk.Wicks.Count == 3;
        // r1: two sconces open the first door
        var exit1 = pyreLevel.Doors["r1_exit"];
        Heat(pk.Lamps.First(l => l.Id == "r1_sconce_l").Host); pk.Step(0.1f);
        bool oneLamp = !exit1.Open;
        Heat(pk.Lamps.First(l => l.Id == "r1_sconce_r").Host); pk.Step(0.1f);
        bool twoLamps = exit1.Open;
        pk.TakeSource();
        // r2: fire runs root A, strand, root B; B burning through drops the roof
        var rootA = pk.Fuels.First(f => f.Id == "r2_rootsA"); var rootB = pk.Fuels.First(f => f.Id == "r2_rootsB");
        Heat(rootA.Host); PyreRun(rootA.BurnSeconds + 0.5f);
        bool aGone = rootA.Burnt && !rootA.Node.Visible;
        PyreRun(14f);
        bool roofFell = rootB.Burnt && pyreLevel.States.Contains("r2_roof_fall");
        // r3: lighting the west niche runs the line east, wicks open in order
        Heat(pk.Lamps.First(l => l.Id == "r3_niche_W").Host); pk.Step(0.1f);
        bool lineStarts = pk.LineBurning && pk.LineDir == 1;
        PyreRun(1.5f);
        bool firstDoor = pyreLevel.Doors["r3_D1"].Open && !pyreLevel.Doors["r3_D3"].Open;
        PyreRun(5f);
        bool allDoors = pyreLevel.Doors["r3_D2"].Open && pyreLevel.Doors["r3_D3"].Open && !pk.LineBurning;
        // r4: one lamp in each cage opens the seals; two in a cage does not
        var seals = pyreLevel.Doors["r4_seals"];
        Heat(pk.Lamps.First(l => l.Id == "r4_a1").Host); Heat(pk.Lamps.First(l => l.Id == "r4_a2").Host); Heat(pk.Lamps.First(l => l.Id == "r4_b1").Host); Heat(pk.Lamps.First(l => l.Id == "r4_c1").Host);
        pk.Step(0.1f);
        bool twoInCage = !seals.Open;
        pk.PutOut(pk.Lamps.First(l => l.Id == "r4_a2"));
        bool sealsOpen = seals.Open;
        // r5: three bales smoking at once is too much
        foreach (var bale in pk.Fuels.Where(f => f.Kind == "fuel_smoke").Take(2)) pk.Ignite(bale);
        pk.Step(0.1f);
        bool twoBalesFine = pk.Smoking == 2 && pk.Chokes == 0;
        // r6: heat held on the sealed store blows it
        var storeHost = pyreLevel.Markers["r6_store"].FindChild("StatusHost", true, false) as Remiris.World.StatusHost;
        Heat(storeHost); PyreRun(1f);
        bool storeHolds = !pk.StoreBlown && pk.StoreHeat > 0.5f;
        Heat(storeHost); PyreRun(2.5f);
        bool storeBlew = pk.StoreBlown && StoryFlags.Has("pyre_store_burned") && pyreLevel.States.Contains("r6_blast");
        var (keeperAt, _) = pyreLevel.KeeperSpot;
        Check(pyreBuilt && oneLamp && twoLamps && pk.SourceTaken && aGone && roofFell && lineStarts && firstDoor && allDoors && twoInCage && sealsOpen && twoBalesFine && storeHolds && storeBlew && keeperAt != Vector3.Zero,
            "m1 Pyre labyrinth puzzles: two sconces open the stair door; fire runs root to strand to root and the roof falls; the oil line lit at one end opens its three doors in order; the seal door wants exactly one lamp per cage; two smoke bales are safe; heat held three seconds blows the sealed store and raises the ramp",
            $"built={pyreBuilt} (lamps {pk?.Lamps.Count}, fuels {pk?.Fuels.Count}, wicks {pk?.Wicks.Count}) r1={oneLamp}/{twoLamps} r2={aGone}/{roofFell} r3={lineStarts}/{firstDoor}/{allDoors} r4={twoInCage}/{sealsOpen} r5={twoBalesFine} r6={storeHolds}/{storeBlew} (heat {pk?.StoreHeat:0.0})", "m1");
        pyreLevel.QueueFree();
        StoryFlags.Clear();
        await Frames(2);

        // endings as acts at places (OPTION): progress decides which places answer
        StoryFlags.Clear(); EndingPlaces.Reset();
        var endErrs = new List<string>();
        EndingPlaces.Load(endErrs);
        bool endLoad = endErrs.Count == 0 && EndingPlaces.All.Count == 5 && !Campaign.EndingsAtPlaces;
        bool endRefuse = EndingPlaces.Act("stair_of_seven") == null && EndingPlaces.Act("iron_ring", "council") == null && EndingPlaces.Refusals == 2 && EndingPlaces.Chosen == "";
        bool endTemp = EndingPlaces.Act("seal_stone") == "temp" && StoryFlags.Has("ending.chosen") && Remiris.Story.WorldState.Get("seal.vessel") == "player";
        bool endOnce = EndingPlaces.Act("black_seam") == null && EndingPlaces.Chosen == "temp";
        StoryFlags.Clear();
        foreach (var pr in StoryDraft.Priests.Where(x => x.Id != "cassius")) StoryFlags.Set(Campaign.FlagPriestDead + pr.Id);
        bool endGood = EndingPlaces.Act("seal_stone", "", "kaelin") == "good" && Remiris.Story.WorldState.Get("seal.vessel") == "kaelin";
        StoryFlags.Clear(); StoryFlags.Set("heart.evil_run");
        bool endEvilGate = EndingPlaces.Act("seal_stone") == null && EndingPlaces.Act("iron_ring") == null;
        bool endIron = EndingPlaces.Act("iron_ring", "council") == "iron_seal" && StoryFlags.Has("ending.sacrificed.council");
        StoryFlags.Clear(); StoryFlags.Set("ending.best_ready");
        bool endBest = EndingPlaces.Act("stair_of_seven") == "best" && StoryFlags.Has("ending.ascender.player");
        StoryFlags.Clear();
        Check(endLoad && endRefuse && endTemp && endOnce && endGood && endEvilGate && endIron && endBest,
            "m1 ending places (off by default): five places load; the stair and the iron ring refuse a run that has not earned them; the seal stone gives the unstable seal while priests live and the good ending once all six are dead, with the chosen vessel; an evil run is refused at the stone and needs tokens for the ring; only one ending can be chosen",
            $"load={endLoad} [{string.Join("; ", endErrs.Take(2))}] refuse={endRefuse} temp={endTemp} once={endOnce} good={endGood} evilGate={endEvilGate} iron={endIron} best={endBest}", "m1");

        // second pass flags and the Best ending rule
        StoryFlags.Clear();
        foreach (var labRow in Labyrinths.All) Labyrinths.Clear(labRow.Id);
        bool firstOnly = !Labyrinths.BestReady && Labyrinths.TrialCount == 0;
        foreach (var labRow in Labyrinths.All) StoryFlags.Set(Labyrinths.Prefix + labRow.Id + ".trial");
        bool trialsOnly = !Labyrinths.BestReady && Labyrinths.BestOwnStepsNeeded == 7;
        StoryFlags.Set(Labyrinths.Prefix + "pyre.own_step"); StoryFlags.Set(Labyrinths.Prefix + "draw.own_step");
        bool twoSteps = !Labyrinths.BestReady && Labyrinths.OwnStepCount == 2;
        Labyrinths.BestOwnStepsNeeded = 2;
        bool oneNumber = Labyrinths.BestReady;
        Labyrinths.BestOwnStepsNeeded = 7;
        foreach (var labRow in Labyrinths.All) StoryFlags.Set(Labyrinths.Prefix + labRow.Id + ".own_step");
        bool allDone = Labyrinths.BestReady;
        StoryFlags.Clear();
        Check(firstOnly && trialsOnly && twoSteps && oneNumber && allDone,
            "m1 Best ending rule: seven first passes are not enough; it needs all seven King's Trials and the own steps, a count read from the labyrinth data file (7 today) so one number changes it",
            $"first={firstOnly} trials={trialsOnly} two={twoSteps} oneNumber={oneNumber} all={allDone} needed={Labyrinths.BestOwnStepsNeeded}", "m1");

        // small law test: a crime needs a witness, a witness needs time to reach a guard, a guard settles it
        StoryFlags.Clear();
        Remiris.World.CityClock.Reset(); Remiris.World.CityClock.StartOverride = 12 * 60;
        var lawErrs = new List<string>();
        LawData.Load(lawErrs);
        var lawCenter = P.GlobalPosition + new Vector3(0f, 0f, 30f);
        var lawHome = P.GlobalPosition;
        if (RingFolk.Instance != null) { RingFolk.Instance.QueueFree(); await Frames(2); }
        var lawRing = RingFolk.Build(_main, lawCenter);
        await Frames(3);
        await Place(lawCenter + new Vector3(200f, 0.05f, 0f), 0f, 3);
        var law = Law.Attach(_main, P);
        law.SetProcess(false);
        void LawRun(float seconds) { for (float t = 0f; t < seconds; t += 0.5f) law.Step(0.5f); }
        var lawGuard = lawRing.NearestOut(lawCenter, 200f, who => who.Role.Contains("Guard"));
        var lawCitizen = lawRing.NearestOut(lawCenter, 200f, who => !who.Role.Contains("Guard"));
        var guardAt = lawGuard.Value.body.GlobalPosition; var citizenAt = lawCitizen.Value.body.GlobalPosition;
        bool lawData = lawErrs.Count == 0 && LawData.CrimeHeat.Count >= 10 && LawData.Levels.Count >= 4 && LawData.For(0f) == null;
        bool nobody = !law.Commit("theft", lawCenter + new Vector3(500f, 0f, 0f)) && law.Unseen == 1 && law.Heat == 0f && !law.Commit("juggling", citizenAt);
        bool seenBy = law.Commit("theft", citizenAt) && law.Pending == 1 && law.Heat == 0f && law.Level == 0;
        LawRun(LawData.ReportSeconds + 0.6f);
        bool reported = law.Reports == 1 && law.Pending == 0 && law.Heat == LawData.CrimeHeat["theft"] && law.Level == 1 && StreetDirector.Wanted;
        bool guardSees = law.Commit("assault", guardAt) && law.Reports == 2 && law.Level == 2;
        float heatHot = law.Heat;
        LawRun(LawData.For(law.Heat).LoseSeconds - 2f);
        bool heatHolds = law.Heat == heatHot;
        LawRun(8f);
        bool heatDrains = law.Heat < heatHot && law.Heat > 0f;
        await Place(guardAt + new Vector3(1.2f, 0.05f, 0f), 0f, 3);
        law.Step(0.1f);
        int owedLow = law.FinesOwed;
        bool fined = law.Settled == 1 && law.CellNights == 0 && owedLow > 0 && law.Heat == 0f && law.Level == 0 && Remiris.World.CityClock.Hour >= 11.9f;
        bool brokeOwes = law.LastPaid == 0;   // an empty purse pays nothing; it all stays owed
        WorldState.Set(Remiris.Systems.Purse.MoneyKey, 30);
        law.Commit("arson", guardAt); law.Commit("arson", guardAt);
        bool hunted = law.Level == 3;
        law.Step(0.1f);
        bool purseTaken = law.LastPaid > 0 && Remiris.Systems.Purse.Marks == 30 - law.LastPaid;
        bool cell = law.CellNights == 1 && law.FinesOwed + law.LastPaid > owedLow && law.Level == 0 && Mathf.IsEqualApprox(Remiris.World.CityClock.Hour, 6f) && law.Last.Contains("cells");
        Check(!Law.Enabled && lawData && nobody && seenBy && reported && guardSees && heatHolds && heatDrains && fined && hunted && cell && brokeOwes && purseTaken,
            "m1 small law test (off by default; a guard takes what the purse holds toward the fine): numbers come from data/law; an unseen crime costs nothing; a citizen who sees one needs time to reach a guard, a guard reports at once; heat sets the warrant level; out of the guards' sight it holds, then heatDrains; a guard reaching you fines the low levels and gives a night in the cells at the level the data marks",
            $"data={lawData} [{string.Join("; ", lawErrs)}] nobody={nobody} seen={seenBy} reported={reported} guardSees={guardSees} holds={heatHolds} heatDrains={heatDrains} fined={fined} (owed {owedLow}) hunted={hunted} cell={cell} (owed {law.FinesOwed}, hour {Remiris.World.CityClock.Hour:0.0}) last=\"{law.Last}\" broke={brokeOwes} purse={purseTaken} (paid {law.LastPaid})", "m1");
        law.QueueFree(); lawRing.QueueFree();
        StoryFlags.Clear(); Remiris.World.CityClock.Reset(); Remiris.World.CityClock.StartOverride = null;
        await Place(lawHome, 0f, 3);

        // adaptive music: calm, caution, combat; quick up on the beat, slow down a step at a time
        bool musFight = false, musHeld = false;
        var mus = Remiris.Audio.MusicDirector.Attach(_main, P, () => musFight, () => musHeld);
        await Frames(2);
        mus.SetProcess(false);   // stepped by hand so the timing is exact
        foreach (var en in GetTree().GetNodesInGroup("enemy")) if (en is EnemyAI other) other.QueueFree();
        await Frames(2);
        void MusRun(float seconds) { for (float t = 0f; t < seconds; t += 0.1f) mus.Step(0.1f); }
        MusRun(1f);
        bool musCalm = mus.State == Remiris.Audio.MusicDirector.Mood.Calm && mus.Level[0] > 0.9f && mus.Level[2] < 0.01f && mus.GetChildCount() == 3;
        musFight = true;
        mus.Step(0.1f);
        bool waitsForBeat = mus.Wanted == Remiris.Audio.MusicDirector.Mood.Combat && mus.State == Remiris.Audio.MusicDirector.Mood.Calm;
        MusRun(Constants.MusicBeatSeconds + Constants.MusicFadeUp + 0.2f);
        bool musUp = mus.State == Remiris.Audio.MusicDirector.Mood.Combat && mus.Level[2] > 0.95f && mus.Level[0] > 0.2f;   // calm is still fading out
        musFight = false;
        MusRun(Constants.MusicDropHold - 1f);
        bool musHolds = mus.State == Remiris.Audio.MusicDirector.Mood.Combat;
        MusRun(1f + Constants.MusicBeatSeconds + 0.1f);
        bool musStepDown = mus.State == Remiris.Audio.MusicDirector.Mood.Caution;
        MusRun(Constants.MusicDropHold + Constants.MusicBeatSeconds + Constants.MusicFadeDown + 0.3f);
        bool musBack = mus.State == Remiris.Audio.MusicDirector.Mood.Calm && mus.Level[0] > 0.95f && mus.Level[2] < 0.01f;
        Remiris.Story.WorldState.Set("wanted", 1);
        MusRun(Constants.MusicBeatSeconds + 0.1f);
        bool musWanted = mus.State == Remiris.Audio.MusicDirector.Mood.Caution && mus.Why.Contains("wanted");
        Remiris.Story.WorldState.Set("wanted", 0);
        musHeld = true;
        MusRun(Constants.MusicFadeDown + 0.2f);
        bool musScene = mus.Level.All(l => l < 0.01f);
        int musChanges = mus.Changes;
        mus.QueueFree();
        Check(musCalm && waitsForBeat && musUp && musHolds && musStepDown && musBack && musWanted && musScene,
            "m1 adaptive music: three synced stems; a fight brings the combat stem in on the next beat while calm fades out; after the fight it holds about two bars, drops to caution, then to calm; a warrant alone means caution; a story scene silences every stem",
            $"calm={musCalm} beat={waitsForBeat} up={musUp} holds={musHolds} down={musStepDown} back={musBack} wanted={musWanted} scene={musScene} changes={musChanges}", "m1");

        foreach (var w in new[] { warded, warded2, warded3 }) if (IsInstanceValid(w)) w.QueueFree();
        EnemyWard.Enabled = false; EnemyWard.ResetTrial();
        await Frames(2);
        Check(wardsOff && cuts && wrongHolds && answered && full && parryBreaks && freeOnce && wears && pick,
            "m1 wards trial: off by default; a warded foe takes a fifth of the damage, a power that is no answer leaves the ward up, an answering power breaks it, a clean parry breaks wards close by and pays for one cast, the blade wears a ward down, and a foe only gets a ward the player can answer",
            $"off={wardsOff} cuts={cuts} wrong={wrongHolds} answered={answered} ({ward.BrokenBy}) full={full} parry={parryBreaks} free={freeOnce} wears={wears} pick={pick}", "m1");

        // Overtime loss (Oriid card 17:20): when the talk a4_overtime_lost ends with the loss set, the route-end district goes dark once
        StoryFlags.Clear();
        var otErr = new List<string>();
        var otScript = Dialogue.Parse("a4_overtime_lost", "{\"id\":\"a4_overtime_lost\",\"start\":\"a\",\"nodes\":[{\"id\":\"a\",\"who\":\"Saiya\",\"line\":\"Gone.\",\"options\":[{\"text\":\"Go.\",\"set\":[\"ws.overtime_lost=1\"]}]}]}", otErr);
        string otKey = Remiris.Systems.DistrictPrice.StateKey(Remiris.Systems.DistrictPrice.OvertimeEndDistrict);
        string endedId = "";
        void OnEnded(string id) => endedId = id;
        Dialogue.Ended += OnEnded;
        var otRun = new Dialogue.Session(otScript);
        bool otBefore = WorldState.Get(otKey) != "lost";
        otRun.Choose(0);
        Dialogue.Ended -= OnEnded;
        bool otDark = otRun.Done && WorldState.Get(otKey) == "lost" && endedId == "a4_overtime_lost";
        WorldState.Set(otKey, "tense"); otRun = new Dialogue.Session(otScript); otRun.Choose(0);
        bool otOnce = WorldState.Get(otKey) == "tense";
        Check(otErr.Count == 0 && otBefore && otDark && otOnce,
            "m1 Overtime loss: when the talk a4_overtime_lost ends with the loss set, the district at the end of the race route is lost, and ending the talk again changes nothing",
            $"errs={otErr.Count} before={otBefore} dark={otDark} once={otOnce} ended={endedId}", "m1");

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
