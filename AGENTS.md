# AGENTS.md — working on Remiris (Godot 4.7 .NET)

## Build and test
- Build: `dotnet build` (needs DOTNET_ROOT set to a .NET 8+ SDK).
- Full suite: `godot --headless --path . --fixed-fps 60 res://tests/core_loop_test.tscn`. It writes `tests/last_test_results.txt`.
- v6 checks only: add `-- --v6-only`. To run one tag: `-- --tag input|combat|skills|saves|debug|hud|powers`. These write `tests/last_v6_results.txt`.
- Scenarios: `godot --headless --path . --fixed-fps 60 res://debug/ScenarioRunner.tscn [-- --scenario <id> | --tag <t>]`. They write `tests/last_scenario_results.txt`.

## Rules
- Mark every new tuning number `// PROTOTYPE` in `scripts/Remiris/Shared/Constants.cs`.
- Keep pad bindings in `scripts/Remiris/Core/PadMap.cs` and keyboard bindings in `project.godot` / `InputActions.cs`.
- Add a `Check(ok, name, detail, tag)` for each new behaviour.
- Use the `Dbg` API (`scripts/Remiris/Debug/Dbg.cs`) for test setup. Don't poke private state.
- A new scenario is a JSON file in `debug/scenarios/` and needs no code.
- In player-facing text, write "sync", not "combo".
