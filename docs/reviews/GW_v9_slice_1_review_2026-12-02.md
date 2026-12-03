# GW review: v9 slice 1

Branch: `cursor/v9-slice-1-review-75d1`
Base: `5f421cb6c5815cfff4135a4c5993e8d35834e6aa` (`claude/v9-slice-1`)
Code tip before this file: `1ea51a4` (the tip SHA after this file is committed is the one reported with the push)

Read-only for this pass: `data/dialogue`, `data/quests`, `data/cutscenes`, `data/text`, `data/bosses`, `data/story`, `data/world`, `patches/waiting/`, `docs/SLICE.md`, `docs/dev`, `docs/playtest`. No gameplay numbers, names, lore, or canon strings were edited. The prologue caption patch below is proposed only and is not applied.

## Build, test, and CI

Toolchain used: .NET SDK 8.0.428 and Godot 4.7.2.stable.mono (`ed1daf0bf`), installed with `bash scripts/dev/setup.sh` because neither `dotnet` nor `godot` was on the image. `scripts/dev/env.sh` puts them on `PATH`.

### `dotnet build` (fresh, before the ticket commits, tree at the version-pin commit)

```
dotnet build --nologo
Build succeeded.
5 Warning(s)
0 Error(s)
Time Elapsed 00:00:05.58
```

Warnings, all pre-existing: `ThrumKit.Rotation` hides `Node3D.Rotation` (`OpenKits.cs:527`), `StoryJournal.Owner` hides `Node.Owner` (`StoryJournal.cs:15`), `DawnSides.Lit` hides `SiteKit.Lit` (`SidesKit.cs:240`), `SliceKit.Ready` hides `Node.Ready` (`SliceKit.cs:73`), unused local `L` (`CoreLoopTestLevels7.cs:243`).

### `scripts/dev/test.sh` (fresh, same tree, before the Q28 / priest / stamina commits)

```
bash scripts/dev/test.sh
elapsed_sec=192 exit=0
CORE LOOP TEST: 916 passed, 0 failed
pass=916 fail=0 error_lines=7
```

The seven `ERROR:` lines did not fail a check:

- Six are `GetMeta` missing the key `kind` from `CoreLoopTestLevels7.cs:149` (`p.GetMeta("kind")` on a Festival piece that has no meta). The origin check still passed.
- One at process exit: `2 RID allocations of type 'P10JoltBody3D' were leaked at exit.`

Tagged checks added on this branch, run on the same binary before the later commits: `--tag json` 4/4 new checks pass (suite line `9 passed, 0 failed` because untagged actor/tier/morale checks also run); `--tag stamp` includes `the engine pin is Godot 4.7.2` and passed (`7 passed, 0 failed`).

### `tools/ci.sh --full`

Started against the assembly built at the version-pin commit (before Q28, the priest comment, and the stamina gate). Stages recorded before regression finished:

```
build    ok (10 warning lines)
data     ok: [data] OK: 29 cutscene file(s), 0 story override(s)
core     ok: pass=916 fail=0 error_lines=7
access   ok
routes   ok: [qa] matrix: main/family/brin=ok saiya/family/brin=chain watch/family/brin=ok parting/family/brin=ok redemption/family/brin=chain evil/famil
```

`bench` skips when there is no display (`tools/ci.sh:109-110`). This machine has no display, so bench would record `skipped`.

Regression did not finish. `tools/ci.sh:102` runs `godot --headless --path . --fixed-fps 60 -- --v5` (and the same shape for the other 22 names) with no test scene. The main scene is the title screen. `CoreLoopTest` does not read `--v5`. After several minutes `regress_v5.log` held only the engine banner and zero `[PASS]` lines. Each suite's timeout is 600 seconds, so a full regress is 23 title-screen waits. The run was stopped there so the suite that actually executes checks could run. Build, data, core, access, and routes above are the stages that completed.

## Top 5

1. **Death in a labyrinth room returns to the first spawn, not the room you were in.** Confirmed. See section D. Effort S. Not started (paper only, by request). A player who dies to a room foe in Pyre is sent to the plaza or yard spawn.
2. **The v9 work is still the 19 waiting patches.** Co-op `0001`–`0010` apply in order. Systems `0048`–`0050` apply on `5f421cb`. Levels `0024` and `0025` do not, and they are what would put the Festival course and the Rabbit Folk valley into the slice. Effort L to land, S to hand-merge the two conflicting files. Not started.
3. **Q28 could not complete.** `Quests.cs` asked for 6 priests and only 5 exist under Cassius. Fixed in `5e1c808`. Effort S.
4. **Sprint, dodge, and swings still gated on stamina** after Oriid's 11/30 decision to drop that gate. Fixed in `1ea51a4`. Effort S. Heat, sludge, weight, and Long Breath still use the pool.
5. **`FirePairCombo` has no callers, while `CastMap` is the live dual path.** `PolarityCaster.cs:899` is only defined. `CastMap.cs:6-8` already says the old pair tables are not this map. Tests still read `SyncFor` (`CoreLoopTestV51.cs:137`, `CoreLoopTestV57.cs:251`). Effort M to quarantine the dead fire path without deleting the tables. Not started.

## A. Quick wins done on this branch

| Commit | What |
|---|---|
| `8709562` | Broken labyrinth, route, and items JSON still falls back the same way and now logs why (`GD.PushWarning`). City world data joins `SystemsData.Validate()` without reloading a live city. Tests: tag `json`. |
| `9010ce0` | Engine pin text is Godot 4.7.2 in `tools/ci.sh:8`, `AGENTS.md:1`, the README history headers, and a comment on `project.godot:2`. The editor name stays `v7.4`. Stamp test checks the running engine starts with `4.7.2`. |
| `5e1c808` | Q28 completes at `>= Campaign.PriestCount` (`Quests.cs:63`). Test in `CoreLoopTestM1.cs`: four priests down stays active, five dead completes, five spared completes. |
| `2a14e73` | Removed the unused `"krenn"` hood colour (`Campaign.cs:1516`). Priest comment now says Cassius plus five priests, `PriestCount` is 5 (`Campaign.cs:766`). |
| `1ea51a4` | Sprint (`PlayerController.cs` sprint allow and the old drain), dodge (`PlayerControllerV57.cs` `TryDodge`), and swings (`StanceCombat.cs` `StartSwing`, `MaulHeavyInput`, chord refund) no longer spend or refuse on stamina. No new limit. Pool remains for heat (`BodyTemperature.cs:48`), sludge (`MoonKit.cs:141`), carry-weight regen (`StaminaComponent.cs` `_PhysicsProcess`), and Long Breath (`Upgrades.cs:72`). Stamina bar is hidden (`RemirisHud.cs:356-360`). Tests that expected a drain or a "too tired" refusal were updated. |

`project.godot` `config/name` is still `Remiris Core-Loop Test v7.4` (`project.godot:7` after the new comment; it was line 6 on `5f421cb`). That string is the slice label. Saves and checks use `v7.4` (`CoreLoopTestWs0.cs`). `config/features` stays `"4.7"` because that is Godot's minor feature tag, not the patch. `gen_project.py:46` still writes `v6.2.3` and would overwrite `project.godot`, dropping the Playtest and Systems autoloads (`gen_project.py:51-53` versus `project.godot` autoload). Do not run that generator.

## B. Bigger improvements worth a call

**B1. Land waiting patches in the order in `patches/README.md`.** PROPOSED. Co-op is one stack. Systems `0048` is balance numbers (Moddz). `0049` is a route-bot fix (age stage, level-placed talks) and applied cleanly on `5f421cb`; this branch's QuestCampaign edit means it needs a re-check (it no longer applies with `git apply --check` on this tip). Trade-off: applying `0048` changes boss health and prices. Applying the co-op stack changes the player controller and saves. Worth doing as separate reviewed commits, not one bulk apply.

**B2. Hand-merge levels `0024` then `0025`.** PROPOSED. See section C. This is the Festival join-up (SL-1) and the valley (SL-6). The conflict is small. The campaign half of SL-1 is not in `0025`.

**B3. Room checkpoint on death.** PROPOSED, not done. Section D. Smallest change is `SetReturnPoint` when a block-out room is entered. Oriid's World Frame III item 29 says the checkpoint is immediately before the action.

**B4. Quarantine `FirePairCombo` and the `Combo*` bodies.** OPTION until Moddz says the old pair reactions are retired. Keep `FamilySyncs`, `CrossReactions`, and `SyncFor`: v5/v6 checks assert those names. The header at `PolarityCaster.cs:23-25` still describes `FirePairCombo` as live.

**B5. Split `Campaign.cs` (1758) and `PolarityCaster.cs` (2087).** OPTION. Seams that already exist: `PolarityCasterVolt.cs` (630), `PolarityCasterFocus.cs` (872), `PolarityCasterOwn.cs` (1049), `PowerSync.cs`, `PowerLook.cs`, `PowerFinishers.cs`. Campaign seams: quest run (`QuestRun` around line 200), `RoomsLabyrinth` / `KeeperFight` (from line 790), `Fight` / `Survive` / `Defend` (from line 1057), chapter cards. A split is a review aid. It does not change play. Do it only when a feature is already touching that region.

**B6. Move campaign gating to a route-file switch.** OPTION. Section C, SL-3. Duke's note on CR-2: leave `Labyrinths.Gating = true` at `Campaign.cs:113` and `WardsInCampaign = true` at `Campaign.cs:1004` (was 1005 on `5f421cb`) until tagged words are logged. This review did not change them.

## Risks

| Severity | Where | What |
|---|---|---|
| High | `PlayerController.cs:1234` `Respawn`, `Campaign.cs:97-99` | Death outside `Fight` / `Defend` / `Survive` returns to the first spawn. Section D. |
| High | `patches/waiting/levels/0024`, `0025` | Slice start (Festival course) and the valley are not in the tree, and the patches do not apply. |
| Medium | `Quests.cs:63` on `5f421cb` | Was impossible to finish Q28. Fixed here. |
| Medium | `Campaign.cs:255-266` | Quest run force-completes a stuck quest after three idle frames and records it in `QuestForced`. Useful for the slice, and it can hide a missing scene if nobody reads the list. |
| Medium | `Campaign.cs:838-841` | Keeper load failure returns with no player message. |
| Medium | `Levels/Rebirth.cs:130` | A bad soul-carry file returns null with an empty `catch`. Same shape as the JSON catches that were fixed. Left alone. |
| Low | `Core/GameOptions.cs:211` | Nested empty catch after a display restore already failed. Intentional last resort. |
| Low | `Tuning/Tuning.cs:695` | `TryParseJsonObject` returns false on bad JSON. Callers record `LastPresetError`. Fine. |
| Low | `CoreLoopTestLevels7.cs:149` | `GetMeta("kind")` logs an engine error when a piece has no meta. The check still passes. |
| Low | `gen_project.py:82` | Rewrites all of `project.godot` from an older template. |

CR-2 is recorded, not changed. Gating stays on for a campaign run (`Campaign.cs:113`). Wards stay on (`Campaign.cs:1004`). Both are OPTION until Duke logs Oriid's words.

## C. Feasibility (Moddz SL-6, SL-1, SL-2, SL-3)

Paper only. Nothing in this section was built. Checked on `5f421cb` and again on this tip for the two level patches (those files were not edited here).

### SL-6. Do `0024` and `0025` fail `git apply --check`?

Yes.

```
git apply --check patches/waiting/levels/0024-...patch
error: patch failed: scripts/Remiris/Levels/BlockoutScene.cs:141
error: scripts/Remiris/Levels/BlockoutScene.cs: patch does not apply

git apply --check patches/waiting/levels/0025-...patch
error: patch failed: scripts/Remiris/Levels/BlockoutScene.cs:96
error: scripts/Remiris/Tests/CoreLoopTestLevels7.cs:232
```

`0024` hunk at old line 141 expects the perf dictionary on one line. The tree builds that dictionary across lines starting at `BlockoutScene.cs:143`. The sun-cascade and census hunks are in the same file, so the whole file is rejected. New files in that patch (the valley JSON, `WarrenKit.cs`) are not the problem.

`0025` hunk at old line 96 inserts the named-spawn teleport after `Player.TeleportTo`. Its context expects the `RegionKit` `if` to be the brace block `0024` would have written. The tree still has the one-line `if` at `BlockoutScene.cs:101`. The test hunk at old line 232 expects `await ValleyTests(origin);`, which also arrives with `0024`. The tree has `await WorldTests(origin);` at `CoreLoopTestLevels7.cs:232`.

A hand-merge is reasonable and small. `0024`'s `BlockoutScene` delta is about 14 lines (two-cascade sun, a census, three keys on the perf dictionary). `0025`'s `BlockoutScene` delta is two lines after `TeleportTo`. The test file needs `ValleyTests` from `0024`, then one call to `FestivalStageTests`. Do `0024` first, by hand on `BlockoutScene.cs`, then `0025`. `git apply --3way` cannot finish either: the clone does not have the source blobs.

### SL-1. Does `0025` load the Festival course from the campaign?

The course side is in `0025`. The campaign side is not.

`0025` adds origin starts (`fest_start_family` at about (60.7, 0.1, 10.2), orphan (59.7, 10.9), escaped (58.2, 10.1)), `SliceSpawn["festival"] = "shelter_cots"`, course events, and stage frames for `festival_speech`. It does not edit `Story/Campaign.cs` or `data/tests/routes/slice_v1.json`. `Campaign.QuestRun` still plays prologue steps as talk cards (`Campaign.cs:234` `Scene`). So the "campaign loads `festival` instead of the cards" half is missing. SL-1 steps 1, 4, and 5 are still to write after the patch is merged.

Spare volume X. There is no `SpareVolumeCenter` in this tree or in `0025`. The live spare is `FestivalCourse.BuildSpare`: the frame is `F(120f, -30f)` (`FestivalCourse.cs:407`), and `F` is `(x, y, -z)` (`FestivalCourse.cs:74`), so the frame sits at x=120, z=30. Walking past is `f.X > 128` (`FestivalCourse.cs:560`). `0025` moves that past-line to `f.X > 120` and more than 12 m from `(120, -30)`. The three origin starts in `0025` (x about 58 to 61) are the flat, not the spare. The X in front of the Citadel climb is the spare's x=120 / past-line x=128 on this tree, and x=120 with a 12 m radius if `0025` lands.

### SL-2. Can EchoWalker hold at the bridge until the player is within 4 m?

Yes. The change fits in `EchoWalker.Step` (`EchoWalker.cs:116-124`). Today, once `_walked >= _length` the figure fades for `EchoFadeSeconds` (1.5 s) and `Finish()` sets the first word of `sets` (`EchoWalker.cs:133`). A hold state before that fade, only when a new room bool is true, default false, and true only on `pyre_r6`, leaves every other echo alone. `Level.Player` is already on the walker. 4 m is Moddz's guess, not a tuned number.

A human run already sets `labyrinth.pyre.echo` with the campaign force off. `pyre_r6` is `after: on entry` and `sets: labyrinth.pyre.echo when he fades at the bridge` (`data/levels/pyre_blockout.json` around the r6 echo). `Finish` sets that flag. `CoreLoopTestLevels7.cs:113-115` calls `Begin` and `Step` until `Done` and expects the flag, with no `QuestCheck.Force`. The walker does not wait for the player: entry plus `EchoOnEntryDelay` (1 s, `Blockout.cs:903`), walk at 1.4 m/s, fade, flag. `Campaign.cs:255-257` will also force the flag if the quest check is still open. Turning the force off does not stop the walker from setting it. Nothing subscribes to `Started` or `Ended` (`EchoWalker.cs:28`), so `lab_pyre_echo` is not played by the walker.

### SL-3. Move the gating switch from `Campaign.cs:113` to the route file?

Easy, and it changes who has gating. Today `RunFrom` sets `Labyrinths.Gating = true` for every campaign, then a quest route returns into `QuestRun` (`Campaign.cs:113-118`). The static default is false (`Labyrinths.cs:32`). `Holds` is `!Gating || Cleared` (`Labyrinths.cs:73`). The HUD hides the power row when gating is on and nothing is cleared (`RemirisHud.cs` energy-row check).

`QuestData.Route` (`QuestLog.cs:86-90`) has no gating field. Adding a bool, read next to `ending_act`, and assigning `Labyrinths.Gating` from it only when `QuestRoute` is set, is a small parse plus one assignment. Routes with no key would leave gating false. The chapter campaign (empty `QuestRoute`) has no route file, so it would also stay false unless the line at 113 remains for that path. Sandbox never calls `RunFrom`, so it is already off. Tests that `Begin` a campaign and expect sealed powers would need the switch or an explicit `Gating = true`. CR-2 says leave the current lines until tagged words exist. This review did not move them.

## CR-3. Is `ThrallKind.Basic` a Beast Tribe kind?

No. Change nothing in `Morale.cs`.

`ThrallKind` is `None, Basic, Warden, PackHunter, Hulk` (`EnemyAI.cs:176`). `Basic` is the def id `"thrall"` (`EnemyAI.cs:177-179`). The comment above the enum calls it a Thrall of the Unknown placeholder (`EnemyAI.cs:174`). The README v5.4 section says the Festival enemies are the Thralls of the Unknown, "not Beast Tribes" (`README.md` around the v5.4 header). Glossary canon for Beast Tribes is "Four hostile sub-tribes born of Remiris experiments on cryo-animals" (`data/lore/glossary.json:461-464`). Ecology lists "Beast Tribes and Thralls" as two openings (`data/world/ecology.json:1716`). The overworld note says Beast Tribes are "separate from this cycle" (`data/world/overworld.json:514`).

`Morale.Base` gives Basic 55 and the flee path in `Morale.cs:56-95` does run for Broken thralls, including Basic. That is thrall morale, not the Beast Tribe rule. The Warden-death unleash of Hulks (`Morale.cs:68-72`) is a separate event. Cultist morale is the `_ =>` arm (`Morale.cs:47`). Leaving the flee branches as they are matches this reading. If Oriid wants Thralls of the Unknown to stop fleeing too, that is a new word, not this ticket.

## Prologue kill shot (proposed diff, not applied)

Oriid: Cassius kills the three King's Guards, and Cassius is just archon. Wade still leads the forces and is not a priest (`StoryDraft.cs:10-11`, glossary "Wade leads its army"). The shot is Wade. `CutsceneBeat.MerrickKillsGuards` (`PrologueDirector.cs:173`), caption at line 195: `WADE MERRICK - Polemarch. He leads the Cult's forces.` `ActorsTick` (`PrologueDirector.cs:984-1006`) moves `wade_merrick` to each guard and swings his `BladePivot`. Cassius stands at `S + (0, 0, -7)` with robes and a stole and no blade (`PrologueDirector.cs:958-959`).

Caption wording waits on Luna. This diff is not committed and not applied. Tests that name the beat (`CoreLoopTestV54.cs:263`, `ScreenshotDirectorV54.cs:36`) would need a follow-up in the same change, after Luna's line.

```diff
--- a/scripts/Remiris/AI/PrologueDirector.cs
+++ b/scripts/Remiris/AI/PrologueDirector.cs
@@ -166,8 +166,8 @@ public partial class PrologueDirector : Node3D
     public int CutscenesSkipped { get; private set; }
     public Camera3D CutCam { get; private set; }
     Camera3D _prevCam;
-    /// <summary>v5.4 opening beats (Oriid): 1 the child hiding in the city centre, 2 Wade Merrick kills three King's Guards,
-    /// 3 the child overhears part of Cassius Thorne's goal (releasing the Celestial), 4 the King's Guard commander arrives and
+    /// <summary>v5.4 opening beats (Oriid): 1 the child hiding in the city centre, 2 Cassius Thorne kills three King's Guards,
+    /// 3 the child overhears part of Cassius Thorne's goal (releasing the Celestial), 4 the King's Guard commander arrives and
     /// the attempt fails, 5 city-centre chaos: Thralls pour from the Cascade breach -> the flee to the Citadel.
@@ -170,7 +170,7 @@ public partial class PrologueDirector : Node3D
     /// they warn Sterling the end is near, and Thorne + Merrick teleport out - then the breach chaos and the run.</summary>
-    public enum CutsceneBeat { ChildHiding, MerrickKillsGuards, ThorneOverheard, CommanderArrives, MerrickDuelsSterling, ThorneCallsRetreat, WarningToSterling, CultTeleportsOut, BreachChaos }
+    public enum CutsceneBeat { ChildHiding, CassiusKillsGuards, ThorneOverheard, CommanderArrives, MerrickDuelsSterling, ThorneCallsRetreat, WarningToSterling, CultTeleportsOut, BreachChaos }
@@ -192,7 +192,8 @@ public partial class PrologueDirector : Node3D
     static readonly (float t, CutsceneBeat beat, Vector3 p0, Vector3 p1, Vector3 l0, Vector3 l1, string caption)[] Shots =
     {
         (0f,    CutsceneBeat.ChildHiding,        S + new Vector3(-1.9f, 1.15f, 9.4f), S + new Vector3(-1.7f, 1.05f, 8.7f), S + new Vector3(0, 1.0f, -1f), S + new Vector3(0.3f, 1.0f, -1.5f), "The Equinox Festival, the city centre. You hide behind the crates."),
-        (3.5f,  CutsceneBeat.MerrickKillsGuards, S + new Vector3(8f, 2.6f, 3f), S + new Vector3(6f, 2.0f, 0.5f), S + new Vector3(0, 1f, -1.5f), S + new Vector3(-0.5f, 1f, -1.5f), "WADE MERRICK - Polemarch. He leads the Cult's forces."),
+        // Caption waits on Luna. Cassius is just archon. Do not ship the Polemarch line.
+        (3.5f,  CutsceneBeat.CassiusKillsGuards, S + new Vector3(8f, 2.6f, 3f), S + new Vector3(6f, 2.0f, 0.5f), S + new Vector3(0, 1f, -1.5f), S + new Vector3(-0.5f, 1f, -1.5f), "WADE MERRICK - Polemarch. He leads the Cult's forces."),
@@
-        var m = Actor("wade_merrick", "Wade Merrick", "#7A1020", 1.95f, 0.32f, S + new Vector3(5f, 0, -5f), Mathf.Pi * 0.75f);
+        var m = Actor("wade_merrick", "Wade Merrick", "#7A1020", 1.95f, 0.32f, S + new Vector3(5f, 0, -5f), Mathf.Pi * 0.75f);
         // Wade keeps the blade for the later duel. The guard kills are Cassius's.
-        var blade = new Node3D { Name = "BladePivot", Position = new Vector3(0.35f, 1.1f, 0) }; m.AddChild(blade);
+        var blade = new Node3D { Name = "BladePivot", Position = new Vector3(0.35f, 1.1f, 0) }; m.AddChild(blade);
         // Cassius gets the same pivot so ActorsTick can swing his blade on the three guards.
+        var cassiusBlade = new Node3D { Name = "BladePivot", Position = new Vector3(0.35f, 1.1f, 0) };
+        // attached to cassius_thorne after that actor is created
@@ ActorsTick
-        var m = Actors["wade_merrick"]; var th = Actors["cassius_thorne"]; var cmd = Actors[CommanderId];
-        var blade = m.GetNode<Node3D>("BladePivot");
-        // beat 2: Merrick dashes to each guard, a quick strike, the guard falls
-        var mStart = S + new Vector3(5f, 0, -5f);
+        var m = Actors["wade_merrick"]; var th = Actors["cassius_thorne"]; var cmd = Actors[CommanderId];
+        var blade = th.GetNode<Node3D>("BladePivot");
+        // beat 2: Cassius dashes to each guard, a quick strike, the guard falls. Wade stays at his mark until the duel.
+        var mStart = S + new Vector3(0f, 0, -7f);
         // the rest of the strike loop assigns th.GlobalPosition / th facing, not m,
         // until CommanderArrives, where the duel still uses wade_merrick.
```

The duel block below that loop still belongs to Wade and Sterling. Only the guard-kill segment moves.

## D. Labyrinth death and the checkpoint

Claim, checked on `5f421cb` (the stamina edit moved `Respawn` from line 1236 to 1234; the body is the same): if the player dies in a labyrinth room that is not inside `Campaign.Fight` / `Defend` / `Survive`, so `Fighting` is false, `OnKidDied` returns false and `PlayerController.Respawn` teleports to `_spawnPos`. `_spawnPos` is set once in `_Ready` and only `SetReturnPoint` writes it after that, and only `TestRoom` calls `SetReturnPoint`.

**Confirmed**, with two precise edges.

`OnKidDied` (`Campaign.cs:97-101`): `if (!Fighting) return false`. The death hook then starts a 2 second timer (`PlayerController.cs` `Health.OnDeath`, `_respawnTimer = 2f`) and `Respawn()` teleports to `_spawnPos` (`PlayerController.cs:1234-1242`). While the timer is running, `_PhysicsProcess` returns before the `Y < -30` fallback, so that fallback does not race the timer.

`_spawnPos` is assigned at the end of `_Ready` (`PlayerController.cs:373-374` on `5f421cb`; the stamina edit did not move those lines) and inside `SetReturnPoint` (`PlayerController.cs:1255` on this tip, 1257 on `5f421cb`). The only caller of `SetReturnPoint` is `TestRoom.PlacePlayer` (`TestRoom.cs:575`). `TeleportTo` and `RespawnAt` move the body and do not write `_spawnPos`. `RoomsLabyrinth` places the player with `_kid.GlobalPosition = level.Entry(first.Id)` (`Campaign.cs:800`) and never calls `SetReturnPoint`. `EnterSliceRooms` uses `RespawnAt` (`Campaign.cs:296`), which also leaves `_spawnPos` alone. `Fighting` is set only inside `Fight`, `Survive`, `Defend`, and `PriestFight` (`Campaign.cs:1065`, `1085`, `1110`, `1166`). `RoomsLabyrinth` does not set it. Room foes are spawned by `Blockout.Spawn` (`Blockout.cs:638-650`), not by `Campaign.Fight`.

**(a) Where an adult lands after dying in pyre_r2 through pyre_r6.** At the player node's ready position, the place the body first appeared. On the plaza, that transform is `(0, 0.05, 42)` (`scenes/lumen_ring_plaza.tscn` Player node). On the yard test scene it is `(0, 0.05, 8)` (`scenes/main.tscn` Player node). It is not the room entry.

Room entries, if the campaign builds Pyre at `Center + (0, 60, 3000)` and `Center` is zero when `Signs` exists (`Campaign.cs:1339`): `Entry` for a closed room is room `at` plus `(0, 0.1, 1.2)` (`Blockout.cs:73-78`).

| Room | Foes in the file | Entry (level at 0, 60, 3000) |
|---|---|---|
| pyre_r2 | 0 | (0.00, 50.10, 3033.20) |
| pyre_r3 | 5 | (0.00, 50.10, 3053.20) |
| pyre_r4 | 0 | (-6.00, 50.10, 3075.20) |
| pyre_r5 | 4 | (-6.00, 50.10, 3093.20) |
| pyre_r6 | 0 | (-6.00, 50.10, 3129.20) |

The death path does not look at foes. r2, r4, and r6 have empty foe lists, and a death there (a fall the player script handles, or any other lethal hit while `Fighting` is false) uses the same `_spawnPos`. The Keeper fight is the exception: `KeeperFight` calls `Fight`, `Fighting` is true, `OnKidDied` returns true, and `Retry` uses `RespawnAt` at the fight start (`Campaign.cs:1330-1334`).

**(b) `Blockout.Respawn` (`Blockout.cs:720`).** Pits and falling off the level only. `Track` calls it when the feet are in a pit or below the level bounds (`Blockout.cs:712-716`). It `TeleportTo`s `Entry(CurrentRoom)`. Health death does not call it. If a corpse did fall far enough for `Track` to fire during the 2 second timer, `TeleportTo` would move the body to the entry and would not clear `_respawnTimer`, and `Respawn()` would then still send them to `_spawnPos`. The lasting landing is `_spawnPos`.

A throwaway headless trace (tag `deathtrace`, compiled, run, then deleted so it is not in the branch) killed the yard player in each room and waited past the 2 second timer. Every room revived at `(0.00, 0.00, 8.00)`, 0.05 m from the scene ready point `(0, 0.05, 8)`, and 3025 m to 3121 m from that room's entry. `Blockout.Respawns` stayed 0 across all five deaths. A direct `Blockout.Respawn()` afterwards landed on the current room entry `(-6.00, 50.10, 3129.20)`, which is `pyre_r6`. That is the pit path, and death does not use it.

**Smallest fix, not implemented.** On `Blockout.Track` when `CurrentRoom` changes, call `Player.SetReturnPoint(Entry(room), yaw into the room)`. That matches "the checkpoint is immediately before the action" for room foes and for pits. `RoomsLabyrinth` can do the same on its existing `RoomEntered` hook if the campaign player is the one who must be covered.

**Test that would prove it, not added.** For each of `pyre_r2`..`pyre_r6`, with a campaign or a block-out whose `DeathOverride` is the real `OnKidDied` and `Fighting` false: move to the room, `Health.Damage` enough to die, wait past 2 seconds, assert the feet are within 2 m of `Entry(room)` and farther than 2 m from the ready spawn. One more case: die during `KeeperFight` and assert the landing is the fight start, not the room entry.

## Patch triage (19 files in `patches/waiting/`)

`git apply --check` on `5f421cb`, one patch at a time. "Stacked" means applied in order in a throwaway worktree, then reset. Nothing was left applied on this branch.

| Patch | What it does | `git apply --check` on 5f421cb | Stacked | Worth applying |
|---|---|---|---|---|
| coop/0001 | Shared overhead camera that splits when the two players part. New yard scene, split math, a test. | Clean | Start of the co-op stack | OPTION. Yes, as the base of 0002–0010, in its own review. |
| coop/0002 | Partner cue while the view is split. | Fails (files from 0001 are absent) | Clean on 0001 | Only after 0001. |
| coop/0003 | Faint partner arrow, HUD on hold. | Fails (depends on 0001) | Clean | Only in order. |
| coop/0004 | P1/P2 tags only while the HUD button is held. | Fails | Clean | Only in order. |
| coop/0005 | One real player controller per seat. Touches AI, input, the contract. | Fails | Clean | OPTION. Review the player-controller edits. |
| coop/0006 | Bake still plaza CSG into merged meshes. Speed, not co-op rules. | Fails on `Constants.cs` until earlier coop patches land | Clean in the coop order | Yes for the speed track, after the coop constants hunks, or rebased alone. |
| coop/0007 | Seat 2 HUD, per-seat stance, guest progression. | Fails | Clean | Only in order. |
| coop/0008 | Join and leave at safe points, assists, foes for two, guest saves. | Fails | Clean | Only in order. |
| coop/0009 | Act 2 fight in co-op, Remote Play Together prep. | Fails | Clean | OPTION. Touches `Campaign.cs`. |
| coop/0010 | Partner revive, tether pull, guest saves through the schema lift. | Fails | Clean | Only at the end of the stack. |
| levels/0024 | Deck draw-call pass and the Rabbit Folk valley. | Fails `BlockoutScene.cs:141` | Not stacked (it fails alone) | Yes, after the small hand-merge. Unblocks SL-1. |
| levels/0025 | Festival course in the slice: origin starts, 32 events, lockdown gate, shelter hand-off. | Fails `BlockoutScene.cs:96` and `CoreLoopTestLevels7.cs:232` | Not stacked | Yes, after 0024. Does not include the campaign card replacement. |
| systems/0048 | Balance v1: Pyre Trial 1600, five priests 3200, Cassius 4800, act money. | Clean | Clean | Moddz's call. It changes boss and economy numbers. Not applied here. |
| systems/0049 | Route bot sets age from `aging.*`, plays level-placed talks, heart counts, `--qa-matrix=` filter. | Clean on 5f421cb | Clean on 5f421cb | Worth a separate commit. On this tip, `QuestCampaign.cs:203` no longer matches, so rebase it onto the logging edit. |
| systems/0050 | Steam platform layer: 67 achievements, local backend, cloud rules, demo flag. Placeholders for app ids. | Clean on 5f421cb | Clean through 0050 | Worth its own review. On this tip, `SystemsData.cs` grew a city line, so the hunk at line 34 needs a rebase. |
| systems/0051 | `sync_story.py`: also skip `cutscene_direction` and `encounters`. | Fails `tools/sync_story.py:28` | Still fails after 0048–0050 | Do not apply as written. `cutscene_direction` is already mapped in `FOLDERS` to `data/cutscenes/direction` (`sync_story.py:32`). Skipping it would stop that copy. `encounters` is still copied into `data/dialogue` by the else branch. A one-line skip of `encounters` only is the useful part. |
| systems/0052 | Pad coverage and Steam Deck. | Fails (platform files come from 0050) | Clean after 0050, skipping 0051 | Only after 0050. |
| systems/0053 | Localization-ready text loader, pseudo-locale, overflow budgets. | Fails `SystemsData.cs:35` on 5f421cb already when checked alone after 0050's context; on a stack that had applied 0050 it applied | Clean on the 5f421cb stack after 0052 | Worth it, rebased onto this tip's `SystemsData.cs`. |
| systems/0054 | Local bug-report bundle and crash marker. No telemetry. | Same `SystemsData.cs` context as 0053 | Clean at the end of that stack | Worth it. Same rebase note. |

Co-op `0001`–`0010` were applied in order in a throwaway worktree: every step was clean, then the worktree was reset. Levels and the `0051` skip were not left in the tree.

## What is good, keep it

- `CastMap` is one place for the live duals, and it says the old tables are historical (`CastMap.cs:6-12`). `Spend` in `PolarityCasterFocus.cs` is the single gate for cost, labyrinth seal, finisher, and parry.
- `PowerSync`, `PowerLook`, and `PowerFinishers` are already split out of the caster. Extend that instead of growing `PolarityCaster.cs`.
- `SystemsData.Validate` is one list the data check and the debug menu both run. Loaders that append to an error list (`CityData`, `BossData`, `Dialogue`, `QuestLog`) are the right pattern. The empty catches were the exception.
- `QuestForced` records steps the game had to close. Keep that list visible.
- `CoopContract.cs` states the WS0 limit and the WS1 debt (one player, `guest.*` reserved) without pretending there is a network.
- `SaveSafety` and save v2 migrations are tested in process. `FlagRegistry` walks `data/` for unknown flags.
- `EchoWalker.Finish` already sets the echo flag from the room's `sets` line. The follow rule can sit on top of that.
- Checks are `Check(ok, name, detail, tag)` and `scripts/dev/test.sh` prints pass and fail counts. New behaviour on this branch went through that.
- `LiveTuning.Get(key, Constants.*)` is the tuning style. New numbers in `Constants.cs` are marked `// PROTOTYPE`.

## Questions for Moddz

- Apply systems `0048` (Pyre Trial 1600, priests 3200, Cassius 4800, Act 5 income, Act 4 sinks)? It applies cleanly on `5f421cb` and changes balance. Not applied here.
- Is the old pair-combo fire path (`FirePairCombo`) retired in favour of `CastMap`, or should a dual of two different powers still call it?
- `Labyrinths` best ending reads `ownSteps` 7 from `data/labyrinths/labyrinths.json`, with the file's own note that 7 or 2 is still an open card. The code default is `Constants.BestOwnStepsDefault` (7). No number was changed.
- SL-2's 4 m hold is a guess. Confirm or replace it before anyone builds the follow rule.
- SL-3 gating-on for the slice route is OPTION until tagged words exist. Leave `Campaign.cs:113` as it is?

## Questions for Tali

- The live dual release still names itself "Combo heavy" and "Combo release" (`PolarityCasterFocus.cs:522`). The project text rule is "sync". Those strings were not changed.
- Labyrinth place names in `Labyrinths.cs` are marked placeholders (the first labyrinth, the second, the far labyrinth). Left as written.
- Q28's player-facing title stays "Six Faces" (`Quests.cs:28`, journal, `a3_six_faces.json`). The completion count is now the five priests under Cassius. The label was not edited.
- Prologue caption "WADE MERRICK - Polemarch..." waits on your line. The proposed diff above does not replace it.
- Glossary "Ottilie Krenn, the Vestal", "the Archon (the Polemarch)", the shelter note, and the Rabbit Folk lore lines in Luna's list were not edited. They are yours.
- Window title is `GameTitle` ("Dawn of Romance" plus the WS0 stamp). The editor project name is the v7.4 core-loop test. README history still starts at the v6.1 section, now with the engine pin 4.7.2.

## Risk-list verification (the brief)

| Item | Verdict |
|---|---|
| Silent `catch` at `Story/Labyrinths.cs:63` on `5f421cb` | True then. Now `ReadOwnSteps` logs and keeps the default (`Labyrinths.cs:67-82`). |
| Silent catches at `QuestCampaign.cs:166` and `:202` on `5f421cb` | True then. Now `ReadRouteField` logs and still returns "" (`QuestCampaign.cs:167-180`, call sites in `ReadStopAfter` and `ReadEndingPlace`). |
| Stale versions: `project.godot:6`, README, `tools/ci.sh:8` vs csproj 4.7.2 | `ci.sh` said 4.7.1. README headers said 4.7. Both now say 4.7.2. `project.godot` line 6 was the slice name `v7.4`, not the engine. Left as the slice name. Feature tag stays `4.7`. |
| Huge classes | Largest production files: `PolarityCaster.cs` 2087, `Campaign.cs` 1758, `PlayerController.cs` 1315, `TuningPanel.cs` 1234, `PrologueDirector.cs` 1156, `Tuning.cs` 1090, `EnemyAI.cs` 1083, `PolarityCasterOwn.cs` 1049, `Constants.cs` 1016. Split seams in B5. |
| 19 waiting patches not applied | True. Table above. Not bulk-applied. |
| Extra: `CompanionRules.cs` `ItemIds` empty catch | True on `5f421cb` (line 108). Now logs and keeps a partial set (`CompanionRules.cs:119`). |
| Extra: `CityData` missing from `SystemsData.Validate` | True then. `CityData.Validate` loads once and returns `Errors` (`CityData.cs` `Validate`). Wired from `SystemsData.cs`. |

## HEAD re-run

After the Q28, priest, and stamina commits, on this tip:

```
dotnet build --nologo
Build succeeded.
5 Warning(s)
0 Error(s)
Time Elapsed 00:00:07.10
```

Same five warnings as the earlier build.

```
bash scripts/dev/test.sh
elapsed_sec=228 exit=0
CORE LOOP TEST: 917 passed, 0 failed
pass=917 fail=0 error_lines=7
```

917 is the earlier 916 plus the new Q28 check. Sprint, dodge, and swing checks that used to expect a drain now pass under the dropped gate. The seven `ERROR:` lines are the same `GetMeta("kind")` noise and the Jolt leak at exit.

`tools/ci.sh --full` was not started a second time. The first run already showed build, data, core, access, and routes green on the pre-ticket assembly, and the regress stage does not launch the test scene. A second `--full` would repeat that title-screen wait for 23 suites.

## E. Mountains Call feasibility (MC-3, MC-4, MC-7)

Paper only. Nothing in this section is built. The house slice is not in this repo. Sizes are for a later project decision, not this slice.

**MC-3, view. Feasible. Size S for the kid boom that already exists. Size M for a first-person mode. What breaks if first-person is bolted onto Ramiris.**

The camera is a third-person boom: pivot, then `SpringArm3D`, then `Camera3D` (`RemirisCamera.cs:6`, setup at `:44-51`). Child view already drops the rig to child eye height and shortens the boom (`RemirisCamera.cs:54-80`, `SetChildView`). `PlayerController.ChildMode` (`PlayerController.cs:37`) is the kid body. Lock-on, cast aim, and the spring arm all assume that boom. A first-person mode is a new camera path. It would clip in doorways until the arm length is 0 and the eye sits on the head, and every aim helper that reads the boom camera would need a pass. The notes do not say first-person (MC-Q1). Kid third-person is already here. First-person waits on that card. Building it inside Ramiris also drags the power camera. [UNVERIFIED] how many aim call sites read `SpringArm3D` by name. The boom type itself is verified.

**MC-4, fast death. Feasible on the existing hook. Size S for a presentation pass. Do not shorten the Ramiris timer as part of the Pyre slice.**

`Health.OnDeath` posts "You went down - respawning" and sets `_respawnTimer = 2f` (`PlayerController.cs:356-363`). The physics step counts that down and calls `Respawn` (`PlayerController.cs:697-700`). There is no scene change on that path. "Under 2.0 s" fails today because the timer is exactly 2 seconds, and the toast is a line of player-facing text. A black overlay and a shorter timer fit on this hook. Campaign fights do not use it: `OnKidDied` returns true while `Fighting`, and `Retry` shows the `retry.down` card (`Campaign.cs:1330-1334`). Walkthrough step 14 expects that card. Changing the 2 second timer or the toast would change Ramiris. Mountains Call should own its own death presentation. The "hands off the face" look does not exist. [UNVERIFIED] whether a full-screen black `ColorRect` can fade in one frame headless. The timer and the hook are verified.

**MC-7, wolf v0. Feasible as a new enemy, not as a Thrall rename. Size M. What breaks if it reuses Thrall hearing unchanged.**

Patrol, Search, and Chase exist (`EnemyAI.cs:12`). Hide spots and a 60 percent inspect roll exist (`EnemyAIV55.cs:91-102`, `StealthTuning.InspectChance` at `StealthTuning.cs:119`). A thrown rock calls `HearNoise`, which enters `Search`, walks to the point, looks for about 4 seconds, and goes back (`EnemyAIV55.cs:33-44`). It does not enter `Chase`. Sprint noise is 16 m (`StealthTuning.cs:29`, read by `PlayerController.NoiseRadius` at `PlayerController.cs:57-69`). Sight is what starts a chase. `ForceAllFours` (`EnemyAI.cs:219`, used at `:334`) is a display pose for Thralls, not a wolf rig. There is no wolf def, no quadruped, and no house level. A wolf that chases because the player sprinted inside 16 m, with no sight, is a new rule. Putting that rule on Thralls would change the Festival, where sound alone must not start a chase. Build the wolf as its own def after MC-Q4 says where the project lives. [UNVERIFIED] a full inventory of every `Enter(AiState.Chase)` site. The rock path and the sprint radius are verified.

## F. Ticket verdicts

| Ticket | Verdict | Size | What |
|---|---|---|---|
| SL-6 | CHANGES | M | `0024` and `0025` do not apply. The rest of each patch is clean. Hand-merge `BlockoutScene.cs` (the perf dictionary at line 143, and the two spawn lines `0025` wants after `TeleportTo` at line 98) and add `FestivalStageTests` beside `WorldTests` at `CoreLoopTestLevels7.cs:232`. Apply `0024` first. |
| SL-1 | CHANGES | L | `0025` is the course, the origin starts, and `shelter_cots`. It does not load that course from `Campaign.QuestRun`, which still plays talk cards (`Campaign.cs:234`). After the merge, the campaign should start on the course. Quest flags the course events do not raise stay on `QuestForced`, with the card kept only for those. Spare X on this tree is 120, past-line 128 (`FestivalCourse.cs:407`, `:560`). |
| SL-2 | CONFIRM | M | The hold belongs in `EchoWalker.Step` (`EchoWalker.cs:116-124`), default off, on for `pyre_r6` only. 4 m stays a PROTOTYPE guess. The walker already sets `labyrinth.pyre.echo` when it fades (`EchoWalker.cs:133`) with the force off. Wiring the existing draft talks is a `Started` subscriber. No new words. |
| SL-3 | CHANGES | M | A route bool is a small add on `QuestData.Route` (`QuestLog.cs:86-90`). The queue's C1 also turns `Labyrinths.Gating` and `WardsInCampaign` off unless the route says on. That changes today's defaults (`Campaign.cs:113` forces gating on for every campaign, `WardsInCampaign` is true). It stays OPTION until Duke logs Oriid's words. The build will do the route switch and flag the default change instead of shipping it as canon. |
| DD-1 | CONFIRM | S | Section D. The trace landed every Pyre room death at the yard ready point, 3000 m from the room entry. `SetReturnPoint` on room entry is the fix. Keeper `Fight` stays on `RespawnAt`. |
