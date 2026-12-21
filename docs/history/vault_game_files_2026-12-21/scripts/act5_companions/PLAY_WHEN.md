# Act 5 companions: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `a5c_saiya_eve.json` | sc_5_03 | After the accounts, before the gate, if companion.saiya.oath and Saiya is alive. At the household door or wherever the player sleeps | Saiya |
| `a5c_rhen_eve.json` | sc_5_03 | After the accounts, before the gate, if companion.rhen.oath and Rhen is alive | Rhen Windmane |
| `a5c_kaelin_eve.json` | sc_5_03 | After the accounts, before the gate, if companion.kaelin.oath and Kaelin is alive | Kaelin Windreed |
| `a5c_lirael_eve.json` | sc_5_03 | After the accounts, before the gate, if companion.lirael.oath and Lirael is alive and not companion.lirael.left | Lirael Mossvein |
| `a5c_wade_gate.json` | sc_5_04 | At the final gate, if ws.wade_branch=good and companion.wade.oath. He stays outside: the moon is for those who can pass the gate | none (narration card) |
| `a5c_kaelin_tomb.json` | sc_5_01 | In the tomb after the First King's Echo fades, if Kaelin is with the player | Kaelin Windreed |
| `a5c_saiya_hall.json` | sc_5_04 | Entering moon_hall2 (the Cult's scaffold), if saiya is with the player | Saiya |
| `a5c_rhen_hall.json` | sc_5_04 | Entering moon_hall2 (the Cult's scaffold), if rhen is with the player | Rhen Windmane |
| `a5c_kaelin_hall.json` | sc_5_04 | Entering moon_hall2 (the Cult's scaffold), if kaelin is with the player | Kaelin Windreed |
| `a5c_lirael_hall.json` | sc_5_04 | Entering moon_hall2 (the Cult's scaffold), if lirael is with the player | Lirael Mossvein |
| `a5c_saiya_window.json` | sc_5_05 | Talk to saiya in the window room after a5_moon, any time before a commit. Repeats | Saiya |
| `a5c_rhen_window.json` | sc_5_05 | Talk to rhen in the window room after a5_moon, any time before a commit. Repeats | Rhen Windmane |
| `a5c_kaelin_window.json` | sc_5_05 | Talk to kaelin in the window room after a5_moon, any time before a commit. Repeats | Kaelin Windreed |
| `a5c_lirael_window.json` | sc_5_05 | Talk to lirael in the window room after a5_moon, any time before a commit. Repeats | Lirael Mossvein |
| `a5c_saiya_after.json` | sc_5_05 | After the Celestial's tier 3 ends and the player returns to the window room, on Best with ending.ascender=player, if saiya is present | Saiya |
| `a5c_rhen_after.json` | sc_5_05 | After the Celestial's tier 3 ends and the player returns to the window room, on Best with ending.ascender=player, if rhen is present | Rhen Windmane |
| `a5c_kaelin_after.json` | sc_5_05 | After the Celestial's tier 3 ends and the player returns to the window room, on Best with ending.ascender=player, if kaelin is present | Kaelin Windreed |
| `a5c_lirael_after.json` | sc_5_05 | After the Celestial's tier 3 ends and the player returns to the window room, on Best with ending.ascender=player, if lirael is present | Lirael Mossvein |
| `a5c_saiya_after_self.json` | sc_5_05 | After the Celestial's tier 3 ends, on Best with ending.ascender=player and ws.ramiris.shape=saiya, if saiya is present (replaces a5c_saiya_after) | Saiya |
| `a5c_kaelin_after_self.json` | sc_5_05 | After the Celestial's tier 3 ends, on Best with ending.ascender=player and ws.ramiris.shape=kaelin, if kaelin is present (replaces a5c_kaelin_after) | Kaelin Windreed |
| `a5c_lirael_after_self.json` | sc_5_05 | After the Celestial's tier 3 ends, on Best with ending.ascender=player and ws.ramiris.shape=lirael, if lirael is present (replaces a5c_lirael_after) | Lirael Mossvein |
| `a5c_saiya_after_you.json` | sc_5_05 | After the Celestial's tier 3 ends, on Best with ending.ascender=player and ws.ramiris.shape=player, if saiya is present (replaces a5c_saiya_after) | Saiya |
| `a5c_rhen_after_you.json` | sc_5_05 | After the Celestial's tier 3 ends, on Best with ending.ascender=player and ws.ramiris.shape=player, if rhen is present (replaces a5c_rhen_after) | Rhen Windmane |
| `a5c_kaelin_after_you.json` | sc_5_05 | After the Celestial's tier 3 ends, on Best with ending.ascender=player and ws.ramiris.shape=player, if kaelin is present (replaces a5c_kaelin_after) | Kaelin Windreed |
| `a5c_lirael_after_you.json` | sc_5_05 | After the Celestial's tier 3 ends, on Best with ending.ascender=player and ws.ramiris.shape=player, if lirael is present (replaces a5c_lirael_after) | Lirael Mossvein |
| `a5c_saiya_ascend_after.json` | sc_5_05 | Best with ending.ascender=saiya, after her climb (a5_stair_saiya): the player sees the blink. Gives item.saiya_pin | none (narration card) |
