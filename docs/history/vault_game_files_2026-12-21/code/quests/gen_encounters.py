#!/usr/bin/env python3
"""Builds data/encounters/enc_*.json from the story thread's four fight passes (vault Claude/story/
Acts1_5_fight_pass_v1_OPTION.md, Act2_fight_pass_v1_OPTION.md, Acts3_4_fight_pass_v1_OPTION.md, Warden_rivals_v1_OPTION.md).
Quest structure thread, 2026-12-04. DRAFT: every count is a GUESS read from the passes. Fix numbers here, not by hand.
Usage: python3 gen_encounters.py <repo root>"""
import json, os, sys

P1 = "Acts1_5_fight_pass_v1_OPTION.md"; P2 = "Act2_fight_pass_v1_OPTION.md"; P34 = "Acts3_4_fight_pass_v1_OPTION.md"

def F(kind, n=1, boss=False, chained_to=None, note=None):
    d = {"kind": kind, "count": n}
    if boss: d["boss"] = True
    if chained_to: d["chained_to"] = chained_to
    if note: d["note"] = note
    return d

def W(*foes, when=None, note=None):
    d = {"foes": list(foes)}
    if when: d["when"] = when
    if note: d["note"] = note
    return d

# id: (title, act, scene, src, win, teaches, ends_on, waves, extra)
E = {}
def enc(id, title, act, scene, src, win, teaches, ends_on, waves, **extra):
    E[id] = dict(title=title, act=act, scene=scene, src=src, win=win, teaches=teaches, ends_on=ends_on, waves=waves, **extra)

# ---- Act 1
enc("enc_1_06", "The road home from the temple", "1", "sc_1_06", P1, "all_down",
    "The weapon string, the parry, the open jaw before the lunge.", "Both Pack Hunters down.",
    [W(F("thrall_pack", 2))], powers=False)
enc("enc_1_07", "The Crowns and the Lamp Cellars", "1", "sc_1_07", P1, "reach",
    "Pyre, and when fire does nothing.", "The cellar mouth cleared; the Cinder Warden is the labyrinth's Keeper fight.",
    [W(F("wl_bear", 1), note="berry slope; it warns before it charges"), W(F("thrall_pack", 4), note="two packs at the cellar mouth")])
enc("enc_1_08", "The lamp-yard", "1", "sc_1_08", P1, "boss_down",
    "Fighting people who yield.", "The raiders' wick-man.",
    [W(F("raider", 5)), W(F("raider", 1, boss=True, note="wick-man"))], yields=True)
enc("enc_1_09", "The Muster Stair", "1", "sc_1_09", P1, "spar",
    "Reading a parry.", "The first broken guard. No one dies.",
    [W(F("sparring_partner", 1, boss=True, note="household parent or a Guard sergeant"))], powers=False)
enc("enc_1_10", "The Ice Dungeon approach", "1", "sc_1_10", P1, "all_down",
    "Keep a wall at your back; kill the first one in.", "The wolf pack; the Rime Bride is the Keeper fight.",
    [W(F("wl_grey_wolf", 5), note="snow at dusk")])
enc("enc_1_11", "Saiya's cart", "1", "sc_1_11", P1, "protect",
    "Fighting around something to protect.", "The last raider.",
    [W(F("raider", 5))], protect="saiya_cart",
    protect_note="Saiya watches; her first loyalty tick reads how much stock survives (ws.encounter.enc_1_11.kept 0-100).")

# ---- Act 2
enc("enc_2_01", "Winter raid", "2", "sc_2_01", P2, "boss_down",
    "The stance fight again, warm-up.", "The gate held until the second Warden falls.",
    [W(F("thrall_pack", 4), F("thrall_warden", 1)), W(F("thrall_pack", 4), F("thrall_warden", 1, boss=True))])
enc("enc_2_02", "Roads after the wall", "2", "sc_2_02", P2, "boss_down",
    "Dodge a charge. Run from what you can't fight yet.", "The Hollowhorn. The dusk Binder is optional.",
    [W(F("beast_hollowhorn", 1, boss=True)), W(F("binder", 1), when="time:dusk", note="optional, meant to scare")])
enc("enc_2_04a", "The Shallows tide", "2", "sc_2_04", P2, "all_down",
    "First sign of the Mender's work.", "Two Brinejaws, before the Drowned Mercy.",
    [W(F("beast_brinejaw", 2))])
enc("enc_2_06", "The raided road", "2", "sc_2_06", P2, "boss_down",
    "Read the left hand. A Herald's horn brings the next wave.", "The open-hand Hulk. Ysgar calls the pack off.",
    [W(F("thrall_pack", 4), F("herald", 1)), W(F("thrall_pack", 4), when="herald_alive"), W(F("thrall_hulk", 1, boss=True, chained_to="herald"))],
    captain={"warden_id": "ysgar", "role": "watch"})
enc("enc_2_06b", "The trophy market", "2", "sc_2_06", P2, "boss_down",
    "People only; they never surrender.", "The head fence, cornered.",
    [W(F("cultist", 7)), W(F("cultist", 1, boss=True, note="head fence"))], crowd=True)
enc("enc_2_07", "Herd rights", "2", "sc_2_07", P2, "boss_down",
    "Keep the beasts off the windstriders.", "The Hollowhorn falls. Rhen joins after.",
    [W(F("thrall_pack", 4)), W(F("beast_hollowhorn", 1, boss=True))], protect="windstriders",
    protect_note="Killing windstriders by accident counts against Rhen's test.")
enc("enc_2_08", "The handler", "2", "sc_2_08", P2, "boss_down",
    "Both roads of Moment 2 end in a fight.", "The Adept (Mercy) or the last of the sworn (Honor).",
    [W(F("cultist", 5))],
    variants=[{"if": "handler.talked_down", "protect": "handler", "waves": [W(F("cultist", 5)), W(F("cult_adept", 1, boss=True))]},
              {"if": "handler.broken", "crowd": True, "waves": [W(F("cultist", 6)), W(F("cultist", 2, boss=True, note="the sworn"))]}])
enc("enc_2_09", "Under the Well", "2", "sc_2_09", P2, "all_down",
    "Binders on fair ground: tight tunnels, no dives.", "The nest falls before the Well.",
    [W(F("binder", 2))])
enc("enc_2_10", "The Mender's lab", "2", "sc_2_10", P2, "boss_down",
    "Break holds first. Never block the claw.", "The claw Hulk; its claw jams in the table on a missed snap.",
    [W(F("binder", 3)), W(F("binder", 2), when="hive_struck"), W(F("thrall_hulk_claw", 1, boss=True))], protect="lab_captives")
# 12/04 balance sim (tools/sim_balance.py): two boss-scaled shield Hulks in Act 2 cost ~1.7x the player's health in one wave.
# The pair stays, as plain Hulks, and the fight is won when everything is down.
enc("enc_2_11", "Who You House", "2", "sc_2_11", P2, "all_down",
    "Patience: bait the swing and hit the open side.", "Both shield Hulks fall. Korrund walks out.",
    [W(F("thrall_pack", 4), F("paviser", 1)), W(F("thrall_hulk_shield", 2, chained_to="korrund"))],
    captain={"warden_id": "korrund", "role": "watch", "duel_if_reached": True}, protect="household_room")
enc("enc_2_12", "Preview Chamber", "2", "sc_2_12", P2, "boss_down",
    "Keep moving while you think: each solved polarity seals a vent.", "A Warden through the last vent.",
    [W(F("thrall_pack", 6), note="from vents until sealed"), W(F("thrall_warden", 1, boss=True))])
enc("enc_2_13", "The crane line", "2", "sc_2_13", P2, "boss_down",
    "Look up.", "The flock on the last crane, brought down by the pylons.",
    [W(F("skirler", 8)), W(F("skirler", 6, boss=True, note="nesting flock"))])
enc("enc_2_14", "Choke 3: the Spine gate", "2", "sc_2_14", P2, "boss_down",
    "The act's test. Choose the line or the charge.", "Both Hulks dead and the gate held (canon: it holds either way).",
    [W(F("thrall_pack", 6), F("beast_hollowhorn", 2)), W(F("herald", 2), F("thrall_pack", 6)), W(F("binder", 3), note="walls, going for the stair"),
     W(F("thrall_hulk_claw", 1, boss=True), F("thrall_hulk", 1), F("paviser", 1))],   # 12/04 balance sim: one boss Hulk, not two
    captain={"warden_id": "hessa", "role": "watch"}, moment=3,
    variants=[{"if": "ws.choke3=hold", "protect": "evacuation_stair"}, {"if": "ws.choke3=charge", "note": "kill the Paviser and the assault breaks, but the Binders reach the stair"}])

# ---- Act 3
enc("enc_3_01", "Open Cells and the Warren Key", "3", "sc_3_01", P34, "boss_down", "", "The Paviser and shield Hulk at the Aurora Warren door.",
    [W(F("thrall_pack", 6), F("thrall_warden", 2)), W(F("paviser", 1, boss=True), F("thrall_hulk_shield", 1, boss=True))])
enc("enc_3_02a", "Whispering Veil vault", "3", "sc_3_02", P34, "boss_down", "Fight under the trees.", "The roost's Warden.",
    [W(F("skirler", 8)), W(F("thrall_warden", 1, boss=True))], sets=["vault.veil.cleared"])
enc("enc_3_02b", "Sunscar Depths vault", "3", "sc_3_02", P34, "all_down", "The first Hulk pair: kill the shield first, or bait the claw.", "Both Hulks.",
    [W(F("thrall_hulk_claw", 1, boss=True), F("thrall_hulk_shield", 1, boss=True))], sets=["vault.sunscar.cleared"])
enc("enc_3_02c", "Abyssal Mire vault", "3", "sc_3_02", P34, "boss_down", "", "The heronry's tallest Stiltwing.",
    [W(F("beast_stiltwing", 4), F("beast_brinejaw", 2)), W(F("beast_stiltwing", 1, boss=True))], sets=["vault.mire.cleared"])
enc("enc_3_03", "Kaelin's grove", "3", "sc_3_03", P34, "protect", "Defend her while she reads.", "The last Stiltwing.",
    [W(F("beast_stiltwing", 5))], protect="kaelin", companion="kaelin")
enc("enc_3_04", "The Wound", "3", "sc_3_04", P34, "all_down", "The first open-ground Binder fight, won with powers.", "The swarm.",
    [W(F("binder", 5))], companion="lirael",
    variants=[{"if": "lirael.wound_healed", "protect": "lirael"}, {"if": "lirael.wound_burned", "note": "the burning drives the swarm out at once"}])
enc("enc_3_05", "Saiya's monastery", "3", "sc_3_05", P34, "survive", "Each warning stage let pass adds a wave.", "The last wave, or the ruin.",
    [W(F("thrall_pack", 4), F("herald", 1)), W(F("thrall_hulk_shield", 1), when="ws.saiya.clock>=2"),
     W(F("binder", 3), when="ws.saiya.clock>=3"), W(F("thrall_hulk", 1, boss=True), when="ws.saiya.clock>=4")], companion="saiya")
enc("enc_3_06", "Frostshatter", "3", "sc_3_06", P34, "boss_down", "Narrow ledges; ice breaks under the heavy ones.", "The herd's biggest Rimeback.",
    [W(F("beast_rimeback", 3)), W(F("beast_rimeback", 1, boss=True))])
enc("enc_3_07a", "The deepest warren's entry", "3", "sc_3_07", P34, "all_down", "", "The Rimeback ambush (the Draw Keeper has no fight).",
    [W(F("beast_rimeback", 2))])
for pid, title, waves, extra in [
    ("shepherd", "The Shepherd's Stand", [W(F("thrall_pack", 4), F("beast_hollowhorn", 2)), W(F("thrall_warden", 1, boss=True, note="Korrund unless his duel came early"))], {"captain": {"warden_id": "korrund", "role": "duel"}}),
    ("almoner", "The Almoner's Stand", [W(F("binder", 3)), W(F("thrall_hulk", 2))], {"protect": "hostages"}),
    ("mender", "The Mender's Stand", [W(F("skirler", 6), F("beast_brinejaw", 2)), W(F("thrall_warden", 1, boss=True, note="regenerates until the pools are cleansed"))], {}),
    ("reader", "The Reader's Stand", [W(F("cult_adept", 3))], {}),
    ("chandler", "The Chandler's Stand", [W(F("skirler", 8), when="mains_out")], {}),
]:
    enc(f"enc_3_08_{pid}", title, "3", "sc_3_08", P34, "boss_down", "", "The priest's Stand (boss file in data/bosses).",
        waves, priest=pid, quest=f"q_hunt_{pid}", **extra)
enc("enc_3_09", "The archive", "3", "sc_3_09", P34, "boss_down", "Defend the shelves.", "The Adept.",
    [W(F("cultist", 5)), W(F("cult_adept", 1, boss=True))], protect="inkward_shelves")
enc("enc_3_10", "Hessa's reprisal", "3", "", P34, "boss_down", "A timed rescue.", "The claw Hulk.",
    [W(F("thrall_pack", 8), F("herald", 1)), W(F("thrall_hulk_claw", 1, boss=True))],
    captain={"warden_id": "hessa", "role": "duel"}, protect="captives", quest="q_faction_hessa_reprisal", opens="after the first Stand is cleared (any priest Stand won)")
enc("enc_3_11", "Warrior or Soldier drills", "3", "sc_3_11", P34, "spar", "Plain martial fights, no powers in the yard.", "The drill master.",
    [W(F("sparring_partner", 3))], powers=False)
enc("enc_3_11b", "The Reach raider cycle", "3", "sc_3_11", P34, "all_down", "The Hollowhorns' home fight.", "The raiding band wiped out.",
    [W(F("beast_hollowhorn", 4))], repeat=True)
enc("enc_3_12", "The causeway", "3", "sc_3_12", P34, "boss_down", "", "The Paviser.",
    [W(F("thrall_hulk_shield", 1), F("paviser", 1, boss=True))])
enc("enc_3_13", "The bell tower", "3", "sc_3_13", P34, "boss_down", "", "The flock at the top, then Moment 4.",
    [W(F("skirler", 8)), W(F("skirler", 6, boss=True))], moment=4)

# ---- Act 4
enc("enc_4_01", "The bell", "4", "sc_4_01", P34, "boss_down", "The Clock means fights now.", "The surge's Warden.",
    [W(F("thrall_pack", 8)), W(F("thrall_warden", 1, boss=True))])
for gate, foes in [("lake", [F("beast_stiltwing", 3), F("beast_brinejaw", 3)]), ("plains", [F("beast_hollowhorn", 3), F("herald", 1)]),
                   ("mountains", [F("beast_rimeback", 3), F("paviser", 1, boss=True)]), ("river", [F("beast_brinejaw", 4), F("thrall_hulk_claw", 1, boss=True)])]:
    enc(f"enc_4_02_{gate}", f"District Price: the {gate} gate", "4", "sc_4_02", P34, "all_down", "Each gate spends the counter if lost or skipped.",
        "The gate held.", [W(*foes)], counter=True, captain={"warden_id": "korrund", "role": "duel", "if": "!warden.korrund.killed"} if gate == "mountains" else None)
enc("enc_4_03", "The leader hunts", "4", "sc_4_03", P34, "all_down", "Timed hunts near the core.", "Each living priest.",
    [W(F("thrall_hulk_claw", 1), F("thrall_hulk_shield", 1))], counter=True)
enc("enc_4_04", "Unknown Pressure", "4", "sc_4_04", P34, "boss_down", "Break the herd lines.", "Hessa's last duel.",
    [W(F("thrall_pack", 6), F("thrall_warden", 2)), W(F("thrall_pack", 6), note="Hessa's horn")], captain={"warden_id": "hessa", "role": "duel"}, protect="civilians")
enc("enc_4_06", "Choke 4: the Seal Break", "4", "sc_4_06", P34, "boss_down", "Everything.", "Ysgar's last duel, then Wade.",
    [W(F("thrall_pack", 8), F("thrall_hulk", 1), F("thrall_hulk_claw", 1), F("thrall_hulk_shield", 1), F("paviser", 2), F("herald", 2), F("binder", 3))],
    captain={"warden_id": "ysgar", "role": "duel"})
enc("enc_4_07", "Overtime", "4", "sc_4_07", P34, "reach", "Outrun and strike from the saddle.", "The last pack on foot at the slaughter site.",
    [W(F("skirler", 10), F("binder", 2), note="from the bike"), W(F("thrall_pack", 6))])

# ---- Act 5
enc("enc_5_01", "The temple stair", "5", "sc_5_01", P1, "all_down", "", "The tomb door cleared; the King's Shadow is the Keeper fight.",
    [W(F("paviser", 1), F("herald", 2), F("thrall_pack", 6)), W(F("thrall_hulk_claw", 1, boss=True), F("thrall_hulk_shield", 1, boss=True))])
enc("enc_5_04", "The Cult's scaffold", "5", "sc_5_04", P1, "all_down", "", "The scaffold cleared; the ramp after stays empty.",
    [W(F("thrall", 4)), W(F("thrall_warden", 1, note="tier 2, Draw ward")), W(F("skirler", 2), F("binder", 1, note="dives at the second ladder"))])

# ---- Companion personal quests (Companion_arcs_v2: pq_<id>_1..3). Oriid 12/04: 3 in 5 side and companion quests
# carry a fight, so Saiya, Rhen and Lirael get one and Kaelin's and Wade's stay quiet on purpose.
enc("enc_pq_saiya", "The cleaners", "3", "", "Companion_arcs_v2_OPTION.md", "protect", "Keep a frightened man alive.",
    "The Adept. The Cult sent people to silence the tank-keeper before Saiya could look at him.",
    [W(F("cultist", 4)), W(F("cult_adept", 1, boss=True))], protect="tank_keeper", companion="saiya", quest="q_comp_saiya_hummer",
    goal="Keep the tank-keeper alive.")
enc("enc_pq_rhen", "The Hem camp", "3", "", "Companion_arcs_v2_OPTION.md", "boss_down", "Fight with the storm's edge at your back.",
    "The Warden leading the pack that picked over the riders' camp.",
    [W(F("thrall_pack", 5)), W(F("thrall_warden", 1, boss=True))], companion="rhen", quest="q_comp_rhen_riders_road",
    goal="Drive the pack off the riders' camp.")
enc("enc_pq_lirael", "The Mender's cache", "3", "", "Companion_arcs_v2_OPTION.md", "boss_down", "Break holds first, again.",
    "The claw Hulk sewn to guard the notebook's cache.",
    [W(F("binder", 2)), W(F("thrall_hulk_claw", 1, boss=True))], companion="lirael", quest="q_comp_lirael_four",
    goal="Take the Mender's cache from what guards it.")


# ---- Side quests (quest structure thread 12/04). Oriid: about 3 in 5 side and companion quests carry a fight.
# One fight per chosen quest, picked to fit its place and act: Act 1 has no Beast tribe and no Binder (fight passes);
# each tribe fights in its home region; city districts get Cult people, thralls and armed humans. "retainer" is an
# armed human (House retainers, knights, riders, bounty men), planned for the combat thread. The rest stay quiet on
# purpose (listed in QUIET_SIDE). (quest, act, title, win, goal, waves, extra)
SQ = [
 ("q_faction_grove_wardens","2","The Shard-carrier's road","protect","Get the Shard-carrier past the Reader's thieves.",[W(F("cultist",4)),W(F("cult_adept",1,boss=True))],{"protect":"shard_carrier"}),
 ("q_faction_guard","1","The caravan escort","protect","Keep the caravan moving through the attack.",[W(F("thrall_pack",4)),W(F("thrall_warden",1,boss=True))],{"protect":"caravan"}),
 ("q_faction_houses","1","A House champion","spar","Stand for the House in the yard duel.",[W(F("retainer",1,boss=True,note="the rival House's champion"))],{"powers":False}),
 ("q_faction_scholars","2","The fragment vault","boss_down","Bring the fragment out of the vault.",[W(F("thrall_pack",4)),W(F("skirler",4)),W(F("thrall_warden",1,boss=True))],{}),
 ("q_faction_sea_groups","2","The sunken vault","all_down","Clear the sludge-fed things from the sunken vault.",[W(F("beast_brinejaw",3))],{}),
 ("q_faction_syndicates","1","The first heist","boss_down","Get out with the take.",[W(F("retainer",3)),W(F("retainer",1,boss=True,note="the House's yard captain"))],{}),
 ("q_faction_veiled_flame","3","The Flame's errand","boss_down","Find the cultist the Flame named.",[W(F("cultist",4)),W(F("cult_adept",1,boss=True))],{}),
 ("q_faction_verdant_kin","2","The seed road","protect","Get the seed and medicine to the village.",[W(F("thrall_pack",4)),W(F("thrall_warden",1,boss=True))],{"protect":"seed_cart"}),
 ("q_faction_windborne","2","The scattered herd","boss_down","Drive the Pack Hunters off the herd.",[W(F("thrall_pack",6)),W(F("thrall_warden",1,boss=True))],{"protect":"windstriders"}),
 ("q_gate_flame_reckoning","2","The knight halls' reckoning","boss_down","Get out past the knights.",[W(F("retainer",4)),W(F("retainer",1,boss=True,note="hall captain"))],{}),
 ("q_gate_reefborn_reckoning","2","The stilts' reckoning","boss_down","Get off the stilts in one piece.",[W(F("retainer",4)),W(F("retainer",1,boss=True,note="stilt warden"))],{}),
 ("q_gate_vaults_reckoning","2","The vaults' reckoning","boss_down","Get out of the Council Hall vaults.",[W(F("retainer",4)),W(F("retainer",1,boss=True,note="vault sergeant"))],{}),
 ("q_gate_windborne_reckoning","2","The camp's reckoning","boss_down","Ride out past the riders.",[W(F("retainer",4)),W(F("retainer",1,boss=True,note="clan rider"))],{}),
 ("q_rc_appr","2","The apprentice's pools","all_down","Clear the pools for the apprentice.",[W(F("beast_stiltwing",3))],{}),
 ("q_rc_dam","2","The dam","boss_down","Hold the dam while the keepers close it.",[W(F("beast_stiltwing",3)),W(F("beast_brinejaw",1,boss=True))],{}),
 ("q_rc_foal","2","The thunder foal","protect","Keep the Hollowhorns off the foal.",[W(F("beast_hollowhorn",2))],{"protect":"foal"}),
 ("q_rc_ford","2","The burned ford","boss_down","Take the ford back.",[W(F("thrall_pack",4),F("herald",1,boss=True)),W(F("thrall_pack",3),when="herald_alive")],{}),
 ("q_rc_lake","2","The lake under the lake","boss_down","Get to the lake under the lake.",[W(F("beast_rimeback",2)),W(F("beast_rimeback",1,boss=True))],{}),
 ("q_rc_mouth","2","The river mouth","all_down","Clear the river mouth.",[W(F("beast_brinejaw",4))],{}),
 ("q_rc_obs","2","The observatory's creditors","boss_down","Deal with the men who came to collect.",[W(F("cultist",4)),W(F("cult_adept",1,boss=True))],{}),
 ("q_rc_post","2","The snow courier","protect","Get the courier through the pass.",[W(F("beast_rimeback",3))],{"protect":"courier"}),
 ("q_rc_road","3","The unmarked road","boss_down","Walk the road to its end.",[W(F("beast_rimeback",3)),W(F("thrall_warden",1,boss=True))],{}),
 ("q_rc_shrine","2","The hill shrine","boss_down","Take the shrine back.",[W(F("thrall_pack",4)),W(F("thrall_warden",1,boss=True))],{}),
 ("q_rc_storm","2","The ransom","boss_down","Get the Stormcaller back.",[W(F("raider",5)),W(F("raider",1,boss=True,note="the ransom boss"))],{}),
 ("q_region_crowns","1","The survey line","all_down","Walk the survey line to the first lamp.",[W(F("thrall_pack",3))],{}),
 ("q_region_groves","1","The chime road","all_down","Follow the chime past the wolves.",[W(F("wl_grey_wolf",4))],{}),
 ("q_region_ice","1","The frozen toll","boss_down","Find who emptied the toll house.",[W(F("raider",4)),W(F("raider",1,boss=True))],{}),
 ("q_region_reach","2","The thunder road","boss_down","Find what scattered the caravan.",[W(F("beast_hollowhorn",2)),W(F("beast_hollowhorn",1,boss=True))],{}),
 ("q_region_sea","2","The drowned bell","all_down","Get to the bell before the tide.",[W(F("beast_brinejaw",3))],{}),
 ("q_region_veil","3","The walking wood","all_down","Clear the swarm from the Kin's camp.",[W(F("binder",3))],{}),
 ("q_rf_earn","3","The Warren's errand","all_down","Do the Warren's errand.",[W(F("beast_rimeback",2))],{}),
 ("q_rq_crowns_kids","1","The observatory climb","protect","Get the children down past the wolves.",[W(F("wl_grey_wolf",3))],{"protect":"children"}),
 ("q_rq_crowns_quarry","1","The quarry","boss_down","Reach the trapped man.",[W(F("wl_bear",1,boss=True))],{}),
 ("q_rq_groves_blight","1","The buried censer","all_down","Dig up the censer.",[W(F("thrall_pack",3))],{}),
 ("q_rq_peaks_anchor","3","The cracked anchor","boss_down","Hold the anchor stone while it is mended.",[W(F("beast_rimeback",2)),W(F("thrall_warden",1,boss=True))],{}),
 ("q_rq_peaks_runner","3","The runner","protect","Keep the Warrenkin youth safe on the road.",[W(F("thrall_pack",4))],{"protect":"runner"}),
 ("q_rq_reach_birds","2","The Thunderbird nest","protect","Keep the Skirlers off the nest.",[W(F("skirler",6))],{"protect":"nest"}),
 ("q_rq_reach_deserter","2","The bounty men","boss_down","Turn the bounty men away from the farm.",[W(F("retainer",3)),W(F("retainer",1,boss=True))],{}),
 ("q_rq_sea_whale","2","The beached whale","protect","Keep the Brinejaws off the whale until the tide.",[W(F("beast_brinejaw",3))],{"protect":"whale"}),
 ("q_sq_crown_credit","2","The House jobs","all_down","Finish the House's job.",[W(F("retainer",4))],{}),
 ("q_sq_dust_fence","2","The pens","boss_down","Get the fence out of the Shepherd's pens.",[W(F("thrall_pack",4)),W(F("thrall_warden",1,boss=True))],{}),
 ("q_sq_dust_lamps","2","The lamp-cutters","boss_down","Stop the men cutting Dustveil's lamps.",[W(F("cultist",4)),W(F("cultist",1,boss=True))],{}),
 ("q_sq_ink_reading","3","The burning room","protect","Keep the fire off the reading room.",[W(F("cultist",4)),W(F("cult_adept",1,boss=True))],{"protect":"reading_room"}),
 ("q_sq_lumen_arcade","2","The lender's men","all_down","Deal with the lender's men.",[W(F("raider",4))],{}),
 ("q_sq_lumen_halo","3","The false lamps","all_down","Walk the Halo round past the flock.",[W(F("skirler",6))],{}),
 ("q_sq_spine_bell","2","The bell-keeper's contact","boss_down","Catch who takes the bell-keeper's messages.",[W(F("cultist",3)),W(F("cultist",1,boss=True))],{}),
 ("q_sq_vein_gate","2","The raid-gate","survive","Hold the raid-gate until the winch turns.",[W(F("thrall_pack",6)),W(F("beast_hollowhorn",1))],{}),
 ("q_sq_vein_shift","2","The short shift","all_down","Find out where the shift went.",[W(F("binder",2))],{}),
 ("q_sq_warren_bread","2","The relief hall","all_down","Get out of the relief hall.",[W(F("cultist",4))],{}),
]
QUIET_SIDE = ["q_fh_collectors_book","q_fh_work_board","q_fh_saiya_joins","q_comp_kaelin_mothers_day","q_comp_wade_name_spared",
 "q_gate_flame","q_gate_reefborn","q_gate_vaults","q_gate_windborne","q_gate_flame_back","q_gate_reefborn_back","q_gate_vaults_back","q_gate_windborne_back",
 "q_rc_heal","q_rc_path","q_rf_home","q_rf_reckoning","q_rf_smuggle","q_rf_sneak","q_rq_groves_lost","q_rq_ice_springs","q_rq_ice_statue","q_rq_sea_koi",
 "q_rq_veil_seed","q_rq_veil_stone","q_sq_crown_garden","q_sq_crown_son","q_sq_dust_stair","q_sq_ink_copyist","q_sq_ink_pages","q_sq_lumen_hours",
 "q_sq_spine_kit","q_sq_spine_names","q_sq_vein_whistle","q_sq_warren_shelter","q_sq_warren_walls"]
for qid, act, title, win, goal, waves, extra in SQ:
    enc("enc_sq_" + qid[2:], title, act, "", "Quest_structure_v1_OPTION.md (side fights)", win, "", goal, waves, quest=qid, goal=goal, **extra)

# scenes whose fight sits in another quest file: labyrinth approaches and the Stands
QUEST = {"sc_1_07": "q_lab_pyre", "sc_1_10": "q_lab_hoarfrost", "sc_2_04": "q_lab_aqua", "sc_3_07": "q_lab_draw", "sc_5_01": "q_lab_dawnlight"}

# "before": the fight comes before the quest's last talk (on the way, or the talk follows the win); "after": the talk or
# choice comes first and the fight is the quest's last step (Moments that change the fight, the Stands)
AFTER = {"enc_1_06", "enc_2_08", "enc_2_14", "enc_3_03", "enc_3_04", "enc_3_05", "enc_4_03", "enc_4_04", "enc_4_06"}
# the journal line for the fight step (player text; the story thread owns wording)
GOAL = {"enc_1_06": "Get home past what waits in the ditch.", "enc_1_11": "Keep the raiders off Saiya's cart.", "enc_1_09": "Spar until a guard breaks.",
        "enc_2_01": "Hold the gate until the Warden falls.", "enc_2_14": "Hold the Spine gate.", "enc_3_05": "Hold the monastery.",
        "enc_3_10": "Get the captives back from Hessa's packs.", "enc_4_06": "Hold the plaza line."}

def main(root):
    out = os.path.join(root, "data", "encounters"); os.makedirs(out, exist_ok=True)
    for f in os.listdir(out):   # 12/04: only the files this tool built (labyrinth Provings, Azure quests and others have their own tools)
        if f.startswith("enc_") and f.endswith(".json") and "Built by gen_encounters.py" in open(os.path.join(out, f)).readline(): os.remove(os.path.join(out, f))
    for id, e in sorted(E.items()):
        d = {"id": id, "draft": True, "title": e.pop("title"), "act": e.pop("act")}
        scene = e.pop("scene")
        quest = e.pop("quest", None) or QUEST.get(scene) or ("q_main_" + scene if scene else "")
        if scene: d["scene"] = scene
        if quest: d["quest"] = quest
        src = e.pop("src")
        d["order"] = e.pop("order", None) or ("after" if id in AFTER or id.startswith("enc_3_08_") else "before")
        d["goal"] = e.pop("goal", None) or GOAL.get(id) or f"Win the fight: {d['title']}."
        for k in ("win", "teaches", "ends_on", "waves"): d[k] = e.pop(k)
        if not d["teaches"]: del d["teaches"]
        for k, v in e.items():
            if v is not None: d[k] = v
        head = f"// [DRAFT - Claude] from vault Claude/story/{src}. Counts are GUESSES. Built by gen_encounters.py; edit there.\n"
        with open(os.path.join(out, id + ".json"), "w") as fh: fh.write(head + json.dumps(d, indent=2) + "\n")
    index = []
    for f in sorted(os.listdir(out)):
        if not f.startswith("enc_"): continue
        t = open(os.path.join(out, f)).read(); d = json.loads(t[t.index("{"):])
        index.append({k: d.get(k, "") for k in ("id", "quest", "order", "goal", "act")})
    vault = sys.argv[2] if len(sys.argv) > 2 else ""
    if vault:
        with open(vault, "w") as fh: json.dump({"draft": True, "about": "Encounter index for quests.py: each fight: step to add, in file order. Built by gen_encounters.py (quest structure thread).", "encounters": index}, fh, indent=1)
    print(len(E), "encounters")

if __name__ == "__main__": main(sys.argv[1] if len(sys.argv) > 1 else ".")
