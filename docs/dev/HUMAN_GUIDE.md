# Guide for people

No coding needed for anything on this page.

## Jump straight to a part of the game

Press **F2** in the game for the debug menu. Useful rows:

| Row | What it does |
|---|---|
| Lockdown, Day 1 / Act 1 … Act 5 | Start the campaign at that chapter |
| Skip objective | Finish the current objective as if you did it |
| Cutscene: *name* | Play that cutscene in the plaza |
| Story overlay | Small panel: chapter, objective, position, priests / trials / grammar, newest story flags |
| Save screenshot | Saves a PNG and tells you where |
| Dump state | Saves the whole game state as a text file (send this with a bug report) |
| Export story text | Writes every story card and boss line to one file you can edit |
| Check data files | Checks your cutscene and story edits and shows the first problem |

Other keys: **F3** live tuning, **F4** settings, F2 › *Festival (New Game)* plays the Festival course, **J** journal.

From a shortcut or terminal you can start anywhere by adding switches after `--`:

```
RemirisCoreLoopTest.exe -- --chapter=3
RemirisCoreLoopTest.exe -- --trial=2
RemirisCoreLoopTest.exe -- --lockdown
RemirisCoreLoopTest.exe -- --cutscene=festival_speech
RemirisCoreLoopTest.exe -- --cutscene=festival_speech --cutscene-hold=4     (freeze on shot 4 to look at the staging)
```

Chapters: `lockdown`, `1.1`, `1.2`, `1.3`, `2.1`, `2.2`, `3`, `4`, `5`, `end`.

## Change story text without code

1. F2 > **Export story text**. It writes `story_export.json` and shows the folder.
2. Open it in any text editor. Each card has a `title` and a `body`. Each boss has two lines (phase 2, phase 3).
3. Keep only the entries you changed, and save the file as `story_overrides.json` in that same folder.
4. Start the game. Your text is used. Nothing needs rebuilding.

To make an edit part of the project for everyone, put the same entries in `data/story/overrides.json` in the repo.

The check (F2 > **Check data files**) tells you if a key is misspelled, and flags three writing slips: the word "combo" (player text says "sync"), an "X, not Y" sentence, and a list of three.

## Change a cutscene without code

Cutscenes are text files in `data/cutscenes/`. [CUTSCENES.md](CUTSCENES.md) explains every field. The loop is:

1. Edit the file: move an actor, change a line, change how long a shot lasts.
2. Run the game with `-- --cutscene=NAME --cutscene-hold=N` to freeze on shot N and look at it.
3. F2 > **Check data files**.

## Playtest notes that are easy to act on

A good note says where, what you did, and what happened: "Trial 3, second gold ring, sprint jump from the edge, fell short twice."
If you can, add F2 > **Dump state** right after it happens. The file holds your position, chapter, objective and flags, so nobody has to guess.
The session log, when it is on, records every hit, cast and checkpoint with times; its fields are in `docs/playtest/SESSION_LOG.md`.
