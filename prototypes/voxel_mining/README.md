# Voxel mining prototype

A self-contained Godot **4.7.2 .NET** first-person asteroid miner. It is not part of the Remiris game. Open **this folder** as its own project. The parent project ignores it (`.gdignore`).

Voxel grids are the source of truth. Each 16³ chunk has a greedy mesh and concave collision. An island that loses its connection to the core becomes a `RigidBody3D` (mesh, box collision, a dust puff, a small spin). At most 24 pieces stay live. Sleeping pieces freeze, and old ones are salvaged.

## Run

```bash
cd prototypes/voxel_mining
godot --path .
```

Enter or A leaves the title card.

## Controls

Keyboard and mouse:

- WASD move. Mouse looks. Esc releases the cursor.
- Space jumps. Hold Space in the air to jet. Gravity pulls toward the nearest asteroid.
- Hold the left mouse button to mine the highlighted voxel.
- Tab is the pack. F opens the station menu. E beside the gold buoy opens it, and E again deposits ore for credits.
- 1–4 buy speed, range, hardness, and pack size. Credits are spent first. Ore is spent if you are short.
- P pauses. F3 shows frame time, the last chunk remesh, and the debris count.
- F5 saves the home asteroid cuts, the pack, the tool, and every piece still in the air. F9 puts those pieces back with their position and velocity.

Pad (Steam Deck layout):

- Left stick moves. Right stick looks.
- RT mines. A jumps and jets.
- Y pack. X upgrades. D-pad buys the four upgrades (up, right, down, left).
- Start pauses.

## Goal

Raise the tool to tier 3 (iron), then mine a crystal from a deep core. Crystal needs tool tier 5. Two more asteroids sit out in the dark. The nearer one is a crystal core.

## Tests

```bash
cd prototypes/voxel_mining
dotnet run --project tools/TestCli/VoxelMining.Tests.csproj -c Release
godot --headless --path . --audio-driver Dummy res://tests/headless_test.tscn
```

Both run the same suite: voxels, meshing, mining, connectivity, the debris cap, upgrades, save round-trip, deposit, pad bindings (including the `project.godot` map), the goal, and HUD scale at 1280×720, 1280×800, and 1920×1080.

Screenshots:

```bash
xvfb-run -a godot --path . --audio-driver Dummy --rendering-driver opengl3 \
  --resolution 1280x720 res://tests/shots.tscn -- --phase=fp --out=/tmp/shots
```

`--phase` is `title`, `fp`, `mine`, `fracture`, `pack`, `upgrades`, `deposit`, `asteroid2`, or `perf`.

## Export

Official 4.7.2 .NET templates belong in the Godot export-templates folder. Then:

```bash
godot --headless --path . --export-release "Windows Desktop" exports/windows/VoxelMining.exe
godot --headless --path . --export-release "Linux" exports/linux/VoxelMining.x86_64
```

`exports/` is gitignored.
