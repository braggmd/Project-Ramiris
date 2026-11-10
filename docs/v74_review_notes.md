# v7.4 review notes

GW suggestions only. None of these are Oriid's decisions, and none of them are implemented by this note.

## Best possible fixes

- **One cast timeline.** The charge bar, the hand star, the floor circle, and the moment a cast fires are still separate clocks that we keep patching into agreement. A single timeline per hand (seconds, cap, and "may fire") should drive the HUD, the seal shader, and the resolver. Value: the Pyre "fires before the circle" class of bug stops coming back. Effort: L.

- **One input context stack.** Menus, the manager, typing, pause, and tuning each swallow buttons in their own way. A stack (gameplay, then the top menu) would make Select, triggers, and Circle do one obvious thing and would stop a held trigger from firing when a menu closes. Value: input leaks become one place to test. Effort: M.

- **One cast lifetime.** Reset World now drops shoulder metal and frees nukes, domes, shields, walls, and nodes in the `remiris_cast` group. The durable version is that every cast registers with one owner and that owner is cleared by reset, death, and scene change. Value: a new power cannot forget to clean itself up. Effort: M.

- **Aim from the reticle, draw from the hand.** Several casts were fixed one by one after a hand-offset ray hit the floor or a side wall. New projectiles should take the camera hit point as the target and only clip that segment on static geometry. Value: direction bugs stop being per-power. Effort: M.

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
