# City works story layer (Oriid's gold sink: funding the city's works). 2026-12-04, story thread. DRAFT.
# Data from the quests thread: /mnt/project-files/v9-quests/glue/city_works.json (tools/gen_city_works.py, patch 0025):
# eight works, flags works.<id>.<n> when stage n stands, works.given after the first gift, works.patron when all stand;
# event CityWorks.Finished(id, stage). The player funds them at the Council Hall ledger.
# Writes:
#   quest_talk/cw_*.json      the works clerk (Odile Pask) at the ledger, each work's petitioner (who asks), and the
#                              petitioner's thanks as each stage stands.
#   text/city_works_lines.json stage "says" lines (to replace the quests thread's), bronze plaques per stage, companion
#                              reactions per work and at patron, and the slide text the ending slides use.
#   text/townsfolk_news.json   the AI thread's gossip file rewritten in its shape, plus works_<id> news kinds.
import os, re, sys, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, BAD, no_three
HERE=os.path.dirname(os.path.abspath(__file__))
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r",r"\bcolou?r",r"\bcombo\b",r"\bblood",r"\bposture\b",r"\blamp-?bearer\b",
  r"\b(north|south|east|west)",r"\b(Celestial|prison|vessel|Unknown|Ramiris|regression|moons?)\b",
  r"\b(temperance|chastity|diligence|kindness|charity|humility|patience)\b",r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b",
  r"\b(oil|petroleum|coal|gas)\b"]]
ERR=[]; NL=0
def lint(k,t,cap=170):
    global NL; NL+=1
    try:
        for b in X: assert not b.search(t),(k,t,b.pattern[:24])
        no_three(k,t); assert len(t)<=cap,(k,len(t),t)
        if "Wade" in t: raise AssertionError((k,"Wade named",t))
    except AssertionError as e: ERR.append(e.args)
def walk(k,v):
    if isinstance(v,str): lint(k,v)
    elif isinstance(v,list): [walk(f"{k}[{i}]",x) for i,x in enumerate(v)]
    elif isinstance(v,dict): [walk(f"{k}.{a}",b) for a,b in v.items() if a not in ("who","note","about","status")]

CLERK="Odile Pask"
def talk(fid,comment,seq,when,who,need=None,opts=None):
    nodes=[]
    for i,(w,t) in enumerate(seq):
        lint(fid,t); last=i+1==len(seq)
        nodes.append(N(f"n{i}",w,t,next=None if last else f"n{i+1}",options=opts if last and opts else None))
    if opts:
        for o in opts: lint(fid,o["text"]); o["goto"]="z"
        nodes.append(N("z",who,{"Odile Pask":"The ledger's open whenever the Hall is."}.get(who,"Thank you for listening, at least.")))
        lint(fid,nodes[-1]["line"])
    conv(fid,comment,"n0",nodes,"City works",when,who,need=need)

# ---- the works clerk at the Council Hall ledger
talk("cw_clerk_intro","The works clerk explains the ledger (first time the player opens CITY WORKS, or speaks to her).",
 [(CLERK,"Odile Pask, clerk of works. You've found the ledger. Most people walk straight past it."),
  (CLERK,"Every lamp and well and wall in this city was paid for by someone. Lately that someone is nobody."),
  (CLERK,"Give what you like. I write it down, the crews start in the morning, and nobody is allowed to steal it. I check.")],
 "At the Council Hall ledger, Act 2 on, first visit",CLERK,need=["!works.given"],
 opts=[O("Who decides what gets built?",None),O("I'll look at the ledger.",None)])
talk("cw_clerk_first_gift","The clerk after the first gift (works.given).",
 [(CLERK,"Your name's in the book. In ink. The Council will pretend it was their idea by Bellday."),
  (CLERK,"Come and see it when it stands. People like to thank someone, and they never know who.")],
 "Next time the player speaks to her after works.given",CLERK,need=["works.given"])
talk("cw_clerk_patron","Every work stands (works.patron).",
 [(CLERK,"Every page closed. I've kept this ledger nineteen years and I've never closed a page."),
  (CLERK,"The Council voted you a title. Patron of the City. It comes with a chair nobody sits in and a very good hat."),
  (CLERK,"Thank you. I mean it. Now please go away so I can cry in private.")],
 "Next time the player speaks to her after works.patron",CLERK,need=["works.patron"])

# ---- each work: who asks, and their thanks as each stage stands
W={
 "lamps":dict(who="Arno, lamp-trimmer",where="on a ladder in the Lumen Ring at dusk",
  ask=["Half these posts have been dark since my father trimmed them. The crystals cost money. Money goes elsewhere.",
       "A lit lane is a lane where children walk home. That's all I'm asking for. Lamps.",
       "The clerk at the Council Hall keeps a ledger. Somebody with a full purse could put a word in it."],
  done=["Lanes lit dusk to dawn. I walked my whole round tonight and never once tripped.",
        "Warrenrow's alleys are lit. The cutpurses have taken up honest work. Mostly.",
        "Every street in the city. I stood on the Spine steps and looked down, and I nearly wept. Don't tell anyone."]),
 "wells":dict(who="Mother Senna, well-digger",where="at a dry pump in the Veinworks",
  ask=["This pump has coughed up mud for a year. The Veinworks drink last and burn first.",
       "Wells and cisterns with buckets on the corners. It isn't grand. It's what keeps a street standing when a fire starts.",
       "The Council Hall has a works ledger. Tell them Senna sent you. They'll pretend not to know me."],
  done=["Clean water from a Veinworks pump. The children keep drinking it to make sure.",
        "The cisterns are full. A month of rain under our feet. I've never felt so rich.",
        "A brigade with pumps on wheels. A fire started on the docks today. It lasted as long as a song."]),
 "market":dict(who="Tilda Brack, stall-keeper",where="under a leaking awning in the Civic Heart",
  ask=["Rain gets in the flour, the flour gets in the dye, and the weights get lighter every time it rains.",
       "A roofed hall with honest weights. Every road would come to sell. Prices would fall on their own.",
       "Go and see the works clerk. You look like someone who has more marks than sense."],
  done=["A roof! I sold dry flour in the rain today and laughed at the sky.",
        "Honest weights, stamped by the city. The cheats have moved to the Verge.",
        "Caravans from the far roads, unloading in our hall. I've met people from places I can't pronounce."]),
 "harbour":dict(who="Harbourmaster Quint",where="on the silted quay in the Crown Terraces",
  ask=["The berths are silting up. Big ships see the shallows and sail on to somewhere that cares.",
       "Dredge the berths, give me cranes and a sea wall, and the whole city eats better.",
       "The works ledger is in the Council Hall. I've written to it four times. Perhaps it prefers money."],
  done=["Dredged and deep. Three ships tied up at once this morning. Three!",
        "The cranes can empty a hold before lunch. The porters complain they have nothing to complain about.",
        "The sea wall held through a storm last night. Every ship in the harbour rode it out."]),
 "roads":dict(who="Haddon Ruck, carter",where="beside a broken cart on the Ring's rail road",
  ask=["Every rut on the farm road has my name in it. The rail's dear and the carriages are older than me.",
       "Pave the roads and put wayhouses on them, and the farms and the Verge posts come a day closer.",
       "The clerk at the Council Hall takes gifts for the works. Mine bounced."],
  done=["New carriages on the rail. Cheaper fares. I took a ride just to sit down.",
        "The builders' crews ride out to burned villages now. They were back up in a week. A week!",
        "Paved roads and a warm wayhouse every few hours. I slept in a bed on a delivery. A bed."]),
 "mending":dict(who="Mender Corra Lisk",where="outside a crowded sickroom in Parkside",
  ask=["Thirty sick and eleven beds. The rest wait on the step. Some of them are still waiting.",
       "A House of Mending, paid by the city, so nobody has to choose between the mender and supper.",
       "Odile at the Council Hall keeps the works ledger. She'll write your gift in ink. She always does."],
  done=["A free ward. I turned nobody away today. I'd forgotten what that feels like.",
        "Clean beds and menders who know what they're doing. Fewer funerals this month. Many fewer.",
        "The House stands. Whatever comes, the city has somewhere to carry its hurt."]),
 "walls":dict(who="Sergeant Wenn Hardy, of the Guard",where="at a breach in the old wall on the Citadel Spine",
  ask=["You can walk through that gap without ducking. So can anything else.",
       "Mend the wall, raise bells along it, and the city hears what's coming in time to do something.",
       "The Guard's budget went on boots. Boots are lovely. Try the works ledger at the Council Hall."],
  done=["The breaches are mended. Nothing walks through my wall without knocking now.",
        "Bells on the towers. We rang them all at once for practice. Half the Ring came out in their nightclothes.",
        "A man's height higher. When it comes, and it will, this wall holds longer than it has any right to."]),
 "archive":dict(who="Scholar Imre Toft",where="at the locked Archive door in Inkward",
  ask=["The stacks hold every record the city ever kept. Behind a door. With a lock. And a fee.",
       "Open the doors. Pay copyists to read aloud for those who never learned. That's all."],
  done=["The doors stand open. A dock porter spent the whole afternoon reading about ships.",
        "The copyists read in the square at noon. Yesterday a crowd stayed for the whole of a dull tax ledger."]),
}
for wid,w in W.items():
    talk(f"cw_ask_{wid}",f"{w['who']} asks for {wid} (the petitioner; places the work in the player's mind).",
     [(w["who"],t) for t in w["ask"]],f"{w['where']}, Act 2 on, until stage 1 stands",w["who"],need=[f"!works.{wid}.1"],
     opts=[O("I'll see what I can give.",None),O("Not today.",None)])
    for n,t in enumerate(w["done"],1):
        talk(f"cw_done_{wid}_{n}",f"{w['who']} once stage {n} of {wid} stands.",[(w["who"],t)],
             f"{w['where']}, once works.{wid}.{n} is set",w["who"],need=[f"works.{wid}.{n}"]+([f"!works.{wid}.{n+1}"] if n<len(w["done"]) else []))

# ---- stage "says" lines (the ledger's line when a stage stands), plaques, companion reactions
SAYS={
 "lamps":["The Ring's lanes are lit from dusk to dawn.","Lamps run out along Warrenrow and Dustveil. The alleys hold fewer cutpurses.","Every street in the city is lit. Night is a little less frightening."],
 "wells":["New wells in the Veinworks. Water runs clean in the poor streets.","Cisterns under the Ring hold a month of rain.","A fire brigade with pumps on wheels. Fires in the city die fast."],
 "market":["Stalls under a roof. Prices ease a little.","The hall stands with honest weights. Sellers stop padding the price.","The hall draws caravans from the far roads. City goods are cheaper."],
 "harbour":["The berths are dredged. More ships put in.","Cranes on the quay. Trade moves faster, and so does your share.","The sea wall stands. Ships come in any weather."],
 "roads":["The rail gets new carriages. Fares come down.","Builders' crews ride out to burned villages. They rebuild sooner.","Paved roads and wayhouses all the way to the farms."],
 "mending":["A free ward opens in Parkside.","Trained menders and clean beds. Fewer die of their wounds.","The House stands. In the worst of it, people have somewhere to go."],
 "walls":["The broken stretches of wall are mended.","Bell towers rise on the wall. The city will hear what comes.","The walls stand a man's height higher. They will hold longer."],
 "archive":["The Archive's doors open to everyone.","Copyists read aloud in the square at noon."],
}
PLAQUE={
 "lamps":["THE LAMP ROWS. So the Ring walks home in the light.","THE LAMP ROWS OF WARRENROW AND DUSTVEIL. No lane left dark.","THE LAMP ROWS. Every street, every night. Given freely."],
 "wells":["THE VEINWORKS WELLS. Drink first, for once.","THE RING CISTERNS. A month of rain, kept.","THE CITY BRIGADE. Ring the bell and we come running."],
 "market":["THE MARKET HALL. Dry flour, fair price.","THE MARKET HALL. Weights checked by the city. Cheat elsewhere.","THE MARKET HALL. Open to every road."],
 "harbour":["THE HARBOUR BERTHS. Deep enough for anyone.","THE QUAY CRANES. Lift with care.","THE SEA WALL. Built against the worst weather, and the worst years."],
 "roads":["THE RAIL CARRIAGES. Mind the step.","THE BUILDERS' YARD. Burned is not the end.","THE WAYHOUSE. A bed and a fire, a day's walk from the last."],
 "mending":["THE FREE WARD. Nobody pays to be mended here.","THE HOUSE OF MENDING. Clean beds, steady hands.","THE HOUSE OF MENDING. Whatever comes, come here."],
 "walls":["THE MENDED WALL. Knock first.","THE BELL TOWERS. When they ring, wake.","THE RAISED WALL. A man's height closer to safe."],
 "archive":["THE OPEN ARCHIVE. Every record, every reader.","THE NOON READINGS. Listen. It's yours too."],
}
FOOT="Raised with a gift from one who walked these streets."
COMP={
 "lamps":{"saiya":"Lit streets are bad for business. Mine, I mean. ...Fine. It's nice.","rhen":"Lights all the way down. You can see the whole Ring from the Spine roof now.",
          "kaelin":"It's so bright. I keep looking up for the stars and finding lamps.","lirael":"Children walking home in the light. That's worth more than a tree.",
          "wade":"He stops under a new lamp and looks up at it a long while."},
 "wells":{"saiya":"Clean water in the Veinworks. Somebody tell the Veinworks to stop looking so suspicious.","rhen":"A town that can put out its own fires. The Clans would call that wealth.",
          "kaelin":"I tasted it. It tastes of nothing. Clean is nothing. I didn't know.","lirael":"Fewer coughing children by spring. You'll see. Water does that.",
          "wade":"He drinks from the new pump and nods once."},
 "market":{"saiya":"Fair weights. Honestly. What is this city coming to.","rhen":"Traders from the far roads under one roof. The Clans would trade here. Maybe.",
           "kaelin":"So many voices in one place. It sounds like a Shard storm, but happy.","lirael":"Dry bread for everyone. Small things carry people.",
           "wade":"He pays full price at the first stall he passes and doesn't wait for change."},
 "harbour":{"saiya":"More ships means more customers. You've done me a good turn and you don't even know it.","rhen":"I never trusted the sea. That wall I'd trust.",
            "kaelin":"The cranes sing when they turn. Did you hear? Like a tune with no words.","lirael":"Ships come in any weather now. The sea's still the sea, but it's kinder at our door.",
            "wade":"He watches a ship come in through the rain and stays until it's tied up."},
 "roads":{"saiya":"Paved roads. My cart will finally stop shaking my teeth out.","rhen":"Wayhouses on the road. Riders used to sleep under their horses.",
          "kaelin":"A village burned, and a week later it had roofs again. A week.","lirael":"People going back to burned places. That's the hardest thing there is.",
          "wade":"He helps a builder lift a beam into place without being asked."},
 "mending":{"saiya":"Free menders. I could have used one, once. Somebody else gets one now.","rhen":"A bed for anyone hurt. That's how a tribe should treat its people.",
            "kaelin":"Nobody has to choose between a mender and supper. That's the whole of it.","lirael":"Thank you. I mean it more than I can say. Thank you.",
            "wade":"He leaves his spare coin on a cot in the free ward and walks out quickly."},
 "walls":{"saiya":"Walls won't stop the worst of it. But they'll make it knock.","rhen":"Bells on the walls. Good. Every camp needs a horn.",
          "kaelin":"Higher walls. I feel safer and smaller at the same time.","lirael":"A wall's only as good as the people behind it. These ones are good.",
          "wade":"He runs his hand along the new stones and tests a joint with his thumb."},
 "archive":{"saiya":"Records open to everyone. Somewhere in there is the book with my number in it. Let them read it.","rhen":"The Clans keep their stories in songs. Your city keeps them in rooms. Both work.",
            "kaelin":"Every record, read aloud. My mother would have loved that.","lirael":"People who can't read hearing the city's own words. That's a seed.",
            "wade":"He stands at the back of the noon reading with his helm off."},
 "patron":{"saiya":"Patron of the City. Can I sell that hat? I could get a good price for that hat.","rhen":"The whole city's yours, in a way. Don't let it go to your head. Too late.",
           "kaelin":"Everything you paid for is standing. I keep walking past things and thinking, you did that.","lirael":"You fed a city's roots. It'll grow for a long time after us.",
           "wade":"He takes your hand and shakes it once. Hard. The way soldiers do."},
}
SLIDES={
 "patron":"Every work you paid for stands. The lamps, the wells, the House of Mending and the walls all carry a plaque, and nobody knows whose gift it was.",
 "patron_iron":"Every work you paid for stands, under a plaque nobody reads. The lamps burn very brightly. People keep to them anyway.",
 "mending":"The House of Mending stands in Parkside. In the worst of it, people had somewhere to go, and they went.",
 "lamps":"Every street in the city is lit, dusk to dawn. Children walk home in the light.",
 "walls":"The raised walls held through the worst night of the siege. The bells rang in time.",
 "wells":"The city's fire brigade has never lost a street. Its bell is the loudest in the Ring.",
 "market":"The Market Hall fills every morning with traders from roads you've never walked.",
 "harbour":"The sea wall stands. Ships come in any weather, and the whole city eats better for it.",
 "roads":"Paved roads run out to the farms. Burned villages are standing again within a week.",
 "archive":"The Archive's doors stay open. At noon a copyist reads in the square, and the crowd grows.",
 "given":"Some of what you paid for still stands, with a small plaque. People thank someone every time they pass.",
 "given_iron":"Some of what you paid for still stands. People have stopped saying whose gift it was.",
}

# ---- gossip for the AI thread's townsfolk (townsfolk_news.json, the AI's shape plus by_job/good/evil/overheard)
NEWS={
 "bounty_paid":{"any":["They say you finished {what}. Paid in full.","{what}, done. The board clerk was very pleased.","Heard about {what}. Nice work. Tidy."],
   "by_job":{"guard":["{what}. Saved us the walk. Don't make a habit of it."],"fence":["{what}? That cost a friend of mine some business."],"letter_runner":["I carried the news about {what} to three streets. You're my best route this week."]}},
 "road_helped":{"any":["You stopped for them on the road. {what}. Not many would.","The carters are talking about you. {what}.","Word came in about {what}. A stranger helped, they said. You?"],
   "by_job":{"carter":["{what}. That could have been my wagon. Thank you."],"settler":["We heard about {what} out past the farms. People remember who stopped."]},
   "overheard":[["Did you hear about {what}?","Someone stopped and helped. Imagine."]]},
 "road_left":{"any":["Someone rode past {what} and kept going. Was that you?","{what}. Nobody stopped. That's what they're saying.","The road was bad yesterday. {what}. No help came."],
   "evil":["You were there, at {what}. You kept walking. People noticed."],
   "overheard":[["Nobody helped at {what}.","Somebody saw. Somebody always sees."]]},
 "slew_warden":{"any":["They say you put down a Warden. The thing that leads them.","A Warden, dead? By your hand? Sit down, I'll pour you one.","The Wardens don't run. I heard you didn't either."],
   "by_job":{"guard":["A Warden. We lost a patrol to one last winter. Thank you."],"busker":["I'm writing a song about the Warden. You won't like it. It rhymes."]}},
 "slew_hulk":{"any":["One of those big brutes is dead, they say. You?","You fought a Hulk and walked away. I'd still be shaking.","The Hulk on the road is gone. The carters are going out again."],
   "by_job":{"smith":["Bring me a piece of its glove sometime. I want to see what they're made of."]}},
 "slew_binder":{"any":["The wasp thing is dead? Thank the walls.","You killed a Binder. My cousin saw one once. Never slept right after."],
   "by_job":{"farmer":["The Binder's dead? I'll let the children back in the fields tomorrow."]}},
 "slew_captain":{"any":["{what} is down. The whole street heard by noon.","They're saying {what} fell to you. Is it true?","{what}, dead. Standing, they say. Like they always said it would."],
   "by_job":{"guard":["{what}. We've had a drawing of that face on the wall for years."]},
   "overheard":[["{what} fell. Did you hear?","Didn't run, they say. Never ran."]]},
 "calmed":{"any":["You calmed the reef warden? Without a blade? The fishers can't stop talking.","The old shell guard on the reef has gone quiet. They say that was you."],
   "by_job":{"dock_porter":["The reef boats are out again. Fish on every cart. You did that?"]}},
 "sky_whale":{"any":["You saw a sky whale? Some folk wait their whole lives.","A whale passed over the coast, they say. Nobody hunts them. Good."]},
 "arson":{"any":["Someone set a fire in the streets. The Guard wants a word with whoever did it.","Fire, on purpose. People saw a stranger with a light in their hand.","We lost a stall to that fire. If I find who lit it..."],
   "evil":["I know it was you. Everyone knows. Nobody will say it to your face."]},
}
for wid,w in W.items():
    NEWS["works_"+wid]={"any":{
      "lamps":["Have you seen the lanes at night? Lit end to end. Somebody paid for that.","New lamps on our street. My mother walked to the bakery after dark. First time in years."],
      "wells":["The pump on our corner runs clean now. Somebody paid for the digging.","A fire started two doors down and the brigade had it out before the kettle boiled."],
      "market":["The Market Hall's open. Dry stalls, honest weights. Who paid for that?","Bread's cheaper. Don't ask me why. Somebody gave the Council a fortune."],
      "harbour":["More ships in the harbour than I've ever seen. Work for everyone on the quay.","The sea wall held last night. Somebody's gift, they say. Nobody knows whose."],
      "roads":["Rail fare's down. I rode to the farms just to look at them.","They rebuilt the burned village in a week. A week!"],
      "mending":["The free ward took my brother in and didn't ask for a mark.","The House of Mending. Somebody paid for it. I'd like to shake their hand."],
      "walls":["They've mended the wall. And bells! Bells on the towers.","The walls are higher. I sleep a little better. Only a little."],
      "archive":["The Archive's open. I read about my own street. It used to be a swamp.","The noon reading was about tax. I stayed anyway. Everyone stayed."],
     }[wid],"good":["They say it was you who paid for it. Is that true? Thank you."],
     "about":f"Townsfolk news when CityWorks.Finished fires for {wid} (any stage). good: a known-hero player."}
WANTED=["Don't look at them. Keep walking.","Guard's looking for someone like you.","Walk on, please. I've got children."]
for k,v in NEWS.items(): walk("news."+k,v)
walk("wanted",WANTED); walk("says",SAYS); walk("plaque",PLAQUE); lint("foot",FOOT); walk("comp",COMP); walk("slides",SLIDES)
for e in ERR: print("LINT",e)
assert not ERR,len(ERR)
OUTD=os.path.join(HERE,"quest_talk")
write([OUTD],"City works: when each talk plays","PLAY_WHEN_city_works.md")
json.dump({"draft":True,"about":("City works lines [DRAFT - Claude story thread 2026-12-04] for the quests thread's city works (patch 0025). "
  "says: replaces each stage's says line. plaque: the bronze plaque a stage's art shows, with foot under every plaque. "
  "comp: the party companion's line the first time any stage of a work stands near them (patron: when works.patron is set). "
  "slides: the ending slide text (es_works_*). Talks: cw_clerk_* at the Council Hall ledger, cw_ask_<id> the petitioner, "
  "cw_done_<id>_<n> the petitioner's thanks. Wade's lines are gestures."),
  "clerk":CLERK,"petitioners":{k:{"who":w["who"],"where":w["where"]} for k,w in W.items()},
  "says":SAYS,"plaque":PLAQUE,"foot":FOOT,"comp":COMP,"slides":SLIDES},open(os.path.join(HERE,"text","city_works_lines.json"),"w"),indent=1,ensure_ascii=False)
json.dump({"status":("[DRAFT - Claude story thread 12/04] What townsfolk say about the player's deeds (AI thread's RegionKitTalk). "
  "news.<kind>: any (everyone), by_job.<job>, good (known hero), evil (known feared), overheard (pairs between two regulars). "
  "{what} kept where the AI fills it. works_<id> kinds fire on CityWorks.Finished."),"news":NEWS,"wanted":WANTED},
  open(os.path.join(HERE,"text","townsfolk_news.json"),"w"),indent=1,ensure_ascii=False)
print("lines",NL)
