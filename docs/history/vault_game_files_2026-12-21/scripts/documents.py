# Found documents: books, journals, letters and notes the player picks up (coordinator relay 22:27Z, 12/02/2026).
# Groups: the colony era, the First War, the eras and Cassius's eyes, the labyrinths, the regions, the city. Plus loading-screen lore lines.
# Canon followed: Claude/story/First_War_and_seal_timeline_v2_OPTION.md, the era table (archive timeline v1), the glossary.
# Directions follow Claude/story/World_map_v1_OPTION.md (Oriid's map, 17:36; the 17:25 compass ban is lifted). Placeholders for Luna. Ids doc.<group>.<n>.
import json, os, re
BAD=[re.compile(r"\bcombo\b",re.I), re.compile(r",\s*not\s+\w+",re.I), re.compile(r"\bnot\s+\w+,\s*but\b",re.I)]
D=[]
def doc(group,kind,title,author,where,text,need=None):
    for b in BAD: assert not b.search(text+title), (title,b.pattern)
    n=sum(1 for d in D if d["group"]==group)+1
    d={"id":f"doc.{group}.{n}","group":group,"kind":kind,"title":title,"author":author,"found":where,"text":text}
    if need: d["need"]=need
    D.append(d)

# ---------- The colony era (before the Summit) ----------
G="colony"
doc(G,"plaque","Founding plaque, Ship Yard Three","The Colony Board","Act 2, the Veinworks, half buried in a dock wall",
 "Here the first engines woke the ground. Here the air was made fit to breathe. Here, in the forty-first year, the last colonist stopped needing a mask. Whatever you build on this, build it carefully. It was hard to make.")
doc(G,"manual","Field engine, operator's card","Unknown","Act 2, Endless Reach, inside a rusted housing in the grass",
 "Do not run the engine past its rated depth. The world under the world is thinner than it looks. If the needle trembles with the engine off, stop all work and call the Board. If the Board does not answer, stop anyway.")
doc(G,"letter","A letter home","Ada, a surveyor","Act 2, the Shattered Crowns, in a tin under a cairn",
 "Mum. They gave us a whole mountain range to map and we named it after the crowns in your old stories. The snow here is cleaner than anything on the ship. Tomas wants to stay forever. I think I do too. Tell Dad the soil took.")
doc(G,"notice","Council notice 1,104","The World Council","Act 3, Inkward closed stacks",
 "From the new year all provinces will share one coin and one law. Reality engines are licensed to council members and their appointed works only. Any engine run outside a licence will be seized. The Council thanks every province for its trust.")
doc(G,"journal","Engineer's log, deep works","Ivo Penn","Act 3, the Veils of the Azure Expanse, in a sealed case on a wreck",
 "Day 88. Councillor Thorne's people want the engines run at twice their rating for the Jubilee lights. I told them what the needle does. They said the needle has been trembling for years and nothing has happened. Day 91. Something is happening. I can hear it in my teeth.")
doc(G,"advert","Jubilee programme","The World Council","Act 3, the Aetherium Observatory, pressed in a book",
 "The Summit of the Strong! For the first time, every great house and every champion of every province, together under one roof. Speeches, feasts, the sky lit by engine-light from coast to coast. Admission by invitation. Watch from anywhere.")
doc(G,"letter","Regrets","The governor of the Low March","Act 4, the First King's tomb approach, among his papers",
 "To the Council, with regret. The Low March cannot send anyone to the Summit. The harvest is late, the river is high, and I would sooner stand in my own fields than in your hall. Send my good wishes to Councillor Thorne. Tell him his invitations are very fine paper.",
 need=["labyrinth.dawnlight.walk"])
doc(G,"note","Scrap in a child's hand","Unknown","Act 2, the Outskirts, inside a broken toy",
 "the sky is doing a thing. mama says dont look. i looked. it looked back.")

# ---------- The Descent and the First War ----------
G="war"
doc(G,"journal","Last page, a soldier's book","Unknown","Act 2, near the edge storm, beside a white-stone figure",
 "We fight the dead from the hall. They wear the faces of the best of us. Councillor Thorne walked out of the hall alone. Some say he was the only one it let go. Some say it kept him. I don't know which is worse.")
doc(G,"order","Field order, the Low March","The governor of the Low March","Act 3, the Whispering Groves, nailed to a shrine",
 "To all who can still walk: come to the river. Bring the old, the young, the frightened. We have bread and we have a wall. We are not a council. We are only people who stayed home. That will have to be enough.")
doc(G,"letter","To my wife, if I don't come back","A Low March soldier","Act 3, the Pyre labyrinth's King's Trial",
 "He isn't a king. He's a farmer who reads too much. But when he speaks, people stop running, and I've never seen that before. If he asks me to go up the mountain with him, I'll go. Kiss the girls.")
doc(G,"tablet","Stone tablet, broken","The First King","Act 4, the Dawnlight labyrinth",
 "I could not kill it. I could not even hurt it. So I will close the door it came through, and lock it, and give my own soul for the lock. Whoever finds this: the lock is unfinished. I ran out of words.")
doc(G,"note","Ration card","The Low March","Act 2, Warrenrow, used as a bookmark",
 "One loaf a day, one blanket a winter, one vote at the river meeting. Keep this card. If you lose it, come anyway.")

# ---------- The eras and Cassius's eyes (six eyes, one per Cult era; Pride is the First King's and has none) ----------
G="eras"
doc(G,"journal","Bell-founder's book, Era of Wrath","A bell-founder of the first city","Act 3, the Old Castle archive (Brother Wren)",
 "A grey man paid in gold for a small bell and asked me to hang it in the river meeting-house. It rang by itself at night when nobody was in the room. I asked him why. He said it was listening for the right voice. I sold my forge and moved to the hills.")
doc(G,"ledger","Relief order ledger, Era of Ash","The Order of the Open Bowl","Act 3, the Almoner's hall, behind the ovens",
 "Bread given: forty thousand loaves. Names taken: forty thousand. The stamp is the sheaf. The Master says every name we take is a name we save. The stamp is warm in my hand, always. I have stopped mentioning it.")
doc(G,"letter","A courtier's letter, Era of Lust","Lady Imre of the Solari","Act 3, the Crown Terraces, in a House library",
 "He gave me a silver hairpin at the Equinox dance. Since I wear it, I find I tell him everything. Things I have never told my husband. I do not think I want to. I take it out at night and I dream of a hall with the doors shut.")
doc(G,"note","Margin note, Era of Gluttony","Unknown","Act 3, Inkward, in a book of Field Grammar with pages cut out",
 "The reading glass on the copy desk makes every clause easier to read and harder to keep. Three pages have gone missing since it was given to us. The giver was very kind. He asked after our work in great detail.")
doc(G,"letter","A nurse's letter, Era of Sloth","A palace nurse","Act 3, the Old Castle, in the old nursery",
 "The new cradle came from a man in grey, a gift for the prince. The child sleeps all day in it. So do the guards who sit beside it. So, sometimes, do I. The prince grew into a King who slept through his own reign, and I still have the cradle.")
doc(G,"report","Flame report, Era of Greed","Orren Mask","Act 4, the Old Castle (after the ring is broken or used)",
 "Raids in twenty years: one hundred and six. Priests caught: none. Conclusion: they are warned. Source of the warning: unknown. I have searched every member of the Flame. I have never searched myself.",
 need=["king_finger.mask.told|king_finger.mask.ring_used"])
doc(G,"book","On the naming of eras","Brother Callum Wren","Act 3, the Old Castle archive",
 "We name each reign for its sin, which is unkind but honest. Wrath, for the war. Pride, for the First King's own failure at the end. Envy, which the people called Ash. Lust. Gluttony. Sloth. The present reign has no name. Everyone already knows it.")

# ---------- The labyrinths (one per power; the builder is the First King unless marked) ----------
G="labyrinths"
doc(G,"note","Under the cellar stair","The First King","Pyre, the first room",
 "The first fire I made was for my children, on the river bank, the night the sky opened. If you are reading this you are cold too. Good. Cold people listen.")
doc(G,"note","A frozen letter","The Third King (draft builder)","Hoarfrost, behind the ice in the third room",
 "I built this out of the worst winter of my life and made it beautiful, which is what I always did with bad things. You will think the cold is the enemy here. It is the only thing holding the floor up.")
doc(G,"note","Wire in a jar","The Fifth King (draft builder)","Volt, the generator hall",
 "Everything here moves because something else was moved first. Push the right thing and the whole hall wakes. Push the wrong one and it wakes anyway. It just wakes angry.")
doc(G,"note","Wet ink","The Second King (draft builder)","Aqua, the drowned gallery",
 "I was the King of the hungry. I never learned to swim. I built this so that someone stronger than me would have to learn for both of us.")
doc(G,"note","Tuning card","The Sixth King (draft builder)","Thrum, the bell grove",
 "Every tree here has a note. Most of them are lonely. Play a tree its own note and it will tell you where the others are.")
doc(G,"note","A note that falls upward","The First King","Draw, in the Rabbit Folk mountains",
 "I changed them to hold the line. It worked, and it took from them what I cannot give back. They asked me to make them whole. I made them a promise instead. I built this place so that nobody would find it unless they had kept one.",
 need=["rf.state=open"])
doc(G,"note","The last page","The First King","Dawnlight, the Open Hand",
 "I am leaving the light here. I couldn't carry it up the stair with everything else I was carrying. Whoever takes it, take it in an open hand. A closed one breaks it.")

# ---------- The regions ----------
G="regions"
doc(G,"log","Observatory log","An Aetherium astronomer","The Verdant Crowns, the Aetherium Observatory",
 "The second moon has drifted again. Point three of a degree this year. My predecessor's notes say point one. Hers say nothing; she refused to look at it. I am beginning to understand her.")
doc(G,"journal","A quarryman's diary","Mattis Glen","The Verdant Crowns, the quarry village",
 "Counted the smokes on the ridge again. Six this week. Somebody is burning something up there every night, and it isn't wood. My wife says leave it. I've never been good at leaving things.")
doc(G,"note","Warrenkin chalk","A Warrenkin listener","The Frostshatter Peaks, on a cave wall",
 "WE HEAR YOU ON THE STAIR. WALK SOFTER AND WE WILL OPEN. WALK LOUDER AND WE WILL NOT.")
doc(G,"journal","Cutter's almanac","The cutters' hamlet","The Frostshatter Peaks, the headman's house",
 "Good ice is clear right through. Bad ice is white in the middle. The ice from the high lake has been black in the middle these three winters, and nobody will cut it for any money.")
doc(G,"song","The riders' verse","The Windborne","The Endless Reach, sung at a camp (written down by a city clerk)",
 "Ride before the thunder, ride behind the herd, ride where the grass is golden and nobody's said a word. And if the sky comes walking, tall as the edge of the world, turn your horse for home, my love, and keep your banners furled.")
doc(G,"notice","Caravan warning","The Herds' Highway post","The Endless Reach, on a waystone",
 "Thunderstep season. Off the road when your hair stands up. Pack Hunters follow storms; do not light fires after one has passed. The Clans are friendly if you are polite and unfriendly if you are anything else.")
doc(G,"book","Grove Warden's primer","The Grove Wardens","The Whispering Groves, the Whispering Shrine",
 "Lesson one: the trees ring. Lesson two: they ring back. Lesson three: if a voice in the chimes calls you by name, do not answer it. Keep walking. It is not the tree.")
doc(G,"note","Kin bark-letter","A Verdant Kin scout","The Verdant Veil, carved into bark",
 "Path moved in the night. Ironroot is two hours further than yesterday. The trees are restless. Something walks the floor at twilight that is not Kin and not beast.")
doc(G,"journal","A healer's notes","A Verdant Kin healer","The Verdant Veil, the canopy village",
 "The coughing sickness is quieter. I have learned not to say so aloud. Every time I say it out loud it comes back worse, as if something is listening for good news.")
doc(G,"log","Ship's log, last entry","The captain of the Reefborn Mary","The Azure Expanse, the Abyssal Graveyard",
 "Sounded the depth by the old fleet. No bottom. The line came up white to the knot. The crew wants home. So do I. We are turning, if the sea will let us.")
doc(G,"note","Diver's slate","A Reefborn diver","The Azure Expanse, the Shallows",
 "Koi count down again. Legion count up. The bell under the water rang twice this month. My grandmother says it rings for the old fleet. My grandmother says a lot of things.")
doc(G,"report","Edge survey","A Guard surveyor","The Outskirts, at the edge storm's foot",
 "The storm does not move. It does not end. Glass dust on everything within a mile. Three volunteers walked in on ropes. The ropes came back. We are not sending a fourth.")

# ---------- The city ----------
G="city"
doc(G,"pamphlet","A Festival pamphlet","The Festival Committee","The Lumen Ring, Prologue (on a stall)",
 "Equinox in the Ring! Music at dusk, the King's herald at moonrise, sweets for every child. Please keep clear of the Dais. Please keep clear of the grates. Please enjoy yourselves responsibly.")
doc(G,"poster","Wanted","The King's Guard","Any district notice board, Act 1 onward",
 "Information wanted on persons in grey seen near the grates. Reward from the Citadel. The King's Guard thanks every honest citizen. Dishonest citizens should also come forward. The reward is the same.")
doc(G,"letter","An unsent letter","Tamsin Horne","Act 1, the names stair, inside the herald's horn",
 "Pip, if you're reading this, you've been snooping in my horn again. Fine. I'm proud of you. Don't let it go to your head. You still can't run in a straight line.")
doc(G,"book","Lucendra: a visitor's guide","Inkward Press","Act 1, Inkward, a bookstall",
 "Lucendra is nine hundred years old and has never been conquered or burned. Visitors are reminded that this is because of the King, and that the King's Guard would very much like it to stay that way.")
# "A child's list" (doc.city.5) cut: no early moon hint (Oriid card 12/05). Keep the later ids as they are.
doc(G,"ledger","Council minutes, sealed","The Council Hall","Act 3, the Council Hall archive",
 "Item: the King. The Council notes that the King has not been seen in eleven years. The Council notes that the Guard reports the King well. The Council notes that it would prefer not to note anything further.")

# The scaffold log (2026-12-03): item cult_work_log on h2_bench in the false moon's scaffold hall (moon_blockout.py). The last line is Cassius's.
doc("labyrinths","log","The scaffold log, last page","A Cult work crew; the last line in another hand","Act 5, the Cult's scaffold, on the bench by the top walk (item cult_work_log)",
 "Day 3,112. Cable to the third walk. Two lost to the sludge. Replacements sent up. Day 3,113. The breathing has changed. Faster. The Mender says this is good. Day 3,114. No work. Everyone stood and listened. Nobody can say for how long. Day 3,115. The white stone above the top walk will not take a bolt. We have tried. Written under it, in an upright, careful hand: Stop counting. It has started counting for us. Send the crews down. C.")

# ---------- Loading-screen lore lines ----------
LORE=[
 "Lucendra is nine hundred years old. The Lumen pillar is older.",
 "The colonists made this world's air with engines. Then they made too much noise.",
 "Every great house of the old world sent its strongest to the Summit. Only one man walked out.",
 "The First King began as the governor of a farming province who stayed home from the Summit.",
 "The seal on the second moon was paid for with a soul. Its last page was never written.",
 "Outside the walls, the dead turn to white stone. Inside, they stay people.",
 "Nobody asked the Rabbit Folk what shape they wanted. Ask them what it cost.",
 "The Windborne move camp at noon, because noon says so.",
 "Wardens of the Whispering Groves never answer a voice that calls their name.",
 "The Verdant Veil's trees move at night. The Kin read the bark to find the path again.",
 "Reefborn divers say the bell under the sea rings for the old fleet.",
 "The edge storm doesn't move, and nobody has ever come back out of it.",
 "Seven labyrinths, one for each power. Every King built a world behind a door.",
 "Each era is named for its sin. This one has no name yet. Everyone knows it anyway.",
 "The King's guard is two hands of five fingers. Most people only ever see one hand.",
 "The Cult has been crushed in every reign, and in every reign it came back.",
 "Grey robes, quiet prayers. The Cult's prayers are about waiting.",
 "Powers bend what already exists: heat, cold, current, water, sound, weight and light.",
 "Thralls aren't alive. Cut one and no light comes out.",
 "The Observatory has watched the second moon drift for three hundred years.",
 "The Aetherium astronomers don't look at the second moon for long.",
 "Field Grammar is the language the seal is written in.",
 "Somewhere in the Frostshatter Peaks, the Warrenkin are listening to your footsteps.",
 "The Herds' Highway is safe in good weather. The Endless Reach has very little good weather.",
 "No King's child has ever been crowned. The temple's trial doesn't explain itself.",
 "The Council Hall runs the city. The Old Castle keeps its own counsel.",
 "Some old things in the city are listening. Their owners don't know.",
 "The Low March sent its regrets to the Summit. That is why there is a city at all.",
 "Every name on the names stair was somebody's whole world.",
 "The Festival has been held every Equinox for nine hundred years.",
]
for t in LORE:
    for b in BAD: assert not b.search(t), t
out={"schemaVersion":1,"status":"DRAFT","draft":True,
 "about":"Found documents (books, journals, letters, notes, plaques). Each is picked up once, shown in full, then kept in the codex under Documents by group. need = flags required before it can spawn. Loading lore lines are drawn at random with front_end.json tips, about one lore line in three.",
 "source":"Claude/scripts/documents.py (story thread)","groups":{"colony":"The colony","war":"The Descent and the First War","eras":"The eras","labyrinths":"The labyrinths","regions":"The regions","city":"The city"},
 "documents":D,"loadingLore":LORE}
for d in ["documents","/mnt/project-files/v9-plan/scripts/documents"]:
    os.makedirs(d,exist_ok=True); json.dump(out,open(os.path.join(d,"documents.json"),"w"),indent=1,ensure_ascii=False)
md=["# Found documents (DRAFT)","","[DRAFT - Claude] Generated by `Claude/scripts/documents.py`. Luna owns the wording.",""]
for g,name in out["groups"].items():
    md+=[f"## {name}",""]
    for x in D:
        if x["group"]==g: md+=[f"### {x['title']}",f"*{x['kind']}, {x['author']}. Found: {x['found']}*","",x["text"],""]
md+=["## Loading-screen lore",""]+[f"- {t}" for t in LORE]
for d in ["documents","/mnt/project-files/v9-plan/scripts/documents"]:
    open(os.path.join(d,"DOCUMENTS.md"),"w").write("\n".join(md)+"\n")
print("documents",len(D),"lore lines",len(LORE))
