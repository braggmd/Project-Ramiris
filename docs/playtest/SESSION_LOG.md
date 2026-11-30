# Session log schema

One JSON object per line. The first line of every file is `type: session`. Later parts (`_p2`, `_p3`) start with their own session line. A file that hits the cap ends with `type: capped`.

Times (`t`) are seconds since logging turned on. No names, account names, or folder paths are written.

| Field | Meaning |
|---|---|
| `t` | Seconds from the start of this logging session |
| `type` | Event name, below |

`session`: `sha` (12-char git commit, or `unknown`), `date` (`YYYYMMDD_HHMMSS`), `branch`, `version` (the build label), `godot`, `os`, `os_version`, `device` (`Keyboard`, `PlayStation`, `Xbox`, or `Generic`), `screen` `[width, height]`, `difficulty` (`Harsh` or `Easier`).

`cast`: `power` (Pyre, Hoarfrost, Volt, Dawnlight, Draw, Thrum, Aqua), `hand` (`left` or `right`), `weight` (`light` or `heavy`), `mode` (`SPL`, `SPH`, `DC`, `TC`, or `flavor`), `charge_pct` (0–100), `name` (the move name), `twin` (true when Twin-Cast is on).

`hit`: `who` (`player` or a node name), `amount`, `kind` (Generic, Fire, Cold, Shock, Force, Water), `hp_after`, `source`.

`death`: `who`. Written on the same hit that reaches 0 HP. This build has no separate downed state, so there is no `down` line.

`detection`: `who` (the body that just gained sight), `where` `[x,y,z]` of the body it saw, `visibility` (that body's sight multiplier, 1 standing). Written on the frame sight starts, not on every frame it continues.

`beat`: `id` (a festival cutscene beat), `seconds` (time into that cutscene).

`checkpoint`: `id` (the checkpoint name), `seconds` (time into the run).

`teleport`: `cause` (`cast`, `checkpoint`, `respawn`, `room`, or `shift`), `from` `[x,y,z]`, `to` `[x,y,z]`.

`two_hand`: `on`, `hand`, `item` (weapon id).

`reload`: `ok`, `polarity`.

`heal`: `phase` (`apply` when a bandage lands, `none` when there is no bandage), `amount`, `hp_after`.

`embodiment`: `phase` (`start` or `end`), `power`.

`camera`: `mode` (`adult`, `child`, `pullback`, with `+lock` when lock-on is held).

`tuning`: `key`, `from`, `to`, `source`. File loads are not logged.

`scene`: `path` (a `res://` scene).

`room`: `id` (test-room module, such as `combat` or `elements`).

`perf`: `fps`, `frame_ms`. About once a second.

`capped`: the part limit was reached. Earlier lines in that file are still valid.

`seed`: `playthrough_seed` (16 hex digits), `seed_schema_version`, `resolved` (slot id to variant id), `overrides` (slot ids forced by F3 or the command line), `seed_source` (`generated`, `cli`, `f3`, `loaded`, or `default`). Written when a log file opens and again when the seed changes. The picks are not applied to weather, camps, or news.
