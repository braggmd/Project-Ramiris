# CODEMAP.md (all paths below are under scripts/Remiris/)
| Area | Files |
|---|---|
| Player, input | Player/PlayerController*.cs, Core/InputActions.cs, Core/PadMap.cs (all pad bindings), Core/InputBindings.cs, Player/LockOn.cs |
| Melee | Combat/StanceCombat.cs, Combat/WeaponEfficiency.cs |
| Powers | Powers/ is the one Powers folder (v10): Powers/PolarityCaster.cs, Powers/PolarityFx.cs (Volt white core), Powers/PolarityCasterAqua.cs, Powers/AquaField.cs, Powers/RemirisEnergy.cs; world element chemistry in Powers/Elements/ |
| Ground and mud | Powers/DirtPatch.cs (Ground speed factors), World/StatusHost.cs |
| Skills and attributes | Player/Skills.cs, Player/SoulProgress.cs, Powers/ComboGlyphs.cs (combo / reaction glyphs), Player/PlayerControllerSkills.cs, UI/SkillsPage.cs |
| Stealth and AI | AI/EnemyAI.cs, AI/HideSpot.cs, Powers/Detection.cs |
| Prologue and cult hooks | AI/PrologueDirector*.cs (OriginGoals), Core/SaveSystem.cs (EarlyPowers) |
| HUD | UI/RemirisHud.cs, UI/RemirisHudV6.cs (reaction glyph popup), UI/PolarityPicker.cs (v6.1 option-A wheel, textures/v61/wheel) |
| Palette | Shared/PolarityVisuals.cs (the one colour table: HUD + VFX) |
| Art | textures/v61/wheel, textures/v61/combos (420 px); art_source/v61/combos (840 px source, not imported) |
| Debug | Debug/Dbg.cs, Debug/DebugRoom.cs, Debug/ScenarioRunner.cs, UI/DebugMenu.cs (F2), debug/scenarios/*.json |
| Campaign and story | Story/Campaign.cs (chapters, objectives, StoryUi), Story/StoryDraft.cs (all draft words + overrides), Story/LockdownDay1.cs, Story/Arenas.cs (arenas, trial courses), Story/StoryJournal.cs, Story/Upgrades.cs |
| Cutscenes | Story/Cutscene.cs (player + file checker), data/cutscenes/*.json, docs/dev/CUTSCENES.md |
| Dev tools | Debug/DevTools.cs (--shot, --dump-state, --campaign-bot, story overlay), Story/StoryLint.cs, Story/TrialReach.cs, scripts/dev/check.sh, shot.sh, state.sh |
| Powers pass (v9, OPTION) | Characters/CastPoses.cs (per-power charge and release poses, used by HumanRig), AI/EnemyAIPowers.cs (foe reactions to dazzled, revealed, charged, detuned), Powers/PowerSync.cs (sync strikes: weapon hit on a marked foe, energy refund, Thrum rattle), Tests/CoreLoopTestPowerSync.cs (tag powersync), screenshots scene with --powers |
| Tests | Tests/CoreLoopTest*.cs (Check plus tags; v6.1 in CoreLoopTestV61.cs), Tests/ScreenshotDirector*.cs |

| Live tuning | Tuning/Tuning.cs (LiveTuning), Tuning/TuningPanel.cs (F2/F3), Tuning/LiveTuningPowers.cs, `tuning/tuning_defaults.json`. v6.2.7: **Save** → `user://tuning_user.json`; **Export changes** → `Documents/Remiris/tuning_exports/tuning_<version>_<YYYY-MM-DD_HHMM>.json` (suffix `_2`… if needed; never overwrite). Dev bake: `LiveTuning.BakeExportToDefaults(path)` merges an export into `tuning/tuning_defaults.json` (not in shipped UI; see README). |

- v6.2.1: `Movement/ParkourMovement.cs` WallStick (stick / run-up / slide); `Core/SceneSwitcher.cs` TestGroundsPath + GoTestGrounds (title + pause TEST GROUNDS); tests `Tests/CoreLoopTestV62.cs` (dual release, light/heavy, held-power syncs) and `Tests/CoreLoopTestV62m.cs` (wall stick, Test Grounds).

- v6.2.1 Muster Yard: `Debug/MusterYard.cs` (Framer v2.1 districts) called from `Debug/DebugRoom.cs`; Test Grounds still `SceneSwitcher.TestGroundsPath`.
