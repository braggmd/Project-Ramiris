# Guide for AI agents

Read `/AGENTS.md` first (rules), then `/CODEMAP.md` (where things are). This page is the working loop.

## The loop

1. Make the change on a `claude/<feature>` (or your own prefix) branch. Never on `main` or `cursor/*`.
2. `bash scripts/dev/check.sh` — builds, checks formatting, checks the data files, runs the test tags that match the files you touched.
   Its last line is `RESULT: PASS ...` or `RESULT: FAIL ...`. Quote that line in your report.
3. Look at what you built (below). A passing test is not a look.
4. Before a hand-off: `bash scripts/dev/check.sh full` (about four minutes).

| Command | Use |
|---|---|
| `scripts/dev/check.sh quick` | build + format + data, about a minute |
| `scripts/dev/check.sh campaign devtools` | build + format + data + those tags |
| `scripts/dev/check.sh data` | only the cutscene / story-text / writing-rule check |
| `scripts/dev/test.sh --tag NAME` | one tag; results in `tests/last_v6_results.txt` |

One known noise source: the log may show a Jolt leak line and a "Handle is not initialized" line at exit. Both appear on
untouched code. Judge by `pass=` and `fail=`.

## Seeing the game without hands

**State as JSON (headless, no GPU).** Fields: [STATE_DUMP.md](STATE_DUMP.md).

```
bash scripts/dev/state.sh 4 --chapter=2.1                    # a few seconds into Act 2
bash scripts/dev/state.sh 60 --chapter=1.1 --campaign-bot    # the bot plays for a minute; read campaign.chapter
```

**A picture (needs xvfb-run).** Writes the PNG and the state JSON beside it.

```
bash scripts/dev/shot.sh /tmp/act3.png 6 --chapter=3
bash scripts/dev/shot.sh /tmp/s4.png 8 --cutscene=festival_speech --cutscene-hold=4
```

Software rendering runs at a few frames a second, so "seconds" here are slow game seconds. To land on an exact moment use a
switch that pins it (`--cutscene-hold=N`, `--trial=N`, `--chapter=X`) instead of timing.

**Launch switches** (all after `--`): `--chapter=X`, `--trial=N`, `--lockdown`, `--new-game` (the Festival course), `--cutscene=ID`,
`--cutscene-hold=N`, `--campaign-bot`, `--shot=PATH`, `--shot-after=S`, `--dump-state=PATH`, `--dump-after=S`, `--stay`,
`--export-story=PATH`, `--validate-data`. They are parsed in `Debug/DevTools.cs` and `Core/SceneSwitcher.cs`.

## Where story work goes

- **Words:** `Story/StoryDraft.cs` holds every card and boss line, each tagged `[DRAFT - Claude]`. `data/story/overrides.json`
  replaces any of them without a build. Do not scatter story strings through gameplay code.
- **Cutscenes:** `data/cutscenes/*.json`, format in [CUTSCENES.md](CUTSCENES.md). Add a file; it shows up in F2 and in the checks.
- **Chapter flow:** `Story/Campaign.cs`. Objectives are small async helpers (`Reach`, `Fight`, `Defend`, `Trial`, `Talk`).
  Each must honour `_skip` so the bot and the tests can pass through it.
- **Flags are the interface.** `campaign.*`, `household.*`, `upgrade.*`. Never rename a flag a save may hold.

## Rules that are easy to break

- Canon lives in Oriid's vault, not here. Do not invent lore outside `StoryDraft.cs` and the draft data files, and tag what you invent.
- New number → `Shared/Constants.cs` with `// PROTOTYPE` (add `[GUESS]` if unsourced).
- New behaviour → a `Check(ok, name, detail, tag)` in `Tests/`. Put the measured values in `detail`, so a failure explains itself.
- Player text says "sync". No "X, not Y" sentences, no lists of three; `StoryLint` enforces what it can.
- A new trial course must record its platforms in `Arena.Steps`; `TrialReach` then proves every gap is jumpable.
- Do not commit `.godot/`, `bin/`, `obj/`, `exports/`, `*.cs.uid` noise or `Core/BuildStamp.Generated.cs`.
- Ask before pushing. No PRs unless Oriid asks.

## Reporting

Say what you ran and paste the `RESULT:` line. Say what you looked at (which picture, which state field). Say what you could
not verify. A human cannot see your terminal.
