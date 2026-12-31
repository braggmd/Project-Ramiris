#!/usr/bin/env python3
"""12/31, Claude: every sound in the game that still has to be replaced by a recording. 12/31: footsteps, blows, breaking things and menus are recordings now (gen_recorded.py).
  python3 tools/audio/list_placeholders.py [--md FILE] [--check]
Writes data/audio/replace_list.csv: id, what it is made of now (tone = a bare tone from AudioCatalog, file = a generated file in audio/sfx),
the group it belongs to, seconds, how many places in the code play it, state and note. When a real recording takes a sound's place, set its
state to "real" ("part" = a recording laid over a made sound: still on the list): the script keeps that. --check fails when a sound is missing from the list. --md also writes a page to read."""
import csv, os, re, subprocess, sys, wave
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..")); SFX = os.path.join(ROOT, "audio", "sfx"); SRC = os.path.join(ROOT, "scripts", "Remiris"); OUT = os.path.join(ROOT, "data", "audio", "replace_list.csv")
GROUPS = [("Homes and lanes", "lane_|lamp_"), ("Footsteps", "step_|thrall_step"), ("Menus and buttons", "ui_|equip|toggle|polarity_select|card|save_|objective|upgrade"), ("Powers", "cast_|weave_|overload|conduit|thrum|spell|manifest|rx_|polarity|teleport"),
          ("Fire, water and weather", "el_|st_|mat_|sludge|weather|rain|thunder|wind"), ("Things breaking", "break_|rock_|boulder|smith"), ("Foes", "ai_sfx|enemy|thrall|hulk|tell_|perilous|boss|warden|spotted|binder|guard_alert"),
          ("Blows and guards", "swing|hit_|block|parry|deflect|guard|dodge|posture|finisher|player_"), ("Two players", "coop_"), ("Eating, finding, buying", "consume|pickup|forage|eat|buy|sell|glint|chest")]


def group(i): return next((g for g, p in GROUPS if re.match(p, i) or re.search("(^|_)(" + p + ")", i)), "Story and the rest")


def seconds(path):
    if path.endswith(".wav"):
        with wave.open(path, "rb") as w: return w.getnframes() / w.getframerate()
    r = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", path], capture_output=True, text=True); return float(r.stdout or 0)


def main():
    code = {}
    for d, _, fs in os.walk(SRC):
        if "Tests" in d: continue
        for f in fs:
            if f.endswith(".cs"): code[f] = open(os.path.join(d, f), encoding="utf-8").read()
    tones = {}
    for f, t in code.items():
        for m in re.finditer(r'(?:\["|Add\(")([a-z0-9_]+)(?:"\] = |", )new\(Wave\.\w+, [^\n]*', t):
            n = re.search(r'Note: "([^"]*)"', m[0]); s = re.match(r'.*?new\(Wave\.\w+, [-\d.f]+, [-\d.f]+, ([\d.]+)f?', m[0]); tones[m[1]] = (float(s[1]) if s else 0, n[1] if n else "")
    files = {os.path.splitext(f)[0]: os.path.join(SFX, f) for f in sorted(os.listdir(SFX)) if f.endswith((".wav", ".ogg"))}
    text = "\n".join(t for f, t in code.items() if f != "AudioCatalog.cs"); old = {r["id"]: r for r in csv.DictReader(open(OUT, encoding="utf-8"))} if os.path.exists(OUT) else {}
    rows = []
    for i in sorted(set(tones) | set(files)):
        made = "file" if i in files else "tone"; note = re.sub(r"^PROTOTYPE:? ?|\(PROTOTYPE\)", "", tones.get(i, (0, ""))[1]).strip()
        state = old.get(i, {}).get("state", "placeholder"); made = "recording" if state == "real" else made
        rows.append(dict(id=i, made=made, group=group(i), seconds=f"{seconds(files[i]) if i in files else tones[i][0]:.2f}", places=len(re.findall(f'"{i}"', text)), state=state, note=note))
    if "--check" in sys.argv:
        gone = [r["id"] for r in rows if r["id"] not in old] + [i for i in old if i not in {r["id"] for r in rows}]; print("ok" if not gone else "not in step with the game: " + ", ".join(gone)); sys.exit(1 if gone else 0)
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "w", newline="", encoding="utf-8") as f: w = csv.DictWriter(f, fieldnames=list(rows[0])); w.writeheader(); w.writerows(rows)
    todo = [r for r in rows if r["state"] != "real"]; print(f"{len(rows)} sounds, {len(todo)} to replace: {sum(r['made'] == 'tone' for r in todo)} bare tones, {sum(r['made'] == 'file' for r in todo)} generated files")
    if "--md" in sys.argv:
        with open(sys.argv[sys.argv.index("--md") + 1], "w", encoding="utf-8") as f:
            for g in [g for g, _ in GROUPS] + ["Story and the rest"]:
                of = [r for r in todo if r["group"] == g]
                if of: f.write(f"### {g} ({len(of)})\n\n| Sound | Now | Seconds | Heard as |\n|---|---|---|---|\n" + "".join(f"| `{r['id']}` | {r['made']} | {r['seconds']} | {r['note'].replace('|', '/')} |\n" for r in of) + "\n")


if __name__ == "__main__": main()
