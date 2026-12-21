#!/usr/bin/env python3
"""Ranked list of decisions Oriid still owes. Writes plan/Decisions_owed_by_Oriid_v1_OPTION.md
and plan/decisions_owed_v1.csv, mirrors to /mnt/project-files/v9-plan/. Statuses are as of
12/02/2026 and must be verified before asking."""
import csv, re, os, shutil, sys
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MIRROR = "/mnt/project-files/v9-plan"

# id, tier, decision, blocks, who waits, my default (a guess), fallback if no answer, source
D = [
# ---- Tier A: blocks the next milestones
("A1","A","Cut the four parked power leftovers (Load, Shroud, Careless flare, Weld prop) and move Mend to Aqua?",
 "M3 power freeze: the power table, tooltips and the codex cannot be locked","Game thread; powers data",
 "Yes, cut all four and move Mend to Aqua (Aqua is the healing power in the wheel)",
 "Leave them hidden and unlisted; do not ship them in the slice",
 "systems/Powers_depth_review_v2_OPTION.md (Needs Oriid)"),
("A2","A","Should affinity ranks unlock heavy variations (rank II) and finishers (rank III)?",
 "M3: affinity progression, finisher slots and the upgrade-pick replacement","Game thread; Moddz (paper)",
 "Yes: rank I sync strike (built), rank II heavy variation, rank III finisher",
 "Keep rank I only for the slice; add the ladder after the slice",
 "systems/Powers_depth_review_v2_OPTION.md; plan/v9_full_build_plan_2026-12-02.md Q9"),
("A3","A","Remove the stamina and block-stamina code now, or leave it until GW's pass? (11/30 decision was to drop it.)",
 "M3 combat tuning; every fight number assumes one or the other","Game thread; GW",
 "Remove now from the player's rules; keep sprint and dodge costs until tuned",
 "Leave sprint and dodge costs; ask GW to schedule the removal",
 "plan/v9_full_build_plan_2026-12-02.md section 5, item 4 (C11)"),
("A4","A","Rebase the plaza on Oriid's 3D Ring and Citadel build?",
 "M4 city: which plaza geometry every district is built against","Game thread; art and city viewer",
 "Yes, if Oriid's build is the one meant to ship",
 "Keep the current plaza and port Oriid's layout later (rework cost grows)",
 "plan/v9_full_build_plan_2026-12-02.md section 5, item 8 (Q8)"),
("A5","A","Who plays the slice, and when? (Names, dates, and what each tester should report.)",
 "Slice sign-off: the playtest script is written and nobody is assigned","Coordinator; game thread",
 "Two to four friends, one session each, on the Slice playtest script",
 "Oriid plays it alone and notes the first three problems",
 "plan/v9_playtest_plan_v1_OPTION.md; plan/Slice_playtest_script_v1_OPTION.md"),
("A6","A","May the game thread push the game build to GitHub (held draft branch only)?",
 "Backup and review: nothing is online, and the cloud container is reclaimed when idle","Game thread; GW; every thread that reads the build",
 "Yes, to a held draft branch only; main and the open PRs stay untouched",
 "Stay local and export a patch bundle to the vault each day",
 "plan/game_build_pickup_v1.md; plan/v9_roadmap_v1_OPTION.md (What waits on Oriid)"),
("A7","A","One sentence to settle the Hoarfrost gate (what it asks of the player).",
 "M5: Hoarfrost labyrinth interior text and the gate's tell","Story thread",
 "I will draft three one-sentence options on a card for Oriid to tap",
 "Use the current draft sentence and mark it DRAFT",
 "story/Open_questions_v1_OPTION.md"),
("A8","A","World map corrections (the points Oriid marked wrong on the world map).",
 "M6: open-world directions, region travel and Act 3 routing","Story thread; city viewer",
 "Oriid lists the corrections once; I apply them and rerun the map checks",
 "Hold M6 directions; keep the current map as DRAFT",
 "plan/v9_roadmap_v1_OPTION.md (What waits on Oriid)"),
("A9","A","Ocean version: coast near (harbour 750 m south of the wall) or coast far (port town about 2.6 km down the river)?",
 "M6: south region layout, the Drowned Bell chain and any later sea content","Story thread; game thread",
 "Coast near (the sea fills the south view and a harbour quarter stays walkable)",
 "Build coast near; changing later touches only the south block-out",
 "systems/Raiders_map_edge_travel_v1_OPTION.md"),
("A10","A","Which companion ships in v9.0, and in what order do the rest follow?",
 "M7 companions: scope, voice budget and the co-op kit list","Game thread; Luna; coordinator",
 "Kaelin first (already in the slice), the rest in the order Oriid names",
 "Ship Kaelin only; the others arrive in the first update",
 "plan/v9_full_build_plan_2026-12-02.md section 5, item 5 (Q5)"),
# ---- Tier B: later production
("B1","B","Priest names: Set A, Set B or a mix, and the slot pairing.",
 "M8: the six priest hunts, journal titles and the Act 4 cards","Luna; story thread",
 "Set A (it is what the vault already uses)","Keep Set A as DRAFT",
 "story/Luna_review_pack_v1_OPTION.md"),
("B2","B","Wade's title.","M8 dialogue and the Festival speech tags","Luna","Marshal (Luna's recommendation)","Marshal, DRAFT","plan/v9_full_build_plan_2026-12-02.md section 5, item 2"),
("B3","B","The Cult's one-word answer in the Festival speech.",
 "The Prologue speech text and its audio cue","Luna","Wake (already in the speech data; Kept was my first guess)","Wake, DRAFT","story/Festival_cult_speech_beat_sheet_v0_OPTION.md"),
("B4","B","Co-op open items: guest priest kill or spare, guest romance, and which kits are channelers.",
 "M7 co-op polish","Luna (romance); GW (kits); game thread","Guest has no kill-or-spare prompt; no guest romance; two channeler kits and the rest weapon kits",
 "Same as the recommendation","systems/Coop_and_split_screen_v1_OPTION.md"),
("B5","B","Wade's evil save as a third road.","M8 act 4 branching","Luna; story thread","Hold: do not build until the two main roads are playable","Hold","story/Open_questions_v1_OPTION.md"),
("B6","B","What the Awakening grants beyond \"you can channel\".","M8 acts 3 to 5 text and the ability table","Story thread; Luna","Keep \"you can channel\" in anything public and the slice","Same as the recommendation","story/Open_questions_v1_OPTION.md"),
("B7","B","Moon seal against the city core wording (LH-Q9).","M8 act 4 and the ending cards","Luna","Keep both vague as v9.0 does","Same","plan/v9_full_build_plan_2026-12-02.md section 5, item 7"),
("B8","B","Are the Honor and Mercy tells visible to the player?","M5 trials and the HUD","Story thread; game thread","No: it keeps the no-score pillar intact","Hidden","story/Open_questions_v1_OPTION.md"),
("B9","B","How much personality does a mindless hybrid keep?","M6 enemy barks and ecology text","Story thread","None: sounds and body only","None","story/Open_questions_v1_OPTION.md"),
("B10","B","Rename the \"Lamp Cellars\"?","The Pyre labyrinth title in the journal, map tooltips and codex","Story thread; city viewer","Keep the name unless Oriid has a better one","Keep","story/Open_questions_v1_OPTION.md"),
("B11","B","May a priest speak in a live fight while Wade stays silent?","M6 and M8 combat barks","Story thread","Priests may speak; Wade and the rank do not","Same","plan/v9_full_build_plan_2026-12-02.md section 9, item 13"),
# ---- Tier C: business and release
("C1","C","How the game is made, and how non-human roles are credited (the wording).",
 "Steam page, press kit, credits screen and the pitch deck; Steam asks for disclosure of generated content players consume","Everyone who writes public text",
 "Oriid writes the sentence; I will drop it into every document that has a placeholder",
 "Leave the placeholder and publish nothing public","release/Press_kit_and_FAQ_v1_OPTION.md; plan/Credits_and_roles_plan_v1_OPTION.md"),
("C2","C","Title, logo and accounts.","Store page, press kit, trailer and every [TITLE] placeholder","Coordinator","A shortlist of three on a card","Keep Project Ramiris as the working name","release/Press_kit_and_FAQ_v1_OPTION.md"),
("C3","C","Team, budget, price, release window and platforms beyond PC and Steam Deck.","The pitch deck (slide 12), the Steam page and any funder talk","Coordinator","Oriid fills the placeholders","Placeholders stay","release/Pitch_deck_outline_v1_OPTION.md"),
("C4","C","Voice scope: none, temporary synthetic voice, or recorded cast; and the pronunciation confirmations.",
 "The slice build and the audition plan; a licence check is needed before any synthetic voice ships","Story thread; audio",
 "Temporary synthetic voice for the slice only, labelled as temporary, and recorded lead roles later",
 "Text only with the music and sound","voice/README.md; story/TTS_placeholder_plan_v1_OPTION.md; voice/pronunciation_DRAFT.csv"),
("C5","C","Which languages after English?","Localization pack start","Coordinator","English first; pick two more after the slice","English only","release/Localization_readiness_v1_OPTION.md"),
("C6","C","Romance limit: fade to black at most?","The content sheet and the Steam page text","Luna","Fade to black","Fade to black","release/Content_rating_sheet_v1_OPTION.md"),
("C7","C","Soften the Prologue's child-in-danger scenes?","The content sheet; rating boards","Story thread","Keep as written; it is the story's engine","Keep","release/Content_rating_sheet_v1_OPTION.md"),
("C8","C","Which rating boards to apply to, and publish the content sheet with or before post 10?","Store page and the social calendar","Coordinator","The boards Steam asks for first; publish the sheet before post 10","Hold post 10","release/Devlog_and_social_calendar_v1_OPTION.md"),
("C9","C","Native online co-op, or keep Steam Remote Play Together only?","Co-op scope and the Steam page","Game thread","Remote Play only for v9.0","Remote Play only","systems/Coop_and_split_screen_v1_OPTION.md"),
("C10","C","Aim for Steam Deck Verified?","Late polish and accessibility pass","Game thread","Yes, after the slice","Playable on Deck without the Verified badge","release/Press_kit_and_FAQ_v1_OPTION.md"),
("C11","C","Post-launch roadmap: wanted at all, free or paid, and the order; and Luna's confirmation that the Drowned Legion was the King's fleet.",
 "Nothing today; expansions wait on v9.0","Coordinator; Luna","Wanted, order Seventh Life, Drowned Fleet, Deep Valley; the first free, the other two paid","No announcement","plan/Post_launch_roadmap_v1_OPTION.md"),
]

# Triage at 12/03 00:07Z (coordinator relay): minor and technical calls are decided by the thread and noted; game-thread items asked; majors go to Oriid as cards, one at a time.
ST={
 "A1":("Card to Oriid","Card 1 posted 12/03"),
 "A2":("Card to Oriid","Card 2, queued after card 1"),
 "A3":("Asked game thread","Default stands unless the game thread objects"),
 "A4":("Asked game thread","Default stands unless the game thread objects"),
 "A5":("Asked game thread","Roster written once the game thread says what it can run"),
 "A6":("Game thread asks Oriid","Standing rule: one card when a build is ready"),
 "A7":("Decided (thread)","Keep the current draft sentence, marked DRAFT; Luna finalises"),
 "A8":("Owed (Oriid's list)","Only Oriid can list the corrections; no card yet"),
 "A9":("Decided (thread)","Coast near; only the south block-out depends on it"),
 "A10":("Card to Oriid","Card 3 candidate, after card 2"),
 "B1":("Decided (thread)","Set A, DRAFT; Luna finalises"),
 "B2":("Decided (thread)","Marshal, DRAFT; Luna finalises"),
 "B3":("Decided (thread)","Wake, as the speech data already has it; Luna finalises"),
 "B4":("Decided (thread)","Defaults as listed, DRAFT; Luna and GW confirm"),
 "B5":("Decided (thread)","Hold"),
 "B6":("Decided (thread)","Keep \"you can channel\" in anything public"),
 "B7":("Decided (thread)","Keep both vague"),
 "B8":("Decided (thread)","Hidden, per the no-score pillar"),
 "B9":("Decided (thread)","Sounds and body only"),
 "B10":("Decided (thread)","Keep the name"),
 "B11":("Decided (thread)","Priests may speak; Wade and the rank do not"),
 "C1":("Owed (Oriid's facts)","Wording is Oriid's; needed before anything goes public"),
 "C2":("Owed (Oriid's facts)","Needed before the Steam page"),
 "C3":("Owed (Oriid's facts)","Needed before any funder talk"),
 "C4":("Decided for the slice","Temporary voice for the slice only; shipping and licences stay owed"),
 "C5":("Decided (thread)","English first; other languages after the slice"),
 "C6":("Decided (thread)","Fade to black, DRAFT; Luna confirms"),
 "C7":("Decided (thread)","Keep as written"),
 "C8":("Later","Needed before post 10"),
 "C9":("Decided (thread)","Remote Play Together only for v9.0"),
 "C10":("Decided (thread)","Aim for it after the slice"),
 "C11":("Later","Nothing waits on it before v9.0"),
}
assert set(ST)=={r[0] for r in D}
def lint():
    BAD = re.compile(r",\s+not\s+\w+|not\s+\w+,\s+but|\bcombo\b|silver hair", re.I)
    for r in D:
        assert len(r) == 8, r[0]
        for c in r: assert not BAD.search(c), (r[0], c)
    ids = [r[0] for r in D]; assert len(ids) == len(set(ids))
def main():
    lint()
    tiers = {"A":"Tier A: blocks the next milestones (ranked)","B":"Tier B: later production","C":"Tier C: business and release"}
    L = []
    L.append("POSITION Decisions owed by Oriid v1 (Claude): OPTION, paper only. Every open question I could find, ranked by what blocks production first. Statuses are as of 12/02/2026 and several may have been answered since, so verify before asking. Nothing here is a decision; every default is my guess, never an approval.\n")
    L.append("# Decisions owed by Oriid v1 (DRAFT)\n")
    L.append("Claude · 2026-12-02. CSV copy: `Claude/plan/decisions_owed_v1.csv`. How to read it: **Blocks** says what stops without the answer; **Status** is who has it now; **Default** is my recommendation; **Fallback** is what the team does if no answer comes.\n")
    L.append("## Already answered on 12/02 (do not re-ask)\n")
    L.append("Home base is both, shelter first. The a5 choice is replaced by endings at places. Finisher slots, virtue tracking and the ending gate are decided. The Celestial is ended for good on Ascension. Cassius is irredeemable. Overtime loss is wired into the District Price. Total power is Field Grammar. The Pyre builder is the First King.\n")
    L.append("## Triage (12/03, coordinator's rule)\n")
    L.append("Minor and technical calls are decided by the thread and noted in the Status column. Items for the game thread were sent to it. Oriid gets only the major ones, as at most three cards, one at a time: **A1** parked powers (card 1 posted), **A2** the affinity ladder (card 2), **A10** which companions ship in v9.0 (card 3). Everything else marked Decided stands until Oriid or Luna says otherwise; none of it is an approval. What stays owed to Oriid outside cards are his own facts: title, team, budget, price, date, how the game is made, and the world map corrections.\n")
    for t in "ABC":
        L.append(f"## {tiers[t]}\n")
        L.append("| # | Decision | Status | Blocks | Who waits | Default (my guess) | Fallback | Source |")
        L.append("|---|---|---|---|---|---|---|---|")
        for r in D:
            if r[1]==t:
                L.append("| " + " | ".join([r[0], r[2], ST[r[0]][0]+": "+ST[r[0]][1], r[3], r[4], r[5], r[6], f"`Claude/{r[7]}`" if not r[7].startswith("Team") else f"`{r[7]}`"]) + " |")
        L.append("")
    L.append("## Housekeeping\n")
    L.append("- `Projects/Project Ramiris/logs/ramiris-open-questions-for-oriid.md` is about 2,300 lines and mostly superseded. Duke should re-triage it into this list, closing what the 11/24 and 12/02 answers settled. I did not edit it.\n- Every item above came from a vault file. If a decision is not here, it was not on paper.\n- Questions reach Oriid through Duke's nightly batch (`AGENTS.md` §6) or as cards in the project chat, a few at a time.\n")
    md = "\n".join(L)
    open(os.path.join(ROOT,"plan/Decisions_owed_by_Oriid_v1_OPTION.md"),"w").write(md)
    with open(os.path.join(ROOT,"plan/decisions_owed_v1.csv"),"w",newline="") as f:
        w = csv.writer(f); w.writerow(["id","tier","decision","blocks","who_waits","default_guess","fallback","source","status","status_note"])
        for r in D: w.writerow(list(r)+list(ST[r[0]]))
    print("decisions:", len(D))
main()
