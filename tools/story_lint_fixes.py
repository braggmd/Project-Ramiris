#!/usr/bin/env python3
"""Game-side wording fixes for story lines the lint flags (list of three, "X, not Y", heart values).
Run after tools/sync_story.py. Each pair is applied only where the old text is still present,
so fixes the story thread makes in the vault simply stop matching."""
import glob

FIXES = [
    ("He whistles once, low, and points at", "He gives one low whistle and points at"),
    ('"heart": "bad"', '"heart": "evil"'),
    ("Like you will, maybe, when you're old", "Like you might sound when you're old"),
    ("Permit, permit, hearing, permit.", "Permit. Permit again. Then a hearing, then one more permit."),
    ("like an eggshell, quietly, piece by piece,", "like an eggshell, one quiet piece at a time,"),
    ("like a lantern shell, quietly, piece by piece,", "like a lantern shell, one quiet piece at a time,"),
    ("like an eggshell, quietly, and the pieces", "like an eggshell, without a sound, and the pieces"),
    ("At the road she says, quietly, It said", "At the road she speaks low. It said"),
    ("She comes back an hour later, soaked, with the Shard", "She comes back an hour later, soaked through and holding the Shard"),
    ("as through any labyrinth gate, not knowing it leads", "as through any labyrinth gate. Nothing tells them it leads"),
    ("Inside. Inside, now, and bar the door.", "Inside. Get inside and bar the door."),
    ("stands up on your palm, calm, as if it had never", "stands up calm on your palm, as if it had never"),
    ("leans toward you for a moment: dust, thread, the edge of your own shadow.", "leans toward you for a moment, from the dust to the edge of your own shadow."),
    ("I sell lamps, love, if you ever want something that lasts.", "I sell lamps, love. Come by if you ever want something that lasts."),
    ("Inside. Inside, now, both of you, don't look at it.", "Inside. Both of you, inside now. Don't look at it."),
    ("Hundreds of people in fine clothes, laughing, shaking hands.", "Hundreds of people in fine clothes laugh and shake hands."),
    ("from a child, gently, and says it", "from a child, gently. Then it says it"),
    ("It just stops, everywhere, at once, the way a song stops.", "It just stops everywhere at once, the way a song stops."),
    ("he stops, laughs again, and walks past it.", "he stops and laughs again. Then he walks past it."),
    ("he stops, laughs, and walks past it.", "he stops and laughs. Then he walks past it."),
    ("stands in front of you again, whole, every window lit.", "stands whole in front of you again, with every window lit."),
]

changed = 0
for path in glob.glob("data/**/*.json", recursive=True):
    if "_archive" in path:
        continue
    with open(path, encoding="utf-8") as f:
        s = f.read()
    t = s
    for a, b in FIXES:
        t = t.replace(a, b)
    if t != s:
        with open(path, "w", encoding="utf-8") as f:
            f.write(t)
        changed += 1
        print("fixed", path)
print(changed, "file(s) changed")
