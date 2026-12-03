#!/usr/bin/env python3
"""Turn the story thread's repeatable world content into game data (systems 12/03, DRAFT).

Usage: python3 tools/world_content_sync.py <vault Claude/scripts/encounters/world_content_v1.json> [out]
Writes data/world/world_content.json. Story owns the words; this step only renames keys to the game's names:
  - region ids -> overworld.json ids (crowns -> verdant_crowns, lake -> twin_mirrors, ...)
  - weather words -> ecology.json ids (Chime Storm -> chime_storm, low tide -> low_tide, ...)
  - need checks -> QuestLog.Holds grammar (settlement.{id}=x -> ws.settle.{id}.state=x, act>=3 -> ws.act>=3, ...)
  - pay -> work_orders.json payByAct by size (S = small, M = medium); the story's own pay table is dropped
Fix words in the story file and re-run; fix numbers here or in work_orders.json, never in the output.
"""
import json, os, re, sys

REGION = {"city": "city", "east_farms": "east_farms", "crowns": "verdant_crowns", "ice_range": "ice_range",
          "groves": "whispering_groves", "lake": "twin_mirrors", "reach": "endless_reach", "veil": "verdant_veil",
          "azure": "azure_expanse", "peaks": "frostshatter_peaks"}
WEATHER = {"any": "any", "clear": "clear", "rain": "rain", "fog": "fog", "storm": "storm", "snow": "snow", "blizzard": "blizzard",
           "chime storm": "chime_storm", "thunderstep storm": "thunderstep", "veil storm": "veil_storm",
           "low tide": "low_tide", "war-currents": "war_currents"}
SIZE = {"S": "small", "M": "medium", "L": "large"}
# DRAFT: whose standing "giver" means, by region (existing ws.standing.* ids); regions not listed have no giver faction yet
GIVER_FACTION = {"city": "guard", "east_farms": "reach", "endless_reach": "reach", "azure_expanse": "sea"}


def need(n):
    out = []
    for side in n.split("|"):
        s = side.strip()
        m = re.fullmatch(r"settlement\.(\{\w+\}|any|\w+)=(\w+)", s)
        if m:
            sid = "*" if m.group(1) == "any" else m.group(1)
            out.append(f"ws.settle.{sid}.state={m.group(2)}"); continue
        m = re.fullmatch(r"act>=(\d)", s)
        if m: out.append(f"ws.act>={m.group(1)}"); continue
        m = re.fullmatch(r"law\.warrant>=(\d)", s)
        if m: out.append(f"ws.wanted>={m.group(1)}"); continue
        m = re.fullmatch(r"weather\.\w+\.next=(\w+)", s)
        if m: out.append(f"weather.next={WEATHER.get(m.group(1).lower(), m.group(1))}"); continue
        m = re.fullmatch(r"(side\.pits\.rank|sludge\.\{?\w+\}?\.spread)>=(\d+)", s)
        if m: out.append(f"ws.{m.group(1)}>={m.group(2)}"); continue
        m = re.fullmatch(r"work\.(\w+)\.sold_recent", s)
        if m: out.append(f"recent:work.{m.group(1)}.sold"); continue
        out.append(s)
    return "|".join(out)


def weather(ws):
    res = []
    for w in ws:
        k = w.strip().lower()
        if k not in WEATHER: raise SystemExit(f"unknown weather '{w}': add it to WEATHER (and ecology.json if it changes spawns)")
        res.append(WEATHER[k])
    return sorted(set(res))


def main():
    src = sys.argv[1]
    out = sys.argv[2] if len(sys.argv) > 2 else "data/world/world_content.json"
    d = json.load(open(src, encoding="utf-8"))
    reg = lambda r: (lambda k: REGION[k] if k in REGION else (_ for _ in ()).throw(SystemExit(f"unknown region {r!r}")))(r.strip().replace(" ", "_"))
    res = {"schemaVersion": 1, "status": "DRAFT", "source": "story Claude/scripts/encounters/world_content_v1.json via tools/world_content_sync.py",
           "about": d.get("about", ""), "storyRules": d.get("rules", {}),
           "rules": {"boardSize": 3, "addAtDawn": 1, "fullPayJobsPerDay": 4, "pastCapPay": 0.5,
                     "payFrom": "data/economy/work_orders.json payByAct (S small, M medium) x the resolution's payMult",
                     "deedWeight": {"S": 1, "M": 2, "L": 3}, "roadGapSeconds": 180, "roadSiteSeconds": 60,
                     "rumoursPerTavern": 3, "rumourEventDays": 2, "giverFaction": GIVER_FACTION},
           "regions": {}, "templates": [], "notices": [], "road": [], "rumours": [], "leads": []}
    for k, v in d["regions"].items():
        res["regions"][reg(k)] = {"name": v["name"], "givers": v["givers"], "sites": v["sites"], "fauna": v["fauna"],
                                  "weather": weather(v.get("weather", [])), "acts": v["acts"]}
    for t in d["notice_templates"]:
        res["templates"].append({"id": t["id"], "kind": t["kind"], "title": t["title"], "text": t["text"], "slots": t["slots"],
                                 "regions": [reg(r) for r in t["regions"]], "size": SIZE[t["size"]], "cooldownDays": t["cooldown_days"],
                                 "resolutions": [{"id": r["id"], "label": r["label"], "result": r["result"], "deed": r.get("deed"),
                                                  "payMult": r.get("pay_mult", 1.0), "standing": r.get("standing") or {}} for r in t["resolutions"]]})
    for n in d["notices"]:
        res["notices"].append({"id": n["id"], "template": n["template"], "region": reg(n["region"]), "acts": n["acts"], "giver": n["giver"],
                               "title": n["title"], "text": n["text"], "fill": n.get("fill", {}), "variant": n.get("variant") or ""})
    for e in d["road_encounters"]:
        res["road"].append({"id": e["id"], "region": reg(e["region"]), "parts": e["time"], "weather": weather(e["weather"]),
                            "acts": e["acts"], "need": need(" | ".join(e["need"])) if e.get("need") else "", "who": e["who"],
                            "lines": e["lines"], "cooldownDays": e["cooldown_days"],
                            "choices": [{"label": c["label"], "result": c["result"], "deed": c.get("deed"), "give": c.get("give") or ""} for c in e["choices"]]})
    for r in d["rumours"]:
        taverns = r["taverns"]
        taverns = ["any"] if taverns == "any" else [reg(x.strip()) for x in taverns.split(",")]
        res["rumours"].append({"id": r["id"], "kind": r["kind"], "priority": r["priority"], "taverns": taverns,
                               "need": need("|".join(r["need"])) if r.get("need") else "", "lines": r["lines"],
                               "pointsTo": r.get("points_to") or {}, "expiresDays": r.get("expires_days", 0)})
    for l in d["leads"]:
        res["leads"].append({"id": l["id"], "find": l["find"], "kind": l["kind"],
                             "tiers": [{"tier": t["tier"], "source": t["source"], "text": t["text"], "marksMap": t["marks_map"]} for t in l["tiers"]]})
    os.makedirs(os.path.dirname(out) or ".", exist_ok=True)
    json.dump(res, open(out, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    print(f"{out}: {len(res['templates'])} templates, {len(res['notices'])} notices, {len(res['road'])} road, {len(res['rumours'])} rumours, {len(res['leads'])} leads")


if __name__ == "__main__":
    main()
