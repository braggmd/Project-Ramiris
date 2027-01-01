# AGENTS.md — working on Remiris (Godot 4.7 .NET)

New to the project? `HANDOVER.md` says where everything is and what comes next. The design is in Oriid's vault, not here.

## Build and test
- Build: `dotnet build` (needs DOTNET_ROOT set to a .NET 8+ SDK).
- Full suite: `godot --headless --path . --fixed-fps 60 res://tests/core_loop_test.tscn`. It writes `tests/last_test_results.txt`.
- v6 checks only: add `-- --v6-only`. To run one tag: `-- --tag input|combat|skills|saves|debug|hud|powers`. These write `tests/last_v6_results.txt`.
- Scenarios: `godot --headless --path . --fixed-fps 60 res://debug/ScenarioRunner.tscn [-- --scenario <id> | --tag <t>]`. They write `tests/last_scenario_results.txt`.

## One command before you hand over
- `bash scripts/dev/check.sh` builds, checks formatting and data files, and runs the tags for the files you changed. Its last line is `RESULT: PASS|FAIL ...`. `check.sh full` adds the whole suite.
- See the game without playing it: `scripts/dev/state.sh` (state as JSON, headless) and `scripts/dev/shot.sh` (a picture).
- Guides: `docs/dev/AI_GUIDE.md` (agents), `docs/dev/HUMAN_GUIDE.md` (people), `docs/dev/CUTSCENES.md`, `docs/dev/STATE_DUMP.md`.

## Rules
- Mark every new tuning number `// PROTOTYPE` in `scripts/Remiris/Shared/Constants.cs`.
- Keep pad bindings in `scripts/Remiris/Core/PadMap.cs` and keyboard bindings in `project.godot` / `InputActions.cs`.
- Add a `Check(ok, name, detail, tag)` for each new behaviour.
- Use the `Dbg` API (`scripts/Remiris/Debug/Dbg.cs`) for test setup. Don't poke private state.
- A new scenario is a JSON file in `debug/scenarios/` and needs no code.
- In player-facing text, write "sync", not "combo".
- Story words live in `scripts/Remiris/Story/StoryDraft.cs` (tagged `[DRAFT - Claude]`) or `data/story/overrides.json`. Cutscenes are `data/cutscenes/*.json`. Don't put story strings in gameplay code.
- Work on one working branch (until 2027-01-01 that was `claude/v9-integration`). `main` moves only when Oriid asks for it, always as a plain fast-forward of a commit whose full suite passed. No force-push, no branch deletion without Oriid.
