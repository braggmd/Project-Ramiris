"""NG+ fresh-per-run items into data/items/items.json (systems 12/03, DRAFT; KI-11). Reads ngplus.json freshPerRun and
adds one row per item (kind "gear", its slot, the run it arrives in). Idempotent: rows with ngplusRun are replaced.
Prices are DRAFT guesses on the economy doc's trinket/tool scale; ngplus items cannot be bought unless the row says where.
Usage: python3 gen_ngplus_items.py REPO_ROOT"""
import json, os, re, sys
R = sys.argv[1]
def load(p):
    t = open(p).read(); return json.loads(re.sub(r'^\s*//.*$', '', t, flags=re.M))
ng = load(os.path.join(R, "data/progression/ngplus.json"))
ip = os.path.join(R, "data/items/items.json"); it = load(ip)
PRICE = {"trinket": 0, "tool": 120, "apparel": 0, "weapon": 0}   # only the sold lantern has a shop price
WEIGHT = {"trinket": 0.1, "tool": 1.0, "apparel": 4.0, "weapon": 2.5}
rows = [i for i in it["items"] if "ngplusRun" not in i]
for r in ng["freshPerRun"]["runs"]:
    for x in r["items"]:
        sold = "sold" in x["where"].lower()
        rows.append({"id": x["id"], "name": x["name"], "kind": "gear", "slot": x["slot"], "price": PRICE[x["slot"]] if sold else 0,
                     "weight": WEIGHT.get(x["slot"], 0.5), "stack": 1, "ngplusRun": r["run"], "where": x["where"], "does": x["does"],
                     "unsellable": not sold})
it["items"] = rows
with open(ip, "w") as f: json.dump(it, f, indent=2, ensure_ascii=False); f.write("\n")
print("items.json:", len(rows), "rows,", sum(1 for i in rows if "ngplusRun" in i), "NG+")
