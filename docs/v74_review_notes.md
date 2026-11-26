# v7.4 review notes

GW suggestions only. None of these are Oriid's decisions, and none of them are implemented by this note.

## Best possible fixes

These are the robust versions. The reset cleanup on this branch is the small version of the cast-lifetime idea. The rest are suggestions only.

- **Reset leaves a live cast.** Reset World and Reset Player now drop shoulder metal and free nukes, domes, shields, walls, shots, and aim jets. The long-term fix is one cast registry: every projectile, dome, wave, jet, and captured prop registers, and reset, death, and scene change call one Clear. Value: a new power cannot forget to clean itself up. Effort: M.

- **Hand swap while charging is ignored.** `CyclePair` returns false for the whole charge, with no feedback. Once Oriid picks a rule, either cancel the charge and then swap, or keep the seconds and say so on the HUD. A silent no is the part that feels broken. Value: the pad does what the player just asked. Effort: S after the rule is chosen.

- **Both reads 50% when one hand is full.** Both is the average of the two bars, and that is what the tests lock in. A "single hand" readout, or hiding Both until the second trigger is down, would stop a playtest from reading a finished charge as a half dual. Value: the HUD matches the cast that is about to fire. Effort: S. Needs Oriid, because the average is specified.

- **Menus and the charge.** Opening F2, Settings, pause, or the manager aborts the charge every frame, and the triggers stay swallowed until they come up, so the cast does not fire on the way out. World effects that already spawned used to keep running. The durable fix is one input-context stack: gameplay, then the top menu, and each layer captures or releases buttons explicitly. Value: Select, triggers, and Circle do one obvious thing, and a held trigger cannot fire as a menu closes. Effort: L.

- **Circle, bar, and fire.** The hand star now follows that hand's charge, and the thrower waits for a full bar and a single-hand hold. Those are patches on separate clocks. One timeline per hand (seconds, cap, and "may fire") should drive the HUD bars, the seal shader, the floor ring, and the resolver together. Value: the "fires before the circle" class of bug stops coming back. Effort: L.

- **Aim from an offset hand.** Volume duals and the thrower now use the reticle point, and the rail stops on static geometry. The long-term fix is one aim function: camera hit point as the target, hand only as the visual start, and static clipping on that one segment. Value: a new projectile cannot grow a second ray that hits the floor. Effort: M.

- **Retired Pyre rows still sit in F3.** `pyre.burst_radius` and `pyre.massive_radius` are labeled retired and nothing reads them. Hide or archive them so a tuning pass cannot edit a number the game ignores. The water-wall rows still feed `AquaWall`, which can still absorb a hit, so those stay until that object is retired on purpose. Value: F3 shows the live game. Effort: S. Ask before hiding rows.

- **Conduction is one hop.** A struck metal or wet body shares damage once inside 1.6 m. The neighbor does not pass it on. If a line of metal should keep carrying the shock, the robust version is a short conductivity graph with a hop cap and a visited set, shared by the arc and the beam. Value: puzzles and fights can use a chain without a second shock system. Effort: M. The one-hop rule stays until Oriid says otherwise.

- **Material as data.** Heat and electrical conductivity are now F3 rows, but ignite, expand, magnetic, and flammable are still split across tables. One material record, read by Pyre, Hoarfrost, and Volt, would keep the next element from growing a third table. Value: v7.5 melee and a later VR glove can ask the same object "what are you?" Effort: M.

## Growth ideas

- **Playtest log.** Record the last few seconds of inputs, the cast name, the charge fractions, and the aim point whenever a cast fires, and dump it on F2. Value: the next hardware bug has a repro without guessing. Effort: M.

- **Power juice pass.** A shared hit, charge-complete, and whiff sting (sound, rumble shape, camera tick) so Pyre, Hoarfrost, Aqua, and Volt feel like one game. Value: readability of "it fired" and "it hit." Effort: M.

- **Accessibility.** Remappable actions, subtitle scale, and a colorblind pass on the element colors. The charge circle should not be the only "ready" signal. Value: more people can play, and VR later needs the same hooks. Effort: M.

- **Performance budget.** A counter for live casts, particles, and status hosts, with a warning when a session climbs. Value: long playtests stop dying to leftovers. Effort: S.

- **Windows export in CI.** The suite is headless on Linux. A scheduled Windows export plus a short boot would catch the failures hardware play keeps finding first. Value: fewer "works in the suite" surprises. Effort: L.

- **Content pipeline.** Powers, materials, and F3 defaults already want to live in data. A small checked-in table, generated into the tuning rows, would make balance edits reviewable. Value: faster tuning without hunting constants. Effort: L.

- **Thermal, conduction, and magnetic toys.** A metal bar that slides when hot can also be the thing a Volt arc jumps across, and a magnet can pin it. A wet floor that carries a shock is the same rule as the wet stone test. Value: the systems start making puzzles instead of only combat numbers. Effort: M. This is a suggestion, not a request to build it.

- **v7.5 melee.** The roster (careful, fragile, guard, civilian) is a leash and a reaction, not a fight. The next step is one readable attack, one readable block, and a way to see why a bot did it. Value: melee playtest stops being "they stand there." Effort: L. Needs Oriid's fight spec before anyone builds it.

- **VR later.** Keep actions as verbs (cast left, cast right, look, confirm) instead of "mouse look plus keys." The head-reticle aim is already the right idea for a headset. Value: VR does not require a second input rewrite. Effort: S to keep the rule, L to actually support a headset.
