# Street events: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `ev_lumen_glasses.json` | Street events | Act 1, child, day, Lumen Ring. Director tag: give; leads to sq_lumen_hours | Pillar keeper |
| `ev_lumen_race.json` | Street events | Any act, child or teen, day. Director tag: plain | Ring child |
| `ev_lumen_horn.json` | Street events | Act 2+, Lumen Ring. Director tag: take; leads to sq_lumen_arcade | Stall-keeper |
| `ev_lumen_preacher.json` | Street events | Acts 1 to 3, Lumen Ring. Director tag: plain; Almoner trail | Grey-robed speaker |
| `ev_lumen_lamp.json` | Street events | Act 3+, night. Director tag: plain; leads to sq_lumen_halo | Lamplighter |
| `ev_spine_helmet.json` | Street events | Act 1, child, Spine stair. Director tag: give; leads to sq_spine_kit | Guard recruit |
| `ev_spine_bell.json` | Street events | Acts 2 to 3. Director tag: plain; leads to sq_spine_bell | Passer-by |
| `ev_spine_carver.json` | Street events | Any act, the names stair. Director tag: give; leads to sq_spine_names | Guard widow |
| `ev_spine_bribe.json` | Street events | Act 2+, adult. Director tag: take | Gate sergeant |
| `ev_crown_letter.json` | Street events | Act 2, teen. Director tag: plain; leads to sq_crown_son | House son |
| `ev_crown_duel.json` | Street events | Act 2+, Crown Terraces. Director tag: take | Bettor |
| `ev_crown_gate.json` | Street events | Acts 1 to 3, child. Director tag: plain; leads to sq_crown_garden | Gardener |
| `ev_crown_servant.json` | Street events | Any act, Crown Terraces. Director tag: take | Servant |
| `ev_crown_carriage.json` | Street events | Act 2+, Crown Terraces. Director tag: give | Lady in a carriage |
| `ev_ink_pages.json` | Street events | Act 2+, Inkward. Director tag: plain; leads to sq_ink_pages | Scholar |
| `ev_ink_copyist.json` | Street events | Act 2+, Inkward. Director tag: give; leads to sq_ink_copyist | Old copyist |
| `ev_ink_glyph.json` | Street events | Act 2+, Inkward. Director tag: plain; leads to fl_scholars_door | Door glyph |
| `ev_ink_scholars.json` | Street events | Act 3+, Inkward. Director tag: plain | Scholar |
| `ev_warren_knock.json` | Street events | Act 1, child, Warrenrow. Director tag: plain; leads to sq_warren_shelter | Warrenrow child |
| `ev_warren_wall.json` | Street events | Acts 1 to 2. Director tag: plain; leads to sq_warren_walls | Warrenrow neighbour |
| `ev_warren_bread.json` | Street events | Acts 1 to 3, the relief hall. Director tag: give; leads to sq_warren_bread | Man in the bread line |
| `ev_warren_debt.json` | Street events | Any act, adult. Director tag: give or take | Debt collector |
| `ev_dust_pickpocket.json` | Street events | Act 1+, Dustveil. Director tag: take; leads to fl_syndicate_door | Pickpocket |
| `ev_dust_cat.json` | Street events | Act 1, child. Director tag: plain; leads to sq_dust_stair | Narration |
| `ev_dust_crews.json` | Street events | Act 2+, night. Director tag: plain; leads to sq_dust_fence | Crew boss |
| `ev_dust_lamp.json` | Street events | Act 2+, night. Director tag: give or take; leads to sq_dust_lamps | Tapper |
| `ev_dust_cells.json` | Street events | Act 2, Dustveil cells. Director tag: take | Cell guard |
| `ev_vein_whistle.json` | Street events | Act 1+, Veinworks. Director tag: plain; leads to sq_vein_whistle | Crane foreman |
| `ev_vein_shift.json` | Street events | Act 2+. Director tag: plain; leads to sq_vein_shift | Shift foreman |
| `ev_vein_winch.json` | Street events | Act 2, before the Beast assault. Director tag: give; leads to sq_vein_gate | Gatekeeper |
| `ev_vein_payroll.json` | Street events | Act 2+, adult. Director tag: take | Payroll guard |
| `ev_reach_rider.json` | Street events | Act 2+, the Reach. Director tag: give or take; Windborne Door | Wounded rider |
| `ev_reach_herd.json` | Street events | Act 2+. Director tag: plain; Windborne Errand | Herder |
| `ev_reach_storm.json` | Street events | Any act, storm. Director tag: plain | Storm-caller |
| `ev_grove_blight.json` | Street events | Act 2+. Director tag: give; Grove Wardens Door | Grove Warden |
| `ev_grove_shard.json` | Street events | Act 3+. Director tag: plain; Kaelin's meet | Whisper Shard |
| `ev_veil_spring.json` | Street events | Act 2+. Director tag: give; Verdant Kin Door | Kin healer |
| `ev_shore_wreck.json` | Street events | Act 2+, the coast. Director tag: plain; sea groups Door | Reefborn diver |
| `ev_band_stone.json` | Street events | Act 2+, calcification band. Director tag: take | White-stone figure |
| `ev_pens_cold.json` | Street events | Act 2+. Director tag: plain; the Shepherd's pens | Cold door |
| `ev_dark_binder.json` | Street events | Act 4, any dark district. Director tag: give | Woman, carried |
| `ev_dark_looters.json` | Street events | Act 4, Crown Terraces. Director tag: give or take | Looter |
| `ev_dark_halo.json` | Street events | Act 4, Lumen Ring. Director tag: give | Lamplighter |
| `ev_dark_boats.json` | Street events | Act 4, Dustveil or Veinworks. Director tag: give or take | Smuggler |
| `ev_dark_child.json` | Street events | Act 4, Warrenrow. Director tag: give | Lost child |
