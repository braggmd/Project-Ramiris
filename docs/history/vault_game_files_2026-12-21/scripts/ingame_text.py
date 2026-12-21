# Builds the in-game text files (data/text/*.json) from the systems thread's ids in /mnt/project-files/v9-data/data/.
# Every string is a [DRAFT - Claude] placeholder for Luna. Run: python3 ingame_text.py
import json, re, os
D="/mnt/project-files/v9-data/data/"
OUTS=["/home/user/oriid-s-obsidian-library/Claude/scripts/text","/mnt/project-files/v9-plan/scripts/text"]
def L(f):
    s=open(D+f).read(); s=re.sub(r"^\s*//.*$","",s,flags=re.M); return json.loads(s)
BAD=[re.compile(r"\bcombo\b",re.I),re.compile(r",\s*not\s+\w+",re.I),re.compile(r"\bnot\s+\w+,\s*but\b",re.I)]
def check(o,path="."):
    if isinstance(o,dict):
        for k,v in o.items(): check(v,path+"."+k)
    elif isinstance(o,list):
        for i,v in enumerate(o): check(v,f"{path}[{i}]")
    elif isinstance(o,str):
        for b in BAD: assert not b.search(o),(path,o)
FILES={}
def out(name,about,body):
    check(body); FILES[name]={"schemaVersion":1,"status":"DRAFT","draft":True,"about":about,"source":"Claude/scripts/ingame_text.py (story thread). Ids from /mnt/project-files/v9-data/data/ (systems thread).",**body}

# ---------------- items ----------------
ITEMS=L("items/items.json")["items"]
W={
"street_cleaver":"A butcher's chopper someone sharpened past its purpose. Heavy at the tip, honest in the hand.",
"knights_sword":"A Guard officer's straight blade, balanced for long days. The crossguard carries the old sun, half worn away.",
"lamplighters_hookblade":"A lamplighter's hook with an edge ground into the curve. It still trims wicks between fights.",
"solari_sunsabre":"A House Solari sabre with a gilded guard. Fast and showy, and the gold scratches if you parry steel.",
"clan_sickle_sword":"A Windborne bronze sickle-sword, curved for cutting from the saddle. Rhen's Clan names theirs.",
"guard_flechette":"A short Guard thrusting blade, narrow enough to find gaps in plate.",
"guard_pike":"An ash pike from the Muster Stair racks. Keep them at the end of it.",
"thalor_boarding_spear":"A House Thalor spear with a hooked head for pulling men off rails and ladders.",
"hunters_javelin":"A light throwing spear from the outskirts. Wood shaft, so it burns if you let it.",
"shadow_needle":"A Syndicate needle-blade, thin as a reed. Made for one quiet strike.",
"rondel_dagger":"A round-guarded dagger made to punch through mail. Old Guard issue.",
"twin_stilettos":"A matched pair of stilettos, light enough to fight with both hands.",
"knuckle_spikes":"Iron knuckles with short spikes. Dustveil's answer to a closed door.",
"iron_maul":"A long-hafted maul. Slow to swing and hard to stop.",
"shock_baton":"A Guard baton with a crystal cell in the grip. A charged hit stuns.",
"veyra_ore_hammer":"A House Veyra mining hammer of ore-iron. It cracks stone and the things hiding behind it.",
"quarterstaff":"A plain hardwood staff. Reach, guard and a good walking stick.",
"masons_mallet":"A stone-headed mallet from the Spine works. It carries no current, which matters when Volt is in the air.",
"field_bandage":"A rolled Guard bandage. Stops the light leaking from a small wound.",
"linen_wrap":"Clean linen, boiled twice. Slower than a bandage, kinder to the skin.",
"herbal_salve":"Grove herbs in fat. Takes the sting out and helps a wound close.",
"menders_poultice":"A relief-hall poultice. It works. Nobody asks where the recipe came from.",
"stitch_kit":"Needle, gut thread and a steady hand. Closes a deep cut for good.",
"shrine_water":"Water drawn at a crystal shrine. It feels warm going down.",
"healers_draught":"A bitter tonic from an Inkward apothecary. Heals a great deal, slowly.",
"bone_set_splint":"Two slats and a strap. Sets a broken limb so you can keep moving.",
"echo_vial_harmony":"A crystal vial that hums one clean note. Steadies your energy over a short while.",
"echo_vial_steady":"A vial with a low, even hum. Your energy stops draining for a moment.",
"echo_vial_surge":"A vial that rings sharp when shaken. A fast burst of energy, and a headache after.",
"crystal_dust_tea":"Tea with a pinch of crystal dust. The Veinworks crews drink it on night shifts.",
"charge_salts":"Salts that crackle on the tongue. Restores energy in one go.",
"overload_ward":"A small charm of wound wire. Holds off overload for a few seconds when your hands are too full of power.",
"festival_skewers":"Grilled meat on a stick, sold on every corner of the Ring at Equinox.",
"ring_bread":"A round loaf with a hole in the middle, for carrying on a string. Lumen Ring's bread.",
"lantern_pie":"A small pie with a sugar window in the crust. Crown Terraces sells them warm.",
"dustveil_noodles":"Hot noodles in a paper cone, heavy on pepper. Cheap, and they keep you going.",
"smoked_eel":"Eel smoked over Veinworks furnace heat. Salty, rich, very filling.",
"honey_cakes":"Small cakes the Inkward stalls sell to students. Sweet enough to study through.",
"clan_jerky":"Dried bison from the Endless Reach. Keeps for a month in a saddlebag.",
"grove_berries":"Dark berries from the Whispering Groves. The Wardens say they help you hear.",
"roast_chestnuts":"Chestnuts roasted in a Warrenrow brazier. Hot in the hand on a cold night.",
"plains_milk":"Fresh milk from the East Farms. Simple and good.",
"drying_powder":"Chalky powder that pulls water out of cloth and skin. Clears being wet.",
"warming_tea":"Spiced tea that keeps the cold off for a while.",
"cooling_salve":"Mint and clay. Keeps heat and burning off you for a while.",
"grounding_chalk":"Rub it on your hands and charge runs into the ground instead of you.",
"sludge_purge":"A foul draught that makes you sick and takes the Cult's black sludge out with it.",
"smelling_salts":"One breath and the dazzle clears from your eyes.",
"antidote":"Clears poison, including the kind on a Shade's blade.",
"ear_plugs":"Waxed plugs. Rattling sound and Thrum shocks hit you much less.",
"night_drops":"Two drops in each eye and the dark goes grey instead of black.",
"focus_incense":"Burn it and breathe. Your aim steadies for a while.",
}
DELI={"solari":("House Solari","Warms you through, and the Solari remember who brings them good food."),
      "thalor":("House Thalor","Cools you for a while, and pleases anyone from House Thalor."),
      "veyra":("House Veyra","Steadies your feet and hands for a while, and pleases anyone from House Veyra.")}
DFIRST={"sunfire_peppers":"Red peppers grown on the Solari terraces. Small and fierce.","ember_glazed_duck":"Duck glazed over open coals until the skin cracks.",
"gilded_honey_wine":"Honey wine with gold leaf floating in it.","lantern_sugar":"Sugar pulled into the shape of a small lamp.",
"radiant_tea":"A bright yellow tea served in Solari halls.","solar_loaf":"A sweet loaf baked in a sun shape.","flamebrandy":"Brandy served lit.",
"frost_oysters":"Oysters packed in ice from the Thalor docks.","ice_wine":"Wine pressed from frozen grapes.","pearl_custard":"A pale custard set in a shell.",
"sea_salt_essence":"A few drops of distilled sea salt, used on the best fish.","snow_sorbet":"Shaved ice with fruit syrup.","glacier_trout":"Trout from the cold lakes in the ice range.",
"mist_liqueur":"A clear liqueur that smokes when poured.","stone_baked_roast":"A roast cooked slowly on hot stone.","orebread":"A dark heavy bread from the Veyra mines.",
"deep_mushroom_pie":"A pie of mushrooms grown in Veyra's deep cellars.","iron_stout":"A black beer the miners swear by.","root_truffles":"Truffles dug from under the old roots.",
"quarry_cheese":"A hard cheese aged in the quarry caves."}
GRADE={"scrap":"Scrap ore from old fittings and broken tools. Fine for repairs.","iron":"Good iron ore. A smith can make real gear from it.","fine":"Fine ore with almost no slag. The best a city smith can work.",
"green":"Fresh-cut timber. It warps if you use it too soon.","seasoned":"Timber dried for a year. Straight and reliable.","heartwood":"Heartwood from a very old tree. Hard as horn.",
"rough":"Rough cloth and raw hide.","woven":"Tight-woven cloth and tanned hide.","oiled":"Waxed cloth and hide that sheds water."}
SH={"Thermal":"Pyre","Kinetic":"Hoarfrost","Electrostatic":"Volt","Aqua":"Aqua","Resonant":"Thrum","Gravitational":"Draw","Luminous":"Dawnlight"}
SHFEEL={"Thermal":"It is warm to touch.","Kinetic":"Frost forms on it in your palm.","Electrostatic":"It snaps when you hold it near metal.","Aqua":"It feels damp, though it isn't.",
"Resonant":"It hums when you tap it.","Gravitational":"It is heavier than it looks.","Luminous":"It glows faintly in the dark."}
SHGR={"chip":"A chip, good for a small fix or a trade.","cut":"Cut by a jeweller. A smith or the Resonant bench can use it.","flawless":"Flawless. Rare, and worth a great deal to the right bench."}
TOOLS={"lockpick_set_bent":"Bent picks from a Dustveil stall. They break if you force them.","lockpick_set_steel":"Proper steel picks. Most city locks give in to them.",
"lockpick_set_master":"A master's set in a leather roll. Even the Houses' locks open, with patience.","whetstone":"A smooth grey stone. Puts the edge back on any blade.",
"aetherium":"A clear crystal that holds a charge of every kind. The Houses guard their stock of it, and the labyrinths keep the rest.",
"veilshard":"A sliver of crystal you can half see through. Light bends wrongly around it.",
"teraforge":"Old metal from the colony ships, harder than anything the city forges now. Only a master can work it.",
"barter_bundle":"Goods tied up for trade: salt, cloth, needles, tea. Worth more far from the city than in it."}
items={}
MISSING=[]
for i in ITEMS:
    iid=i["id"]; name=i["name"]
    if iid in W: d=W[iid]
    elif i.get("group")=="delicacy" and iid in DFIRST: d=DFIRST[iid]+" "+DELI[i["house"]][1]
    elif i.get("material") in ("ore","timber","cloth_and_hide"): d=GRADE[i["grade"]]
    elif i.get("material")=="crystal_shard": d=f"A {SH[i['power']]} crystal. {SHFEEL[i['power']]} {SHGR[i['grade']]}"
    elif iid in TOOLS: d=TOOLS[iid]
    elif i.get("desc") or i.get("note"): d=i.get("desc") or i.get("note"); MISSING.append(iid)
    else: d="[TODO text]"; MISSING.append(iid)
    items[iid]={"name":name,"desc":d}
assert len(items)==len(ITEMS),(len(items),len(ITEMS)); print("items",len(ITEMS),"new items without story text:",len(MISSING))
out("items","Name and description for every item in data/items/items.json.",{"items":items})

# ---------------- powers ----------------
P={x["id"]:x for x in L("powers/powers.json")["powers"]}
PT={
"pyre":("Fire, given first and given by the First King.","Pyre burns. Fire spreads along anything dry or pitch-soaked, so choose what to light. Burning foes lose their nerve."),
"hoarfrost":("Ice that holds.","Hoarfrost chills, then freezes. It makes bridges and walls that melt in time, and a frozen foe shatters under a heavy hit."),
"volt":("Lightning that travels.","Volt chains from foe to foe and runs along metal and water. It wakes dead machines and stuns what it touches."),
"aqua":("Water that heals and moves.","Aqua heals you and the people beside you, and moves water where you need it. It washes out the Cult's black sludge."),
"thrum":("Sound with weight.","Thrum pushes with sound. It rattles foes until their guard drops, cracks hollow walls, and lets you hear what is hidden."),
"draw":("The pull of the deep earth.","Draw pulls and lifts. It moves one thing at a time with great precision, and pulls you to ledges no one else can reach."),
"dawnlight":("Light, granted last.","Dawnlight dazzles, reveals and carries you. It lights what is hidden and, at its height, turns your body to light."),
}
MARK={"burning":"Burning: takes damage over time and is more likely to break and run.","chilled, then frozen":"Chilled, then frozen: slowed, then held in ice. A heavy hit shatters a frozen foe.",
"charged":"Charged: the next Volt hit chains from it to the nearest foe.","wet":"Wet: carries Volt, resists Pyre, and freezes faster.","rattled":"Rattled: guard down for a moment.",
"weighted":"Weighted: slow, and easy to throw.","dazzled":"Dazzled: cannot see you clearly for a moment."}
TIER={2:"Tier 2",3:"Tier 3: choose a fork",4:"Tier 4: a world power",5:"Tier 5: the ultimate"}
ULT={"Kiln Heart":"Your body becomes a kiln and bursts upward. Everything near you burns.","Whiteout":"A wide mist settles around you. You are hidden, and foes inside it slow and chill.",
"Stormcall":"In a storm, lightning falls on every marked foe. Out of one, it falls where you point.","Deluge":"A flood that heals your allies and sweeps foes off their feet.",
"Choir":"A long chord that rattles every foe nearby and breaks their guard.","Event Horizon":"A point that pulls everything in for four seconds, then lets go."}
TWD={"volt.heavy":"A stun in a 6 m circle around you, with a crack loud enough to alert the whole district.",
"thrum.heavy":"A 10 m push of sound that slams foes into walls.","draw.heavy":"A point of pull that holds every foe near it in place for two seconds."}
FK={"hearth":"A warm zone that shields your allies and burns only thralls.","brand":"A burning mark that sends crowds running.",
"rimeward":"Frozen barriers that slow a hostile crowd.","brittle":"Frost that makes armour and targets shatter.",
"relay":"Power the city's machines and lend charge to allies.","arc":"Longer chains, and enemy crystal gear overloads.",
"spring":"Bigger heals that also wash off burning and stun.","current":"Water that shoves foes and turns ground to mud.",
"hush":"Dampen sound around you and quiet your steps.","ring":"Bigger shatters and longer stuns.",
"warmth":"Your Mend heals allies, and your light calms frightened people.","glare":"Blinding bursts, and a strike from inside your Lightstep."}
powers={}
for pid,(tag,desc) in PT.items():
    x=P[pid]
    ult=x["ultimate"] if x["ultimate"] in ULT else "Lightstream"
    pw={"name":x["name"],"tagline":tag,"desc":desc,"mark":MARK[x["mark"]],
        "syncStrike":{"name":{"thrum":"Rattle Strike"}.get(pid) or x["syncStrike"].split(",")[0].replace(" (new)","").strip(),
                      "desc":"Strike a foe carrying this power's mark to set it off."},
        "forks":{f["id"]:{"name":f["name"],"road":f["road"],"desc":FK[f["id"]]} for f in x["forks"]},
        "tiers":{str(k):TIER[k] for k in TIER},
        "ultimate":{"name":ult,"desc":ULT.get(ult,"Your body turns to light and runs along a lane of it, too fast to follow.")}}
    tw=x.get("twinCast") or {}
    pw["twinCast"]={k:{"name":{"draw":"Gravity Well"}.get(pid) or v.get("name") or {"thrum":"The Ram"}.get(pid,"Twin cast"),"desc":TWD.get(pid+"."+k) or v["desc"][:1].upper()+v["desc"][1:]} for k,v in tw.items()}
    if not x["forks"]: pw["forkNote"]="Draw does not fork. It deepens instead."
    powers[pid]=pw
out("powers","Player text for the seven powers: tagline, description, mark, sync strike, forks, tier labels, twin casts and ultimate. Ids follow data/powers/powers.json.",{"powers":powers,"labels":{"fork_change":"Change your fork at a crystal shrine.","tier_up":"{power} reaches {tier}.","ascension_fork":"A second door has opened in {labyrinth}."}})

# ---------------- skills ----------------
S=L("progression/skill_trees.json")
SD={"measure":"Watch a foe's stance and know which way they will move.","perfect_line":"A parried blow opens a free sync strike with any power.",
"throw":"Throw a foe into fire, water, spikes or a drop.","brace":"Plant your feet. Nothing knocks you back.","unstoppable":"A charge that breaks guards, doors and Rebuilt walls.",
"poisoned_edge":"Coat your blade in thrall sludge. Wounds keep hurting.","overcharge_a_crystal":"Push a crystal past its limit for one big blast, without the danger.",
"magazine_juggling":"Swap crystals in the middle of a cast.","rig":"Wire a crystal to a tripwire, a door or a lid.","grammar_engine":"Set one crystal to fire any reaction you have already seen.",
"arrest":"Take a criminal in alive for the bounty.","contract_knives":"Throw a knife, then step to where it lands.","kings_writ":"Once a day, clear your own warrant or order a district shut.",
"fence":"Sell stolen goods without questions.","vanish":"Reach a safehouse and a Manhunt drops to Noticed.","patron":"Fund a district. Its stores fill and its people cheer up.",
"lore_of_foes":"See what a foe is weak to.","deep_reading":"Read a line of Field Grammar mid-fight to undo one enemy reaction.","hunt_the_cult":"Pick up a priest's trail from the signs they leave.",
"purge":"Clean the Cult's sludge from people and water.","veiled_edge":"Your blade carries a second element for ten seconds.","mounts_or_rails_off_road":"Ride or take the rails off the roads.",
"edge_walker":"Survive a short while inside the edge of the storm.","ghost":"After a quiet kill, step back into a crowd and vanish at once.",
"guard_and_parry":"Raise your guard, and time it to parry. A clean parry breaks any ward.","loose_grip":"Hold a weapon loosely for faster, lighter swings.","tight_grip":"Hold a weapon tight for heavier, slower blows.",
"dual_wield":"Fight with a weapon in each hand.","wall_run":"Run along a wall for a few steps.","mantle":"Pull yourself up onto a ledge at chest height.","soft_fall":"Roll as you land and take less from a fall.",
"riposte":"Answer a parry with an instant strike.","feint":"Start a swing and change it halfway.","lunge":"Close the distance in one long step and strike.","bind_the_blade":"Trap a foe's weapon against yours for a moment.",
"off_hand_dagger":"Hold a dagger in the off hand to parry and stab.","counter_step":"Step aside as you parry and come in from the flank.","disarm":"Twist a foe's weapon out of their hand.",
"guard_break":"A blow that knocks a raised guard aside.","wild_swing":"A wide swing that hits everyone in front of you.","shoulder_check":"Barge a foe off balance.","grapple":"Grab a foe and hold them.",
"wall_slam":"Drive a foe into a wall.","heavy_armour_training":"Move and fight in heavy armour without tiring.","quiet_step":"Walk without being heard.","pickpocket":"Take what is in someone's pocket without them noticing.",
"lockpick":"Open locks with picks.","backstab":"Strike an unaware foe from behind.","smoke_and_vanish":"Throw smoke and slip away.","climb_fast":"Climb faster and longer.","mark_a_target":"Tag someone so you can follow them through a crowd.",
"field_repair":"Mend gear in the field.","crystal_trap":"Set a crystal that bursts when someone steps near it.","read_a_conduit":"See how power flows through a machine.","turret_lamp":"Set a lamp that fires your power at foes.",
"salvage":"Strip useful parts from broken machines.","baton_training":"Fight with a baton to subdue without killing.","call_for_backup":"Call the Guard to your side.","read_a_crowd":"See who in a crowd is nervous or armed.",
"pin":"Pin a foe to the ground until help comes.","shield_wall":"Lock shields with nearby Guards.","forged_papers":"Make papers that get you through a gate.","safehouse_network":"Rest and hide in Syndicate safehouses.",
"bribe":"Pay a guard to look away.","heist_planning":"Scout a job and pick the best way in.","crew_call":"Call a Syndicate crew to help.","smugglers_routes":"Move through the city by the smugglers' ways.",
"haggle":"Better prices when buying and selling.","house_credit":"Buy on a House's credit.","hire_retainers":"Pay fighters to walk with you.","buy_a_shop":"Own a shop and take its earnings.",
"trade_routes":"Send goods between districts for profit.","make_charges_disappear":"Have a charge against you lost in the paperwork.","read_glyphs":"Read the old script on walls and doors.",
"identify_relics":"Know what an old object is and what it does.","field_grammar_hint":"Sense where a piece of Field Grammar is hidden.","resonant_crafting_at_grade_2":"Work grade 2 at the Resonant bench.",
"ancient_tech":"Work the colonists' old machines.","silent_oath":"Swear the Flame's oath. Its knights will know you.","flame_sight":"See a Cult censer's wrong smoke from far off.","knightly_forms":"Sword forms from an old knightly order.",
"hold_the_line":"Stand your ground when others break.","tracking":"Follow tracks across open country.","barter":"Trade goods for goods where coin is worth little.","field_cooking":"Cook a proper meal at camp.",
"beast_lore":"Know a beast's habits and where it is weak.","survive_the_storms":"Take less harm from the region storms.","guide_caravans":"Lead a caravan safely through danger."}
skills={}
for sid in S["shared"]: skills[sid]={"name":sid.replace("_"," ").capitalize(),"tree":"shared","desc":SD[sid]}
for grp in ("classes","callings"):
    for c in S[grp]:
        for r in c["rows"]:
            for k in r["skills"]:
                d=SD.get(k["id"]) or (k["desc"][:1].upper()+k["desc"][1:].strip("()")+".")
                d=re.sub(r"\(your 12/02 pick: (.*)\)",r"\1",d).replace("..",".")
                skills[k["id"]]={"name":k["name"],"tree":c["id"],"desc":d}
miss=[k for k,v in skills.items() if not v["desc"]]
assert not miss,miss
trees={c["id"]:c["name"] for g in ("classes","callings") for c in S[g]}
out("skills","Name and description for every skill in data/progression/skill_trees.json, plus tree and attribute names.",
    {"skills":skills,"trees":trees,"attributes":{a:a.capitalize() for a in L("progression/soul.json")["attributes"]},
     "grades":L("progression/soul.json")["grades"]})

# ---------------- bosses ----------------
BC={
"keeper_cinder_warden":("Keeper of the Lamp Cellars","Every fire you light, it drinks.","The braziers go dark. So does it."),
"keeper_rime_bride":("Keeper of the Ice Dungeon","She does what you did, one beat late.","She stops copying, and melts."),
"keeper_linesman":("Keeper of Stormheart","The line holds while he holds it.","The ring closes. He doesn't move again."),
"keeper_drowned_mercy":("Keeper of the Azure Shallows","It isn't angry. It's hurting.","It sinks, and the water goes still."),
"keeper_bellwright":("Keeper of Ironroot","It has rung for centuries. It is waiting for an answer.","The last ring dies away."),
"keeper_last_listener":("Keeper of the Deep Warren","She remembers his voice. Hear her out.","She falls asleep mid-sentence, smiling."),
"keeper_kings_shadow":("Keeper of the First King's tomb","The First King's wrath, left behind.","The shadow thins in the light, and goes."),
"hunt_almoner":("Ysolde Varn, the Almoner","She feeds you first.","Her ledger falls open on the floor."),
"hunt_shepherd":("Radomir Kessel, the Shepherd","He calls himself their servant.","The strung things fall where they stand."),
"hunt_mender":("Baltasar Ondrák, the Mender","It hurts less than it did.","The tanks run clear."),
"hunt_reader":("Konstantin Ruhl, the Reader","He reads aloud, and the world does what it says.","The page goes blank in his hand."),
"hunt_chandler":("Mathilde Saur, the Chandler","She counts what the city can afford.","Her ledger closes, and the power comes back."),
"army_wade":("Wade Merrick, the Cult's Right Hand","He leads the Cult's army. He has never lost a field.","He kneels, and does not raise the sword again."),
"archon_cassius":("Cassius Thorne, the Archon","He has waited since the First War. He can wait through you.","For the first time since the First War, he is tired."),
"hunt_thunderhoof":("The herd bull of the Endless Reach","A Cult censer burns in the grass, and the bull is mad with it.","The herd moves again."),
"hunt_azure_drake":("A sick drake of the Azure Veils","It has learned to follow the drowned bell.","It dives, and doesn't come back up."),
}
bosses={}
for f in sorted(os.listdir(D+"bosses")):
    b=L("bosses/"+f)
    if b["id"] not in BC: continue  # cut (the Vestal, Oriid card 17:07) or not yet written
    t=BC[b["id"]]
    bosses[b["id"]]={"name":b["name"],"card":{"title":b["name"].upper(),"subtitle":t[0].split(", ",1)[-1],"line":t[1]},"defeat":t[2]}
out("bosses","Intro card (title, subtitle, one line) and defeat line for every boss in data/bosses/. The Last Listener is no fight; its card plays as she begins.",{"bosses":bosses})

# ---------------- barks ----------------
C=L("world/crowd.json"); LAW=L("law/levels.json")
barks={
 "alarm":{
  "ordinary":{"uneasy":["Put that away.","What's he doing?","Mind yourself."],"afraid":["Run!","Get inside!","Someone call the Guard!"],"panic":["Home, get home!","The Guard, where's the Guard?","Leave it, leave everything!"]},
  "guard":{"uneasy":["Easy there.","Hands where I can see them.","Keep walking."],"afraid":["Halt!","You. Stop there.","Drop it. Now."],"panic":["Form up!","Line, on me!","Get these people back!"]},
  "tough":{"uneasy":["Problem?","You lost?","Wrong street, friend."],"afraid":["Want help, or want trouble?","I'm in.","Not my fight."],"panic":["Grab what you can!","Every man for himself.","Go, go!"]}},
 "triggers":{"weapon_drawn":["Steel out, in the market?"],"run_through_crowd":["Watch it!","Hey!"],"cast":["Did you see that? His hands!","Power. In the street."],
  "cult_sign":["That mark again.","Someone's painted that on the well."],"fight":["Fight! Fight in the street!"],"crime_seen":["Thief!","He took it, I saw him!"],
  "big_cast":["Gods above.","Get away from him!"],"body":["Is he breathing?","Don't touch it."],"monster":["What is that thing?","Beasts! In the Ring!"],
  "fire_spreading":["Fire! Water, bring water!"],"district_dark":["The lamps are out.","It's dark. Why is it dark?"]},
 "archetypes":{"child":["Look, look! Over there!","It's him!"],"elder":["In my day you walked.","Stop that this instant."],"house_servant":["I'll fetch the retainers."],
  "dustveil":["Didn't see a thing.","Cost you to remember."],"rabbit_folk":["...","You heard nothing."]},
 "standing":{"high":["I'll help you. What do you need?","They went that way."],"low":["There! That's the one!","Guard! Over here!"]},
 "weather":{"rain":["Under the arch, quick.","Soaked through."],"storm":["Shutters down!"],"fog":["Can't see my own hand."],"snow":["Snow! Snow!"],"heat":["Too hot to breathe."]},
 "festival":["Happy Equinox!","Lamps up, lamps up!"],
 "cityMoments":{"lamp_lighting":["Lamps! Lamps going up!"],"lamp_snuff":["Morning. Lamps down."]},
 "warrant":{str(l["level"]):{"name":l["name"],"guard":[]} for l in LAW["levels"]},
}
WL={1:["You. I've got my eye on you.","Move along, and keep it clean."],2:["That's the one. Take them quiet.","You're coming with us."],
    3:["Sergeant! Over here!","Box them in."],4:["King's Guard! Clear the street!","Officer's orders. No one leaves the district."],5:["Shoot on sight.","Seal the gates."]}
for k in barks["warrant"]: barks["warrant"][k]["guard"]=WL.get(int(k),["Stop!"])
for t in C["alarm"]["triggers"].values():
    for x in t: assert x in barks["triggers"],x
out("barks","Crowd and Guard barks keyed to data/world/crowd.json (alarm levels by reaction kind, triggers, archetypes, Standing, weather, festival, city moments) and data/law/levels.json (warrant levels). One line plays per bark event; the crowd system picks at random without repeating.",{"barks":barks})

# ---------------- first-room hints ----------------
LB={x["id"]:x for x in L("labyrinths/labyrinths.json")["labyrinths"]}
HINT={"pyre":"The lamp at the bottom of the stair is cold. So are your hands.",
"hoarfrost":"The gap is too wide to jump. The air over it is very cold.",
"volt":"The pylon is dead. The hair on your arms is standing up.",
"aqua":"Something at the bottom of the pool is hurt. The water is waiting.",
"thrum":"The tree rang when you touched it. It is still waiting for the other note.",
"draw":"You are falling. One wall is pulling at you harder than the others.",
"dawnlight":"The light moves across the floor. Outside it, you can't go on."}
hints={}
for el,h in HINT.items():
    rooms=LB[el]["firstPass"]["rooms"] if LB.get(el,{}).get("firstPass") else []
    r1=rooms[0]["id"] if rooms else f"{el}_r1"
    hints[el]={"room":r1,"hint":h,"after_seconds":45}
out("hints","One first-room power hint per labyrinth. It shows once, as a passing line of thought, only if the player has not cast for 45 seconds in the first room. No arrows, no button prompts (Oriid: no babying).",{"hints":hints})

# ---------------- menu and HUD ----------------
ACC=L("difficulty/difficulty.json")["accessibility"]
def human(k): return re.sub(r"_(\d+)$",r" (\1)",k).replace("_"," ").capitalize()
ui={
 "pause":{"tabs":{"journal":"Journal","inventory":"Inventory","skills":"Skills","map":"Map","codex":"Codex","system":"System"},"resume":"Resume"},
 "journal":{"sections":{"tracked":"Tracked","active":"Active","leads":"Heard of","done":"Done","failed":"Failed","hunt_board":"The Six Faces","trials":"King's Trials","grammar":"Field Grammar","notes":"Notes"},
   "kinds":{"main":"Main","labyrinth":"Labyrinth","priest_hunt":"Priest hunt","faction":"Faction","companion":"Companion","district":"District","skill":"Skill and Growth","street_event":"Street","work_order":"Work order"},
   "states":{"heard":"Heard of","active":"Active","done":"Done","failed":"Failed","changed":"Changed"},
   "track":"Track","untrack":"Stop tracking","timer":"There isn't much time.","empty":"Nothing yet. Listen to people."},
 "inventory":{"hands":{"left":"Left hand","right":"Right hand"},"slots":{"head":"Head","body":"Body","hands":"Hands","feet":"Feet","charm":"Charm"},"use":"Use","drop":"Drop","equip":"Equip","weight":"Weight","marks":"Marks"},
 "skills":{"columns":{"body":"Body","skills":"Skills","powers":"Powers"},"level":"Soul Level {n}","points":"{n} points to spend"},
 "map":{"city":"Lucendra","regions":"The land","you":"You","unknown":"Unexplored"},
 "codex":{"sections":{"people":"People","factions":"Factions","compass":"Compass","field_notes":"Field Notes"},"standing":{"hostile":"Hostile","wary":"Wary","known":"Known","trusted":"Trusted","sworn":"Sworn"},
   "compass":{"lantern":"Lantern","iron":"Iron","known":"Known","unknown":"Unknown","heroic":"Heroic","notorious":"Notorious"}},
 "system":{"save":"Save","load":"Load","settings":"Settings","difficulty":"Difficulty and assists","quit":"Quit","quit_confirm":"Leave the game? Anything since your last save will be lost.",
   "difficulty_rows":{"Harsh":"Harsh","Easier":"Easier"},"assist_pin":"Keep the direction pin on screen","accessibility":{**({k:human(k) for v in ACC.values() for k in v} if isinstance(ACC,dict) else {}),"reduce_flashes":"Reduce flashes"}},
 "hud":{"prompt":{"talk":"Talk","open":"Open","take":"Take","climb":"Climb","read":"Read","light":"Light","sit":"Sit","pick_lock":"Pick lock","hold_to_show":"Hold to show"},
   "money":"{n} marks","clock":{"dawn":"Dawn","day":"Day","dusk":"Dusk","night":"Night"},"warrant":{str(l["level"]):l["name"] for l in LAW["levels"]},
   "overload":"Overload","crystal":"Crystal charge","noticed":"Noticed","hidden":"Hidden"},
 "toasts":{"level_up":"Soul Level {n}","skill_up":"{skill}: {grade}","quest_step":"{quest}: {step}","quest_done":"{quest}: done","quest_failed":"{quest}: failed",
   "quest_heard":"New lead: {quest}","items":"Picked up {items}","standing":"{faction}: {standing}","power_new":"{power}","fork":"{power}: {fork}","saved":"Saved"},
 "death":{"heal":"You wake in a relief hall. A day has passed.","stone":"Light leaves you, and the road keeps a white statue.","rot":"Out here, nothing comes back.","cult":"The Cult's mark is on you. No one wakes from this.",
   "retry":"Try again","load":"Load a save"},
 "title":{"new":"New game","continue":"Continue","load":"Load","settings":"Settings","quit":"Quit","draft_tag":"[DRAFT - Claude]"},
 "coop":{"join":"Press any button to join","leave":"Leave","partner_down":"{name} is down."},
 "endings":{"best":"Ascension","good":"The Seal","temp":"The Seal, for now","iron_seal":"The Iron Seal","damnation":"Damnation","redemption":"Redemption"},
}
out("ui","Menu and HUD strings: pause tabs, journal, inventory, skills, map, codex, system and settings, HUD prompts and labels, toasts, death messages by band, title screen, co-op and ending names. {braces} are filled by the game.",{"strings":ui})

for d in OUTS:
    os.makedirs(d,exist_ok=True)
    for n,o in FILES.items(): json.dump(o,open(f"{d}/{n}.json","w"),indent=1,ensure_ascii=False)
def count(o):
    if isinstance(o,dict): return sum(count(v) for k,v in o.items() if k not in ("schemaVersion","status","draft","about","source"))
    if isinstance(o,list): return sum(count(v) for v in o)
    return 1 if isinstance(o,str) else 0
for n,o in FILES.items(): print(n,count(o),"strings")
