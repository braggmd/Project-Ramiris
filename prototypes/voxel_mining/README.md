# Voxel mining prototype

A self-contained Godot **4.7.2 .NET** first-person asteroid miner, in the spirit of a small "No Asteroids" greybox. It is not part of the Remiris game. Open **this folder** as its own project. The parent Remiris project ignores it (`.gdignore`).

Voxel grids are the source of truth. Each 16³ chunk has its own greedy mesh and concave collision. When a dig cuts an island off the core, that island becomes a `RigidBody3D` with its own mesh and box collision. Live debris is capped; tiny chips are collected instead of simulated, and a sleeping piece can be salvaged later.

## Run

Godot 4.7.2 with the .NET / Mono build:

```bash
cd prototypes/voxel_mining
godot --path .
```

## Controls

- WASD move. Mouse looks. Esc releases the cursor. Click to capture it again.
- Space jumps. Hold Space in the air to jet. The bar at the lower right is fuel. Gravity pulls toward the asteroid.
- Hold the left mouse button to mine the highlighted voxel. Rock and copper work from the start. Iron, gold, and crystal need a higher hardness tier.
- Tab opens the pack. The pack has a capacity. A full pack leaves the voxel in the world.
- F opens upgrades anywhere. E opens the same menu when you are next to the gold buoy. Keys 1–4 buy speed, range, hardness, and pack size.
- F5 saves the pack, the tool, and which asteroid voxels are gone. F9 loads that file. Debris that was already in the air is not put back; the hole it left is.

The right stick looks, the left stick moves, and the bottom face button jumps, if a pad is connected. That path is not verified on hardware.

## Tests

```bash
cd prototypes/voxel_mining
dotnet run --project tools/TestCli/VoxelMining.Tests.csproj -c Release
godot --headless --path . --audio-driver Dummy res://tests/headless_test.tscn
```

The Godot runner writes `tests/last_results.txt`. Both runners execute the same C# suite: voxel set/get, greedy faces, mining into the pack, connectivity splits, the debris cap, upgrade purchases, and save round-trip.

Screenshots (needs a display; software GL is fine):

```bash
xvfb-run -a godot --path . --audio-driver Dummy --rendering-driver opengl3 \
  --resolution 1280x720 res://tests/shots.tscn -- --phase=m1 --out=/tmp/shots
```

`--phase` is `m1` (first person, then a dug hole), `m2` (a cap broken off), `m3` (pack), or `m4` (upgrades).

## Layout

- `src/Core` has no Godot types: grids, mesher, mining rules, connectivity, shop, save text.
- `src/Game` is the player, the chunked asteroid, debris bodies, and the HUD.
- `scenes/main.tscn` is the boot scene. The world is built in code from there.
