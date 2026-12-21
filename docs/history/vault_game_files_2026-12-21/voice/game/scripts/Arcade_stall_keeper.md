POSITION Voice recording script v2 (Claude): OPTION, paper only. Exported from the game's own line files by `Claude/scripts/voice_export_game.py`; re-run after any line change. Words are Luna's to rewrite; casting is Oriid's.

**Arcade stall-keeper** · supporting role · casting's call · adult

Voice: friendly patter with an edge of business. Range in these lines: matter-of-fact, warm, curious. 10 cues, 81 words, about 0.6 minutes clean.


# Arcade stall-keeper: recording script


### City side quests · `sq_lumen_arcade`

**sq_lumen_arcade:open** · P3 side and world · matter-of-fact, 3/5 · about 4.8 s (max 7)
> Three of us owe the same lender. That's what scares me.

- Before: (opens the talk)
- Direction: plain and present, at arm's length from the player; in character, not performed

**sq_lumen_arcade:r1** · P3 side and world · matter-of-fact, 3/5 · about 1.2 s (max 3)
> Talk anyway.

- Before: Arcade stall-keeper: Three of us owe the same lender. He's patient. That's what scares me.
- Direction: plain and present, at arm's length from the player; in character, not performed

**sq_lumen_arcade:r2** · P3 side and world · matter-of-fact, 3/5 · about 2.0 s (max 4)
> Nobody's been in it.

- Before: Arcade stall-keeper: He'll laugh. Talk anyway.
- Direction: plain and present, at arm's length from the player; in character, not performed


### City side-quest chains · `ch_lender_1`

**ch_lender_1:a** · P3 side and world · matter-of-fact, 3/5 · about 2.4 s (max 4)
> Not once in six years.

- Before: (opens the talk)
- Direction: plain and present, at arm's length from the player; in character, not performed

**ch_lender_1:b** · P3 side and world · matter-of-fact, 3/5 · about 5.2 s (max 8)
> That's the question, isn't it. Nobody's patient for six years for nothing.

- Before: Arcade stall-keeper: He never asks for it back. Not once in six years. He just smiles and writes it down.
- Direction: plain and present, at arm's length from the player; in character, not performed

**ch_lender_1:c** · P3 side and world · warm, 3/5 · about 3.2 s (max 5)
> Kind men don't keep ledgers that thick.

- Before: Arcade stall-keeper: That's the question, isn't it. Nobody's patient for six years for nothing.
- Direction: a smile you can hear, nothing sweet

**ch_lender_1:d** · P3 side and world · matter-of-fact, 3/5 · about 2.0 s (max 4)
> Nobody's been in it.

- Before: Arcade stall-keeper: That's the question, isn't it. Nobody's patient for six years for nothing.
- Direction: plain and present, at arm's length from the player; in character, not performed


### quest_talk · `qd_sq_lumen_arcade_turn`

**qd_sq_lumen_arcade_turn:a** · P3 side and world · curious, 3/5 · about 1.6 s (max 3)
> Was that you?

- Before: (opens the talk)
- Direction: lift on the last word, do not over-sell the question

**qd_sq_lumen_arcade_turn:b** · P3 side and world · matter-of-fact, 3/5 · about 6.8 s (max 10)
> Half. I can live on half. My mother will want to kiss you. Don't let her.

- Before: Arcade stall-keeper: His men came down the stair like a sack of bricks. Was that you?
- Direction: plain and present, at arm's length from the player; in character, not performed

**qd_sq_lumen_arcade_turn:c** · P3 side and world · matter-of-fact, 3/5 · about 7.2 s (max 10)
> A crook. Like a herdsman. ...I know who buys like that. Everyone does, and nobody says it.

- Before: Arcade stall-keeper: Half. I can live on half. My mother will want to kiss you. Don't let her.
- Direction: a real pause at the dots
