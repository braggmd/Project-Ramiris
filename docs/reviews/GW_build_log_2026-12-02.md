# GW build log, 2026-12-02

Branch: `cursor/v9-slice-1-review-75d1` (the review branch, continued). Base of the review: `5f421cb`. Nothing was pushed to `claude/*`, `main`, PR #10, or PR #12.

## Step 1. SL-6 hand-merge of patches 0024 and 0025

DONE. Commit `9c32a61`.

`0024` applied with `git apply` except `BlockoutScene.cs`, which was merged by hand: two shadow cascades on the world sun, the draw-call census, and the batched-box keys on the perf dictionary. `0025` then applied except the same file. The hand edit adds `SliceSpawn["festival"] = "shelter_cots"` and the named-spawn teleport after the level start.

Fresh `dotnet build --nologo -v q`: succeeded, 5 pre-existing warnings, 0 errors.
Fresh `bash scripts/dev/test.sh --tag levels`: `pass=34 fail=0` in 7 seconds, exit 0. Includes `levels (Rabbit Folk valley)` and `levels (Festival in the slice run)`.

Oriid can see, once a level is launched with `--level=festival` or `--level=rabbit_valley`: the Festival course has the three origin starts and the Lockdown gate hand-off, and the valley has the Warrenkin gate, Nim's run, and the outer runs. The campaign still starts on talk cards. That is SL-1.

## Step 7. SL-4 slice check, then CR-3

SL-4 DONE. At the end of a quest run the game prints:

```
[slice] reached=yes forced=1
[slice] q_lab_pyre: labyrinth.pyre.echo
```

That line showed up in `bash scripts/dev/test.sh --tag campaign` (`pass=23 fail=0`, exit 0). The one forced step is the Pyre Echo flag on a headless skip, and the line names the quest. There is no `scene.pro_*` and no `course.fest.*` in the list. `dotnet build`: succeeded, 5 warnings, 0 errors.

CR-3 SKIPPED. `ThrallKind.Basic` is the def id `thrall`, a Thrall of the Unknown (`EnemyAI.cs:176-179`). Beast Tribes are a different canon entry (`data/lore/glossary.json:461-464`). `Morale.cs` was not changed.

## Step 8. SL-5 screenshots

PARTIAL. One headless frame of the slice opening was captured: the player is in the origin room, the objective reads "Get to the Festival before the horn.", and the help panel is up. A full picture per walkthrough step was not taken. The shot tool can render one moment at a time, and grey-box work still waits on Oriid's go. No new code.

## Step 6. SL-3 route switch for gating and wards (OPTION)

DONE, and flagged. A route file may set `"gating"` and `"wards"`. Absent means off. `data/tests/routes/slice_v1.json` sets both true, so the slice Oriid launches still seals powers until a labyrinth is cleared and still puts wards on the Keeper. A chapter run with no route file keeps today's behaviour: gating on, and wards follow `WardsInCampaign` (still true). The queue's C1 asked for both defaults off even on a chapter run. That was not shipped, because it would turn the Keeper ward off for the Act tests and for any chapter start. The switch is in place for routes. It is OPTION until Duke logs Oriid's words.

Fresh `bash scripts/dev/test.sh --tag campaign`: `pass=23 fail=0`, exit 0.
`dotnet build`: succeeded, 5 warnings, 0 errors.

## Step 5. SL-2 Pyre Echo follow

DONE. `pyre_r6` echo has `"follow": true`. The walker holds at the end of the path until the player is within `Constants.EchoFollowMeters` (4, PROTOTYPE). Then it fades and sets `labyrinth.pyre.echo`. On start it plays the existing `lab_pyre_echo` line, or `lab_pyre_echo_burned` when `pyre_store_burned` is set, and `Dialogue.Ended` fires. A headless skip still forces the flag and lists it. A person standing in the room is not force-closed while that is the only open check.

Fresh `bash scripts/dev/test.sh --tag levels`: `pass=36 fail=0`, exit 0.
Fresh `bash scripts/dev/test.sh --tag campaign`: `pass=22 fail=0`, exit 0.
`dotnet build`: succeeded, 5 warnings, 0 errors.

Oriid can see: in room six the pale figure waits at the bridge until you walk up to him, then fades. The plaque condition is the same flag.

## Step 4. SL-1 Festival course in the quest run

DONE. A slice route opens the Festival course at the origin's start mark. Course talks play as scenes. When the course ends, the player is placed at `shelter_cots`. `--quest-skip-to` past the prologue does not leave a Festival level up, and the player reaches the Pyre entry. A skip steps the course beat by beat so a headless run can finish it. Use is not held, so the spare is not taken.

Fresh `dotnet build --nologo -v q`: succeeded, 5 warnings, 0 errors.
Fresh `bash scripts/dev/test.sh --tag campaign`: `pass=22 fail=0`, exit 0, 10 seconds.

Oriid can see, with `godot --path . -- --chapter=1.1 --quest-campaign`: the run starts on the Festival course at the family flat (or the origin already stored), and a skip or a finished course lands in the shelter. The talk cards for the prologue are replaced while the course is up. Act 1 rooms and the Pyre labyrinth still follow.

## Step 3. DD-1 room return point

DONE. `Blockout.Track` calls `SetReturnPoint` with the room entry when the room changes (`Blockout.cs`, the room-change branch). Pits still use `Blockout.Respawn`. Campaign fights still use `RespawnAt` at the fight start.

Fresh `dotnet build --nologo -v q`: succeeded, 5 warnings, 0 errors.
Fresh `bash scripts/dev/test.sh --tag levels`: `pass=35 fail=0`, exit 0, 7 seconds. The new check is "a death in pyre_r2 through pyre_r6 lands within 2 m of that room's entry".

Oriid can see: die in a Pyre room that is not the Keeper fight and wake at that room's door. The Keeper fight still restarts the fight.

## Step 2. CR-1 stamina gate

DONE earlier on this same branch, commit `1ea51a4`. Sprint, dodge, and swings do not spend or refuse. The stamina bar stays hidden. Heat, sludge, carry weight, and Long Breath still use the pool.

Fresh suite that covers it: `bash scripts/dev/test.sh` after that commit, `pass=917 fail=0`, exit 0, 5 warnings, 0 errors. Not rebuilt in this step because the files did not change again.

## Later steps on this branch

Fresh full `bash scripts/dev/test.sh` after the code commits, before this log note: `pass=929 fail=0`, exit 0. `dotnet build`: succeeded, 5 warnings, 0 errors. The 7 error lines in the log are the existing "no meta key kind" messages, not failed checks.

### CI regress

DONE `158243b`. The regress stage no longer launches Godot. `tools/ci.sh --only regress` prints `regress skipped (--vN waits on the title screen; the harness takes --v55-only, --v57-only, --v6-only or --tag)` and exits 0. Build in that run: ok, 10 warning lines.

### gen_project.py

DONE `dc52d7e`. The script exits 1 and does not write `project.godot`.

### Cassius kills the guards

DONE `cda2d7b`. Cassius swings at the three King's Guards. The kill caption is `CASSIUS THORNE - Archon.` Wade's caption string is unchanged and still shows at the start of his duel. Wade does not swing at the guards.

### Vitals and the boss bar

DONE `46a93a2`. `HideVitals` hides Health, Ramiris, Magazine, Overload, Embodied, Body temp, and the red boss bar. The quest route turns it on. The objective line and the prompt stay. `55f791c` also frees a leftover Festival or labyrinth when the campaign closes, and turns the help panel back on. That was leaking into later checks.

### Pyre power card

DONE `d3a1e51`. The card keeps its text and shows `textures/v61/wheel/hud_item_icon_pyre_futhark_128.png`. The path is the one constant `Campaign.PyreCardIcon`.

### Festival awnings

DONE `e027d2a`. The claim is true. `FestivalTuning.Shopfronts` lists seven shops (`FestivalTuning.cs:110-113`). `FestivalDressing.Build` paints one tilted board on each (`FestivalDressing.cs:51-53`), and the seven colours were `#7A2E2A`, `#2E4A6A`, `#5A6A2E`, `#7A5A2A`, `#4A2E5A`, `#2E5A52`, `#6A3A2A` (`FestivalDressing.cs:42`). Those are the cloth-like awnings. `ClothAwnings` is false, so every board is the frontage wood tone `#4A4038`. Set that one flag true to bring the colours back. OPTION. `test.sh --tag levels`: the new check passed inside `pass=37 fail=0`.

### Room return includes pyre_r1

DONE `8ac4982`. The death check now covers `pyre_r1` through `pyre_r6`.

### Parry prompt

DONE `a8dcd56`. With `HideVitals` on and the player in combat, the prompt is still `Parry (tap) / Block (hold)`. `test.sh --tag hud`: that check passed (`pass=28 fail=0`). The hud-only process then aborted on shutdown with leaked style boxes. The full suite, which includes the same check, exited 0.

### Test kit on the slice route

No change. The slice route does not call `StashAdultGear` or `StashActIItems`. Those two methods are called only from `PrologueDirector.Start` (`PrologueDirector.cs:359-360`). `Campaign.Begin` stops a Festival run that is already going (`Campaign.cs:58-59`) and does not start one. `QuestRun` calls `QuestCampaign.Start`, which is the quest loader, not the Festival stash.

### Citadel stair

The fight and the corpse-blade pickup are gone (`3a3c31d`). The beat is the cutscene cue `cs_p_citadel_stair` (`FestivalCourse.cs:429` and `:591`). The stair itself is still walkable: six collision steps (`FestivalCourse.cs:428`). Walking onto the beat starts the cutscene. It is not a cutscene-only stair.

### Frames

DONE `4f690c2`, rendered with xvfb, OpenGL, and `res://tests/screenshots.tscn -- --slice-review`. Files in `docs/reviews/shots/`: `festival-flat.png`, `festival-street.png`, `festival-stair.png`, `pyre-entry.png`, `pyre-echo-r6.png`, `hud-vitals-hidden.png`, `pyre-power-card.png`. The Echo figure is in room six and the talk line is on screen. The power card shows the orange Kenaz. The HUD frame has the objective line and no vitals stack. Grey boxes and the child-mode line are still in the Festival frames.

### Not started

CR-3 stays skipped. `FirePairCombo` stays an unused OPTION, no edit. Glyph v2 was not swapped. DD-2, DD-3, and Mountains Call were not started. DD-2 and MC-5 are separate later jobs, not one shared counter.

## Round 2

### Citadel stair collision

DONE. `WalkableCitadelStair` defaults to false. The six collision steps are not built. The beat at the foot still raises `cs_p_citadel_stair`, and the run still finishes at the Lockdown gate. Set the flag true to bring the steps back. `bash scripts/dev/test.sh --tag levels`: `pass=38 fail=0`, exit 0. Build: 5 warnings, 0 errors.

### Frames

Replaced `docs/reviews/shots/festival-stair.png`. It is the cutscene `cs_p_citadel_stair`, first shot, line "A Pack Hunter comes over the rail." There is no stair mesh in that frame: the collision steps are gone. md5 `cb017db443e7aa8868621144db90b585`.

Added `docs/reviews/shots/festival-shop-boards.png`, the Weapon Shop frontage. The board is the same dark wood tone as the wall (`#4A4038`), not a coloured cloth. The seven boards stand around the plaza ring, so one frame shows one shop. md5 `cc2c08065b6b19c1a45d7cc94f4d4ec4`. Rendered with xvfb and OpenGL.

### Night on the Festival course

Verified first. `LightSystem.Build` sets night ambient only when the plaza root already has a node named `WorldEnvironment` (`LightSystem.cs:33-40`). That call is `PrologueDirectorV56.BuildWorldV56` (`PrologueDirectorV56.cs:82`). `FestivalCourse` does not call it. The quest-run course had no environment, so the backdrop stayed Godot's clear colour.

The course now builds its own night: sky `#141C33` / `#3A4A66` / `#2A2A30` / `#17171C`, ambient `#2E4468` at 0.8, moon `#9BB4D0` at 0.35 with shadows, fog `#1C2A40` at 0.004, Filmic, glow off. Energies and the lamp range go through `LiveTuning.Get`. The numbers are `// PROTOTYPE` `[GUESS]` on `FestivalTuningLevels`, except the plaza values already in the repo. Street lamps are `#FFB866` at energy 2 and range 9 m, with a `#F1D0A0` emissive head. Pyre rooms use `#FFB070` at 1.3, slate walls `#4A4E63`, and iron doors `#3A3C46` with a `#FF7A2E` mouth and `#E0442A` rim. Cold rooms stay `#BFD8FF`. Brightness was left at the default (`GameOptions.Brightness` 0.5, factor 1).

Shop signs default to brass `#A89060`. `GoldShopSigns` brings `#E8C98A` back.

`bash scripts/dev/test.sh --tag levels`: `pass=39 fail=0`.

### Stair beat text and the gate

The beat text now says the climb is a cutscene, with no fight and no pickup. The foot trigger stays at (225, -75) radius 4. With the steps off, a flat approach runs to the gate and the height check accepts street level, so a walker is not stuck on the stair top. The headless skip still teleports to the gate point.

### Shadow Needle

A quest run takes the Shadow Needle out of the bag and puts it back when the campaign closes. It is the dev test kit, not a story seed. `bash scripts/dev/test.sh --tag campaign`: `pass=27 fail=0`.

### Parry in room 3

The prompt shows in `pyre_r3` while `HideVitals` is on. Included in the levels run above.

### Child line, room caption, Echo light

The child-mode sentence posts once. Room-name captions such as "The Sealed Store" show only with `--level-labels`. The Echo carries a cool `#C5D8FF` light. The pale box beside it is `r6_store` (`fuel_store_sealed`), the sealed-store stand-in, not a door.

### Re-shot frames

Headless xvfb, OpenGL, same shot script. md5:

- `festival-stair.png` `75e4161b5ffbad66642635e83effe318` — the cutscene, night sky, figures readable. No stair mesh.
- `festival-street.png` `54957ebf3d9aa7a369ff4705ac3b5ac7` — night sky, lit street, lamp globes visible.
- `festival-shop-boards.png` `34d113bbd34fa774232ff09291c2e6eb` — night backdrop. The facade and the board read near-black, so the wood tone is not obvious. The sign is brass, not gold.
- `festival-flat.png` `f55511f779e1b6b3eb5102fc7fa25694` — the interior reads. The child line is on this first frame only.
- `pyre-entry.png` `49ad9bf133700628811b36d477648b28` — warm door glow, player readable.
- `pyre-echo-r6.png` `569479bafc6bb3e4c1b8532e41a6391d` — the room is dark and the Echo figure does not read. A blue box in the distance is the sealed-store stand-in.
- `hud-vitals-hidden.png` `f309fd0727190e6dfe9a50995306d4c2`
- `pyre-power-card.png` `abb55912ec685467ac28cf259e420c70`

### Framer's lit re-shoot

`9c74b30` silhouettes every stand-in in `cs_p_citadel_stair` (no eyes, no navy shirt) and hides the player figure for that shot. `176f990` makes the Echo an unshaded pale blue with a `#BFD8FF` light. `5347446` keeps the procedural sky, takes fog off it, swaps the lamp globe for a 0.30 x 0.45 m lantern, paints the street `#6A5847`, and makes a Pyre door dark iron with a small mouth. `c2f7af4` lights the shop front, amber windows, brass letters.

Sign text colour is `FestivalDressing.Sign` (`FestivalDressing.cs:35`): `Label3D.Modulate` is `SignBrass` `#967848` unless `GoldShopSigns` (default false) selects `SignGold` `#E8C98A`. Outline is `SignEdge` `#5A4528` on the same line. The board is the box at `FestivalDressing.cs:63`, `#2A2018`.

The pale slab in the Echo room is `r6_store`, kind `fuel_store_sealed` (`data/levels/pyre_blockout.json:808-819`). `Blockout.MakeObjects` draws that kind with `_prop` (`Blockout.cs:525-526`). `_prop` is the wall colour lightened (`Blockout.cs:119`). It is the sealed-store stand-in, not the oven door. The oven door is `r1_gate` (`door_entry`). The dark square in the entry frame is the lamp-gated exit, iron `#3A3C46` with a `#FF7A2E` mouth and `#E0442A` rim.

The child sentence is posted once (`PlayerController.SetChildMode`). The toast lasts a few seconds, so the shot script ages it out after `festival-flat`. Later frames do not show it.

Rendered pixels (filmic, so they are not the material hex): street sky `#212F4A` at the top of the frame to `#2A3B56` lower; lamp head `#EACEA4`; warm paving about `#875C3E`; a hard shadow `#3F303C`. Shop window `#EFBB5D`, board `#2E2118`, letters about `#B7975A`. Echo body `#C9DFF9`.

Skipped: banners, cloth, runes, blade signs, ruts, puddles. Brass light-lines on the paving were not added.

### Round 2 checks at 36788c7

`dotnet build` at `36788c7`: exit 0, 0 errors, 5 warnings. They are the existing ones: `StoryJournal.Owner`, `DawnSides.Lit`, `SliceKit.Ready`, `ThrumKit.Rotation`, and the unused local `L` in `CoreLoopTestLevels7.cs`.

`bash scripts/dev/test.sh` at the same tip: exit 0, pass=933 fail=0, 204 s. `error_lines=7` are six `meta` key `kind` misses and one `P10JoltBody3D` leak at shutdown. The text rename did not add a failure.

`tools/ci.sh --full` at `36788c7`, exit 0. Log `/tmp/remiris-ci/20261203-042657`.

- build: ok (10 warning lines)
- data: ok, 29 cutscene files, 0 story overrides
- core: ok, pass=933 fail=0 error_lines=7
- access: ok
- routes: ok. `main/family/brin=ok saiya/family/brin=chain watch/family/brin=ok parting/family/brin=ok redemption/family/brin=chain evil/family/brin=chain damnation/family/brin=chain unmaking/family/brin=ok final_king/family/brin=ok slice_v1/family/brin=ok slice_v1/orphan/brin=ok slice_v1/escaped/brin=ok slice_v1/family/pell=ok slice_v1/family/rook=ok slice_v1/family/tovik=ok`
- regress: skipped. `--vN` waits on the title screen (`158243b`). The harness takes `--v55-only`, `--v57-only`, `--v6-only`, or `--tag`.
- bench also ran because a display was set: ok, and the draw-call budget was broken on 4 paths. The stage still recorded ok. That budget line is older than this round.

### What is in every frame

The orange `LOG` is `SessionLog.ShowBadge` (`scripts/Remiris/Debug/SessionLog.cs:342`). It builds a `CanvasLayer` named `SessionLogBadge` at layer 120 (`:355`) and a `Label` whose text is `"LOG"` (`:358`), top right (`:362-366`), colour `(1, 0.69, 0.19)` (`:368`). It is the on-screen mark that the JSONL playtest log is open (`SessionLog` header, `:13-16`). `ShowBadge(true)` runs only from `SetEnabled` when logging turns on (`:83`). With no saved F3 flag, a debug build logs and a release build stays quiet (`SavedOrDebugDefault`, `:383-386`). The screenshot and test launches are debug builds, so the badge is on. It is not a gameplay HUD.

The white mark at the hip is the equipped magazine crystal, not the weapon and not a HUD icon. `EquipmentVisuals` (`scripts/Remiris/Player/EquipmentVisuals.cs:11-13`) puts the equipped magazine crystal in a holster on the left hip. The holster node sits at local `(-0.47, 0.86, -0.05)` (`:51-52`). The crystal mesh is created white (`:54`) and then tinted to the magazine polarity (`:80-86`). The default loadout equips `CrystalKinetic` (`InventoryComponent.LoadDefault`, `scripts/Remiris/Inventory/InventoryComponent.cs:361`), and a crystal's slot is the magazine (`:107-110`). Kinetic's primary colour is `#EAF4FF` (`PolarityVisuals.cs:24`), frosty white, with emission (`EquipmentVisuals.cs:86`). The weapon is a separate mesh on `WeaponPivot`, the Street Cleaver in the left hand (`InventoryComponent.cs:360`). Pouches on the belt are a different row: the comment says the right hip (`EquipmentVisuals.cs:152`), and the three default echo vials use `(0.75, 0.85, 0.9)` (`:154-157`), not the kinetic white.

### Round 3

Data wording is `22b5343`. Hesper's two lines now use "It's". Marra Dunne's husband in `sq_fish_order.json` is Piers; `rf_earn` and `rf_home_lapsed` still say Tobin Havel. The Linesman line is "He did too." Corvin Dask is two sentences across the same two nodes. Saiya says "Dawn Light and Volt"; the rest of that line stayed. Wade's caption is still `PrologueDirector.cs:186`: `WADE MERRICK - Polemarch. He leads the Cult's forces.` It was not edited.

LB-1 was not coded. `{fine}`, `{bounty}`, and `{debt}` sit in the `lb_*` barks, and `{echo}` is `ng_wake.json:16`. `Dialogue.Session` fills tokens from a dictionary (`Dialogue.cs:151`). `Campaign.Converse` passes only `speaker` and `household` (`Campaign.cs:1075`). No C# file names an `lb_*` id, so nothing plays those barks yet. Numbers do exist (`LawDriver.FinesOwed`, `LawDriver.Bounty` in `law.bounty`, `Property.Debt` per house and place), but there is no single syndicate debt and no string in state for `{echo}`. Choosing the fine, the unit word, which debt, and what the moon line says is new design.

`--validate-data` before the commit: exit 0, 29 cutscene files, 0 story overrides. At `22b5343`: `bash scripts/dev/test.sh` exit 0, pass=933 fail=0, 197 s. `dotnet build` exit 0, 0 errors, 5 warnings (the same five). `tools/ci.sh --full` exit 0, log `/tmp/remiris-ci/20261203-044801`: build ok (10 warning lines), data ok, core ok pass=933 fail=0 error_lines=7, access ok, routes ok (same matrix as round 2, including the chain rows), regress skipped (`158243b`), bench ok with the draw-call budget broken on 4 paths.

The guards check at `CoreLoopTestV54.cs:315` is `cassiusStruck && !wadeStruck`. Line 310 is the cult-leader hook, not a Wade strike. `cs_p_cascade.json` is not passed to `Cutscene.Play` by the course; `PlayStage("cascade")` (`FestivalStages.cs:330`) plays the in-code shots. The slice speech is dialogue `pro_speech` (`Campaign.cs:372` into `Scene` at `:1115`). The JSON cutscene `festival_speech` is `PrologueDirectorV56.PlaySpeech` (`:316`).

### Round 3 addendum

`0a0b0bc` puts `CutsceneLock` on the pad `blocked` flag (`PlayerController.cs:717`). D-pad up cannot start a bandage while that lock is set, and it still starts one when the lock is clear. `Act5Kits.TalkCard` does not set `CutsceneLock`; that file was not edited. Wade's caption at `PrologueDirector.cs:186` was not edited.

`3d03fad` changes the twelve `hm_*` buy options from "gold" to "marks". The numbers stayed. File comments that mention gold were left. `4644ea8` keeps the check as twelve priced options and zero options that say gold. There are 16 `hm_*` files, not six.

At `4644ea8`: `bash scripts/dev/test.sh` exit 0, pass=935 fail=0, 191 s. `dotnet build` exit 0, 0 errors, 5 warnings (the same five). `tools/ci.sh --full` exit 0, log `/tmp/remiris-ci/20261203-051024`: build ok (10 warning lines), data ok (29 cutscenes, 0 overrides), core ok pass=935 fail=0 error_lines=7, access ok, routes ok (same matrix, including the chain rows), regress skipped (`158243b`), bench ok with the draw-call budget broken on 4 paths.

### Round 4

Lighting is `3807042`. Sky energy 0.40 and curve 0.6, both through `LiveTuning`. Lamp heads keep albedo `#D7AE82` and add emission `#F1D0A0` at 1.2. Lamp energy is 1.3. Iron posts are `#3A3E4A`. Ambient energy is 1.0. Brass joints `#967848`, 0.06 m, sit on the east spoke and the plaza. The flat shot waits 210 physics frames before the picture. The oven mouth is 0.7 x 0.9 m, the rim 1.0 x 1.2 m, mouth emission 1.5. Shop windows emit 0.9.

`Act5Kits.TalkCard` was not changed. Setting and clearing `CutsceneLock` needs a stored previous value in `Start` and again when `Show` ends the talk, plus a test. That is more than one line.

Frames are `a5af43d`, only the three: flat `a01a8862d5794e2a1737081cd3a62187`, street `b3369031a6e98a2ac34367f6b84fee85`, entry `a13c10cbbbb52cf2bcf6c728be250953`. The child line is gone from the flat (no white text in the top band). The street sky samples `#080D1F` at the top to `#191D2E` lower, still a narrow dark band. Lamp heads sample `#EACEA4`. The street paving is about `#714F3B` with a brass line visible. The Pyre near walls stay very dark; the mouth samples about `#FA9538` with a `#EA5233` rim. Not called met.

At `3807042`: `bash scripts/dev/test.sh` exit 0, pass=936 fail=0, 194 s. `dotnet build` exit 0, 0 errors, 5 warnings (the same five). `tools/ci.sh --full` exit 0, log `/tmp/remiris-ci/20261203-053106`: build ok (10 warning lines), data ok, core ok pass=936 fail=0 error_lines=7, access ok, routes ok (same matrix, including the chain rows), regress skipped (`158243b`), bench ok with the draw-call budget broken on 4 paths.

### Round 5

Lighting is `f8a3455`. `festival.sky_energy` is 0.52. Lamp energy is 1.1. The festival environment has glow on, intensity 0.4, bloom 0.15. Pyre ambient energy is 1.15 and that room does not take the street glow. Wall materials were not touched. `TalkCard` was not given `CutsceneLock`.

Frames are `361cb52`, only street `def233415376445cac7fe6dd9cbacdc8` and entry `08ce58cfb87fa6010ed475ed3e5ab4f9`. Flat stayed `a01a8862d5794e2a1737081cd3a62187`. The street sky samples about `#10182F` at the top and `#1B273C` lower, still a narrow dark band. Lamp heads sample about `#EBD0A8`. Paving under the lamps is about `#6E4F3D`. The Pyre near walls sample about `#231814` and `#1D110F`. The mouth is still a small orange square down the stair. Not called met.

At `f8a3455`: `bash scripts/dev/test.sh` exit 0, pass=937 fail=0, 186 s. `dotnet build` exit 0, 0 errors, 5 warnings (the same five). `tools/ci.sh --full` exit 0, log `/tmp/remiris-ci/20261203-055409`: build ok (10 warning lines), data ok (29 cutscenes, 0 overrides), core ok pass=937 fail=0 error_lines=7, access ok, routes ok (same matrix, including the chain rows), regress skipped (`158243b`), bench ok with the draw-call budget broken on 4 paths.

### Round 6

Lighting is `99c3d80`. `festival.sky_energy` stays 0.52 and SkyTop stays `#141C33`. `festival.sky_curve` is 0.28. SkyHorizon was set to `#526890`, and a street frame of that hex still read dark at the top (`#0B122A`), so only the horizon hex was heated, to `#7A9CC4`. A `PyreForeFill` omni sits on the camera side of the first room, 1.8 m above the step and 1.25 m behind the child, colour `#FFB070`, energy 0.85, range 8 m. Energy and range go through `LiveTuning` (`pyre.fore_fill_energy`, `pyre.fore_fill_range`). Wall materials were not touched. Wade's caption, `rc_appr_3`, LB-1, and `TalkCard` were not touched.

Frames are `3eef24a`, only street `8aaca26a870b940e5f0ed030240a0705` and entry `54eb7da6d192bf5b54173a13cb7fcc90`. Flat stayed `a01a8862d5794e2a1737081cd3a62187`. The street sky samples about `#0A1427` at the top and `#354C63` to `#4B627F` on the lower band. Lamp heads sample about `#EBCFA6`. The Pyre left foreground wall samples about `#996940`; the right near wall stays about `#1D110F`, under the `#12151C` aim. The mouth still samples `#FA9538`. Not called met.

At `99c3d80`: `bash scripts/dev/test.sh` exit 0, pass=938 fail=0, 186 s. `dotnet build` exit 0, 0 errors, 5 warnings (the same five). `tools/ci.sh --full` exit 0, log `/tmp/remiris-ci/20261203-061944`: build ok (10 warning lines), data ok (29 cutscenes, 0 overrides), core ok pass=938 fail=0 error_lines=7, access ok, routes ok (same matrix, including the chain rows), regress skipped (`158243b`), bench ok with the draw-call budget broken on 4 paths.

### Round 7

#### Batch 1

Code is `fbe200d`. `17b7ea8` only removes the generated `.uid` files that commit picked up. Pushed. `git ls-remote origin cursor/v9-slice-1-review-75d1` is `17b7ea8d1213f013b57b38c7e6f75cddcef479a4`.

`LoadDefault()` equips `weapon_street_cleaver` only. The Kinetic Crystal, echo vials, skewers, and the spare weapons are `LoadDebugKit()`. The debug control is `DebugSettings.DebugKit` (F2 button id `debugkit`). Off by default. `Dbg.Give("default")` calls `LoadDebugKit()`. Festival `Stop` puts back the pack `Start` set aside and does not load the debug kit. A quest run puts back a Shadow Needle only if that run took one out.

Gathering no longer grants an id that is not a live `items.json` row. Undefined ids that stay on the nodes and are not given: herb, root, berry, mushroom, glow_moss, honey, salt, calcified_bone. The `<polarity>_shard_chip` token was already skipped. timber_green, timber_heartwood, ore_iron, ore_scrap, and ore_fine are in `items.json` and still grant.

Feed item grants parked in `parkedItems` (rows kept, marks and virtue still pay): satchel `ring_bread` x1, spare_help `linen_wrap` x1, shrine_water `shrine_water` x1, varn_stamp `ring_bread` x2, pyre_shard `thermal_shard_chip` x1.

The Thrum bowl takes `consumable_echo_vial_harmony`, `consumable_festival_skewers`, `weapon_guard_flechette`, or `weapon_iron_maul`. It does not take the first pack item. The bowl removes the item and stores the id. Nothing in code puts that item back. `item.warren_charter_half_2` is a reward string in `data/levels/draw_blockout.json` and no C# grants it.

68 `items.json` rows that nothing outside `items.json` and `data/text/items.json` names are marked `"parked": true` and are not given: 12 weapons, 33 consumables, 19 materials, 3 tools, 1 trade good. Keys and the field bandage were not parked. Rocks were not touched.

Tests that called `LoadDefault()` for the old kit now call `LoadDebugKit()`: CoreLoopTest.cs, CoreLoopTestCampaign.cs, CoreLoopTestLevels.cs, CoreLoopTestV51.cs, CoreLoopTestV52.cs, CoreLoopTestV54Types.cs, CoreLoopTestV55.cs, CoreLoopTestV57.cs, CoreLoopTestV57b.cs, CoreLoopTestV57c.cs, CoreLoopTestV6.cs, CoreLoopTestV61.cs, CoreLoopTestV62.cs, CoreLoopTestV6210.cs, CoreLoopTestV6b.cs, CoreLoopTestV70.cs, CoreLoopTestV74.cs, CoreLoopTestV75.cs, ScreenshotDirector.cs, ScreenshotDirectorV57.cs, ScreenshotDirectorV6.cs, ScreenshotDirectorV61.cs, ScreenshotDirectorV621.cs.

At `fbe200d`: `bash scripts/dev/test.sh` exit 0, pass=941 fail=0, 186 s. `dotnet build` exit 0, 0 errors, 5 warnings (the same five). `tools/ci.sh --full` exit 0, log `/tmp/remiris-ci/20261203-105940`: build ok (10 warning lines), data ok (29 cutscenes, 0 overrides), core ok pass=941 fail=0 error_lines=7, access ok, routes ok (same matrix, including the chain rows), regress skipped (`158243b`), bench ok with the draw-call budget broken on 4 paths. No budget number was changed. The four records are festival_crowd solo 1955/700, festival_crowd split 2993/1400, city_street solo 1711/600, city_street split 2248/1200.

#### Batch 2

`61151e8`. A talk card stores the player's `CutsceneLock`, sets it, and puts the old value back when the card closes. If the card's UI leaves the tree first, the lock is put back then too. `MenuBlocksDown` includes `CutsceneLock`, so D-pad Down does not chord while a talk holds the player. The heal lock from `0a0b0bc` was not redone. The same commit checks that a Cleaver-only festival stop restores that pack.

#### Batch 3

Not done. Open question: the four over-budget records are the plaza scene, and they are about three times the budget. Before this round, and again after the flagstone shader (which is not on that scene): festival_crowd solo 1955 then 1958 against 700, split 2993 then 2994 against 1400, city_street solo 1711 then 1713 against 600, split 2248 then 2249 against 1200. Yard stays under (228/400 and 447/800). interior, labyrinth_pyre, region, and boss_arena have no scene and are skipped. No budget number was changed. Cutting the plaza under those numbers means merging or removing most of its unique meshes. That is not a small edit.

#### Batch 4

`749206f` adds `--gate-walk`. Frames are `0f4c3e0`, 1280x720, the slice harness, not 4K. `gate-approach.png` `2fc7ab1643406c62d62deabf6afa67e5`, `gate-room.png` `aa9bf87d7cd7ce0d271f3a5f54b3f7b5`, `gate-guard.png` `246c5ffddcbe5b7669bbbf60f01362af`. The room is a grey floor, a dark east wall, two cylinders, and a small brazier. Not called met.

#### Batch 5

`108220d` for the dressing and `PyreRightFill`. Frames in `0f4c3e0`: street `67db341309d1f94ab17bab954a8c45e1`, entry `454317864c485a444c528827ad2689c8`. Flat stayed `a01a8862d5794e2a1737081cd3a62187`. Street stones sample about `#5B4134`, `#6E4E3B`, `#74513B`, and `#8F644E`. The right Pyre slab still samples `#1D110F` from x=860 across, under `#2A1E1A`. The mouth still samples `#FA9538`. The left return is still about `#996940`. The stone pattern is a flat Voronoi on one slab. Not called met. UI type constants were not applied.

The suite that covers batches 2 through 5 is one run, because those edits were in the tree together: `bash scripts/dev/test.sh` exit 0, pass=945 fail=0, 183 s. `dotnet build` exit 0, 0 errors, 5 warnings. `tools/ci.sh --full` exit 0, log `/tmp/remiris-ci/20261203-112441`: build ok (10 warning lines), data ok (29 cutscenes, 0 overrides), core ok pass=945 fail=0 error_lines=7, access ok, routes ok (same matrix, including the chain rows), regress skipped (`158243b`), bench ok, draw-call budget still broken on the same 4 paths.

### Round 8

Wade's caption at `PrologueDirector.cs:186` is still `WADE MERRICK - Polemarch. He leads the Cult's forces.` LB-1 was left as it stands.

#### Batch A

`925b01e`. Twelve live bark lines and four player options were shortened. The optional second lines were left: `pro_bell_alley` node `a_s2` is still "The thing in the alley hasn't noticed you yet." and `pro_spare` node `helped_s2` is still "Then they run, holding one arm. People at the windows saw."

Bark nodes: `pro_ring_stall` bark "Second moon's close. Gran said it listens."; `pro_spare` pinned "Please. I only carried bags. I opened none."; `pro_spare` took "Under the rags, a bread-stamp with a sheaf."; `pro_spare` left "The stall creaks. You look back: it's empty."; `pro_spare` helped "They stare as if nobody ever does this."; `pro_bell_game` ring "Ha! You turned the Guard. Bells turn heads."; `kf_fane_knife` a "A thin knife on the stone, flame-marked."; `pro_bell_alley` a "At the alley's end, a bell like the stall's."; `pro_ring_guard` bark "Off the Dais, small one. The King's tonight."; `pro_lamp_row` a "Keep to the dark side! They see the light!"; `pro_spine_call` a "Up the stair! All who can hear me, climb!"; `pro_cascade` a "The grates! Get the children away!".

Options: `pro_spare` pinned "Lift the stall and help them, in public."; `a1_awaken` where "West. Verdant Crowns, under observatory."; `a1_plaza_word_test` offer_s2 "Curfew bells. Leave it on the step, run."; `a1_job_rook_pay` pay "A kid on the awning. She said nothing."

The floaty post wraps. `RemirisHud` sets the message label to word wrap inside `Constants.PostWrapWidth` (480). `MessageWraps` is the test hook. `BarkCapTests` checks the twelve barks at 45 or under, the four options at 40 or under, and the wrap.

At `925b01e`: `bash scripts/dev/test.sh` exit 0, pass=946 fail=0, 185 s. `dotnet build` exit 0, 0 errors, 5 warnings. `tools/ci.sh --full` exit 0, log `/tmp/remiris-ci/20261203-114435`: build ok (10 warning lines), data ok (29 cutscenes, 0 overrides), core ok pass=946 fail=0 error_lines=7, access ok, routes ok (same matrix, including the chain rows), regress skipped (`158243b`), bench ok, draw-call budget still broken on the same 4 paths.

#### Batch B

`47d4e86`. Eight draft talks, each marked `// [DRAFT - Luna]` and `"draft": true`: `pro_run_crowd`, `pro_run_east`, `pro_lamp_row_lit`, `pro_grab_free`, `pro_spare_wait`, `pro_spare_lift`, `pro_bell_miss`, `pro_lockdown_gate`. The course already raised those ids. `Bark` posts `Who: line` when talks are on, and posts the line alone when Who is Narration. A campaign run sets `PlayTalks` false, so those seven barks stay silent there and the campaign plays a talk only when it is a TalkSpot scene.

`pro_lockdown_gate` is two nodes: Katrina "This child's bleeding. Take them inside. Now!" then Gate Guard "Give 'em here. Easy, easy... Medic! We've got a little one!" with no next. That text matches `beat.prologue_citadel_approach.katrina.to_guard_01` and `guard.line_01` in `data/scenes/prologue_citadel_approach.lines.json`. The scene file `prologue_citadel_approach.json` says it is not a build. `SceneContract.Play` is called from `CoreLoopTestS8.cs` and does not spawn the course. The course card and that sheet do not both play on one course run.

`pro_bell_miss` speaks as "Stall keeper". `bell_keeper` stands at course (6, -13.6). `plaza_bell` is at (12, -12.35). That is inside the 8 m miss radius. The bark posts the file's Who.

The slice run used to finish the moment the child reached the gate, because a missing file called `TalkEnded` immediately. The file exists now, so the run stays open until `TalkEnded("pro_lockdown_gate")`. `CoreLoopTestLevels7` queues the spot, calls `TalkEnded`, and then requires the run to be done. `MissingTalkTests` loads the eight files, posts the seven barks on a free course, checks they stay silent when talks are off, plays the gate card, and puts the player back in adult mode before the power tests.

At `47d4e86`: `bash scripts/dev/test.sh` exit 0, pass=947 fail=0, 183 s. `dotnet build` is the CI build, exit 0, 0 errors, 5 warnings. `tools/ci.sh --full` exit 0, log `/tmp/remiris-ci/20261203-120747`: build ok (10 warning lines), data ok (29 cutscenes, 0 overrides), core ok pass=947 fail=0 error_lines=7, access ok, routes ok (same matrix, including the chain rows), regress skipped (`158243b`), bench ok, draw-call budget still broken on the same 4 paths.

#### Batch C

`ba19a33` appends a second line on ten rows in `data/text/barks.json`: triggers `weapon_drawn`, `fight`, `fire_spreading`; archetypes `house_servant`; weather `storm`, `fog`, `snow`, `heat`; cityMoments `lamp_lighting`, `lamp_snuff`. The first line of each row stays. No C# file reads `data/text/barks.json`. Crowd alarm reads `data/world` crowd.json. The new lines have no in-game reader yet.

At `ba19a33`: `tools/ci.sh --full` exit 0, log `/tmp/remiris-ci/20261203-122009`: build ok (10 warning lines), data ok (29 cutscenes, 0 overrides), core ok pass=947 fail=0 error_lines=7, access ok, routes ok (same matrix, including the chain rows), regress skipped (`158243b`), bench ok, draw-call budget still broken on the same 4 paths. The suite count is the same 947 because this batch adds no check.

#### Batch D

`ng_wake` node `echo` (`data/dialogue/ng_wake.json:16`) is "Overhead, the second moon. {echo}". `Dialogue.Session.Fill` (`Dialogue.cs:151`) replaces only keys in the session dictionary. `Campaign.Converse` (`Campaign.cs:1076`) passes `speaker` and `household`. `QuestCampaign.PlayTalk` builds a session with no vars. Nothing supplies `echo`, so the token stays as the characters `{echo}`. `FiveSides.Fill` replaces an unknown `{word}` with "it" for personal-step text, and it does not run on this file. No C# names `ng_wake`. Open question for Oriid and Luna: what the second moon should be called in that line. No string was invented. LB-1 was left alone.
