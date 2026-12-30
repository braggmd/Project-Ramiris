#!/usr/bin/env python3
"""[DRAFT - Claude] world map thread 12/04. Builds data/world/map.json, the map screen's data, from what the world is built from:
data/world/overworld.json (regions, roads, the fast travel rules, waystone flags), data/levels/world_blockout.json (where the
built world puts each site, door and waystone) and the city's district ring (Levels/RegionKit.cs DistrictRing).

Map coordinates are the world level's metres: the city at 0,0, x grows toward the Reach side, z grows toward the sea.
Player-facing names never use compass words (house rule). Run: python3 tools/gen_map.py
"""
import glob, json, math, os, re

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "data/world/map.json")


def load(p):
    t = open(os.path.join(ROOT, p), encoding="utf-8").read()
    return json.loads(re.sub(r"^\s*//.*$", "", t, flags=re.M))


OW = load("data/world/overworld.json")
WB = load("data/levels/world_blockout.json")

# region: player-facing name, climate zone (the weather thread's ClimateZone names), and where the built world centres it
REGIONS = {
    "lucendra": ("Lucendra", "Heartland"),
    "old_castle": ("The Old Castle", "Heartland"),
    "east_farms": ("The farms", "Heartland"),
    "verdant_crowns": ("The Verdant Crowns", "Crowns"),
    "ice_range": ("The ice range", "IceRange"),
    "kings_tomb": ("The First King's tomb", "NorthLakes"),
    "twin_mirrors": ("The Twin Mirrors", "NorthLakes"),
    "whispering_groves": ("The Whispering Groves", "NorthLakes"),
    "endless_reach": ("The Endless Reach", "Reach"),
    "verdant_veil": ("The Verdant Veil", "Canopy"),
    "azure_expanse": ("The Azure Expanse", "AzureCoast"),
    "frostshatter_peaks": ("The Frostshatter Peaks", "Frostshatter"),
}
# the built world wins where overworld.json's sketch and the block-out disagree (the block-out is what the player walks)
REGION_AT = {
    "ice_range": ((-1600, 1000), 680),          # block-out: the snow hills (x -1650/-1370), the Hoarfrost door, the ice waystone; inside the weather IceRange band
    "twin_mirrors": ((50, -1500), 650),         # the lake from the dam (z -925) up the long ellipse
    "azure_expanse": ((250, 2600), 1100),       # block-out: Saltmouth, the Shallows door, the reef
    "frostshatter_peaks": ((3500, 2400), 700),  # block-out: the warren falls and the Draw door (past the edge)
    "endless_reach": ((2100, -1900), 1200),     # block-out: the Reach villages and the waystone
    "verdant_veil": ((2400, 800), 900),
    "verdant_crowns": ((-2550, 0), 800),
}
# block-out sites that belong to a region (for the region a site sits in when the nearest centre misleads)
SITE_REGION = {"w_lab_hoarfrost": "ice_range", "w_ws_ice": "ice_range", "w_lab_draw": "frostshatter_peaks", "w_warren_falls": "frostshatter_peaks",
               "rc_road": "frostshatter_peaks", "w_ring_tower": "old_castle", "rc_shrine": "verdant_crowns",
               "w_dam": "twin_mirrors", "rc_dam": "twin_mirrors", "w_camp_tallow_men": "twin_mirrors"}
EXTRA_PLACES = [("w_riders_camp", "The riders' last camp", 3000, -2650, "endless_reach"),     # Rhen's personal quest, at the Hem
                ("w_menders_lab", "The Mender's lab under the digs", 3250, 2250, "frostshatter_peaks"),   # Lirael's, rq_rf_5
                # 12/04 quests thread (v10 clean-up): places for Act 1 region quest fights, which named only a region
                ("cr_first_lamp", "The first lamp on the survey line", -2250, -200, "verdant_crowns"),   # q_region_crowns, enc_sq_region_crowns
                ("gr_wolf_track", "The wolf track under the chimes", -850, -1750, "whispering_groves"),   # q_region_groves, enc_sq_region_groves
                ("ic_toll_house", "The empty toll house", -1250, 750, "ice_range"),   # q_region_ice, enc_sq_region_ice
                # the other region-only side quest fights (story thread's list 12/04)
                ("az_sunken_vault", "The sunken vault", -150, 2900, "azure_expanse"),   # q_faction_sea_groups
                ("vv_band_village", "The village in the grey band", 2200, 400, "verdant_veil"),   # q_faction_verdant_kin
                ("er_scattered_herd", "The scattered herd", 2350, -1350, "endless_reach"),   # q_faction_windborne
                ("gr_pools", "The apprentice's pools", 300, -2200, "whispering_groves"),   # q_rc_appr
                ("ic_under_lake", "The lake under the lake", -1700, 1350, "ice_range"),   # q_rc_lake
                ("ic_courier_pass", "The courier's pass", -2050, 750, "ice_range"),   # q_rc_post
                ("er_wrecked_caravan", "The wrecked caravan", 1500, -1800, "endless_reach"),   # q_region_reach
                ("vv_kin_camp", "The Kin's camp", 2650, 1050, "verdant_veil"),   # q_region_veil
                ("cr_dome_path", "The path below the dome", -2550, -150, "verdant_crowns"),   # q_rq_crowns_kids
                ("fp_anchor_stone", "The cracked anchor stone", 3850, 2050, "frostshatter_peaks"),   # q_rq_peaks_anchor
                ("er_lightning_tree", "The lightning tree", 2500, -2400, "endless_reach")]   # q_rq_reach_birds
DUELS = {"hale": "Hale's corner", "bassett": "Bassett's yard", "arkwright": "The twins' ground"}   # data/world/street_duels.json
HIDDEN = {"w_corner_nw", "w_corner_se", "w_graveyard", "w_colony_ruin", "w_colony_rockfall"}   # unmarked on purpose

DISTRICTS = [("lumen_ring", "Lumen Ring", 0, 0), ("citadel_spine", "Citadel Spine", 165, 230), ("crown_terraces", "Crown Terraces", 30, 330),
             ("inkward", "Inkward", -30, 330), ("warrenrow", "Warrenrow", 150, 330), ("dustveil", "Dustveil", 210, 360), ("veinworks", "Veinworks", 270, 330),
             ("civic_heart", "Civic Heart", 60, 160), ("parkside", "Parkside", 120, 200)]


RENAME = {"The east farms waystone": "The farms waystone"}   # house rule: no compass words in player-facing names


def clean(name):
    name = re.sub(r"\s*\(.*$", "", name or "").strip()
    return RENAME.get(name, name)


def kind_of(site):
    kinds = {o["kind"] for o in site.get("objects", [])}
    if "level_door" in kinds: return "labyrinth" if site["id"].startswith("w_lab_") else "door"
    if "waystone" in kinds: return "waystone"
    if "settlement" in kinds: return "settlement"
    if site["id"].startswith("w_camp_"): return "camp"
    if site["id"].startswith("rc_"): return "site"
    return "landmark"


def main():
    regions = []
    for p in OW["layout"]["places"]:
        rid = p["id"]
        if rid not in REGIONS: continue
        name, climate = REGIONS[rid]
        at, r = REGION_AT.get(rid, (tuple(p["pos"]) if isinstance(p.get("pos"), list) else (0, 0), p.get("radius", 600)))
        regions.append({"id": rid, "name": name, "at": list(at), "radius": r, "climate": climate, "offMap": bool(p.get("offMap")),
                        "labyrinths": [h for h in p.get("holds", []) if h.startswith("labyrinth_")]})

    def region_of(x, z, sid):
        if sid in SITE_REGION: return SITE_REGION[sid]
        best = min(regions, key=lambda g: math.hypot(x - g["at"][0], z - g["at"][1]) / max(1, g["radius"]))
        return best["id"]

    flags = {w["id"]: w["flag"] for w in OW["travel"]["fastTravel"]["waystones"]}
    places, waystones = [], []
    for b in load("data/economy/district_blocks.json")["blocks"]:   # the corrupted blocks (tools/gen_district_blocks.py)
        places.append({"id": b["id"], "name": b["name"], "kind": "street", "at": b["at"], "region": "lucendra"})
    for b in load("data/world/break_ins.json")["places"]:   # houses anybody may rob (Story/CampaignJobs.cs)
        if b.get("job"): places.append({"id": b["id"], "name": b["name"], "kind": "street", "at": b["at"], "region": "lucendra"})
    for b in load("data/world/street_duels.json")["duels"]: places.append({"id": "duel_" + b["id"], "name": DUELS[b["id"]], "kind": "street", "at": b["at"], "region": "lucendra"})
    for s in WB["sites"]:
        if s["id"] in HIDDEN or not s.get("name"): continue
        x, _, z = s["centre"]
        k = kind_of(s)
        reg = region_of(x, z, s["id"])
        if k == "waystone":
            ws = next(o for o in s["objects"] if o["kind"] == "waystone")
            waystones.append({"id": ws["id"], "name": clean(s["name"]), "at": [x, z], "region": reg, "flag": flags.get(ws["id"], "travel." + ws["id"].replace("_", "."))})
            continue
        if s["id"] == "w_city": continue
        places.append({"id": s["id"], "name": clean(s["name"]), "kind": k, "at": [x, z], "region": reg})
    # 12/04 quests thread (companion pass): quest sites with no block-out yet, so their scenes have a place to play
    for pid, name, x, z, reg in EXTRA_PLACES:
        places.append({"id": pid, "name": name, "kind": "site", "at": [x, z], "region": reg})

    districts = []
    for did, name, ang, r in DISTRICTS:
        a = math.radians(ang)
        districts.append({"id": did, "name": name, "at": [round(math.cos(a) * r), round(-math.sin(a) * r)],
                          "station": f"travel.station.{did}"})

    # quest "where" words -> a place, district, region or waystone id (the quest files' own words; check: every quest where resolves)
    where = {"old_castle_town": "w_old_castle", "azure_shallows": "w_lab_aqua", "saltmouth": "w_saltmouth",
             "Saiya's cart": "lumen_ring", "The outer gate": "lucendra", "The Guard post by the Ring": "lumen_ring"}

    out = {
        "_comment": "[DRAFT - Claude] generated by tools/gen_map.py (world map thread 12/04) from overworld.json, world_blockout.json and the district ring. Edit the tool.",
        "schemaVersion": 1, "status": "DRAFT",
        "bounds": {"half": 5200, "marked": OW["layout"]["markedMapHalfSize"]},
        "fog": {"cell": 250, "revealRadius": 300, "rumourRadius": 450},
        "regions": regions, "places": places, "districts": districts, "waystones": waystones,
        "where": where,
        "roads": [{"id": r["id"], "to": r["to"], "kind": r["kind"]} for r in OW["travel"]["roads"] if r["id"] != "no_road"],
        "travel": {
            "hoursPerKm": 1, "minHours": 1,
            "stationsFrom": "the district's station lights the first time you walk the district; city stations only reach city stations",
            "refuseIn": ["Blizzard"],
            "extraHours": {"Storm": 1, "Snow": 1, "HeavySnow": 1, "Sleet": 1, "Gale": 1, "Rain": 0},
            "never": ["wanted 2+", "in a fight", "in a raid", "inside a labyrinth"],
        },
        "cartographers": [
            {"id": "inkward_cartographer", "district": "inkward", "sells": ["verdant_crowns", "ice_range", "twin_mirrors", "whispering_groves", "kings_tomb"], "marks": 40},
            {"id": "saltmouth_chartseller", "place": "w_saltmouth", "sells": ["azure_expanse", "endless_reach", "verdant_veil", "east_farms"], "marks": 40},
        ],
    }
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "w", encoding="utf-8") as f: json.dump(out, f, indent=1, ensure_ascii=False); f.write("\n")
    print(f"{len(regions)} regions, {len(places)} places, {len(districts)} districts, {len(waystones)} waystones")


if __name__ == "__main__":
    main()
