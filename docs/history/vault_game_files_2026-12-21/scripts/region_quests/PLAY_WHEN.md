# Region quest conversations: when each plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `rq_crowns_1.json` | Verdant Crowns, Smoke Survey | Act 1, after the notice in the Daymarket is read | Mattis Glen |
| `rq_groves_1.json` | Whispering Groves, Chime Road | Acts 1 to 3, at the grove road after the first Chime Storm | Sorrel |
| `rq_ice_1.json` | Ice range, Frozen Toll | After the Ice Dungeon, if Edda Lorn was freed (otherwise speaker: Ice cutter) | Edda Lorn |
| `rq_reach_1.json` | Endless Reach, Thunder Road | Act 2 on, at the city stable, if the Windborne Door has not played | Stable hand |
| `rq_sea_1.json` | Azure Expanse, Drowned Bell | Act 2 on, at the city docks at low tide | Maren Shoal |
| `rq_veil_1.json` | Verdant Veil, Walking Wood | Act 3, on the Veil floor near the canopy villages | Bryn |
| `rq_ice_5.json` | Ice range, Frozen Toll step 5 | After the Skirler roost is cleared, back at the cutters' camp | Old Brannoch |
| `rq_reach_deserter.json` | Endless Reach local quest | Act 2 on, at a Clan family's camp on the Herd's Highway | Deserter |
| `rq_sea_4.json` | Azure Expanse, Drowned Bell step 4 | Act 2 on, aboard the Legion's hulk once the bell is raised | Legion captain |
| `rq_peaks_runner.json` | Frostshatter local quest | Act 3 on, at the Warrenkin's deepest warren, after the gate is open | Warrenkin youth |
| `rq_crowns_2.json` | Verdant Crowns, Smoke Survey | At the cut stair, rq.crowns.1. Sets rq.crowns.2 on the climb | Mattis Glen |
| `rq_crowns_3.json` | Verdant Crowns, Smoke Survey | At the dead watch-hut, after the two thralls fall | Mattis Glen |
| `rq_crowns_4.json` | Verdant Crowns, Smoke Survey | On the observatory roof at dusk, rq.crowns.3. Sets rq.crowns.4 and fills the Crowns map | Mattis Glen |
| `rq_crowns_5.json` | Verdant Crowns, Smoke Survey | At the quarry office, rq.crowns.4. Sets rq.crowns.5, rq.crowns.done and adds the Chandler clue to the hunt board. Mattis becomes a Daymarket map-seller | Mattis Glen |
| `rq_crowns_kids.json` | Verdant Crowns local quest | Act 1 on, at the observatory ledge at night | Scholar child |
| `rq_crowns_quarry.json` | Verdant Crowns local quest | Act 1 on, at the quarry face. Sets rq.crowns.quarry when he is out; the crew gives a discount on stone and a nod in the Daymarket | Quarry foreman |
| `rq_groves_2.json` | Whispering Groves, Chime Road | In the singing hollow during a Chime Storm, rq.groves.1. Sets rq.groves.2 when the Shard surfaces | Sorrel |
| `rq_groves_3.json` | Whispering Groves, Chime Road | At the old listening post, rq.groves.2. Sets rq.groves.3 and the codex entry for the Warren Corps | Shard voice |
| `rq_groves_4.json` | Whispering Groves, Chime Road | On the shrine path, rq.groves.3 | Sorrel |
| `rq_groves_5.json` | Whispering Groves, Chime Road | At the Whispering Shrine, rq.groves.4. Sets rq.groves.5, rq.groves.done and the Grove Wardens' Errand | Matron Silverwhisper |
| `rq_groves_lost.json` | Whispering Groves local quest | During a Chime Storm, on the grove road | Pilgrim |
| `rq_groves_blight.json` | Whispering Groves local quest | Acts 2 to 3, at the grey ring. Sets rq.groves.blight when the censer is dug up; the ring greens over a week | Grove Warden |
| `rq_ice_2.json` | Ice range, Frozen Toll | At the toll bridge, rq.ice.1 (speaker: Ice cutter if Edda wasn't freed). Sets rq.ice.2 across | Edda Lorn |
| `rq_ice_3.json` | Ice range, Frozen Toll | At the hermit's cave, rq.ice.2. Sets rq.ice.3 | Old Brannoch |
| `rq_ice_4.json` | Ice range, Frozen Toll | At the Skirler roost, rq.ice.3. After the roost is cleared, sets rq.ice.4 and a Chandler clue | Ice cutter |
| `rq_ice_statue.json` | Ice range local quest | After the Ice Dungeon, at the cutters' hamlet. Sets rq.ice.statue when the Shard is handed to a Scholar | Climber's sister |
| `rq_ice_springs.json` | Ice range local quest | After the Ice Dungeon, at the hot springs. The path opens between the 11th and 13th hour. Sets rq.ice.springs inside | Ice cutter |
| `rq_reach_2.json` | Endless Reach, Thunder Road | At the Scarred Basin, rq.reach.1. Sets rq.reach.2 when the ruin door opens | Hollis Dray |
| `rq_reach_3.json` | Endless Reach, Thunder Road | In the basin ruin, rq.reach.2. Sets rq.reach.3 and a Field Grammar fragment | Relay log |
| `rq_reach_4.json` | Endless Reach, Thunder Road | At the Shepherd's pens, rq.reach.3. Sets rq.reach.4, freed beasts, and the Shepherd's convoy clue | Hollis Dray |
| `rq_reach_5.json` | Endless Reach, Thunder Road | At the herd bull's ground, rq.reach.4 (speaker: Hollis Dray if Rhen isn't with the player) | Rhen Windmane |
| `rq_reach_6.json` | Endless Reach, Thunder Road | On Thunder's Crown during a storm, rq.reach.5. Sets rq.reach.6, rq.reach.done; fills the Reach map. Hollis becomes a road trader | Hollis Dray |
| `rq_reach_birds.json` | Endless Reach local quest | Act 2 on, at the lightning tree before a storm. Sets rq.reach.birds if the nest survives the storm | Clan child |
| `rq_sea_2.json` | Azure Expanse, Drowned Bell | At the Shallows reef cave, rq.sea.1. Sets rq.sea.2 inside | Maren Shoal |
| `rq_sea_3.json` | Azure Expanse, Drowned Bell | In the sunken chapel, rq.sea.2. Sets rq.sea.3 and the codex entry for the King's fleet | Maren Shoal |
| `rq_sea_5.json` | Azure Expanse, Drowned Bell | In the Veils, rq.sea.4 | Maren Shoal |
| `rq_sea_koi.json` | Azure Expanse local quest | Act 2 on, at the Reefborn jetty at dusk. Sets rq.sea.koi when the Cult censer on the channel floor is found | Reefborn child |
| `rq_sea_whale.json` | Azure Expanse local quest | Act 2 on, at the sandbar. Sets rq.sea.whale when it floats; Stormcaller standing up one step | Stormcaller |
| `rq_veil_2.json` | Verdant Veil, Walking Wood | In the canopy, rq.veil.1. Sets rq.veil.2 when the road is tied | Bryn |
| `rq_veil_3.json` | Verdant Veil, Walking Wood | In the canopy village, rq.veil.2. Sets rq.veil.3 and the Verdant Kin Door | Elder Thornwhisper |
| `rq_veil_4.json` | Verdant Veil, Walking Wood | At the Veil's Wound, rq.veil.3. Sets rq.veil.4 when the pipe is cut, and the Mender clue | Bryn |
| `rq_veil_5.json` | Verdant Veil, Walking Wood | At the Wound's edge, rq.veil.4. Sets rq.veil.5, rq.veil.done, the Veil waystone and clean water for the canopy villages. Lirael's test plays after this if she is present | Elder Thornwhisper |
| `rq_veil_seed.json` | Verdant Veil local quest | Act 3 on, in a canopy village. Sets rq.veil.seed when planted in a dusk gap | Seed-keeper |
| `rq_veil_stone.json` | Verdant Veil local quest | Act 3 on, on the forest floor. The player walks at half speed with no casting while carrying. Sets rq.veil.stone at the village | Kin scout's brother |
| `rq_peaks_anchor.json` | Frostshatter local quest | Act 3 on, at the anchor stone above the deepest warren | Warrenkin singer |
