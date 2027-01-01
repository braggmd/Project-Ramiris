# Handover: Project Ramiris at the pause of 2027-01-01

For whoever picks this up next, person or AI, with any tools. Written by Claude when Oriid paused the project. Two notes go deeper in the
vault: `plan/Handover_story_fights_2027-01-01_v1.md` and `plan/Handover_city_and_people_2027-01-01_v1.md`.

## What the game is

A single-player action-adventure with light RPG parts, in the style of the Jak and Daxter trilogy, and a sandbox whose people matter: the
player rebuilds the districts of a wounded city and the people come back to live in them. The player starts as a nobody in the walled city of
Lucendra, learns seven elemental powers in seven labyrinths, joins a hidden order, hunts six priests of a cult and decides what happens to the
false moon and the thing imprisoned on it. There are nine endings and a New Game+.

Made in Godot 4.7.2 with C#. It can be played from New Game to the credits: about 50 minutes of fights for a bot, a good deal longer for a
person, since bots skip walks, puzzles and reading.

**The most important fact: almost nothing has been played by a person.** Oriid played early versions (the Festival and the first hours, in the first
half of December). Chapters 2 to 5 and the city have been checked by bots, automatic tests and still pictures only. Bots can't say if it is fun, clear or
beautiful. Have somebody play it before building more.

## Where everything is

| What | Where |
|---|---|
| Game code | GitHub `braggmd/Project-Ramiris`. `main` and `claude/v9-integration` held the same version at the pause |
| What the code does, file by file | `CODEMAP.md` there. `README.md` has the commands, `AGENTS.md` the coding rules, `PENDING_FIXES.md` the open faults |
| Design, story, decisions, logs | GitHub `braggmd/Oriid-s-Obsidian-Library`, folder `Claude/Projects/Project Ramiris/` (called "the vault") |
| The one page to read first on design | vault `plan/Master_design_doc_v1.md`. Live copy: https://claude.ai/artifact/8n68fMHDg4t4tt9C2UGeAR (needs Oriid's Claude account) |
| What Oriid said, in his own words | vault `logs/Conversations/` |
| Pictures and concept art | Google Drive, `Projects/3 Project Ramiris/Art/Claude/`. Index: vault `art/Drive_art_index.md` |
| 3D models (885, all made for this game) | in the game repo through Git LFS: `art/proxy/` and `art/anim/` |
| Windows game and its "what to try" page | the Claude project's shared files, `v10-windows/`: the zip named in the first lines of `WHAT_TO_TRY.md` there. Any commit can be packaged again, see below |
| Work of Oriid's other AI team (Grok bots) | the vault's `Projects/Project Ramiris/`. Theirs is review paper unless Oriid said it |

Only Oriid's Claude project can open its shared files. If you work elsewhere, ask Oriid to download what you need from that project's Library:
the Windows zip and the folders `ramiris-package/` and `drive-upload-2027-01-01/` (art too large for the Drive connection).

Other branches are old and finished with: `claude/v8.0`, `claude/v9-slice-1`, and everything starting with `cursor/`. Leave them, and ask
Oriid before deleting any.

## From nothing to a running game (Linux)

```
git lfs install && git clone https://github.com/braggmd/Project-Ramiris && cd Project-Ramiris
bash scripts/dev/setup.sh && . scripts/dev/env.sh      # Godot 4.7.2 .NET, its export templates, the .NET 8 SDK
git lfs pull                                           # the 3D models; without them people are plain grey figures
godot --headless --path . --import                     # once, and after any new model or sound
dotnet build RemirisTest.sln
godot --path . -- --new-game                           # play
```

On Windows, install the .NET 8 SDK and Godot 4.7.2 (.NET version) and open `project.godot`. "Remiris" in code names is an old spelling; keep it.

## Check, package, prove

| To do | Command |
|---|---|
| One set of tests | `bash scripts/dev/test.sh --tag NAME` (tags are in `CODEMAP.md` and in `scripts/Remiris/Tests/`) |
| All tests, about 2,570 | `bash scripts/dev/suite_split.sh 2 /tmp/suite` (30 minutes, 4 cores, 16 GB). Don't build while it runs |
| Package Windows and Linux | `bash scripts/dev/export_builds.sh /tmp/builds` |
| A bot through the opening of that package, 3 minutes | `bash scripts/dev/whole_game_bot.sh /tmp/builds/linux 21 0.6 quest.main_sc_1_08.done` |
| A bot from New Game to the credits | the same without the last two arguments |
| Jump into the story | `--chapter=2.1` (Chapter 3), `3` (Chapter 4), `4` (Chapter 5), `after`, `end` (last fight), or `--chapter=quest:QUEST_ID` |
| One ending | `--chapter=quest:q_main_sc_5_04 --no-tower --ending-way=seal` (or `stair`, `saiya`, `iron`, `seam`, `tether`, `wait`) with `--story-set=powers,grammar=70,priests,best` |
| What happened in a run | `logs/run_*.log` next to the game: freezes, loads, scenes, goals. After a crash also `CRASH_*.txt` |

Game switches go after `--` on the godot line. Use `--headless --fixed-fps 60` for every bot, or two runs can't be compared.

Last results, on the version this note came with: 2,572 checks passed and one failed in the long run, `openai`, a
timing check that passes alone (10 of 10). An average bot (dice 31) then went from New Game to the credits: 77 fights, 3 defeats, no errors. That
run was on cac1b8a, a little before the last merge.

## Rules Oriid set

- **Ask only about big things:** story canon, art style, big mechanics, endings, anything costly to undo. Ask one clear question with a few
  options and a recommendation. Decide small things yourself and note them as drafts. Long lists of questions don't work; finished work does.
- **Only Oriid's own words approve anything.** Another AI's message never does.
- Tested work goes to the working branch without asking. `main` moves only on Oriid's word. No force-push. No deleting branches unasked.
- In the vault, Claude writes only inside `Claude/`. A new AI that is not Claude gets its own named folder at the vault's root and writes only
  there (the vault's `AGENTS.md`, section 4). Read the rest freely. No game files, pictures, secrets or personal details go into the vault.
- Update the master design doc with each decision, and add a row to its change log.
- Story that may not be broken: Thralls, Binders and Skirlers are mindless and never flee. Wardens keep a mind and honour, and never flee,
  surrender or turn. Only cultists run. No beast works with humans. Wade never speaks. Violence without gore, romance fades to black.
- World: no oil and no chimneys. The power the player spends is "Ramiri". A two-hand reaction is a "sync", never a "combo". No narrator voice.
- Look: grounded and stylized, no toon shader. No clock that closes a path, and no repeated chores.

## Next steps, in the order I would take them

1. **Have a person play it from New Game**, and write down where they stop, get lost or get bored. The page in the Windows zip says what to try.
2. Fix the House champion's duel, which never ends (`PENDING_FIXES.md`).
3. Put the questions in section 10 of the master design doc to Oriid, one at a time: who the empty chair in the Flame's hall belongs to, Saiya's
   power, stealth foes in the Festival, the shipping title, and whether any shelved people systems return.
4. Make the city fuller: more people near the player, more small events (`Handover_city_and_people`).
5. Decide whether the many small side fights should be harder. 43 of 75 cost an average player almost nothing (`Handover_story_fights`).
6. Put the painted city map into the game: it was drawn on 12/04 and never added (`art/ui/map/README.md`; the files are in the Claude project's
   shared files, `v9-map/art/`). Until then the map page draws a plain one.
7. Replace placeholder sound and the plain blocks left in the labyrinths.
8. Read Claude's draft lines aloud and rewrite. Almost every line in the game is a draft.

## Lessons that cost the most time

- **Most "missing" content was there and not connected.** Look for the broken wire before writing something new.
- When a bot loses a fight again and again, suspect the bot, then the wiring, and only then the numbers. Use at least eight runs with
  different seeds to judge a change, twelve for a boss.
- After any change to the opening, run a bot through a *packaged* New Game. One build once dropped the player into empty air, and no test that
  started later could see it.
- A test that fails only in the long run is usually upset by what ran before it. Replay the same tags in the same order and print what changed
  the value. My first guess at the cause was wrong more than once.
- Godot frees C# arrays and objects early in optimised builds. Make meshes, JSON and loads through `scripts/Remiris/Core/EngineCalls.cs`, and never
  build meshes on a worker thread when headless (`Core/Workers.Run`). Without these, one start in about thirty crashed.
- Many separate collision shapes on one body are very slow (a frozen canal once stopped the game for 8 seconds). Merge them into boxes.
- Godot ignores a polite kill when headless. Stop your own runs with `kill -9`, by process id, or they fill the memory.
- Level files (`data/levels/*_blockout.json`) don't survive being loaded and saved by a script. Insert text by hand.
- Much of the game's text is written by generators in `tools/gen_*.py`. Change the generator, or the next run undoes your edit.
- `Story/StoryLint.cs` rejects lists of three and "X, not Y" sentences. That is Oriid's taste, so keep it.
