#!/usr/bin/env python3
"""[DRAFT - Claude] quests thread 12/04. Writes data/economy/city_works.json: the city's works the player can fund at
the Council Hall (Civic Heart). Oriid chose this as the big gold sink toward the 100,000 goal (card, 12/04 04:42 UTC):
"Fund the city's works".

Eight works, each two or three stages. Funding the whole set costs 100,000 marks, the king's fortune, so a player who
plays the money game has somewhere to put it that the city shows back. Money goes in any amount at a time; once a
stage is paid the builders take a few days (dawns), then the stage stands, the city changes and the art swaps in.
Every mark given counts toward the purse tiers (patronage is standing: kingly at 100,000 given or held).

Effects (Systems/CityWorks.cs Mult/Add; each stage lists the full value at that stage):
  buy           city shop prices (Purse.BuyPrice), not in the Verge
  income        weekly business income (Property.Week)
  rebuild_days  days off a burned settlement's rebuilding (RaidCycle.Dawn)
  rail          rail fares (read by travel)
  night_crime   street trouble after dark (director / law read it)
  fire_douse    how fast city fires go out (chemistry reads it)
  death_cost    what a fall in the city costs
  siege_wall    Act 5: how long the city's walls hold (story and director read works.walls.<n>)
  lore          the archive's extra codex pages
Run: python3 tools/gen_city_works.py
"""
import json, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def S(cost, days, act, says, **eff):
    return {"cost": cost, "days": days, "act": act, "says": says, "effect": eff}


WORKS = [
    {"id": "lamps", "name": "The Lamp Rows", "district": "lumen_ring",
     "about": "Crystal lamps on iron posts along the dark streets, and lamp-trimmers paid to keep them lit.",
     "stages": [S(1500, 2, 2, "The Ring's lanes are lit from dusk to dawn.", night_crime=0.85),
                S(3500, 3, 2, "Lamps run out along Warrenrow and Dustveil. The alleys get fewer cutpurses.", night_crime=0.7),
                S(6000, 4, 3, "Every street in the city is lit. Night is a little less frightening.", night_crime=0.5)]},
    {"id": "wells", "name": "Wells and Cisterns", "district": "veinworks",
     "about": "Deep wells and stone cisterns, with fire buckets on every corner.",
     "stages": [S(2000, 2, 2, "New wells in the Veinworks. Water runs clean for the poor streets.", fire_douse=1.25),
                S(4000, 3, 2, "Cisterns under the Ring hold a month of rain.", fire_douse=1.5),
                S(7000, 4, 3, "A fire brigade with pumps and hoses. Fires in the city die fast.", fire_douse=2.0)]},
    {"id": "market", "name": "The Market Hall", "district": "civic_heart",
     "about": "A roofed hall where traders from every road can sell out of the rain, with fair weights.",
     "stages": [S(2500, 3, 2, "Stalls under a roof. Prices ease a little.", buy=0.97),
                S(5000, 3, 2, "The hall stands with honest weights. Sellers stop padding the price.", buy=0.94),
                S(9000, 5, 3, "The hall draws caravans from the far roads. City goods are cheaper.", buy=0.9)]},
    {"id": "harbour", "name": "The Harbour Works", "district": "crown_terraces",
     "about": "Dredged berths and a sea wall, and cranes that unload a ship in a day.",
     "stages": [S(2500, 3, 2, "The berths are dredged. More ships put in.", income=1.1),
                S(5500, 4, 3, "Cranes on the quay. Trade moves faster, and so does your share.", income=1.2),
                S(10000, 5, 3, "The sea wall stands. Ships come in any weather.", income=1.35)]},
    {"id": "roads", "name": "Roads and Wayhouses", "district": "lumen_ring",
     "about": "Paved roads out to the farms and the Verge posts, with wayhouses and builders' crews.",
     "stages": [S(2000, 3, 2, "The rail line gets new carriages. Fares come down.", rail=0.9),
                S(4500, 4, 2, "Builders' crews ride out to burned villages. They rebuild sooner.", rail=0.8, rebuild_days=1),
                S(8000, 5, 3, "Paved roads and wayhouses all the way to the farms.", rail=0.67, rebuild_days=2)]},
    {"id": "mending", "name": "The House of Mending", "district": "parkside",
     "about": "A hall for the sick and wounded, with menders paid by the city and not by the patient.",
     "stages": [S(1500, 2, 2, "A free ward opens in Parkside.", death_cost=0.9),
                S(3500, 3, 2, "Trained menders and clean beds. Fewer die of their wounds.", death_cost=0.75),
                S(6500, 4, 3, "The House stands. In the worst of it, people will have somewhere to go.", death_cost=0.6)]},
    {"id": "walls", "name": "The Walls and Bells", "district": "citadel_spine",
     "about": "The old walls mended and raised, with bell towers to call the city to arms.",
     "stages": [S(2500, 3, 2, "The broken stretches of wall are mended.", siege_wall=1),
                S(4500, 4, 3, "Bell towers rise on the wall. The city will hear what comes.", siege_wall=2),
                S(6000, 5, 4, "The walls are raised a man's height. They will hold longer.", siege_wall=3)]},
    {"id": "archive", "name": "The Open Archive", "district": "inkward",
     "about": "The Scholars' stacks opened to anyone who can read, with copyists for those who can't.",
     "stages": [S(1000, 2, 2, "The Archive's doors open to the public.", lore=1),
                S(1500, 3, 3, "Copyists read aloud in the square at noon.", lore=2)]},
]


# where each work's petitioner stands (district centre + offset, metres); the clerk stands by the ledger in the hall
SPOT = {"lamps": (18, 12), "wells": (-10, 16), "market": (14, 10), "harbour": (24, -6), "roads": (-22, 14),
        "mending": (12, -14), "walls": (-18, -10), "archive": (10, 16)}
CLERK = (6, -4)


def story_lines():
    """The story thread's lines (data/text/city_works_lines.json, story patch on eb4c310 0002): its says lines win."""
    p = os.path.join(ROOT, "data/text/city_works_lines.json")
    if not os.path.exists(p): return None
    import re
    return json.loads(re.sub(r"^\s*//.*$", "", open(p, encoding="utf-8").read(), flags=re.M))


def main():
    lines = story_lines()
    dist = {d["id"]: d["at"] for d in json.load(open(os.path.join(ROOT, "data/world/map.json"), encoding="utf-8"))["districts"]}
    for w in WORKS:
        if lines:
            for st, say in zip(w["stages"], lines["says"][w["id"]]): st["says"] = say
            p = lines["petitioners"][w["id"]]
            at = dist[w["district"]]
            w["petitioner"] = {"who": p["who"], "where": p["where"], "at": [at[0] + SPOT[w["id"]][0], at[1] + SPOT[w["id"]][1]]}
    total = sum(s["cost"] for w in WORKS for s in w["stages"])
    assert total == 100000, total
    data = {"_comment": "[DRAFT - Claude] generated by tools/gen_city_works.py (quests thread 12/04). Edit the tool.",
            "schemaVersion": 1, "status": "DRAFT",
            "source": "Oriid card 12/04: the big gold sink toward the 100,000 goal is funding the city's works",
            "rules": {"opensAct": 2, "hall": "civic_heart", "hallReach": 60, "givenCountsAsWorth": True, "total": total},
            "clerk": {"who": (lines or {}).get("clerk", "the clerk of works"), "at": [dist["civic_heart"][0] + CLERK[0], dist["civic_heart"][1] + CLERK[1]]},
            "works": WORKS}
    with open(os.path.join(ROOT, "data/economy/city_works.json"), "w", encoding="utf-8") as fh:
        json.dump(data, fh, indent=1, ensure_ascii=False); fh.write("\n")
    print(f"{len(WORKS)} city works, {sum(len(w['stages']) for w in WORKS)} stages, {total:,} marks in all")


if __name__ == "__main__":
    main()
