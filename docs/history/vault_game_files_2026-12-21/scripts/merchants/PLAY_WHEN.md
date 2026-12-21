# Merchant conversations: when each file plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `mt_haggle_intro.json` | merchants | The first purchase over 50 marks at any stall | Stall-keeper |
| `mt_garrow_intro.json` | merchants | First visit to the Ring forge | Garrow |
| `mt_verge_trader.json` | merchants | First trade at any outskirts camp or village | Outskirts trader |
| `mt_house_vault.json` | merchants | Once the purse reaches 20,000 (purse.rich) | House factor |
| `mt_kings_purse.json` | merchants | Once the purse reaches 100,000 (purse.kingly), a street rumour | Ring gossip |
