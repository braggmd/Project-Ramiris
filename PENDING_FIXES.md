# Pending fixes

What is open on `claude/v9-integration`, newest first. Rewritten 12/16; the old held-branch notes (v7.2 to v7.4) are in
`docs/history/PENDING_FIXES_v7_held_branches.md`. The ranked work list and its reasons are in the 12/16 design audit
(vault `Claude/plan/Design_audit_2026-12-16_v1_OPTION.md`). Proposed rule until audit jobs 1 to 10 land: no new talk
files, quests or systems.

## Waiting on Oriid's cards (do not build on these)
- When the player joins the Flame (end of Chapter 1, 2 or 4); the Test and oath sit in Chapter 4 until then.
- True ending cost, fight kit size, co-op shape.

## Open, no card needed
- Open world (audit blocker 1, first pass 12/16): the world level now stands round the plaza from Campaign.Begin
  (Levels/WorldHome.cs, Story/CampaignWorld.cs; `--no-world` = plaza only). Still open: the city between the Ring and
  the districts is thin outside the five high streets; the world's beasts may wander into a plaza fight; world doors to
  labyrinths only print their name round the plaza. Done 12/16: high streets, street fight centres, talks held while
  the campaign talks, a ramped road up the Citadel's hill (RegionKit.CitadelRoad, Dustveil side).
- No winnable fight for about 51 minutes; slice rooms hold no foes (audit blocker 2).
- Powers and foci do chip damage; the fodder bonus covers weapons only (audit blocker 3).
- The crystal magazine may cap casts outside debug (audit blocker 4, needs a play check).
- The finale needs a dev switch for the moon; priests, Cassius and Wade fight as renamed cultists or a Hulk (blocker 5).
- Thralls and Pack Hunters deal 0 damage outside the campaign spawner; main-quest fights ignore their encounter files.
- Labyrinth Echoes: a headless skip passes them by force; in play the player must walk them before the Keeper's hall.

## Done 12/16 (for the record)
- The Kept Word (q_region_rf): seven drafted OPTION scenes (rf_kw_*) and dw_elder / ep_charter close the eight open steps,
  at talk spots per step (tools/gen_talk_spots.py RF_KEPT_WORD). The tunnels fight (s9) is a scene, not a built fight yet.
- Hoarfrost r3: frost makes the rusted grille brittle (hf_r3_gate, a touch breaks it); Hoarfrost breaking the adept's
  Aqua ward plays hf_r3_ward.
- Achievement ci_cards is now "Under Par" (a rooftop run under par); id and store slot kept, the icon still shows cards.
- Rhen's route door is the Azure Shallows (as_door_rhen); his Stormheart door lines play only if he joined earlier.
- Design audit job 13: one City standing per city. Job 17: a Cassius scene in Chapters 1-4, captain duels in Chapters 2-3.
- Labyrinth rumours set in play (volt, aqua, thrum, dawnlight); the tomb's Echo sets its step.
- Priest hunts walk their steps on the Open Board, with the priests' pre-fight lines.
- Household talks are alternatives (q_main_sc_1_09, 1_12, 2_01); Saiya and Wade recruit flags; main quests pay marks;
  cargo runs shelved; the family's parents carried off; shelved games and old meters out of Help and Codex.

## Known test noise in a cloud box
anim, castanim, lefthand fail when art/anim/*.glb are LFS pointers; openai enc_2_01 and the chemistry CPU p99 are
timing flakes in full runs; `dotnet format --verify` fails on about 100 older files.
