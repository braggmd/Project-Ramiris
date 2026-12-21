"""Companion data (DRAFT, systems thread 12/02): data/companions/<id>.json for the five companions, from Companion systems v1
(vault Claude/systems/Companion_systems_v1_OPTION.md) and the story thread's companion notes (Companions_and_recurring_NPCs_v1,
Companion_arcs_v2, romance and companion PLAY_WHEN tables). Usage: python3 gen_companions.py OUT_ROOT [OUT_ROOT ...]"""
import json, os, sys
SRC = "Claude/systems/Companion_systems_v1_OPTION.md + story Companions_and_recurring_NPCs_v1 / Companion_arcs_v2 (DRAFT)"

COMMON = {
    "trust": {"start": {"lantern": 20, "iron": 20}, "words": {"Wary": 0, "Steady": 30, "Close": 60, "Sworn": 85},
              "choiceSeen": 5, "bigChoiceSeen": 10, "againstValues": -5, "crimeSeenPerAct": -3, "crimeSeenPerActCap": -9, "killInCity": -10,
              "testPassed": 15, "heardLaterShare": 0.5, "floor": 0, "cap": 100},
    "gifts": {"liked": 4, "loved": 6, "neutral": 2, "disliked": -2, "perDay": 1, "totalCap": 30},
    "oath": {"needsTest": True, "trackAtLeast": 60},
    "death": {"insideCity": "wakes at home next morning", "outsideUnsworn": "dead for good, white stone", "outsideSworn": "soul to its rest, claim trial ~5 min",
              "cult": "soul taken: 3 in-game days to win the rescue at the rest, then a late prison rescue"},
    "barks": {"minGapSeconds": 90, "priority": ["arc", "danger", "choice", "place"], "inCombat": "one short call-out only"},
    "assist": {
        "followMeters": [2.5, 6], "leashMeters": 18, "strikeEverySeconds": 1.6,
        "powerCooldown": 9, "powerRange": 12, "comboWindowSeconds": 2.5,
        "healBelow": 0.35, "healAmount": 0.25, "healCooldown": 20,
        "reviveSeconds": 3.0, "reviveTo": 0.3, "revivesPerFight": 1, "reviveRange": 25,
        "orders": ["follow", "hold", "target", "power_here"],
        "rule": "they pick a power use that sets off a reaction with the power the player just cast (PolarityCaster.ReactionFor); otherwise power on cooldown at the player's target; otherwise strike. Revive beats everything; a heal beats a combo",
    },
    "partySlots": {"1": 1, "4": 2, "note": "one companion at a time; a second slot after Act 4 (GUESS, GW sets)"},
    "romance": {"oneAtATime": True, "flag": "romance.<id>", "spark": "rm_<id>_spark", "commit": "rm_<id>_commit", "night": "rm_<id>_night", "strain": "rm_<id>_strain on the first drop of heart.band to evil while romanced",
                "bandTalks": "rx_<id>_band_up / rx_<id>_band_down at the first rest after heart.band rises or falls, companion in party",
                "pairTalks": "rx_<id>_virtue / rx_<id>_sin after a major choice whose pair is the companion's own, companion present",
                "romancedBandShift": {"up": 3, "down": -5, "note": "a romanced companion's care track moves on a Heart band shift; others only talk"}},
}

C = [
    dict(id="saiya", name="Saiya", power="aqua", virtuePower="aqua", tier=3, health=150, damage=10, speed=5.0, weights={"lantern": 0.5, "iron": 0.5},
         likes=["herbal_salve", "honey_cakes", "warming_tea"], loved="oath_token_saiya", dislikes="sludge_purge", rest="far_west_monastery",
         notes="Wandering merchant; already gave up Dawnlight and Volt (canon). Aqua heals: her assist leans on healing", healer=True, refusesOathOn="hollow"),
    dict(id="rhen", name="Rhen Windmane", power="volt", virtuePower="volt", tier=2, health=160, damage=14, speed=5.6, weights={"lantern": 0.25, "iron": 0.75},
         likes=["clan_jerky", "plains_milk", "hunters_javelin"], loved="oath_token_rhen", dislikes="lantern_sugar", rest="sky_sentinel_grove",
         notes="Last of a dying Clan line; fast flanker"),
    dict(id="kaelin", name="Kaelin Windreed", power="thrum", virtuePower="thrum", tier=2, health=140, damage=12, speed=5.2, weights={"lantern": 0.75, "iron": 0.25},
         likes=["focus_incense", "grove_berries", "radiant_tea"], loved="oath_token_kaelin", dislikes="iron_maul", rest="whispering_shrine",
         notes="Reads the Whisper Shards; Thrum pushes and staggers"),
    dict(id="lirael", name="Lirael Mossvein", power="aqua", virtuePower="pyre", tier=2, health=140, damage=11, speed=5.0, weights={"lantern": 0.75, "iron": 0.25},
         likes=["grove_berries", "cooling_salve", "menders_poultice"], loved="oath_token_lirael", dislikes="sunfire_peppers", rest="ironroot_cathedral",
         notes="Keeps the Verdant Veil alive; Aqua (story DRAFT: Draw is reserved late). Virtue pair Temperance/Gluttony, her theme against burning", healer=True, leavesBelow=15),
    dict(id="wade", name="Wade Merrick", power="", virtuePower="hoarfrost", tier=0, health=220, damage=20, speed=5.0, weights={"lantern": 0.25, "iron": 0.75},
         likes=["whetstone", "knights_sword", "smoked_eel"], loved="oath_token_wade", dislikes="gilded_honey_wine", rest="citadel_stair",
         notes="Good branch only. No Ramiri (story): a normal longsword and an armoured gauntlet [Oriid Direct - 17:57 - 12/02/2026]. Silent: gestures, no lines",
         startIron=40, silent=True, branch="wade.branch=good"),
]

def build(c):
    d = {"schemaVersion": 1, "status": "DRAFT", "source": SRC, "id": c["id"], "name": c["name"],
         "combat": {"health": c["health"], "damage": c["damage"], "speed": c["speed"], "power": c["power"], "powerTier": c["tier"], "healer": c.get("healer", False)},
         "virtuePower": c["virtuePower"],
         "trust": {"weights": c["weights"], "start": {"lantern": 20, "iron": c.get("startIron", 20)}},
         "gifts": {"likes": c["likes"], "loved": c["loved"], "dislikes": c["dislikes"]},
         "soulRest": c["rest"], "silent": c.get("silent", False), "notes": c["notes"],
         "talks": {k: f"{p}_{c['id']}_{s}" for k, p, s in [("spark", "rm", "spark"), ("commit", "rm", "commit"), ("night", "rm", "night"), ("strain", "rm", "strain"),
                   ("virtue", "rx", "virtue"), ("sin", "rx", "sin"), ("bandUp", "rx", "band_up"), ("bandDown", "rx", "band_down"),
                   ("dying", "fw", "dying"), ("claimed", "fw", "claimed"), ("taken", "fw", "taken"), ("leave", "fw", "leave")]},
         "rules": COMMON}
    if "leavesBelow" in c: d["leavesBelow"] = c["leavesBelow"]
    if "refusesOathOn" in c: d["refusesOathOn"] = c["refusesOathOn"]
    if "branch" in c: d["onlyIf"] = c["branch"]
    return d

for out in sys.argv[1:]:
    for c in C:
        p = os.path.join(out, "data/companions", c["id"] + ".json")
        os.makedirs(os.path.dirname(p), exist_ok=True)
        json.dump(build(c), open(p, "w"), indent=2, ensure_ascii=False)
print("wrote", len(C), "companions")
