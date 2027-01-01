# CODEMAP (paths under scripts/Remiris/ unless they start with data/ or tools/)

Rewritten 12/16 from the tree as it is. The v6-era map is in `docs/history/CODEMAP_v6.md`.

## Story and quests
| What | Where |
|---|---|
| The campaign driver (New Game to the ending; quest run, set pieces, labyrinths, Open Board, priest fights) | Story/Campaign.cs, split into CampaignPlaces (talks wait at district gates; talk-less quests play their encounters), CampaignHunts (priest hunt steps), CampaignFirstDeath, CampaignYears, CampaignYard, CampaignSaves, CampaignAfter |
| Quest files, quest log and checks (`scene:`, `ws.key=value`, `a|b` alternatives) | data/quests/*.json, Story/QuestLog.cs (QuestData, QuestLog, QuestCheck), Systems/QuestCampaign.cs (route driver, ForThisPlayer), routes data/tests/routes/*.json |
| Chapters over the internal act ids | Story/StoryChapters.cs, data/text/journal_chapters.json |
| Talks | data/dialogue/*.json, Story/Dialogue.cs (load, lint, alts, beats), Story/StoryLint.cs, tools/merge_dialogue_chains.py |
| Talks with no story trigger | data/world/talk_spots.json (tools/gen_talk_spots.py), Systems/TalkSpots.cs, Levels/RegionKitTalkSpots.cs |
| Ambient lines (barks, banter, street lines) | Systems/AmbientLines.cs, data/world/ambient_lines.json |
| Cutscenes | Story/Cutscene.cs, data/cutscenes/*.json, docs/dev/CUTSCENES.md |
| Draft story strings | Story/StoryDraft.cs, data/story/ |
| Knowledge ledger and Remember | Story/KnowledgeLedger.cs, data/story/knowledge.json, Systems/Rewind.cs |
| Saves | Core/SaveSystem.cs, Systems/SaveV2.cs, Systems/SoulSave.cs (New Game+), Story/CampaignSaves.cs |

## Levels
| What | Where |
|---|---|
| Block-out loader (every level, room events, doors) | Levels/Blockout.cs, Levels/BlockoutData.cs, data/levels/*_blockout.json |
| The plaza the campaign runs in | scenes/lumen_ring_plaza.tscn, Levels/PlazaBoot.cs |
| Festival course | Levels/Festival*.cs |
| Slice rooms (Chapter 1-2) | Levels/SliceKit*.cs |
| Labyrinth kits and their room beats | Levels/PyreKit, HoarfrostKit + HoarStory, VoltStory, AquaThrumStory, DrawKit + DrawStory, DawnKit + DawnStory, EchoWalker (the King's echoes), LevelBeats |
| Keeper and boss fights | Levels/KeeperArena, KeeperFightKit, LinesmanFight, ShadowFight, Story/BossMoves*.cs, data/bosses/ |
| The open world level (districts, shops, board, bounties, rooftop runs; dev switch `--level=world`) | Levels/RegionKit*.cs, Levels/RooftopRun.cs |
| The open world round the campaign's plaza (districts open in story order, pocket places lifted, `--no-world`) | Levels/WorldHome.cs, Story/CampaignWorld.cs |

## Play
| What | Where |
|---|---|
| Player, input, pad | Player/PlayerController*.cs, Core/InputActions.cs, Core/PadMap.cs (all pad bindings), UI/Keys.cs (button names on screen) |
| Melee | Combat/ (StanceCombat, martial styles, damage types) |
| Powers and foci | Powers/ (PolarityCaster*, PowerFlair, PowerAura), Systems/Foci.cs |
| Build your own casts (12/29; every power 12/30) | Systems/Casts.cs, data/items/casts.json, Powers/PolarityCasterTwists.cs, UI/CastPage.cs; pictures: `--own-casts` |
| Stealth and awareness (watch openings, search, lose track, ambush, slip) | AI/Perception.cs, AI/EnemyAIAwareness.cs, AI/StealthWorld.cs, Story/StoryAwareness.cs, data/stealth/story_fights.json, UI/HudArcs.cs |
| Foes and AI | AI/ (EnemyAI, Morale, EnemyWard, AI director), Story/Encounters.cs + data/encounters/ |
| Progression | Systems/Growth.cs, Systems/FruitTree.cs, Systems/Builds.cs (what each fruit perk does), Player/SoulProgress.cs, data/progression/ (tools/gen_progression.py, tools/gen_fruit_tree.py) |
| Money | Systems/Purse.cs, Systems/Wealth.cs (cargo runs shelved: Wealth.CargoTrade), Systems/QuestRewards.cs + data/economy/quest_rewards.json |
| Rebuilt city blocks | Systems/CityWorksBlocks.cs (rules, state under works.block.*), Levels/DistrictBlock.cs + RegionKitBlocks.cs (the lane in the world city), UI/BlockPage.cs, data/economy/district_blocks.json and data/dialogue/wb_*.json from tools/gen_district_blocks.py; the three blocks after Tallow Lane are written in tools/district_blocks_more.py, each with its own rule (creep, keeper, crowd) and quest, and the next three in tools/district_blocks_far.py (night, twin, crew), and the last four in tools/district_blocks_heart.py (lamp, petition, deed, vigil); tools/district_blocks_word.py has what each says when word brought them to the lantern at the mouth (CityWorks.Word, Here); UI/MapPage.cs opens on a city sheet with each district's share and living roots (CityWorks.DistrictCount); Debug/BlockBot.cs plays blocks from clear to full (`--chapter=1.3 --block-bot=REPORT --block-bot-skill=0..1 [--block-bot-seek]`); Levels/DistrictDress.cs dresses a district's high street by CityWorks.DistrictStage; ElementLedger.Corrupted keeps the dawn's repairs off ground near a living root; tests tag `block`; pictures: `--block-demo=N` homes filled, `--word-demo` the rest at the lantern |
| The look of rebuilt blocks and break-in buildings | Art/Mason.cs (builds walls, roofs, trim and lamps into two surfaces: solid and glowing), art/toon/mason.gdshader + mason_glow.gdshader (stone, brick, boards, tiles worked out in the shader; windows go dark by day through the global shader value `rm_night`), Art/BlockLook.cs (one style per district; Ruin, Cleared, House, Ground, Festoon, Outside). A new district or trade goes there. Pictures of every street and building from fixed spots: Debug/BlockShots.cs (`--block-shots=DIR --block-shots-ids= --block-shots-stages= --block-shots-hours= --block-shots-view=`); checks: CoreLoopTestBlockLook.cs (tags block, breakin) |
| Older streets and the far city | Art/BlockLookCity.cs (`CityHouse`: a plain house in its district's look, used by Art/ProxyCity.cs on the old footprints), World/Skyline.cs + art/toon/skyline.gdshader (one shared surface for everything far away; the plaza swaps to one mesh past 260 m), World/WorldBatcher.cs (near and far bands). `--old-city` and `--no-skyline` show the former state for comparison; picture ids `high_<district>` and `mid_<district>` |
| Lumen Ring plaza's look | Art/BlockLookPlaza.cs (`BlockLook.Plaza` reads the scene's Level/Theme/Glow boxes, hides them and builds node `PlazaLook`: ring houses, paving, dais, fountains, stalls, lamps, the six named gates; the hidden boxes keep the collision), called by Art/PlazaDress.cs; gate names set in Levels/WorldHome.cs; Levels/Pickups.cs `GlintField` draws every glint as one mesh. `--old-city` shows the former plaza; picture ids `plaza_gate, _walk, _dais, _stalls, _north, _exit, _roof` |
| Quest givers as people | Levels/RegionKitTalkers.cs (`Talker` registers a speaker's post, `TalkerJob` = what they wear by a word in their name; dressed one at a time once they have something to say near the player) |
| The street's people | City/DistrictLife.cs (who is out and why), City/StreetGrid.cs (where they can walk: cells read from collision round the player), Art/StreetCrowd.cs + art/toon/street_crowd.gdshader (drawn on the GPU: one MultiMesh per person-kind from CrowdLooks, walk/run/stand baked once from the townsfolk rig; five kinds whole up close). `--peg-crowd` = the old capsules |
| Warrenkin | CrowdLooks jobs `warrenkin` (home) and `warrenkin_hidden` (the one in the city), kit `f_kin` / `f_kinhood` in SkinnedBody.CastKit; who is one: `Kin` in Levels/RegionKitTalkers.cs; people of the Deep Warren: Levels/WarrenKitPeople.cs. Picture: tests/screenshots.tscn `--kin-sheet` |
| The Deep Warren's valley | Levels/WarrenKitPlace.cs (what stands where, the trodden ways, the gate that rolls aside; the blockout's boxes stay as hidden collision), Art/WarrenLook.cs (the shapes: homes, great burrow, wall, gate, peaks, falls), numbers in data/levels/rabbit_valley_blockout.json. `--old-warren` = the blockout. Picture: tests/screenshots.tscn `--warren-sheet`, optionally `--warren-hours=18.2,12 --warren-ids=village,gate` |
| The inside of the Draw labyrinth | Levels/DrawKitPlace.cs (what stands in each room; the blockout's boxes stay as hidden collision; what moves: the giving floor, the rolling hall, the flying stones, footfall rings), Art/WarrenLookDeep.cs (the shapes: Shell = a room from inside, Tunnel, RootLimb, Slab, Well, Throne), Story/RoadLight.cs `deep_warren` (its dark). `--old-draw` = the grey boxes. Pictures: `--draw-sheet=DIR [--draw-ids=] [--draw-small]`. The Open Board leads here (Campaign.BoardTrial). Test: DrawWalkTest walks it from the gate to the seat (tag levels) |
| The ground of the Shallows and Ironroot (reefs, tree walls, what opens each way) | Levels/GroundWalls.cs (Fence, Stop, Ribbon: hidden collision and drawn walls for any open level), Levels/AquaGround.cs, Levels/ThrumGround.cs (layouts and what each answer opens), Levels/ThrumLongWays.cs (Ironroot's three ways round: roots that open to silence, the hollow stumps, the climb, the hunters' beats), Art/GroundLook.cs (shapes). Tests: tag `labground` (Debug/GroundFlood.cs pours over a level at three heights and finds any way round; `--lab=aqua`, `thrum`, `thrum-walk`). Pictures: `--ground-sheet=DIR [--ground-ids=]` |
| Pack Hunters hunting together | AI/EnemyAIPack.cs (PackHunt: one calls in the player's eye, one rushes from behind; strike the caller in its call and both stand loose); tests tag `pack`, `--pack-table` prints what a pair costs the bot |
| The lanes, yards and small squares between the high streets | tools/gen_side_streets.py (layout, from a `--city-survey` of the city with `--no-side-streets`) into data/world/side_streets.json; Levels/SideStreets.cs raises them, Art/BlockLookYards.cs draws them, squares follow CityWorks.DistrictStage; tests tag `lanes` (`--all-lanes`) |
| The people of the lanes: yard workers, square sellers, small things that happen | data/world/side_streets_life.json (hours, lines); Levels/SideStreetsLife.cs, Levels/SideStreetsMoments.cs, Art/BlockLookCarts.cs; tag `lanelife` |
| The eighteen lane houses that are lived in, and the nine jobs at their doors | tools/gen_lane_homes.py writes data/world/lane_homes.json and data/dialogue/lanejob_*; Levels/SideStreetsHomes.cs, Levels/SideStreetsJobs.cs (rooms and doors: DistrictBlockHomes.cs); tag `lanehomes` |
| The day of those eighteen: water in the morning, food at noon from the district's first stage, the counter at its last | words `DAY` in tools/gen_lane_homes.py; Levels/SideStreetsDay.cs, hours `LaneTrip*` in Shared/Constants.cs; tag `laneday`, pictures `morning_`, `noon_`, `trade_`, `way_<person>`; `--no-lane-day` |
| The day of the people of the rebuilt blocks: one walk each to their district's square, in turn for water, a meal and the counter | Levels/SideStreetsBlockDay.cs; ways data/world/block_ways.json from `--block-demo=9 --block-ways=FILE` (Debug/BlockWays.cs, run again when a block, lane or high street moves); lines tools/gen_block_day.py; tag `blockday`, pictures goes_<person>, goway_<person> |
| What a district's stage changes in its lanes: empty houses nailed up until families move in, prices, five later jobs | Levels/SideStreetsReturn.cs, tools/gen_lane_return.py; jobs with `stage` in tools/gen_lane_homes.py; tag `lanereturn`, pictures nailed_<district>, moving_<district>; `--no-lane-return` |
| Who the returned families are: their names, eighteen rooms, and the light in an empty house's windows | Levels/SideStreetsFamilies.cs, words in tools/gen_lane_return.py, `Mason.Lit`; tag `lanereturn`, pictures famdark_, famlit_, famday_, famroom_<family> |
| What the 36 named people of the lanes think of their district, the returned families' walk to the square, and nine stories overheard at the food carts at noon (what each leaves on its square) | Levels/SideStreetsTales.cs, words in tools/gen_lane_tales.py, looks `TaleThing` in Art/BlockLookCarts.cs, numbers `Tale*`, `View*`, `LaneTreat*` in Shared/Constants.cs; tag `lanetales`, pictures tale_, kept_<district>, `--no-lane-tales` |
| Timing a budget in a test without counting other programs' work | Core/CpuClock.cs (this thread's own CPU time on Linux) |
| The whole rebuilding loop played by a bot in one game (all eleven blocks, prices, families, jobs, a save and load) | Debug/BlockBotCity.cs; `--chapter=1.3 --block-bot=REPORT --block-bot-city [--block-bot-back]` |
| Night in the lanes: lamps, sounds and knocking at closed doors, the watch's lane rounds | data/world/lane_night.json, tools/audio/gen_lane_night.py; Levels/SideStreetsNight.cs, `Lane` patrols in Levels/NightWatch.cs; tag `lanenight`, bot `--night-bot-lanes`; `--no-lane-night` |
| The ground between the blocks: fields, gardens, ponds, paths and the people who work them | tools/gen_city_fields.py (from a `--no-city-fields --city-survey`) into data/world/city_fields.json; Levels/CityFields.cs, Levels/SideStreetsFields.cs, Art/BlockLookFields.cs; tag `fields` |
| Shop counters, homes for sale and the shelter's hatch; places and speakers that ended up inside a wall | Levels/RegionKitDoors.cs (`Settle`, `Room`, `Raise`), looks in Art/BlockLookCarts.cs (`Counter`, `Hatch`); tag `fields` |
| Walking the whole city without a person: holes, pits, places out of reach, bare ground, eye-level pictures | Debug/CityWalk.cs: `--city-walk=FILE`, `--city-eyes-at=X,Z,YAW[,HEIGHT];...`, `--city-near=X,Z` |
| People sit down together: benches on the small squares before supper, friends at each other's table, the sitting pose | data/world/square_evenings.json and talks `sit_*` from tools/gen_square_evenings.py; Levels/SideStreetsEvenings.cs, `Seated` in Characters/HumanRig.cs (pose words sit, sit_talk, sit_eat); tag `evenings`, pictures sit_<person>, visit_<person>; `--no-evenings` |
| Sounds still made by code, to be replaced by recordings | data/audio/replace_list.csv from tools/audio/list_placeholders.py (set `state` to `real` when one is done; `--check`) |
| Homes on the rebuilt blocks that can be entered | Levels/DistrictBlockHomes.cs (door, who is in, the shared meal), Art/BlockLookRooms.cs (the room, a work corner per trade); tests tag `homes`; pictures `--block-shots-ids=home_<person>,door_<person>` |
| The district map (a district or one broken street up close) | UI/MapPageDistrict.cs (words, rows, marks), Levels/CityPlan.cs (the plan, surveyed by rays from the city as it stands); from UI/MapPage.cs's city sheet; pictures `--open-ui=map --map-look=dustveil/kiln_court`; tests tag `block` |
| Walking a labyrinth from its door to its Keeper | Debug/BodyPath.cs (finds a way for a body through a level as it stands, with live physics; `Why` names what stands in the way), Debug/StepWalker.cs (walks it with the player's own buttons; "leap" = a running jump), Tests/CoreLoopTestLabWalk.cs (six labyrinths; tag `labwalk`, `--lab=pyre,volt`, `--lab-trace` prints each stretch). Draw has its own walk in Tests/CoreLoopTestDrawWalk.cs. Every labyrinth begun from the Open Board is its rooms (Campaign.BoardTrial) |
| What each district remembers of the player | Systems/Deeds.cs (rules, state under deeds.* and ws.deeds.*), data/world/deeds.json from tools/gen_deeds.py; heard through Levels/RegionKitTalk.cs, seen in prices, guards and who moves in; people strolling the high streets: Levels/RegionKitStroll.cs; tests: tag deeds, worldhome; bot: --slice-morning |
| Rebuilt districts at work: stalls, beats, supply rounds, stewards, the week's money | Systems/DistrictPosts.cs (rules, state under works.post.* and works.posts.*), data/economy/district_posts.json from tools/gen_district_posts.py; page: UI/BlockPage.cs, on the street: Levels/DistrictBlock.cs (PostLook, NextStop); pictures: --block-demo=N --posts-demo; tag posts |
| The streets at night: curfew, lantern patrols, bells, what the watch learns, witnesses who run for help, the rail line | Systems/NightRules.cs (rules), data/law/night_watch.json, Levels/NightWatch.cs (patrols, bells), Story/LawWitness.cs (witnesses), Levels/CityRail.cs (rail stops, fires doused); tests: tag nightwatch; look: --night-demo; how fair it is: Debug/NightBot.cs, --night-bot crosses every street in seven ways |
| Meters (City standing, Bonds, Heart) | Systems/Meters.cs, Systems/HeartBands.cs |
| Co-op | Coop/ |

## UI
HUD UI/RemirisHud*.cs; pause and pages UI/PauseMenu.cs, PackPage, MapPage, SkillsPage, FruitTreePage, FociPage, KitPage;
talk cards and the talk wheel UI/TalkWheelUi.cs; settings UI/SettingsMenu.cs; menu focus UI/MenuNav.cs; loading cover UI/LoadVeil.cs.

## Dev and tests
| What | Where |
|---|---|
| The suite | Tests/CoreLoopTest*.cs (Check + tag), tests/core_loop_test.tscn, scripts/dev/test.sh, scripts/dev/suite_split.sh, scripts/dev/check.sh |
| Bots | Debug/CrashBot.cs + CrashBotStory.cs (`--crash-bot`), Debug/FightBot.cs (`--fight-bot`), Debug/FightBotParty.cs (`--party-bot=enc_a,enc_b`: story fights with and without a companion, turn about), Debug/FightBotSlice.cs + StepWalker.cs (`--slice-bot`, walks the streets and break-ins), Debug/DevTools.cs (`--campaign-bot`, `--dump-state`, `--shot`) |
| Dev-only text and menus | Core/DevFlag.cs (`--dev`), UI/DebugMenu.cs (F2), Tuning/ (F3, `// PROTOTYPE` numbers in Shared/Constants.cs) |
| Run logs and crash files | Diagnostics/, logs/run_*.log next to the game |
| Data checks | `godot --headless --path . -- --validate-data`, tools/audit_quest_flow*.py, tools/check_first_hours_dialogue.py |
