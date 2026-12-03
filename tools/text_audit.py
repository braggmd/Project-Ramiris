#!/usr/bin/env python3
"""List English typed straight into C# UI code: the migration list for GameText (systems 12/03, DRAFT).

Finds  .Text = "..."  /  Text = $"..."  /  TooltipText  /  Post("...")  /  new Label { Text = ... }  literals and
marks each one MATCH (the same English already has a key in data/text, so swap in GameText.T(key)) or NEW (needs a key).
Debug and tuning panels (Debugging/, Tuning/, Prototypes/) are left out: they are not shipped text.
Usage: python3 tools/text_audit.py [--md out.md]
"""
import os, re, sys
sys.path.insert(0, os.path.dirname(__file__))
from text_export import text_lines

SKIP = ("/Debugging/", "/UI/DebugMenu.cs", "/Tuning/", "/Prototypes/", "/Platform/", "/Text/")
RX = re.compile(r'(?:\b(?:Text|TooltipText|PlaceholderText)\s*=\s*|\bPost\(|\bToast\()\$?"((?:[^"\\]|\\.){2,})"')


def main():
    by_text = {}
    for k, v in text_lines().items(): by_text.setdefault(v.strip().lower(), k)
    rows = []
    for dp, _, fs in os.walk("scripts"):
        for f in fs:
            p = os.path.join(dp, f).replace("\\", "/")
            if not f.endswith(".cs") or any(s in "/" + p for s in SKIP): continue
            for n, line in enumerate(open(p, encoding="utf-8"), 1):
                if line.strip().startswith("//"): continue
                for m in RX.finditer(line):
                    s = m.group(1)
                    if not re.search(r"[A-Za-z]{2}", s): continue
                    key = by_text.get(s.strip().lower())
                    rows.append((p, n, "MATCH" if key else "NEW", key or "", s))
    md = "--md" in sys.argv
    out = sys.argv[sys.argv.index("--md") + 1] if md else None
    files = len({r[0] for r in rows}); match = sum(r[2] == "MATCH" for r in rows)
    head = f"{len(rows)} hard-coded UI strings in {files} files; {match} already have a data/text key."
    if out:
        with open(out, "w", encoding="utf-8") as w:
            w.write("# Hard-coded UI text (tools/text_audit.py)\n\n" + head + "\n\n| File | Line | State | Key | Text |\n|---|---|---|---|---|\n")
            for p, n, st, k, s in rows: w.write(f"| `{p}` | {n} | {st} | `{k}` | {s.replace('|', '/')[:80]} |\n")
    else:
        for p, n, st, k, s in rows: print(f"{p}:{n}\t{st}\t{k}\t{s[:70]}")
    print(head)


if __name__ == "__main__":
    main()
