#!/usr/bin/env python3
"""[DRAFT - Claude] quests thread 12/04. Writes data/world/road_events.json: roadside world events out on the
regions' roads, dealt by Systems/RoadEvents.cs while a player travels.

Four kinds (coordinator task 12/04): caravans under attack, beast tribe migrations, Cult patrols, weather events.
Rules kept here, checked again by RoadEvents.Validate:
  * about 3 in 5 events carry a fight (Oriid 12/04: 3 in 5 side and companion quests; the same share on the road).
  * no beast ever fights beside humans (Oriid): a wave never mixes beast_* with cult or human kinds.
  * Wardens never flee (Oriid 12/04): a Warden's fight is won by putting it down, never by driving it off.
  * the sky whale, the reef warden and the trench behemoth are never road fights (Systems/Fauna).
  * no compass words in player text.
Peaceful events resolve when a player stays and helps (or, for a fire, douses it: rain or Aqua). The AI director can
hold the road quiet (RoadEvents.Hold); its pressure row scales how often the road speaks.
Run: python3 tools/gen_road_events.py
"""
import json, os, re

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "data/world/road_events.json")

RULES = {
    "tickSeconds": 30, "chancePerTick": 0.08, "gapMinutes": 7, "cooldownDays": 2,
    "aheadM": [55, 80], "helpSeconds": 6, "helpReach": 12, "lapseM": 220,
    "fightShare": [0.55, 0.65],
    "_why": "one road event every 7+ real minutes at most, an 8% roll each 30 s after that (x the director's pressure row)",
}

ALL_PARTS = ["dawn", "day", "dusk", "night"]
WILD = ["verdant_crowns", "ice_range", "kings_tomb", "whispering_groves", "twin_mirrors", "endless_reach",
        "east_farms", "verdant_veil", "azure_expanse", "frostshatter_peaks"]


def foe(kind, counts, boss=False):
    return {"kind": kind, "count": counts, **({"boss": True} if boss else {})}


def ev(id, kind, title, line, regions, acts, done, *, parts=ALL_PARTS, weather=(), needs="", fight=None, help=None,
       marks=(0, 0, 0, 0, 0), virtue="", item="", lost=""):
    e = {"id": id, "kind": kind, "title": title, "line": line, "regions": regions, "acts": list(acts), "parts": list(parts),
         "weather": list(weather), "needs": needs, "done": done, "marks": list(marks), "virtue": virtue, "item": item}
    if fight: e["fight"] = fight
    if help: e["help"] = help
    if lost: e["lost"] = lost
    return e


EVENTS = [
    # ---------------------------------------------------------------- caravans under attack
    ev("caravan_hollowhorns", "caravan", "Hollowhorns on the caravan",
       "Bellowing up the road: a hollowhorn tribe has hit a caravan. The drovers are behind the wagons.",
       ["endless_reach"], (2, 5), "The hollowhorns are down. The drovers count their wagons and press marks on you.",
       fight={"win": "protect", "protect": "caravan", "waves": [[foe("beast_hollowhorn", [0, 3, 4, 4, 5])], [foe("beast_hollowhorn", [0, 1, 1, 1, 1], boss=True)]]},
       marks=(0, 120, 180, 240, 300), virtue="aqua", lost="The wagons burn. The drovers who lived walk back the way they came."),
    ev("caravan_tithe", "caravan", "The road tithe",
       "A cult crew has stopped a merchant's wagon. They call it a tithe. The merchant's boy is on his knees.",
       ["verdant_crowns", "east_farms", "twin_mirrors"], (2, 5), "The tithe-takers are down. The merchant swears the Cult will hear of you, then thanks you anyway.",
       fight={"win": "all_down", "protect": "merchant", "waves": [[foe("cultist", [0, 3, 3, 4, 4]), foe("handler", [0, 0, 1, 1, 1])]]},
       marks=(0, 90, 140, 200, 240), virtue="aqua"),
    ev("caravan_thrall_night", "caravan", "Lanterns going out",
       "Lanterns ahead, going out one by one. Thralls are in a caravan's camp.",
       ["whispering_groves", "verdant_veil", "kings_tomb"], (3, 5), "The last thrall falls. Someone relights a lantern, then another.",
       parts=["dusk", "night"],
       fight={"win": "all_down", "protect": "camp", "waves": [[foe("thrall_pack", [0, 0, 4, 5, 5])], [foe("binder", [0, 0, 1, 1, 2])]]},
       marks=(0, 0, 200, 260, 320), virtue="aqua", lost="By the time you leave, no lantern is lit."),
    ev("caravan_towpath", "caravan", "Brinejaws on the towpath",
       "Brinejaws have come up the bank at a towed barge. The towmen are swinging boathooks.",
       ["azure_expanse"], (2, 5), "The brinejaws slide back into the river, the ones that can. The towmen cheer you hoarse.",
       fight={"win": "protect", "protect": "barge", "waves": [[foe("beast_brinejaw", [0, 3, 4, 4, 5])]]},
       marks=(0, 100, 150, 210, 260), virtue="aqua"),
    ev("caravan_axle", "caravan", "A broken axle",
       "A trader's cart sits nose-down with a snapped axle. She is trying to lift it alone.",
       ["verdant_crowns", "east_farms", "endless_reach", "twin_mirrors"], (1, 5), "The cart rolls again. She gives you what she can spare and a good word in the city.",
       help={"how": "help", "hint": "Stay and lend a hand."}, marks=(20, 30, 40, 50, 60), virtue="thrum"),
    # ---------------------------------------------------------------- beast tribe migrations
    ev("migration_rimebacks", "migration", "The rimebacks come down",
       "The rimebacks are coming down off the high snow, the whole tribe. A herders' camp is in their path.",
       ["ice_range", "frostshatter_peaks"], (2, 5), "The tribe turns back up the slope. The herders strike camp before it changes its mind.",
       fight={"win": "protect", "protect": "camp", "waves": [[foe("beast_rimeback", [0, 3, 3, 4, 4])], [foe("beast_rimeback", [0, 1, 1, 1, 1], boss=True)]]},
       marks=(0, 110, 170, 230, 280), virtue="aqua"),
    ev("migration_stiltwings", "migration", "Stiltwings on the move",
       "Stiltwings, hundreds, stepping through the shallows on their way to the far mirror. They don't look at you. Let them pass.",
       ["twin_mirrors"], (1, 5), "The last stiltwing steps out of the water and the lake goes still.",
       parts=["dawn", "dusk"], help={"how": "wait", "hint": "Wait for them to pass. Don't draw steel."}, marks=(0, 0, 0, 0, 0), virtue="dawnlight"),
    ev("migration_hollowhorn_herd", "migration", "The herd crosses",
       "A hollowhorn herd is crossing the highway, slow and endless. Strike one and the whole herd turns.",
       ["endless_reach"], (1, 5), "The herd has crossed. The road is a churned brown ribbon, and quiet.",
       parts=["dawn", "day"], help={"how": "wait", "hint": "Wait. The herd doesn't care about you unless you make it."}, virtue="dawnlight"),
    ev("migration_bear_wake", "migration", "Bears out of the den",
       "Bears, woken early and starving, have come down to the road and found a woodcutters' cart.",
       ["whispering_groves", "verdant_veil"], (2, 5), "The bears are down. The woodcutters won't walk this road again before spring.",
       fight={"win": "protect", "protect": "woodcutters", "waves": [[foe("wl_bear", [0, 1, 2, 2, 2])]]},
       marks=(0, 80, 120, 160, 200), virtue="aqua"),
    # ---------------------------------------------------------------- Cult patrols
    ev("cult_patrol", "cult_patrol", "A Cult patrol",
       "Hooded riders on the road ahead, a cult patrol. They have seen you.",
       WILD, (2, 5), "The patrol is down. Someone will miss them at the next shrine.",
       fight={"win": "all_down", "waves": [[foe("cultist", [0, 2, 3, 3, 4]), foe("cult_adept", [0, 1, 1, 1, 2])]]},
       marks=(0, 80, 120, 170, 210)),
    ev("cult_prisoners", "cult_patrol", "The prisoner cart",
       "A cult cart rattles past with people chained in the back. Its guards walk beside it.",
       ["verdant_crowns", "east_farms", "kings_tomb", "endless_reach"], (3, 5), "The chains come off. The prisoners scatter toward the city without a word, and one comes back to say thank you.",
       fight={"win": "all_down", "protect": "prisoners", "waves": [[foe("cultist", [0, 0, 2, 3, 3]), foe("handler", [0, 0, 1, 1, 1])], [foe("thrall_pack", [0, 0, 2, 3, 3])]]},
       marks=(0, 0, 160, 220, 260), virtue="aqua", lost="The cart is gone, and the people in it."),
    ev("cult_heralds", "cult_patrol", "The heralds' procession",
       "A herald walks the road under the false moon's banner, ringing a bell, and a column follows.",
       WILD, (4, 5), "The bell is quiet. Nobody follows it now.",
       fight={"win": "boss_down", "waves": [[foe("cultist", [0, 0, 0, 3, 4]), foe("paviser", [0, 0, 0, 1, 2])], [foe("herald", [0, 0, 0, 1, 1], boss=True)]]},
       marks=(0, 0, 0, 300, 360)),
    ev("cult_patrol_passing", "cult_patrol", "Riders in the fog",
       "Hooves in the fog, a lot of them. A cult column. They haven't seen you. Get off the road and let it pass.",
       WILD, (3, 5), "The column has passed. You hear it for a long time after.",
       weather=["fog"], help={"how": "wait", "hint": "Keep low and let the column pass."}, virtue="draw"),
    # ---------------------------------------------------------------- weather events
    ev("storm_fire", "weather", "Lightning in the hay",
       "Lightning has struck a hay wagon. The fire is spreading to the next, and the horses are screaming.",
       ["east_farms", "verdant_crowns", "endless_reach"], (1, 5), "The fire's out. The farmers lost a wagon and kept the rest.",
       weather=["storm"], help={"how": "douse", "hint": "Put it out: Aqua, or beat it down."}, marks=(20, 40, 60, 80, 90), virtue="aqua"),
    ev("dry_grassfire", "weather", "Grassfire",
       "A grassfire is racing across the dry plain toward a drovers' camp, pushed by the wind.",
       ["endless_reach", "east_farms"], (2, 5), "The fire burns out against the road. The camp is black at the edges and whole in the middle.",
       weather=["clear"], parts=["day", "dusk"], help={"how": "douse", "hint": "Cut it off: Aqua or Hoarfrost on the line of flame."},
       marks=(0, 40, 60, 80, 100), virtue="aqua"),
    ev("fog_ambush", "weather", "Something in the fog",
       "The fog has swallowed the road. Something is breathing in it, more than one something.",
       ["whispering_groves", "twin_mirrors", "kings_tomb", "verdant_veil"], (2, 5), "They're down. The fog doesn't feel any thinner.",
       weather=["fog"], fight={"win": "all_down", "waves": [[foe("thrall_pack", [0, 3, 4, 4, 5])], [foe("skirler", [0, 0, 1, 1, 2])]]},
       marks=(0, 60, 100, 140, 180)),
    ev("flooded_ford", "weather", "The flooded ford",
       "The rain has the ford running high. A family is stuck on the far bank with a mule that won't go in.",
       ["east_farms", "twin_mirrors", "verdant_veil", "azure_expanse"], (1, 5), "Mule, children, grandmother: all across. They're soaked and laughing.",
       weather=["rain", "storm"], help={"how": "help", "hint": "Help them across."}, marks=(10, 20, 30, 40, 50), virtue="thrum"),
    ev("fog_lost", "weather", "Lost in the fog",
       "A voice in the fog, calling a name over and over. A shepherd has lost the road and her boy.",
       ["whispering_groves", "kings_tomb", "ice_range"], (1, 5), "You find the boy sitting on a milestone, very cross. His mother can't stop holding him.",
       weather=["fog"], help={"how": "help", "hint": "Stay with her and search."}, marks=(10, 15, 20, 25, 30), virtue="thrum"),
    ev("snow_stranded", "weather", "Snowbound",
       "A sledge has gone over in the snow and its people are huddled behind it. Rimebacks are circling.",
       ["ice_range", "frostshatter_peaks"], (2, 5), "The rimebacks are down. You get the sledge upright and its people moving.",
       weather=["storm", "fog", "clear", "rain"],
       fight={"win": "protect", "protect": "sledge", "waves": [[foe("beast_rimeback", [0, 2, 3, 3, 4])]]},
       marks=(0, 90, 130, 180, 220), virtue="aqua"),
    ev("storm_warden_hunt", "weather", "The Warden's hunt",
       "Lightning shows a Warden on the road with its pack, hunting in the storm. It has seen you and it will not stop.",
       ["kings_tomb", "verdant_veil", "whispering_groves", "frostshatter_peaks"], (3, 5), "The Warden is down. It never once gave ground.",
       weather=["storm"],
       fight={"win": "boss_down", "waves": [[foe("thrall_pack", [0, 0, 3, 3, 4])], [foe("thrall_warden", [0, 0, 1, 1, 1], boss=True)]]},
       marks=(0, 0, 240, 300, 360)),
    # ---------------------------------------------------------------- the raid cycle's road (AI director tie)
    ev("refugees_hunted", "caravan", "Refugees on the road",
       "People from a burned settlement on the road with what they could carry. A Hulk is following them.",
       ["east_farms", "endless_reach", "verdant_crowns", "twin_mirrors"], (2, 5), "The Hulk is down. The refugees walk on toward the city, faster now.",
       needs="burned",
       fight={"win": "protect", "protect": "refugees", "waves": [[foe("thrall_pack", [0, 2, 2, 3, 3])], [foe("thrall_hulk", [0, 1, 1, 1, 1], boss=True)]]},
       marks=(0, 100, 150, 200, 240), virtue="aqua", lost="You find the refugees' bundles on the road later. Only the bundles."),
]

BEASTS = ("beast_", "wl_")
PEOPLE = ("cultist", "cult_adept", "handler", "herald", "paviser", "raider", "retainer")
COMPASS = re.compile(r"\b(north|south|east|west)(ern|ward)?\b", re.I)


def check():
    errs = []
    ids = [e["id"] for e in EVENTS]
    if len(ids) != len(set(ids)): errs.append("duplicate ids")
    fights = sum(1 for e in EVENTS if "fight" in e)
    share = fights / len(EVENTS)
    if not RULES["fightShare"][0] <= share <= RULES["fightShare"][1]: errs.append(f"fight share {share:.2f}")
    for k in ("caravan", "migration", "cult_patrol", "weather"):
        if not any(e["kind"] == k for e in EVENTS): errs.append("no " + k)
    for r in WILD:
        if not any(r in e["regions"] and "fight" in e for e in EVENTS): errs.append(f"{r}: no road fight")
    for e in EVENTS:
        if ("fight" in e) == ("help" in e): errs.append(f"{e['id']}: needs a fight or a help, not both")
        for t in (e["title"], e["line"], e["done"], e.get("lost", ""), e.get("help", {}).get("hint", "")):
            if COMPASS.search(t): errs.append(f"{e['id']}: compass word in '{t}'")
        for w in e.get("fight", {}).get("waves", []):
            kinds = [f["kind"] for f in w]
            if any(k.startswith(BEASTS) for k in kinds) and any(k in PEOPLE for k in kinds): errs.append(f"{e['id']}: beasts fighting beside people")
    return errs, fights


def main():
    errs, fights = check()
    if errs: raise SystemExit("road events: " + "; ".join(errs))
    data = {"schemaVersion": 1, "status": "DRAFT", "source": "tools/gen_road_events.py (quests thread 12/04); wording DRAFT, the story thread owns it",
            "rules": RULES, "events": EVENTS}
    with open(OUT, "w", encoding="utf-8") as fh: json.dump(data, fh, indent=2); fh.write("\n")
    print(f"{len(EVENTS)} road events, {fights} with a fight ({fights / len(EVENTS):.0%})")


if __name__ == "__main__":
    main()
