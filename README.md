# Ramiris

An action-adventure with light RPG parts, in the style of the Jak and Daxter trilogy (genre locked by Oriid, 12/05).
Godot 4.7.2 .NET / C#. Working branch: `claude/v9-integration`. `main` moves only when a build is solid.

This file says what the game is now and how to work on it. The version history (v6 to v9 notes, old controls tables)
is in `docs/history/README_v6_to_v9_history.md`. Old held-branch notes are in `docs/history/PENDING_FIXES_v7_held_branches.md`.

## What a New Game plays today

- **Before:** the Festival course (single player), the attack, the first death by origin, the years.
- **Chapter 1, Nobody:** the Awakening at the temple, the Guard's distrust, the paymaster duel, the Lamp Cellars
  (Pyre) and the Flame's candidate writ. The dream after the writ opens Remember (keep-knowledge reload).
- **Chapter 2, Sworn:** the Flame's house, the first writ job, the Ice Dungeon (Hoarfrost), the Second Cascade
  (Ysgar dies there), then the Flame's Test and oath.
- **Chapter 3, Pressure:** the Reach, Stormheart (Volt), the Azure Shallows (Aqua), Ironroot Cathedral (Thrum), Choke 3,
  Korrund's duel to the death. The player wears the Flame's plates from here on.
- **Chapter 4, The Open Board:** the priest hunts in the player's order, the Deep Warren (Draw).
- **Chapter 5, The Break:** the seal, Wade, the accounts, the First King's tomb (Dawnlight), Cassius, the ending.
- **After:** the morning after, writ jobs, the echo on the temple steps and New Game+.

The story runs from quest files (`data/quests/`, routes in `data/tests/routes/act1..act5.json`, `after.json`) inside
the Lumen Ring plaza scene and its pocket levels (slice rooms, labyrinths, arenas). The open `world` level (districts,
work board, shops, bounties, rooftop runs) is built but loads only with a dev switch: see the 12/16 design audit
(vault `Claude/plan/Design_audit_2026-12-16_v1_OPTION.md`) for what that means and the ranked work list.

## Set up, build, test

```
bash scripts/dev/setup.sh            # Godot + .NET; in the cloud: apt-get install dotnet-sdk-8.0, DOTNET_ROOT=/usr/lib/dotnet
tools/fetch_proxy_art.sh && godot --headless --path . --import    # proxy models (git lfs pull for art/anim/*.glb)
dotnet build RemirisTest.sln
bash scripts/dev/check.sh            # build, format, data check, the tags for files you changed; last line RESULT: PASS|FAIL
bash scripts/dev/test.sh             # full suite (about 16 to 30 minutes); --tag <name> for one tag
scripts/dev/suite_split.sh          # the same checks over four processes at once, sooner on a box with 4 cores and 16 GB
```

Known in a cloud box: the anim/castanim/lefthand tags fail when `art/anim/*.glb` are LFS pointers; `openai`
(enc_2_01) and the chemistry CPU check are timing flakes in full runs. `dotnet format --verify` fails on old files.

## Run and look

| Want | Command (after `--` on the godot line) |
|---|---|
| New Game | `--new-game` |
| Jump to a chapter | `--chapter=2.1` (Ch3), `--chapter=3` (Ch4), `--chapter=4` (Ch5), `--chapter=after` |
| Dev text and menus | `--dev` |
| The open world level | `--level=world` |
| Bots | `--crash-bot=r.json [--crash-bot-mix --crash-bot-until=FLAG]`, `--fight-bot=r.json --fight-bot-until=FLAG`, `--campaign-bot` |
| The two-hour slice | `--new-game --origin=family --slice` (start later: `--slice-from=QUEST`); a bot walks it: `--slice-bot=r.json --slice-ways=drain,hatch --slice-lane`, add `--slice-patient` to wait for backs to turn |
| A picture | `scripts/dev/shot.sh`; state as JSON: `scripts/dev/state.sh` |

Every run writes `logs/run_*.log` next to the game (and `CRASH_*.txt` after a crash).

## Rules for changes

- Read `AGENTS.md` first. Tuning numbers go in `scripts/Remiris/Shared/Constants.cs` marked `// PROTOTYPE`.
- Every new behaviour gets a `Check(ok, name, detail, tag)`. In player text a two-hand reaction is a "sync", never a "combo".
- Story words live in data (`data/dialogue/`, `data/text/`, `data/cutscenes/`) or `Story/StoryDraft.cs`, tagged DRAFT.
  Run `tools/merge_dialogue_chains.py` after any generator that writes talks. Side talks with no other trigger need a
  `data/world/talk_spots.json` row (`--validate-data` fails otherwise).
- Push tested work to `claude/v9-integration` (full suite green apart from the known flakes, no force-push).

Where the code lives: `CODEMAP.md`. What is open: `PENDING_FIXES.md`.
