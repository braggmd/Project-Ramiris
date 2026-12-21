# Combat barks and weave art text (2026-12-03, coordinator relay 20:04Z; combat is the focus per Oriid 19:29 UTC).
# Source: Claude/systems/Combat_weapons_and_weave_v1_OPTION.md (strings, posture break, weave arts, the four returning casts).
# Writes scripts/encounters/combat_barks_v1.json (data the systems sync skips) and story/Combat_barks_and_weave_text_v1_OPTION.md. DRAFT.
import json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import BAD
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE)
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolor\b",r"lamp-bearer",r"\bposture\b",r"\b(temperance|chastity|diligence|kindness|charity|humility|patience|heart band)\b",r"\b\w+, \w+,? and \w+\b"]]
def lint(s,where):
    for b in X: assert not b.search(s),(where,s)
    return s

# Events the combat code already raises (EnemyPosture, StanceCombat, WeaveArts). foe_deflect waits for enemy parry, which is not built yet.
EVENTS={
 "player_parry":"The player parries this foe's swing (fills 40 percent of its break bar).",
 "foe_broken":"This foe's bar fills and it reels for 2.2 s.",
 "crushing_blow":"A finisher or charged heavy lands on a broken foe (x2.5) and ends the break.",
 "foe_deflect":"PLANNED: the foe deflects the player's swing (enemy parry is not built yet).",
 "foe_finishes_string":"The foe lands a full string on the player.",
 # Warden-only events (Oriid 12/04: Wardens act like Halo's Elites). NEW for the combat thread to raise.
 "challenge":"NEW, Warden: it first sees the player, or squares up after a lull.",
 "contempt":"NEW, Warden: the player is knocked down or below a quarter health.",
 "respect":"NEW, Warden: the player parries it twice in a row or breaks its guard (plays in place of foe_broken half the time).",
 "rally":"NEW, Warden: two or more of its pack are near, or it slips its Hulk's chain.",
 "wounded_rage":"NEW, Warden: it drops below half health (once per fight).",
}
# Speaking foes only. Thralls are mindless and never flee [Oriid, 12/03 resume card]: they get breath and cloth sounds, never words.
# Beasts (Pack Hunters, Binders, wildlife) get sounds only.
FOES={
 "cult_soldier":("Cult soldier (grey ranks)",{
   "player_parry":["Again. Again!","It turned my blade like nothing.","Hold the line. Hold it."],
   "foe_broken":["My arm. I can't lift my arm.","Wait. Wait!","Brothers, to me!"],
   "crushing_blow":["Wake...","The wait is over."],
   "foe_deflect":["Too slow, city.","We drilled for you."],
   "foe_finishes_string":["Down you go.","Stay down. It's kinder."]}),
 "cult_adept":("Cult adept",{
   "player_parry":["You've been taught. By whom?","Interesting."],
   "foe_broken":["No. This isn't the way it goes.","The light, it's in my eyes!"],
   "crushing_blow":["It was listening. It's still listening."],
   "foe_deflect":["Ours is older. It always was."],
   "foe_finishes_string":["Kneel. Everyone does in the end."]}),
 # Wardens speak [Oriid 12/04, comment on godot_clips_1.png]: they act like Halo's Elites. Leaders with honour who see humans
 # as lesser, who respect a worthy foe. The one hybrid line that isn't mindless. Formal, proud, old-fashioned speech.
 "thrall_warden":("Warden (wolf hybrid, pack leader)",{
   "challenge":["Face me, little city-thing.","Stand. Let me see what the King left behind.","One of you? Good. Come and be measured.","Draw, human. I'll grant you that much."],
   "contempt":["Soft. All of you are soft.","Your kind breaks like dry bread.","Kneel there. It suits you.","Humans. So loud when they fall."],
   "player_parry":["Hah! The pup has teeth.","Again. Show me that again.","Who taught you that?"],
   "respect":["You fight like one of us.","Well struck. I'll remember your face.","There's honour in you. A pity."],
   "foe_broken":["My guard... No matter. Again!","Hold. HOLD."],
   "rally":["Pack! Close on it!","Hunters, flank it. Bring it to me.","Loose the chain. Let the beast eat."],
   "wounded_rage":["You marked me. Now I stop playing.","Enough! No more lessons.","That was a mistake, human."],
   "crushing_blow":["Well... fought.","Tell your King a wolf fell standing."],
   "foe_deflect":["Too slow.","You swing like a farmhand."],
   "foe_finishes_string":["Stay down. You've earned the rest.","Down, and stay there."]}),
 "raider":("Raider (any crew)",{
   "player_parry":["Watch the blade on that one!","Ha. Lucky."],
   "foe_broken":["Get it off me! Get it off!","I'm out. I'm out!"],
   "crushing_blow":["Should've stayed home."],
   "foe_deflect":["Is that it?","Swing like you mean it."],
   "foe_finishes_string":["Strip the boots. Leave the rest."]}),
 "ash_hound":("Ash Hounds raider",{
   "player_parry":["Bite it! Bite it, then!"],
   "foe_broken":["Somebody whistle for the pack!"],
   "crushing_blow":["The Shepherd'll hear of this."],
   "foe_deflect":["The pack's faster."],
   "foe_finishes_string":["Good dog. Down."]}),
 "tallow_man":("Tallow Men raider",{
   "player_parry":["Mind the wick, mind the wick!"],
   "foe_broken":["Put me out. Somebody put me out!"],
   "crushing_blow":["Snuffed."],
   "foe_deflect":["Burns, doesn't it?"],
   "foe_finishes_string":["Lights out, little lamp."]}),
 "city_guard":("City Guard (while wanted)",{
   "player_parry":["They're good. Call it in!","Shields up!"],
   "foe_broken":["Man down! Man down!","Yield. Please, just yield."],
   "crushing_blow":["Tell my sergeant I tried."],
   "foe_deflect":["We train every Frostday, friend."],
   "foe_finishes_string":["That's enough. On the ground."]}),
 "pits_fighter":("Pits fighter",{
   "player_parry":["Oh, they'll love that.","Nice. Do it again and I'll hate you."],
   "foe_broken":["Bell! Somebody ring the bell!"],
   "crushing_blow":["Good fight. Ow."],
   "foe_deflect":["Crowd paid for a show. Give them one."],
   "foe_finishes_string":["And that's the round."]}),
}
SOUNDS={"thrall":"Every thrall but the Warden. No words ever, only wet sounds a living throat would never make. The strings creak under every move. Parried: a dry rattle from the chest. Broken: joints bend the wrong way without a cry. Crushing blow: the strings go slack and the body drops like a sack. They never call for help and never flee.",
 "beast":"Wildlife: snarl on parry, a high yelp on break, silence on the crushing blow. Pack Hunters and the Beast tribes sound like animals gone wrong: a giggling pant that never stops, a gurgle on parry, a shriek cut short on the crushing blow.",
 "binder":"Mostly wasp, green shell slick with goo, cazador-fast (Oriid 12/04). Its drone carries through walls and rises to a whine as it lines up a dive. A dry clack of mandibles on a parry, a wet click as the sting sets, and a buzz that cuts off dead on the crushing blow.",
 "hulk":"A carcass in heavy plate (Oriid 12/04). Plates grind on every step, and something sloshes inside. A snort and the ball glove scraping stone before a charge, a rising grunt as it winds the ball back for a swing. A clang and a stamp on a parry, and a long fall that shakes the ground on the crushing blow.",
 "hulk_bare":"Open-hand Hulk (Oriid 12/04, variant). The fingers crack as the hand spreads before a grab. A wet slap when it catches someone, and a heavy grunt on the throw.",
 "hulk_claw":"Crushing-claw Hulk (Oriid 12/04, variant). Two dry clacks before the snap, then a shell crack as it shuts. A grinding squeal when a missed snap jams the claw.",
 "hulk_shield":"Shielded Hulk (Oriid 12/04, variant). The iron rings on every hit. A scrape as the shield draws back before a bash, and a boom when it lands."}

# Companions. Wade is silent all game: his reactions are gesture cards (animation notes), never voice.
COMP={
 "saiya":("Saiya",{
   "player_parry":["Nice. Do that again, it was cheap.","Clean turn."],
   "foe_broken":["It's open. Go!","That one's done haggling."],
   "crushing_blow":["Sold.","Well. That settles the account."],
   "player_broken":["Up! You can owe me later.","Get off the floor. It's filthy."],
   "foe_deflect":["They read you. Change your price."]}),
 "rhen":("Rhen Windmane",{
   "player_parry":["Ha! Again!","Like turning a horse. Good."],
   "foe_broken":["Down! Ride it down!","It's reeling. Finish it!"],
   "crushing_blow":["The Clans will sing that one. Badly.","That's how it's done."],
   "player_broken":["Up. The ground's no place for you.","On your feet, I've got the flank."],
   "foe_deflect":["They saw it coming. Come in from the side."]}),
 "kaelin":("Kaelin Windreed",{
   "player_parry":["I heard that one ring.","Good. Keep listening for it."],
   "foe_broken":["It's breaking. I can hear it.","Now. Before it remembers itself."],
   "crushing_blow":["Quiet now.","That's one less voice."],
   "player_broken":["Breathe. I'm here. Get up.","Up. Please."],
   "foe_deflect":["They're listening too. Change the beat."]}),
 "lirael":("Lirael Mossvein",{
   "player_parry":["Neat. Waste nothing.","Good. You'll last."],
   "foe_broken":["It's done bending. Cut.","There. Like a dead branch."],
   "crushing_blow":["Back to the soil.","Clean. I hate the messy ones."],
   "player_broken":["Stay still a moment. ...Now get up.","You're not allowed to die. I've just mended you."],
   "foe_deflect":["You're forcing it. Stop forcing it."]}),
}
WADE={"player_parry":"A short nod, eyes still on his own foe.","foe_broken":"He shifts his feet to cover your open side.","crushing_blow":"He lowers his sword half an inch. That's praise.","player_broken":"He steps across you and takes the next blow on his shield arm.","foe_deflect":"He taps his own blade twice: watch the wrist."}

# Weave arts (Oriid's card: Weave into the weapon string) and the four returning crouched casts. Names stay as systems gave them.
ARTS=[
 ("pyre","Flame arc","Swing wide and let the fire finish the circle.",{"rhen":"Wide and hot. Mind my horse.","saiya":"Burning everyone at once. Efficient."}),
 ("hoarfrost","Shatter slam","Bring the blade down, and the cold runs out from it like a cracked pond.",{"lirael":"Cold makes them brittle. Good.","kaelin":"The ground rang with that one."}),
 ("volt","Lightning lunge","The step and the strike arrive together. The thunder comes after.",{"rhen":"Faster than a Windborne charge. Don't tell the Khaness.","saiya":"I had that power once. You use it better."}),
 ("aqua","Undertow","The blow pulls the water out of them and gives a little of it back to you.",{"lirael":"You took and gave in one cut. That's healing.","saiya":"Aqua always did hate waste."}),
 ("thrum","Ringing blow","Strike like a bell-ringer. They feel it in the bone before the skin.",{"kaelin":"I can still hear it in my teeth.","rhen":"Like hitting an anvil with a mountain."}),
 ("draw","Reeling hook","The edge reaches further than your arm, and brings back whatever it catches.",{"saiya":"Come here, you. Oh, they did.","lirael":"Pulled up by the roots."}),
 ("dawnlight","Dawn cut","A cut of slow sunlight. Whatever was hiding in its arc stops hiding.",{"kaelin":"It looked like morning in there.","rhen":"Now I can see them. Now they're mine."}),
]
CASTS=[
 ("volt","Load","Crouch and lay the charge on quietly. Something else gets to set it off.",{"saiya":"Loaded and not a spark showing. Sneaky."}),
 ("dawnlight","Shroud","Even the dawn throws a shadow. Pour a little of it where you need it, and whoever stands inside is gone for a while.",{"rhen":"Where did I go? ...Oh, that's good."}),
 ("thrum","Weld prop","Tell the loose thing to stay. It stays. So does anyone too slow to step away.",{"lirael":"Pinned like a moth. Kinder than it sounds."}),
 ("dawnlight","Careless flare","Mend too hard and the light gets into your own eyes. A gentler mend costs less.",{"kaelin":"You're squinting. You overdid it."}),
]
for g,(_,d) in list(FOES.items())+list(COMP.items()):
    for e,ls in d.items():
        for l in ls: lint(l,(g,e))
for a in ARTS+CASTS:
    lint(a[1],a); lint(a[2],a)
    for v in a[3].values(): lint(v,a)
for v in WADE.values(): lint(v,"wade")
out=dict(schemaVersion=1,draft=True,status="DRAFT, story thread (Claude) 2026-12-03",
 about="Combat barks and weave art text. Foe and companion lines fire on combat events from the combat code; pick one line at random, at most one bark per 4 s per speaker and never two speakers at once. Companion lines need the companion in the party (comp.<id>.state=party). Weave art and cast lines are the codex and tooltip flavour; the companion line plays the first time the player uses that art with them present.",
 source="Claude/scripts/combat_barks.py; systems/Combat_weapons_and_weave_v1_OPTION.md",
 events=EVENTS,
 foes={k:dict(label=v[0],lines=v[1]) for k,v in FOES.items()},
 sounds_only=SOUNDS,
 companions={k:dict(label=v[0],lines=v[1]) for k,v in COMP.items()},
 wade_gestures=WADE,
 weave_arts=[dict(power=p,name=n,flavour=f,first_use=fu) for p,n,f,fu in ARTS],
 crouched_casts=[dict(power=p,name=n,flavour=f,first_use=fu) for p,n,f,fu in CASTS])
os.makedirs(os.path.join(HERE,"encounters"),exist_ok=True)
json.dump(out,open(os.path.join(HERE,"encounters","combat_barks_v1.json"),"w"),indent=1,ensure_ascii=False)
NAME={"saiya":"Saiya","rhen":"Rhen","kaelin":"Kaelin","lirael":"Lirael"}
L=["POSITION Combat barks and weave text v1 (Claude): OPTION, paper only. Not canon. Luna owns final wording.","",
 "# Combat barks and weave art text (DRAFT)","",
 "Claude · 2026-12-03. Written for the combat pass in `Claude/systems/Combat_weapons_and_weave_v1_OPTION.md`. Data: `Claude/scripts/encounters/combat_barks_v1.json`, generated by `scripts/combat_barks.py`.","",
 "## Rules","",
 "- One random line per event, at most one bark every 4 s per speaker, and never two speakers at once.",
 "- Thralls are mindless and never flee, so they never speak. The Warden is the exception: it leads, it has honour and it talks (Oriid 12/04). It keeps a mind (Oriid card, 12/04). Beasts make sounds only. Wade is silent, so he gets gesture cards (animation notes) instead of lines.",
 "- `foe_deflect` lines wait for enemy parry, which is not built yet.","",
 "## Weave arts","","| Power | Art | Flavour (codex and tooltip) | First use, companion line |","|---|---|---|---|"]
for p,n,f,fu in ARTS: L.append(f"| {p} | {n} | {f} | "+"; ".join(f"{NAME[k]}: \"{v}\"" for k,v in fu.items())+" |")
L+=["","## Returning crouched casts","","| Power | Cast | Flavour | First use, companion line |","|---|---|---|---|"]
for p,n,f,fu in CASTS: L.append(f"| {p} | {n} | {f} | "+"; ".join(f"{NAME[k]}: \"{v}\"" for k,v in fu.items())+" |")
L+=["","## Events","","| Event | When |","|---|---|"]+[f"| `{k}` | {v} |" for k,v in EVENTS.items()]
for title,src in (("Foe barks",FOES),("Companion barks",COMP)):
    L+=["",f"## {title}",""]
    for k,(lab,d) in src.items():
        L.append(f"**{lab}**"); L.append("")
        for e,ls in d.items(): L.append(f"- `{e}`: "+" / ".join(f"\"{x}\"" for x in ls))
        L.append("")
L+=["## Wade's gesture cards",""]+[f"- `{k}`: {v}" for k,v in WADE.items()]
L+=["","## Sounds only",""]+[f"- **{k}:** {v}" for k,v in SOUNDS.items()]
p=os.path.join(ROOT,"story","Combat_barks_and_weave_text_v1_OPTION.md"); open(p,"w").write("\n".join(L)+"\n")
n=sum(len(ls) for _,(_,d) in list(FOES.items())+list(COMP.items()) for ls in d.values())
print("combat barks",n,"arts",len(ARTS),"casts",len(CASTS))
