#!/usr/bin/env python3
"""Export every player-facing line to a gettext POT for translators (systems 12/03, DRAFT).

Sources:
  data/text/*.json      -> keys as GameText flattens them (ui.pause.tabs.journal, items.<id>.name, ...)
  data/dialogue/*.json  -> dialogue.<file id>.<node id>.line, .who, .opt.<n> (JSONC: // comments allowed)
msgctxt carries the key, so the same English in two places can be translated twice. Lines with {braces} get a
"#. keep: {a} {b}" note. Usage:  python3 tools/text_export.py [out.pot]   (default build/text/ramiris.pot)
Translations come back as data/text/<locale>/*.json (same shape as English) via a .po -> json step the localizer owns.
"""
import glob, json, os, re, sys

META = {"schemaVersion", "status", "draft", "about", "source", "rule", "notes", "note"}
BRACE = re.compile(r"\{([A-Za-z_][A-Za-z0-9_]*)\}")


def jsonc(path):
    s = open(path, encoding="utf-8").read()
    out, i, n, q = [], 0, len(s), False
    while i < n:  # strip // and /* */ outside strings
        c = s[i]
        if q:
            out.append(c)
            if c == "\\": out.append(s[i + 1]); i += 1
            elif c == '"': q = False
        elif c == '"': q = True; out.append(c)
        elif s.startswith("//", i): i = s.find("\n", i); i = n if i < 0 else i; continue
        elif s.startswith("/*", i): i = s.find("*/", i) + 2; continue
        else: out.append(c)
        i += 1
    return json.loads(re.sub(r",(\s*[}\]])", r"\1", "".join(out)))


def flatten(prefix, v, into):
    if isinstance(v, str): into[prefix] = v
    elif isinstance(v, dict):
        for k, c in v.items():
            if k not in META: flatten(prefix + "." + k, c, into)
    elif isinstance(v, list):
        for i, c in enumerate(v): flatten(prefix + "." + str(i), c, into)


def text_lines(root="data/text"):
    res = {}
    for f in sorted(glob.glob(os.path.join(root, "*.json"))):
        stem = os.path.basename(f)[:-5]
        for k, v in jsonc(f).items():
            if k in META: continue
            flatten(stem if k in ("strings", stem) else stem + "." + k, v, res)
    return res


def dialogue_lines(root="data/dialogue"):
    res = {}
    for f in sorted(glob.glob(os.path.join(root, "*.json"))):
        try: d = jsonc(f)
        except Exception as e: print(f"skip {f}: {e}", file=sys.stderr); continue
        did = d.get("id", os.path.basename(f)[:-5])
        for node in d.get("nodes", []):
            base = f"dialogue.{did}.{node.get('id')}"
            for k in ("who", "line"):
                if isinstance(node.get(k), str): res[f"{base}.{k}"] = node[k]
            for i, o in enumerate(node.get("options", []) or []):
                if isinstance(o, dict) and isinstance(o.get("text"), str): res[f"{base}.opt.{i}"] = o["text"]
    return res


def po(s): return '"' + s.replace("\\", "\\\\").replace('"', '\\"').replace("\n", "\\n") + '"'


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else "build/text/ramiris.pot"
    lines = {**text_lines(), **dialogue_lines()}
    os.makedirs(os.path.dirname(out) or ".", exist_ok=True)
    words = 0
    with open(out, "w", encoding="utf-8") as w:
        w.write('msgid ""\nmsgstr ""\n"Content-Type: text/plain; charset=UTF-8\\n"\n"Project-Id-Version: Ramiris DRAFT\\n"\n\n')
        for k, v in lines.items():
            b = BRACE.findall(v)
            if b: w.write("#. keep: " + " ".join("{%s}" % x for x in b) + "\n")
            w.write(f"msgctxt {po(k)}\nmsgid {po(v)}\nmsgstr \"\"\n\n")
            words += len(v.split())
    print(f"{len(lines)} lines, {words} words -> {out}")


if __name__ == "__main__":
    main()
