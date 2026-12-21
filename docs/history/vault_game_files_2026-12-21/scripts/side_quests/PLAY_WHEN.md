# District side quests: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `sq_lumen_hours.json` | Lumen Ring | Act 1, child, day: the old keeper by the pillar | Pillar keeper |
| `sq_lumen_arcade.json` | Lumen Ring | Acts 2 to 3, at the arcade stalls | Arcade stall-keeper |
| `sq_lumen_halo.json` | Lumen Ring | Act 1 onward, at the foot of the halo viaduct; the Act 4 version once the halo is the last light | Lamplighter |
| `sq_spine_kit.json` | Citadel Spine | Act 1, child, the Spine stair | Guard recruit |
| `sq_spine_bell.json` | Citadel Spine | Acts 2 to 3, hearing the bell ring once too often | Bell-keeper |
| `sq_spine_names.json` | Citadel Spine | Any act, at the names on the Spine stair | Guard widow |
| `sq_crown_son.json` | Crown Terraces | Act 2, teen, when a noble's son presses a letter on the player | House son |
| `sq_crown_credit.json` | Crown Terraces | Acts 2 to 3, at a House steward's desk | House steward |
| `sq_crown_garden.json` | Crown Terraces | Acts 1 to 3 at the garden gate; the Act 4 version when the gate is shut on refugees | Gardener |
| `sq_ink_pages.json` | Inkward | Act 2, a Scholar complaining in the archive | Scholar |
| `sq_ink_copyist.json` | Inkward | Acts 2 to 3, the old copyist's desk | Old copyist |
| `sq_ink_reading.json` | Inkward | Acts 2 to 4, the reading room; the Act 4 version as a shelter or a ruin | Reading teacher |
| `sq_warren_shelter.json` | Warrenrow | Act 1, child, at the debt-shelter door (the Escaped slave origin's goal) | Shelter child |
| `sq_warren_walls.json` | Warrenrow | Acts 1 to 2, a neighbour hearing scratching in her wall | Warrenrow neighbour |
| `sq_warren_bread.json` | Warrenrow | Acts 1 to 3 at the relief hall; the Act 4 version as a refuge or a Binder pickup | Relief hall cook |
| `sq_dust_stair.json` | Dustveil | Act 1, child, the cat behind the rope stall (the Orphan origin's goal) | Narration |
| `sq_dust_fence.json` | Dustveil | Acts 2 to 3, night, two crews arguing | Syndicate crew boss |
| `sq_dust_lamps.json` | Dustveil | Acts 2 to 4, a Tapper with stolen power-credit; the Act 4 version when Dustveil is the first to go dark | Tapper |
| `sq_vein_whistle.json` | Veinworks | Act 1 onward, a crane crew | Crane foreman |
| `sq_vein_shift.json` | Veinworks | Acts 2 to 3, at the shift roll | Shift foreman |
| `sq_vein_gate.json` | Veinworks | Act 2 before the Beast assault; the Act 4 version when the gate decides Veinworks' power | Gatekeeper |
