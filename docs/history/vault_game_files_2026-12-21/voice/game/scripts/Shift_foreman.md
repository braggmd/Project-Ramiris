POSITION Voice recording script v2 (Claude): OPTION, paper only. Exported from the game's own line files by `Claude/scripts/voice_export_game.py`; re-run after any line change. Words are Luna's to rewrite; casting is Oriid's.

**Shift foreman** · supporting role · casting's call · adult

Voice: natural and conversational; a real person at a real distance. Range in these lines: matter-of-fact, curious. 8 cues, 74 words, about 0.5 minutes clean.


# Shift foreman: recording script


### City side quests · `sq_vein_shift`

**sq_vein_shift:open** · P3 side and world · matter-of-fact, 3/5 · about 4.8 s (max 7)
> Three names didn't answer. Same three names that owed the Almoner.

- Before: (opens the talk)
- Direction: plain and present, at arm's length from the player; in character, not performed

**sq_vein_shift:r1** · P3 side and world · matter-of-fact, 3/5 · about 4.8 s (max 7)
> Last seen at the relief hall. That was a week ago.

- Before: Shift foreman: Three names didn't answer. Same three names that owed the Almoner.
- Direction: plain and present, at arm's length from the player; in character, not performed

**sq_vein_shift:r2** · P3 side and world · matter-of-fact, 3/5 · about 2.4 s (max 4)
> Not these. They had children.

- Before: Shift foreman: Last seen at the relief hall. That was a week ago.
- Direction: plain and present, at arm's length from the player; in character, not performed


### Street events · `ev_vein_shift`

**ev_vein_shift:open** · P3 side and world · curious, 3/5 · about 2.4 s (max 4)
> Osric. Osric? Hessel. Brant. Nobody?

- Before: (opens the talk)
- Direction: lift on the last word, do not over-sell the question

**ev_vein_shift:r1** · P3 side and world · matter-of-fact, 3/5 · about 2.4 s (max 4)
> All three owed the Almoner.

- Before: Shift foreman: Osric. Osric? Hessel. Brant. Nobody?
- Direction: plain and present, at arm's length from the player; in character, not performed


### quest_talk · `qd_sq_vein_shift_turn`

**qd_sq_vein_shift_turn:a** · P3 side and world · curious, 3/5 · about 4.4 s (max 7)
> Their tools. Their names on her list. Where are they?

- Before: (opens the talk)
- Direction: lift on the last word, do not over-sell the question

**qd_sq_vein_shift_turn:b** · P3 side and world · matter-of-fact, 3/5 · about 4.4 s (max 7)
> Then I'm coming. Don't argue. I'm their foreman, I'm coming.

- Before: Shift foreman: Their tools. Their names on her list. Where are they?
- Direction: plain and present, at arm's length from the player; in character, not performed

**qd_sq_vein_shift_turn:c** · P3 side and world · matter-of-fact, 3/5 · about 7.2 s (max 10)
> ...Hammers and pry bars. If anyone in brown walks onto my floor, they don't walk off it.

- Before: Shift foreman: Then I'm coming. Don't argue. I'm their foreman, I'm coming.
- Direction: a real pause at the dots
