#!/usr/bin/env python3
"""Summarise playtest logs (user://playtest/*.jsonl) against the first-hour pacing targets.
Usage: python3 tools/playtest_summary.py LOG.jsonl [LOG2.jsonl ...]
Prints, per beat, each tester's minutes and the median against data/playtest/pacing_targets.json,
then fails, stuck moments, repeat prompts, combat times and quits. Game events only; no personal data."""
import json, sys, statistics, pathlib
root = pathlib.Path(__file__).resolve().parent.parent
targets = {b["id"]: b for b in json.load(open(root / "data/playtest/pacing_targets.json"))["beats"]}
beats, fails, stuck, prompts, combat, quits = {}, {}, {}, {}, {}, []
for path in sys.argv[1:]:
    tester, opened = pathlib.Path(path).stem, {}
    for line in open(path, encoding="utf-8"):
        e = json.loads(line)
        ev = e["ev"]
        if ev == "session.start": tester = e.get("tester", tester)
        elif ev == "beat.start": opened[e["id"]] = e["t"]
        elif ev == "beat.end" and e["id"] in opened:
            beats.setdefault(e["id"], {})[tester] = (opened[e["id"]] / 60, e["t"] / 60)
        elif ev == "fail": fails[e["beat"]] = fails.get(e["beat"], 0) + 1
        elif ev == "stuck": stuck[e["beat"]] = stuck.get(e["beat"], 0) + 1
        elif ev == "prompt.shown" and e.get("repeat"): prompts.setdefault(e["verb"], set()).add(tester)
        elif ev == "combat.end": combat.setdefault(e["foe"], []).append(e["seconds"])
        elif ev == "quit": quits.append((tester, e.get("beat", ""), round(e["t"] / 60, 1)))
print("beat        target(min)   median(min)   ok   testers")
for bid, t in targets.items():
    got = beats.get(bid, {})
    if not got: print(f"{bid:<11} {t['start']:>4}-{t['end']:<4}      -             -    0"); continue
    med = statistics.median(e - s for s, e in got.values())
    want = t["end"] - t["start"]
    ok = abs(med - want) <= 0.25 * want or abs(med - want) <= 0.5
    print(f"{bid:<11} {t['start']:>4}-{t['end']:<4}  {med:>8.1f} (want {want})  {'yes' if ok else 'NO ':<4} {len(got)}")
print("\nfails per beat:", fails or "none")
print("stuck (90 s+) per beat:", stuck or "none")
print("prompts shown again:", {k: len(v) for k, v in prompts.items()} or "none")
print("combat seconds (median):", {k: round(statistics.median(v), 1) for k, v in combat.items()} or "none")
print("quits:", quits or "none")
