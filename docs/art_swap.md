# v9 art swap (DRAFT, art thread)

The game wears the low-poly proxy models in place of the greybox. **Visuals and placement only:** every collider, hitbox,
timing and number is unchanged, and combat owns which clip plays when.

## Fetch the art (not in git)

The proxy `.glb` files are binaries, so they are not committed. Unpack them before you run the game:

```
tools/fetch_proxy_art.sh                                   # from project files art/models/ (default)
tools/fetch_proxy_art.sh <folder>                          # any folder with cast/ weapons/ foes/ keepers/ bosses/ wildlife/ pieces/ anim/
tools/fetch_proxy_art.sh ramiris_proxy_models_v6_DRAFT.zip # the zip from the Drive art folder
godot --headless --path . --import
```

The script fills `res://art/proxy/`, which is gitignored. It also refreshes combat's ten clip models in `res://art/anim/`
(Git LFS) with the clips re-timed to `anim_timing_corrections_v1.md`.

Without `art/proxy/`, the game stays greybox. You can also force greybox with `-- --greybox` or `REMIRIS_GREYBOX=1`.

## Where the models hook in

All code is in `scripts/Remiris/Art/`:

| File | Does |
|---|---|
| `ProxyArt.cs` | Tables (cast, foes, bosses, labyrinth kits, weapon files), the on/off switch, runtime toon materials, and `HookAnim` (calls combat's `CombatAnim.Hook(body, look)`) |
| `ProxyRig.cs` | Cast model over a `HumanRig`: follows the rig's joints, gives `GameGrip` sockets for the game's weapons, and gives way while a combat clip plays |
| `ProxyFoe.cs` | Foe and boss bodies (Keepers, Cassius, Wade); the greybox stops rendering, and tells, cones, chains, wards and statuses stay |
| `ProxyLevel.cs` | Labyrinth kit pieces tiled over block-out walls and floors (boxes keep their collision), and the Citadel castle |

Every model sits under its actor as a child named **`Look`**.

The one-line hooks are in:
- `PlayerController` (player and weapon grips)
- `EquipmentVisuals` (weapon proxy)
- `Companion` (`Who`, SpawnBeside)
- `CampaignYard` (Holm)
- `EnemyAI.Spawn`
- `BossRunner.Attach`
- `Blockout.Build`
- `FestivalCourse.BuildCitadel`
- `RegionKit` (citadel_spine)

## Before and after shots

```
xvfb-run -a godot --path . --rendering-driver opengl3 res://tests/screenshots.tscn -- --art-swap --art-label=after
xvfb-run -a godot --path . --rendering-driver opengl3 res://tests/screenshots.tscn -- --art-swap --art-label=before --greybox
```

The shots go to `user://art_swap/`. They cover Holm's yard, Pyre, Hoarfrost and the Cinder Warden fight.
