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
| `ProxyCity.cs` | Lucendra's houses by district material, town houses and roofs, raider camp stockades, tents and crystal crates, fountains, canal banks and bridges, and the sandbox fences |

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

## Character bodies (Oriid, 12/03)

The player, the companions and Holm keep the game's own HumanRig bodies, because Oriid preferred them to the proxy cast
meshes. Weapons, foes, Keepers and level pieces still swap. Use `-- --proxy-cast` to put the proxy cast bodies back for a
comparison.

## Rig clips: left and right hand, smoother movement

`data/anim/rig_clips.json` holds 55 clips, played by `scripts/Remiris/Characters/HumanRigClips.cs`. The source is the
vault's `Claude/art/tools/anim/rig_clips.py`.

- `HR_R_*` and `HR_L_*` are for a weapon in the right or left hand. They cover every string step, the Tight grip light
  and heavy, block, parry, the power press, the stance and the shuffle.
- `HR_loco_*` are the movement clips: idle, walk, run, sprint, back, strafe and turn.
- Combat clips use phase units: 0-1 is the windup, 1-2 the active window and 2-3 the recovery.
- To check the poses, render sheets with `res://tests/screenshots.tscn -- --rig-sheets`.

## More shots

- Lucendra and the open world: `-- --art-city`.
- The scripted showcase, recorded with Godot's movie writer: `--write-movie <file>.avi --fixed-fps 30 ... -- --showcase`,
  and `-- --showcase-elements` for the grass fire and the freezing pond.

## Foe looks (Oriid's notes, 12/03-04)

- `ProxyArt.FoeLook(defId, tag)` picks a foe's body and clip family (`EN_<family>_*`). Beasts all fight as the `beast` EnemyDef. The tribe comes from the spawn tag (`eco:beast_hollowhorn|stiltwing|rimeback|brinejaw`), and an untagged beast defaults to the Hollowhorn.
- The Hulk comes in three variants, by what its left hand holds: `thrall_hulk` (empty), `thrall_hulk_claw` and `thrall_hulk_shield`. The last two are picked by EnemyDef id once combat adds those ids. Until then, a `thrall_hulk` tagged `claw` or `shield` picks them.
- `data/anim/clips.json` gains the clip families `hulk_claw`, `hulk_shield` and `beast_*`, with the same timings as their kin (beast windup hit 0.45 s, perilous 0.90 s).
- `tools/fetch_proxy_art.sh` now copies `beast_*_anims.glb` too.
- `-- --foe-lineup` writes `user://art_swap/foe_lineup_1.png` (the Cult line) and `foe_lineup_2.png` (the Beast tribes).
