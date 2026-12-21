# Guarded places: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `gate_windborne_door.json` | endless_reach | At the way into the Clan's horse lines and the elders' fire | Hadda Rhenmark |
| `gate_windborne_pay.json` | endless_reach | Near the Clan's horse lines and the elders' fire, after a refusal (or any time) | Arlo |
| `gate_windborne_heard.json` | endless_reach | Detected while sneaking into the Clan's horse lines and the elders' fire | Night rider |
| `gate_windborne_reckoning.json` | endless_reach | Leaving the Clan's horse lines and the elders' fire after a paid, heard or forced way in | Hadda Rhenmark |
| `gate_reefborn_door.json` | azure_shallows | At the way into the stilt houses and the net halls over the warm pools | Mother Sela |
| `gate_reefborn_pay.json` | azure_shallows | Near the stilt houses and the net halls over the warm pools, after a refusal (or any time) | Odo |
| `gate_reefborn_heard.json` | azure_shallows | Detected while sneaking into the stilt houses and the net halls over the warm pools | Net-watcher |
| `gate_reefborn_reckoning.json` | azure_shallows | Leaving the stilt houses and the net halls over the warm pools after a paid, heard or forced way in | Mother Sela |
| `gate_flame_door.json` | old_castle_town | At the way into the Veiled Flame's halls under the King's house | Ser Mirela Vost |
| `gate_flame_pay.json` | old_castle_town | Near the Veiled Flame's halls under the King's house, after a refusal (or any time) | Bram |
| `gate_flame_heard.json` | old_castle_town | Detected while sneaking into the Veiled Flame's halls under the King's house | Veiled knight |
| `gate_flame_reckoning.json` | old_castle_town | Leaving the Veiled Flame's halls under the King's house after a paid, heard or forced way in | Ser Mirela Vost |
| `gate_vaults_door.json` | civic_heart | At the way into the record vaults under the Council Hall | Sergeant Ilse Dorn |
| `gate_vaults_pay.json` | civic_heart | Near the record vaults under the Council Hall, after a refusal (or any time) | Wen |
| `gate_vaults_heard.json` | civic_heart | Detected while sneaking into the record vaults under the Council Hall | Vault guard |
| `gate_vaults_reckoning.json` | civic_heart | Leaving the record vaults under the Council Hall after a paid, heard or forced way in | Sergeant Ilse Dorn |
