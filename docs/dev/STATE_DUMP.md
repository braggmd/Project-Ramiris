# Game-state dump

Written by `--dump-state=PATH`, `scripts/dev/state.sh`, `scripts/dev/shot.sh` (beside the picture) and F2 > Dump state.
One JSON object. `schema` goes up when a field changes meaning. No names, account names or folder paths are written.

| Field | Meaning |
|---|---|
| `schema` | 1 |
| `build` | Build label (commit) |
| `seconds`, `fps` | Time since launch; current frame rate |
| `scene` | The loaded `res://` scene |
| `player.pos` | `[x, y, z]` metres |
| `player.health`, `player.max_health` | |
| `player.child` | true while playing the kid |
| `player.cutscene_lock` | true while a cutscene or card holds the controls |
| `campaign` | null outside the campaign. `chapter` (`lockdown`, `1.1` … `end`), `objective` (the on-screen line), `finished`, `ending` (`best`, `good`, `temp`, `bad`), `deaths`, `seal_integrity`, `card_open`, `card_title`, `enemies[]` (`id`, `name`, `pos`, `health`) |
| `lockdown` | null, or `phase` (Wake … Ended) |
| `cutscene` | null, or `id`, `shot` (1-based), `shots`, `line` |
| `tracks` | `priests_down` (0-6), `trials_done` (0-7), `grammar_pct` (0-100): the three tracks the ending reads |
| `bot_steps` | How many times `--campaign-bot` acted |
| `flags` | Every story flag set, sorted |
