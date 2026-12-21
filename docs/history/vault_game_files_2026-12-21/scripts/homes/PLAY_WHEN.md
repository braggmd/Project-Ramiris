# Home-buying: when each conversation plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `hm_crowns_quarry_cottage.json` | verdant_crowns home | Act 2 on, talking to the quarry widow in quarry_village with the gate in property.json met. Takes 600 marks | Quarry widow |
| `hm_groves_warden_lodge.json` | whispering_groves home | Act 2 on, talking to the grove quartermaster in warden_village with the gate in property.json met. Takes 900 marks | Grove quartermaster |
| `hm_groves_warden_lodge_closed.json` | whispering_groves home | Asking about the home before the gate is met | Grove quartermaster |
| `hm_ice_cutters_hut.json` | ice_range home | Act 2 on, talking to the cutters' headman in cutters_hamlet with the gate in property.json met. Takes 400 marks | Cutters' headman |
| `hm_reach_clan_tent.json` | endless_reach home | Act 2 on, talking to the clan tent-keeper in windborne_camp with the gate in property.json met. Takes ten bundles of barter goods | Clan tent-keeper |
| `hm_reach_clan_tent_closed.json` | endless_reach home | Asking about the home before the gate is met | Clan tent-keeper |
| `hm_shallows_stilt_house.json` | azure_shallows home | Act 2 on, talking to the reefborn net-mender in reefborn_village with the gate in property.json met. Takes 1200 marks | Reefborn net-mender |
| `hm_shallows_stilt_house_closed.json` | azure_shallows home | Asking about the home before the gate is met | Reefborn net-mender |
| `hm_veil_canopy_room.json` | verdant_veil home | Act 2 on, talking to the canopy weaver in canopy_village with the gate in property.json met. Takes 1500 marks | Canopy weaver |
| `hm_veil_canopy_room_closed.json` | verdant_veil home | Asking about the home before the gate is met | Canopy weaver |
| `hm_outskirts_city_house.json` | outskirts_city home | Act 2 on, at the outskirts clerk's office. Takes 2000 | Outskirts clerk |
| `hm_city_agent.json` | City, House agent | Act 2 on, at the House agent's office. The buy screens follow property.json homes and businesses | House agent |
| `hm_city_bought.json` | City, House agent | After any home.owned.<id>.<district> set in the city | House agent |
| `hm_estate.json` | City, House agent | Asking about the estate. Needs House standing (trusted); the loan sets ws.debt.<house> | House agent |
| `hm_payment_missed.json` | Any owned home | On the first and second missed payment (the line says 'That's two' on the second) | House runner |
| `hm_seized.json` | Any owned home | After the third missed payment. Sets home.seized.<id>; the buyback job clears it | House agent |
