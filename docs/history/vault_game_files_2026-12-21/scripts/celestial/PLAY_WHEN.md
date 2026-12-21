# The Celestial fight: when each line plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `cel_notice.json` | Moon prison, tier 1 to 2 | stair_of_seven: socket 7 lit with the player on the top step (celestial.json endsWhen) | Narration |
| `cel_tear.json` | celestial_sky, tier 2 start | On entering tier 2 (best route, Awakened player or Saiya) | The Celestial, then narration |
| `cel_t2_sky_tear.json` | celestial_sky, tier 2 | Tier 2, stage 0, adds sky_tear. | The Celestial |
| `cel_t2_horizon_fold.json` | celestial_sky, tier 2 | Tier 2, stage 1, adds horizon_fold. | The Celestial |
| `cel_t2_pull_down.json` | celestial_sky, tier 2 | Tier 2, stage 2, adds pull_down: it drags both of them down into the land. | The Celestial |
| `cel_t2_step_through.json` | celestial_sky, tier 2 | First time only. | The Celestial |
| `cel_t2_caught.json` | celestial_sky, tier 2 | Two variants, never twice in a row, at most once a minute. | The Celestial |
| `cel_t2_summit.json` | celestial_sky, tier 2 | Once, at 50% health, if moon.summit_watched. | The Celestial |
| `cel_sin_wrath.json` | celestial_sky / celestial_crater | When a wrath move fires; once per fight | The Celestial (one voice) |
| `cel_sin_envy.json` | celestial_sky / celestial_crater | When a envy move fires; once per fight | The Celestial (one voice) |
| `cel_sin_greed.json` | celestial_sky / celestial_crater | When a greed move fires; once per fight | The Celestial (one voice) |
| `cel_sin_sloth.json` | celestial_sky / celestial_crater | When a sloth move fires; once per fight | The Celestial (one voice) |
| `cel_sin_gluttony.json` | celestial_sky / celestial_crater | When a gluttony move fires; once per fight | The Celestial (one voice) |
| `cel_sin_desire.json` | celestial_sky / celestial_crater | When a desire move fires; once per fight | The Celestial (one voice) |
| `cel_sin_pride.json` | celestial_sky / celestial_crater | When a pride move fires; once per fight | The Celestial (one voice) |
| `cel_crash.json` | celestial_crater, tier 3 start | On landing (pull_down finished) | Narration, then the Celestial |
| `cel_t3_paper_ground.json` | celestial_crater, tier 3 | Stage 0 | The Celestial |
| `cel_t3_sin_storm.json` | celestial_crater, tier 3 | Stage 1 | The Celestial |
| `cel_t3_frozen.json` | celestial_crater, tier 3 | First pass-through on a frozen person | The Celestial |
| `cel_stalemate.json` | celestial_crater, stalemate | Both health bars locked (stalemateAtPct) | Narration, then the Celestial |
| `cel_last_word.json` | celestial_crater, after a5_ramiris_* | Best only, immediately after a5_ramiris_<ws.ramiris.shape> | none (narration card) |
