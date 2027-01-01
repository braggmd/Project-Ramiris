using System.Collections.Generic;

namespace Remiris.Story;

/// <summary>
/// [DRAFT - Claude] Every name, line and beat in this file was written by Claude on 2026-12-02 after Oriid chose
/// "Yes, marked as drafts" (Claude may draft story and dialogue for Acts 1-5). None of it is canon. Oriid or Luna can
/// replace any string here without touching the campaign code; the keys are what the code reads.
/// Built on the LOCKED frame (offload §2, §4, §6): Prologue + five Acts, the five choke points, Cassius Thorne (Archon,
/// head of the six priests), Wade Merrick (leads the Cult's forces, not a priest), the ending matrix, "spared priests die in the
/// Act 4 seal-break", Beast Tribes as corpse-puppets, Q01 "The Morning After".
/// Writing rule kept (Oriid 11/19): no "X, not Y" lines, no tidy closers, no stock triads; concrete actions.
/// </summary>
public static class StoryDraft
{
    public const string Tag = "[DRAFT - Claude]";

    /// <summary>Chapter titles (direction rethink 12/13; the chapter map is Oriid's card 12/13, the titles are DRAFT).
    /// Ids: before, 1 to 5, after. See <see cref="StoryChapters"/>.</summary>
    public static readonly (string Id, string Title)[] ChapterTitles =
    {
        ("before", "Before"), ("1", "Nobody"), ("2", "Sworn"), ("3", "Pressure"), ("4", "The Open Board"), ("5", "The Break"), ("after", "After"),
    };

    /// <summary>The Cult's seven leaders: Cassius Thorne (canon) and six priests, each a virtue turned inward
    /// (Oriid 12/02, see the vault note Team/Claude/Cult_enemy_bible_v1_OPTION.md). The first five priest names are
    /// Luna's Set A options, the sixth and all titles are DRAFT. Wade Merrick is not a priest and is not in this list.</summary>
    public static readonly (string Id, string Name, string Post, bool Canon)[] Priests =
    {
        ("cassius", "Cassius Thorne", "the Archon", true),
        ("kessel", "Radomir Kessel", "the Shepherd, keeper of the Thrall pens", false),
        ("varn", "Ysolde Varn", "the Almoner of the relief halls", false),
        ("ruhl", "Konstantin Ruhl", "the Reader of stolen Grammar", false),
        ("saur", "Mathilde Saur", "the Chandler, who rations the lamps", false),
        ("ondrak", "Baltasar Ondrák", "the Mender of the Warrenrow digs", false),
    };

    /// <summary>Ids used before v9 M1, mapped to the priest who took over that slot. Old saves keep their progress.</summary>
    public static readonly System.Collections.Generic.Dictionary<string, string> OldPriestIds = new()
    {
        ["veyl"] = "kessel",
        ["orrin"] = "varn",
        ["maud"] = "ondrak",
        ["ilse"] = "saur",
        ["bram"] = "ruhl",
    };

    /// <summary>[DRAFT - Claude] Which power each priest casts in a fight. The second is used once the priest is badly hurt.
    /// Nothing in the vault fixes these yet; swap freely.</summary>
    public static readonly System.Collections.Generic.Dictionary<string, (Remiris.Shared.Polarity First, Remiris.Shared.Polarity Hurt)> PriestPowers = new()
    {
        ["kessel"] = (Remiris.Shared.Polarity.Gravitational, Remiris.Shared.Polarity.Gravitational), // the crook that binds
        ["varn"] = (Remiris.Shared.Polarity.Aqua, Remiris.Shared.Polarity.Thermal),                   // tends her ranks, then spends herself
        ["ruhl"] = (Remiris.Shared.Polarity.Electrostatic, Remiris.Shared.Polarity.Resonant),         // stolen clauses
        ["saur"] = (Remiris.Shared.Polarity.Luminous, Remiris.Shared.Polarity.Luminous),              // the lamps answer to her
        ["ondrak"] = (Remiris.Shared.Polarity.Resonant, Remiris.Shared.Polarity.Aqua),                // the digs, then mending his own
        ["cassius"] = (Remiris.Shared.Polarity.Electrostatic, Remiris.Shared.Polarity.Gravitational), // Draw arrives at the fall
    };

    /// <summary>The seven King's Trials (labyrinths are canon, these trial names are DRAFT).</summary>
    public static readonly string[] Trials =
    {
        "Trial of the Fallen Lamp", "Trial of the Long Stair", "Trial of Still Water", "Trial of the Iron Bell",
        "Trial of the Narrow Road", "Trial of the Crown Root", "Trial of the Last Door",
    };

    /// <summary>What a labyrinth's power looks like before it is taken, for the objective line.</summary>
    public static string LabFind(string lab) => lab switch
    {
        "pyre" => "find the flame", "volt" => "wake the dead pylon", "aqua" => "find the light in the pool",
        _ => "find the power",
    };

    public sealed record Card(string Title, string Body);

    static readonly Dictionary<string, Card> Cards = new()
    {
        // ---------------------------------------------------------------- Act 1: From Witness to Agent
        ["1.1.household.brin"] = new("The Morning After", "Brin Calder hands you a Guard tunic three sizes too big and rolls the sleeves herself. \"Runners eat first. Take these to the posts and come straight back.\""),
        ["1.1.household.pell"] = new("The Morning After", "Lady Pell's clerk sets three sealed letters on the table and a slice of bread on top of them. \"Her ladyship's debts don't wait for a lockdown. Mind the wax.\""),
        ["1.1.household.rook"] = new("The Morning After", "Rook Vane flips a debt chip across the table. It has your name scratched on the back now. \"Three pickups. Don't open them. Don't run.\""),
        ["1.1.household.none"] = new("The Morning After", "The shelter warden shakes you awake before dawn. \"Beds are for workers. Carry these to the gates and you'll eat tonight.\""),
        ["1.1.path_nomad"] = new("The Morning After", "Tovik Reed's camp is a tarp under the crane legs. He points at three caches he hid before the lockdown. \"Bring them in before the Guard finds them.\""),
        ["1.1.objective"] = new("Errands", "Carry three parcels around the Ring. The lights mark each drop."),
        ["1.1.seasons"] = new("Seasons", "The lockdown lifts in spring. Your errands turn into a job, the job into a routine. Five years go by in the Lumen Ring. Your sleeves fit now."),

        ["1.2.intro"] = new("Threads of Power", "Something hums under the plaza at night. Every lamp in the Ring dims toward the centre at the same moment, as if the light were being breathed in. Go and look."),
        ["1.2.objective_core"] = new("Threads of Power", "Reach the light at the centre of the plaza."),
        ["1.2.awaken"] = new("Awakening", "The air folds around your hands. Heat runs one way, cold the other, and for the first time you can feel both. You hold the Ramiri and it holds still for you."),
        ["1.2.objective_fight"] = new("Threads of Power", "Thralls crawled out of the drain grates when the lamps dimmed. Put them down before they reach the bunks."),
        ["1.2.done"] = new("Threads of Power", "The Ring Guard arrives after it is over. A sergeant looks at the scorch marks, then at you, and writes something down."),

        ["1.3.intro"] = new("The Second Cascade", "The horn again, three long notes. Thralls pour out of every cell at once, far more than the Festival. A Warden walks behind them like a herder."),
        ["1.3.objective"] = new("The Second Cascade", "Hold the plaza until the wave breaks, then bring down the Warden."),
        ["1.3.done"] = new("The Second Cascade", "By morning the city counts its dead. Your name is on a Guard list now, on a Vein Court ledger, and on a Cult wall in red chalk."),

        // ---------------------------------------------------------------- Act 2: Pressure
        ["2.1.intro"] = new("Pens on the Crane Line", "Dockhands say a soft-spoken man has been walking animals down to the crane cells at night. He talks to them the whole way. None come back up."),
        ["2.1.objective"] = new("Pens on the Crane Line", "Find the pens at the Veinworks gate and empty them."),
        ["2.1.pens"] = new("Pens on the Crane Line", "The pens are empty and the gate is open. Kessel has gone with his flock. His tally sheets are still pinned to the post: a pen under every cell in the city."),
        ["2.2.intro"] = new("The Assault", "The Beast Tribes come over the Citadel wall at dusk, stitched together from Festival dead. Wade Merrick's banner flies behind them. They want the Spine gate."),
        ["2.2.objective"] = new("The Assault", "Hold the Citadel gate. Don't let the beasts break it."),
        ["2.2.done"] = new("The Assault", "The gate holds. Merrick pulls back without losing a single cultist; he only spent the dead. The Guard calls it a victory anyway."),
        ["2.2.fail"] = new("The Gate Falls", "The beasts reach the gate and it splits. You fall back to the Spine stair and try again."),

        // ---------------------------------------------------------------- Act 3: Open Board
        ["3.intro"] = new("The Open Board", "The cells are open again. Kessel's tally sheets name all five of the Archon's priests, his own name first. Old Guard maps mark seven sealed doors under the city: the King's Trials. Fragments of something older glow in the gutters when you hold the Ramiri. Take them in any order. When you are ready, ring the Citadel bell and the Cult will move."),
        ["3.board"] = new("The Open Board", "Hunt the priests (red lights), run the King's Trials (gold lights), collect Field Grammar fragments (blue sparks). Ring the Citadel bell to start Chapter 5."),
        ["3.priest.kessel"] = new("Radomir Kessel", "Radomir Kessel walks his flock to pens on the Reach edge, by the Veinworks raid-gate. He talks to them the whole way. None come back."),
        ["3.priest.varn"] = new("Ysolde Varn", "Ysolde Varn runs the relief hall under Dustveil. She remembers every name she has fed. Her ledger says what each of them owes the rite."),
        ["3.priest.ondrak"] = new("Baltasar Ondrák", "Baltasar Ondrák keeps a ward under the Warrenrow digs. He calls what he does there mending. The beds are full."),
        ["3.priest.saur"] = new("Mathilde Saur", "Mathilde Saur keeps the lamp accounts for the Crown terraces. One street goes dark each night, by her hand."),
        ["3.priest.ruhl"] = new("Konstantin Ruhl", "Konstantin Ruhl reads stolen Grammar aloud on the Processional and writes down what answers."),
        ["3.priest_down"] = new("Priest Down", "Another face on the Cult wall gets a line through it."),
        ["3.priest_withdraws"] = new("Withdrawing", "{name} breaks off and runs for the cells. The called ones stop where they stand."),
        ["3.priest_spared"] = new("Priest Gone", "You let the priest go. The Archon will find a use for that one."),
        ["companion.returned"] = new("The Oath Holds", "The light folds itself into a shape you know. Kaelin opens her eyes mid-breath, as if she had only blinked. \"You came,\" she says. Behind you the white stone she left is already dust."),
        ["folk.marn_paid"] = new("Old Marn", "You set the coins on her board. She counts them twice and pushes one back. \"For coming when you said.\""),
        ["labyrinth.scripted"] = new("The Labyrinth", "The way down was always here. Someone showed you where to look. Each labyrinth keeps one power, and it gives that power to whoever walks it to the end."),
        ["quest.to_pyre"] = new("The Oven Door", "Ride the Ring line to the west gate, then walk the Crowns road to the Observatory. The iron oven door is warm now."),
        // story lane 12/09: the road west (slice rooms)
        ["slice.rail_ride"] = new("The Ring Line", "The car rattles out along the Ring line, past the last lamps of the city, and stops under the west gate."),
        ["slice.rail_wait"] = new("The Ring Line", "The car is chained to the platform. Nobody rides out west without a reason."),
        ["slice.stacks_hush"] = new("The Archive", "The archivist looks up from the far end of the stacks. You are walked back to the door by the elbow. Whisper, the clerk's boy said."),
        ["slice.rook_bell"] = new("The Dustveil Post", "The cart bell rings. The Guard turns to wave the cart through."),
        ["slice.rook_seen"] = new("The Dustveil Post", "\"You. Away from the box.\" Count the bells, Rook said."),
        ["slice.rook_taken"] = new("The Dustveil Post", "The parcel is under your arm. Don't run. Running looks guilty."),
        ["slice.tovik_follow"] = new("The Old Man", "He takes your arm. He walks slowly, and talks about the Festival as if it were tomorrow."),
        ["slice.tovik_blue"] = new("The Blue Door", "A stranger opens the blue door, looks at the old man, and shakes her head. Not this one."),
        ["slice.roofs_note"] = new("The Roll", "Run the message to the gate post. The street is packed. The runner child went up the Lamplighters' ladder."),
        ["quest.choose_origin"] = new("Equinox Morning", "Where do you wake on the morning of the Festival?"),
        ["quest.choose_door"] = new("The Overflow Shelter", "Four households have room for one more. Whose door do you knock on?"),
        // 12/13 saves lane [DRAFT - Claude]: the two reloads and the boss retreat (Oriid's 12/13 notes and cards)
        ["rewind.remember"] = new("Remember", "You wake with all of it still in you: the names, the doors, what people wanted. The body is younger than what it carries, and some of your strength waits in it to come back."),
        ["rewind.clean"] = new("Clean Load", "That road never happened. What you learned on it went with it."),
        ["boss.retreat"] = new("Stone Again", "{name} has put you in the stone twice now. Stand up and go again, or step back to the door and come back ready. Stepping back leaves a little of what you have learned in the stone you leave behind; bring {name} down and it comes back to you."),
        ["boss.retreat_back"] = new("Step Back", "Walk back to {name} when you are ready."),
        ["boss.statue_back"] = new("The Stone Gives Back", "What you left in the stone comes back to you."),
        ["quest.choose"] = new("Your Choice", "Which way does this go?"),
        ["slice.end_sworn"] = new("Sworn", "The side door shuts behind you without a sound. The city is asleep under the hill, and not one lamp down there knows your name. You are its business now, and it is yours. This is where the slice ends. In New Game the winter comes next."),
        ["slice.end_walked"] = new("Your Own Way", "The back door shuts, and the wall looks as if it never had a door. The city is asleep under the hill. You will look after it your own way, and nobody will be watching how. This is where the slice ends. In New Game the winter comes next."),
        ["slice.end_cold"] = new("Who You House", "The kettle is on. Nobody in the house has asked you anything yet, and you're grateful for it. This is where the slice's second part ends. In New Game the winter goes on from here."),
        ["slice.end_spine"] = new("The Spine Gate", "Snow is already filling the ruts on the road. Up on the wall they have stopped counting, and people are carrying sacks in out of the cold. This is where the slice's second part ends. In New Game the whole city's board opens from here."),
        ["slice.end_causeway"] = new("Half a Roll", "The Guard post steps are cold, and Katrina has gone in. Across the city there is a pond with a tower in it, and a stone worn smooth by somebody who keeps coming back. This is where the slice's second part ends. In New Game the whole city's board opens from here."),
        ["slice.end_drill"] = new("Loose", "On the Crown Terraces a whistle lies on a bench, and for once nobody picks it up. This is where the slice's second part ends. In New Game the whole city's board opens from here."),
        ["slice.end_monastery"] = new("By Appointment", "Saiya walks ahead of you down the north road with the rite in a goat bag. She hasn't turned the crescent pin once since morning. This is where the slice's second part ends. In New Game the whole city's board opens from here."),
        ["slice.end_vaults"] = new("Three Lines", "The stair is quiet behind you, and the Warren key has gone cold in your hand. Three old lines run round in your head like a song somebody taught you as a child. This is where the slice's second part ends. In New Game the whole city's board opens from here."),
        ["slice.end_market"] = new("What a Road Costs", "It starts snowing over Dustveil. Somewhere past the wall a cart is moving again, on a road that was shut this morning. This is where the slice's second part ends. In New Game the way out to the Reach is open now."),
        ["quest.route_end"] = new("End of This Build", "The story so far ends here. More of the Ring is being built."),
        ["labyrinth.power"] = new("A Power Wakes", "The crown mark cools. Something that was shut in the stone is in your hands now."),
        ["3.rabbit_way"] = new("A Rumour of Burrows", "A trader with long ears under her hood leaves a scratched tile on your table and says nothing. The scratches are a map. No one in the Ring has seen this labyrinth."),
        ["5.tomb"] = new("The First King's Tomb", "Below the core a stair runs down into older stone. The last labyrinth has waited here the whole time, and the gate above will not open without what it keeps."),
        ["3.grammar"] = new("Field Grammar", "The fragment unfolds into a line of rules you can almost read. Your Ramiri sits steadier for it."),
        ["3.grammar_goal"] = new("Field Grammar", "Blue sparks on the plaza are Field Grammar: walk into them. The seal at the moon needs {need}% (you have {pct}%)."),   // [DRAFT - Claude] 12/16
        ["3.grammar_short"] = new("Field Grammar", "Field Grammar is {pct}%. Under {need}%, the seal at the moon will not answer you, and the window stays open. The blue sparks on the plaza are still there."),   // [DRAFT - Claude] 12/16
        ["3.lever"] = new("The Citadel Bell", "Ringing the bell tells the city you are ready. The Cult will hear it too. What you left undone will be harder to reach. It is never gone."),

        // ---------------------------------------------------------------- Act 4: The Seal Clock
        ["4.intro"] = new("The Seal Clock", "Cassius Thorne begins the rite. Every action you take before you reach him costs the seal. Each priest still alive feeds it. Each one you spared walks in willing."),
        ["4.objective"] = new("The Seal Clock", "Break through Wade Merrick's line in the plaza."),
        ["4.spared_die"] = new("The Seal Breaks", "The spared priests kneel in a ring around the core. Cassius ends them one by one and the seal cracks with each."),
        ["4.done"] = new("The Seal Breaks", "The plaza has gone quiet. Above the city the moon splits along a line of white light. Something on the other side notices you."),

        // ---------------------------------------------------------------- Act 5: The Celestial Door
        ["5.intro"] = new("The Celestial Door", "Cassius waits at the core with his scarred neck bared to the sky. \"You came to ask it a question. It doesn't hear questions.\""),
        ["5.objective"] = new("The Celestial Door", "Bring down Cassius Thorne at the door."),
        // [DRAFT - Claude] 12/31: the goal lines in the moon prison (CampaignMoon.cs)
        ["5.tower_court"] = new("The island castle", "Speak to whoever is waiting at the tower door."),
        ["5.tower_climb"] = new("The ring tower", "Climb the ring tower."),
        ["5.tower_above"] = new("The ring tower", "The stair is broken here. Jump from piece to piece, up to the ring."),
        ["5.tower_gate"] = new("The ring", "Step up to the ring of white stone."),
        ["5.moon_gate"] = new("The final gate", "Go through the final gate."),
        ["5.moon_wall"] = new("The cold door", "The hall ends in bare stone. Find the way on."),
        ["5.moon_scaffold"] = new("The Cult's scaffold", "Climb the Cult's scaffold to the way out at the top."),
        ["5.moon_ramp"] = new("The long ramp", "Walk up the ramp to the light."),
        ["5.moon_door"] = new("The window room", "The door is open. Go through."),
        ["5.moon_places"] = new("The window room", "Five places wait here for what you have become. Walk to one and act."),
        ["5.moon_none"] = new("The window room", "Nothing in this room knows you this time. The next place you touch will be the end of it, and so will the window if you only stand and watch."),
        // [DRAFT - Claude] design audit 12/16, job 9: the goal line while the Celestial's last two tiers are fought
        // [DRAFT - Claude] design audit 12/16, job 8: the Ring hub's shrine
        ["hub.shrine_rest"] = new("The Ring Shrine", "You sit with your back to the crystal until the ache goes out of you."),
        ["5.celestial_sky"] = new("The Stopped Sky", "Outside time, in the stopped sky. Keep it busy until it drags you both down."),
        ["5.celestial_land"] = new("The Endless Reach", "It has come down with you. Hold until neither of you can win."),

        // ---------------------------------------------------------------- Endings (matrix is canon; the words are DRAFT)
        ["end.best"] = new("Ascension", "You climb into the light the old King left. The Celestial looks at a human who can read its grammar and, for the first time in a thousand years, it has to answer. The Dome brightens over Lucendra."),
        ["end.good"] = new("Sealing", "With the Cult gone and the trials behind you, you close the seal with your own hands. The moon heals to a thin scar. Lucendra wakes to an ordinary morning."),
        ["end.temp"] = new("The Unstable Seal", "The seal closes, but priests still live and their rites still pull at it. The city has years, maybe less. Someone will have to finish this."),
        ["end.bad"] = new("The Celestial Wins", "The light comes down. The core opens. The city does not wake the next day."),
        // endings reached by acting at a place on the false moon (story thread's endings; words are [DRAFT - Claude])
        ["end.iron_seal"] = new("The Iron Seal", "You set them into Cassius's ring and the seal takes them. It holds. The city never learns what it cost, and you never say."),
        ["end.damnation"] = new("The Dark Ring", "You hold the lamp until the last district goes out. The seal drinks the light of a whole city and closes over the dark."),
        ["end.redemption"] = new("The Black Seam", "You walk in with empty hands. The seam closes behind you, and the lamps of the Ring burn a little steadier that night."),
        ["epilogue"] = new("Epilogue", "The houses argue for a month over who should hold the city. In the end they ask you to choose a council. The Ring rebuilds its bunks with real roofs."),
        ["affinity.crown"] = new("Something Settles", "What you practised most has worn a groove in you. The power you lean on leans back."),
        ["retry.down"] = new("You Went Down", "Someone drags you clear and pours water on your face. Get up and try again."),
        ["after.go_back"] = new("Again", "The Festival night, from the beginning. Everyone you lost is alive, and nobody remembers you. You remember everything."),   // [DRAFT - Claude] 12/13 After chapter
        ["credits"] = new("Project Ramiris", "Thank you for playing this draft build. Story text marked [DRAFT - Claude] is a stand-in for Oriid and Luna's writing."),
    };

    /// <summary>[DRAFT - Claude] What rank-and-file cultists say when first hurt. They are idealists (vault: no cultist
    /// surrenders), so every line is a conviction and none is a plea.</summary>
    public static readonly string[] CultistBarks =
    {
        "\"The lamps were bought with our dead.\"",
        "\"The core is a cage. Ask who is in it.\"",
        "\"We kneel to nothing in the Ring.\"",
        "\"The Archon has waited longer than your kings.\"",
        "\"You will thank us when it wakes.\"",
        "\"I was fed by the Almoner. Who fed you?\"",
        "\"Every light you carry was taken from someone.\"",
    };

    /// <summary>[DRAFT - Claude] A cultist who spots the player (or finds a body) shouts it to the others (AI/Squads.cs).
    /// Short, practical, a little afraid.</summary>
    public static readonly string[] CultCallouts =
    {
        "\"There! Here!\"",
        "\"Lamp-bearer! On me!\"",
        "\"Brothers, it's here!\"",
        "\"Over here, quick!\"",
        "\"One of ours is down!\"",
    };

    /// <summary>[DRAFT - Claude] A Warden's call to its pack when it finds prey: a howl, then a word. Wardens despise
    /// humans and say little (Warden_rivals_v1).</summary>
    public static readonly string[] WardenCallouts =
    {
        "(a long howl) \"Prey.\"",
        "(a howl) \"To me. Face it.\"",
        "(a low call) \"Soft thing. There.\"",
    };

    /// <summary>[DRAFT - Claude] What frightened townsfolk cry as they run (Levels/RegionKitPanic.cs).</summary>
    public static readonly string[] PanicCries =
    {
        "\"Fire! Fire!\"",
        "\"Run! They're here!\"",
        "\"Get inside!\"",
        "\"Lamps keep us!\"",
        "\"Someone call the Guard!\"",
    };

    /// <summary>[DRAFT - Claude] Hint ladder step 2, the companion line: a voice near the stuck player. {goal} is the
    /// goal's own label. During the Festival the child has no companion, so these are voices from the crowd.</summary>
    public static readonly string[] HintVoices =
    {
        "A voice from the stalls: \"This way, little one. Make for {goal}.\"",
        "Someone hisses from a doorway: \"Keep low. {goal} is close.\"",
    };

    /// <summary>[DRAFT - Claude] Hint ladder step 3, the journal sketch: a line the journal shows as a child's drawing.</summary>
    public const string HintSketch = "A scrawl in the margin: an arrow, and under it \"{goal}\".";

    // [DRAFT - Claude] 12/29 open streets (Story/CampaignWorld.cs, Levels/StreetDangers.cs): the watch, its locks and the wall.
    public const string WorldOpened = "The watch will let you through to {place} now.";
    public const string WorldLandOpened = "The gate watch has your name. The wall gates will open for you.";
    // 12/30: the story moves the city's clock on to an hour its next talk fixes (Story/CampaignSky.cs)
    public const string HourNight = "The hours go by. Night comes down over the city.";
    public const string HourMorning = "The night goes by. Morning comes up over the city.";
    public const string WatchWarn = "\"That's far enough. Nobody goes into {place} without business there.\"";
    public const string WatchSeen = "\"You there! Stop!\"";
    public const string WatchStruck = "\"Strike the watch, will you? Take them!\"";
    public const string WatchTaken = "The watch puts you down, walks you out and leaves you in the street.";
    public const string WatchCitadelLocked = "Barred and locked. The watch at the road's foot carries the key.";
    public const string WatchWallShut = "The gate is down. Nobody walks out past the wall without the city's leave.";
    public const string WatchKey = "A ring of keys drops from the guard's belt. One fits the Citadel road.";
    // 12/29 stealth and awareness [DRAFT - Claude]
    public const string WatchHint = "They haven't seen you. {crouch} to go quietly: one blow from behind drops the weak ones.";
    public const string WatchUnseen = "they haven't seen you";
    public const string WatchSlip = "fight, or slip past unseen";
    public const string WatchLost = "they've lost you";
    public const string WatchSlipped = "You got past, and nobody is looking for you.";
    public const string SlipMarker = "The way past";
    public const string WorldLandName = "The land past the wall";

    // [DRAFT - Claude] 12/29 the two-hour slice: break-ins (Levels/BreakIn.cs, Story/CampaignBreakIns.cs)
    public const string BreakInBoards = "Hold to work the boards loose (quiet)";
    public const string BreakInGrate = "Hold to lift the grate (quiet)";
    // 12/30 the oath's hall (CampaignOath.cs)
    public const string OathWalkUp = "Walk up the hall to Dame Vale", OathOut = "Leave by the side door, the way you came in", OathOutBack = "Leave by the back door, beside the hearth";
    public const string BreakInEyes = "Crystal lock, {0} of {1} eyes lit. All of them at once will open it.";
    public const string BreakInEyesBuild = "A cast you build yourself could do it (Skills, Foci).";
    public const string BreakInHunted = "Not with them on your heels.";
    // (what each place says is in data/world/break_ins.json, "words")
    public const string BreakInCage = "Hold to lift the cage bar (quiet)";
    // [DRAFT - Claude] 12/30: the jobs (Levels/BreakInRules.cs, Story/CampaignJobs.cs)
    public const string BellRope = "Hold to cut the bell rope (your blade would ring it)";
    public const string BellCut = "The rope comes down in your hands. Nobody rings that bell tonight.";
    public const string BellRunner = "One of them breaks off and runs for the bell!";
    public const string BellStopped = "That one won't reach the bell.";
    public const string BellRung = "The bell rings. A squad is on its way to the front door.";
    public const string BellFooled = "The bell rings, and every head turns. Nobody is looking at you.";
    public const string CoatTake = "Put on the grey coat";
    public const string CoatOn = "One more grey coat. Walk upright and keep away from the foremen, who know every face.";
    public const string CoatSpoilt = "They've seen the face over the coat. It won't work until they lose you.";
    public const string BeastLoose = "The Hulk is out, and it goes for whoever stands closest.";
    public const string BeastSent = "Iron drags somewhere inside. They've opened the kennel.";
    public const string HouseWakes = "The shelf was wired. The bell rings by itself. Get out!";
    public const string HouseSleeps = "The wire on the shelf pulls at a dead rope. Walk out.";
    public static string JobsLeft(int open)
    {
        if (open <= 1) return "Rob the Counting house in Warrenrow. It has nobody left to call on.";
        if (open > 2) return $"Rob the Counting house in Warrenrow. {open - 1} smaller houses still help it. Rob them first, or go now and face them all.";
        return "Rob the Counting house in Warrenrow. " + (!Flag("breakin.weigh_house.done") ? "The weigh-house in the Lumen Ring still answers its bell."
            : !Flag("breakin.dye_yard.done") ? "The dyers' yard still lends it two foremen." : "The beast pens still lend it a Hulk.");
    }
    /// <summary>12/31: the goal line outside a break-in, made from its ways in, so the words and the building can't disagree. Left and right are as seen from the street.</summary>
    public static string WaysIn(System.Collections.Generic.IReadOnlyList<string> ways) => "Find a way in: " + (ways.Count < 2 ? string.Concat(ways) : string.Join(", ", System.Linq.Enumerable.Take(ways, ways.Count - 1)) + ", or " + ways[^1]) + ".";
    public static string WayIn(string id, string where) => id switch
    {
        "front" => "the front", "stairs" => "the front stair", "window" => $"the window {where}", "wall" => $"the wall {where}",
        "roof" => $"the crates up to the roof {where}", "loft" => $"the crates up to the loft {where}", "drain" or "channel" => $"the drain {where}",
        "chute" => $"the chute {where}", "hatch" => $"the boards {where}", "crystal" => $"the crystal lock {where}", "shaft" => "the air shaft on top", _ => id,
    };
    public const string WayBack = "round the back", WayLeft = "on the left", WayRight = "on the right";
    public const string JobOut = "You have it. Get out of there.", JobOutWith = "Bring them out. Stay between them and the keepers.";
    // [DRAFT - Claude] 12/30, Chapter 3: the squad three houses in Dustveil share (Levels/BreakInSquad.cs)
    public const string SquadIn = "The squad is in there.";
    public const string SquadAway = "The squad is at {0}. A bell here would bring them.";
    public const string SquadGone = "There's nobody left to answer the bell.";
    // 12/30 the archive's shelves (ShelfWatch.cs). [DRAFT - Claude]
    public const string ShelfTorch = "One of them has a torch. He's going for the shelves.";
    public const string ShelfLit = "A shelf is burning. You can still beat it out.";
    public const string ShelfBeat = "Hold {use} to beat the fire out", ShelfBeating = "Beating the fire out...";
    public const string ShelfSaved = "Out. The spines are black, the pages aren't.";
    public const string ShelfLost = "A shelf comes down. Still standing: {n}.";
    public const string ShelvesGone = "The last shelf goes. Nobody will read any of it now.";
    public const string ShelvesAll = "Every shelf is standing. Between two ledgers there are pages of Field Grammar nobody had missed.";
    public const string ShelvesSome = "Shelves standing: {n}. There's a page of Field Grammar in what's left.";
    public const string ShelvesFew = "One shelf is standing. The scholar reads the titles that burned out loud, so somebody will have heard them.";

    public const string SquadHeld = "The watch has this street. The squad can't get through.";
    public const string SquadAlready = "The squad is already here, and now it's awake.";
    public const string SquadStopped = "The bell rings. Down the street the watch turns the squad around.";
    public const string SquadNone = "The bell rings, and nobody comes.";
    public const string SquadBeaten = "That was the last of the squad. No bell in Dustveil means anything now.";
    public const string FriendLeft = "Somebody has left a way in open for you.";
    public const string UnwelcomeHere = "Dustveil has been talking about you, and they've put extra men on.";
    public const string BookPinned = "By evening the whole street has read it. The men who stalked Dustveil for him have nobody to pay them now.";
    public const string BookFlame = "Ida sends {0} marks, and two cloaks who'll walk Dustveil after dark from now on.";
    public const string BookSold = "He counts out {0} marks. By nightfall he has hired four men again, and the street has seen you shake his hand.";
    public static string MarketLeft(int open) => "Take the buyer's book. " + (Remiris.Levels.BreakIn.SquadLeft("dust") == 0 ? "The squad is beaten."
        : Remiris.Core.StoryFlags.Has("squad.dust.held." + Remiris.Levels.BreakIn.SquadAt("dust")) ? "The watch is keeping the squad out of his street."
        : $"The squad is at {Remiris.Levels.BreakIn.Get(Remiris.Levels.BreakIn.SquadAt("dust"))?.Name.ToLowerInvariant()}.");
    // [DRAFT - Claude] 12/30, Chapter 3: the hill with the cold door (Levels/BreakInCold.cs)
    public const string BreakInIce = "Hold to chip the ice away (quiet)";
    public const string BrazierSmother = "Hold to smother the coals (quiet)";
    public const string BrazierOut = "The fire goes out, and the cold comes in. One of the keepers won't stand for that.";
    public const string BrazierTipped = "The coals roll up against the ice. It won't last long.";
    public const string BrazierSpilt = "The coals scatter and die on the stone.";
    public const string ColdInside = "Beasts are asleep in the ice. The cold keeps them that way. A chalk ring marks the one that is already the Shepherd's.";
    public const string SleeperWoke = "It's awake, and it remembers who put it in there. Don't be the closest one.";
    public const string SleeperTurned = "The chalked one is awake. It walks past the keepers as if they weren't there.";
    public const string SleeperDown = "The frost takes hold. It folds up where it stands and goes back to sleep.";
    // 12/30: the Preview Chamber (Levels/CrucibleChamber.cs)
    public const string ChamberGoal = "Get through the far door", ChamberCount = "{0} of {1} vents shut";
    public static string ChamberSign(Remiris.Levels.CrucibleChamber.Sign s) => s switch { Remiris.Levels.CrucibleChamber.Sign.Warm => "WARM", Remiris.Levels.CrucibleChamber.Sign.Cold => "COLD", Remiris.Levels.CrucibleChamber.Sign.Push => "PUSH", _ => "PULL" };
    public const string ChamberCarry = "Your hands are holding {0} ({1})", ChamberGive = "Give it {0}";
    public const string ChamberFlood = "Water comes in with them, under every open vent.";
    public const string ChamberDeep = "The posts agree, but the water is leaning on the door. Shut more vents and it will drop.";
    public const string ChamberSame = "The same thing twice. Both posts go dark.";
    public const string ChamberNothing = "The vent takes it and doesn't care. That isn't its pair.";
    public const string ChamberBurst = "Opposites open. The vent blows wide and throws everything near it across the floor.";
    public const string ChamberLast = "Three shut. Something heavy is walking up the last one.";
    public const string ChamberSealed = "All four shut. Whatever was walking up that vent knocks twice on the lid and goes home.";
    public const string ChamberWarden = "A Warden steps out of the last vent and looks at the plates as if you had left a mess.";
    public const string ChamberFaded = "The charge runs out of your fingers.";
    public const string ChamberOpen = "Two opposites on the posts, and the far door folds back.";
    public static string ChamberShut(int left) => $"The same thing twice, and the lid slams down. {left} still open.";
    public static string ChamberPost(Remiris.Levels.CrucibleChamber.Sign s) => $"The post holds {ChamberSign(s).ToLowerInvariant()}. The other one is waiting for its opposite.";
    // 12/31: the chandlers' porter (Levels/PorterLane.cs)
    public const string PorterGoal = "Follow the chandlers' porter home without being seen";
    public const string PorterBegin = "The last shop on the chandlers' row is shutting. A porter comes out of the back with a crate, and you know that smell.";
    public const string PorterLamp = "He rests the crate on his knee under the lamp. In a moment he'll look back. Get low behind something.";
    public const string PorterHeard = "He heard that. He's turning round.";
    public const string PorterFar = "He's getting away from you.";
    public const string PorterSpotted = "He drops the crate and whistles. A door opens further up the lane.";
    public const string PorterSecond = "Another door opens, and two more come out of that one.";
    public const string PorterTaken = "He goes down before he can whistle. The crate has a yard's mark chalked on its lid, so you know where he was taking it. They'll be one short tonight.";
    public const string PorterKnock = "He knocks twice, waits, and knocks once more. The gate opens and he goes in. A little later two men come out with an empty handcart, going back for the rest. That's two fewer inside.";
    public const string PorterBeaten = "The crate has a yard's mark chalked on its lid. You'd have found it sooner or later. But somebody will have heard that whistle.";
    public const string PorterLost = "The lane is empty. You go from gate to gate until one of them smells right, and it takes you half the night.";
    // 12/31: the cart on the fifth street (Levels/FifthCart.cs)
    public const string CartGoal = "Stop the cart before it reaches the grate";
    public const string CartBegin = "This is the fifth street on the list, and the cart is already rolling. Two carters pull it. Two men with hooks walk beside it and look behind them now and then.";
    public const string CartBeginMore = "This is the fifth street on the list, and the cart is already rolling. They've missed their book. Three men with hooks walk beside it tonight.";
    public const string CartBeginFew = "This is the fifth street on the list, and the cart is already rolling. Half its guard went to the Guard's own yard, because the book said so. One man with a hook is left.";
    public const string CartPin = "Pull the wheel pin";
    public const string CartPinOut = "The pin comes out in your hand. The wheel rolls on by itself, and the cart sits down in the road.";
    public const string CartFire = "The crates catch. The same sweet smoke comes rolling off them, and nobody wants to be standing in it.";
    public const string CartQuiet = "He goes down without a word. Somebody is going to miss him soon.";
    public const string CartMissedHim = "Somebody looks round for him, and finds the street one man short.";
    public const string CartCarter = "The shafts drop, and everybody looks round.";
    public const string CartSeen = "They've seen you.";
    public const string CartMore = "Two more come running up from the grate.";
    public const string CartGoesBack = "One of the carters has gone back to the shafts. The cart is moving again.";
    public const string CartGhost = "By the time they've found the wheel, you're two streets away with the pin in your pocket. That grate will stay shut.";
    public const string CartWon = "The cart stands in the middle of the road with nobody left to pull it. That grate will stay shut.";
    public const string CartReached = "The crates go down through the grate one after the other, and the men scatter. You know which street it was. That's all you have.";
    // 12/31: Overtime on the outskirts road (Levels/OutskirtsRace.cs)
    public static readonly string[] OtGoal = { "Stop him at the steading. Windows still lit: {0}", "Stop him at the Clans' camp. Windows still lit: {0}", "Stop him in the village. Windows still lit: {0}" };
    public const string OtMount = "Get on";
    public const string OtBegin = "Out past the last milestone a window goes dark, and then the one after it.";
    public const string OtRide = "The bike lifts under you and pulls at the road. Rhen's lantern is already moving.";
    public const string OtPack = "Something low breaks out of the hedge and runs with you.";
    public const string OtLean = "You lean on it before it can spring, and it goes under the hedge.";
    public const string OtMissed = "It springs at the place where you were going to be, and rolls away behind you.";
    public const string OtCaught = "It lands on the hull with all its weight. The keel drags, and then it slides off.";
    public const string OtOutrun = "The last of them drops back, and the road is yours.";
    public const string OtRiver = "They stop dead at the water, then turn and run for the bridge.";
    public const string OtIced = "The river goes white from bank to bank.";
    public const string OtSlip = "They come straight out onto the ice, and their feet go four different ways.";
    public const string OtLine = "Up ahead a Binder draws a green line across half of the road.";
    public const string OtWard = "The ward round him dims where you hit it. It's filling again already.";
    public const string CassiusHurt = "The cut you gave him has not closed. He keeps that side turned away.";
    public const string OtStep = "What he took from the farms is still in him. The air bends round his blade.";
    public const string OtShared = "The thralls round him jerk with the blow and he hardly moves. They've seen you now, though, and they come after the bike.";
    public const string OtThrust = "He sets one foot back and looks along the blade at you.";
    public static readonly string[] OtHurry = { "Two windows left at the steading.", "Two lights left in the camp.", "Two windows left in the village." };
    public static readonly string[] OtSaved = { "He reels back off the earth, and the grey drains out of the yard. In the house a dog starts to bark.", "The grey runs back toward him and he lets go of it. Somebody lifts a tent flap and looks out.", "His hand comes off the ground. All round the square people open their shutters." };
    public static readonly string[] OtLost = { "The last window goes dark. The steading is very quiet.", "The last lantern goes out in the camp. Nobody comes to see why.", "The last window goes dark, and nothing in the village moves." };

    // 12/31: the Cult's scaffold (Levels/CultScaffold.cs)
    public const string ScafGoal = "Climb to the door at the top of the scaffold";
    public const string ScafCut = "Cut the lashing", ScafOpen = "Open the door", ScafHeels = "They're too close to turn your back on";
    public const string ScafBegin = "Black iron and timber climb one side of a wall that has no seam in it. All of it hangs on rope.";
    public const string ScafFell = "The lashing parts. One edge of the deck comes down like a lid, and everything on it comes down too.";
    public const string ScafFellEmpty = "The lashing parts and one edge of the deck comes down with a crash. What's left is a slope.";
    public const string ScafNames = "Names are cut into the stone here, one under another. Somebody kept count of who had come to work on the door.";
    public const string ScafDoor = "There are tool marks all over the door. It opens for you like any other.";

    // 12/31: the gallery over the core (Levels/CoreRing.cs)
    public const string CRingGoal = "Cut the priests' lines, or leave them burning · {0} still feeding the core", CRingGoalHulks = "Deal with the Hulks, or slip out", CRingGoalLeave = "Go back up the stair";
    public const string CRingUseLine = "Cut {0}'s line", CRingUseCrystal = "Strike the crystal", CRingLeave = "Go back up", CRingLeaveSome = "Go back up and leave {0} of them burning";
    public const string CRingBegin = "Green light runs out from under the doors, over the rail, and down. Behind each lit door somebody is praying out loud.";
    public const string CRingEmpty = "Five doors, all of them dark. Only the Hulks still walk round the shaft, the way somebody told them to.";
    public const string CRingBack = "The gallery is quiet. The doors that were lit are lit still.";
    public const string CRingSeen = "The Hulk stops in the middle of a step. It has seen you.", CRingBurst = "The crystal goes off like a dropped window, and the Hulk sits down hard.";
    public const string CRingCutHulks = "The line snaps and the praying stops. All round the ring heavy feet turn and come your way.", CRingCut = "The line snaps. Behind the door the praying stops, and a bolt slides back.";
    public const string CRingDown = "One line fewer. The light in the shaft has sunk a little.", CRingLast = "The last line is out. Down in the shaft something draws a breath, and doesn't get as much of it as it wanted.";

    // 12/31: the district gates (Levels/DistrictGate.cs)
    // 12/31: what each of the last fight's moves asks, said the first time it comes (Story/CampaignFinale.cs)
    public static string CelestialHint(string kind) => kind switch
    {
        "sin_orbs" => "Seven lights come at you, one after another. Each goes out when you cast the power of its own colour.",
        "horizon_fold" => "The sky is folding shut. Get onto one of the stopped birds, or the cloud.",
        "sky_tear" => "A white crack runs across the air. Be somewhere else when it opens.",
        "mirror_flight" => "Something wears your shape and goes where you have just been. Keep moving, and don't go back.",
        _ => "",
    };
    public const string DGateHome = "Go back in through the gate";
    // 12/31: the three things that fit the iron ring (Levels/TokenPiece.cs)
    public static string TokenTake(string item) => item switch
    {
        Remiris.Levels.TokenPiece.Seal => "Take the Council's seal", Remiris.Levels.TokenPiece.Signet => "Take the ring from the empty place", _ => "Take the fallen officers' badges",
    };
    public static string TokenTaken(string item) => item switch
    {
        Remiris.Levels.TokenPiece.Seal => "There is a thumb print in the wax, forty years old. Whoever locked this stair for the Council never came back for it.",
        Remiris.Levels.TokenPiece.Signet => "Nobody stops you. A dozen helmets turn a little, and turn back.",
        _ => "Six badges, and a name scratched on the back of each. They weigh more than they look.",
    };
    public const string DGateGoal = "Keep the beasts off the gate · {0} in the hundred left of it", DGateGoalLost = "The gate is gone. Finish it";
    public const string DGateLake = "The lake has come up over the planks. Above them hangs the lamp cable that feeds the whole shore, and it is live.";
    public const string DGateMountains = "Nobody at this gate speaks above a whisper. All winter's snow is sitting on the shelf over the pass.";
    public const string DGatePlains = "It hasn't rained on this side for a month. A red flag cracks over the dry grass, and every so often it swings round.";
    public const string DGateRiver = "The bridge to this gate hangs on two ropes. Somebody has tied both of them to one iron pin.";
    public const string DGateCome = "They come up the lane with their heads down. They want the gate and nothing else.", DGateLast = "The last of them come together.";
    public const string DGatePaviser = "A great shield fills the pass, and behind it somebody is walking.", DGateHerald = "Down the lane a horn sounds. Whatever drove the herd here has come to see why it stopped.", DGateHulk = "The planks groan. The thing on them has a claw as long as a door.";
    public const string DGateUseLake = "Let the cable down", DGateUseMountains = "Strike the gong", DGateUsePlains = "Kick the fire into the grass", DGateUseRiver = "Pull the pin", DGateWinding = "The winch is still winding the cable up";
    public const string DGateCable = "The cable comes down, and the wet planks turn white from edge to edge.";
    public const string DGateGong = "The sound goes up the pass and stays there. Then the whole shelf lets go.";
    public const string DGateFire = "The wind takes it down the lane with a roar.", DGateFireHome = "The wind is wrong. The fire runs across the grass and up against the gate.";
    public const string DGateRopes = "Both ropes go at once. The bridge folds in the middle and drops into the river.";
    public const string DGateWindTurns = "The flag swings round. The wind has changed.";
    public const string DGateHit = "The gate jumps on its hinges.", DGateBroke = "The gate goes over backward. Behind it people run, and the beasts turn round to look at you.";
    public const string DGateHeld = "The gate held. Somebody on the wall starts to laugh and can't stop.", DGateLost = "The lane is quiet. Behind the broken gate the lamps go out, one street after another.";

    // 12/31: the first bell in the castle yard (Levels/CastleYard.cs)
    public const string YardGoal = "Hold the castle yard with the Flame", YardGoalWarden = "Bring down the Warden";
    public const string YardTake = "Take up the standard", YardPlant = "Plant the standard", YardPlantWay = "Plant it here and hold this way";
    public const string YardBegin = "The Flame wait in the open yard, three to a standard. The singing comes up through the stones, and the fires lean away from it.";
    public const string YardFirst = "Somewhere under the city a bell counts one. At the gate the fires sink and go green.";
    public const string YardNext = "The bell counts again, and more of the fires go green.", YardLast = "The bell again. The Rabbit Folk said it would get faster.";
    public const string YardHeld = "Three knights step into the gap and lock their shoulders. Nothing small is coming through that.";
    public const string YardShut = "The hunters pull up short. They came for a yard full of people, and there is a wall of lit plate in the way.";
    public const string YardRound = "They give up on the shut way and run off along the wall outside. Somewhere else the fires are sinking.";
    public const string YardCutOff = "The way they came in by is shut behind them. The hunters stop and turn to look for it.";
    public const string YardWarden = "The bell doesn't stop this time. A Warden is coming in by the way that nobody holds.";
    public const string YardThrown = "He takes the standard by the pole and throws it down, and the knights go down with it.";
    public const string YardEnd = "The ringing stops. Dame Ysra Vale counts her people, gets to the same number twice, and lets her breath go.";
    public const string YardEndShut = "The ringing stops. Not one hunter set foot in the yard. Dame Ysra Vale looks at the clean stones and says nothing for a while.";

    // 12/31: the infected street (Levels/InfectedStreet.cs)
    public const string SickGoal = "Shut the drains and stop the lines · {0} of {1} drains shut", SickGoalClear = "Get everybody out, then light the street · {0} still inside", SickGoalHessa = "Hessa, the Widow", SickGoalLast = "Stop the last line";
    public const string SickCover = "Push the cover over the drain", SickKnock = "Knock, and tell them to run", SickLight = "Light the street", SickNotYet = "There are still people in the houses";
    public const string SickBegin = "Light shows behind the shutters. Between the houses a Warden is walking to somebody's door.";
    public const string SickBeginClear = "Light shows behind the shutters. A fire basket burns at the canal end, and the pitch is already down.";
    public const string SickBeginBurn = "The street is burning from end to end. Hessa stands by the core and watches it.";
    public const string SickOut = "The door opens before he knocks twice. They come out in their nightclothes and walk behind him, one after another, toward the core.";
    public const string SickStood = "He stops in front of you, and the line stops with him. Behind him people wake up and run.";
    public const string SickBroke = "The Warden turns round. The people behind him blink at the street, and then they run.";
    public const string SickLost = "They walk into the grey without slowing down, and they don't come out of it.";
    public const string SickShut = "The stone grinds across and drops into place. The grey along the gutter starts to dry.";
    public const string SickHeard = "The stone grinds across the drain, and heads come up all along the street.";
    public const string SickIced = "The drain chokes on ice without a sound. It won't hold for long.";
    public const string SickNoPull = "Nothing pulls at the doors any more. The hunters sniff at the dry gutter and slip away over the roofs. The Warden stays.";
    public const string SickEmpty = "The last light goes out behind the last shutter. The houses are empty.";
    public const string SickLit = "The pitch takes. Fire runs down both gutters toward the core.", SickBurnt = "The fire has reached the last drain. Nothing is coming up through that.";
    public const string SickChild = "A child sits on a doorstep with both hands on their knees. The line has gone right past, and nobody reached for them.";
    public const string SickHorn = "Something climbs out of every open drain.", SickNobody = "The horn goes out over the roofs. Nobody comes.";
    public const string SickHessaDown = "The horn lies where she dropped it, and grey stone closes over her hand.";
    public const string SickEnd = "It takes the rest of the night. By dawn the street is grey and quiet and alive.";
    public const string SickEndNone = "It takes the rest of the night. By dawn the street is clean, and every door in it stands open.";
    public const string SickEndClear = "The last family is over the canal when the last roof falls in.";
    public const string SickEndBurn = "It was quick. The infection stopped at the firebreak. So did everything else.";

    // 12/31: the plaza door (Levels/PlazaDoor.cs)
    public const string DoorGoal = "Hold the plaza door and break Wade's line", DoorGoalWade = "Walk out to Wade", DoorGoalDuel = "Wade Merrick";
    public const string DoorPull = "Pull the bar", DoorBeat = "Beat the drum";
    public const string DoorBegin = "Shields grate against the other side of the door. The people who came to hold it have their shoulders to the wood.";
    public const string DoorFist = "Across the plaza Wade lifts his fist. The drum answers him, and the whole row leans back to throw itself at the door.";
    public const string DoorFell = "The bar comes out on the beat. The front row had all its weight on that door, and now there is no door.";
    public const string DoorWalked = "The door swings in and nobody was leaning on it. They walk through with their shields up.";
    public const string DoorShut = "The leaves swing shut and the bar drops back in. Out in the plaza the next row moves up.";
    public const string DoorBurst = "The bar snaps.", DoorNext = "The next row has seen that the door is still open.";
    public const string DoorTied = "Somebody who came to hold the door kneels on a soldier's back and pulls a rope tight.";
    public const string DoorFront = "From the front there is nothing to hit but shield.", DoorTurn = "They never looked back. They do now, and that row lets go of the door.";
    public const string DoorNoDrum = "The sticks fall. The line waits for a beat that doesn't come.";
    public const string DoorYourDrum = "You hit it once, hard. The whole line leans. They never look to see who is playing. Wade does, and he doesn't make a sound.";
    public const string DoorHulk = "With nobody left to lean, the drum calls the Hulk. It puts its head down.", DoorHulkShut = "The whole wall shakes. The bar is still there, most of it.";
    public const string DoorTrough = "It runs in through the open door, across the yard, and into the horse trough.";
    public const string DoorBroken = "The plaza is quiet. Wade is still standing where he stood, with his hand on his sword.";
    public const string DoorRing = "He lifts a fist. What is left of his line lets go of everything else and locks shields round the two of you.", DoorAlone = "He lifts a fist, and nobody answers. He looks at the empty stones for a moment, and then at you.";

    // 12/31: the causeway (Levels/Causeway.cs)
    public const string CauseGoal = "Get across the causeway to the ring tower", CauseSeek = "Look at the stone seat inside the gate";
    public const string CauseTurnOut = "Turn the wheel: empty the pond", CauseTurnIn = "Turn the wheel: fill the pond", CauseLook = "Look closer";
    public const string CauseBegin = "A Paviser stands in the gate with his shield grounded. The Hulk in front of him walks out over the old timber span, and the timber complains.";
    public const string CauseOrder = "The Paviser knocks twice on his shield. The Hulk lowers its head.";
    public const string CauseSpan = "The span carried it walking. It doesn't carry it running. The Paviser lowers his shield to look.";
    public const string CauseHeld = "It goes over the edge, and the mud under the water takes hold of its legs.";
    public const string CauseOut = "With no water to hold it, the Hulk walks up out of the pond.";
    public const string CauseEmpty = "The last of the water runs out through the sluice. The bed is mud and old stones, and you could walk on it.", CauseFull = "The sluice drops, and the pond comes back up to where it was.";
    public const string CauseLostYou = "He has lost you. He turns his shield back to the road, because that's what he was told to guard.";
    public const string CauseFront = "He's all shield from the road.";
    public const string CauseVolt = "It runs out white across the whole pond.";
    public const string CauseWon = "The gate is open, and nobody is left to give orders at it.";

    // 12/31: the drill yard (Levels/DrillYard.cs)
    public const string DrillGoal = "Get the better of the captain's line", DrillGoalCoat = "Stand between the line and the cadet", DrillCount = "{0} still standing";
    public const string DrillTake = "Take the whistle", DrillCallHold = "Whistle: fall in", DrillCallMarch = "Whistle: march";
    public const string DrillBegin = "The whistle goes once, and four soldiers close up until their shields touch.";
    public const string DrillMutiny = "\"Line. That coat.\" The shields come round and point at the cadet.";
    public const string DrillCalledHold = "One blast. They fall in, facing where you're standing.", DrillCalledMarch = "Two blasts. The line walks straight ahead, and it isn't going to stop.", DrillCallLoose = "\"Loose!\" The line breaks up, and they come at you each in their own way.";
    public const string DrillCallCoat = "One blast. They fall in, facing the cadet.";
    public const string DrillFront = "From the front it's all shield. They haven't been told to look behind them.";
    public const string DrillWary = "The rest have looked down at the two in the water. They stop at the edge now.";
    public const string DrillDitch = "The line reached the ditch before it reached another order.";
    public const string DrillFoul = "\"Powers! In my yard!\" There are no more calls. They all come at once.";
    public const string DrillTaken = "The whistle comes off the captain's belt. It's warm. The line looks at it, and then at you.";
    public const string DrillYourHold = "One blast. They fall in for you as neatly as they did for the captain.", DrillYourMarch = "Two blasts, and off they go.";
    public const string DrillNoCall = "No new order comes. After a while they remember they can fight on their own.";
    public const string DrillWon = "The last of them walks to the bench. The captain hasn't blown the whistle in a while.", DrillMutinyWon = "Nobody is left in the line. The captain looks at the bench, and nobody on it looks back.";
    public const string DrillLost = "You're on one knee, and the whistle goes. \"Again,\" says the captain.";
    public const string DrillCoat = "A shield takes the cadet in the chest and a hand takes the coat.";

    // 12/31: the night at the monastery (Levels/Monastery.cs)
    public const string MonGoal = "Keep the rite on its shelf until the Cult is done", MonCount = "{0} of {1} pages left";
    public const string MonLampOut = "Put the lamp out", MonLampOn = "Light the lamp", MonRing = "Ring the bell", MonBar = "Bar the door", MonUnbar = "Lift the bar";
    public const string MonBegin = "It's nearly dark. They will walk to whatever lamp is burning, and the rite is lying under one.";
    public const string MonWave1 = "Shapes come in through the gate, in no hurry. Every head turns to the nearest light.";
    public const string MonWave2 = "More of them, and the ground shakes a little. One of these is a Hulk.";
    public const string MonWave3 = "The last of them come in behind a Warden. He isn't looking at the lamps. He's looking at the dark.";
    public const string MonLure = "They crowd round the lamp and look for somebody under it. In a moment they'll put it out and go on.";
    public const string MonBell = "The bell rolls round the yard, and everything with ears comes to stand under it.";
    public const string MonWardenBell = "The bell rolls round the yard. The Warden stops, and turns, and comes to answer it himself.";
    public const string MonWardenFooled = "The Warden walks straight to the lamp you put out.";
    public const string MonBarBlocked = "Something is standing in the doorway.";
    public const string MonBarFew = "The bar drops. They push at the door, slowly, and it holds.", MonBarMany = "The bar drops, and the door jumps against it. That's more weight than it was made for.";
    public const string MonBarBreaks = "The bar splits down its length and the hall door comes open.";
    public const string MonFire = "The straw takes, and the whole planks hall goes up from the floor.", MonBurnt = "The roof beams of the planks hall come down. The fire is over, and so is the hall.";
    public const string MonIceGroans = "The ice groans. It has a number in mind.";
    public const string MonIce = "The ice lets go. Gone under: {0}. The water is already skinning over.", MonIceYou = "The ice lets go under you. It's very cold and very quick.";
    public const string MonPagesGo = "They've found the shelf. A page of the rite goes into the snow.", MonPagesFew = "Four pages left on the shelf.";
    public const string MonStripped = "The shelf is bare. This isn't how the night went. Try it again.";
    public const string MonDawn = "The yard is quiet, and there's a grey line over the wall.", MonDawnShut = "The yard is quiet. Behind the barred door they've stopped pushing. The monks will sit on it until the Guard comes.";

    // 12/30: the vault stair (Levels/VaultStair.cs, VaultStairRooms.cs)
    public const string VaultGoal = "Read the three vaults", VaultCount = "{0} of {1} lines read", VaultLeave = "Every line is read. Go back up the stair";
    public const string VaultPlaque = "ONE KEY.\nEVERY LOCK HOLDS TWO DOORS.";
    public static string VaultName(Remiris.Levels.VaultStair.Kind k) => k switch { Remiris.Levels.VaultStair.Kind.Veil => "WHISPERING VEIL\nMind the voices. They mean well.", Remiris.Levels.VaultStair.Kind.Sunscar => "SUNSCAR DEPTHS\nWater is rationed. So is time.", _ => "ABYSSAL MIRE\nDo not wade after dark." };
    public static string VaultShort(Remiris.Levels.VaultStair.Kind k) => k switch { Remiris.Levels.VaultStair.Kind.Veil => "Whispering Veil", Remiris.Levels.VaultStair.Kind.Sunscar => "Sunscar Depths", _ => "Abyssal Mire" };
    public const string VaultTurnOpen = "Turn the key", VaultTurnShut = "Turn the key back";
    public const string VaultKeyBusy = "The key is still in the door of the {0}. Turn it back first and take it with you.";
    public const string VaultPair = "The vault opens, and across the hall a cell with the same lamp opens with it. Something in there is waking up. Both doors hang on the one lock.";
    public const string VaultPairAgain = "The vault opens, and so does the cell that shares its lamp.";
    public const string VaultShutIn = "The key turns back and both doors drop. Whatever is behind them stays there.";
    public const string VaultBlocked = "Something is standing in the doorway.";
    static readonly string[,] VeilHalves = { { "WHAT IS WET", "CARRIES THE SPARK" }, { "WHAT IS DRY", "FEEDS THE FIRE" }, { "WHAT IS FROZEN", "BREAKS IN ONE BLOW" } };
    public static string VeilHalf(int line, int half) => VeilHalves[line, half];
    static string Whole(int line) { string t = $"{VeilHalves[line, 0]} {VeilHalves[line, 1]}".ToLowerInvariant(); return char.ToUpperInvariant(t[0]) + t[1..]; }
    public static string VeilLine(int line, int left) => $"\"{Whole(line)}.\" Both curtains come down. {(left == 1 ? "One line" : left + " lines")} left.";
    public const string VeilWarden = "The roost opens and a Warden climbs down out of it. He has to push through the curtains to reach you, and they whisper for him too.";
    public const string SunMirror = "Swing the mirror", SunBurns = "The light burns where it stands. The letters only show while it is on them, so read them from the edge.";
    public static string SunLetter(int left) => $"The glass gives up a letter and keeps it lit. {left} still dark.";
    public static string MireLetter(int left) => $"Your feet have read it, and the stone under the water stays bright. {left} still dark.";
    public const string VeilRule = "The curtain whispers, and everything asleep under the roost flies to the sound.";
    public const string MireRule = "Things under the water turn when you walk, and the tall ones on the bank turn when you stop.";
    // 12/30: the road below the Spine gate (Levels/SpineRoad.cs)
    public const string SpineGoal = "Get the carts through the gate", SpineCount = "{0} in, {1} on the road", SpineInside = "That was the last cart. Get inside the gate";
    public const string SpineBell = "A bell rings down the road, slow and even. Every beast that can hear it turns towards the carts.";
    public const string SpineHulk = "The bell stops, and the Hulk's chain goes slack. It turns on whatever is nearest.";
    public const string SpineCartLost = "A cart goes over. The people beside it are stone before they hit the snow.";
    public const string SpineLastIn = "Nobody else is coming up the road. The people at the winch are waiting for you.";
    public const string SpineThaw = "Beat the ice off the winch", SpineDrop = "Drop the gate", SpineDropEarly = "Drop the gate on the carts still outside";
    public const string SpineProp = "Knock the prop out from under the snow", SpineSnow = "The prop goes, and the whole shelf over the narrows starts to move.";
    public const string SpineFodder = "Cut the fodder open", SpineFodderOpen = "Hay spills across the snow. Any beast that can't hear the bell lifts its head.";
    public static string SpineCartIn(int n, int all) => n == all ? "The last cart rolls in under the gate. Every one of them made it." : n == 1 ? "The first cart rolls in under the gate." : $"Another cart rolls in under the gate. That makes {n}.";
    public const string ColdWade = "Wade is standing on top of the hill. He looks at who you have with you, and then he turns his back so he won't have seen it.";
    public static string ColdLeft(int open) => "Go past the Veinworks to the hill with the cold door, and get them out.";
    public static string ColdWon => (Flag("origin.family") ? "Your parent" : "The one who raised you")
        + " doesn't let go of your sleeve until the streets start. Up on the hill a big man in black plate watches you both leave. He could have stopped you.";
    static bool Flag(string f) => Remiris.Core.StoryFlags.Has(f);

    public static string JobWon(string id) => id switch
    {
        "cold_pens" => ColdWon,
        "horn_loft" => "{n} marks, and sixty pairs of horns with the Clans' marks still burned into them. Somebody out in the Reach will want those back.",
        "toll_house" => "{n} marks and the road seals. The map with them shows which stones on the north road are still safe to pass.",
        "buyers_rooms" => "{n} marks and the buyer's book. Every horn in it stands next to the name of a road.",
        "weigh_house" => "{n} marks in the toll box. The bell squad was paid from it, so no bell brings them now.",
        "dye_yard" => "{n} marks of wages. The foremen who know every face won't work for nothing.",
        "pens" => "{n} marks, and the crew has lost its beast trade. No more Hulks for hire in Warrenrow.",
        "tally_house" => "{n} marks and the whole Tally: every debt the Almoner's people hold over Warrenrow. It burns well.",
        _ => "{n} marks.",
    };

    // [DRAFT - Claude] 12/30: the street duels (Levels/StreetDuels.cs)
    public static string DuelCall(string id) => id == "arkwright" ? "Call them both out" : "Call them out";
    public static string DuelMeet(string id) => id switch
    {
        "hale" => "Corrin Hale's corner. Quick hands, people say, and quicker the moment you miss.",
        "bassett" => "That's Old Bassett, who has broken more guards than the watch has.",
        _ => "The Arkwright twins. Nobody has ever fought just the one.",
    };
    public static string DuelOpen(string id) => id switch
    {
        "hale" => "Hale: \"Give us room. Nobody touches this one but me.\"",
        "bassett" => "Bassett: \"Put your guard up, then. Let's see how long it lasts.\"",
        _ => "The twins: \"Both of us, then. You were warned.\"",
    };
    public const string DuelSlip = "\"Mind where you swing! Your quarrel's over there.\"";
    public const string DuelBroken = "\"Dirty blade! All of you, in!\"";
    public const string DuelVoid = "You walked off. They're laughing, and nothing is settled.";
    public const string DuelWon = "The crew picks its fighter up and pays what was bet: {n} marks.";
    public const string DuelMastered = "Word goes round. The crews of the Ring and Warrenrow will step out of your way from now on.";


    /// <summary>After the soup hall: the way to the first block the player can rebuild.</summary>
    public const string TallowLaneNear = "Black root shines at the end of the next street. Tallow Lane, where nothing gets mended.";

    /// <summary>Boss barks at phase 2 and phase 3 (shown as a subtitle over the fight). DRAFT.</summary>
    public static readonly Dictionary<string, (string, string)> Barks = new()
    {
        ["warden"] = ("The Warden plants its spear and howls. The pack answers.", "The Warden drops to all fours and charges."),
        ["kessel"] = ("Kessel whistles twice. The pens answer.", "Kessel: \"Go on, then. I only hold the gate.\""),
        ["varn"] = ("Varn: \"I fed you once. You sat at that table.\"", "Varn pulls the ledger to her chest and steps into the fire."),
        ["ruhl"] = ("Ruhl turns a page and reads your own cast back at you.", "Ruhl: \"Cited. Read it again.\""),
        ["saur"] = ("Saur: \"The city cannot afford you.\" Half the lamps go out.", "Saur snuffs the last lamp with her fingers."),
        ["ondrak"] = ("Ondrák: \"Hold still. This will help.\"", "Ondrák opens the ward doors. The beds empty."),
        ["merrick"] = ("Merrick raises a fist. The line closes up.", "Merrick tosses his helmet away and comes for you himself."),
        ["cassius"] = ("Cassius: \"It is listening now. Can you feel it?\"", "Cassius bares the scars on his neck. The moon light bends toward him."),
    };

    // ------------------------------------------------------------------ overrides (edit text without compiling)
    public const string OverridePath = "res://data/story/overrides.json";
    public const string UserOverridePath = "user://story_overrides.json";
    static readonly Dictionary<string, Card> CardOverrides = new();
    static readonly Dictionary<string, (string, string)> BarkOverrides = new();
    static bool _overridesLoaded;
    public static int OverrideCount { get { Ensure(); return CardOverrides.Count + BarkOverrides.Count; } }

    static void Ensure() { if (!_overridesLoaded) LoadOverrides(); }

    /// <summary>Read both override files (the shipped one, then the player's own, which wins). Returns problems in plain words.
    /// File shape: { "cards": { "1.2.intro": { "title": "...", "body": "..." } }, "barks": { "kessel": ["phase 2", "phase 3"] } }.</summary>
    public static List<string> LoadOverrides()
    {
        _overridesLoaded = true;
        CardOverrides.Clear(); BarkOverrides.Clear();
        var errors = new List<string>();
        foreach (var path in new[] { OverridePath, UserOverridePath })
        {
            if (!Godot.FileAccess.FileExists(path)) continue;
            using var f = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
            errors.AddRange(ApplyOverrides(f?.GetAsText() ?? "", path));
        }
        return errors;
    }

    public static List<string> ApplyOverrides(string json, string source)
    {
        _overridesLoaded = true;
        var errors = new List<string>();
        System.Text.Json.JsonDocument doc;
        try { doc = System.Text.Json.JsonDocument.Parse(json, new System.Text.Json.JsonDocumentOptions { CommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true }); }
        catch (System.Text.Json.JsonException e) { errors.Add($"{source}: not valid JSON ({e.Message})"); return errors; }
        using (doc)
        {
            if (doc.RootElement.TryGetProperty("cards", out var cards) && cards.ValueKind == System.Text.Json.JsonValueKind.Object)
                foreach (var c in cards.EnumerateObject())
                {
                    if (!Cards.ContainsKey(c.Name)) { errors.Add($"{source}: card key \"{c.Name}\" does not exist (see the export for the key list)"); continue; }
                    var b = Cards[c.Name];
                    string title = c.Value.TryGetProperty("title", out var t) && t.ValueKind == System.Text.Json.JsonValueKind.String ? t.GetString() : b.Title;
                    string body = c.Value.TryGetProperty("body", out var bd) && bd.ValueKind == System.Text.Json.JsonValueKind.String ? bd.GetString() : b.Body;
                    CardOverrides[c.Name] = new Card(title, body);
                }
            if (doc.RootElement.TryGetProperty("barks", out var barks) && barks.ValueKind == System.Text.Json.JsonValueKind.Object)
                foreach (var b in barks.EnumerateObject())
                {
                    if (!Barks.ContainsKey(b.Name)) { errors.Add($"{source}: bark key \"{b.Name}\" does not exist"); continue; }
                    if (b.Value.ValueKind != System.Text.Json.JsonValueKind.Array || b.Value.GetArrayLength() != 2) { errors.Add($"{source}: bark \"{b.Name}\" needs exactly two lines"); continue; }
                    BarkOverrides[b.Name] = (b.Value[0].GetString() ?? "", b.Value[1].GetString() ?? "");
                }
        }
        return errors;
    }

    public static void ClearOverrides() { CardOverrides.Clear(); BarkOverrides.Clear(); _overridesLoaded = true; }

    /// <summary>All story text as an override file, ready to edit and save as data/story/overrides.json.</summary>
    public static string ExportJson()
    {
        Ensure();
        var cards = new SortedDictionary<string, object>(System.StringComparer.Ordinal);
        foreach (var k in Cards.Keys) { var c = Get(k); cards[k] = new Dictionary<string, string> { ["title"] = c.Title, ["body"] = c.Body }; }
        var barks = new SortedDictionary<string, object>(System.StringComparer.Ordinal);
        foreach (var k in Barks.Keys) { var b = Bark(k); barks[k] = new[] { b.Item1, b.Item2 }; }
        return System.Text.Json.JsonSerializer.Serialize(new Dictionary<string, object> { ["cards"] = cards, ["barks"] = barks },
            new System.Text.Json.JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    }

    public static (string, string) Bark(string key) { Ensure(); return BarkOverrides.TryGetValue(key, out var o) ? o : Barks.TryGetValue(key, out var b) ? b : ("", ""); }
    public static bool HasBark(string key) => Barks.ContainsKey(key);

    /// <summary>Short name for a talk offered as one of several (origin night, a household door). [DRAFT - Claude]</summary>
    public static readonly Dictionary<string, string> TalkChoiceNames = new()
    {
        ["pro_origin_family"] = "A family flat above the Ring",
        ["pro_origin_orphan"] = "A Dustveil stair, on your own",
        ["pro_origin_escaped"] = "A Warrenrow debt-shelter you ran from",
        ["a1_door_brin"] = "Brin Calder's door",
        ["a1_door_pell"] = "Esen Pell's door",
        ["a1_door_rook"] = "Rook Vane's door",
        ["a1_door_tovik"] = "Tovik's door",
    };
    /// <summary>A talk's name on a choice card; a household's talk names the house (never a raw talk id on screen).</summary>
    public static string TalkChoiceName(string talk)
    {
        if (TalkChoiceNames.TryGetValue(talk, out var n)) return n;
        foreach (var (k, who) in new[] { ("brin", "Brin Calder"), ("pell", "Esen Pell"), ("rook", "Rook Vane"), ("tovik", "Tovik Reed") })
            if (talk.EndsWith("_" + k)) return $"At {who}'s";
        return talk.Replace('_', ' ');
    }

    public static Card Get(string key)
    {
        Ensure();
        if (CardOverrides.TryGetValue(key, out var o)) return o;
        return Cards.TryGetValue(key, out var c) ? c : new Card(key, "(missing draft text: " + key + ")");
    }
    public static bool Has(string key) => Cards.ContainsKey(key);
    public static IEnumerable<string> Keys => Cards.Keys;
}
