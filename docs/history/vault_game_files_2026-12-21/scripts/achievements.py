# Steam achievements v1 (coordinator relay 22:55Z, 12/02/2026). DRAFT names and text, for Luna to polish.
# Rules: hidden achievements show "Hidden" on Steam until earned, so spoilers stay hidden. The virtue and Heart meters are
# hidden in play, so no achievement names a virtue, a meter or a number on one: they reward deeds (a King's Trial walked,
# a priest spared) and the player never learns a score from them. Triggers are flags or played cutscenes.
# Output: text/achievements.json (player text + trigger) and release/Achievements_v1_OPTION.md.
import json, os
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE)
A = []
def a(id, group, name, desc, when, hidden=False):
    A.append(dict(id=id, group=group, name=name, desc=desc, when=when, hidden=hidden))

# ----- Story (main path; early ones visible, late ones hidden) -----
a("st_equinox","Story","Equinox","Survive the night of the Festival.","quest.main_sc_p_07.done")
a("st_household","Story","Somebody's Child","Find a home after the lockdown, or choose to go without one.","quest.main_sc_1_03.done")
a("st_awaken","Story","The Hand on the Stone","Wake to the First King's gift.","quest.main_sc_1_06.done")
a("st_pyre","Story","First Fire","Clear the first labyrinth.","labyrinth.pyre.cleared")
a("st_open_road","Story","Past the Walls","Leave the city with the whole world open.","cs_2_open_map played")
a("st_spine","Story","Hold the Gate","Stand at the Spine gate when the Beasts come.","quest.main_sc_2_14.done")
a("st_bell","Story","Pull the Lever","Ring the bell.","quest.main_sc_3_13.done", True)
a("st_seal","Story","The Seal Breaks","Live through the night the seal breaks.","cs_4_seal_break played", True)
a("st_door","Story","The Last Door","Reach the door at the end of the King's road.","cs_5_door played", True)
a("st_cassius","Story","Nine Hundred Years Is Enough","End the man who couldn't die.","campaign.cassius.dead", True)
a("st_gate","Story","The Final Gate","Step through the final gate.","cs_5_moon_gate played", True)
a("st_last_word","Story","A Very Small Word","Finish the First King's sentence.","celestial.last_word", True)

# ----- Endings (all hidden) -----
for id,name,desc in [("ascension","Ascension","See the Ascension ending."),("final_king","The Final King","See the Final King ending."),
 ("redemption","Redemption","See the Redemption ending."),("parting","The Parting","See the Parting ending."),("watch","The Watch","See the Watch ending."),
 ("iron","The Iron Seal","See the Iron Seal ending."),("unmaking","The Unmaking","See the Unmaking ending."),("damnation","Damnation","See the Damnation ending."),
 ("saiya","Her Own Road","See Saiya's ending.")]:
    a(f"en_{id}","Endings",name,desc,f"cs_end_{id} played",True)
a("en_all","Endings","Every Way It Ends","See every ending.","all en_* earned",True)
a("en_reborn","Endings","Again, from the Ring","Begin a new life after an ending (New Game+).","NG+ started (ng_wake played)",True)

# ----- Labyrinths and the King's Trials (deeds, never scores) -----
LAB=[("pyre","Pyre"),("hoarfrost","Hoarfrost"),("volt","Volt"),("aqua","Aqua"),("thrum","Thrum"),("dawnlight","Dawnlight"),("draw","Draw")]
for k,n in LAB:
    if k=="pyre": continue
    a(f"lb_{k}","Labyrinths",f"{n} Won",f"Clear the {n} labyrinth.",f"labyrinth.{k}.cleared", k in ("dawnlight","draw"))
a("lb_seven","Labyrinths","Seven Powers","Hold all seven powers.","power.pyre..power.draw all set",True)
a("lb_trial_first","Labyrinths","The Second Door","Walk your first King's Trial.","any labyrinth.<power>.trial")
a("lb_trial_all","Labyrinths","Every Trial Walked","Walk the King's Trial in all seven labyrinths.","all seven labyrinth.<power>.trial",True)
a("lb_own_step","Labyrinths","Your Own Step","Take your own step beneath a King's Trial.","any labyrinth.<power>.own_step")
a("lb_echo_all","Labyrinths","Seven Echoes","Follow the First King's echo through all seven labyrinths.","all seven labyrinth.<power>.echo",True)

# ----- Powers and Embodiment -----
a("pw_surge","Powers","It Spilled","Embody a power for the first time.","emb.first")
a("pw_brim","Powers","Brim","Deepen any Embodiment as far as it goes.","any emb.<element>.depth=brim")
a("pw_two","Powers","A Count of Ten","Hold two Embodiments at once.","Veiled Edge first use (emb_two_at_once played)")
a("pw_ward","Powers","Read the Ward","Break a ward with the power that answers it.","first ward break (combat event)")
a("pw_finisher","Powers","Close In, Strike","Land a finisher after a sync strike.","first finisher (combat event)")
a("pw_grammar","Powers","Fluent","Learn the whole of the Field Grammar.","ending.best_ready",True)

# ----- The Cult and its priests (deeds: killed or spared, both count) -----
for p,n in [("shepherd","the Shepherd"),("reader","the Reader"),("chandler","the Chandler"),("almoner","the Almoner"),("mender","the Mender")]:
    a(f"cu_{p}","The Cult",f"Hunted: {n.split(' ',1)[1]}",f"End the hunt for {n}, however it ends.",f"campaign.priest.dead.{p} or campaign.priest.spared.{p}",True)
a("cu_spared","The Cult","Even Them","Spare a priest of the Cult.","any campaign.priest.spared.<priest>",True)
a("cu_raid_one","The Cult","A Quiet Gully","Wipe out a raider party for good.","any raid.<party>.ended")
a("cu_raid_all","The Cult","The Reach Sleeps","Wipe out every raider party on the Endless Reach.","all raid.<party>.ended (ash_hounds, grey_choir, tallow_men, redcaps, last_tithe)")

# ----- The city -----
a("ci_bell","The City","Ring It","Ring the bell in the children's game.","fest.bell_rung")
a("ci_lender","The City","The Patient Lender","See the Lumen Ring chain to its end.","chain.lender.end")
a("ci_stacks","The City","The Closed Stacks","See the Inkward chain to its end.","chain.stacks.end")
a("ci_king","The City","The King Nobody Sees","See the Old Castle chain to its end.","chain.king.end")
a("ci_home","The City","A Key of Your Own","Own a home.","any home.owned.*")
a("ci_flame","The City","The Back Door","Pass the Veiled Flame's Test.","veiled_flame.test_passed",True)
a("ci_cards","The City","House Always Loses","Win a night at the tavern tables.","first tavern game won (side activities)")

# ----- Exploration and the gaps in the map's edge (hidden) -----
a("ex_regions","Exploration","Every Road Walked","Visit every region on the map.","all region discover flags (systems)")
a("ex_storm","Exploration","Too Close to the Storm","Turn back from the edge storm in time.","edge band entered and left alive (systems)")
a("ex_rabbit","Exploration","Past the Edge of the Map","Find the way into the Rabbit Folk's mountains.","edge.gap.rabbit_folk",True)
a("ex_reef","Exploration","The Drowned Fleet","Follow the bell beyond the reef.","edge.gap.reef",True)
a("ex_pass","Exploration","Where the Road Ends","Climb past the rockfall on the old colony road.","edge.gap.west_pass",True)

# ----- Companions -----
a("co_oath","Companions","Sworn","Earn a companion's oath.","any companion.<id>.oath")
a("co_all_loyal","Companions","Nobody Left Behind","Keep every companion loyal to the end.","all companion.<id>.loyal at the ending",True)

# ----- Co-op -----
a("cp_join","Co-op","Two on the Rooftops","Play with a friend in split screen.","second seat joins (co-op runtime)")
a("cp_revive","Co-op","Up You Get","Bring your partner back on their feet.","first partner revive (co-op)")
a("cp_lab","Co-op","Two Heads, One Maze","Clear a labyrinth together.","labyrinth cleared with two seats active")
a("cp_keeper","Co-op","Back to Back","Beat a Keeper together.","Keeper defeated with two seats active")
a("cp_tether","Co-op","Too Far Apart","Wander far enough apart to be pulled back together.","CoopTether Pull fires")

# ----- Combat (refresh 12/03: the built fight system, weave arts, tells, smith and pickups) -----
a("cb_yard","Combat","Stone Day","Finish Sergeant Holm's lessons in the yard.","combat onboarding yard complete (Holm's watch ends)")
a("cb_deflect","Combat","Turned Aside","Deflect a blow at the last moment.","first deflect (combat event: parry window hit)")
a("cb_deflect_ten","Combat","Nothing Gets Through","Deflect ten blows in one fight without being hit.","10 deflects in one fight, no damage taken (combat event)")
a("cb_perilous","Combat","Read the Red","Get clear of a perilous attack.","first perilous tell avoided (combat event)")
a("cb_guard_break","Combat","Wide Open","Break a foe's guard.","first guard break on a foe (combat event)")
a("cb_weave","Combat","Woven","Land a weave art.","first weave art hit (WeaveArts)")
a("cb_weave_all","Combat","Every Thread","Land a weave art with all seven powers.","weave art hit with each power (pyre, hoarfrost, volt, aqua, thrum, draw, dawnlight)",True)
a("cb_finisher_weave","Combat","Woven Shut","Finish a foe with a weave art.","finisher where the last step is a weave art (WeaveArts finisher)")
a("cb_warden","Combat","Cinders Out","Beat the Cinder Warden without letting its fire touch you twice.","Cinder Warden defeated, at most one fire hit taken")
a("cb_linesman","Combat","Six Posts Dark","Beat the Linesman by putting out all six posts.","Linesman finisher (all six posts dark)",True)
a("cb_bride","Combat","Thaw","Beat the Rime Bride.","Rime Bride defeated",True)
a("cb_hands","Combat","Two Hands, Two Minds","Hold a different power in each hand and land their reaction.","first cross reaction from two hands")
a("cb_twin","Combat","Twice Over","Cast the same power from both hands.","first Twin-Cast")
a("cb_smith","Combat","Honed","Have a smith raise a weapon's grade.","first Smith upgrade")
a("cb_storied","Combat","Storied","Have a weapon raised as far as it will go.","any weapon at grade 5 (Storied)",True)
# ----- Elements (world chemistry) -----
a("el_steam","Elements","Lost in the Steam","Hide in steam you made yourself.","first Steam Veil, or steam made by Pyre on water, with the player inside it")
a("el_conduct","Elements","The Whole Pool","Shock a pool with three foes standing in it.","Volt into a connected water body hits 3 or more foes")
a("el_metal","Elements","Mind the Railing","Send a shock along metal into a foe.","a foe charged through a Metal surface or catwalk (conduction)")
a("el_shatter","Elements","Glass Jaw","Shatter a frozen foe.","first frozen shatter on a foe (combat event)")
a("el_brittle","Elements","Cold Iron","Shatter metal made brittle by cold.","a Brittle metal piece breaks")
a("el_wildfire","Elements","Dry Season","Start a grass fire that catches a foe.","fire spread from a player cast reaches a foe")
a("el_black_ice","Elements","Black Ice","Knock three foes down on ice you made.","3 foes knocked down on player-made ice in one fight")
a("el_sludge","Elements","Wash It Clean","Wash sludge away for good with clean water.","first Sludge cell turned to clean water by Aqua")
a("el_flash","Elements","Oil and Spark","Set a pitch-soaked foe alight.","first pitch flash on a foe")
a("el_glyphs","Elements","Old Words","Light hidden marks on ancient stone with Dawnlight.","first glyph revealed by Light")
a("el_grammar_ten","Elements","Field Grammar","Write ten reactions into your Field Notes.","10 Field Grammar entries seen (codex)")
a("el_rain","Elements","Rain on the Reach","Shock a foe across open ground in the rain.","Volt chain over wet outdoor ground during rain")
# ----- The wild (pickups and hunts) -----
a("wd_forage","The Wild","Off the Land","Eat something you found on the road.","first forage heal eaten")
a("wd_trophy","The Wild","On the Wall","Set a hunt trophy on a shelf at home.","first trophy shelved (home)")
a("wd_drake","The Wild","Crest of the Coast","Take the Azure Drake's crest.","trophy_azure_drake picked up",True)
a("wd_thunderhoof","The Wild","Storm Bull","Take the Thunderhoof's horn.","trophy_thunderhoof picked up",True)
# --- checks ---
for x in A:
    for bad in ("combo","posture","favor","color"):
        assert bad not in (x["name"]+x["desc"]).lower()
assert len({x["id"] for x in A}) == len(A)
os.makedirs(os.path.join(HERE,"text"), exist_ok=True)
with open(os.path.join(HERE,"text","achievements.json"),"w") as f:
    f.write("{\n  // [DRAFT - Claude] Steam achievements v1 (refresh 12/03: Combat, Elements and The Wild). Player text plus the unlock trigger (flag or event). Hidden ones show as Hidden until earned. Generated by scripts/achievements.py.\n"
            + json.dumps({"draft":True,"count":len(A),"achievements":A},indent=1)[1:])
G = []
for x in A:
    if x["group"] not in G: G.append(x["group"])
L=["POSITION Achievements v1 (Claude): OPTION, paper only. Generated by `Claude/scripts/achievements.py`. Names and text are mine for Luna to polish; the triggers are for systems and the game thread to check.","",
 "# Steam achievements v1 (DRAFT)","",
 f"Claude · 2026-12-02. **{len(A)} achievements**, {sum(x['hidden'] for x in A)} of them hidden. Data: `Claude/scripts/text/achievements.json`.","",
 "## Rules","",
 "- **Hidden means hidden.** Late story beats, every ending, the last two labyrinths, the priests and the three gaps in the map's edge are hidden achievements. Steam shows \"Hidden\" until they're earned.",
 "- **No meter leaks.** The virtues and the Heart are never named or counted. Achievements reward deeds, such as walking a King's Trial or ending a priest hunt. A kill and a spare count the same, so an achievement never tells the player which road they're on.",
 "- **Both roads.** Every achievement can be earned on the good run and on the evil run, except the endings that belong to one road.",
 "- **Co-op** achievements unlock for both seats.","",]
for g in G:
    L += [f"## {g}","","| Name | Description | Hidden | Unlocks on |","|---|---|---|---|"]
    for x in A:
        if x["group"]==g: L.append(f"| {x['name']} | {x['desc']} | {'Yes' if x['hidden'] else ''} | `{x['when']}` |")
    L.append("")
L += ["## For the game and systems threads","",
 "- Triggers marked \"(systems)\", \"(co-op)\" or \"(combat event)\" need an event that isn't a story flag yet: region discovery, leaving the edge band alive, ward break, first finisher, tavern win, partner revive, labyrinth or Keeper cleared with two seats, and the tether pull.",
 "- Steam needs an icon pair (earned and locked, 256 x 256) for each one. The art thread makes them. A shared frame with the power or place inside keeps the set consistent.",""]
p=os.path.join(ROOT,"release","Achievements_v1_OPTION.md"); open(p,"w").write("\n".join(L))
if os.path.isdir("/mnt/project-files/v9-plan"):
    import shutil; shutil.copy(p,"/mnt/project-files/v9-plan/")
print(len(A), "achievements,", sum(x['hidden'] for x in A), "hidden")
