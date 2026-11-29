# Voxel mining prototype

Self-contained Godot 4.7.2 .NET first-person voxel asteroid. It is not part of the Remiris game. Open this folder as its own project.

## Run

```bash
cd prototypes/voxel_mining
godot --path .
```

Headless logic tests (no display):

```bash
cd prototypes/voxel_mining
dotnet run --project tools/TestCli/VoxelMining.Tests.csproj -c Release
godot --headless --path . --audio-driver Dummy res://tests/headless_test.tscn
```

The Godot runner writes `tests/last_results.txt`.

## Controls

- WASD move. Mouse looks. Esc releases the cursor. Click to capture it again.
- Space jumps. Hold Space in the air to jet. Fuel is the bar at the lower right. Gravity pulls toward the asteroid.
- Hold the left mouse button to mine the voxel under the crosshair. Harder ores need a later upgrade.
- Rock and copper can be mined from the start. Iron, gold, and crystal show as "too hard" until the tool tier catches up.

Mined voxels go straight into the pack. The lower-left counter is the running total. Tab inventory, the upgrade station, and breaking chunks off the asteroid land in later passes of this prototype.
