# Repeatable world content v1 (2026-12-03, coordinator relay 01:14Z): work-board notices and radiant templates per region, road encounters by time and weather,
# tavern rumours that rotate with world state, and Lead hints for the Collector's book and the lore hunt. DRAFT. Luna owns wording; systems owns the numbers.
# Writes scripts/encounters/world_content_v1.json (data for the systems thread; sync skips encounters/, so systems copies it to data/world/) and
# story/Repeatable_world_content_v1_OPTION.md. Mirrors both to project files.
import json, os, re, shutil, collections
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); HERE=os.path.join(ROOT,"scripts"); MIR="/mnt/project-files/v9-plan"
BAD=[re.compile(r"\bcombo\b",re.I),re.compile(r",\s*not\s+\w+",re.I),re.compile(r"\bnot\s+\w+,\s*but\b",re.I),re.compile(r"\b(favor|color|lamp-bearer|lamp shrine)\b",re.I),
     re.compile(r"\b(LB|RB|LT|RT|press [A-Z])\b"),re.compile(r"blood|gore",re.I),re.compile(r"\b(Opus|Sonnet|Haiku|Fable)\b")]
def lint(s,where):
    for b in BAD: assert not b.search(s),(where,s)
    return s

# ---------------- regions: who posts work, which hand-placed sites a notice may point at, what lives there ----------------
REG={
 "city":dict(name="Lucendra (every area's work board)",givers=["Guard post sergeant","Relief hall steward","Inkward Scholar","Veinworks foreman","Dustveil market warden"],
   sites=["the canal steps","the Veinworks slag yard","the Dustveil undercity stair","the Warrenrow digs","the harbour wall"],fauna=["rats the size of cats","a Pack Hunter loose in the drains (Act 2 on)"],
   weather=["rain","fog"],acts=[1,2,3,4,5]),
 "east_farms":dict(name="East Farms",givers=["Farm reeve","Relief hall steward"],sites=["the flood ditch","the old mill race","the windbreak hedge"],
   fauna=["coyotes","foxes at the coops","a few Cultists at night"],weather=["rain","fog"],acts=[1,2,3,4]),
 "crowns":dict(name="Verdant Crowns",givers=["Quarry crew boss","Observatory Scholar"],sites=["the north quarry face","the Observatory road","the marmot scree","the dry cistern"],
   fauna=["wolves (fog brings them)","boar","Pack Hunters (Act 2)"],weather=["fog","rain"],acts=[1,2,3,4]),
 "ice_range":dict(name="The ice range",givers=["Ice cutters' tally-man","A hermit's note on a post"],sites=["the cutting pond","the hermit's bridge","the caribou pass"],
   fauna=["wolverines","lynx","Rimeback (blizzards double them)"],weather=["snow","blizzard"],acts=[1,2,3,4]),
 "groves":dict(name="Whispering Groves",givers=["Grove Warden (Matron Silverwhisper's people)","Relief hall steward"],sites=["the chime ring","the beaver dam","the fallen oak bridge"],
   fauna=["elk","boar","Skirlers (Act 2)"],weather=["Chime Storm","rain"],acts=[1,2,3,4]),
 "lake":dict(name="The great lake (Twin Mirrors)",givers=["Lake ferryman","Dam keeper"],sites=["the dam walk","the reed jetties","the lake-shore cliffs"],
   fauna=["otters","moose at dawn","Stiltwing (fog brings them)"],weather=["fog","rain"],acts=[2,3,4]),
 "reach":dict(name="Endless Reach and the north-east plains",givers=["Windborne rider","Settlement reeve (Hollin's Farm, Two Wells, Millbrook, Redfield, Kettle Ford, Ashby Cross)"],
   sites=["the Herds' Highway","the burned mill","the Scarred Basin rim","the windpump at Two Wells"],fauna=["Thunderhoof herds","Windstriders","Pack Hunters at night"],
   weather=["Thunderstep storm","clear"],acts=[2,3,4]),
 "veil":dict(name="Verdant Veil",givers=["Verdant Kin canopy warden","A Scholar camp"],sites=["the root stair","the canopy lift","the moss bridge"],
   fauna=["bears","Warden and Hulk pairs (Act 3)","Binders at night"],weather=["Veil Storm","rain"],acts=[3,4]),
 "azure":dict(name="Azure Expanse",givers=["Reefborn diver","Harbour master"],sites=["the Shallows tide caves","the reef gate buoy","the wreck line"],
   fauna=["Barnacle Hulks","Brinejaw at night","drakes (War-Currents bring them lower)"],weather=["War-Currents","low tide","rain"],acts=[2,3,4]),
 "peaks":dict(name="Frostshatter Peaks",givers=["Ice cutters' tally-man (posts for the white pass on the ice range board)"],sites=["the white pass"],fauna=["muskox","lynx","Rimeback"],weather=["blizzard"],acts=[3,4],
   note="No work board: the Warrenkin are hidden and nobody posts work here. Rumours and Leads only"),
}

# ---------------- deed tags (virtue meters; side content never touches the ending gate, Oriid 16:35) ----------------
def deed(pair,sign,size="S"): return {"pair":pair,"sign":sign,"size":size}
NONE=None
# ---------------- notice templates ----------------
PAY={"S":[25,50,80,120,120],"M":[40,80,130,190,190]}   # marks by act 1..5; counts toward the shared side+work daily soft cap
T=[]
def tpl(id,kind,title,text,slots,regions,size,res,cool=3,notes=""):
    assert any(r["deed"] is None for r in res),(id,"needs a neutral resolution")
    for r in res: lint(r["label"],id); lint(r["result"],id)
    T.append(dict(id=id,kind=kind,title=lint(title,id),text=lint(text,id),slots=slots,regions=regions,size=size,pay=PAY[size],resolutions=res,cooldown_days=cool,notes=notes))
def R(id,label,result,d=None,standing=None,pay=1.0,heart_tag=None):
    x=dict(id=id,label=label,result=result,deed=d,pay_mult=pay)
    if standing: x["standing"]=standing
    return x
tpl("nt_beast_road","beast","{Beast} on the {road}","{Giver}: Something keeps taking carts on the {road} at {time}. Clear it, or move it on.",
    {"beast":"region fauna, tier fits the act","road":"a placed road segment","time":"the beast's hours (dusk or night)"},["city","crowns","ice_range","groves","lake","reach","veil","east_farms"],"S",
    [R("kill","Kill it.","The road is clear. The carts run again tomorrow.",NONE),
     R("drive","Drive it off with noise or a measured flame.","It goes up the hill and stays there. The carts run, and so does it.",deed("temperance",+1)),
     R("lead","Lead it away to its own ground.","It takes an hour. Nobody sees you do it, and the carts run.",deed("patience",+1),pay=1.0)])
tpl("nt_stragglers","fight","Stragglers from {party}","{Giver}: {count} of the {party} broke off and are camping at {site}. The Guard pays for each one brought in.",
    {"party":"a live raider party (Ash Hounds, Grey Choir, Tallow Men, Redcaps, the Last Tithe in Act 4)","site":"a placed camp near the party's camp","count":"3 to 5"},["reach","lake","east_farms"],"M",
    [R("fight","Clear the camp.","The camp is ash by dawn. The party is one fight weaker.",NONE),
     R("bring_in","Take the ones who yield to the Guard.","The Guard pays a little more for the living. One of them talks, and the party's camp shows on the map.",deed("patience",+1),pay=1.15),
     R("finish","Kill the ones who yield.","The pay is the same. The settlement reeve doesn't shake your hand.",deed("patience",-1,"M"),pay=1.0)],
    notes="A wiped party ends its settlement's raid cycle for good (raiders doc); stragglers only thin it")
tpl("nt_sludge","cult","Sludge at {site}","{Giver}: Black sludge came up at {site} overnight. The animals won't drink. Somebody has to deal with it before it spreads.",
    {"site":"a placed spring, well or pond"},["crowns","groves","reach","veil","lake","east_farms"],"S",
    [R("cleanse","Cleanse it with Aqua.","The water runs clear. A heron is back by evening.",deed("kindness",+1)),
     R("burn","Burn it off, carefully.","It burns down to grey crust and the water comes back slowly.",deed("temperance",+1)),
     R("report","Mark it for the Guard and move on.","A Guard crew seals it two days later. Half pay.",NONE,pay=0.5)],
    notes="Ignored sludge spreads by one site every 3 days (director side content, regions doc rule 6)")
tpl("nt_escort","escort","Walk {who} to {place}","{Giver}: {Who} needs to reach {place} before dark, and the road isn't kind lately.",
    {"who":"pilgrims, a Scholar with instruments, a family moving house","place":"a placed settlement, camp or shrine"},["crowns","groves","reach","lake","veil","azure"],"M",
    [R("arrive","Get them there.","They arrive. One of them remembers your name next time.",NONE),
     R("share","Share your food on the road.","They arrive fed and talkative. Standing with the giver goes up.",deed("charity",+1),standing={"giver":+1}),
     R("charge","Charge them extra halfway, when they can't say no.","They pay. They also tell everyone they meet.",deed("charity",-1,"M"),pay=1.5,standing={"giver":-2})])
tpl("nt_missing","search","Missing: {name}","{Giver}: {Name} went out to {site} and hasn't come back. Last seen at {time}.",
    {"name":"a named person (a child, a herder, a deserter)","site":"a placed site with tracks to read","time":"a clock part"},["city","east_farms","crowns","groves","lake","reach","ice_range"],"S",
    [R("return","Bring them home.","Someone cries at the door. You're given soup whether you want it or not.",NONE),
     R("let_go","They don't want to go back. Let them go and say you found no trace.","No pay. Somewhere a person gets to choose.",deed("humility",+1),pay=0.0),
     R("ransom","Ask the family for more before you say where they are.","They pay. They don't thank you.",deed("charity",-1,"M"),pay=1.5)],
    notes="let_go only on deserter or runaway variants")
tpl("nt_storm_delivery","delivery","Medicine to {place} before the {weather}","{Giver}: A box for {place}. The {weather} is coming in, and after that nobody gets through for a day.",
    {"place":"a placed settlement or camp","weather":"the region's weather, forecast by the board"},["reach","groves","ice_range","azure","veil"],"S",
    [R("deliver","Deliver it in time.","It arrives dry. The weather hits an hour later, and you're inside.",deed("diligence",+1)),
     R("late","Deliver it after the storm.","It still helps. Half pay.",NONE,pay=0.5),
     R("sell","Sell it at the next stall.","Good price. Somebody at {place} goes without.",deed("kindness",-1,"M"),pay=2.0)])
tpl("nt_debt","collect","Collect {amount} from {who}","{Giver}: {Who} owes {amount} marks. Get it, and keep a tenth.",
    {"who":"a named debtor in the city or a settlement","amount":"20 to 200 by act"},["city","reach","east_farms","azure"],"S",
    [R("collect","Collect it.","They pay. It's what they owed.",NONE),
     R("cover","Pay it yourself and tell them it's settled.","You're down the money. They don't know who did it, but the street does.",deed("charity",+1),pay=-1.0),
     R("squeeze","Take extra for your trouble.","They pay twice what they owed. Word gets round.",deed("charity",-1,"M"),pay=2.0)],
    notes="pay -1.0 means the player pays the debt; reward is Standing and the deed")
tpl("nt_repair","fix","Dead {machine} at {site}","{Giver}: The {machine} at {site} stopped. We need it before {deadline}.",
    {"machine":"a pump, a windpump, a ferry winch, a pylon","site":"a placed field-puzzle site (puzzle rules doc)","deadline":"dusk or the next market day"},["east_farms","reach","lake","crowns","city"],"S",
    [R("fix","Fix it properly.","It runs. The giver adds a meal to the pay.",deed("diligence",+1)),
     R("patch","Patch it to get the pay and go.","It runs until tomorrow. Then it doesn't.",deed("diligence",-1),pay=1.0),
     R("plain","Fix it the slow way, by hand.","It runs. Nobody notices how.",NONE)],
    notes="A storm can charge a dead pylon for free (regions doc); Volt is optional")
tpl("nt_stolen","return","Return {item} to {giver}","{Giver}: {Item} was taken from my stall. I know who. I just can't go there.",
    {"item":"a named object with a story","giver":"a stall keeper or a family"},["city","azure","reach"],"S",
    [R("return","Bring it back.","It's back where it belongs, and so is the stall keeper's temper.",NONE),
     R("split","Let the thief keep the part they need to eat, and return the rest.","Smaller pay. The thief nods to you in the street after.",deed("kindness",+1),pay=0.6),
     R("keep","Keep it, and say it was gone.","No pay. You have it.",deed("charity",-1,"M"),pay=0.0)])
tpl("nt_wanted","wanted","Wanted, alive: {name}","{Giver}: {Name}, for {crime}. Alive. The Guard pays at any post.",
    {"name":"a named outlaw","crime":"a crime from the law table that fits the region"},["city","east_farms","reach","azure","lake"],"M",
    [R("bring","Bring them in alive.","They hang their head at the post. The pay is good.",NONE),
     R("hear","Hear them out, and let them go if the story holds.","No pay. The story was true, and you are the only one who knows it.",deed("patience",+1),pay=0.0),
     R("dead","Bring them in dead.","The Guard pays half and writes your name down.",deed("patience",-1,"M"),pay=0.5)],
    notes="Never the player; a player warrant shows on the board as its own poster (crime doc)")
tpl("nt_survey","survey","Eyes on {site}","{Giver}: The Scholars want a fresh look at {site}. Climb, look, write down what changed.",
    {"site":"a placed vista, ruin or anchor stone"},["crowns","groves","reach","veil","azure","ice_range","lake"],"S",
    [R("survey","Climb it and report.","The map fills in. The Scholars pay and argue about your notes.",deed("diligence",+1)),
     R("quick","Report from the bottom.","Half pay. Half right.",NONE,pay=0.5),
     R("sell","Sell the notes to a rival desk.","Twice the pay. The Scholars stop posting for you for a week.",deed("charity",-1),pay=2.0,standing={"scholars":-1})])
tpl("nt_relief","gather","{N} {thing} for the relief hall","{Giver}: The relief hall needs {n} {thing} from {spot}. That's all. Just {n}.",
    {"n":"3 to 6, never more","thing":"a plant, fish or crystal that grows at that spot","spot":"a placed gathering spot"},["city","east_farms","groves","crowns","lake","azure"],"S",
    [R("bring","Bring them.","The steward checks each one and says thank you twice.",NONE),
     R("extra","Bring double and say nothing.","The steward notices anyway.",deed("charity",+1),standing={"relief":+1}),
     R("sell","Sell them at market instead.","More marks. The hall goes short this week.",deed("kindness",-1),pay=1.3)],
    notes="Anti-filler rule 4: never more than six, always one named spot")

# ---------------- filled notices (one per row; text is final DRAFT wording) ----------------
NOT=[]
def notice(id,t,region,acts,giver,title,text,fill,extra=None):
    lint(title,id); lint(text,id)
    d=dict(id=id,template=t,region=region,acts=acts,giver=giver,title=title,text=text,fill=fill)
    if extra: d.update(extra)
    NOT.append(d)
notice("wb_city_canal_rats","nt_beast_road","city",[1,2],"Guard post sergeant, Dustveil","Rats on the canal steps","Sergeant Holm: Rats the size of cats on the canal steps after the night bell. Bite marks on two children. Clear the nest under the third arch.",{"beast":"rats","road":"canal steps","time":"night"})
notice("wb_city_drain_hunter","nt_beast_road","city",[2,3],"Guard post sergeant, Veinworks","Something in the slag drains","Sergeant Holm: A Pack Hunter in the slag drains. It took a dog last night. Three of my people won't go down. I don't blame them.",{"beast":"Pack Hunter","road":"Veinworks slag drains","time":"night"})
notice("wb_city_debt_ferro","nt_debt","city",[1,2,3],"Dustveil market warden","Collect 40 from Ferro the cooper","Market warden: Ferro owes the market forty marks in stall rent. He's not a bad sort. Get it anyway.",{"who":"Ferro the cooper","amount":"40"})
notice("wb_city_missing_bell","nt_missing","city",[1,2],"Relief hall steward, Warrenrow","Missing: Bell Annis, age nine","Steward: Bell Annis went down the Warrenrow digs after a dog. Last seen at dusk. Her mother is at the hall and won't sit down.",{"name":"Bell Annis","site":"the Warrenrow digs","time":"dusk"})
notice("wb_farms_ditch","nt_repair","east_farms",[1,2],"Farm reeve","Dead pump at the flood ditch","Reeve Tamsin Hale: The flood-ditch pump quit, and rain's coming. If it isn't running by dusk, the low field drowns.",{"machine":"pump","site":"the flood ditch","deadline":"dusk"})
notice("wb_crowns_quarry_wolves","nt_beast_road","crowns",[1,2],"Quarry crew boss","Wolves on the Observatory road","Crew boss Danek: When the fog's down, wolves follow the carts up the Observatory road. They've had two mules. Next it's a carter.",{"beast":"wolves","road":"Observatory road","time":"fog"})
notice("wb_crowns_survey_cistern","nt_survey","crowns",[1,2,3],"Observatory Scholar","Eyes on the dry cistern","Scholar Oyelaran: The dry cistern's markings changed after the last storm. I can't climb. You can. Copy every line.",{"site":"the dry cistern"})
notice("wb_ice_cutters_bridge","nt_storm_delivery","ice_range",[1,2],"Ice cutters' tally-man","Salve to the hermit's bridge before the blizzard","Tally-man Orsk: The hermit at the bridge burned his hands on a stove. This salve, before the blizzard shuts the pass.",{"place":"the hermit's bridge","weather":"blizzard"})
notice("wb_groves_sludge_chime","nt_sludge","groves",[2,3],"Grove Warden","Sludge at the chime ring","Warden Aelis: Black sludge in the chime ring's spring. The chimes have gone flat. The Matron wants it gone before the next storm.",{"site":"the chime ring spring"})
notice("wb_groves_relief_moss","nt_relief","groves",[1,2,3],"Relief hall steward","Four bundles of woundmoss","Steward: Four bundles of woundmoss from the beaver dam. That's all. Just four.",{"n":"4","thing":"bundles of woundmoss","spot":"the beaver dam"})
notice("wb_lake_winch","nt_repair","lake",[2,3],"Lake ferryman","Dead ferry winch at the reed jetties","Ferryman Corr: The winch at the reed jetties seized. Folk are wading. Somebody'll drown in fog.",{"machine":"ferry winch","site":"the reed jetties","deadline":"the next fog"})
notice("wb_lake_stragglers_tallow","nt_stragglers","lake",[3],"Dam keeper","Stragglers from the Tallow Men","Dam keeper: Four of the Tallow Men camp under the shore cliffs, two bends past the dam. They watch the walk at night.",{"party":"Tallow Men","site":"the lake-shore cliffs","count":"4"})
notice("wb_reach_ash_hounds","nt_stragglers","reach",[2,3],"Settlement reeve, Hollin's Farm","Stragglers from the Ash Hounds","Reeve Hollin: Five Ash Hounds in the gully below the burned mill. They're waiting for the rest. Don't let them wait long.",{"party":"Ash Hounds","site":"the gully below the burned mill","count":"5"})
notice("wb_reach_escort_twowells","nt_escort","reach",[2,3],"Windborne rider","Walk the Breck family to Two Wells","Rider Kesh: The Brecks are moving to Two Wells with everything they own on one cart. Get them there before dark. I'd do it, but my herd won't wait.",{"who":"the Breck family","place":"Two Wells"})
notice("wb_reach_windpump","nt_repair","reach",[2,3,4],"Settlement reeve, Two Wells","Dead windpump at Two Wells","Reeve Ama Breck: The windpump's dead and the trough's dry. A Thunderstep storm would fix it in a second. So would you.",{"machine":"windpump","site":"Two Wells","deadline":"the next market day"})
notice("wb_veil_root_stair","nt_survey","veil",[3,4],"A Scholar camp","Eyes on the root stair","Scholar Ilves: The root stair moved again in the last Veil Storm. I need its new shape before the Kin cut a new path through it.",{"site":"the root stair"})
notice("wb_azure_wanted_stormcaller","nt_wanted","azure",[2,3],"Harbour master","Wanted, alive: Merrow Quill","Harbour master: Merrow Quill, Stormcaller, for cutting a Reefborn net-line and the boat it held. Alive. She knows where the rest of them anchor.",{"name":"Merrow Quill","crime":"wrecking"})
notice("wb_azure_stolen_charm","nt_stolen","azure",[2,3],"Reefborn diver","Return a diver's charm","Diver Sela: My grandmother's tide charm went off my line while I was down. A dock boy has it. He's hungry. He isn't wicked.",{"item":"a tide charm","giver":"Sela"})
notice("wb_farms_missing_deserter","nt_missing","east_farms",[4],"Guard post sergeant","Missing: Guardsman Pell Varo","Sergeant: Pell Varo left his post the night the moon split. Last seen walking toward the farms. His mother wants him home. So does the Guard, for different reasons.",{"name":"Pell Varo","site":"the windbreak hedge","time":"dawn"},{"variant":"deserter (let_go open)"})
notice("wb_city_relief_act4","nt_relief","city",[4],"Relief hall steward, Lumen Ring","Six blankets' worth of wool","Steward: The burned-out families from the plains are sleeping in the hall. Six bales of wool from the Dustveil market. Paid. Fast.",{"n":"6","thing":"bales of wool","spot":"the Dustveil market"})

# Act 3 to 5 fill (2026-12-03): one notice for each region and act pair the systems validator found empty.
notice("wb_city_harbour_wall_act5","nt_survey","city",[5],"Inkward Scholar","Eyes on the harbour wall","Scholar Oyelaran: The harbour wall cracked the night the gate opened in the sky. Climb down and write what changed. Mind the tide.",{"site":"the harbour wall"})
notice("wb_farms_mill_race_act3","nt_missing","east_farms",[3],"Farm reeve","Missing: Joss Arlen, herd-boy","Reeve Tamsin Hale: Joss went out to the old mill race after a calf and hasn't come back. Last seen at dusk. There were lights by the race last night, and they weren't ours.",{"name":"Joss Arlen","site":"the old mill race","time":"dusk"})
notice("wb_crowns_lenses_act4","nt_storm_delivery","crowns",[4],"Observatory Scholar","Lenses to the Observatory before the fog","Scholar Oyelaran: A box of new lenses for the Observatory. The fog is coming in, and after that nobody gets up the road for a day. Carry it like eggs.",{"place":"the Observatory","weather":"fog"})
notice("wb_ice_caribou_pass_act3","nt_beast_road","ice_range",[3],"Ice cutters' tally-man","Rimeback on the caribou pass","Tally-man Orsk: Rimeback on the caribou pass at dusk. Two sleds turned back. The hermit's out of flour and too proud to say so.",{"beast":"Rimeback","road":"the caribou pass","time":"dusk"})
notice("wb_ice_hermit_down_act4","nt_escort","ice_range",[4],"Ice cutters' tally-man","Walk the hermit down to the cutting pond","Tally-man Orsk: The hermit's finally coming down off his bridge. He's old and his dogs are older. Get him to the cutting pond before dark.",{"who":"the hermit","place":"the cutting pond"})
notice("wb_groves_oak_bridge_act4","nt_survey","groves",[4],"Grove Warden","Eyes on the fallen oak bridge","Warden Aelis: The fallen oak bridge split in the last Chime Storm. The Matron wants to know if it will hold a cart before somebody finds out the hard way.",{"site":"the fallen oak bridge"})
notice("wb_lake_dam_sludge_act4","nt_sludge","lake",[4],"Dam keeper","Sludge under the dam walk","Dam keeper: Black sludge came up under the dam walk overnight. The otters have gone. If it reaches the intake, the whole east shore drinks it.",{"site":"the dam walk intake"})
notice("wb_azure_brinejaw_act4","nt_beast_road","azure",[4],"Harbour master","Brinejaw on the wreck line","Harbour master: Brinejaw are working the wreck line at night, close enough to the boats to take a hand. The War-Currents brought them in. Send them back out.",{"beast":"Brinejaw","road":"the wreck line","time":"night"})
notice("wb_peaks_trapper_act3","nt_missing","peaks",[3],"Ice cutters' tally-man (posted for the white pass)","Missing: Daven Marsh, trapper","Tally-man Orsk: Daven went up the white pass after his tracks again. That was six days ago. Last seen at dawn, whistling.",{"name":"Daven Marsh","site":"the white pass","time":"dawn"},{"notes":"Pairs with rm_peaks_tracks; Daven is the trapper in that rumour"})
notice("wb_peaks_medicine_act4","nt_storm_delivery","peaks",[4],"Ice cutters' tally-man (posted for the white pass)","Medicine to the top of the white pass","Tally-man Orsk: A box of medicine for the top of the white pass. A blizzard's coming in, and after that nobody gets through for a day. Leave it on the cairn and come down. Don't wait to be thanked.",{"place":"the top of the white pass","weather":"blizzard"},{"notes":"The Warrenkin collect it (sc_3_06); the player never sees who"})

# ---------------- road encounters ----------------
ROAD=[]
TIMES=["dawn","day","dusk","night"]
def road(id,region,time,weather,acts,who,lines,choices,cool=7,need=None,notes=""):
    for l in lines: lint(l,id)
    for c in choices: lint(c["label"],id); lint(c["result"],id)
    assert any(c["deed"] is None for c in choices),(id,"needs a neutral choice")
    d=dict(id=id,region=region,time=time,weather=weather,acts=acts,who=who,lines=lines,choices=choices,cooldown_days=cool)
    if need: d["need"]=need
    if notes: d["notes"]=notes
    ROAD.append(d)
def C(label,result,d=None,give=None):
    x=dict(label=label,result=result,deed=d)
    if give: x["give"]=give
    return x
road("rd_reach_lame_mare","reach",["dusk"],["any"],[2,3],"Windborne rider",["She's walking beside her mare instead of riding it. The left fore is swollen.","\"Camp's past the second ridge. I'll make it by moonrise. Probably.\""],
     [C("Walk her to camp.","An hour's walk. The Clans hear of it by morning.",deed("kindness",+1)),C("Point her the short way and ride on.","She nods. She'll make it.",None)])
road("rd_crowns_fog_cart","crowns",["dusk","night"],["fog"],[1,2],"Quarry carter",["A cart creaks out of the fog with one lantern. Something pads along behind it, keeping pace.","\"Don't look at them. They go when the road bends.\""],
     [C("Walk beside the cart to the bend.","The wolves peel off at the bend, the way he said.",None),C("Turn and face the wolves.","Three of them. The carter doesn't stop to watch.",None)],
     notes="Wolf count follows the wildlife cap; a fight is optional")
road("rd_lake_fog_jetty","lake",["dawn"],["fog"],[2,3],"Old fisher",["\"Wait. Hear that? Long legs in the reeds.\"","A Stiltwing's head rises out of the fog, very slowly, and turns."],
     [C("Wait with her until it walks on.","Ten quiet minutes. She gives you the morning's best fish.",deed("patience",+1),give="fish.lake_perch"),C("Go round by the shore path.","Longer, and colder.",None)])
road("rd_reach_storm_pylon","reach",["day","dusk"],["Thunderstep storm"],[2,3,4],"Herder",["Lightning walks across the grass toward an old pylon. A herder is sheltering under it.","He thinks the iron makes it safe."],
     [C("Run and pull him out.","The bolt hits the pylon behind you both. It hums, charged.",deed("diligence",+1)),C("Shout a warning from where you are.","He hears you, just. He runs the wrong way, then the right one.",None)],
     notes="The charged pylon opens a field puzzle for free for 3 minutes (regions doc)")
road("rd_groves_chime_child","groves",["day","dusk"],["Chime Storm"],[1,2,3],"A child",["In the Chime Storm the Thralls go quiet, and so does everything else.","A child is walking toward the loudest chimes with her hands over her ears, smiling."],
     [C("Take her hand and walk her out.","Her name is Wren. She lives two hollows over and wants to tell you about every chime.",None),C("Follow her in.","She knows the way to the chime ring better than you. There's a Whisper Shard Lead in it.",None,give="lead.ws_02")])
road("rd_azure_lowtide_diver","azure",["dawn"],["low tide"],[2,3],"Reefborn diver",["The tide is out further than it should be. A diver is stuck in a Shallows cave mouth, her net caught on the rock.","\"Don't cut the net. It's my whole week.\""],
     [C("Free the net without cutting it.","Slow work. She shares the catch.",deed("patience",+1),give="fish.shallows_koi"),C("Cut it and get her out.","She's out. She's also short a week.",None)])
road("rd_veil_moving_trees","veil",["dusk"],["Veil Storm"],[3,4],"Verdant Kin guide",["The trees lean together and the path is gone.","A guide steps out of the bark. \"I'll take you through. Tell me a story while we walk. A true one.\""],
     [C("Tell her the truth about the night of the Festival.","She listens all the way through. Standing with the Kin goes up.",None),C("Find your own way through.","It takes a while. The trees seem amused.",None)])
road("rd_farms_mud_cart","east_farms",["day"],["rain"],[1,2,3],"Farmer",["A cart is axle-deep in mud and the farmer is pushing it alone, swearing mildly."],
     [C("Lift it out with Draw.","It rises like it weighs nothing. He looks at you for a long moment.",deed("humility",+1)),C("Put your shoulder to it.","Both of you are mud to the knee. He shares his flask.",None)])
road("rd_ice_lost_sled","ice_range",["day","dusk"],["blizzard"],[1,2],"Ice cutter",["Out of the white, a sled with no driver, the dogs whining.","Twenty paces on, a man sitting in the snow, very calm, which is the bad kind of calm."],
     [C("Get him on the sled and take him to the cutting pond.","He wakes up in the hut and asks who you are, twice.",deed("kindness",+1)),C("Light a fire here and wait out the storm with him.","A long night. He tells you where the old hermit hid his tools.",None,give="lead.hermit_cache")])
road("rd_reach_cult_captives","reach",["night"],["clear","any"],[2,3],"Cult patrol",["Torchlight on the Herds' Highway: four Cultists walking three farmers on a rope.","They haven't seen you."],
     [C("Free them.","A short, ugly fight. The farmers run home without a word.",deed("kindness",+1)),C("Follow them to their camp.","The camp shows on the map. The farmers go in with them.",None)],
     notes="Follow marks a raider or Cult camp; a stealth choice the dark-hero run may prefer")
road("rd_any_refugees","reach",["day"],["any"],[4],"Burned-out family",["A family walks the road with a handcart, coming from a settlement that isn't there any more.","\"Is the relief hall still giving bread?\""],
     [C("Give them your food and tell them where the hall is.","They walk on a little faster.",deed("charity",+1)),C("Tell them where the hall is.","They thank you and walk on.",None)],
     need=["ws.settle.any.state=burned"],notes="Plays on any road leading to the city while a settlement is burned (raiders cycle)")
road("rd_outskirts_deserter","city",["night"],["rain"],[2,3,4],"Guard deserter",["A man in a Guard coat with the badge torn off, standing in the rain at the outskirts gate.","\"I'm not going back in. I just need to know if my sister's on the relief list.\""],
     [C("Find out for him.","She is. He goes in after all.",deed("kindness",+1)),C("Tell him to ask at the gate himself.","He stands there a while longer.",None)])
road("rd_crowns_moon_scholars","crowns",["night"],["clear"],[4],"Observatory Scholars",["Three Scholars on the Observatory road with a brass glass pointed at the split moon.","\"The seam's wider than last week. Or it isn't, and we're tired.\""],
     [C("Look through the glass.","It's wider. They write that down very carefully.",None),C("Leave them to it.","They're still arguing when you're out of earshot.",None)])
road("rd_reach_herd_crossing","reach",["dawn"],["any"],[2,3,4],"Thunderhoof herd",["The herd crosses the road, and keeps crossing. The ground hums."],
     [C("Wait for the last one.","Six minutes. A calf stops to look at you.",deed("patience",+1)),C("Ride round the long way.","The long way is very long.",None)])
road("rd_azure_wreck","azure",["day","dusk"],["War-Currents"],[2,3],"Stormcaller survivors",["A Stormcaller skiff on the rocks, two sailors clinging to it. Pirates, by the flag.","The cargo is floating free."],
     [C("Pull them out.","They're pirates. They're also grateful, for now.",deed("kindness",+1)),C("Leave them and take the cargo.","Good salvage. You don't look back.",deed("charity",-1,"M"),give="salvage.wreck"),C("Pull them out and hand them to the harbour master.","The harbour master pays for them.",None)])
road("rd_veil_binder","veil",["night"],["any"],[3,4],"Binder",["Ahead on the moss bridge, a Binder drags something that used to be a deer and is still walking."],
     [C("Fight it on the bridge.","The bridge holds. The deer finally lies still.",None),C("Wait in the dark until it passes.","It passes close enough to touch.",None)])

# Acts 3 and 4 fill (2026-12-03, from the story handoff's shelved list)
road("rd_peaks_snowblind","peaks",["day"],["blizzard"],[3,4],"Snow-blind trapper",["A trapper sits in the lee of a rock with a rag tied over his eyes.","\"Snow-blind. Two days. I can hear you're not a bear.\""],
     [C("Lead him down to the ice cutters.","A slow half day. He talks the whole way, mostly about tracks.",deed("kindness",+1)),C("Leave him food and the way down.","He thanks the air a little to your left.",None)])
road("rd_peaks_small_tracks","peaks",["dusk"],["any"],[3],"Tracks in the snow",["Tracks in the snow, too small for deer and too neat for anything else.","They stop at a sheer face of rock."],
     [C("Knock on the rock.","Nothing. Then, far inside, two knocks back.",None),C("Follow them back the way they came.","They lead to a fishing hole, cut clean and still warm.",None)],
     need=["!rf.state=open"],notes="Before the Warrenkin trust the player; with rf.state=open they come out instead")
road("rd_ice_supply_sled","ice_range",["night"],["blizzard"],[3,4],"Guard sled driver",["A Guard supply sled on its side in the drift, crates of crystal spilled in the snow.","\"Help me right it. I'll not ask what's in your pockets after.\""],
     [C("Right the sled and load every crate.","An hour in the cold. He counts them twice and grins.",deed("diligence",+1)),C("Right it and pocket a crate.","He doesn't count. Not tonight.",deed("charity",-1)),C("Point him to the cutting pond.","He sets off on foot, swearing at the dogs.",None)])
road("rd_lake_black_otter","lake",["dawn"],["any"],[3,4],"An otter",["An otter on the jetty, black to the shoulders with sludge, trying to clean itself and making it worse."],
     [C("Wash it in clean water.","It bites you once, then lets you finish.",deed("kindness",+1)),C("Leave it be.","It slides back into the reeds.",None)],
     need=["ws.sludge.any.spread>=1"],notes="Plays only while the Mender's sludge is spreading somewhere")
road("rd_groves_pilgrims","groves",["day"],["rain"],[3,4],"Pilgrims",["Two old women with walking sticks, soaked through, arguing over a map.","\"They say the Matron heals. They say a lot. Which way is the chime ring?\""],
     [C("Walk them there.","They argue the whole way. They also share their cake.",deed("kindness",+1)),C("Point the way.","They go the other way first, on principle.",None)])
road("rd_crowns_quarry_slide","crowns",["day"],["rain"],[3,4],"Quarry crew",["The north quarry face has slid. Shouting from under the scree.","A crewman's legs are pinned under a slab."],
     [C("Dig him out.","Your hands are raw by the end. He walks again by spring.",deed("diligence",+1)),C("Run for the crew.","They get there in time. Just.",None)])
road("rd_azure_last_tithe","azure",["dusk"],["War-Currents"],[4],"The Last Tithe",["A boat with a sheaf on its sail ties up at the reef gate buoy. Men in grey walk the jetty with sacks.","\"Bread tithe. For the hungry. You'll want to give.\""],
     [C("Stand on the jetty with the divers.","They count you, then cast off. They'll be back with more.",deed("kindness",+1)),C("Pay their tithe for them.","The divers keep their bread. The sheaf boat takes your coin and smiles.",deed("charity",+1)),C("Watch from the dunes.","Every house gives something. Nobody looks up.",None)],
     need=["ws.act>=4"],notes="The Last Tithe is the Almoner's crew (raiders doc); following the boat marks their camp")
road("rd_reach_burned_well","reach",["day"],["any"],[3,4],"Settlement reeve",["Where a settlement stood, one woman is drawing water from the only thing left: the well.","\"We'll build again. Ask me how.\""],
     [C("Help her haul.","The trough is full by noon. She writes your name on a post.",deed("diligence",+1)),C("Ask her how.","She tells you. It takes a long time. She seems glad of it.",None)],
     need=["ws.settle.any.state=burned"])
road("rd_veil_stuck_lift","veil",["dusk"],["Veil Storm"],[3,4],"Verdant Kin child",["The canopy lift has stopped halfway up. A Kin child sits in the basket, swinging her legs.","\"It does this. You can fix it, or you can shout. Shouting takes longer.\""],
     [C("Fix the lift.","It jerks, then climbs. She waves without looking down.",deed("diligence",+1)),C("Shout for the Kin.","Three of them come down the bark like squirrels. It does take longer.",None)])
road("rd_city_curfew","city",["night"],["any"],[4],"Guard patrol",["Two Guards at the corner, lanterns up. The curfew bell rang an hour ago.","\"Name, or a reason.\""],
     [C("Give them your name.","They know it. They let you by, and watch you all the way.",None),C("Walk the other way.","They don't follow. This time.",None)])
road("rd_farms_moon_watch","east_farms",["night"],["clear"],[4],"Farm families",["A whole farm is out in the low field, sitting on blankets, looking up at the split moon.","Nobody is talking."],
     [C("Sit with them.","After a while a child falls asleep against you.",None),C("Ride on.","Behind you, someone starts to sing.",None)])

# ---------------- tavern rumours ----------------
RUM=[]
def rumour(id,kind,lines,need=None,priority=1,points_to=None,expires=None,taverns="any"):
    for l in lines: lint(l,id)
    d=dict(id=id,kind=kind,lines=lines,priority=priority,taverns=taverns)
    if need: d["need"]=need
    if points_to: d["points_to"]=points_to
    if expires: d["expires_days"]=expires
    RUM.append(d)
rumour("rm_settle_watched","event",["Riders on the ridge above {settlement} two nights running. They lock up early out there now.","If I had family in {settlement}, I'd be sending for them."],need=["ws.settle.{id}.state=watched"],priority=3,points_to={"kind":"settlement","id":"{id}"},expires=1)
rumour("rm_settle_burned","event",["{settlement} burned. The ones who got out are sleeping in the relief hall.","Nobody's going after the {party}. Nobody's paid to."],need=["ws.settle.{id}.state=burned"],priority=3,points_to={"kind":"camp","id":"{party_camp}"},expires=2)
rumour("rm_settle_safe","event",["They lit a bonfire in {settlement} last night. First in a year. Someone finished the {party}.","They're saying it was one person. They always say that."],need=["ws.settle.{id}.state=safe"],priority=3,expires=3)
rumour("rm_heart_good","player",["There's someone going about who pays other folks' debts and walks off before they're thanked. Mad, probably.","My cousin says they carried a sheep out of a ditch. A sheep."],need=["ws.heart.band=good|ws.heart.band=absolute_good"],priority=2)
rumour("rm_heart_evil","player",["Keep your stall shut when that one walks past. You know who I mean.","I heard they made a man pay twice for his own rescue. I heard it twice, so it's true."],need=["ws.heart.band=evil|ws.heart.band=absolute_evil"],priority=2)
rumour("rm_heart_neutral","player",["Hard to say what that one's for. Does the work, takes the pay, doesn't stop to chat.","Better than most, I suppose."],need=["ws.heart.band=neutral"],priority=2)
rumour("rm_warrant","player",["The Guard's posted a face at the Spine. Looks a bit like you, if you squint. I'm not squinting.","Drink your drink."],need=["ws.wanted>=1"],priority=3,expires=2)
rumour("rm_priest_almoner","event",["The Almoner's hall is shut. They're saying the books were all a lie, every page of it.","Bread's still coming, though. Somebody else is paying."],need=["campaign.priest.dead.almoner"],priority=3,expires=4)
rumour("rm_district_lost","event",["Nobody goes into {district} after dark now. Nobody goes in by day either, if they can help it.","My brother had a shop there. Had."],need=["ws.district.{id}.state=lost"],priority=3,points_to={"kind":"district","id":"{id}"})
rumour("rm_moon_split","colour",["You saw it. Everyone saw it. A line straight across, clean as a knife.","My gran said when it comes that close it's listening. My gran said a lot of things."],need=["ws.act>=4"],priority=1,expires=6)
rumour("rm_storm_coming","event",["The Clans are bringing the herds in. That means a Thunderstep storm by tomorrow.","Anyone with iron on their roof should take it down."],need=["weather.next=storm"],priority=2,expires=1,taverns="reach, city")
rumour("rm_legend_fish","lead",["There's a fish under the dam walk as long as a man. I've seen it. I had a drink first, but I've seen it.","Only bites at dawn in fog, they say."],priority=1,points_to={"kind":"lead","id":"lead.fish_dam_legend"})
rumour("rm_pits_champion","colour",["New name at the top of the Pits ladder. Fights like they've got somewhere else to be.","I lost a week's pay on the other one."],need=["ws.side.pits.rank>=8"],priority=2)
rumour("rm_ink_locked_shelf","lead",["There's a shelf in the Inkward archive the Scholars won't talk about. Locked since before my grandfather.","They say the lock's been greased, though. Recently."],need=["ws.act>=3"],priority=1,points_to={"kind":"lead","id":"lead.is_01"})
rumour("rm_peaks_tracks","lead",["A trapper came down off the white pass with a story about tracks in the snow, too small for deer, too neat for anything else.","Then he went back up. Nobody's seen him since. He was always like that."],need=["ws.act>=3"],priority=1,points_to={"kind":"lead","id":"lead.peaks_tracks"})
rumour("rm_romance","player",["I hear you've been seen at dusk with a certain someone. Don't look at me like that. Everyone hears everything here.","Good for you. Somebody should be happy."],need=["romance.saiya|romance.rhen|romance.kaelin|romance.lirael|romance.wade"],priority=2,expires=5)
rumour("rm_sludge_spread","event",["The sludge at {site} is spreading. Two more springs this week.","The Guard says it's in hand. The Guard says that about everything."],need=["ws.sludge.{site}.spread>=1"],priority=3,points_to={"kind":"notice","id":"nt_sludge"})
rumour("rm_relief_short","event",["The relief hall's down to half bread. Somebody sold the moss that was meant for it.","If I find out who, I'll sell them."],need=["recent:work.relief.sold"],priority=2,expires=3)

# Acts 3 and 4 fill (2026-12-03)
rumour("rm_peaks_cairn","colour",["The ice cutters say somebody leaves fish on the cairn at the top of the white pass. Somebody small.","Fish. Up there. Explain that."],need=["ws.act>=3"],priority=1,taverns="ice range, city")
rumour("rm_vault_key","event",["The Scholars are fighting over a key nobody's allowed to see.","Fighting quietly. That's how you know it matters."],need=["vault.key"],priority=2,expires=4)
rumour("rm_kaelin_songs","player",["There's a girl from the Groves playing old songs off a crystal by the fountain.","Nobody alive taught her those songs. I asked."],need=["companion.kaelin.recruited"],priority=2,expires=3)
rumour("rm_lirael_fountain","player",["The healer from the Veil looked at our fountain like it owed her money.","Then she fixed it. Now it tastes of moss."],need=["companion.lirael.recruited"],priority=2,expires=3)
rumour("rm_priest_chandler","event",["The Chandler's stalls are boarded up. Her lamps still burn.","Folk are putting them out anyway. You can't be too careful."],need=["campaign.priest.dead.chandler"],priority=3,expires=4)
rumour("rm_priest_mender","event",["They found a lab under the digs. The Mender kept people down there.","They're saying he was gentle about it. I can't decide if that helps."],need=["campaign.priest.dead.mender"],priority=3,expires=4)
rumour("rm_priest_shepherd","event",["The Beasts stopped coming at the Spine. Somebody killed the man who walked behind them.","My lad's on the wall. He slept last night."],need=["campaign.priest.dead.shepherd"],priority=3,expires=4)
rumour("rm_priest_reader","event",["The Reader's gone. The Inkward opened shelves that were shut since my grandfather's day.","Most of the books are dull. That's the funny part."],need=["campaign.priest.dead.reader"],priority=3,expires=4)
rumour("rm_wade_seen","colour",["A trader swears he saw a big man in black plate at the Shepherd's camp.","Never said a word, the trader says. Never needed to."],need=["wade.rumor"],priority=2,expires=3)
rumour("rm_plains_halls","colour",["The plains folk are sleeping in the halls three to a blanket.","The Guard's stopped counting. Counting doesn't help."],need=["ws.act>=4"],priority=1,expires=6)
rumour("rm_last_tithe","event",["There's a new crew on the coast taking bread off the Reefborn. Calls it a tithe.","Calls itself the Last. I'd like to see that."],need=["ws.act>=4"],priority=2,points_to={"kind":"notice","id":"nt_stragglers"},expires=3,taverns="azure, city")

# ---------------- Leads: the Collector's book and the lore hunt ----------------
LEAD=[]
def lead(id,find,kind,tiers,notes=""):
    assert len(tiers)==3,id
    for t in tiers: lint(t["text"],id)
    LEAD.append(dict(id=id,find=find,kind=kind,tiers=tiers,notes=notes))
def tier(n,source,text,marks=False): return dict(tier=n,source=source,text=text,marks_map=marks)
lead("lead.ws_02","ws_02","whisper_shard",[tier(1,"rumour or road (rd_groves_chime_child)","Children in the Groves say a Shard sings back when the chimes go flat."),
   tier(2,"Grove Warden","The Warden says the old ones hid a Shard where the chimes are loudest and the ground is lowest."),tier(3,"reading the land: the chime ring in a Chime Storm","Under the chime ring's lowest stone.",True)])
lead("lead.ws_06","ws_06","whisper_shard",[tier(1,"rumour","The ice cutters won't cut near the caribou pass. They say the ice there has voices in it."),
   tier(2,"Ice cutters' tally-man","The tally-man marks a spot on the pass where the ice was laid by hand, long ago."),tier(3,"vista: the caribou pass","In the hand-laid ice at the top of the caribou pass, near the Frostshatter side.",True)])
lead("lead.ws_09","ws_09","whisper_shard",[tier(1,"rumour","Windborne riders say the old engines in the Scarred Basin hum when a storm's coming."),
   tier(2,"Windborne rider","The rider says one engine hums all the time, storm or no storm."),tier(3,"reading the land: the basin rim in a Thunderstep storm","The engine that hums without a storm, on the Scarred Basin rim.",True)])
lead("lead.ws_10","ws_10","whisper_shard",[tier(1,"rumour","The Kin have a story about a governor who never raised her voice once."),
   tier(2,"Verdant Kin canopy warden","The warden says her house is still in the canopy, up a lift nobody rides."),tier(3,"vista: the canopy lift","At the top of the canopy lift nobody rides.",True)])
lead("lead.fk_03","fk_03","king_scrap",[tier(1,"rumour","Reefborn divers say there's writing in the Shallows that the tide reads twice a day."),
   tier(2,"Reefborn diver","Sela says it only shows at low tide, inside the caves."),tier(3,"low tide at the Shallows tide caves","On the back wall of the deepest tide cave, at low tide.",True)])
lead("lead.fk_05","fk_05","king_scrap",[tier(1,"rumour","An Inkward porter swears the archive has a page that won't stay filed."),
   tier(2,"Inkward Scholar","The Scholar says it keeps turning up in the wrong drawer, always the same wrong drawer."),tier(3,"Inkward archive","The wrong drawer, third cabinet from the window.",True)])
lead("lead.is_01","is_01","sentence_page",[tier(1,"rumour (rm_ink_locked_shelf)","There's a locked shelf in the Inkward archive, and someone greases the lock."),
   tier(2,"Inkward Scholar","The Scholar admits the deep stacks go further down than the plan shows."),tier(3,"Inkward archive, the deep stacks","Under the locked shelf, in the deep stacks.",True)])
lead("lead.is_07","is_07","sentence_page",[tier(1,"rumour","A bookbinder in Inkward says someone wrote in the margin of a book that nobody's allowed to read."),
   tier(2,"the bookbinder","The bookbinder rebinds the archive's oldest books. One came in with a note in the margin, and he copied it."),tier(3,"the bookbinder's bench","His copy is in the drawer of his bench.",True)])
lead("lead.fish_dam_legend","side.fish.legend_dam","legend_fish",[tier(1,"rumour (rm_legend_fish)","A fish as long as a man under the dam walk."),
   tier(2,"Lake ferryman","Corr says it only bites at dawn in fog, on festival sugar."),tier(3,"the dam walk","The deep pool at the end of the dam walk, dawn, fog, festival sugar.",True)])
lead("lead.card_seven_hands","side.card.painted_dawnlight","painted_card",[tier(1,"rumour","An old Sevens player at the Lumen Ring tavern has a painted Dawnlight card and won't play it."),
   tier(2,"the old player","He'll stake it against a full hand of seven suits. Nothing less."),tier(3,"the Lumen Ring tavern, at dusk","Beat him at Sevens with a full hand.",True)])
lead("lead.seed_moonbell","side.seed.moonbell","rare_seed",[tier(1,"rumour","Moonbell seeds only come from the Groves, and only the night after a Chime Storm."),
   tier(2,"Grove Warden","The Warden says to look under the oldest elk paths, where the chimes fell."),tier(3,"the fallen oak bridge","Under the fallen oak bridge, the night after a Chime Storm.",True)])
lead("lead.hermit_cache","hermit_cache","mystery",[tier(1,"road (rd_ice_lost_sled, the night by the fire)","The ice cutter says the old hermit hid his good tools when the Guard stopped buying ice."),
   tier(2,"Tally-man Orsk","Orsk says the hermit only ever trusted the bridge, and kept everything within sight of it."),tier(3,"the hermit's bridge","Under the near end of the hermit's bridge, behind the loose ice block.",True)],
   notes="A small reward (cutting tools that sell well). Given by the fire choice of rd_ice_lost_sled")
lead("lead.peaks_tracks","peaks_tracks","mystery",[tier(1,"rumour (rm_peaks_tracks)","Tracks in the snow on the white pass, too small for deer, too neat for anything else."),
   tier(2,"Ice cutters' tally-man","Orsk says the trapper always went up the white pass on the far side of the caribou herds."),tier(3,"the white pass","The white pass. What's there is not on this page.",True)],
   notes="Points toward the Rabbit Folk gap without naming them; tier 3 marks the pass only. Never reveals the Rabbit Folk secret")

# ---------------- rules ----------------
RULES={
 "boards":"Every area has a work board (districts doc). A board shows up to 3 open notices and adds one at dawn. A template does not repeat in the same region inside its cooldown. Every slot fills from hand-placed sites, people and fauna that fit the region and act; a template never invents a place (anti-filler rule 2).",
 "pay":"Superseded by systems (patch 0055): pay comes from work_orders (S small, M medium), 4 full-pay jobs a day. The story's first proposal was: pay by act from the template size (S 25/50/80/120, M 40/80/130/190 marks). Notice pay counts toward the shared side and work daily soft cap (30/60/100/150 by act, side activities doc); past the cap, pay halves until dawn. Paid through Purse.Earn with reason \"work.<template>\".",
 "neutral":"Every template and every road encounter has at least one resolution with no deed. Deeds feed the virtue meters only. Side content never moves the ending gate [Oriid Direct - 16:35 - 12/02/2026].",
 "heart_variants":"Kind, cruel and plain endings sit side by side on the same notice. The player is never told which is which.",
 "road":"At most one road encounter per 3 minutes of riding, and none within 60 s of a placed site. Each encounter has a cooldown in in-game days (about 40 real minutes each). Time is dawn, day, dusk or night from the city clock; weather from the region's weather. 'any' matches all.",
 "rumours":"Each tavern shows 3 rumours a day, picked by priority: world events from the last 2 days (3), the player's own reputation and deeds (2), Leads (1), colour (0). A rumour with expires_days drops after that many days. {slots} fill from the flag that matched.",
 "leads":"The Collector's book gets a Leads tab. Tier 1 never names a place, tier 2 names a region and a landmark, and tier 3 marks the map (anti-filler rule 1: nothing is marked until the player has been told). A Lead can be skipped straight to tier 3 by finding the place. Known Leads carry into New Game+ with the rest of the book.",
 "flags":"Keys use the game's names, confirmed by systems (patch 0055): ws.settle.<id>.state, ws.act, ws.wanted, weather.next (global), ws.side.pits.rank, ws.sludge.<site>.spread, recent:work.relief.sold. Story adds work.<template>.<region> (done counts) and lead.<id>.tier."
}

# ---------------- write ----------------
data=dict(_comment="[DRAFT - Claude] Repeatable world content v1. Doc: Claude/story/Repeatable_world_content_v1_OPTION.md",schemaVersion=1,draft=True,status="DRAFT, story thread (Claude) 2026-12-03",about="Repeatable world content: work-board templates and notices, road encounters, tavern rumours, Collector's book Leads. Systems owns numbers and spawning; story owns words.",
          rules=RULES,regions=REG,notice_templates=T,notices=NOT,road_encounters=ROAD,rumours=RUM,leads=LEAD)
od=os.path.join(HERE,"encounters"); os.makedirs(od,exist_ok=True)
body=json.dumps(data,indent=1,ensure_ascii=False)
open(os.path.join(od,"world_content_v1.json"),"w").write(body+"\n")
n_ex=len(NOT)+len(ROAD)+len(RUM)+len(LEAD)

# ---------------- doc ----------------
def esc(s): return str(s).replace("|","/").replace("\n"," ")
L=["POSITION Repeatable world content v1 (Claude): OPTION, paper only. Not canon. Luna owns wording; the systems thread owns spawning and numbers.\n",
"# Repeatable world content v1 (DRAFT)\n",
f"Claude · 2026-12-03. Data: `Claude/scripts/encounters/world_content_v1.json` (generator `Claude/scripts/world_content.py`). {len(T)} notice templates, {n_ex} filled examples ({len(NOT)} notices, {len(ROAD)} road encounters, {len(RUM)} rumours, {len(LEAD)} Leads).\n",
"## In short\n",
"- **The goal:** something worth doing between story beats in a 36-hour game, without breaking the regions doc's anti-filler rules. Every repeatable thing points at a hand-placed place, person or beast. Nothing invents a place, and nothing asks for a hundred of anything.",
"- **Four kinds:** work-board notices (radiant templates, filled per region), road encounters (by time of day, weather and act), tavern rumours (rotate with world state), and Leads in the Collector's book (three-tier hints toward lore finds, legend fish, painted cards and rare seeds).",
"- **Every one has a plain way through.** Each template and encounter has a resolution with no deed. Kind and cruel versions sit beside it without labels. These feed the virtue meters only and never move the ending gate (Oriid, 16:35).",
"- **They read the world.** Rumours follow the raider cycle, lost districts, dead priests, the split moon, the weather, the player's warrant, Heart band and romance. Notices follow live raider parties and spreading sludge.",
"- **Systems owns the numbers below.** Pay, cooldowns and caps are my proposals and slot into the existing side-income cap.\n",
"## Rules\n"]
for k,v in RULES.items(): L.append(f"- **{k}.** {v}")
L+=["","## Regions: who posts work and what a slot may use\n","| Region | Givers | Sites a notice may name | Fauna | Weather | Acts |","|---|---|---|---|---|---|"]
for k,r in REG.items(): L.append(f"| {r['name']} | {esc('; '.join(r['givers']) or '(none: '+r.get('note','')+')')} | {esc('; '.join(r['sites']))} | {esc('; '.join(r['fauna']))} | {esc(', '.join(r['weather']))} | {', '.join(map(str,r['acts']))} |")
L+=["","## Notice templates\n","Resolutions read: label, then the deed (virtue pair, +1 or -1, size), then the pay multiplier. A dash means no deed.\n"]
for t in T:
    L+=[f"### {t['title']} (`{t['id']}`, {t['kind']}, size {t['size']}, cooldown {t['cooldown_days']} days)\n",f"> {t['text']}\n",
        "Slots: "+"; ".join(f"`{k}` = {v}" for k,v in t["slots"].items())+f". Regions: {', '.join(t['regions'])}.\n",
        "| Resolution | Deed | Pay | Result |","|---|---|---|---|"]
    for r in t["resolutions"]:
        d=r["deed"]; ds="-" if not d else f"{d['pair']} {'+' if d['sign']>0 else '-'}1 ({d['size']})"
        L.append(f"| {esc(r['label'])} | {ds} | x{r['pay_mult']} | {esc(r['result'])} |")
    if t["notes"]: L.append(f"\nNote: {t['notes']}")
    L.append("")
L+=["## Filled notices\n","| Id | Region | Acts | Giver | Notice |","|---|---|---|---|---|"]
for n in NOT: L.append(f"| `{n['id']}` | {n['region']} | {', '.join(map(str,n['acts']))} | {esc(n['giver'])} | **{esc(n['title'])}.** {esc(n['text'])} |")
L+=["","## Road encounters\n","| Id | Region | Time | Weather | Acts | Scene | Choices |","|---|---|---|---|---|---|---|"]
for r in ROAD:
    ch=" / ".join(f"{c['label']} ({'-' if not c['deed'] else c['deed']['pair']+(' +1' if c['deed']['sign']>0 else ' -1')})" for c in r["choices"])
    L.append(f"| `{r['id']}` | {r['region']} | {', '.join(r['time'])} | {', '.join(r['weather'])} | {', '.join(map(str,r['acts']))} | {esc(' '.join(r['lines']))} | {esc(ch)} |")
L+=["","## Tavern rumours\n","| Id | Kind | Priority | Needs | Lines | Points to |","|---|---|---|---|---|---|"]
for r in RUM: L.append(f"| `{r['id']}` | {r['kind']} | {r['priority']} | {esc(', '.join(r.get('need',[])) or 'always')} | {esc(' '.join(r['lines']))} | {esc(r.get('points_to',{}).get('id','') )} |")
L+=["","## Leads: the Collector's book and the lore hunt\n","| Lead | Find | Tier 1 (never names a place) | Tier 2 (region and landmark) | Tier 3 (marks the map) |","|---|---|---|---|---|"]
for l in LEAD: L.append(f"| `{l['id']}` | `{l['find']}` ({l['kind']}) | {esc(l['tiers'][0]['text'])} | {esc(l['tiers'][1]['source']+': '+l['tiers'][1]['text'])} | {esc(l['tiers'][2]['text'])} |")
L+=["","## Data format (for the systems thread)\n","```",
'{ "rules": {...}, "regions": {"<id>": {"name","givers","sites","fauna","weather","acts"}},',
'  "notice_templates": [{"id","kind","title","text","slots":{"<slot>":"what fills it"},"regions","size","pay":[a1..a5],"cooldown_days",',
'      "resolutions":[{"id","label","result","deed":{"pair","sign","size"}|null,"pay_mult","standing"?}]}],',
'  "notices": [{"id","template","region","acts","giver","title","text","fill":{"<slot>":"value"},"variant"?}],',
'  "road_encounters": [{"id","region","time":[...],"weather":[...],"acts","who","lines","choices":[{"label","result","deed","give"?}],"cooldown_days","need"?}],',
'  "rumours": [{"id","kind":"event|player|lead|colour","lines","priority","need"?,"points_to"?,"expires_days"?,"taverns"}],',
'  "leads": [{"id","find","kind","tiers":[{"tier","source","text","marks_map"}]}] }',"```","",
"- `{slot}` text in titles, lines and results fills from `fill` (notices) or from the flag that matched (rumours, for example `{settlement}`).",
"- `deed.pair` is the virtue name (temperance, chastity, diligence, kindness, charity, humility, patience); `sign` +1 is the virtue, -1 its sin; `size` S or M. The meters already exist (virtue meters doc).",
"- `need` uses the same check rules as talk files: all entries must hold, `!flag` negates, `a|b` is OR.",
"- Spawning, cooldown clocks and which site fills a slot belong to the director (side content only, regions doc rule 6).\n",
"## What this adds up to\n",
f"- With {len(T)} templates over 10 regions and their placed sites, a board can show a fresh notice each dawn for the whole game without the same notice twice in a region inside its cooldown. The {len(NOT)} filled notices are the hand-written first pass; the director fills the rest from the slots.",
"- Road encounters at one per 3 minutes of riding, with 7-day cooldowns, give a player on the Reach a new face on most rides. More can be written to the same format.",
"- Rumours give the city a voice that changes: the board's runner from a watched settlement (raiders doc) arrives as `rm_settle_watched` the same day.",
"- Leads turn the lore finds into a hunt without markers on the map until the player has earned them.\n",
"## Guesses\n","All pay, cooldowns, counts and caps are mine and DRAFT. Names of NPCs on notices (Holm, Danek, Oyelaran, Orsk, Aelis, Corr, Hollin, Kesh, Ama Breck, Ilves, Sela, Merrow Quill, Pell Varo, Ferro, Bell Annis, Tamsin Hale, Wren) are new minor names; Luna can rename any of them."]
doc="\n".join(L)+"\n"
open(os.path.join(ROOT,"story/Repeatable_world_content_v1_OPTION.md"),"w").write(doc)
for sub,src in (("scripts/encounters",os.path.join(od,"world_content_v1.json")),("story",os.path.join(ROOT,"story/Repeatable_world_content_v1_OPTION.md"))):
    os.makedirs(os.path.join(MIR,sub),exist_ok=True); shutil.copy(src,os.path.join(MIR,sub,os.path.basename(src)))
print(len(T),"templates;",n_ex,"examples:",len(NOT),"notices",len(ROAD),"road",len(RUM),"rumours",len(LEAD),"leads")
