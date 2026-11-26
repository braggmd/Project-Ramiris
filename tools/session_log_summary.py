#!/usr/bin/env python3
"""Summarise a Remiris session JSONL file, or every session_*.jsonl in a folder."""

import json
import sys
from collections import Counter
from pathlib import Path


def files_of(path: Path):
    if path.is_dir():
        found = sorted(path.glob("session_*.jsonl"))
        return found
    return [path]


def percentile(values, p):
    if not values:
        return None
    ordered = sorted(values)
    if len(ordered) == 1:
        return ordered[0]
    rank = (len(ordered) - 1) * p
    lo = int(rank)
    hi = min(lo + 1, len(ordered) - 1)
    frac = rank - lo
    return ordered[lo] * (1 - frac) + ordered[hi] * frac


def main(argv):
    if len(argv) != 2:
        print("usage: session_log_summary.py <file.jsonl | folder>", file=sys.stderr)
        return 2
    path = Path(argv[1])
    if not path.exists():
        print(f"missing: {path}", file=sys.stderr)
        return 1
    counts = Counter()
    casts = Counter()
    modes = Counter()
    deaths = Counter()
    fps = []
    bad = 0
    header = None
    for file in files_of(path):
        for line in file.read_text(encoding="utf-8").splitlines():
            line = line.strip()
            if not line:
                continue
            try:
                row = json.loads(line)
            except json.JSONDecodeError:
                bad += 1
                continue
            kind = row.get("type", "?")
            counts[kind] += 1
            if kind == "session" and header is None:
                header = row
            elif kind == "cast":
                casts[row.get("power", "?")] += 1
                modes[row.get("mode", "?")] += 1
            elif kind == "death":
                deaths[row.get("who", "?")] += 1
            elif kind == "perf":
                value = row.get("fps")
                if isinstance(value, (int, float)):
                    fps.append(float(value))
    print(f"files: {len(files_of(path))}")
    if header:
        print(
            "session: sha={sha} branch={branch} version={version} os={os} device={device} difficulty={difficulty}".format(
                sha=header.get("sha", "?"),
                branch=header.get("branch", "?"),
                version=header.get("version", "?"),
                os=header.get("os", "?"),
                device=header.get("device", "?"),
                difficulty=header.get("difficulty", "?"),
            )
        )
    print("events:")
    for kind, n in sorted(counts.items()):
        print(f"  {kind}: {n}")
    print("casts:")
    if not casts:
        print("  (none)")
    for power, n in sorted(casts.items()):
        print(f"  {power}: {n}")
    print("cast modes:")
    if not modes:
        print("  (none)")
    for mode, n in sorted(modes.items()):
        print(f"  {mode}: {n}")
    print("deaths:")
    if not deaths:
        print("  (none)")
    for who, n in sorted(deaths.items()):
        print(f"  {who}: {n}")
    if fps:
        print(
            "fps: n={n} p50={p50:.1f} p95={p95:.1f} min={mn:.1f} max={mx:.1f}".format(
                n=len(fps),
                p50=percentile(fps, 0.50),
                p95=percentile(fps, 0.95),
                mn=min(fps),
                mx=max(fps),
            )
        )
    else:
        print("fps: (no samples)")
    if bad:
        print(f"unparsed lines: {bad}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main(sys.argv))
