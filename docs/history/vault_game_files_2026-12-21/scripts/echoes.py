from lib import *
# Echo files: short reactive scenes that answer a choice the player already made (second-playthrough value pass, 2026-12-03).
# Each file has a file-level `need` (all must hold) and plays on its own: it is not part of any quest's done list, so a run that did not make the choice never sees it.
# Scene text avoids the `sc_` scene ids on purpose, so quests.py does not add these files to a main quest. Luna owns final wording.
def one(id, comment, need, who, lines, scene, when):
    nodes=[N(f"n{i}",who,l,next=(f"n{i+1}" if i+1<len(lines) else None)) for i,l in enumerate(lines)]
    conv(id,comment,"n0",nodes,scene,when,who,need=need)

# ---------- First three hours: origins (the identity flag is new: origin.family, origin.orphan, origin.escaped) ----------
one("ec_origin_family","Echo: the Loving family origin, a few days into Lockdown. Needs the new origin.family flag.",["origin.family"],"Shelter elder",
    ["The lists go up at noon. Stand where you can read them.","You have the look of someone who said \"before the horn\" and meant it.","Eat something first. Names read better on a full stomach."],
    "Echo, Lockdown Day 1 (after the first shelter scene)","Lockdown Day 1 at the overflow shelter, once, if origin.family")
one("ec_origin_orphan","Echo: the Orphan origin at the overflow shelter.",["origin.orphan"],"Shelter kid",
    ["Third stall, knock twice. Half of us made that stair last time. This year the little one on the left bunk says he followed your knock.","Don't tell him it was luck. He's decided it wasn't."],
    "Echo, Lockdown Day 1 (after the first shelter scene)","Lockdown Day 1 at the overflow shelter, once, if origin.orphan")
one("ec_origin_escaped_marked","Echo: the Escaped slave origin who added a mark to the wall.",["origin.tally_marked"],"Shelter elder",
    ["Sixteen is a lot to carry on a wall. Down here we keep a ledger for people who count.","It's yours, if you'd rather count on paper."],
    "Echo, Lockdown Day 1 (after the first shelter scene)","Lockdown Day 1 at the overflow shelter, once, if origin.tally_marked")
one("ec_origin_escaped_counted","Echo: the Escaped slave origin who counted the steps and made no mark.",["origin.escaped","!origin.tally_marked"],"Shelter elder",
    ["Two hundred and twelve steps from the Ring. Most people run it in a hundred and fifty.","You were careful. Careful is how people last."],
    "Echo, Lockdown Day 1 (after the first shelter scene)","Lockdown Day 1 at the overflow shelter, once, if origin.escaped and not origin.tally_marked")
# ---------- First three hours: the Festival, remembered ----------
one("ec_varn_mercy_public","Echo: the public mercy, heard in the Almoner's hall.",["fest.mercy.public"],"Ysolde Varn",
    ["Somebody lifted a stall off one of mine on the horn night, in front of the whole Ring.","I don't forget a good turn. Ask anyone in this hall.","Eat. Then we'll see what you want me to remember."],
    "Echo, the Almoner's hall visit","After a1_varn_hall's first beat, if fest.mercy.public")
one("ec_varn_mercy_left","Echo: the walked-past runner, heard in the Almoner's hall.",["fest.mercy.left"],"Ysolde Varn",
    ["One of mine was left under a stall on the horn night. They got out on their own.","I only mention it because I like to know who walks past.","No judgment. Eat."],
    "Echo, the Almoner's hall visit","After a1_varn_hall's first beat, if fest.mercy.left")
one("ec_word_kept","Echo: the medicine kept for the Almoner's hall.",["word.plaza_kept"],"Ysolde Varn",
    ["I'm told a child carried my medicine through the plaza at curfew and kept it from a buyer who offered ten times the price.","The Ring's cough is easier this week, and I know why."],
    "Echo, the Almoner's hall visit","After a1_varn_hall's first beat, if word.plaza_kept")
one("ec_word_sold","Echo: the medicine sold in the plaza.",["word.plaza_sold"],"Buyer",
    ["You're the one who sold me the Almoner's medicine at ten times the price.","I watered it and sold it on at twenty. Good business. Look me up if you ever have more."],
    "Echo, Lockdown week","Lockdown week, on a Ring street, once, if word.plaza_sold")
one("ec_word_dropped","Echo: the medicine left on a step.",["word.plaza_dropped"],"Shelter elder",
    ["Somebody left a bundle of medicine on a step on curfew night. It was gone by morning, and a whole street coughed less.","If you know who left it, tell them the street noticed."],
    "Echo, Lockdown week","Lockdown week at the overflow shelter, once, if word.plaza_dropped")
one("ec_job_tam_raced","Echo: the Festival race, grown up.",["fest.raced"],"Tam",
    ["There you are. Still carrying the sweets, with that head start of yours.","I never did catch you, on the halo stair or since."],
    "Echo, the teen job","On a break during the teen job, once, if fest.raced")
one("ec_job_bell_rung","Echo: the bell game, grown up.",["fest.bell_rung"],"Stall keeper",
    ["You're the child who turned the Guard round with a pebble. Grown into a good arm, by the look of you.","Everyone looks when a bell goes. Remember that."],
    "Echo, the teen job","Passing a Ring stall during the teen job, once, if fest.bell_rung")
one("ec_job_played_tag","Echo: tag on the stall roofs, grown up.",["fest.played_tag"],"Stall kid",
    ["Cat with no feet! You still climb like one.","Nobody's allowed on the roofs now. I'd stay off them, if I were you. I'm not, so I won't."],
    "Echo, the teen job","Passing the stalls during the teen job, once, if fest.played_tag")
# ---------- First three hours: households tasted and not chosen ----------
for who,key,line in [("Brin Calder","brin","You chose another door. Fair. The stair's still here if you want it."),
                      ("Esen Pell","pell","You chose another door. The ledger will survive, and I'll still have a desk for you."),
                      ("Rook Vane","rook","You chose another door. The chip's still in the drawer. Don't make me regret keeping it."),
                      ("Tovik Reed","tovik","You chose another door. The whistle keeps. Come by when you want it.")]:
    one(f"ec_house_tasted_{key}",f"Echo: a household the player tasted and did not choose ({key}).",[f"household.tasted_{key}",f"!household.{key}"],who,
        [line],"Echo, the time skip","In the years after the time skip, once, when the player meets this household's head in the street")
one("ec_winter_crowd_shield","Echo: pushing the crowd into the Warden's line.",["choke2.crowd_shield"],"Shelter elder",
    ["There's a woman who still says you pushed her into the Warden's line.","She also says she's alive. She doesn't say which of the two she tells people first."],
    "Echo, Household Winter","Household Winter, at the shelter, once, if choke2.crowd_shield")
one("ec_awakening_told","Echo: the Awakening vision, told to the Temple keeper.",["record.awakening.told"],"Temple keeper",
    ["The Guard came for your note before breakfast. A patrol has gone west.","I wrote down what you said and nothing else. They asked for more."],
    "Echo, the road north","On the road north after the Awakening, once, if record.awakening.told")
one("ec_awakening_kept","Echo: the Awakening vision, kept back.",["record.awakening.kept"],"Temple keeper",
    ["A man came asking what the stone showed you. I said nothing happened.","The stone doesn't lie, though. It's still warm."],
    "Echo, the road north","On the road north after the Awakening, once, if record.awakening.kept")
# ---------- Early Act 2 ----------
one("ec_rf_hooded_child","Echo: following or watching the hooded child on the horn night.",["rf.prologue_child"],"Elder Irena Havel",
    ["On the horn night, a child with odd hearing pulled someone into a crawl-gap just before the Thralls passed.","We are glad of it. We say so rarely. Take it as said."],
    "Echo, the Listening Well","At the Listening Well after Irena's first speech, once, if rf.prologue_child")
for key,line in [("talked_down","They say you talked the handler down, in the open, and he went home."),
                 ("broken","They say you broke the handler in front of the cells, and nobody has seen him since."),
                 ("sister_taken","They say the handler's sister was taken, and you were somewhere else when it happened.")]:
    one(f"ec_handler_{key}",f"Echo: how the Dustveil cells remember the handler ({key}).",[f"handler.{key}"],"District warden",
        [line,"The cells talk about it more than they'll say to you."],"Echo, Dustveil cells","In the Dustveil cells in Act 2 or 3, once, if handler."+key)
for key,line in [("credit","You took the credit for the herd. The Clans haven't said anything about it. They've written it down."),
                 ("shared","You shared the herd credit. Half the camp thinks you're soft. The other half is who I'd follow."),
                 ("taken","You took the herd for the Clans and left them the credit. It's the most Windborne thing anyone's done in years.")]:
    one(f"ec_rhen_herd_{key}",f"Echo: Rhen on the herd rights test ({key}).",[f"rhen.herd_{key}"],"Rhen Windmane",
        [line],"Echo, camp talks","At rest with Rhen, once, if rhen.herd_"+key)
one("ec_choke3_gate_early","Echo: the Spine gate closed early.",["choke3.gate_closed_early"],"Road warden",
    ["The gate shut with half the Ring's grain on the wrong side of it.","Folk remember who said close it. They don't always remember why."],
    "Echo, the Spine gate","After Choke 3, on a road near the Spine, once, if choke3.gate_closed_early")
# ---------- The Road, answered (road gifts had no reader: Lantern players are asked to forgive, Iron players are asked to deliver) ----------
R=[("road1","Choke 2","Shelter elder","road.gift1",
    ["Someone ran from the line tonight. His mother asks you to forgive him. She says he's only fifteen.","You held the stair. People think you can hold more."],
    ["The Guard wants to know whether you can end the next wave as fast as you ended this one.","You broke the line. People think you can break the next."],
    "After the Second Cascade, at the shelter, once"),
   ("road2","the Handler","Aldric Sterling","road.gift2",
    ["The handler's people are asking for terms. I'd rather hear them from you. Would you forgive the ones who only carried letters?","Some of them are children with satchels."],
    ["The handler's route will be gone by Voltday if somebody delivers it. I'm told you deliver.","Keep it quiet. The Guard will not have heard of it."],
    "After the Handler's scene, at the Citadel war table, once"),
   ("road3","the Spine gate","Road warden","road.gift3",
    ["Some of the line broke and ran before the gate held. They're asking to come back. They want to know if you'll forgive them.","I told them to ask you themselves."],
    ["The Houses want to know whether you can lead a counter-charge on the road before the next convoy.","They've put coin up. I told them you would not take it, so they put up more."],
    "After the Spine gate, on a road near the Spine, once")]
for rid,where,who,flag,lan,iron,when in R:
    one(f"ec_{rid}_lantern",f"Echo: the Road answered after {where}, Lantern. The ask is to forgive.",[f"{flag}.lantern"],who,lan,f"Echo, the Road after {where}",when+", if "+flag+".lantern")
    one(f"ec_{rid}_iron",f"Echo: the Road answered after {where}, Iron. The ask is to deliver.",[f"{flag}.iron"],who,iron,f"Echo, the Road after {where}",when+", if "+flag+".iron")
# ---------- Act 3 priest hunts: the Road and what the player did to the others ----------
IRON2=["road.gift1.iron|road.gift2.iron","road.gift1.iron|road.gift3.iron","road.gift2.iron|road.gift3.iron"]    # at least two of the three gifts
LAN2=["road.gift1.lantern|road.gift2.lantern","road.gift1.lantern|road.gift3.lantern","road.gift2.lantern|road.gift3.lantern"]
H=[("almoner","Ysolde Varn, the Almoner","They tell me you forgive. Forgiving is only another debt, and I'm good at those.","They tell me you deliver. So do I. Mine arrive with a name on them."),
   ("shepherd","Radomir Kessel, the Shepherd","You'd let them off the line? Everything off the line bites in the end.","You cut when you have to. A shepherd knows that. We are alike in the one honest way."),
   ("mender","Baltasar Ondrák, the Mender","You'd mend what you broke. It's all I ever wanted. Let me show you how far I took it.","You'd break it and move on. I'd have been proud of that at your age."),
   ("reader","Konstantin Ruhl, the Reader","A forgiving reader skips the clauses. You'll find the clauses don't skip you.","A decisive reader signs without reading. Sit down. I'll show you what you've signed."),
   ("chandler","Mathilde Saur, the Chandler","You keep lamps lit for strangers. How long can the tallow last?","You count what burns and what it buys. Good. Keep the books.")]
for key,name,lan,iron in H:
    one(f"ec_hunt_{key}_lantern",f"Echo: {name}, before the fight, to a Lantern-leaning player.",LAN2,name,[lan],"Echo, priest hunts",f"Before the {key} fight, after bs_hunt_{key}_pre, if the player holds at least two Lantern Road Gifts")
    one(f"ec_hunt_{key}_iron",f"Echo: {name}, before the fight, to an Iron-leaning player.",IRON2,name,[iron],"Echo, priest hunts",f"Before the {key} fight, after bs_hunt_{key}_pre, if the player holds at least two Iron Road Gifts")
# witness: a later priest has heard what the player did to an earlier one
W={"varn":("the Almoner",("They say the Almoner's ledger is worth nothing now, and her people walked out of the hall.","They say the Almoner's ledger changed hands, and her people wait for new orders.","They say every debt in the lower lattice answers to you now.")),
   "kessel":("the Shepherd",("They say the Shepherd's pens stand open and the lines went slack.","They say the Shepherd's pens are a convoy asset now.","They say the Shepherd's pens went back to his buyers.")),
   "ondrak":("the Mender",("They say the Mender's tanks run clear.","They say the Mender's formula is in a box nobody will open.","They say the Mender's creatures turn their heads when you call.")),
   "ruhl":("the Reader",("They say the Reader's stolen pages went home to the archive, one shelf at a time.","They say the Reader's clauses are sealed in the Scholars' vault.","They say you kept the Reader's clauses, and read them.")),
   "saur":("the Chandler",("They say the lower Ring has power again.","They say every crystal line in the city answers to you.","They say the city stays dim, and the savings are yours."))}
REACT=("Generous. It buys you nothing here.","Practical. I can respect that.","Now that is a language I speak.")
for key,(title,ls) in W.items():
    for i,(out,flag) in enumerate(zip(("lantern","iron","dark"),("stand_lantern","stand_iron","stand_dark"))):
        one(f"ec_witness_{key}_{out}",f"Echo: a later priest has heard what the player did to {title} ({out}). The speaker is whichever priest is being fought; never plays for the priest whose own flag it is.",[f"cult.{key}.{flag}"],"{speaker}",
            [ls[i],REACT[i]],"Echo, priest hunts",f"Before a later hunt's fight, once per earlier priest, if cult.{key}.{flag}; the speaker is the priest now being fought, and not {title}")
# origins and the hunts
one("ec_hunt_varn_orphan","Echo: the Almoner knows a stair child.",["origin.orphan"],"Ysolde Varn, the Almoner",
    ["I fed you when you came up that stair. You ate three rolls and said thank you twice.","I keep the count of everyone I've fed. It's the only count I trust."],"Echo, priest hunts","Before the Almoner fight, after her pre-line, if origin.orphan")
one("ec_hunt_kessel_escaped","Echo: the Shepherd and a person who counted steps to a shelter.",["origin.escaped"],"Radomir Kessel, the Shepherd",
    ["You've worn a collar. I can see where it sat. I put better ones on mine.","It's an old argument. You'll want to win it with a blade."],"Echo, priest hunts","Before the Shepherd fight, after his pre-line, if origin.escaped")
one("ec_hunt_saur_family","Echo: the Chandler and a child who was sent out with a coin.",["origin.family"],"Mathilde Saur, the Chandler",
    ["Someone left a lamp in a window for you, once. A latch, a lamp, a coin.","I know what a light left on is worth. I put a price on all of them."],"Echo, priest hunts","Before the Chandler fight, after her pre-line, if origin.family")

# romance: the commit used to change nothing afterwards; these carry it past the night scene
RM={"saiya":("Saiya","Saiya",
        ["You slept. I counted. You do that, you sleep like a person who's been told the road is safe.","Don't tell the others I counted."],
        ["Whatever's on the other side of that gate, I'd like to come back and be insufferable about it with you.","That's all. Go on."]),
    "kaelin":("Kaelin Windreed","Kaelin Windreed",
        ["Morning. I took your watch. Don't make the face.","The Shards are quiet when you're near. I noticed before I admitted it."],
        ["I've been thinking about after. A house with a roof that doesn't shake. Is that stupid?","Good. Then it's decided."]),
    "lirael":("Lirael Mossvein","Lirael Mossvein",
        ["I pressed a leaf in your journal. Don't look. It'll make sense when it dries.","I never thought I'd keep anything twice."],
        ["If the gate takes me, the leaf is the only thing I'd want you to keep.","So don't let it take me. Deal?"]),
    "rhen":("Rhen Windmane","Rhen Windmane",
        ["The herd's settled. So am I, more or less. You're good for my pulse and bad for my sleep.","Don't let it go to your head."],
        ["If we go through that gate, I'd rather go through it beside you than behind.","Beside, then. That's how I run."]),
    "wade":("Wade Merrick","Wade Merrick",
        ["I used to be good at being alone. You've ruined it. Thank you, I think.","Stop smiling. I'm trying to be solemn."],
        ["Whatever I was before the Seal Break, I'm yours now. I want that said out loud once, before the gate.","Right. Let's go."])}
for key,(who,nm,camp,gate) in RM.items():
    one(f"ec_romance_{key}_camp",f"Echo: {who} after the commit, at rest. The commit used to change nothing later.",[f"romance.{key}"],nm,camp,"Echo, camp talks",f"At rest with {who}, once, in Act 4 or Act 5 after the commit night, if romance.{key}")
    one(f"ec_romance_{key}_gate",f"Echo: {who} before the final gate, if the romance stands.",[f"romance.{key}"],nm,gate,"Echo, the final gate",f"At the last camp before the final gate, once, if romance.{key}")

# ---------- Endings read-through (2026-12-03): gaps found when the nine endings were read as a player ----------
conv("ep_afterlight_unlit","Echo: Afterlight for a player who never lit the wick in the Prologue. Replaces ep_afterlight when !fest.lit_wick (the base file now needs fest.lit_wick).","wick",[
 N("wick","Lamp-tender","You never got to light one, did you. That night went wrong first. Here.",options=[O("Light it.","lit",set=["epilogue.ring_relit"])]),
 N("lit","Lamp-tender","She's old now. She watches the flame catch and doesn't say anything else.")],
 "Echo, Epilogue opening","Epilogue opening in the Ring (not after Damnation), if !fest.lit_wick","Lamp-tender",need=["!fest.lit_wick"])
one("ep_vessel_dusk_player","Echo: the Watch, after ep_vessel_player. The vessel keeps watch for ever: this is where the player sees it.",["ws.seal.vessel=player"],"Narration",
    ["At dusk the white line in the sky comes to you through any window, like a held breath.","You answer it. That is the work now, and it is not heavy. The seam stays quiet because someone is there."],
    "Echo, Epilogue","Epilogue, after ep_vessel_player, once, if ws.seal.vessel=player")
one("ep_vessel_dusk_companion","Echo: the Parting, after ep_vessel_<id>. The vessel keeps the seam and the player sees it from the street.",["ws.seal.vessel=rhen|ws.seal.vessel=kaelin|ws.seal.vessel=lirael|ws.seal.vessel=saiya"],"Narration",
    ["At dusk they stop whatever they're doing and turn to the window, half a second before the light changes.","They never say what it asks. They answer it every evening, and the seam stays closed. You wave from the street. They wave back without looking away."],
    "Echo, Epilogue","Epilogue, after ep_vessel_<id>, once, if a companion is the vessel")
one("ec_crown_redemption","Echo: Redemption at the stone. The player walked in with empty hands, so the crown scene is quieter.",["ws.ending=redemption"],"Temple keeper",
    ["You walked into the seam with nothing, and walked back out. People noticed.","Nobody will press a crown on you. A few might hand you a broom. That isn't an insult here."],
    "Echo, Epilogue","Epilogue, after ep_crown_council's first line, once, if ws.ending=redemption")
for k,t in (("window",["The stair was dark and the seal wasn't ready. Nothing you carried was a match for it.","So it stopped playing."]),
            ("city",["The lamps went out all through Act 4, district by district. By the time you reached the window, there was no city left to answer for.","There was nothing left to hold on to."]),
            ("seal",["Four of the Cult's priests were still alive when the seal broke, and the race to stop it was lost. It opened at full strength.","The window only finished what the ground had already agreed to."])):
    one(f"ec_unmaking_why_{k}",f"Echo: why the world ended, shown on the first New Game+ wake after the Unmaking ({k}). The flag is kept in the profile like ngplus.seen and is set by the code that fires the Unmaking.",[f"ngplus.unmaking.{k}"],"Narration",t,
        "Echo, New Game+ wake",f"After ng_wake's echo line, once, on the first run after the Unmaking, if ngplus.unmaking.{k}")
ER={"saiya":"She stays after the lamps are lit. She says she is counting stock. She isn't.",
    "rhen":"He doesn't go back to the herd until noon. He says the weather held him up. There was no weather.",
    "lirael":"At dusk she walks you to the new planting and sets your hand beside hers on the bark. It is already taller than either of you hoped."}
for k,t in ER.items():
    one(f"ec_evening_{k}_romance",f"Echo: the evening with {k}, if the romance stands (fade to black with implications).",[f"ws.epilogue.with={k}",f"romance.{k}"],"Narration",[t],"Echo, Epilogue",f"After ep_evening's {k} line, once, if ws.epilogue.with={k} and romance.{k}")
one("ec_evening_kaelin_romance","Echo: the evening with Kaelin, if the romance stands and the Shards still sing.",["ws.epilogue.with=kaelin","romance.kaelin","!ws.seal.vessel=kaelin"],"Narration",
    ["She plays you one more Shard she must have made that week. It is the grove, and a second figure beside the girl. You know who it is."],"Echo, Epilogue","After ep_evening's Kaelin line, once, if ws.epilogue.with=kaelin and romance.kaelin and Kaelin is not the vessel")
one("ec_evening_kaelin_romance_glass","Echo: the evening with Kaelin, romance, and Kaelin is the vessel (the Shards are glass).",["ws.epilogue.with=kaelin","romance.kaelin","ws.seal.vessel=kaelin"],"Narration",
    ["She hums the grove for you with no Shard to hold it, and you hum the second part. It comes out wrong. It is yours."],"Echo, Epilogue","After ep_evening's Kaelin line, once, if ws.epilogue.with=kaelin and romance.kaelin and ws.seal.vessel=kaelin")
one("ec_wade_home_romance","Echo: Wade's homecoming, if the romance stands. the one who waited for him has him home, and he knows what it cost.",["romance.wade"],"Narration",
    ["Later, when she has gone to put the kettle on, he holds your eyes a moment and bows his head, once.","Then he laughs, which you have heard him do twice."],"Echo, Epilogue","After ep_wade_home's last line, once, if romance.wade")
one("ep_stair_descent","Echo: Ascension, the climb back down (endings read-through note 2, closed 2026-12-03). Reads ws.ending.cycle (the build keeps ws.ending=best for Ascension).",["ws.ending.cycle=ascension"],"Narration",
    ["You come down the stair one step at a time. None of them stays lit behind you.","At the bottom your companions are where you left them, and nobody asks what it was like."],
    "Echo, Epilogue","After cs_end_ascension and before ep_afterlight, once, if ws.ending.cycle=ascension")
write(["/mnt/project-files/v9-plan/scripts/echoes","/home/user/oriid-s-obsidian-library/Claude/scripts/echoes"],"Echoes: reactive scenes for second playthroughs, when each plays","PLAY_WHEN.md")
