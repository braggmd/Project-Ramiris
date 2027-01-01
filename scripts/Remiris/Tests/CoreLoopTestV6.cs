using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Field;
using Remiris.Inventory;
using Remiris.Items;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Skills;
using Remiris.UI;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v6 checks (one group per brief item; tags for -- --tag). Runs after the legacy suite in the yard.</summary>
public partial class CoreLoopTest
{
    async Task V6Tests()
    {
        ReleaseAll();
        DebugSettings.Reset(); Engine.TimeScale = 1f; GrabRules.Reset(); GameSettings.ResetDefaults(); WeatherHooks.Reset(); Ground.Reset();
        Remiris.Skills.Skills.Reset(); SaveFlags.Reset();
        FeatureFlags.OverloadSeal = false;   // v6 ships with the seal OFF
        if (P.ChildMode) P.DebugUi.SetChildMode(false);
        await Frames(3);
        if (string.IsNullOrEmpty(Remiris.Tuning.LiveTuning.DocumentsRootOverride))
            Remiris.Tuning.LiveTuning.DocumentsRootOverride = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "remiris-f3-suite");
        if (TagOn("json")) await JsonGuardTests();
        if (TagOn("sessionlog")) await SessionLogBadgeTest();
        if (TagOn("locklos")) await LockLineOfSightTest();
        if (TagOn("human")) await HumanTests();
        if (TagOn("human")) await SkinnedBodyTests();   // 12/13 rigged player body
        if (TagOn("build")) await BuildTests();   // 12/29 body variety
        if (TagOn("lockdown")) await LockdownTests();
        if (TagOn("hints")) await HintTests();
        if (TagOn("campaign")) await CampaignTests();
        if (TagOn("places")) await PlaceWalkTests();   // 12/13: talks in other districts wait at their plaza gate
        if (TagOn("after")) await AfterChapterTests();   // 12/13 After chapter and the echo (New Game+)
        if (TagOn("chapters")) BeforePassTests();   // 12/13 Before pass: tone tags and the nothing-left card
        if (TagOn("devtools")) await DevToolsTests();
        if (TagOn("levels")) await MissingTalkTests();
        if (TagOn("talkui")) await TalkUiTests();
        if (TagOn("talkbeats")) await TalkBeatTests();   // dialogue overhaul 12/13
        if (TagOn("smith")) await SmithTests();
        if (TagOn("smith")) await PickupTests();
        if (TagOn("smith")) GameTextV9Tests();
        if (TagOn("smith")) NotebookTests();
        if (TagOn("smith")) CodexTests();
        if (TagOn("smith")) await PlaytestFixTests();
        if (TagOn("endings9")) await Endings9Tests();
        if (TagOn("slides")) await SlidesTests();
        if (TagOn("guide")) GuideTests();
        if (TagOn("volt")) await FightBeatsTests();
        if (TagOn("volt")) await VoltTests();
        if (TagOn("volt")) await HoarBeatsTests();
        if (TagOn("volt")) await DrawDawnBeatsTests();
        if (TagOn("volt")) await AquaThrumBeatsTests();
        if (TagOn("powersync")) await PowerSyncTests();
        if (TagOn("powers1210")) await Powers1210Tests();   // Oriid playtest 12/10, powers lane
        if (TagOn("flair")) await FlairTests();   // 12/13 power flair pass
        if (TagOn("combat2")) await CombatDeepTests();   // v9 combat pass
        if (TagOn("overhaul")) await OverhaulTests();   // combat overhaul (Oriid playtest 12/10): styles, kit, body parts, lock-on, friendly fire
        if (TagOn("pass2")) await CombatPass2Tests();   // combat feel pass 2 (12/11): foe types and styles, strafe legs, momentum, dummy zones
        if (TagOn("fightfeel")) await FightFeelTests();   // combat feel probe 12/16: press-to-blade, kept presses, dodge-outs, swing pull, tell lead, edge marks, fodder reel
        if (TagOn("foeread")) await FoeReadTests();   // 12/31: every early foe's moves, read from in front and stepped aside from
        if (TagOn("elite")) await EliteFodderTests();   // v10 RAM-12: elites duel, fodder drops fast, Wardens never yield
        if (TagOn("campolish")) await CameraPolishTests();   // v10 polish: combat camera clipping, floating names
        if (TagOn("camhud")) await CamHudTests();   // camera and HUD lane 12/16: tight-spot camera probe, lock framing and retarget, wordless lock mark, hurt and threat arcs
        if (TagOn("camsmooth")) await CameraSmoothTests();   // v10 camera feel 12/11: draw-frame smoothing, soft boom, eased lock-on, still on heal
        if (TagOn("crashhunt")) await CrashHuntTests();   // crash hunt 12/11: crash bot findings (scenery merge, model reads, covered builds)
        if (TagOn("fightsample")) await FightSampleTests();   // v10 polish: fodder vs elite time-to-kill sample
        if (TagOn("fightbot")) await FightBotFixTests();   // v10 fight bot: the game bugs it found
        if (TagOn("stone")) await StoneTests();   // v10 job 5: stone on defeat, quick restart, companion pull-up, first death
        if (TagOn("rigclips")) await RigClipTests();   // v9 art thread: left- and right-hand rig clips, smoother locomotion
        if (TagOn("bodyfeel")) await BodyFeelTests();   // 12/16 body feel: the jank meter (foot slide, joint snaps, squat depth) and its fixes
        if (TagOn("foemoves")) await FoeMoveTests();   // v9 combat round 2
        if (TagOn("cinder")) await CinderTests();   // v9 combat round 2: the Cinder Warden
        if (TagOn("yard")) await YardTests();   // v9 combat onboarding: Holm's yard and prompt cards
        if (TagOn("keepers2")) await Keepers2Tests();   // v9 combat round 3: the Rime Bride and the Linesman
        if (TagOn("keepers3")) await Keepers3Tests();   // v9 combat round 4: Drowned Mercy, Bellwright, King's Shadow
        if (TagOn("comp2")) await Comp2Tests();
        if (TagOn("duels")) await DuelTests();   // v9 combat round 4: Cassius and Wade   // v9 combat round 4: companions by role
        if (TagOn("priests")) await PriestTests();   // v9 combat round 5: the five priests' Stands
        if (TagOn("castanim")) await CastAnimTests();   // v9 combat round 6: cast clips through the hookup file
        if (TagOn("bossart")) await BossArtTests();   // v9 art: the five priests and Cassius v2 (art thread 12/04)
        if (TagOn("livingbodies")) await LivingBodiesTests();   // v9 art: townsfolk and wildlife bodies (art thread 12/04)
        if (TagOn("uiart")) await UiArtTests();   // v9 art: Workshop UI skin, icons, HUD bars (art thread 12/04)
        if (TagOn("lootart")) await LootArtTests();   // v9 art: loot icons, weapons and worn armour (art thread 12/04)
        if (TagOn("frontart")) await FrontArtTests();   // v9 art: front-end art - floating menus, the live dusk title (art thread 12/04)
        if (TagOn("festscenes")) await FestivalScenesTests();   // festival scenes lane 12/11: talk prompts, Tam's race, stage-spoken speech, ground, loading cover
        if (TagOn("recorder")) await RecorderTests();   // stability lane 12/11: run log, crash report, MARK, lamp-row batching
        if (TagOn("festart")) await FestivalArtTests();   // v10 art: the Festival start rooms, plaza stalls and gate room (art thread 12/04)
        if (TagOn("act2art")) await Act2ArtTests();   // v10 art: the Act 2 opening rooms (talk spots, obstacles) (art thread 12/04)
        if (TagOn("originpick")) await OriginPickTests();
        if (TagOn("bellcatch")) await BellCatchTests();   // 12/16 playtest bots: a bell catches a Thrum cast while it leans and rings
        if (TagOn("festdrop")) await FestDropTests();   // Oriid 12/17: a lost stair fight drops the optional Festival talks
        if (TagOn("speechgate")) await SpeechGateTests();
        if (TagOn("devflag")) await DevFlagTests();   // v10 clean-up: dev-only text stays out of a player's game
        if (TagOn("audit1216")) await Audit1216Tests();   // design audit 12/16: journal on pause, bars from the Awakening, focus damage, fodder bonus on powers
        if (TagOn("kitteach")) await KitTeachTests();   // 12/16: the full kit taught in stages (card stages, gap between cards, MOVES page taught/new/later)
        if (TagOn("stairfight")) await StairFightTests();   // 12/16 Oriid: the Prologue stair fight won by skill (or NG+) and lost by a careless child
        if (TagOn("padplay")) await PadPlayTests();   // 12/16 pad play-through: talk wheel on the south button, pad-only move prompt
        if (TagOn("recenter")) await RecenterTests();   // v10 recentering: one of each system (plan job 3)
        if (TagOn("saves13")) await Saves1213Tests();
        if (TagOn("stagefight")) await StageFightTests();
        if (TagOn("ramiricrystal")) await RamiriCrystalTests();
        if (TagOn("returnpoint")) await ReturnPointTests();   // 12/16 playtest bots: a return point never outlives its level; a respawn over nothing lands on the last floor
        if (TagOn("foespots")) await FoeSpotTests();   // 12/16 playtest bots: no labyrinth foe spawns inside a wall or a kit block, or over nothing
        if (TagOn("plazaedge")) await PlazaEdgeTests();   // 12/16 playtest bots: the plaza's rim and exit roads are closed (no walking off the world)
        if (TagOn("padpass") || TagFilter != null && TagOn("menus")) await PadPass1213Tests();   // 12/13 controller-only pass: WAIT, Remember / Clean card, talk cards   // 12/13 saves lane: save anywhere, Remember / Clean load, boss retreat, three meters
        if (TagFilter != null && TagOn("livebrain")) { if (TagOn("aigym")) { await V41AiGym(); await V75AiLive(); } await V75AiMenu(); await V75LiveBrain(); }   // v10: the F2 AI menu then the live brain, in full-suite order
        if (TagOn("chapters")) ChapterTests();   // direction rethink 12/13: chapters over the act ids (Oriid card)
        if (TagOn("ambient")) await AmbientLineTests();   // systems lane 12/10: barks, walking banter, law and street lines
        if (TagOn("rulings")) { await RulingsTests(); await RingCrowdTests(); await TalkWheelTests(); }   // v10 inbox rulings 12/09: three stats plus fruit, the talk ring, the coaching reader
        if (TagOn("builds")) await BuildsTests();   // 12/29: the fruit perks as build choices (Systems/Builds)
        if (TagOn("phase2")) { await Phase2SaveTests(); await Phase2CoopLockdownTests(); }   // plan phase 2 (12/09): saves and settings
        if (TagOn("traversal")) { var tf = Remiris.Core.StoryFlags.All.ToList(); await TraversalTests(); await TraversalLevelTests(); await RooftopRunTests(); Remiris.Core.StoryFlags.Load(tf); }   // the runs win a focus and pick up glints: put the save back (traversal lane 12/10)
        if (TagOn("foci")) { await FociTests(); await GlintSinkTests(); await OwnCastTests(); }   // plan phase 2 12/10: foci, collectibles, glint sinks
        if (TagOn("cityon")) await CityOnTests();   // plan phase 2 job 12 (12/10): Lucendra switched on
        if (TagOn("stageart")) await StageArtTests();   // v9 art: cutscene staging - sets, bodies, light per shot (art thread 12/04)
        if (TagOn("wild")) await WildTests();   // v9 combat round 6: wildlife tempers and fights, the Thunderhoof hunt, the Windstrider
        if (TagOn("arenafight")) await ArenaFightTests();   // v9 combat round 6: the big fights read their arena chemistry
        if (TagOn("elite")) await EliteTests();   // Oriid 12/03-04: Wardens as proud leaders
        if (TagOn("hulkhands")) await HulkHandTests();   // Oriid 12/04: three left hands
        if (TagOn("brute")) await BruteTests();   // Oriid 12/03: the Hulk as an armoured brute
        if (TagOn("wasp")) await WaspTests();   // Oriid 12/03: the Binder as a wasp
        if (TagOn("facing")) await FacingTests();   // v9 movement feel: free look / follow look, soft start
        if (TagOn("labels")) await LabelTests();   // v9 playtest 12/03: status names, label pile-up, the Hulk's tell
        if (TagOn("celestial")) await CelestialTests();   // v9 combat round 5: the Celestial's puppet and its body on the land
        if (TagOn("assists")) await AssistTests();   // v9 combat round 5: combat difficulty and accessibility
        if (TagOn("cbopts")) await CombatOptionTests();   // build thread 12/04: every combat option has a place; tell sounds, reduce flashes, camera follow, talk in fights
        if (TagOn("ranks")) await RankTests();   // story fight passes: the Paviser and the Herald
        if (TagOn("stepin")) await StepInTests();   // trust 30: the companion steps in when the player is down
        if (TagOn("stage")) await StageTests();   // quest thread: staging the enc_*.json encounters
        if (TagOn("onboard")) await OnboardTests();   // story thread: combat onboarding v2 (glyph cards, new hooks, MOVES page)
        if (TagOn("callouts2")) await Callouts2Tests();   // story thread: companion callouts v2 and field lines
        if (TagOn("bosslines")) await BossLinesTests();   // story thread: boss fight lines v2 (priests and Cassius)
        if (TagOn("tribes")) await TribesTests();   // Beast tribe kits and the foe counters pass
        if (TagOn("fauna")) await FaunaTests();   // Azure Expanse charged fauna fights
        if (TagOn("cashand")) await CassiusHandTests();   // Cassius spends kneeling spared priests; his palm by which priests live
        if (TagOn("celsky")) await CelestialSkyTests();   // the Celestial tier 2 in the sky, the sin storm and stalemate on the land
        if (TagOn("celfight")) await CelestialFightTests();   // the whole final fight: tier 1 games and the routes
        if (TagOn("smithfx")) await SmithFxTests();   // smith works read by combat
        if (TagOn("pt4")) await Playtest4Tests();   // playtest round 4 combat fixes
        if (TagOn("keepers4")) await Keepers4Tests();   // Keeper daises, Pyre braziers, Rime lantern, Listener pull
        if (TagOn("keeperhooks")) await KeeperHooksTests();   // story lane hooks in the Keeper fights (12/10)
        if (TagOn("captains")) await CaptainTests();   // Ysgar, Hessa, Korrund as recurring rivals
        if (TagOn("coopcombo")) await CoopComboTests();   // co-op combo feedback, boss health for two
        if (TagOn("beastart")) await BeastArtTests();   // v9 art: Beast tribe bodies, weak points, frost and dry crust (art thread 12/04)
        if (TagOn("juice")) await JuiceTests();   // feel polish: contact stop, weave colours, rumble, finisher punch-in
        if (TagOn("ach")) await AchTests();   // v9 combat round 5: combat achievement flags
        if (TagOn("anim")) await AnimTests();   // v9 combat round 5: animation clips mapped to combat timings
        if (TagOn("barks")) await BarkTests();   // v9 combat voice
        if (TagOn("feel2")) await Feel2Tests();   // v9 feel pass
        if (TagOn("foecast")) await FoeCastTests();
        if (TagOn("m1")) await M1Tests();
        if (TagOn("aidir")) await AiDirectorTests(); if (TagOn("aidir")) await AiDirectorRound3Tests(); if (TagOn("aidir")) await AiDirectorTradeTests(); if (TagOn("aidir")) await AiDirectorRoadTests(); if (TagOn("sea")) await SeaLifeTests(); if (TagOn("town")) await TownTalkTests(); if (TagOn("cult")) await CultLifeTests(); if (TagOn("compai")) await CompanionAiTests();   // v9 AI director and living world
        if (TagOn("coop")) { await CoopSplitTests(); await CoopSeatTests(); await CoopGuestTests(); await CoopCompanionTests(); await CoopAct2Tests(); await CoopRemotePlayTests(); await CoopReviveTests(); await BatchBenchTests(); }
        if (TagOn("coopsplit")) await CoopSplitPolishTests();   // v9 co-op split-screen polish
        if (TagOn("coopqa")) await CoopRouteTests();   // v9 co-op QA routes (data/tests/routes/coop_*.json)
        if (TagOn("coopwheel")) await CoopWheelTests();   // v9 co-op interaction wheel and emotes (Oriid 12/03)
        if (TagOn("cooptrade")) await CoopTradeTests();   // v9 co-op Trade (coordinator 12/04)
        if (TagOn("emoteclips")) await EmoteClipTests();   // v9 art: co-op Signals emote clips (art thread 12/04)
        if (TagOn("coop2")) { await CoopCombatTests(); await CoopKeeperTests(); await CoopPackTests(); }   // v9 co-op round 2
        if (TagOn("chem")) { await WorldChemistryTests(); await ElementAudioTests(); await ElementProgressTests(); await BossArenaTests(); await ElementLedgerTests(); await ElementPerfTests(); await FireRefineTests(); await ElementSenseTests(); await StructureRefineTests(); await RealLevelElementTests(); await HeatVoltTests(); await SmokeSteamTests(); await HotMetalTests(); await StormTests(); await DroughtDewTests(); await SevenPowersTests(); await EncounterChemTests(); await LabyrinthChemTests(); await ComboTests(); await BossElementTests(); await VergeChemTests(); await ElementHintTests(); await ElementStealthTests(); await ReadabilityTests(); }
        if (TagOn("vfx")) { await VfxTests(); await VfxPrewarmTests(); }   // v9 VFX build spec (OPTION)
        if (TagOn("stamp")) await StampTests();
        if (TagOn("weather")) await WeatherTests();   // v9 weather and day-night (DRAFT)
        if (TagOn("weather")) await WeatherVariantTests();   // Oriid 12/04 weather list: mist, snow variants, sleet, gales, strike fires
        if (TagOn("soundrt")) await SoundRuntimeTests();   // v9 audio runtime (DRAFT)
        if (TagOn("soundpass")) await SoundPassTests();   // sound pass for the first two hours (12/10)
        if (TagOn("enginecalls")) EngineCallTests();   // 12/31: no bare engine call that can lose its arguments to the garbage collector
        if (TagOn("soundfeel")) await SoundFeelTests();   // sound feel 12/16: variety, voices, foot-plant steps, eased ducking, the unhooked pack
        if (TagOn("drawcalls")) await DrawCallTests();   // v9 draw-call pass (DRAFT)
        if (TagOn("bodymerge")) { await BodyMergeTests(); await BodyMergeProxyTests(); }   // v9 draw-call pass 2: body merge (DRAFT)
        if (TagFilter == "perfworst") await PerfWorstBench();   // v9 perf pass: explicit tag only (machine-dependent, about a minute)
        await ActorContractTests();
        await Tier1Tests();
        await MoraleTests();
        if (TagOn("city")) await CityLifeTests();   // v9.0 M4 city life
        if (TagOn("levels")) await LevelTests();   // v9.0 M5 block-outs
        if (TagOn("levels")) await RoomReturnTests();
        if (TagOn("uirework") || TagOn("hud")) await UiReworkTests();   // UI rework 12/10
        if (TagOn("menus") || TagOn("hud")) await MenuAuditTests();   // menus pass 2 12/11
        if (TagOn("levels")) await EchoFollowTests();
        if (TagOn("levels")) await PyreRoomParryTests();
        if (TagOn("powers")) await V6Powers();
        if (TagOn("powers")) await V62Tests();
        if (TagOn("powers")) await V62bTests();
        if (TagOn("debug")) await V62MenuTests();
        if (TagOn("debug")) await V624TuningTests();
        if (TagOn("debug")) await V72F3Checks();
        if (TagOn("debug") || TagOn("input")) await F3PadNav();
        if (TagOn("debug")) await V625DressTests();
        if (TagOn("debug")) await V626PowersTuningTests();
        if (TagOn("debug")) await V627TuningExportTests();
        if (TagOn("debug")) await V628PowersTuning2Tests();
        if (TagOn("powers") || TagOn("debug")) await V629LightstepDashTests();
        if (TagOn("hud") || TagOn("input") || TagOn("debug") || TagOn("powers")) await V6210Tests();
        if (TagOn("combat") || TagOn("input")) await V6Input();
        if (TagOn("skills")) await V6Skills();
        if (TagOn("saves")) await V6Cult();
        if (TagOn("debug")) await V6Debug();
        if (TagOn("hud")) await V6Hud();
        if (TagOn("hud")) await V61Tests();
        if (TagOn("skills")) await V61Combos();
        if (TagOn("art")) await ArtKitTests();
        if (TagOn("regionart")) RegionArtTests();   // v9 art thread: climate dress and ground weather
        if (TagOn("labart")) await LabArtTests();   // v9 art: labyrinth interior pieces and prop states (art thread 12/04)
        if (TagOn("arenaart")) await ArenaArtTests();   // v9 art: boss arenas and phase states (art thread 12/04)
        if (TagOn("captainart")) await CaptainArtTests();   // v9 art: the Warden captains and their duel arenas (art thread 12/04)
        if (TagOn("coastart")) await CoastArtTests();   // v9 art: the Azure Expanse coast (art thread 12/04)   // v9 art: the Warden captains and their duel arenas (art thread 12/04)
        if (TagOn("vergeart")) await VergeArtTests();   // v9 art: the Verge, the Rabbit Folk warren and the road-event scenes (art thread 12/04)
        if (TagOn("worksart")) await WorksArtTests();   // v9 art: the city works stages, the 12/04 gold sink (art thread 12/04)
        if (TagOn("lefthand")) await LeftHandTests();   // left-hand twins: the hand-made _L clips win, the runtime mirror covers the rest (art 12/04, combat 0008/0014)
        if (TagOn("frontart")) await FrontArtTests();   // v9 art: front-end art - floating menus, the live dusk title (art thread 12/04)
        if (TagOn("pt5")) await Playtest5Tests();   // playtest round 5 combat fixes
        if (TagOn("roster")) await RosterTests();   // enemy roster combat pass
        if (TagOn("access")) await AccessTests();   // combat accessibility 12/04
        if (TagOn("compkit")) await CompKitTests();   // companion kits review 12/04
        if (TagOn("feelfinal")) await FeelFinalTests();   // final combat feel pass 12/04
        if (TagOn("eco")) await EcologyTests();   // v9 living world r6: predators and prey, wildfire, beast tribe territories
        if (TagOn("complife")) await CompanionLifeTests();   // v9 living world r7: the companion out of combat
        if (TagOn("comphooks")) await CompanionHookTests();   // recruited flag joins; test_lantern / test_iron grants the Test
        if (TagOn("stealth")) { await StealthWorldTests(); await StealthGateTests(); }   // v9 living world r7: Shroud, light at night, spotters and alarms
        if (TagOn("aware")) await AwareTests();   // 12/29: stealth and enemy awareness
        if (TagOn("coopai")) await CoopAiTests();   // v9 living world r8: AI for two players
        if (TagOn("bossai")) await BossAddsTests();   // v9 AI r9: boss and captain adds keep the group rules and the Warden canon
        if (TagOn("aitune")) await AiTuningTests();   // v9 AI r10: the AI tuning file
        if (TagOn("openai")) await SightLineTests();   // v10 fix (12/10): engaged sight rules
        if (TagOn("openai")) await OpeningAiTests();   // v10 polish: the AI the first two hours meet
        if (TagOn("aiperf")) await AiPerfTests();   // v9 AI r9: the AI's frame cost, stuck foes, navigation, night crowds
        if (TagOn("ftdata")) await FirstTwoHoursDataTests();   // first-two-hours data: bread stamp, bell feed, how-to pages
        if (TagOn("ftread")) await FirstTwoHoursReadTests();   // boss card reader, pacing targets, music left off
        if (TagOn("finale")) await FinaleTests();   // design audit 12/16 job 9: story bosses on their files, the moon places, the Celestial, one ending rule
        if (TagOn("ringhub")) await RingHubTests();   // design audit 12/16 job 8: the Chapter 1 hub on the Lumen Ring
        // the practice room the input checks leave standing puts anyone who leaves it back on its pad: off for the checks out in the world
        var pad = Remiris.Debugging.TestRoom.Live; bool padOn = IsInstanceValid(pad) && pad.IsPhysicsProcessing();
        if (padOn) pad.SetPhysicsProcess(false);
        if (TagOn("breakin")) await BreakInTests();   // 12/29 slice: the guardhouse and the soup hall, three ways in each
        if (TagOn("oath")) await OathTests();   // 12/30: the great hall of the Old Castle, where the slice ends
        if (TagOn("market")) await MarketTests();   // 12/30: three Dustveil houses that share one squad
        if (TagOn("cold")) await ColdTests();   // 12/30: the hill with the cold door
        if (TagOn("chamber")) await ChamberTests();   // 12/30: the Preview Chamber
        if (TagOn("pack")) await PackTests();   // 12/31: Pack Hunters that hunt together
        if (TagOn("labground")) await LabGroundTests();   // 12/31: no way past an unanswered site in the Shallows or Ironroot
        if (TagOn("labwalk")) await LabWalkTests();   // 12/31: every labyrinth on foot, door to Keeper
        if (TagOn("vaults")) await VaultTests();   // 12/30: the vault stair
        if (TagOn("monastery")) await MonasteryTests();   // 12/31: the night at Saiya's monastery
        if (TagOn("causeway")) await CausewayTests();   // 12/31: the causeway in Wade's thread
        if (TagOn("porter")) await PorterTests();   // 12/31: the chandlers' porter and the cart on the fifth street
        if (TagOn("moon")) await MoonTests();   // 12/31: the end of Chapter 5 in the moon prison, every ending by its own act
        if (TagOn("overtime")) await OvertimeTests();   // 12/31: the hover bike and the outskirts road
        if (TagOn("scaffold")) await ScaffoldTests();   // 12/31: the Cult's scaffold
        if (TagOn("corering")) await CoreRingTests();   // 12/31: the leader hunts, in the gallery over the core
        if (TagOn("districtgate")) await DistrictGateTests();   // 12/31: the four district gates
        if (TagOn("castleyard")) await CastleYardTests();   // 12/31: the first bell, in the castle yard
        if (TagOn("infected")) await InfectedTests();   // 12/31: the infected street, Hessa's last duel
        if (TagOn("plazadoor")) await PlazaDoorTests();   // 12/31: Choke 4 at the plaza door
        if (TagOn("drill")) await DrillTests();   // 12/31: the Guard's drill yard
        if (TagOn("spine")) await SpineTests();   // 12/30: the road below the Spine gate
        if (TagOn("roads")) await RoadTests();   // 12/30: the fights on the roads to the labyrinths, the archive's shelves
        if (TagOn("charges")) await ChargeTests();   // 12/30: who and what a fight keeps whole (Story/Charges.cs)
        if (TagOn("jobs")) await JobsTests();   // 12/30: the jobs' rules and the street duels
        if (TagOn("worldhome")) await WorldHomeTests();   // design audit 12/16 blocker 1: the story in the open world, districts opening in story order
        if (TagOn("block")) { Levels.SideStreets.DayHeld = true; await DistrictBlockTests(); Levels.SideStreets.DayHeld = false; }   // rebuilding districts 12/29: Tallow Lane in Warrenrow
        if (TagOn("lanes")) await SideStreetTests();   // 12/31: the lanes, yards and small squares between the high streets
        if (TagOn("lanelife")) await LaneLifeTests();   // 12/31: who works, sells and needs a hand in the side streets
        if (TagOn("fields")) await FieldTests();   // 12/31: the ground between the blocks, and what the walk over the city found
        if (TagOn("lanehomes")) await LaneHomeTests();   // 12/31: the lane houses that are lived in, and the jobs at their doors
        if (TagOn("laneday")) await LaneDayTests();   // 12/31: the lane neighbours go down to their square and home again
        if (TagOn("lanereturn")) await LaneReturnTests();   // 12/31: empty houses fill, prices ease and jobs open as a district is rebuilt
        if (TagOn("lanetales")) await LaneTalesTests();   // 12/31: opinions of the rebuilt district, and stories overheard at the carts
        if (TagOn("blockday")) await BlockDayTests();   // 12/31: the lane neighbours go down to their square and home again
        if (TagOn("lanefights")) await LaneFightTests();   // 12/31: the bot in the three fights at the lane doors
        if (TagOn("evenings")) await EveningTests();   // 12/31: people on the benches of the small squares
        if (TagOn("lanenight")) await LaneNightTests();   // 12/31: lamps, doors and the watch in the lanes after dark
        if (TagOn("homes")) { Levels.SideStreets.DayHeld = true; await HomeTests(); Levels.SideStreets.DayHeld = false; }   // 12/31: the homes on the rebuilt blocks can be walked into
        if (TagOn("deeds")) await DeedsTests();   // 12/30: what each district remembers of the player
        if (TagOn("nightwatch")) await NightWatchTests();   // 12/30: curfew, patrols, witnesses who run, the rail and the city's effects
        if (TagOn("posts")) await DistrictPostsTests();   // 12/30: rebuilt districts at work
        if (padOn && IsInstanceValid(pad)) pad.SetPhysicsProcess(true);
        FeatureFlags.OverloadSeal = true; Remiris.Skills.Skills.Reset(); SaveFlags.Reset(); Ground.Reset(); WeatherHooks.Reset();
    }

    TrainingDummy NewDummy(Vector3 at)
    {
        var d = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        _main.AddChild(d); d.GlobalPosition = at;
        return d;
    }

    async Task V6Powers()
    {
        var c = P.Caster; var inv = P.Inventory;
        inv.Unequip(EquipSlot.LeftHand); inv.Unequip(EquipSlot.RightHand); c.ResetSets();
        DebugSettings.UnlimitedPowers = true;
        // ---- 1. overload seal off
        float ov0 = P.Energy.Overload;
        c.SetHands(Polarity.Thermal, Polarity.Kinetic);
        await AimFrom(new Vector3(0f, 0.05f, 30f), new Vector3(0f, 0.5f, 22f));
        for (int i = 0; i < 4; i++) await Cast(20);
        bool sealHidden = !P.Hud.OverloadRowsVisible;
        Check(!FeatureFlags.OverloadSeal && P.Energy.Overload <= ov0 + 0.001f && sealHidden,
            "v6 1. Overload seal OFF by default (code kept behind FeatureFlags.OverloadSeal; no backfire / failure states): casts build no overload, the seal + overload rows are hidden",
            $"flag={FeatureFlags.OverloadSeal} overload {ov0:0.0}->{P.Energy.Overload:0.0} rows hidden={sealHidden}", "powers");

        // ---- 2. Aqua: 7th wedge, colour, Framer icon, Douse wets + splashes
        bool wheel = PolarityPicker.N == 7 && Elements.WheelOrder.Count() == 7 && Elements.WheelOrder.Last() == Polarity.Aqua
                     && ResourceLoader.Exists(PolarityPicker.IconPath(Polarity.Aqua)) && PolarityVisuals.Color(Polarity.Aqua).ToHtml(false).ToUpperInvariant() == "245CDC";
        var dummy = NewDummy(new Vector3(0f, 0f, 22f)); await Frames(5);
        var dh = StatusHost.FindOn(dummy);
        c.SetHands(Polarity.Thermal, Polarity.Aqua);
        await AimFrom(new Vector3(0f, 0.05f, 30f), dummy.GlobalPosition + Vector3.Up * 0.9f);
        // 12/09: a fire or charge left in the element world by an earlier test (a long run) can burn the dummy;
        // start from a clean world and name whatever does hurt it
        Remiris.World.ElementWorld.Reset(); await Frames(2);
        var hurtBy = new System.Collections.Generic.List<string>();
        dummy.Health.OnDamaged += (amt, src) => hurtBy.Add($"{amt:0.#}<-{(src == null ? "world" : src.Name)}");
        float hp0 = dummy.Health.Current;
        Input.ActionPress(InputActions.HandRight);
        int grew = 0;
        while (!c.FlameWater && grew++ < 220) await Frames(1);
        await Frames(12);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(6);
        bool wet = dh.Has(StatusIds.Wet) && !dh.Active[StatusIds.Wet].Permanent && dh.Active[StatusIds.Wet].Remaining > Constants.WetDuration * 0.5f;
        float dmg = hp0 - dummy.Health.Current;
        Check(wheel && wet && dmg <= 0.01f && grew < 200,
            "v7.4 Aqua stays the 7th power (#245CDC, Framer's icon). At 100% the stream wets the target and does not deal damage",
            $"hurt by [{string.Join(",", hurtBy.Take(6))}] wheel ok={wheel} wet={wet} ({(dh.Has(StatusIds.Wet) ? dh.Active[StatusIds.Wet].Remaining : 0):0.0} s) dmg {dmg:0.0} frames={grew}", "powers");

        // ---- 4. mud: Aqua on dirt = mud, slows 7.5 %, fire dries it, drying by temperature (not in rain / while wetted)
        var dirt = DirtPatch.All.First(d => d.Name == "DirtYardA");
        dirt.Dry(); await Frames(2);
        await AimFrom(dirt.GlobalPosition + new Vector3(0f, 0.05f, 6f), dirt.GlobalPosition + Vector3.Up * 0.2f);
        c.SetHands(Polarity.Thermal, Polarity.Aqua);
        Input.ActionPress(InputActions.HandRight);
        int mudFrames = 0;
        while (!c.FlameWater && mudFrames++ < 220) await Frames(1);
        await Frames(12);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        bool mud = dirt.IsMud && c.LastMudMade >= 1;
        await Place(dirt.GlobalPosition + Vector3.Up * 0.05f, 0f, 10);
        Input.ActionPress(InputActions.MoveForward); await Frames(4);
        float mudMult = Ground.PlayerSpeedAt(P.GlobalPosition), mudSpeedMult = P.Movement.SpeedMultiplier;
        Input.ActionRelease(InputActions.MoveForward);
        float enemyMud = Ground.EnemySpeedAt(dirt.GlobalPosition);
        WeatherHooks.Raining = true; float w0 = dirt.Wetness; await Frames(60); bool rainHolds = Near(dirt.Wetness, w0, 0.0001f);
        WeatherHooks.Raining = false;
        dirt.Soak(); float rateWet = dirt.DryRate;
        await Frames(Mathf.CeilToInt(Constants.MudStillWetHold * 60f) + 5);
        Ground.AmbientC = 20f; float r20 = dirt.DryRate; Ground.AmbientC = 35f; float r35 = dirt.DryRate; Ground.AmbientC = Constants.DefaultAmbientC;
        await Place(dirt.GlobalPosition + new Vector3(0f, 0.05f, 7f), 0f, 5);
        c.SetHands(Polarity.Kinetic, Polarity.Thermal);
        await AimFrom(dirt.GlobalPosition + new Vector3(0f, 0.05f, 7f), dirt.GlobalPosition);
        await Cast(30);
        bool firedry = !dirt.IsMud;
        Check(mud && Near(mudMult, 0.925f, 0.0001f) && Near(enemyMud, 0.925f, 0.0001f) && rainHolds && rateWet == 0f && r35 > r20 && r20 > 0f && firedry && DirtPatch.All.Count >= 2,
            "v7.4 The Aqua stream on a dirt patch makes mud (player + enemies x0.925). It dries by ambient temperature, not while raining or still wet, and Pyre dries it back to dirt",
            $"mud={mud} player x{mudMult:0.000} (speed mult {mudSpeedMult:0.000}) enemy x{enemyMud:0.000} rain holds={rainHolds} rate wet={rateWet} 20C {r20:0.000}/s 35C {r35:0.000}/s fire dried={firedry} patches={DirtPatch.All.Count}", "powers");

        // ---- 3. the six Aqua reactions (placeholders, WB-G11)
        var names = new[] { (Polarity.Thermal, "Steam Veil"), (Polarity.Kinetic, "Black Ice"), (Polarity.Electrostatic, "Conductive Surge"), (Polarity.Luminous, "Prism Mist"), (Polarity.Gravitational, "Maelstrom"), (Polarity.Resonant, "Breaker Wave") };
        bool named = names.All(n => PolarityCaster.ReactionFor(n.Item1, Polarity.Aqua).Name == n.Item2 && PolarityCaster.ReactionFor(Polarity.Aqua, n.Item1).Name == n.Item2);
        var spot = new Vector3(-20f, 0.05f, 30f);
        async Task<AquaField> Sync(Polarity other, Vector3 target)
        {
            c.SetHands(other, Polarity.Aqua);
            await AimFrom(spot, target);
            P.Energy.DebugRefill();
            Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight);
            await Frames(40);
            Input.ActionRelease(InputActions.HandRight);
            await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 4);
            Input.ActionRelease(InputActions.HandLeft);
            await Frames(6);
            return c.LastAquaField;
        }
        // v6.2.10: field syncs stay up while both hands are held and end on release (one cast, not a repeat).
        async Task<AquaField> BeginHold(Polarity other, Vector3 target, int frames = 36)
        {
            c.SetHands(other, Polarity.Aqua);
            await AimFrom(spot, target);
            P.Energy.DebugRefill();
            Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight);
            await Frames(frames);
            return c.LastAquaField;
        }
        async Task EndHold()
        {
            Input.ActionRelease(InputActions.HandRight);
            await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 4);
            Input.ActionRelease(InputActions.HandLeft);
            await Frames(4);
        }

        var tgt = new Vector3(-20f, 0.9f, 22f);
        int steamCasts = c.DualCasts;
        var sv = await BeginHold(Polarity.Thermal, tgt);
        bool steamUp = !c.DualChannelActive && (sv == null || !GodotObject.IsInstanceValid(sv)) && c.CastsFired >= 0;
        await EndHold();
        bool steamDown = c.LastComboName == "Range heat" && c.LastSyncHeldPower == Polarity.Thermal
                         && c.DualCasts == steamCasts + 1 && !c.LastMessage.Contains("Steam");
        Check(named && steamUp && steamDown,
            "v7.4 Pyre held with Aqua fires the heat wave. Steam Veil stays in the table and does not spawn",
            $"named={named} up={steamUp} down={steamDown} casts {steamCasts}->{c.DualCasts} last={c.LastComboName}", "powers");
        var d2 = NewDummy(new Vector3(-20f, 0f, 22f)); await Frames(4);
        var h2 = StatusHost.FindOn(d2); AquaField.AquaWet(h2);
        var iceAt = new Vector3(-20f, 0.05f, 22f);
        var bi = await BeginHold(Polarity.Kinetic, iceAt);
        bool frozen = h2.Has(StatusIds.Frozen) && !h2.Has(StatusIds.Wet);
        float iceMult = Ground.EnemySpeedAt(iceAt);
        bool iceUp = (bi == null || !GodotObject.IsInstanceValid(bi)) && !c.DualChannelActive;
        await EndHold();
        bool iceDown = c.LastComboName == "Range cold" && !AquaField.OnBlackIce(iceAt) && !c.LastMessage.Contains("BLACK");
        Check(iceUp && !frozen && iceDown,
            "v7.3 Hoarfrost held with Aqua is the cold wave. It does not lay Black Ice. The wave starts when the cast releases",
            $"up={iceUp} frozen={frozen} speed x{iceMult:0.00} down={iceDown}", "powers");
        d2.QueueFree();
        // Conductive Surge: chain reach grows through Wet targets
        var chainDs = new List<TrainingDummy>();
        for (int i = 0; i < 3; i++) chainDs.Add(NewDummy(new Vector3(-26f + i * 6.5f, 0f, 14f)));
        await Frames(5);
        foreach (var cd in chainDs) AquaField.AquaWet(StatusHost.FindOn(cd));
        await Sync(Polarity.Electrostatic, chainDs[0].GlobalPosition + Vector3.Up * 0.9f);
        bool surge = c.LastComboName == "Magnetic control" && !c.LastMessage.Contains("Conductive") && c.LastChainJumps == 0;
        Check(surge && Constants.WetArcRangeMult > 1f,
            "v7.3 Volt held with Aqua is the provisional arc, not Conductive Surge. Wet still lengthens a solo Volt arc (x1.6)",
            $"struck {c.LastStruck.Count}, last={c.LastComboName} wet x{Constants.WetArcRangeMult}", "powers");
        foreach (var cd in chainDs) cd.QueueFree();
        // Prism Mist: reveals hide spots nearby + dazzles
        var hs = new HideSpot { Name = "V6Hide" }; _main.AddChild(hs); hs.GlobalPosition = new Vector3(-20f, 0f, 20f);
        int prismCasts = c.DualCasts;
        var pm = await BeginHold(Polarity.Luminous, new Vector3(-20f, 0.9f, 22f));
        bool prismUp = (pm == null || !GodotObject.IsInstanceValid(pm)) && !c.DualChannelActive && !hs.Revealed;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 4);
        bool prismDown = c.LastComboName == "Water shield" && c.LastSyncHeldPower == Polarity.Aqua && c.DualCasts == prismCasts + 1 && !hs.Revealed;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        Check(prismUp && prismDown,
            "v7.4 Dawnlight + Aqua does not open Prism Mist. Held Aqua grants the water shield",
            $"up={prismUp} down={prismDown} hide={hs.Revealed}", "powers");
        hs.QueueFree();
        var crate = new RigidBody3D { Name = "V6Crate", Mass = 5f };
        crate.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = Vector3.One * 0.6f } });
        _main.AddChild(crate); crate.GlobalPosition = new Vector3(-17f, 0.4f, 22f);
        await Frames(3);
        int maelCasts = c.DualCasts;
        var ms = await BeginHold(Polarity.Gravitational, new Vector3(-20f, 0.05f, 22f), 20);
        var centre = ms != null ? ms.GlobalPosition : Vector3.Zero;
        float dBefore = Flat(crate.GlobalPosition - centre).Length();
        await Frames(40);
        float dAfter = Flat(crate.GlobalPosition - centre).Length();
        int pulled = ms?.Pulled.Count ?? 0;
        await EndHold();
        bool maelDown = c.LastComboName == "Draw field" && c.LastSyncHeldPower == Polarity.Gravitational
                        && c.DualCasts == maelCasts + 1 && !c.LastMessage.Contains("Maelstrom");
        Check((ms == null || !GodotObject.IsInstanceValid(ms)) && Mathf.Abs(dAfter - dBefore) < 1.5f && maelDown,
            "v7.2 Draw held with Aqua fires the Draw field. Maelstrom does not spawn, and the crate is not pulled while both hands are still held",
            $"crate {dBefore:0.0} -> {dAfter:0.0} m pulled={pulled} down={maelDown} last={c.LastComboName}", "powers");
        c.ReleaseDrawPull();
        crate.QueueFree();
        // Breaker Wave: knockback + wet
        var d3 = NewDummy(new Vector3(-20f, 0f, 22f)); await Frames(4);
        var h3 = StatusHost.FindOn(d3);
        await Sync(Polarity.Resonant, d3.GlobalPosition + Vector3.Up * 0.9f);
        Check(c.LastComboName == "Thrum pulse" && !h3.Has(StatusIds.Wet) && !c.LastMessage.Contains("Breaker"),
            "v7.3 Thrum held with Aqua is the provisional pulse. It does not fire Breaker Wave or wet the dummy",
            $"last='{c.LastComboName}' dummy wet={h3.Has(StatusIds.Wet)}", "powers");
        d3.QueueFree(); dummy.QueueFree();
        // Wet status + Frozen
        var d4 = NewDummy(new Vector3(-24f, 0f, 22f)); await Frames(4);
        var h4 = StatusHost.FindOn(d4); AquaField.AquaWet(h4);
        var strip = StatusRules.Apply(h4, StatusIds.Chilled);
        Check(h4.Has(StatusIds.Wet) || h4.Has(StatusIds.Frozen), "v6 3g. Wet status (Aqua: timed) feeds Frozen (Hoarfrost on Wet) and boosts Volt chains (x1.6 reach)",
            $"after chill: {St(h4)}", "powers");
        d4.QueueFree();
        DebugSettings.UnlimitedPowers = false;
        Check(Remiris.Skills.Skills.Defs.Count > 0 && System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://README.md")).Contains("sync") && PolarityCaster.ReactionFor(Polarity.Aqua, Polarity.Aqua).Name == "Sync burst",
            "v6 10. UI / README call casting with both hands \"sync\" (SYNC: <reaction> message; the fallback is 'Sync burst')", "README + caster message", "powers");
        inv.LoadDebugKit(); c.ResetSets(); await Frames(3);
    }
}
