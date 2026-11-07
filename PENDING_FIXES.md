
## v7.1 playtest patch (not shipped, not tagged)

This patch is on top of the v7.0 candidate. It is not a merge and not a release.

Playtest fixes in this build: Dawnlight beam uses the existing burst, arc, ring, and impact seal; aimed teleport follows the camera reticle and the player capsule instead of a surface magnet or an off-reticle lock; Flash Step travel is capped by `cast.flash_step_max` (default 2 m, provisional, not a teleport cap); a destination marker shows that same landing while a Dawnlight heavy dual is aimed (ring, cross, or smaller broken ring); the recognition-window release fires the hand that is still held; F2 can draw sight lines and they default off. Those lines read the AI's last sight result. They do not decide it.

D-pad left cycles the left hand and D-pad right cycles the right hand. D-pad down still swaps the hands and reverses that cycle. D-pad up installs a spare magazine, the same reload Use already performs, and does not pick up or bank a charge. Cycling is refused while embodied so it cannot switch the power that is allowed to cast.

R1 banks a full single (either trigger, held to 3s) or a full dual. The store stays whole for 5s, then the charge drains over `cast.ramiri_drain_seconds` (default 4s, provisional). While it is stored and the trigger is up, that hand's circle and the floor ring stay visible and the arc is dashed. A live focus is a solid arc with the focus stave. Drain fades the dashed arc. Empty hides it. "Charge stored", "Charge cleared", and "Charge drained" are brief status lines. Holding R1 does not restart the 5s clock. A short charge still clears. R1+Triangle does not bank or cancel a live charge.

Embodiment casts only the embodied power. Light, heavy, and a normal both-trigger dual of that power still work. Dawnlight's four casts are unchanged. Other powers do not gain moves; a dual that is still Pending does not spend. Enter and exit clear a store so it cannot resume as another power. Leaving embodiment drops a live focus without firing it. Hand selection is not overwritten, so changing power still retargets the buff.

Historical slots, not wired. Solo light and solo heavy for every power other than Dawnlight are the existing solo (the heavy band says a distinct heavy is not approved). Dual light and dual heavy for those powers are Pending. Pair tables (FamilySyncs, CrossReactions, AquaReactions, including Steam Veil, Black Ice, Prism Mist, Maelstrom, Breaker Wave) do not map onto the four slots without a design call. Aqua's live solo remains Douse. Heal-touch, wall, and bubble were not a current solo to restore, and the old spray was not reintroduced from notes. Mend is still not a fifth Dawnlight cast.

Not claimed: a physical controller, Windows, or that the sight lines prove AI behavior.

## v7.0 candidate (not shipped, not tagged)

Live cast path is per-hand focus. The power on the hand that stays held picks the effect. Dawnlight is the only power with four approved casts: light beam (single, at or under 1.5s), charged beam plus a small impact burst (single, over 1.5s, cap 3s), Flash Step (dual, pooled seconds at or under 3), aimed teleport (dual, pooled seconds over 3, cap 4s). After the teleport, about 0.5s of air, then hover only while Dawnlight's own trigger stays down. Other powers keep their existing solo cast; a distinct heavy is pending and labeled as such. Their duals are Pending: no spend, no old pair reaction. Mend's heal number stays in data and is not a fifth Dawnlight cast. Historical FamilySyncs / CrossReactions / AquaReactions stay as tables only.

Charge is seconds on each hand. The only charge picture is that hand's existing world magic circle (RuneSeal): v3 state 0–4 inside the circle, charge on the circle's outer ring. There is no screen-space rune widget. Idle seals stay hidden. The pre-v7 floor seals (ChargeSeal / SecondaryChargeSeal) keep their original size, color, and glyph art. They are concentric on the player: no sideways offset. The larger ring is the hand that started charging first. If both started together, the larger ring is the left hand's color. That is only a drawing slot. It is not a primary-hand rule, and equal-start order is not settled. Their additive brightness follows the charge: one hand uses its own seconds over 3s, both hands use the pooled seconds over 8s. The ease is t², a prototype readability curve, not a canon shape. A stored full dual keeps both rings up, centered on the player, while the focus is down. The Ramiri charge stays whole for 5 seconds. It then drains to zero over `cast.ramiri_drain_seconds` (default 4s). That duration is provisional playtest tuning, not a user-approved curve. The charge itself decays. It is not an energy or magazine cost, and it does not cast or deal damage. The floor rings fade with whatever pool is left. Resuming uses the seconds still stored, not a refill to full. Impact seals stamped on a hit are unchanged. The hand circles stay out to the sides. Hand circles sit out to the side and slightly forward of the body, large enough that the stave clears the silhouette from the player camera. The glyph band is the existing Elder Futhark atlas (the polarity's internal name). It was not replaced.

R1 on a full charge stores it instead of clearing it or casting. A full single is that hand at 3s. A full dual is both hands at 4s. Anything shorter is not stored. The stored seconds stay for 5 seconds and then drop to zero without casting. Holding R1 does not put time back on that clock. Once a stored dual is resumed, the 5 seconds stop counting; the live focus is not cut off at 5 seconds. Hold both triggers past the recognition window to resume a stored dual, then release one hand and the power still held fires normally. A stored single resumes when that same hand is pressed, as an ordinary full focus, and fires when that hand lets go. Pressing only one trigger of a stored dual does not spend it. Changing either hand's power clears the store. Menus, death, grab, cutscene, and respawn clear it. R1+Triangle does not store or cancel. The heavy/light result is computed when the resumed focus is released, from the restored seconds.

Still pending, not assigned from the old pair tables: every non-Dawnlight dual, distinct heavies for the other powers, where Mend is cast, and any VR path.

Not claimed: a physical controller, Windows fullscreen, or a real monitor for Auto. Headless Linux covered the input events, the display preview logic, and the suite below.

## v6.2.10 (not shipped — awaiting review)
HUD scales with the viewport (and shrinks so the power cards stay on a narrow frame). Resolution gains Auto, which follows the monitor the window is on in borderless and fullscreen; an unsupported or missing monitor falls back. Display changes preview for 12s and revert unless confirmed; only a confirm is written to user://settings.cfg. F2 sits in the upper middle-right; F3 fills the marked tuning region; opening either closes the other. Field syncs that stay a field at both light and heavy (Steam Veil, Black Ice, Prism Mist, Maelstrom, and cross-family mist) stay up while both hands are held and end on release, once, without repeating the hit. One-shot syncs (explosion, dash, bolt, strike) still fire once on release. Pad: D-pad left/right cycle the wheel, D-pad down swaps polarity and reverses that cycle until pressed again, D-pad up and Triangle alone are unbound, inventory is L1+Triangle only while the power wheel is open, embodiment is R1+Triangle. Those chords do not also parry, block, or confirm a wheel wedge. Tuning stations, pause, inventory, and the F2/F3 panels eat the overlapping gameplay buttons, and leaving them drops a held cast. Pause uses Quit Session → Stay / Quit to Title / Quit to Desktop. Prompts follow keyboard, Xbox, or PlayStation and ignore look-stick noise right after a switch.

## v6.2.6 PowersTuning (Nov 6) — SHIPPED
- Powers tab on F2 Tuning panel (Framer dress). F3 opens Powers (keyboard; remappable `TuningPowers`). Debug HUD moved to F9.
- Power keys in LiveTuning + tuning_defaults.json; gameplay reads live values. 486/486.
- Consts still const for non-exposed PROTOTYPE (MistDuration, ExplosionPush, BoltTargets, etc.).


## v6.2.4 live tuning + Oriid rulings (Nov 5 via Duke)
- Live tuning: `LiveTuning` + `res://tuning/tuning_defaults.json`, F2 Tuning panel, 5 Muster Yard world stations (parry dial / wall-stick lever / heavy-threshold slider / mud weight / hub stamina pillar). File watcher, export with header+source tags+clipboard, A/B presets, amber changed rows. Class renamed `LiveTuning` (namespace was `Remiris.Tuning`).
- **Default launch = borderless fullscreen** (`GameOptions.WindowMode = 1`, project.godot `window/size/mode=2` + `borderless=true`).
- **Controller menus:** Circle / Xbox **B** = confirm/enter; Cross / Xbox **A** = back (`PadMap.MenuConfirm` / `MenuBack`; remaps `ui_accept` / `ui_cancel`). Jump stays A. Applies to Pause, Settings, Skills, Save slots, Difficulty picker, and any Control using ui_accept/cancel.
- **TN-2 / WS-2 (Oriid):** Test Grounds + tuning stations stay Oriid's quick test access for now — **no player lock**. `LiveTuning.StationsVisibleInTestGrounds = true` (easy to gate later). Separate player test ground later.
- **WS-4 (Oriid):** Dead Space-style hologram look for now — translucent/emissive blue-cyan placeholder meshes (not brass/wood). Forms/sizes/labels kept from the sample spec so Framer art drops in cleanly.
- Do **not** init git (Oriid hasn't approved item 5). Prefer report ready-to-package; packaging waits on Oriid/GW unless tests green and brief says ship.



## v6.2.5 TuningDress (Nov 5) — SHIPPED
- Framer hologram dress v1 on world stations + F2 panel. Colours locked: Blue #40C8FF, Amber #FFB030, Red #FF4040, Gold #D6AA50.
- 17 transparent plates + README under `textures/ui/tuning/`. Live readouts (not concept-board examples).
- Suite: 479/479. Zip TuningDress; v6.2.4 archived.
- Do **not** init git. No messaging.

# Pending fixes / working-tree notes. **v6.2.5 TuningDress shipped** Nov 5, 2026 (ET). v6.2.4 archived.

## 1. Dual-power release fired the released hand solo (Oriid, pt83u / pt84u) — FIXED, tested (tag powers)
- **Root cause:** `PolarityCaster.Tick`. A released hand went `Pending` with a 0.25 s `DualWindow`. If the other hand was still held when that window ran out, the released hand fired **solo** (`FireSingle`). The v5 rule test ("0.5 s apart = two single casts") locked this in. Same-family pairs (e.g. Dawnlight + Volt) and cross-family pairs took the same path, so the bug wasn't specific to the Radiant pair.
- **Fix:** in dual mode (the other hand is still charging), the first release feeds into the held hand, which fires the sync **at once** (`FirePairCombo(firer: held hand)`). Both charges are used up, and the strength is the average of the two charges. The held hand is then latched until its button comes up, so it doesn't start a new charge. Releasing both hands on the same frame still makes one combo. Single-hand casts, cancels, the pad triggers and the kid / EarlyPowers path are unchanged. If both hands hold the same power, it fires once from the held hand at the average charge.
- **Timing choice:** fire on the first release. This is flagged for Oriid.
- **Tests:** CoreLoopTestV62.cs adds 4 checks. CoreLoopTestV51's window check is updated to the new rule.

## Open questions
- **Volt solo:** Volt doesn't chain from the start except through conductors (see the report). Waiting on Oriid.
- **Same-family syncs:** the reaction comes from which hand **started** charging first, not which hand was released. Should it be the held hand instead?

## v6.2.1 light / heavy syncs (Oriid pt87u / t88u) - in working tree, not exported
- Light / heavy rule (Oriid t89u, replaces the 15% rule): both hands charging together for at most `Constants.LightSyncMaxDualHold = 1.0f // PROTOTYPE` s at the first release = LIGHT, longer = HEAVY. Measured from the later ChargeStart. Strength still = averaged charge. Edge: 60 frames (1.000 s) light, 62 frames heavy.
- Volt + Dawnlight = FOUR syncs (Oriid t91u), keyed on the HELD power (`PolarityCaster.HeldSyncs`, key (pair, heavy, held power), falls back to the pair-only entry): held Volt light = Chain lightning, heavy = Lightning Strike + Chain lightning out of the struck target; held Dawnlight light = Lightstep, heavy = Radiant step (Lightstep at full Radiant range + bigger arrival burst).
- Same-frame release (no held power) falls back to the PRIMARY hand's power. Judgement call, flagged.
- Lightning Strike PROTOTYPE numbers: 45-90 dmg + stun on the target, 2 m splash x0.35.
- Thermal: light = Mist cloud, heavy = Thermal explosion. Gravitic: light = Recoil burst, heavy = Gravity collapse. (Judgement call: the old first-charged pair split into light / heavy. Confirm with Oriid.)
- Cross and Aqua pairs: heavy = PLACEHOLDER (light effect x1.5 strength / radius, `PlaceholderHeavyScale`).
- Solo Volt is single-target (`SoloShockChains = false`). Confirmed Oriid canon (t87u).
- Popup shows "SYNC: name [HEAVY]"; the log adds " (heavy)".

## v6.2.1 head-on wall stick / hold-jump run-up (Oriid via Duke)
- `ParkourMovement` has a new `MoveState.WallStick`. To trigger it, run at 5 m/s or faster (`WallStickMinSpeed`, PROTOTYPE) within 30° (`WallStickMaxAngle`) of a wall's normal, jump, and keep holding jump. The player is held still on the wall for 0.35 s (`WallStickTime`).
- Release jump and press it again during the stick or slide: wall kick (the same impulse as the catch bounce; counts as a wall kick, so it chains).
- Keep holding jump with a ledge at most 6.0 m above the ground you jumped from (`WallRunUpMaxHeight`, Oriid canon): run up at 4.5 m/s (`WallStickRunUpSpeed`), then the existing mantle.
- Taller than 6 m, or no ledge (Oriid canon): stick, then slide down slowly at 1.2 m/s (`WallStickSlideSpeed`, PROTOTYPE speed). The kick works the whole time.
- Merged run-up: the v5.1 sprint run-up (sprint and press jump within ~1.2 m) still starts the climb. With jump HELD on a head-on (<= 30 deg) approach, it hands off to the WallStick run-up at its 4.5 m cap, so a held jump always reaches ledges up to 6 m (from the takeoff ground) and mantles. A tap keeps the old run-up (fall-off at the cap). Wall catch and wall run are unchanged.
- Kid (Oriid canon): keeps the 1.2 m limit, no stick and no run-up (ParkourLocked). No stamina is used, because climbing didn't use stamina before.
- 6 m is measured from the takeoff ground (the wall height), confirmed.

## v6.2.1 Test Grounds (Oriid t97u)
- A TEST GROUNDS entry is on the title menu (between Load and Settings) and the pause menu (before Settings). Both call `SceneSwitcher.GoTestGrounds`: `TestGroundsPath` (= DebugRoom for now; swap this constant for the Muster Yard) and `Checkpoint_DbgHub`. Back: pause → Quit to Title.

## v6.2.1 Muster Yard (Oriid greenlit Nov 4 ~10:54 PM / t101u) — BUILT in working tree
- Framer Muster Yard v2.1 geometry on DebugRoom.cs anchors: +x east, +z north → Position(x,0,z). Hub (0,8) north of origin, Duel (0,-8) south. Metronome Warden at (3.2,-9), frozen placeholder.
- Districts: Systems Hub stations (kit/save/terminal/HUD/toggles); Parkour Gym NW with ledge ladder (colour-coded), vault, kick walls, adult climb, crate field, **adult wall-run strip 4.5×12 m** (Oriid confirmed; kid still ParkourLocked / no run-up); Stealth Lane W; Fighting Range E (group pit, hulk lane, racks); Powers Yard S; Elements Annex SE (temp box cold/hot 5.6×7.6 + 3 m buffer, mud/wet pads). Density Lab 60×60 outline only (later).
- Test Grounds still uses `SceneSwitcher.TestGroundsPath` = DebugRoom scene (now builds Muster Yard). Checkpoints DbgHub / DbgDuel kept; added DbgParkour / DbgFight / DbgPowers / DbgStealth / DbgAnnex.
- Researcher guidance used for systems/scenarios/Dbg; Framer v2.1 wins geometry conflicts.
- Not shipped yet — waiting on Oriid for a named build if he wants one.

## Versioning (Oriid canon)
Every addition or tweak bumps the patch by 0.0.1 (e.g. v6.2.1 → v6.2.2 → v6.2.3). Muster Yard ships as **v6.2.3**. 
## v6.2.7 TuningExport (Nov 6) — SHIPPED
- Save → user://tuning_user.json (loads on start; Reset drops key from save).
- Export changes → Documents/Remiris/tuning_exports (or user://tuning_exports); filename tuning_<version>_YYYY-MM-DD_HHMM.json never overwrites.
- Dev bake: LiveTuning.BakeExportToDefaults(path). 493/493.

## v6.2.8 PowersTuning2 (Nov 6) — SHIPPED
- Remaining power PROTOTYPE keys on F3 Powers tab (83 new). Parkour/movement left out. 497/497.

