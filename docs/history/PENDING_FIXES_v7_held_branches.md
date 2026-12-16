
## v7.4 melee slice (held branch, not merged, not a tag)

Held for playtest of v7.3 on main. Do not merge until Oriid says so.

D-pad Down alone does nothing on the controller. Hold Down, then L1 or R1, toggles two-hand for that weapon. While Down is held those shoulders do not wheel, parry, block, or embody. Down plus Square reloads and does not pick up. D-pad Up uses a field bandage and never reloads. G and middle-click still swap polarity. Q plus the mouse still two-hands. Combat stance is the Controls tab. Normal sheathes weapon swings and leaves powers. The test room has a careful fighter, a fragile fighter, a guard, and a civilian. New numbers are prototypes on F3. Enemy parry is not in this slice. The charge ledger is unchanged.

## v7.3 follow-up (same version, not a tag, not a release)

F2 and F3 close on Circle / B, Esc, or a left click outside the panel. A click on a button, slider, text field, or open dropdown stays inside. Circle or Esc while typing still closes. An open dropdown closes first. The closing press does not dodge, cast, attack, or open pause.

Hoarfrost, Volt, and Thrum duals are new provisional own-power casts. No recovered own-power design was in the imported history, and that is not a claim they were never designed. They are not the pair mist, thermal explosion, chain lightning, lightning strike, or gravity collapse. Frost burst / deep freeze, Volt arc / surge, and Thrum pulse / shockwave are the light and heavy forms. Their radii and damage are on F3.

Aqua dual light heals one recipient: the aimed ally inside 2 m, unless a water wall crosses that line, otherwise the caster. A second nearby ally is not healed. The embodiment bubble is a clear sphere plus a slightly larger line shell. A hit lights a panel at the impact and spends bubble durability. If the wall takes the hit, the bubble does not. The shell is not the painted hex from the shield board. The HUD adds world position, signed velocity, and signed acceleration. A teleport zeroes the acceleration sample. While embodied, D-pad left and right cycle that power in wheel order and leave the saved hands, the timer, and the energy cost alone.

## v7.3 power update (not a tag, not a release)

Build identity is v7.3. The F3 panel layout from the previous patch stays.

Pyre's basic cast deals a direct hit and, separately, the heat ladder. Direct-hit 8 and 16 are prototypes. Dual light burns burnable hosts inside 4.5 m. Dual heavy is a larger fireball at 9 m. That radius, and the blast damage taken from the existing explosion range, are prototype choices. The historical massive-fireball numbers were not in git. It is not the Pyre+Hoarfrost explosion.

Draw single light pulls light objects and non-heavy actors and can pick up a rock the player can pick up. Single heavy lifts an object at or under 8 kg and refuses actors. Dual light pulls inside 7 m, then blasts inside 9 m, and does not take a 40 kg crate, a hulk, a frozen body, or the floor. Dual heavy lifts actors and heavier objects. The 8 kg and 320 kg lines are the light crate and the hulk.

Hoarfrost, Volt, and Thrum still have no own-power dual in the imported history. Their pair reactions were not copied onto those slots.

Aqua stays non-offensive. No wave and no cannon. Single casts stay Douse, the spray already in the game. Dual light is a close heal of the caster and the one ally within 2 m. That slot is a prototype choice. The confirmed light heal did not say which light slot it occupies, and moving it onto the single cast would replace Douse. Dual heavy places one forward water wall 3.5 m ahead, 4 m wide and 2.5 m tall, for 8 s or 80 durability. Those four numbers are prototype baselines in the F3 Aqua rows. The wall stays where it was placed. A hit is blocked only when the line from attacker to target crosses the face. It is not reflected and it does not leak. A new wall replaces the old one. The embodiment bubble was not built and was not folded into the wall. Walking through the wall is not stopped. Charge costs stay 2, 3, 4, and a dual heavy from 6 to 10. The older 1.5 s / 4 s memory was not applied.

## v7.2 own-power slots (in progress, not merged)

Pyre's basic cast now deals a direct hit and, separately, the heat ladder. The direct-hit numbers 8 and 16 are prototypes: no approved magnitude is in git or the branch archive. Dual light is the Nov 8 medium fireball, a 4.5 m burn of every burnable host. Dual heavy is still pending. The old thermal explosion is a Pyre+Hoarfrost pair and was not copied onto Pyre.

Draw single light pulls light objects and non-heavy actors with the existing well force, and does not pull a 40 kg crate, a frozen body, or static architecture. A direct conduit hit still welds. Single heavy lifts an object at or under the 8 kg light crate and refuses actors. Dual light pulls inside 7 m, then blasts inside 9 m. Dual heavy lifts actors and heavier objects. The 8 kg and 320 kg lines are the yard light crate and the hulk, not new mass rulings. Blast damage and the pull time reuse the existing gravitic numbers. No per-power ultimate cost was added.

Hoarfrost, Volt, and Thrum still have no recovered own-power dual in git or the archive. Their duals stay pending. Dawnlight's four casts are unchanged.

Aqua, from the Framer studies and the Nov 8 direction. Water is not offensive for now. Dual heavy is a forward water wall. Oriid picked that wall over the bubble. The bubble belongs to Aqua embodiment, with a secondary hex layer of impact panels and a gap, and is not the heavy cast. The wall was asked to read as more transparent water, with a magic circle and Elder Futhark runes. Aqua is already #245CDC. A light use is a close heal, not a projectile, an area, or a lock-on. Which of the light slots that heal occupies was not recovered, so Douse is still the solo and neither light slot was reassigned. The Nov 6 note was not a build order. The Nov 8 direction names the wall and does not give its size, distance, aim, duration, cost, durability, or what it blocks, so the wall is not in this build. An offensive wave or cannon is not part of it. The live light and heavy bands stay the current gates. The older 1.5 s / 4 s memory was not applied as a new rule. Charge costs stay 2, 3, 4, and a dual heavy from 6 to 10.

## v7.2 (branch only, not merged, not tagged, not released)

This branch starts at main `1c079d1`, the merge of pull request 5. Build identity is v7.2. Nothing here is merged.

The hand circle hides the centre mark and the inner charge arc, keeps the outer rim, and draws the star once across 3 seconds while that hand's trigger is held. A completed 0.7 s fill does not rewind it. Releasing without a store hides it. A stored charge keeps a full star and dashes it, because the old dashed inner arc stays off. Symbol order and the eight notches are not wired (`show_notches` stays 0). Ground circles stay. LEFT and RIGHT on the power wheel sit outside the power they mark, away from the centre. The power icons are not rotated.

Aimed teleport still looks from the head toward the reticle. The landing is the capsule's feet, not that eye point and not a walk along the ground. A floor hit stands on the surface. Open air and a wall keep their height. A drop line under an air landing is drawn only, and it is hidden when nothing is below. The reach starts at 25 m when the dual-heavy aim begins and extends to 100 m over the same 3 s as the hand star, on its own clock. A 0.7 s fill does not restart it. Beam range stays 80 m. Flash Step stays the 5 m ground dash. The marker art is the ground ring, the air ring, or the blocked cross, from that same result. Anchor items are not in this build.

F1 and the F2 row labelled Debug Godmode are one session preset: god mode, unlimited cast cost, infinite stamina, infinite embodiment, a full magazine, and every existing pair unlocked, in the adult body. Turning it off puts those cheats and the body back. Pairs it unlocked stay unlocked for the session. That set is not written to a save. Parked abilities stay parked. Thrown rocks still consume. Noclip stays off.

A training dummy clears every status it owns when it goes down, and again when it stands back up: burn, chill, freeze and its extra damping, bound freeze, charge, stun, wet, and the particles and tint that those statuses draw. Expire-into residue does not run as part of that clear. A field that touches the dummy after it is back up can apply a new status. Other actors and world fields are left alone.

The F3 tuning panel is inset from every edge of the window. Its toolbar, preset rows, and value rows wrap inside that box, so Capture B, Close, both dropdowns, and the value fields stay on screen at 1280×720 and at 960×540.

Movement, combat, and element fixtures in the test room sit a short walk in front of the setup pad. The teleport stakes stay 25 m, 50 m, and 100 m from that pad. The floor marks at 25/50/100 m from the origin are unchanged, and the kiosk is unchanged.

Title and pause TEST GROUNDS open the enclosed 300 m room (floor, walls, ceiling, setup pad, area kiosk). The area panel sits outside the spawn envelope. One configuration is active at a time: empty, movement, combat, one of the seven powers, or teleport range. Density Lab, Narrative Stage, and hot/cold/wet/wind stay unavailable. The automated suite still loads the original yard fixtures so the older position checks keep working. The 40 m Muster Yard remains only behind the F2 Debug Room entry, not behind TEST GROUNDS.

Charge accounting is live beside the old cast timer: 0.7 s fills, shared bank of 8, one live slot per hand, partial fill discarded, 6 s hold, 5 s drain. A full bank does not force a heavy cast. Single-hand light costs 2, single-hand heavy 3, dual light 4. Dual heavy accepts a test parameter from 6 to 10 and does not spend it. The per-power table is not approved, so no ultimate was given that cost.

Open, and not invented: which charges a cast spends (live versus bank), what happens when the store cannot pay, whether the live slot drains, whether a stance change keeps the store, and what time still separates a light cast from a heavy one. The 1.5 s / 3 s gates are still the cast bands.

Approved circle structure is in the hand seal. No new charge bars.

Still a review proposal, not built: one full star per 0.7 second fill, the same rune repeated at each point, and eight outer notches for the shared store. Symbol identity, order, count, and how a fill drives the trace are open. Five symbols are not assumed from the old 0–4 state art.

The named category costs are constants. Casts do not spend them yet. The per-power ultimate table is not approved. The v7.1 cast timers (1.5 / 3 / 4 seconds, 5 second store, 4 second drain) still decide light, heavy, Flash Step, and aimed teleport.

Controls can be rebound from the same table the prompts read. Pause / back cannot be removed. An unreadable bindings file keeps the defaults and says so. An unnamed or XInput pad is Generic, not Xbox. Glyph override is art only. Stance is Normal or Combat from the Controls tab, with no pad button. Combat does not swing. A disconnected pad must sit neutral before the next pad press counts. A stance change does not yet drop or keep the new store; that choice is open. No full combat roster and no invented ultimates.

Already done on v7.1, not repeated here: the git history matrix for the seven powers, and the mixed-hand Dawnlight self-dual proof (either hand, light and heavy solos, Flash Step, aimed teleport, restore on exit). Still unanswered, and still not wired: whether Volt's Chain lightning and Lightning Strike become duals with any partner; whether Aqua heal-touch, wall, or bubble replace Douse, and in which slots; and which partner a family sync requires. Douse stays.

## v7.1 playtest patch (on main `1f7ce39`)

Pull request 4 merged this patch. It is not a tag and not a release.

Playtest fixes in this build: Dawnlight beam uses the existing burst, arc, ring, and impact seal; spell aim and the teleport preview start at the head and still meet the reticle, while the landing stays a feet-height capsule check; aimed teleport follows that landing instead of a surface magnet or an off-reticle lock; Flash Step travel is capped by `cast.flash_step_max` (default 5 m, not a teleport cap); a destination marker shows that same landing while a Dawnlight heavy dual is aimed (ring, cross, or smaller broken ring); the recognition-window release fires the hand that is still held; F2 can draw sight lines and they default off. Those lines read the AI's last sight result. They do not decide it.

D-pad left cycles the left hand and D-pad right cycles the right hand. D-pad down still swaps the hands and reverses that cycle. D-pad up installs a spare magazine, the same reload Use already performs, and does not pick up or bank a charge. Cycling is refused while embodied so it cannot switch the power that is allowed to cast.

R1 banks a full single (either trigger, held to 3s) or a full dual. The store stays whole for 5s, then the charge drains over `cast.ramiri_drain_seconds` (default 4s, provisional). While it is stored and the trigger is up, that hand's circle and the floor ring stay visible and the arc is dashed. A live focus is a solid arc with the focus stave. Drain fades the dashed arc. Empty hides it. "Charge stored", "Charge cleared", and "Charge drained" are brief status lines. Holding R1 does not restart the 5s clock. A short charge still clears. R1+Triangle does not bank or cancel a live charge.

Embodiment equips the embodied power on both hands for the duration. The slots, hand circles, and floor ring match that power, and both triggers cast it, including a self-dual. The pair from before entry is restored on exit, without firing. A store is cleared on enter and exit. Changing the primary power with the wheel still retargets the buff, and both hands follow the new power. D-pad cycling while embodied is refused.

A single charging hand's floor ring is that hand's power. It is not the other hand's color. When both hands charge, the larger ring is the hand that started first, and the smaller ring is the other hand. That order is not pinned to the left hand. If both started on the same frame, the left ring is still the drawing slot until that tie is decided.

The power wheel draws a LEFT badge and a RIGHT badge on the powers those hands have. They are not the hover wedge. If both hands have the same power, both words stay on that wedge, apart from each other. D-pad left cycles the left hand and D-pad right the right hand while the wheel is open, one step per press. It does not move the hover, cast, or install a magazine. While embodied, that D-pad does not put a different power on one hand. A trigger pick still retargets the buff, and both hands follow it.

## Historical four-slot audit

The remote history starts at `b19ca1f` (v6.2.5 initial import). There is no older commit on `origin`. Everything below is in that import and still present at `93f9339`, the last commit before the v7 router (`4455915`).

The pre-v7 router did not have own-power duals. A dual was two different powers. `HeldSyncs` exists only for Dawnlight+Volt and picks the effect from the hand that stays held. Every other pair uses `FamilySyncs` (same family) or `CrossReactions` / `AquaReactions` (one light effect, and a heavy that is that same effect marked placeholder ×1.5). `ReactionName` says two hands on the same power are "same power twice - one cast". That does not become a self-dual.

Solo light for the six non-Dawnlight powers is the one cast ability. Solo heavy is not a second move. v5.1 charge scaling (tap potency 0.5 to full 1.25, README at `b19ca1f`) makes the same cast stronger. That is what the heavy band does now, and the cast says a distinct heavy is not approved. Confidence high. Not changed.

| Power | Solo light | Solo heavy | Dual light proposal | Dual heavy proposal | Confidence |
|---|---|---|---|---|---|
| Hoarfrost | Frost `ice_frost`, `b19ca1f` | Same Frost, charge-scaled. No second method. | Not the family sync. Mist cloud is Hoarfrost+Pyre (`FamilySyncs` pair A, light), and only when those two powers are the pair. | Thermal explosion is that same pair's heavy, not a Hoarfrost-only move. | Solo high. Dual: do not wire. |
| Pyre | Ignite `fire_ignite`, `b19ca1f` | Same Ignite, charge-scaled. | Same pair as Hoarfrost. Owning it as a Pyre dual would fire it with any partner. The old router did not. | Same, Thermal explosion. | Solo high. Dual: do not wire. |
| Volt | Shock `elec_shock`, `b19ca1f` | Same Shock, charge-scaled. `elec_load` is parked in the ability table (`UnlockedAtStart` false). | `HeldSyncs` light, Volt held, partner Dawnlight only: Chain lightning. | `HeldSyncs` heavy, same pair: Lightning Strike. | Solo high. Dual is a real held-power move but only with Dawnlight. See question 1. |
| Draw | Well `grav_well`, `b19ca1f` | Same Well, charge-scaled. | Family pair with Thrum, light: Recoil burst. | That pair's heavy: Gravity collapse. | Solo high. Dual: do not wire. |
| Thrum | Repel `res_repel`, `b19ca1f` | Same Repel, charge-scaled. `res_weld_prop` is parked. | Same family pair, light side is Recoil burst when Draw is the partner. | Gravity collapse, same limit. | Solo high. Dual: do not wire. |
| Aqua | Douse `aqua_douse`, spray, `b19ca1f` README and `PolarityCasterAqua.Douse` | Same Douse, charge-scaled. No second cast. Tide is an embodied placeholder, not a cast slot. | The six `AquaReactions` (Steam Veil, Black Ice, Conductive Surge, Prism Mist, Maelstrom, Breaker Wave) are each a different partner. None is an Aqua-only dual. | Those entries have no distinct heavy. `SyncFor` marks the heavy as the light effect ×1.5 and `PlaceholderHeavy`. | Solo high for what is in git. Dual: do not wire. See question 2. |
| Dawnlight | Not in this table. v7 already replaced Mend with the beam. Mend remains in data. | Charged beam is the v7 heavy, not a historical Mend heavy. | Flash Step is the v7 name for the held-Dawnlight light sync (historical name Lightstep, `HeldSyncs`, partner Volt). | Aimed teleport is the v7 name for Radiant step, same row, heavy. | Already the approved v7 map. |

Dawnlight attack look, compared rather than claimed as restored. At `93f9339` the Dawnlight cast is `Mend`: a heal ring (`PolarityFx.Ring` at the heal radius), an arc only if an ally is healed, and `HealFx` (pulse, particles, light). There is no beam. `4455915` added `DawnBeam`: a short streak, an impact seal, and a small burst on the heavy. `114dd96` added an arc, bursts, a pulse, particles, a light, a ring, and on the heavy a split disc. Those calls are the same `PolarityFx` helpers Mend, Shock, and the thermal blast already used. They are not Mend's heal, not Mend's reveal flare, and not a recovered beam asset. The streak is new. Calling that a restored old attack would be wrong. The old attack was a heal, and that heal was not approved as a fifth Dawnlight cast.

Questions, not wired:

1. Volt's Chain lightning and Lightning Strike are the only non-Dawnlight held-power duals in git, and only with Dawnlight as the other hand. Should those become Volt's dual light and dual heavy with any partner, or stay pair-specific and therefore off this router?
2. Aqua heal-touch, wall, and bubble do not appear in any commit, method, ability row, or README from `b19ca1f` through `93f9339`. The only Aqua cast in that history is the spray, Douse. Tide is an embodied placeholder. Was heal-touch / wall / bubble ever built, or only remembered? If it should replace the spray, which of the four slots does each one occupy, and is the spray retired? Until that is answered, Douse stays the solo and the spray is not treated as a second restored move.
3. For Hoarfrost, Pyre, Draw, and Thrum, the old light/heavy difference is the family partner, not the power alone. Which partner, if any, should a self-dual or a still-held dual use? Wiring Mist cloud, Thermal explosion, Recoil burst, or Gravity collapse onto an own-power slot would fire them without that partner.

Charge model, resolved enough to record and still not implemented. Use 70% only. There is no extra 15% shortening. The old 8 second dual pool times 70%, divided by 8, is 0.7 seconds per charge. Each hand fills on its own clock. A completed fill stores itself. The pool is 8 shared stored charges plus 1 live charge on each hand (8+1+1). One hand can fill 8 stored and its own live charge. Releasing mid-fill discards the partial. A stored charge holds for 6 seconds, then drains over 5. Approved costs, not yet applied: single-hand light 2, single-hand heavy 3, dual-hand light 4, dual-hand heavy / ultimate 6 to 10 depending on the power. Still open: the exact ultimate cost of each power, and how today's light and heavy selection moves onto those costs. The live build is still one continuous focus: light at or under 1.5s, single cap 3s, dual cap 4s per hand, dual heavy when the pool passes 3s, bank at a full cap, 5s whole, then drain over 4s. Taking the number off the hand circle is v7.2 work with Framer, not this patch.

Not claimed: a physical controller, Windows, or that the sight lines prove AI behavior.

## v7.0 candidate (not shipped, not tagged)

Live cast path is per-hand focus. The power on the hand that stays held picks the effect. Dawnlight is the only power with four approved casts: light beam (single, at or under 1.5s), charged beam plus a small impact burst (single, over 1.5s, cap 3s), Flash Step (dual, pooled seconds at or under 3), aimed teleport (dual, pooled seconds over 3, cap 4s). After the teleport, about 0.5s of air, then hover only while Dawnlight's own trigger stays down. Other powers keep their existing solo cast; a distinct heavy is pending and labeled as such. Their duals are Pending: no spend, no old pair reaction. Mend's heal number stays in data and is not a fifth Dawnlight cast. Historical FamilySyncs / CrossReactions / AquaReactions stay as tables only.

Charge is still seconds on each hand. The discrete-pip model is recorded under v7.1 and is not in this build. The only charge picture is that hand's existing world magic circle (RuneSeal): v3 state 0–4 inside the circle, charge on the circle's outer ring. There is no screen-space rune widget, and the pip request does not add one. Idle seals stay hidden. The pre-v7 floor seals (ChargeSeal / SecondaryChargeSeal) keep their original size, color, and glyph art. They are concentric on the player: no sideways offset. One charging hand owns the only ring, in that hand's color. When both charge, the larger ring is the hand that started first. If both started together, the larger ring is the left hand's color. That is only a drawing slot. It is not a primary-hand rule, and equal-start order is not settled. Their additive brightness follows the charge: one hand uses its own seconds over 3s, both hands use the pooled seconds over 8s. The ease is t², a prototype readability curve, not a canon shape. A stored full dual keeps both rings up, centered on the player, while the focus is down. The Ramiri charge stays whole for 5 seconds. It then drains to zero over `cast.ramiri_drain_seconds` (default 4s). That duration is provisional playtest tuning, not a user-approved curve. The charge itself decays. It is not an energy or magazine cost, and it does not cast or deal damage. The floor rings fade with whatever pool is left. Resuming uses the seconds still stored, not a refill to full. Impact seals stamped on a hit are unchanged. The hand circles stay out to the sides. Hand circles sit out to the side and slightly forward of the body, large enough that the stave clears the silhouette from the player camera. The glyph band is the existing Elder Futhark atlas (the polarity's internal name). It was not replaced.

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
- **Controller menus (v7.1):** PlayStation Cross / Xbox **A** = confirm; Circle / Xbox **B** = back (`PadMap.MenuConfirm` / `MenuBack`; remaps `ui_accept` / `ui_cancel`). Cross is the south button, not Xbox X (that stays Square / delete). Jump stays Cross / A. Dodge stays Circle / B. Applies to Pause, Settings, Skills, Save slots, Difficulty picker, and any Control using ui_accept/cancel.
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

