#!/usr/bin/env python3
"""Copy the story thread's game files from the vault (Claude/scripts/) into data/.

Usage: python3 tools/sync_story.py <vault Claude/scripts folder> [--dry]

Conversation folders go to data/dialogue/, quests to data/quests/, routes to data/tests/routes/,
cutscenes to data/cutscenes/, and the few single files to their homes. Boss files belong to the
systems thread and are skipped. Files the game has that the vault no longer has are listed, not deleted.
"""
import filecmp
import os
import shutil
import sys

FOLDERS = {
    "quests": "data/quests",
    "routes": "data/tests/routes",
    "cutscenes": "data/cutscenes",
    "levels": "data/levels",
    "endings": "data/endings",
    "lore": "data/lore",
    "places": "data/places",
    "text": "data/text",
    "kings_hands": "data/story/kings_hands",
    "cutscene_direction": "data/cutscenes/direction",
}
SINGLE = {
    "labyrinths/personal_steps.json": "data/lore/personal_steps.json",
    "glossary/glossary.json": "data/lore/glossary.json",
    "documents/documents.json": "data/lore/documents.json",
}
SKIP = {"bosses", "cutscene_direction", "encounters"}   # data, not talk (story thread 12/03)
# Level files the levels thread has grown past the vault copy (shops, homes, life). Never overwritten here.
KEEP = {"data/levels/world_blockout.json"}


def main():
    src = sys.argv[1]
    dry = "--dry" in sys.argv
    copied, same = [], 0
    vault_talks = set()
    for d in sorted(os.listdir(src)):
        full = os.path.join(src, d)
        if not os.path.isdir(full) or d in SKIP or d.startswith("."):
            continue
        for f in sorted(os.listdir(full)):
            if not f.endswith(".json"):
                continue
            rel = f"{d}/{f}"
            if rel in SINGLE:
                dst = SINGLE[rel]
            elif d in FOLDERS:
                dst = os.path.join(FOLDERS[d], f)
            elif d in ("labyrinths", "glossary", "documents"):
                dst = os.path.join("data/dialogue", f) if d == "labyrinths" else None
            else:
                dst = os.path.join("data/dialogue", f)
            if dst is None or dst in KEEP:
                continue
            if dst.startswith("data/dialogue/"):
                vault_talks.add(f)
            s = os.path.join(full, f)
            if os.path.exists(dst) and filecmp.cmp(s, dst, shallow=False):
                same += 1
                continue
            copied.append(dst)
            if not dry:
                os.makedirs(os.path.dirname(dst), exist_ok=True)
                shutil.copyfile(s, dst)
    extra = sorted(f for f in os.listdir("data/dialogue") if f.endswith(".json") and f not in vault_talks)
    print(f"copied {len(copied)}, unchanged {same}")
    for c in copied:
        print("  ", c)
    if extra:
        print(f"{len(extra)} game talks the vault does not have (left alone):", " ".join(extra[:40]))


if __name__ == "__main__":
    main()
