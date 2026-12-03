#!/usr/bin/env python3
"""Add the flag and prefix entries a patch adds to data/story/flags.json, when the patch itself will not apply.
Usage: python3 tools/merge_flags_from_patch.py PATCH..."""
import json
import re
import sys

p = 'data/story/flags.json'
d = json.load(open(p))
hn = {x["name"] for x in d["flags"]}
hp = {x["prefix"] for x in d["prefixes"]}
for pf in sys.argv[1:]:
    txt = open(pf).read()
    if "diff --git a/data/story/flags.json" not in txt:
        continue
    seg = txt.split("diff --git a/data/story/flags.json")[1].split("\ndiff --git")[0]
    # keep context lines too, so an entry whose closing brace is context still parses
    body = "\n".join(l[1:] for l in seg.splitlines() if l[:1] in "+ " and not l.startswith("+++"))
    for m in re.finditer(r'\{[^{}]*\}', body):
        try:
            o = json.loads(m.group(0))
        except ValueError:
            continue
        if "name" in o and o["name"] not in hn:
            d["flags"].append(o); hn.add(o["name"]); print("flag", o["name"])
        if "prefix" in o and o["prefix"] not in hp:
            d["prefixes"].append(o); hp.add(o["prefix"]); print("prefix", o["prefix"])
d["flags"].sort(key=lambda x: x["name"])
open(p, 'w').write(json.dumps(d, indent=1, ensure_ascii=False) + "\n")
