# Companion arcs, filled out: the missing arc beats, a personal (loyalty) quest for each companion, romance tracks, reactions to Heart and
# virtue choices, and farewell and death lines. Design: Claude/story/Companion_arcs_v1_OPTION.md and Companion_arcs_v2_OPTION.md.
# Flags: companion.<id>.loyal (personal quest done), romance.<id>.spark (romance.py's commit needs it), companion.<id>.left, companion.<id>.dead.
# Wade never speaks (canon): his lines are gesture cards, except his one Epilogue word to Katrina. Every line is a placeholder for Luna.
from lib import *
import lib
NAME={"saiya":"Saiya","rhen":"Rhen Windmane","kaelin":"Kaelin Windreed","lirael":"Lirael Mossvein","wade":"Wade Merrick"}
def talk(id, comment, who, lines, scene, when, opts=None, tail=None, speaker=None):
    nodes=[]
    for i,l in enumerate(lines):
        last=i==len(lines)-1
        if last and opts: nodes.append(N(f"n{i}",who,l,options=[O(o[0],o[1],**(o[2] if len(o)>2 else {})) for o in opts]))
        else: nodes.append(N(f"n{i}",who,l,next=None if last else f"n{i+1}"))
    for k,v in (tail or {}).items(): nodes.append(N(k,v[0],v[1],next=v[2] if len(v)>2 else None))
    conv(id,comment,"n0",nodes,scene,when,speaker or who)
# ================= The arc beats still missing (Companion arcs v1) =================
talk("cb_saiya_test","Saiya's Test (Act 2 to 3). Lantern: buy her cheap stock and let her keep her pride. Iron: press her for the lab before she's ready. She tells either way.","Saiya",[
 "Business is bad. Don't look at me like that. Business is fine. I'm fine.",
 "I've got two crates of good stock and one of rubbish. The rubbish is cheap. Guess which one I need to move."],"Saiya's arc: Test","Act 2 to 3, at her cart after cb_saiya need (a2_aqua_mercy_saiya)",
 opts=[("I'll take the cheap crate. Full price.","lantern",{"road":"lantern","heart":"good"}),("Never mind the crates. Where's the lab?","iron",{"road":"iron"})],
 tail={"lantern":("Saiya","You overpaid for rubbish to be polite. That's the worst trade I've ever seen. ...The lab's under the Warrenrow digs. Black tanks. I'll take you."),
       "iron":("Saiya","She looks at you as if you'd hit her. Then she tells you anyway. Under the Warrenrow digs. Black tanks. A man who hummed. Don't ask me again.")})
talk("cb_kaelin_need","Kaelin's Need (Act 3): she wants the First King's whole memory, and fears it is a lie.","Kaelin Windreed",[
 "The Matron says the First King's memory is a gift. Something that big doesn't come as a gift.",
 "Every Shard I've heard of him is too clean. People aren't clean. Kings least of all.",
 "Help me find all of it. If it's a lie, I want the whole lie."],"Kaelin's arc: Need","Act 3, after a3_kaelin_meet, at the Whispering Shrine")
talk("cb_lirael_need","Lirael's Need (Act 3): the Veil's Wound is spreading, and the Verdant Heart shows what Focusing was meant to be.","Lirael Mossvein",[
 "Put your hand on it. The Heart. Don't be afraid, it only beats once a season.",
 "Feel that? That's what your power was meant for. Growing. Somebody took it and taught it to burn.",
 "The Wound is a pace wider every night. I can't close it alone. I'm asking. I don't ask."],"Lirael's arc: Need","Act 3, after a3_lirael_meet, at the Verdant Heart")
# ================= Personal quests (loyalty). Done sets companion.<id>.loyal =================
PQ={"saiya":("The Hummer",[
  ("pq_saiya_1","Start: after camp talk 2 ('Black tanks. A man who hummed.'), Saiya says the man is alive.",["He's alive. The man who hummed. I mean his song is. I heard it in the Daymarket, from a boy buying sugar like a person.","I want to look at him. That's all. I want to look at him while he knows who I am."],"After ct_saiya_2 and her Test, at her cart"),
  ("pq_saiya_2","Middle: the Hummer is a young clerk who keeps the tanks in the Mender's lab. Saiya's own lab is long gone (she killed everyone in it when she escaped, 95 years ago; Saiya canon v1.1, Oriid direct). He hums the song the old keepers hummed, and he knows her number from the Cult's book.",["He's young. He wasn't born when I got out. He hums the same song.","He said my number. Not my name. They still keep the book."],"At the clerk's rooms in Inkward (the Mender's tank-keeper)"),
  ],("pq_saiya_3","End, a choice: what Saiya does with the Hummer. Sets companion.saiya.loyal either way.",["He's crying. He says he only kept the tanks warm. He says he was kind to them.","He was. That's the worst part. What do I do with a kind man who keeps children in tanks?"],
   [("Tell him your name. Then leave.","name",{"set":["companion.saiya.loyal","pq.saiya.name"],"heart":"good"}),("Make him tell the Guard everything.","guard",{"set":["companion.saiya.loyal","pq.saiya.guard"]}),("That's yours to decide.","hers",{"set":["companion.saiya.loyal","pq.saiya.hers"]})],
   {"name":("Saiya","Saiya. It's Saiya. Remember it properly this time.","name_out"),"name_out":("Narration","Outside, she breathes for a long time.","name_end"),"name_end":("Saiya","That was cheap. I thought it would cost more."),
    "guard":("Saiya","He'll tell them everything. He's the sort. And I'll never have to wonder if I let him off. Thank you for being the hard one."),
    "hers":("Saiya","She sits down across from him and says nothing for an hour. Then she buys him a cake and leaves. Don't ask me. I don't know either.")})),
 "rhen":("The Riders' Road",[
  ("pq_rhen_1","Start: after camp talk 3, Rhen finds a rider's token in a Pack Hunter's den, from the riders who went out before the barrier fell.",["This is a rider's knot. My great-great-grandmother tied these. Nobody's tied one like it in a hundred years.","Somebody came back through the storm. Or something carried this back."],"After ct_rhen_3, in a Pack Hunter den on the Reach"),
  ("pq_rhen_2","Middle: the token leads to the Hem, the edge storm's skirt, and a rider's camp, long empty, inside the storm's edge.",["They camped here. Right here, with the White Wall at their backs. They were coming home.","Look. They made it this far. Then the barrier fell, and this far was as far as they got."],"At the Hem, in the edge storm's skirt (glass-dust; leave within 2 minutes)"),
  ],("pq_rhen_3","End, a choice: what Rhen takes home. Sets companion.rhen.loyal either way.",["Their names are cut into the tent pole. Nine. Hers is the first.","The Clans tell it as a song about riders who never came back. It should be a song about riders who nearly did."],
   [("Take the pole home. Change the song.","pole",{"set":["companion.rhen.loyal","pq.rhen.pole"],"heart":"good"}),("Leave it. They were nearly home here.","leave",{"set":["companion.rhen.loyal","pq.rhen.leave"]})],
   {"pole":("Rhen Windmane","The Khaness will hate it. She hates new verses. She'll sing it anyway. She'll cry and say it's the dust."),
    "leave":("Rhen Windmane","He ties his own knot beside theirs. Nearly home. That'll do for a verse.")})),
 "kaelin":("Her Mother's Last Day",[
  ("pq_kaelin_1","Start: camp talk 4 ('My mother's last day. Not yet. Ask me again.'). After the Oath, asked again, she agrees to play it.",["You asked again. You're the only one who ever has.","There's a Shard. Her last day. I've carried it eleven years. I need someone there who isn't me."],"After ct_kaelin_4 and a3_oath_kaelin, at rest"),
  ("pq_kaelin_2","Middle: the Shard needs the grove where it was found, in a Chime Storm. The memory plays: her mother was a Grove Warden who heard the Cult under the listening post.",["She's singing. She used to sing to the Shards to calm them. I'd forgotten.","She heard them digging. Under the post. She went down to listen closer."],"At the old listening post during a Chime Storm (rq_groves_3 place)"),
  ],("pq_kaelin_3","End, a choice: the Matron knew and never told Kaelin. Sets companion.kaelin.loyal either way.",["The Matron was there. In the memory. She told my mother not to go down. Then she told me my mother fell.","Eleven years. She raised me on a kind lie."],
   [("Tell the Matron you know. Together.","face",{"set":["companion.kaelin.loyal","pq.kaelin.faced"],"heart":"good"}),("Keep it. The lie kept you safe.","keep",{"set":["companion.kaelin.loyal","pq.kaelin.kept"]})],
   {"face":("Kaelin Windreed","The Matron doesn't deny it. She says she couldn't bear for me to hear the Cult in my mother's last breath. ...She's old and frightened, like everyone in the Shards. Like everyone in the Shards."),
    "keep":("Kaelin Windreed","I'll keep it. Not for her. For the girl she lied to. She needed it then. I don't now, and that's enough.")})),
 "lirael":("The Four I Can't Help",[
  ("pq_lirael_1","Start: camp talk 3 ('Nine in the healing houses. Four I can't help.'). The four are coughing black: the Mender's sludge.",["Four of mine are coughing black. It's not sickness. It's in them like a root.","Everything I know grows things. This needs something taken out."],"After ct_lirael_3, at the canopy village healing house"),
  ("pq_lirael_2","Middle: a cure needs a Mender lab notebook (Aqua cleansing works only with the formula). At the Mender's old lab or his hunt site.",["His hand's so neat. He wrote 'patient' next to each tank. Patient.","Here. The sludge takes root in the lungs. If you can draw it out while I hold them still..."],"At the Mender's lab (rq_rf_5) or his hunt site, after the Mender hunt"),
  ],("pq_lirael_3","End, a choice: the cure works on three of the four, and the fourth's lungs are too far gone. Sets companion.lirael.loyal either way.",["Three are breathing clean. The fourth... Ash is too far in. If we draw it out, she goes too. If we leave it, she has a season.","She's eight."],
   [("Give her the season.","season",{"set":["companion.lirael.loyal","pq.lirael.season"],"heart":"good"}),("Ask Ash.","ask",{"set":["companion.lirael.loyal","pq.lirael.asked"]})],
   {"season":("Lirael Mossvein","A season. We'll fill it. She wants to see the sea. We're going to need your skiff friend."),
    "ask":("Lirael Mossvein","She asked to see the sea first. Then she'd decide. ...You let an eight-year-old choose her own death. I don't know if I'll forgive you. I know she would.")})),
 "wade":("The Name Spared",[
  ("pq_wade_1","Start (Act 4, Good branch, after the Oath): Wade leads the player to Katrina's door and stops. Gesture card.",["Wade stands at Katrina's door with his helm under his arm. He doesn't knock.","He looks at you. It's the first time you've seen him ask for anything."],"After the Wade oath, at Katrina's house in Old Castle Town"),
  ("pq_wade_2","Middle: Katrina opens the door. She speaks; he doesn't.",["You came back with your face on.","Twelve years. I learned to sleep on the left side of the bed. Now look."],"Katrina's house"),
  ],("pq_wade_3","End, a choice: what the player says for him, since he won't. Sets companion.wade.loyal either way.",["He won't speak. He never could, after them. You've walked with him. Tell me what he is now."],
   [("He's the man who saved the child on the stair.","stair",{"set":["companion.wade.loyal","pq.wade.stair"],"heart":"good"}),("That's his to show you.","show",{"set":["companion.wade.loyal","pq.wade.show"]})],
   {"stair":("Katrina","Then he's still the man I was going to marry. That's all I needed. ...She takes his hand. He lets her."),
    "show":("Katrina","Katrina waits. Wade sets his sword down at her door, the way he did at your feet. Katrina: Well. That's a start.")}))}
for cid,(title,steps,end) in PQ.items():
    who=NAME[cid]
    for sid,comment,lines,when in steps:
        talk(sid,f"{title}, {comment}",who if not "Katrina opens" in comment and cid!="wade" else ("Katrina" if "Katrina opens" in comment else "Wade Merrick (gesture card)"),lines,f"{who}'s personal quest",when)
    sid,comment,lines,opts,tail=end
    talk(sid,f"{title}, {comment}","Katrina" if cid=="wade" else who,lines,f"{who}'s personal quest","At the end of the personal quest",opts=opts,tail=tail)
# ================= Romance tracks: the spark (romance.<id>.spark, needed by rm_<id>_commit) and one night after the commit =================
RM={"saiya":("It's late. She's doing her books by lamplight and getting the sums wrong on purpose so you'll correct them.","She lets you. She doesn't look up. You'd make a terrible merchant. You're honest about the wrong things.",
   ["The night before the hunt, she sits on the roof with you and doesn't sell you anything. Not one thing.","She says that's how you'll know.","Below, the last lamp on the street goes out. She looks at you the way she looks at a price she has decided to pay.","She takes your hand and leads you in, and the shutter comes down behind you.","In the morning she is up first, counting. Your side of the ledger is blank. She says it's the one entry she doesn't mind owing."]),
 "rhen":("He's teaching you a rider's knot and won't let go of your hands when you've learned it.","Again. You've got it wrong. He hasn't. He's smiling at the sky.",
   ["He takes you up in the Sky Sentinel Grove at night and names every star the Clans use. He makes half of them up. You can tell which.","He wants you to.","Later he stops naming them. His hand is at the back of your neck, and he asks, very quietly, whether you want to stay up here.","The wind takes the rest. The horses stand very still, the way they do when someone has told them to.","At dawn he is still awake, and he has made up one more star. It's you. He admits it's the worst one yet."]),
 "kaelin":("She hands you a Shard she's never played for anyone. It's a girl laughing in a grove. It's her.","That's the only memory I have that's mine. I wanted someone else to have it too.",
   ["She sits close enough that the Shards at her belt go quiet, one by one.","She says it's the first silence she's ever liked.","She takes the last Shard off her belt and sets it face down, then lays your hand over her heart so you can feel it isn't a song.","The tent flap falls. For once nothing is playing.","In the morning every Shard on her belt is out of order, and she doesn't fix them. She says some things should stay where they were dropped."]),
 "lirael":("She plants something at your feet in the camp while you're asleep. In the morning it's flowered.","It's a weed. Don't look so pleased. ...It's a weed I chose.",
   ["In the canopy room she shows you the oldest tree's rings, a ring for every year, and puts your hand on the outermost.","This one's ours, she says. It isn't finished.","The leaves above close like a hand. The room goes green and dim and warm.","She unpins her hair, and the moss on the walls glows a little brighter, as if it were listening.","At first light there's a pressed leaf by your boot, with two small dents where fingers held it. She says she doesn't remember leaving it."]),
 "wade":("He's polishing his gauntlets by the fire. He stops, and hands you one, and waits.","It's warm from his hand. He goes back to the other one.",
   ["He takes off his armour for the first time in front of you. It takes a long time.","Under it, every scar is old, and none of them on his face.","He sets the last piece of plate on the stone with care, as if it might wake someone.","He asks if you're sure. He asks twice. The second time he is smiling, which you have seen perhaps three times. The fire goes down.","In the morning the armour is where he left it. He is still beside it, and for the first time you have seen him sleep."])}
# Luna's romance voice sheet (Team/Luna/Romance_voice_sheet_v1_PROPOSED.md), spark stay and goodnight, applied in the 12/03 wording pass.
NA_="Narration"
SPARK_STAY={"saiya":(NA_,"The fire burns down. She quotes you a price for the evening. Then she laughs at herself and takes it back."),
 "rhen":(NA_,"The fire burns down. He tells the sky a joke it doesn't laugh at."),
 "kaelin":(NA_,"The fire burns down. She listens to it go."),
 "lirael":(NA_,"The fire burns down. She banks the last coals with a stick and leaves one glowing."),
 "wade":(NA_,"The fire burns down. His gauntlet comes off slowly and lies between you.")}
SPARK_BYE={"saiya":("Saiya","Goodnight. No charge."),
 "rhen":("Rhen Windmane","Same time tomorrow. As if there were another time."),
 "kaelin":(NA_,"She says your name quietly once, as if checking it's still there."),
 "lirael":("Lirael Mossvein","Sleep. It will all still be here. So will I."),
 "wade":(NA_,"He nods once, lower than usual. Then he keeps watch at the edge of the light.")}
for cid,(a,b,night) in RM.items():
    who=NAME[cid]
    sp=who if cid!="wade" else "Wade Merrick (gesture card)"
    talk(f"rm_{cid}_spark",f"Romance, the spark with {who}. Sets romance.{cid}.spark, which rm_{cid}_commit needs. Never a gate.",who,[a,b],"Romance track",
         f"At rest after {who}'s Test, bond tier 2 or more, not romance.{cid}.closed",
         opts=[("Stay a while.","stay",{"set":[f"romance.{cid}.spark"]}),("Goodnight.","bye")],
         tail={"stay":SPARK_STAY[cid],"bye":SPARK_BYE[cid]},speaker=sp)
    # 2026-12-03: the full night scene now comes from romance_scenes.py (same id, folder romance_scenes/); this short form is kept here for history only.
    if 0: talk(f"rm_{cid}_night",f"Romance, one night with {who} after the commit (romance.{cid}), in Act 4 before the Seal Break. Fade to black with implications [Oriid Direct - 20:05 - 12/02/2026]: suggestive staging and lines, the cut comes before anything is shown, no nudity, adults only. The last line is the morning after.","Narration",night,"Romance track",
         f"Act 4, at rest, with romance.{cid}, once; fade to black at the fourth line, play the last line as the morning",speaker=sp)
    talk(f"rm_{cid}_strain",f"Romance under strain: the Heart band falls to evil while romance.{cid}. {who} pulls back. If it reaches absolute_evil, romance.{cid} clears.",who,
         [{"saiya":"I know what you're doing. I used to sell to people like this. I'm not selling to you.","rhen":"You're riding somewhere I can't follow. Turn round while there's still road.","kaelin":"Your voice has changed. I hear it in every Shard you touch now. I don't like the new one.","lirael":"You smell of ash. You didn't, once.","wade":"He doesn't take your hand at the fire tonight. He sits where he can see you."}[cid]],
         "Romance track",f"First time ws.heart.band drops to evil with romance.{cid}",speaker=sp)
# ================= Reactions to Heart and virtue choices =================
# Band shifts (ws.heart.band up or down a step), and each companion's own virtue pair, read from heart.json's pair field on a major choice.
VIRT={"saiya":("aqua","Kindness","Envy","You gave that away and didn't count it. Who taught you that? Not me.","You wanted what they had, so you took it. I know that look. I wore it in a tank."),
 "rhen":("volt","Diligence","Sloth","You finished it. The long way. The Clans would give you a horse for that.","You left it half done. Somebody else will pay for the rest of that road."),
 "kaelin":("thrum","Charity","Greed","You gave without keeping a tally. The Shards will remember you for that.","You took more than your share. They'll remember that too. Shards don't forgive."),
 "lirael":("pyre","Temperance","Gluttony","Only what you needed. The forest noticed. So did I.","You burned it all because you could. Nothing will grow there for a long time."),
 "wade":("hoarfrost","Chastity","Lust","Wade lays a hand flat on his breastplate over the heart. He nods once.","Wade turns his head away, the way he did when the Cult made him watch.")}
for cid,(pw,v,s,good,bad) in VIRT.items():
    who=NAME[cid]; sp=who if cid!="wade" else "Wade Merrick (gesture card)"
    talk(f"rx_{cid}_virtue",f"{who} reacts to a major choice on their own pair ({pw}: {v}) taken the virtue way.",who,[good],"Companion reactions",f"After a heart.json major choice with pair={pw} picked good, {cid} present",speaker=sp)
    talk(f"rx_{cid}_sin",f"{who} reacts to a major choice on their own pair ({pw}: {s}) taken the sin way. Counts double toward their leaving (anti-virtue weighs -2).",who,[bad],"Companion reactions",f"After a heart.json major choice with pair={pw} picked bad, {cid} present",speaker=sp)
BAND={"saiya":("You're getting better. Don't let it go to your head. It goes straight to the prices.","You're getting worse. I can smell it on you, like cheap tallow."),
 "rhen":("The Reach sings about people like you now. The good verses.","There's a verse going round about you. It isn't kind. I didn't stop them singing it."),
 "kaelin":("Your voice in the Shards is getting warmer.","Your voice in the Shards is getting colder. I've started turning them off."),
 "lirael":("Something in you is growing. Water it.","Something in you is rotting. Cut it out while you can still reach it."),
 "wade":("Wade walks a little closer behind you now.","Wade walks a little further behind you now.")}
for cid,(up,down) in BAND.items():
    who=NAME[cid]; sp=who if cid!="wade" else "Wade Merrick (gesture card)"
    talk(f"rx_{cid}_band_up",f"{who} when ws.heart.band rises a step.",who,[up],"Companion reactions",f"The first rest after ws.heart.band rises, {cid} in party",speaker=sp)
    talk(f"rx_{cid}_band_down",f"{who} when ws.heart.band falls a step. At evil, a companion near leaving says so; see fw_<id>_leave.",who,[down],"Companion reactions",f"The first rest after ws.heart.band falls, {cid} in party",speaker=sp)
# ================= Farewell and death =================
# dying: before the oath, outside the healing zone, death is for good. taken: after the oath, a Cult kill pulls the soul toward the prison.
# claimed: back from the soul rest. leave: the Heart falls too far (Hollow run, or evil with their sin taken twice).
FW={"saiya":("Don't haggle over me. I'm not worth what you'd pay. ...Sell the cart. Overcharge them.",
             "It's pulling. Somebody's pulling. Come and get me before they finish the sale.",
             "You came. Of course you came. You never could walk past a bad deal.",
             "I'm leaving. I know what I'm walking away from, because I've walked away from it before. Don't follow."),
 "rhen":("Tell the Khaness I rode. She'll know the rest.",
         "There's a wind under me, and it isn't mine. Find me. Fast.",
         "Took you long enough. I was getting bored of the dark.",
         "I'm taking the long road home. Alone. Don't make me say why."),
 "kaelin":("It's so quiet. I always wanted it quiet. I didn't want it like this.",
           "They're singing to me. The wrong song. Make them stop.",
           "I heard you coming a mile off. You're very loud when you're afraid.",
           "I can't listen to your voice anymore. I'm going back to the Groves. The Shards there still lie kindly."),
 "lirael":("Plant me somewhere it rains.",
           "There's something down here that wants to eat the roots. Hurry.",
           "Everything grows back. Even me. Even you, maybe.",
           "I won't watch you burn the rest. The Veil needs me more than you do now."),
 "wade":("Wade puts his sword in your hand and closes your fingers round it.",
         "The last thing you see is his helm turning toward the moon, like a man hearing his old name called.",
         "He stands up out of the dark at the soul rest and, for the first time, he laughs. No sound. You see it.",
         "Wade lays his sword at your feet, the way he swore, and walks away from it.")}
for cid,(dying,taken,claimed,leave) in FW.items():
    who=NAME[cid]; sp=who if cid!="wade" else "Wade Merrick (gesture card)"
    talk(f"fw_{cid}_dying",f"{who}'s last words: killed before the oath, outside the healing zone. Death is for good. Sets companion.{cid}.dead.",who,[dying],"Farewell and death",f"{cid} falls before companion.{cid}.oath, outside the healing band",speaker=sp)
    talk(f"fw_{cid}_taken",f"{who} killed by Cult black after the oath. The soul is pulled toward the prison; the claim becomes a rescue at a Cult site.",who,[taken],"Farewell and death",f"{cid} killed by a Cult kill after companion.{cid}.oath",speaker=sp)
    talk(f"fw_{cid}_claimed",f"{who} brought back from their soul rest after the claim trial.",who,[claimed],"Farewell and death",f"After {cid}'s claim trial is passed at their soul rest",speaker=sp)
    talk(f"fw_{cid}_leave",f"{who} leaves the party: a Hollow run, or ws.heart.band evil with their own sin taken twice. Sets companion.{cid}.left; clears romance.{cid}.",who,[leave],"Farewell and death",f"At the next rest after the leave condition is met, {cid} in party (never on a Radiant run)",speaker=sp)
lib.write(["companions","/mnt/project-files/v9-plan/scripts/companions"],"Companion arcs: when each conversation plays","PLAY_WHEN.md")
