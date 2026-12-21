# Embodiment and power growth: when each line plays

[DRAFT - Claude] One line per conversation file: the scene it belongs to, when the game should start it, and the speaker name to pass to `Converse`. Heart tags are on options as `"heart": "good"` or `"evil"` (absent = neither). `road` and `major_choice` are extra fields for the Compass and for the Major choices list (`Claude/story/Major_choices_v1_OPTION.md`); the loader ignores them today. A file-level `need` list (additive, 2026-12-03) holds checks that must all hold for the file to play; each check is a flag, `!flag`, or `a|b` for either.

| File | Scene | When it plays | Speaker |
|---|---|---|---|
| `emb_first_surge.json` | Pyre, the Keeper's cellar | Cinder Warden phase 2 start, or player health under 30%; sets emb.first and emb.pyre.known | Narration |
| `emb_first_after.json` | Pyre, the Keeper's cellar | After bs_keeper_cinder_warden_defeat, if emb.first; before lf_pyre_keeper_after | The First King (voice) |
| `emb_first_hoarfrost.json` | Anywhere, after power.hoarfrost | First Embodiment hold with Hoarfrost; sets emb.hoarfrost.known | none (narration card) |
| `emb_first_volt.json` | Anywhere, after power.volt | First Embodiment hold with Volt; sets emb.volt.known | none (narration card) |
| `emb_first_aqua.json` | Anywhere, after power.aqua | First Embodiment hold with Aqua; sets emb.aqua.known | none (narration card) |
| `emb_first_thrum.json` | Anywhere, after power.thrum | First Embodiment hold with Thrum; sets emb.thrum.known | none (narration card) |
| `emb_first_dawnlight.json` | Anywhere, after power.dawnlight | First Embodiment hold with Dawnlight; sets emb.dawnlight.known | none (narration card) |
| `emb_first_draw.json` | Anywhere, after power.draw | First Embodiment hold with Draw; sets emb.draw.known | none (narration card) |
| `emb_deepen_run.json` | Any crystal shrine | Deepening any element to Run; sets emb.<element>.depth=run | Shrine-keeper |
| `emb_deepen_flood.json` | Any crystal shrine | Deepening any element to Flood; sets emb.<element>.depth=flood | Shrine-keeper |
| `emb_deepen_brim.json` | Any crystal shrine | Deepening any element to Brim; sets emb.<element>.depth=brim | Shrine-keeper |
| `emb_overspent.json` | Anywhere | First time the meter empties during a hold; sets emb.overspent_once | Narration |
| `emb_two_at_once.json` | Old Castle yard | First Veiled Edge, after the Keeper calling | Brother Wren |
| `emb_seen_child.json` | Anywhere with people | Player embodied within 12 m of a child (crowd director) | Child |
| `emb_seen_child_copy.json` | Anywhere with people | Player embodied within 12 m of a child (crowd director) | Child |
| `emb_seen_parent.json` | Anywhere with people | Player embodied within 12 m of a parent (crowd director) | Parent |
| `emb_seen_elder.json` | Anywhere with people | Player embodied within 12 m of a elder (crowd director) | Elder |
| `emb_seen_stall.json` | Anywhere with people | Player embodied within 12 m of a stall-keeper (crowd director) | Stall-keeper |
| `emb_seen_guard.json` | Anywhere with people | Player embodied within 12 m of a city guard (crowd director) | City Guard |
| `emb_seen_guard_known.json` | Anywhere with people | Player embodied within 12 m of a city guard (crowd director) | City Guard |
| `emb_seen_scholar.json` | Anywhere with people | Player embodied within 12 m of a scholar (crowd director) | Scholar |
| `emb_seen_drunk.json` | Anywhere with people | Player embodied within 12 m of a tavern regular (crowd director) | Tavern regular |
| `emb_seen_cultist.json` | Anywhere with people | Player embodied within 12 m of a cultist (crowd director) | Cultist |
| `emb_seen_cult_adept.json` | Anywhere with people | Player embodied within 12 m of a cult adept (crowd director) | Cult adept |
| `emb_seen_windborne.json` | Anywhere with people | Player embodied within 12 m of a windborne rider (crowd director) | Windborne rider |
| `emb_seen_rabbit.json` | Anywhere with people | Player embodied within 12 m of a rabbit folk elder (crowd director) | Rabbit Folk elder |
| `emb_seen_knight.json` | Anywhere with people | Player embodied within 12 m of a veiled knight (crowd director) | Veiled knight |
| `emb_seen_after_seal.json` | The city, after the Seal Break | Player embodied near a crowd, after ws.seal_broken | Townsfolk |
| `emb_first_public.json` | Lower Ring, after Pyre | First Embodiment in the city within sight of a crowd; sets emb.first_public | Narration, then Mathilde Saur |
| `emb_comp_brin.json` | With the companion | First Embodiment with Brin Calder present; sets emb.seen_by.brin | Brin Calder |
| `emb_comp_saiya.json` | With the companion | First Embodiment with Saiya present; sets emb.seen_by.saiya | Saiya |
| `emb_comp_rhen.json` | With the companion | First Embodiment with Rhen Windmane present; sets emb.seen_by.rhen | Rhen Windmane |
| `emb_comp_kaelin.json` | With the companion | First Embodiment with Kaelin Windreed present; sets emb.seen_by.kaelin | Kaelin Windreed |
| `emb_comp_lirael.json` | With the companion | First Embodiment with Lirael Mossvein present; sets emb.seen_by.lirael | Lirael Mossvein |
| `emb_comp_wade.json` | With the companion | First Embodiment with Wade Merrick present; sets emb.seen_by.wade | Wade Merrick |
| `emb_brim_fear.json` | Anywhere | First Brim hold with a companion present; sets emb.brim_seen | none (narration card) |
