# Side-activity quests: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `sq_fish_order.json` | Side quest: the fishmonger's order | At Marra's stall on the harbour wall, once the player owns a rod | Marra Dunne |
| `sq_fish_order_done.json` | Side quest: the fishmonger's order | Bringing the glass-eye pike to Marra | Marra Dunne |
| `sq_card_shark.json` | Side quest: the card shark | At the Dustveil tavern, once the player knows Sevens (Act 2 onward) | Tavern keeper |
| `sq_card_shark_won.json` | Side quest: the card shark | After beating Dace at Sevens | Dace Ollery |
| `sq_rabbit_garden.json` | Side quest: the garden gift | Talking to Hesper after the Rabbit Folk entry, if the player owns a home with a garden | Hesper |
| `sq_rabbit_garden_done.json` | Side quest: the garden gift | Bringing the moonbell to Hesper | Hesper |
