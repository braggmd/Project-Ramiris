#!/usr/bin/env python3
"""[DRAFT - Claude] quests and progression thread 12/04. Builds data/world/bounties.json: the work board's fight contracts.

Repeatable per region: hunt a Hulk (three left hands: empty, claw, shield), clear a Binder nest, break a Beast pack,
thin the Pack Hunters, run off a wolf pack, break a cult watch. Foe kinds follow data/world/ecology.json (which region
holds what, from which act). Pay sits on the money scale Oriid set (12/04: rich 20,000, kingly 100,000): a devoted hunter
ends the game around "rich", a trader can go further (the trade lines are the money game).

Systems/Bounties.cs reads the file. Each template's waves become a repeatable encounter (enc_bt_<template>_<region>) the
combat stage runs like any other fight. Run: python3 tools/gen_bounties.py (prints the income model).
"""
import json, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "data/world/bounties.json")

# counts by act 1..5 (0 = the template is not offered that act)
def foes(kind, counts, boss=False, note=""):
    return {"kind": kind, "count": counts, "boss": boss, **({"note": note} if note else {})}

TEMPLATES = [
    {
        "id": "canal_rats", "title": "Rats on the canal steps", "size": "small",
        "text": "Rats the size of cats on {site} after the night bell. Clear the nest.",
        "regions": {"city": 1}, "until": 2, "site": "dustveil",
        "waves": [[foes("wl_rat", [6, 8, 0, 0, 0]), foes("wl_rat", [1, 1, 0, 0, 0], boss=True, note="the nest mother")]],
        "pay": [30, 45, 0, 0, 0], "cooldownDays": 2,
    },
    {
        "id": "pack_hunters", "title": "Pack Hunters on the roads", "size": "medium",
        "text": "Thralls running in a pack near {site}. Carts have stopped coming. Put the pack down.",
        "regions": {"verdant_crowns": 1, "east_farms": 1, "endless_reach": 2, "frostshatter_peaks": 3},
        "waves": [[foes("thrall_pack", [3, 4, 5, 6, 6])], [foes("thrall_warden", [0, 0, 1, 1, 1], boss=True, note="a Warden keeps this pack")]],
        "pay": [60, 110, 180, 260, 300], "cooldownDays": 2,
    },
    {
        "id": "wolf_pack", "title": "A wolf pack taking stock", "size": "small",
        "text": "Wolves have found the pens near {site}. Run the pack off or end it.",
        "regions": {"ice_range": 1, "whispering_groves": 1, "verdant_crowns": 1},
        "waves": [[foes("wl_grey_wolf", [4, 5, 6, 6, 6])]],
        "pay": [45, 80, 120, 160, 180], "cooldownDays": 3,
    },
    {
        "id": "beast_pack", "title": "Break the {beast} pack", "size": "medium",
        "text": "A {beast} pack has claimed {site}. Nobody passes. Break it.",
        "kindByRegion": {"ice_range": "beast_rimeback", "frostshatter_peaks": "beast_rimeback", "twin_mirrors": "beast_stiltwing",
                         "endless_reach": "beast_hollowhorn", "azure_expanse": "beast_brinejaw"},
        "regions": {"ice_range": 2, "frostshatter_peaks": 3, "twin_mirrors": 2, "endless_reach": 2, "azure_expanse": 2},
        "waves": [[foes("{kind}", [0, 3, 4, 5, 5])], [foes("{kind}", [0, 1, 1, 1, 1], boss=True, note="the pack's biggest")]],
        "pay": [0, 160, 300, 480, 560], "cooldownDays": 3,
    },
    {
        "id": "binder_nest", "title": "A Binder nest", "size": "large",
        "text": "Binders are nesting at {site}. The hum carries at night. Burn it out before it swarms.",
        "regions": {"twin_mirrors": 2, "whispering_groves": 2, "verdant_veil": 3},
        "waves": [[foes("binder", [0, 2, 3, 4, 4])], [foes("binder", [0, 1, 1, 1, 1], boss=True, note="the nest queen"), foes("skirler", [0, 0, 2, 3, 3])]],
        "pay": [0, 260, 480, 800, 950], "cooldownDays": 3,
    },
    {
        "id": "hulk_empty", "title": "Hunt the Hulk", "size": "large",
        "text": "A Hulk walks the ground near {site}. Its off hand is bare: it grabs. Keep out of reach and work the back.",
        "regions": {"endless_reach": 2, "verdant_veil": 3, "verdant_crowns": 4},
        "waves": [[foes("thrall_pack", [0, 2, 3, 3, 4]), foes("thrall_hulk", [0, 1, 1, 1, 1], boss=True)]],
        "pay": [0, 400, 800, 1400, 1700], "cooldownDays": 4,
    },
    {
        "id": "hulk_claw", "title": "Hunt the clawed Hulk", "size": "large",
        "text": "The Hulk near {site} has a claw for a left hand. It rakes wide. Bait the rake, then punish.",
        "regions": {"verdant_veil": 3, "whispering_groves": 3, "endless_reach": 4},
        "waves": [[foes("thrall_pack", [0, 0, 3, 3, 4]), foes("thrall_hulk_claw", [0, 0, 1, 1, 1], boss=True)]],
        "pay": [0, 0, 920, 1610, 1950], "cooldownDays": 4,
    },
    {
        "id": "hulk_shield", "title": "Hunt the shielded Hulk", "size": "large",
        "text": "The Hulk near {site} carries a slab of a shield. Blows from the front glance off. Get round it.",
        "regions": {"verdant_veil": 3, "verdant_crowns": 4, "frostshatter_peaks": 4},
        "waves": [[foes("thrall_pack", [0, 0, 3, 4, 4]), foes("thrall_hulk_shield", [0, 0, 1, 1, 1], boss=True)]],
        "pay": [0, 0, 1040, 1820, 2210], "cooldownDays": 4,
    },
    {
        "id": "cult_watch", "title": "Break the cult's watch", "size": "medium",
        "text": "Cultists are watching {site} from cover. A raid follows a watch. Break it first.",
        "regions": {}, "seedOnly": True,
        "waves": [[foes("cultist", [3, 4, 5, 6, 6])], [foes("cult_adept", [0, 0, 1, 1, 1], boss=True, note="the watch's reader")]],
        "pay": [70, 130, 220, 320, 380], "cooldownDays": 1,
    },
    # ---- 12/04 Azure Expanse: the charged fauna (combat kits in the combat thread's ChargedFauna). Never on a board: the sky
    # whale (never hunted), the reef warden (Aqua calms it; its quest is q_az_reef_warden) and the trench behemoth (one set piece).
    {
        "id": "barnacle_piers", "title": "Rocks that walk on the piers", "size": "small",
        "text": "Two of the rocks on {site} got up in the night and took a pier apart. Strike them before they wake. Mind the claws.",
        "regions": {"azure_expanse": 1}, "site": "w_saltmouth",
        "waves": [[foes("wl_barnacle_hulk", [2, 2, 3, 3, 3])]],
        "pay": [60, 100, 150, 200, 220], "cooldownDays": 2,
    },
    {
        "id": "drake_dusk", "title": "A drake taking the boats", "size": "medium",
        "text": "An azure drake has learned the fishing boats come in at dusk off {site}. Dodge the dive, strike on the climb.",
        "regions": {"azure_expanse": 2}, "site": "w_reef",
        "waves": [[foes("wl_azure_drake", [0, 1, 1, 2, 2])], [foes("wl_azure_drake", [0, 1, 1, 1, 1], boss=True, note="the old drake")]],
        "pay": [0, 260, 420, 600, 680], "cooldownDays": 3,
    },
    {
        "id": "veil_phantoms", "title": "Phantoms on the night nets", "size": "medium",
        "text": "Night fishers off {site} come back with empty nets and one fewer man. Something pale wraps them. Bring Draw or Pyre.",
        "regions": {"azure_expanse": 2}, "site": "w_reef",
        "waves": [[foes("wl_veil_phantom", [0, 2, 2, 3, 3])]],
        "pay": [0, 220, 380, 540, 600], "cooldownDays": 3,
    },
    {
        "id": "siren_fleet", "title": "The singer in the drowned fleet", "size": "large",
        "text": "Salvagers working the drowned fleet out from {site} hear singing under the hulls and walk into the water. Break the song: hit it while it sings.",
        "regions": {"azure_expanse": 3}, "site": "w_saltmouth",
        "waves": [[foes("wl_veil_phantom", [0, 0, 2, 2, 3])], [foes("wl_abyssal_siren", [0, 0, 1, 1, 1], boss=True, note="the singer")]],
        "pay": [0, 0, 900, 1250, 1400], "cooldownDays": 4,
    },
    # ---- 12/04 Verge bounties (quests thread): posted by the people out past the wall, not the Guard. They pay less in marks
    # (what coin they have is worth less out here) and the rest in what they have: "goods" go to the pack on collecting.
    {
        "id": "well_poisoners", "title": "Someone at the well at night", "size": "small", "by": "verge",
        "text": "Three nights running, someone has been at the well in {site} and the water's gone bitter. The yard-keeper saw hoods. Make it stop.",
        "regions": {"endless_reach": 2}, "site": "w_two_wells",
        "waves": [[foes("cultist", [0, 2, 3, 3, 4]), foes("cult_adept", [0, 0, 1, 1, 1])]],
        "pay": [0, 60, 90, 120, 140], "goods": {"clan_jerky": 3, "horn": 1}, "cooldownDays": 3,
    },
    {
        "id": "rustlers", "title": "Rustlers in the tall grass", "size": "medium", "by": "verge",
        "text": "Raiders out of the tall grass are taking the herds near {site}, a few head a night. The herders can't fight them and can't afford to lose more.",
        "regions": {"endless_reach": 2}, "until": 4, "site": "w_millbrook",
        "waves": [[foes("raider", [0, 3, 4, 4, 0])], [foes("raider", [0, 1, 1, 1, 0], boss=True, note="their rider-boss")]],
        "pay": [0, 70, 100, 130, 0], "goods": {"plains_milk": 3, "cloth_and_hide_rough": 2}, "cooldownDays": 3,
    },
    {
        "id": "pelt_hunters", "title": "Hunters after long ears", "size": "medium", "by": "verge",
        "text": "Men from the city are on the Warren's paths with snares, after Rabbit Folk ears to sell as curios. The Warren has nothing to pay with but food and a debt it won't forget.",
        "regions": {"frostshatter_peaks": 3}, "site": "w_warren_falls",
        "waves": [[foes("raider", [0, 0, 3, 4, 4])]],
        "pay": [0, 0, 40, 50, 60], "goods": {"deep_mushroom_pie": 2, "root": 4}, "cooldownDays": 4,
    },
    {
        "id": "cutters_night", "title": "Thralls at the cutters' hamlet", "size": "medium", "by": "verge",
        "text": "A thrall pack has found the cutters' hamlet near {site}. They bar the doors at dusk and listen to the scratching. Clear the pack.",
        "regions": {"ice_range": 2}, "site": "waystone_ice_range",
        "waves": [[foes("thrall_pack", [0, 3, 4, 5, 5])]],
        "pay": [0, 70, 100, 140, 160], "goods": {"warming_tea": 2, "cloth_and_hide_oiled": 1}, "cooldownDays": 3,
    },
    {
        "id": "canopy_binders", "title": "Binders under the canopy", "size": "large", "by": "verge",
        "text": "Binders are nesting in the trunks under the canopy village by {site}. Two children are already missing. Burn the nest out.",
        "regions": {"verdant_veil": 3}, "site": "waystone_verdant_veil",
        "waves": [[foes("binder", [0, 0, 2, 3, 3])], [foes("binder", [0, 0, 1, 1, 1], boss=True, note="the nest queen")]],
        "pay": [0, 0, 240, 320, 380], "goods": {"menders_poultice": 2, "root_truffles": 1}, "cooldownDays": 4,
    },
]
NEVER_ON_A_BOARD = {"wl_sky_whale", "wl_reef_warden", "wl_trench_behemoth"}

RULES = {
    "boardSize": 3, "addAtDawn": 1, "maxTaken": 3, "expireDays": 5,
    "repeatDecay": 0.15, "repeatFloor": 0.55,
    "seededBonus": 0.25, "seededDays": 3,
    "stageNear": 60, "stageFar": 120,
    "boards": "the Guard post by the Ring (Lumen Ring) and every lit waystone; a board shows the bounties of the region it stands in",
}

# a hunter's income, in contracts per in-game day by act (keen = about one, devoted = all on offer), days per act
DAYS = [10, 14, 18, 20, 8]


def model():
    out = {}
    for name, per_day in (("casual", 0.3), ("keen", 0.8), ("devoted", 1.6)):
        total = 0.0
        for act in range(5):
            on = [t for t in TEMPLATES if not t.get("seedOnly") and t["pay"][act] > 0 and any(a <= act + 1 for a in t["regions"].values()) and act + 1 <= t.get("until", 5)]
            if not on: continue
            avg = sum(t["pay"][act] for t in on) / len(on)
            total += avg * per_day * DAYS[act] * 0.8   # repeats in one region pay a little less
        out[name] = round(total)
    return out


# the listed pays are the fight's size; this folds them onto the money scale (late acts are where a hunter would otherwise
# out-earn the trade game). Tuned so a keen hunter ends near "wealthy" and a devoted one near "rich".
PAY_SCALE = [1.0, 0.8, 0.6, 0.5, 0.5]


def main():
    for t in TEMPLATES:
        t["pay"] = [int(round(p * PAY_SCALE[i] / 5.0) * 5) for i, p in enumerate(t["pay"])]
    for t in TEMPLATES:
        assert len(t["pay"]) == 5, t["id"]
        for w in t["waves"]:
            for f in w: assert len(f["count"]) == 5 and f["kind"] not in NEVER_ON_A_BOARD, t["id"]
    m = model()
    data = {
        "_comment": "[DRAFT - Claude] generated by tools/gen_bounties.py (quests thread 12/04). Edit the tool, not this file.",
        "schemaVersion": 1, "status": "DRAFT",
        "rules": RULES, "templates": TEMPLATES,
        "model": {"lifetimeMarks": m, "daysPerAct": DAYS, "note": "money scale: comfortable 3,000, wealthy 8,000, rich 20,000, kingly 100,000"},
    }
    with open(OUT, "w", encoding="utf-8") as f: json.dump(data, f, indent=1, ensure_ascii=False); f.write("\n")
    print(f"{len(TEMPLATES)} templates; lifetime bounty marks {m}")


if __name__ == "__main__":
    main()
