# Pending fixes

What is open on `claude/v9-integration`, newest first. Rewritten 12/16; the old held-branch notes (v7.2 to v7.4) are in
`docs/history/PENDING_FIXES_v7_held_branches.md`. The ranked work list and its reasons are in the 12/16 design audit
(vault `Claude/plan/Design_audit_2026-12-16_v1_OPTION.md`). Proposed rule until audit jobs 1 to 10 land: no new talk
files, quests or systems.

## Waiting on Oriid's cards (do not build on these)
- When the player joins the Flame (end of Chapter 1, 2 or 4); the Test and oath sit in Chapter 4 until then.
- True ending cost, fight kit size, one world level, co-op shape.

## Open, no card needed
- New Game never reaches the open world level; story talks play in the plaza diorama (audit blocker 1).
- No winnable fight for about 51 minutes; slice rooms hold no foes (audit blocker 2).
- Powers and foci do chip damage; the fodder bonus covers weapons only (audit blocker 3).
- The crystal magazine may cap casts outside debug (audit blocker 4, needs a play check).
- The finale needs a dev switch for the moon; priests, Cassius and Wade fight as renamed cultists or a Hulk (blocker 5).
- Thralls and Pack Hunters deal 0 damage outside the campaign spawner; main-quest fights ignore their encounter files.
- Rabbit Folk chain (q_region_rf): steps s2, s4-s6, s8-s11 wait on quests nothing sets (quest.rq_rf_N.done).
- Labyrinth Echoes: a headless skip passes them by force; in play the player must walk them before the Keeper's hall.
- Hoarfrost r3: hf_r3_gate and hf_r3_ward wait for a grille object and an adept ward hook.
- Achievement ci_cards ("Win a night at the tavern tables") names a shelved side game.
- Rhen recruits after Stormheart in the route; his door talks (sv_door_rhen, a2_volt_rhen_door) need him in the party first.

## Done 12/16 (for the record)
- Labyrinth rumours set in play (volt, aqua, thrum, dawnlight); the tomb's Echo sets its step.
- Priest hunts walk their steps on the Open Board, with the priests' pre-fight lines.
- Household talks are alternatives (q_main_sc_1_09, 1_12, 2_01); Saiya and Wade recruit flags; main quests pay marks;
  cargo runs shelved; the family's parents carried off; shelved games and old meters out of Help and Codex.

## Known test noise in a cloud box
anim, castanim, lefthand fail when art/anim/*.glb are LFS pointers; openai enc_2_01 and the chemistry CPU p99 are
timing flakes in full runs; `dotnet format --verify` fails on about 100 older files.
