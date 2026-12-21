# Act 4: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `a4_counter_starts.json` | sc_4_01 | Right after the bell, if ws.rf.state=open (otherwise the game plays the song alone, with set clock.on in code) | Listener |
| `a4_district_warden.json` | sc_4_02 | When a district slides from tense to locked down and the player is near it; the game names the district | District warden |
| `a4_district_price.json` | sc_4_02 | At the Citadel war table, first night of the Clock | Aldric Sterling |
| `a4_infected_district.json` | sc_4_04 | When the infection takes its first full street; Lirael's line plays only if she is holding the Veil | Lirael Mossvein, then the district warden |
| `a4_edge_prisoner.json` | sc_4_05 | The edge Moment on a good-leaning run (the game picks this or the envoy by the Heart's drift) | Cult prisoner |
| `a4_edge_envoy.json` | sc_4_05 | The edge Moment on an evil-leaning run | Cassius's envoy |
| `a4_door_katrina.json` | sc_4_06 | At the plaza door before Choke 4 | Katrina |
| `a4_wade_door.json` | sc_4_06 | When Wade's health breaks in Choke 4 | Wade Merrick (gesture card) |
| `a4_overtime.json` | sc_4_07 | When every priest but Cassius is dead and the bell's count ends | Rhen Windmane, or the outskirts scout |
| `a4_overtime_won.json` | sc_4_07 | At the race's end if the player won | Rhen Windmane |
| `a4_overtime_lost.json` | sc_4_07 | At the race's end if the player lost; sets ws.overtime_lost | Rhen Windmane |
| `a4_between_doors_a.json` | sc_4_09a | In the city, after two of the first three King's Trials (Pyre, Hoarfrost, Volt) are passed, at the Citadel bell | Bell-keeper |
| `a4_between_doors_b.json` | sc_4_09b | In the city, after two of the second three King's Trials (Aqua, Thrum, Draw) are passed; speaker is Rhen if travelling with the player, else a Spire gate keeper | Rhen Windmane, or a Spire gate keeper |
