#!/usr/bin/env python3
"""Living-world text (2026-12-04, coordinator relay 01:17Z) for the AI director thread (AI_director_and_living_world_v1).
Townsfolk reaction barks per world stimulus, the Guard's steady lines, wildlife sound cues, the leaderless pack
(Oriid's card 12/04: Pack Hunters panic, two or fewer run; Hulks go berserk; other thralls stand slack ~2 s then fight
feral), and weather small talk by region. Thralls and beasts are mindless, so they get sound cues only, never words.
Ids follow the director's stimulus names (fire, blast, fight, body, lightning, cast, scream, corrupted) so the bus can
key straight in; the AI thread may rename, and its names win. Writes scripts/text/living_world.json and
story/Living_world_text_v1_OPTION.md, mirrors both. DRAFT."""
import json, os, re, sys, shutil
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import no_three
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE); MIR="/mnt/project-files/v9-plan"
X=[re.compile(p,re.I) for p in [r"\bcombo\b",r",\s*not\s+\w+",r"\bnot\s+\w+,\s*but\b",r"\bfavou?r\b",r"\bcolou?r\b",r"lamp-bearer",r"\bposture\b",
   r"\b(temperance|chastity|diligence|kindness|charity|humility|patien\w*|virtues?)\b",r"\b(press|button|trigger|bumper|LB|RB|LT|RT|mouse|click)\b",
   r"\b(Celestial|moon|eclipse|Wade|Rabbit|Unknown|Cassius)\b",r"\bblood\w*\b|\bgore\b"]]+[re.compile(r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b")]
def lint(s,w):
    for b in X: assert not b.search(s),(w,s,b.pattern)
    no_three(w,s); assert len(s)<=70,(w,len(s)); return s

# Townsfolk: stimulus -> cries while running (first hop) and lines once shaken indoors / at a window.
TOWN={
 "fire":     (["Fire! Get water!","It's catching! Run!","Fire on the street!"],["Is it out? Tell me it's out.","My whole row could have gone up."]),
 "blast":    (["Get down!","What was that?","Off the street!"],["My ears are still ringing.","Something went off out there."]),
 "fight":    (["They're fighting! Move!","Get the children in!","Again? Here?"],["Is it over? Is anyone hurt?","I heard steel. Close the shutters."]),
 "body":     (["There's someone down!","Don't look. Keep walking.","Call the Guard!"],["Who was it? Did you see?","Nobody should lie in the street like that."]),
 "lightning":(["That hit close!","Off the high street!","Get under a roof!"],["The storm's right over us.","It struck the bell tower again."]),
 "cast":     (["Stand back, they're channelling!","Mind the light!"],["Strong one, that. Kept my distance.","Never get used to seeing that."]),
 "scream":   (["Someone screamed. Run!","What's happening?"],["I heard it too. Don't go out."]),
 "corrupted":(["Thralls! Thralls in the street!","Something's wrong with that thing!","Bar the doors!"],["It walked right past my door.","They don't even breathe. Did you see?"]),
 "storm":    (["Get the washing in!","Storm's coming. Inside!"],["Rain on the roof. I'll take it."]),
}
GUARD={
 "fight":["Stand aside. Guard business.","Keep back. We have this."],
 "body":["Nobody touch it. Fetch the sergeant."],
 "corrupted":["Shields up! Hold the street!","Thralls. Ring the bell."],
 "fire":["Buckets! Form a line!"],
 "player":["Easy with that blade, friend.","Move along."],
}
# Townsfolk noticing the player, outside any panic. Keyed by what the player is doing.
PLAYER={
 "greet":["Morning.","Evening, friend.","Safe roads."],
 "armed":["Put that away in the market, please.","Careful where you point that."],
 "after_fight":["You look like you need a sit-down.","Thank you. I think.","Was that you out there?"],
 "known_hero":["That's the one who held the plaza.","My boy says you're the reason we sleep."],
 "known_feared":["Don't look at them. Keep walking.","That's the one. Shut the door."],
}
# Mindless: sound cues only. (cue id, description)
WILD={
 "herd_bolt":"Deer, elk and bison: a sharp snort, then hooves together all at once.",
 "small_bolt":"Rabbits, foxes and marmots: a whistle or a squeak, then rustling away.",
 "predator_warn":"Wolves and bears: a low growl, then a huff before they move.",
 "bird_scatter":"Herons and eagles: a clatter of wings and one hoarse call.",
 "fears_corrupted":"Any animal near a Corrupted foe: it freezes silent, then bolts without a sound.",
 "calm_night":"At night, calm animals settle: soft breathing, the odd shuffle, nothing more.",
}
PACK={
 "warden_falls":"Every Pack Hunter in the pack jerks at once, as if the strings were yanked. The giggling pant stops dead.",
 "panic":"The pack breaks formation. Their pant turns to high yelps that overlap and go out of step with each other, like dogs that have lost the scent.",
 "rout":"Two or fewer left: they run. A thin, wavering whine that fades as they go, claws scrabbling on stone.",
 "gone":"One that gets clear makes no sound at all. It is just gone.",
}
HULK={
 "chain_snap":"The chain hits the ground with a long rattle, then a crack as the collar gives.",
 "berserk_roar":"A bellow from a throat that has no breath, more grinding than roar, as loud as it gets.",
 "berserk_move":"Plates grinding twice as fast, and footfalls that don't wait for each other. Something sloshes with every step.",
 "berserk_swing":"The ball glove whistles in a wide arc, with no wind-up grunt any more, only the swing.",
}
SLACK={
 "slack":"Strings go loose with a soft creak and the body sags, arms hanging, for about two seconds. Total silence.",
 "feral":"Then a wet click as the strings snap taut, and it comes on twitching, faster and without a pattern.",
}
# Weather small talk, by region and weather. Region ids follow World_map_v1; weather ids follow the weather thread's names
# where known (rain, storm, snow, fog, heat, wind, clear) plus azure_expanse's low_tide and war_currents.
WEATHER={
 "city":{"rain":["Gutters are running again.","Good day to stay in."],"storm":["Bell tower took a strike last year.","Shutters down, everyone."],
         "fog":["Can't see the Spine from here.","Fog off the lake again."],"clear":["Lovely day for it.","Market'll be full."]},
 "endless_reach":{"wind":["Wind never stops out here.","Hold on to your hat."],"storm":["Thunder's Crown is talking.","The herds will run tonight."],
                  "clear":["You can see clear to the Crown.","Good grass this year."]},
 "verdant_crowns":{"snow":["Snow on the pass already.","Keep to the marked path."],"wind":["Wind's cold off the peaks."],
                   "clear":["Observatory's catching the light."]},
 "ice_range":{"snow":["Can't feel my fingers.","Snow hides the cracks. Mind your step."],"clear":["Cold and bright. Worst kind."]},
 "whispering_groves":{"rain":["Trees drink before we do.","Listen. The leaves are talking."],"fog":["Stay on the path in this.","The Groves get loud in fog."]},
 "twin_mirrors":{"clear":["Lake's like glass today.","Two skies, when it's this still."],"wind":["Waves on the lake. Boats stay in."],
                 "fog":["Can't tell water from sky."]},
 "verdant_veil":{"rain":["The Veil smells green after rain.","The trees ring when it rains."],"heat":["Close in the woods today.","Even the birds are quiet."]},
 "east_farms":{"heat":["Too hot to cut hay.","Need rain before the week's out."],"rain":["Rain at last. The fields needed it."],
               "clear":["Good drying weather."]},
 "azure_expanse":{"low_tide":["Tide's out. Mind the wrecks.","Low tide shows what the sea keeps."],
                  "war_currents":["Nobody sails in war currents.","Current's pulling hard today."],"storm":["Boats in, nets in!"],
                  "clear":["Water's clear to the bottom today."]},
 "frostshatter_peaks":{"snow":["Snow up to the knees.","The peaks don't forgive."],"wind":["Wind's screaming off the ridge."]},
 "old_castle":{"fog":["Can barely see the tower.","The pond steams in the morning."],"rain":["The causeway floods in this."]},
}

J={"schemaVersion":1,"status":"DRAFT","source":"Claude/scripts/living_world_text.py",
 "note":"Townsfolk and the Guard speak (floating talk); wildlife, thralls and beasts get sound cues only. Ids follow the AI director's stimuli; the AI thread's names win.",
 "townsfolk":{k:{"flee":[lint(x,"town."+k) for x in a],"shaken":[lint(x,"town."+k) for x in b]} for k,(a,b) in TOWN.items()},
 "guard":{k:[lint(x,"guard."+k) for x in v] for k,v in GUARD.items()},
 "player":{k:[lint(x,"player."+k) for x in v] for k,v in PLAYER.items()},
 "wildlife_sounds":WILD,"leaderless_pack_sounds":PACK,"berserk_hulk_sounds":HULK,"slack_thrall_sounds":SLACK,
 "weather":{r:{w:[lint(x,f"weather.{r}.{w}") for x in v] for w,v in d.items()} for r,d in WEATHER.items()}}
p=os.path.join(HERE,"text/living_world.json"); json.dump(J,open(p,"w"),indent=1,ensure_ascii=False)

L=["POSITION Living-world text v1 (Claude): OPTION, paper only. Reaction barks, sound cues and weather small talk for the AI director's living world.","",
 "# Living-world text v1 (DRAFT)","",
 "Claude · 2026-12-04. For `AI_director_and_living_world_v1_OPTION.md`. Data: `Claude/scripts/text/living_world.json`, generated by `scripts/living_world_text.py`.","",
 "- **Townsfolk and the Guard speak** as floating talk. **Wildlife, thralls and beasts are sound cues only,** because they're mindless. Wardens have their own barks (`Combat_barks_and_weave_text_v1_OPTION.md`).",
 "- **Ids follow the director's stimuli:** fire, blast, fight, body, lightning, cast, scream, corrupted, plus storm. The AI thread's names win if they differ.",
 "- **The leaderless pack follows Oriid's card (12/04):** Pack Hunters panic, and two or fewer run. Hulks go berserk. Other thralls stand slack about 2 s, then fight feral. Wardens never flee.","",
 "## Townsfolk","","| Stimulus | While running | Shaken, indoors |","|---|---|---|"]
L+=[f"| `{k}` | {' / '.join(a)} | {' / '.join(b)} |" for k,(a,b) in TOWN.items()]
L+=["","## The Guard (doesn't run from fights, bodies or screams)",""]+[f"- `{k}`: {' / '.join(v)}" for k,v in GUARD.items()]
L+=["","## Townsfolk and the player",""]+[f"- `{k}`: {' / '.join(v)}" for k,v in PLAYER.items()]
L+=["","## Wildlife (sound cues)",""]+[f"- `{k}`: {v}" for k,v in WILD.items()]
L+=["","## Leaderless pack: when the Warden falls (sound cues)",""]+[f"- `{k}`: {v}" for k,v in PACK.items()]
L+=["","## Berserk Hulk (sound cues)",""]+[f"- `{k}`: {v}" for k,v in HULK.items()]
L+=["","## Other thralls: slack, then feral (sound cues)",""]+[f"- `{k}`: {v}" for k,v in SLACK.items()]
L+=["","## Weather small talk, by region",""]
for r,d in WEATHER.items():
    L.append(f"- **{r}:** "+"; ".join(f"*{w}*: {' / '.join(v)}" for w,v in d.items()))
L+=["","## Notes","",
 "- `player.known_hero` and `known_feared` need a Standing hook. Suggested: the district's Standing band, or the Lantern and Iron lean.",
 "- The region ids follow `World_map_v1_OPTION.md`. Weather ids beyond rain, storm, snow, fog, heat, wind and clear come from the build's notes (`low_tide`, `war_currents`).",""]
d=os.path.join(ROOT,"story/Living_world_text_v1_OPTION.md"); open(d,"w").write("\n".join(L))
for f in (p,d):
    r=os.path.relpath(f,ROOT); os.makedirs(os.path.dirname(os.path.join(MIR,r)),exist_ok=True); shutil.copy(f,os.path.join(MIR,r))
print("townsfolk",len(TOWN),"regions",len(WEATHER))
