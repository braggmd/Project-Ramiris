# Waiting patches

Patches from the other work threads that are **not yet applied** to this branch. Everything older is already in the tree.

- `waiting/systems/` 0048 to 0054: boss and economy numbers, route bot fixes, platform layer, crash marker, pad bindings.
- `waiting/levels/` 0024 and 0025: draw-call pass, Rabbit Folk valley, the Festival course side of the Prologue hand-off.
- `waiting/coop/`: the split-screen co-op set, cut from commit 4421e36d.

Apply one at a time from the repo root:

```
git apply --3way --exclude='*.uid' --exclude='scripts/Remiris/Core/BuildStamp.Generated.cs' patches/waiting/<folder>/<file>.patch
```

If `data/story/flags.json` conflicts, keep this branch's copy and run `python3 tools/merge_flags_from_patch.py <patch>`. Run `bash scripts/dev/check.sh full` after each group. See `docs/SLICE.md` for how to run the slice.
