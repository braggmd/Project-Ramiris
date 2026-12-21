# Usage: python3 check.py <v9-data dir> <vault Claude dir> <report.md>. Cross-file check and a simple balance model over the DRAFT data.
import json, os, re, sys, glob
D, V, REP = sys.argv[1], sys.argv[2], sys.argv[3]
def J(p): return json.load(open(os.path.join(D,"data",p)))
issues=[]; notes=[]
def bad(owner,what): issues.append((owner,what))
POW={"Thermal","Kinetic","Electrostatic","Aqua","Resonant","Gravitational","Luminous"}
LIVE={"thrall":200,"thrall_warden":260,"thrall_pack":140,"thrall_hulk":520,"handler":60,"cultist":90,"beast":140,"skirler":110,"binder":150,"none":0}
items={i["id"]:i for i in J("items/items.json")["items"]}
prop=J("enemies/defs_proposed.json")["defs"]
defs=dict(LIVE); defs.update({k:LIVE[v["body"]] for k,v in prop.items()})
for k,v in prop.items():
    if v["body"] not in LIVE: bad("systems",f"proposed def {k} borrows unknown body {v['body']}")
# items: duplicates and upgrade needs
up=J("economy/upgrades.json")
for row in up["weapon"]+up["fieldKit"]:
    for nid,_ in row["needs"]:
        if nid not in items and nid not in ("shard_cut",): bad("systems",f"upgrades needs unknown item {nid}")
# bosses
bosses={os.path.basename(p)[:-5]:json.load(open(p)) for p in glob.glob(os.path.join(D,"data/bosses/*.json"))}
for bid,b in bosses.items():
    if b["id"]!=bid: bad("systems",f"boss {bid} id mismatch")
    if b["body"] not in LIVE: bad("systems",f"boss {bid} body {b['body']} is not live")
    for k in ("startWard","finalWard"):
        v=b.get(k)
        if v and v not in POW|{"per_build","celestial","none"}: bad("systems",f"boss {bid} {k} {v}")
# regions and districts
regions={os.path.basename(p)[:-5]:json.load(open(p)) for p in glob.glob(os.path.join(D,"data/world/regions/*.json"))}
dists={os.path.basename(p)[:-5]:json.load(open(p)) for p in glob.glob(os.path.join(D,"data/world/districts/*.json"))}
used_defs=set()
def check_enc(where,encs):
    for e in encs:
        for u in e["units"]:
            used_defs.add(u["def"])
            if u["def"] not in defs: bad("systems",f"{where}/{e['id']} uses unknown enemy {u['def']}")
        for wd in e.get("wardPool",[]):
            if wd not in POW: bad("systems",f"{where}/{e['id']} ward {wd} is not a power")
        if e.get("wardPool") and not any(prop.get(u["def"],{}).get("tier",1)>=2 or u["def"] in("thrall_warden",) for u in e["units"]):
            notes.append(f"{where}/{e['id']}: wardPool set but no tier 2 unit (ward will go unused)")
for r,x in regions.items(): check_enc("region "+r,x["encounters"])
for d,x in dists.items():
    check_enc("district "+d,x["foes"]["encounters"])
    for st,l in x["foes"]["act4"]["perStateExtra"].items():
        for u,_ in l:
            used_defs.add(u)
            if u not in defs: bad("systems",f"district {d} act4 {st} unknown {u}")
for k in prop:
    if k not in used_defs: notes.append(f"proposed def {k} is never spawned")
# street events
places=set(regions)|set(dists)|{"act4_dark","outskirts"}
for e in J("world/street_events.json")["events"]:
    if e["place"] not in places: bad("systems",f"street event {e['id']} place {e['place']} unknown")
    if not os.path.exists(os.path.join(V,e["conversation"].replace("Claude/",""))): bad("story",f"street event {e['id']} conversation missing")
# companions
for p in glob.glob(os.path.join(D,"data/companions/[a-z]*.json")):
    c=json.load(open(p))
    if c["power"] and c["power"] not in POW: bad("systems",f"companion {c['id']} power {c['power']}")
    if not glob.glob(os.path.join(V,c["banter"].replace("Claude/",""))): bad("story",f"companion {c['id']} has no banter files")
    if c["gifts"]["loved"] is None: notes.append(f"companion {c['id']}: loved gift not named yet (story thread)")
# labyrinths
labs=J("labyrinths/labyrinths.json")
for l in labs["labyrinths"]:
    k=l["firstPass"]["keeper"]["boss"]
    if k not in bosses: bad("systems",f"labyrinth {l['id']} keeper {k} has no boss file")
    if l["power"] not in POW: bad("systems",f"labyrinth {l['id']} power")
    if len(l["firstPass"]["rooms"])!=6: bad("story",f"labyrinth {l['id']} has {len(l['firstPass']['rooms'])} rooms")
    sp=l["secondPass"]
    for f in (sp["door"],sp["kingsTrial"]["entry"],sp["kingsTrial"]["passed"],sp["ownStep"]["door"],l["firstPass"]["echo"]["conversation"]):
        if f and not os.path.exists(os.path.join(V,f.replace("Claude/",""))): bad("story",f"labyrinth {l['id']} file missing: {f}")
    if not sp["ownStep"]["builtFrom"]: bad("story",f"labyrinth {l['id']} own step has no 'built from' rule")
    if k in bosses and f"labyrinth.{l['id']}.keeper" not in bosses[k].get("onWin",[]): bad("systems",f"boss {k} onWin does not set labyrinth.{l['id']}.keeper")
# skills: duplicate ids
st=J("progression/skill_trees.json"); seen={}
for t in st["classes"]+st["callings"]:
    for r in t["rows"]:
        for s in r["skills"]:
            if s["id"] in seen: bad("systems",f"skill id {s['id']} in both {seen[s['id']]} and {t['id']}")
            seen[s["id"]]=t["id"]
# heart
hc=J("story/heart.json")["choices"]
if len({c["id"] for c in hc})!=len(hc): bad("systems","heart choice ids not unique")
# home
sh=J("home/shelter.json"); rooms={r["id"] for r in sh["rooms"]}
for s in sh["stages"]:
    if isinstance(s["rooms"],list):
        for r in s["rooms"]:
            if r not in rooms and r not in("households_corner","refuge_wall"): bad("systems",f"shelter stage {s['id']} room {r} not defined")
for r in sh["residents"]:
    if r["brings"] not in rooms: bad("systems",f"resident {r['id']} brings unknown room {r['brings']}")
for r in sh["rooms"]:
    if r.get("resident") and r["resident"] not in {x["id"] for x in sh["residents"]}: bad("systems",f"room {r['id']} needs unknown resident {r['resident']}")
    for nid,_ in r.get("needs",[]):
        if nid not in items: bad("systems",f"room {r['id']} needs unknown item {nid}")
for s in sh["stages"]:
    for nid,_ in s.get("needs",[]):
        if nid not in items: bad("systems",f"stage {s['id']} needs unknown item {nid}")
pr=J("home/property.json")
for x in pr["homes"]+pr["businesses"]:
    for d in x["districts"]:
        if d not in dists: bad("systems",f"property {x['id']} district {d} unknown")

# ---------- balance model ----------
# Player damage per second (simple): weapon 20 per swing every 0.8 s (built BaseWeaponDamage), +10% per smith level,
# +1.5% per Soul Level from attributes; power 10 dps at tier 1, +20% per tier (built AffinitySyncBonusPerRank). Mixed play = weapon + 0.5 x power.
UPTIME=0.4  # share of fight time spent landing hits (blocking, dodging, moving)
SMITH_BY_ACT={1:1,2:2,3:3,4:4,5:5}; SL={1:10,2:20,3:32,4:40,5:45}; TIER={1:2,2:3,3:4,4:4,5:5}
def dps(act):
    wpn=20/0.8*(1+0.10*SMITH_BY_ACT[act])*(1+0.015*SL[act]); pw=10*(1+0.2*(TIER[act]-1))
    return (wpn+0.5*pw)*UPTIME
lines=["| Act | Soul Level | Smith | Power tier | Player DPS |","|---|---|---|---|---|"]
for a in range(1,6): lines.append(f"| {a} | {SL[a]} | +{SMITH_BY_ACT[a]} | {TIER[a]} | {dps(a):.0f} |")
first_act={k:max(1,v["reachable"][0]) for k,v in regions.items()}
TARGET=(8,45)  # seconds to clear an encounter solo, healing to rotting edge
rl=["| Region | Danger | First act | Encounter | Health | Time to clear (s) | Flag |","|---|---|---|---|---|---|---|"]
for r,x in sorted(regions.items(),key=lambda t:t[1]["danger"]):
    a=first_act[r]
    for e in x["encounters"]:
        hp=x.get("healthMult",1)*sum(defs[u["def"]]*u["count"]*(1.25 if prop.get(u["def"],{}).get("tier",1)>=2 else 1) for u in e["units"])
        t=hp/dps(a); lo,hi=6+x["danger"]*3,20+x["danger"]*6
        flag="too fast" if t<lo else "too slow" if t>hi else ""
        if flag: bad("systems",f"balance: {r}/{e['id']} clears in {t:.0f}s at act {a} (band {lo}-{hi}s)")
        rl.append(f"| {r} | {x['danger']} | {a} | {e['id']} | {hp:.0f} | {t:.0f} | {flag} |")
BOSS_ACT={"keeper_cinder_warden":1,"keeper_rime_bride":1,"keeper_linesman":2,"keeper_drowned_mercy":2,"keeper_bellwright":3,"keeper_kings_shadow":5,
 "hunt_almoner":3,"hunt_shepherd":3,"hunt_mender":3,"hunt_reader":3,"hunt_chandler":3,"hunt_vestal":3,"army_wade":2,"archon_cassius":5,"hunt_thunderhoof":2,"hunt_azure_drake":3}
bl=["| Boss | Act | Health | Fight time (min, x1.6 for ward phases) | Flag |","|---|---|---|---|---|"]
for bid,a in BOSS_ACT.items():
    b=bosses[bid]; t=b["health"]*1.6/dps(a)/60
    flag="short" if t<1.5 else "long" if t>5 else ""
    if flag: bad("systems",f"balance: boss {bid} lasts {t:.1f} min at act {a}")
    bl.append(f"| {bid} | {a} | {b['health']} | {t:.1f} | {flag} |")
# economy: earnings vs the planned upgrade per act + a stall / flat
wo=J("economy/work_orders.json"); upw={r["level"]:r["cost"] for r in up["weapon"]}
el=["| Act | Earned (doc) | Smith upgrade due | Armour (80%) | Food and lodging (30 days) | Planned buy (flat, workshop, townhouse) | Left | Flag |","|---|---|---|---|---|---|---|---|"]
for a in range(1,5):
    earn=wo["expectedTotalByAct"][a-1]; cost=upw[SMITH_BY_ACT[a]]; arm=0.8*cost; living=30*(4+10)*0.5
    buy={1:0,2:800,3:2500,4:3000}[a]; left=earn-cost-arm-living-buy; flag="tight" if left<0 else "rich" if left>earn*0.6 else ""
    if flag: bad("systems",f"economy: act {a} leaves {left:.0f} marks after the planned upgrade and living")
    el.append(f"| {a} | {earn} | {cost} | {arm:.0f} | {living:.0f} | {buy} | {left:.0f} | {flag} |")
pp=["| Property | Price | Weekly income (mid) | Weeks to pay back |","|---|---|---|---|"]
for b in pr["businesses"]:
    mid=sum(b["incomeWeek"])/2; pp.append(f"| {b['id']} | {b['price']} | {mid:.0f} | {b['price']/mid:.0f} |")
    if b["price"]/mid>40: bad("systems",f"economy: {b['id']} pays back in {b['price']/mid:.0f} weeks")
X=[f"- **{o}:** {w}" for o,w in issues if not w.startswith(("balance","economy"))] or ["- None."]
N=[f"- {n}" for n in notes] or ["- None."]
B=[f"- {w}" for o,w in issues if w.startswith(("balance","economy"))] or ["- None."]
out=["# v9-data check and balance model (DRAFT)","","Generated by `check.py`. Owners: systems = this thread (fix in the generators), story = the story thread.","",
 "## Cross-file problems","",*X,"",
 "## Notes (not errors)","",*N,"",
 "## Balance model","","Simple model, not a sim of the code: player DPS from the built base weapon (20 per swing, 0.8 s), +10% per smith level, +1.5% per Soul Level, plus half a power at 10 DPS growing 20% per tier. Only 40% of fight time lands hits. Enemy health from the built EnemyDefs x the region's healthMult; warded units x1.25. Each act also plans one property buy.","",
 *lines,"",*rl,"",*bl,"",*el,"",*pp,"",
 "## Balance flags","",*B]
open(REP,"w").write("\n".join(out)+"\n")
print(len([i for i in issues if not i[1].startswith(("balance","economy"))]),"cross-file;",len([i for i in issues if i[1].startswith(("balance","economy"))]),"balance;",len(notes),"notes")
