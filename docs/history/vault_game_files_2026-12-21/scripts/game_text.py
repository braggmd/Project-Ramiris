# Game text for the new systems (2026-12-03, coordinator 21:33Z). Build-ready DRAFT data for Luna to polish.
# Reads the built ids (game repo claude/v9-integration, 52 patches on GW 907a828): data/items/items.json (159 rows), data/economy/
# smith.json (Garrow, Ring smith; grades Plain..Storied), data/economy/pickups.json (forage heals), StatusIds (World/StatusHost),
# the 12 cross and 6 Aqua reactions (PolarityCaster), the HUD kit's 12 status icons and the Menus and UI looks v1 artifact.
# Writes scripts/text_v9/: items.json (drop-in for data/text/items.json, all 159), smith.json, shops_v9.json, menus.json, status.json.
# Achievements refresh lives in achievements.py (Combat and Elements groups).
# Oriid card 12/03: no crafting. Ore, timber and hides plus marks pay a smith for grades. Herbs, honey and berries heal. Trophies are vanity.
import json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import no_three, BAD
HERE=os.path.dirname(os.path.abspath(__file__))
OUTS=[os.path.join(HERE,"text_v9"),"/mnt/project-files/v9-plan/scripts/text_v9"]
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolor\b",r"\bposture\b",r"\blamp-bearer\b",
   r"\b(temperance|chastity|diligence|kindness|charity|humility|patien(ce|t)|virtue)\b",r"\b(D-pad|LB|RB|LT|RT|Esc)\b"]]
def lint(o,path="",prose=True):
    if isinstance(o,dict):
        for k,v in o.items(): lint(v,path+"."+k,prose)
    elif isinstance(o,list):
        for i,v in enumerate(o): lint(v,f"{path}[{i}]",prose)
    elif isinstance(o,str):
        for b in X: assert not b.search(o),(path,o)
        if prose: no_three(path,o)
SRC="Claude/scripts/game_text.py (story thread). Ids from the built game (claude/v9-integration)."
FILES={}
def out(name,about,body,prose=True):
    lint(body,name,prose); FILES[name]={"schemaVersion":1,"status":"DRAFT","draft":True,"about":about,"source":SRC,**body}

# =============================== items ===============================
base=json.load(open(os.path.join(HERE,"text","items.json")))["items"]
NEW={
 # --- forage heals (pickups.json "heal"): eaten from the pack ---
 "herb":("Wild Herb","A bitter green leaf the relief-hall healers chew for cuts. It tastes like a scolding and works like one."),
 "berry":("Wild Berries","A handful of hedge berries, sour until the first frost. Good for the legs on a long road."),
 "honey":("Wild Honey","A comb cut from a wild hive, still warm from the sun. Mends a little and puts heart back in your stride."),
 "mushroom":("Ring Mushroom","A pale mushroom that grows in circles where the grass is thin. Safe to eat. The circles are a different story."),
 "root":("Bitter Root","A twist of root the Windborne chew on night rides. Keeps the eyes open and the stomach quiet."),
 "glow_moss":("Glow Moss","Moss that holds a faint light after dark. Held on the tongue, it steadies a power's charge."),
 "meat_small":("Small Game Meat","Rabbit or bird, cooked over whatever fire you had. Plain food for a hard day."),
 "meat":("Game Meat","A good cut from a deer or a boar. Eat it hot and the next hill looks smaller."),
 "fish_glow":("Glowfin","A shore fish that shines blue-green in the dark. It mends the body and wakes up a tired power."),
 # --- trade goods ---
 "salt":("Pan Salt","Grey salt raked from the shore pans. Every cook in the Ring wants it, and the far villages want it more."),
 "calcified_bone":("Calcified Bone","Bone gone white and stony at the joints. Apothecaries grind it for the stiffness sickness, which seems backwards."),
 "tallow":("Tallow","Rendered animal fat poured into a block. It makes candles in the Ring and keeps boots dry on the road."),
 "fat":("Rendered Fat","Cooked-down fat in a waxed pot. Kitchens pay well for it in the cold months."),
 "sludge":("Sealed Sludge Jar","Thrall sludge sealed under wax. The apothecaries buy it and won't say what for. It moves when you aren't looking."),
 "hybrid_part":("Hybrid Gland","A gland cut from a hybrid corpse, still faintly warm. Healers pay for it. Most of them don't ask where you got it."),
 # --- hunt trophies (vanity): worn as a charm or set on a shelf at home ---
 "antler":("Antler","A shed antler from a Reach stag. Worn on a cord, it says you walked far enough to find one."),
 "horn":("Horn","A curved horn from a plains bull. Polished up, it hangs well from a belt."),
 "tusk":("Tusk","A yellowed boar's tusk, still sharp. Hunters wear them so other hunters stop asking."),
 "fang":("Fang","A long fang from a hill cat. Strung on a thong, it clicks against your collar when you run."),
 "claw":("Claw","A hooked claw from a cave bear. The Windborne say it keeps bad dreams on the far side of the tent."),
 "storm_horn":("Storm Horn","A horn from a beast that grazed too close to the edge storm. It still hums when the weather turns."),
 "drake_scale":("Drake Scale","A scale from a shore drake, blue at the edges. It catches the light like wet slate."),
 "pearl":("Pearl","A pearl from the reef beds, cloudy and warm-toned. The Thalor wear them to show they've been diving."),
 "shell":("Spiral Shell","A spiral shell from the shallows. Children in the Ring trade them like coins."),
 "feather":("Feather","A plain feather from a field bird. Tuck it in a hat band and see who notices."),
 "feather_fine":("Fine Feather","A long feather barred in brown and cream. The Solari pay for these to trim their hats."),
 "feather_storm":("Storm Feather","A feather from a bird that flies the storm's edge. It stands up on its own when lightning is near."),
 "beast_trophy":("Beast Tribe Trophy","A carved token taken from a Beast Tribe war camp. Set it on a shelf at home. Don't wear it in the Reach."),
 "cult_token":("Cult Token","A disc of black iron stamped with the Cult's mark. Wearing it in the city starts arguments."),
 "trophy_azure_drake":("Azure Drake Crest","The crest of the great drake of the Azure coast. Too heavy to wear. It belongs on the wall of a home."),
 "trophy_thunderhoof":("Thunderhoof Horn","A horn from the Thunderhoof, the storm bull of the Reach. Set on a shelf, it crackles in a thunderstorm."),
 # --- rebirth gear (one per NG+ run) ---
 "regressors_locket":("Regressor's Locket","A locket you don't remember buying. Open it on the map to see where you fell last time, and what did it."),
 "second_life_lantern":("Second-life Lantern","A hand lantern that burns in the colours of the powers you carry. Lit, the dark around it counts as day."),
 "brides_ring":("The Bride's Ring","A ring of clear ice that never melts. Hoarfrost cast on someone you spared holds them still without hurting them."),
 "tide_reader_charm":("Tide-reader Charm","A charm of knotted seaweed and glass. You can feel wet ground and dark water through the walls nearby."),
 "warden_hide_coat":("Warden-hide Coat","A coat cut from the Cinder King's hide. Fire barely touches you. Water clings to you twice as long."),
 "shard_glass_blade":("Shard-glass Blade","A blade of the Celestial's glass, very light. Every third strike cracks one layer of a ward."),
 "first_kings_spare_pin":("The First King's Spare Pin","A plain pin the First King kept in case he lost the first one. Crystal shrines mend you fully while you wear it."),
 "childs_wooden_sword":("A Child's Wooden Sword","Your old toy sword from the bedroom. It hits far harder than it should. Nobody here will laugh."),
}
items={}
for k,v in base.items(): items[k]=dict(v)
items["lockpick_set_master"]["desc"]=items["lockpick_set_master"]["desc"].replace("open, with patience.","open, given time.")
for k,(n,d) in NEW.items(): items[k]={"name":n,"desc":d}
HEAL={"honey":{"hp":12,"stamina":20},"meat":{"hp":14,"stamina":10},"fish_glow":{"hp":10,"stamina":10,"energy":6},"herb":{"hp":9},"mushroom":{"hp":8},
      "meat_small":{"hp":8,"stamina":6},"berry":{"hp":6,"stamina":15},"root":{"hp":6,"stamina":10},"glow_moss":{"energy":10}}
GRADES={"names":["Plain","Honed","Tempered","Balanced","Masterwork","Storied"],
 "tag":"{name} +{n}",
 "weapon":["As it came from the maker.","The edge has been taken back and set true.","Heat-treated twice. It holds an edge through a long fight.",
           "Rebalanced in the hand. It comes back from a swing quicker.","A master's work. It cuts deeper than it has any right to.","It has a story now, and the smith put it into the steel."],
 "armour":["As it came from the maker.","Restitched where it pulled and waxed where it cracked.","Reinforced at the shoulders and the ribs.",
           "Refitted to your frame. It moves when you move.","A master's fitting. Blows slide off it.","Worn so long and mended so well it feels like your own skin."],
 "quality":{"common":"Common","fine":"Fine","masterwork":"Master-made","relic":"Relic"},
 "quality_cap":"Quality {quality}: the smith can take it to +{cap}.",
 "edge":{"sharp":"Sharp","dulled":"Dulled","blunt":"Blunt","line":"Edge {pct}%"},
 "resonant":{"empty":"Empty Resonant slot","holds":"Resonant slot: {crystal}"}}
FORAGE={"use":"Eat","eaten":"Ate {item}","heal_line":{"hp":"+{n} health","stamina":"+{n} stamina","energy":"+{n} power charge"},
 "auto_eat":"No bandage. You eat the best thing in your pack.","nothing":"Nothing in your pack to eat.","full":"You're not hurt enough to bother."}
TROPHY={"wear_charm":"Wear as a charm","wear_shelf":"Set on a shelf at home","shelf_only":"Too big to wear. It belongs on a shelf.",
 "no_home":"You need a home with a shelf for this one.","on_shelf":"On your shelf: {item}"}
for k,h in HEAL.items(): items[k]["heals"]=h
# Spoiler audit 12/03: display names that pointed at the Cult's hidden priests or the hidden power (ids unchanged).
SPOILER_FIX={"menders_poultice":("Relief Poultice",None),"shadow_needle":("Dusk Needle",None),
 "sludge_purge":(None,"A foul draught that makes you sick and takes the Cult's black sludge out with it."),
 "herb":(None,"A bitter green leaf the relief-hall healers chew for cuts. It tastes like a scolding and works like one.")}
# Playtest 12/03: 11 items still showed "[TODO text]" in the build (data/text/items.json).
SPOILER_FIX.update({
 "lantern_sugar":(None,"Burnt sugar on a stick, sold under the Ring's lamps. Sticky fingers for an hour."),
 "spun_lantern_sugar":(None,"Sugar spun fine as hair, a Solari treat. Eat it and the cold stays off a while."),
 "oath_token_saiya":(None,"Saiya's crescent pin, the one she turned when she lied. She gave it to you."),
 "oath_token_rhen":(None,"A storm-glass bead from Rhen's braid. A Clan oath is tied with one."),
 "oath_token_kaelin":(None,"A Whisper Shard from Kaelin's wrist. It chimes when she's near."),
 "oath_token_lirael":(None,"A cutting from Lirael's vines, rooted in a clay pot. Keep it green."),
 "oath_token_wade":(None,"A plate scale from Wade's gauntlet. He didn't say a word when he gave it."),
 "council_seal":(None,"The Council's wax seal on an iron handle. Doors in the vaults open for it."),
 "flame_signet":(None,"A heavy ring with a flame cut in the face. In the Old Castle, it means you're expected."),
 "officer_badges":(None,"Guard officers' badges, taken off the fallen. Each one is a name for the stair."),
 "first_kings_lamp":(None,"An old lamp from the King's tomb. It burns with no fuel, and the dark backs away from it."),
})
for k,(nm,ds) in SPOILER_FIX.items():
    if nm: items[k]["name"]=nm
    if ds: items[k]["desc"]=ds
lint({k:items[k]["desc"] for k in NEW},"items")
out("items","Name and description for every item in data/items/items.json (159 rows, the 39 new ones added), smith grade strings, forage and trophy strings. Drop-in for data/text/items.json.",
    {"items":items,"grades":GRADES,"forage":FORAGE,"trophies":TROPHY},prose=False)

# =============================== smith ===============================
SMITHS={
 "garrow":{"name":"Garrow","role":"Ring smith","where":"Lumen Ring, the forge under the arcade (built: SmithPage)",
  "greet":["Show me what you carry and what you can pay. I don't do recipes.",
           "Back again. Put it on the bench and let me look at it.",
           "If it's bent, I'll straighten it. If it's broken, I'll tell you so."],
  "greet_trusted":["There you are. I kept the good coal back for you."],
  "greet_wanted":["The Guard came asking. I said I hadn't seen you. Be quick."],
  "pick":"Which one?",
  "quote":"{grade} next. {marks} marks, and bring me {materials}.",
  "done":["There. {item}, {grade}.","{item}, {grade}. Try the weight of it.","Done. Don't waste it on a door."],
  "done_storied":"That's as far as steel goes. Anything more and it'd be a different blade.",
  "no_marks":"That's short. Come back with the rest.",
  "no_materials":"I need {missing} first. I can't hammer coin into it.",
  "top_grade":"It can't go any higher. I'd only spoil it.",
  "cap":"It's {quality} stock. It won't hold past +{cap}, whatever you pay me.",
  "nothing":"Nothing here a smith can raise.",
  "repair_quote":"The edge is at {pct}. {marks} marks to put it back.",
  "repair_done":"Sharp again. Use a whetstone between visits and you'll see me less.",
  "repair_full":"That edge is fine. Keep your marks.",
  "hot_goods":"This was somebody else's last week. I don't touch it till it cools.",
  "leave":["Mind the step.","Bring it back when it's dull.","Go on. I've got shoes to make."],
  "idle":["The Ring buys more hinges than swords. Swords pay better.","Pyre folk think they can do my job. They can heat a forge. Heating isn't the job."]},
 "brannock":{"name":"Brannock","role":"Forge master, Pyre district","where":"The Pyre district forge (the Menus and UI looks work order card)",
  "greet":["Work order or repair? Talk while I hammer.","Put it down there. No, there. Where the light is."],
  "greet_trusted":["Thought you'd be back. That edge never lasts with you."],
  "greet_wanted":["You're hot. I don't want the Guard in my yard. Quick work only."],
  "pick":"What are we raising?",
  "quote":"To {grade}: {marks} marks and {materials}. {wait}",
  "wait":{"now":"I'll do it while you wait.","morning":"Come back in the morning.","day":"Give me a full day."},
  "done":["Done. {item}, {grade}.","{item}. Feel that? That's {grade}."],
  "no_marks":"Coin first. The coal doesn't buy itself.",
  "no_materials":"Bring me {missing}. Then we talk.",
  "top_grade":"Nothing left to give it. That's {grade}.",
  "cap":"{quality} stock. It'll take +{cap} and crack at the next.",
  "repair_quote":"Dull. {marks} marks for the edge.","repair_done":"That'll bite again.",
  "pyre_offer":"You've got the fire in you. Heat the forge for me and I'll knock fifteen off.",
  "pyre_done":"That's a good heat. Fifteen off, as promised.",
  "pyre_no":"Fair. I'll heat it the slow way, and you'll pay the slow price.",
  "leave":["Shut the yard gate behind you.","Don't let it rust."]}}
WORK_ORDER={"title":"Work order","item":"Item","grade":"Grade","cost":"Cost","materials":"Materials","wait":"Ready",
 "wait_now":"While you wait","wait_morning":"Next morning","wait_day":"One day","stamp_done":"Done","edge":"Edge {pct}%",
 "repair_cost":"Repair: {marks} marks","pyre":"Heat the forge with Pyre: 15% off","cap":"Quality cap +{cap}",
 "hints":{"order":"Order","repair":"Repair","pyre":"Heat with Pyre","leave":"Leave","choose":"Choose"},
 "toast_ready":"{smith}: your {item} is ready","toast_upgraded":"{item} is now {grade}"}
out("smith","Smith dialogue (Garrow in the Ring, built; Brannock at the Pyre forge, from the Menus and UI looks) and the work order card. {braces} filled by the game.",
    {"smiths":SMITHS,"workOrder":WORK_ORDER},prose=False)
for s in SMITHS.values():
    for k,v in s.items():
        if k not in("name","role","where","wait"): lint(v,"smith."+k)

# =============================== shops ===============================
SHOPS={
 "catalog":{"buy":"Buy","sell":"Sell","page":"Page {n} of {of}","leave":"Leave","price":"{n} m","owned":"In pack: {n}",
   "weight":"Weight {n}","supply_up":"{good} +{pct}%","supply_down":"{good} -{pct}%","sold_out":"Sold out","locked":"Out of reach (trust, coin)",
   "stamp":{"hostile":"Refused","wary":"Wary","known":"Known","trusted":"Trusted","sworn":"Sworn"},
   "hot":"Hot goods. Only a fence will take this.","unsellable":"Not for sale.","worth":"Worth {n} m here"},
 "mood":{  # one sentence on the catalog page, by district supply
   "normal":"Shelves are full and prices are what they were last week.",
   "short_medicine":"Echo vials are scarce since the Reach road closed. Everyone's paying more.",
   "short_food":"Bread's dear this week. The barges are late.",
   "glut_hides":"Half the Reach has been hunting. Hides go cheap.",
   "curfew":"The Guard closed the market early. Whatever you want, want it quickly.",
   "after_bell":"Nobody's haggling today. People buy what they need and go home."},
 "merchant":{"greet":["Come in out of the weather.","Look all you like. Touching costs extra.","Mind the low beam."],
   "greet_trusted":["For you, I'll find the good ones in the back."],
   "greet_wary":["Pay first, then take it. No offence."],
   "greet_hostile":["We're closed. To you, anyway."],
   "bought":["Good choice.","It's yours.","Don't bring it back broken."],
   "sold":["I'll give you that much and not a mark more.","Fair enough. I'll find someone for it."],
   "no_funds":["That's more than you've got.","Come back when your purse is heavier."],
   "full_pack":["You can't carry it. Leave something first."],
   "bye":["Safe roads.","Come again.","Mind the step."]},
 "apothecary":{"who":"Apothecary","sells":"echo vials, salves, bandages",
   "buys_forage":"I'll take herbs and roots off you. Honey too, if it's clean.",
   "buys_sludge":"Sealed? Good. Put it on the low shelf and don't shake it.",
   "buys_gland":"Wrap it. I don't want to see it, and I don't want to know whose it was.",
   "sells_heal":"Vials mend faster than berries. Berries are cheaper."},
 "hunter":{"who":"Hunters' lodge buyer",
   "greet":"Hides on the bench, trophies on the hook. Meat goes round the back.",
   "buys_hide":"Rough hide pays little. Waxed hide pays for itself. The Ring smith takes either.",
   "trophy_buy":"I'll buy that. You'd do better to keep it, though. That's a story you can hang on a wall.",
   "trophy_big":"I won't buy that. Nobody can afford it. Take it home and put it somewhere people will see it.",
   "storm_horn":"That one still hums. Keep it away from my good knives."},
 "fence":{"who":"Fence",
   "greet":"Don't tell me where it came from. I'll guess.",
   "buys_hot":"Hot. Half price, and you were never here.",
   "beast_trophy":"A Beast Tribe trophy. The Nobles pay for these quietly. Very quietly.",
   "cult_token":"Cult iron. I'll melt it. Nobody wears that in my district.",
   "refuse":"Too hot even for me. Wait a few days."},
 "barter":{"who":"Far-village trader","greet":"Coin's no good this far out. What have you brought?",
   "salt":"Salt! Now we're talking.","bundle":"A whole bundle. You can have the pick of the shed.","nothing":"Then we've nothing to trade."}}
out("shops_v9","Shop strings for the new systems: the catalog page (Menus and UI looks screen 2), mood sentences by district supply, and the merchant, apothecary, hunter, fence and barter voices.",SHOPS,prose=False)
for k in ("mood","merchant","apothecary","hunter","fence","barter"): lint(SHOPS[k],"shops."+k)

# =============================== menus ===============================
MENUS={
 "shared":{"choose":"Choose","take":"Take","back":"Back","talk":"Talk","tabs":"Tabs","sort":"Sort","pause":"Pause","confirm":"Confirm","cancel":"Cancel",
   "locked":"Out of reach (trust, coin)","new":"New","empty":"Empty"},
 "pause":{"tabs":{"journal":"Journal","inventory":"Inventory","skills":"Skills","map":"Map","codex":"Codex","system":"System"},
   "system":{"resume":"Resume","save":"Save","saved":"Saved","load":"Load","settings":"Settings","difficulty":"Difficulty and assists","quit":"Quit to title",
     "quit_confirm":"Go back to the title? Anything since your last save will be lost.","save_blocked":"You can't save in the middle of a fight."},
   "where":{"title":"Where you are","place":"{place}","time":"{clock}, {weather}","tracking":"Tracking: {quest}","tracking_none":"Tracking nothing",
     "last_save":"Last saved {ago}","ago_now":"just now","ago_min":"{n} min ago","ago_hr":"{n} h ago"},
   "weather":{"clear":"clear","rain":"raining","storm":"storm","snow":"snowing","fog":"fog","ash":"ash falling"}},
 "inventory":{"slots":{"head":"Head","body":"Body","cloak":"Cloak","legs":"Legs","relic_1":"Relic","relic_2":"Relic","left":"Left hand","right":"Right hand"},
   "pockets":{"weapons":"Weapons","armour":"Armour","wear":"Wear","crystals":"Crystals","kit":"Kit","materials":"Materials","trophies":"Trophies"},
   "detail":{"family":{"slash":"Slash","pierce":"Pierce","blunt":"Blunt","jab":"Jab"},"grade":"Smith grade: {grade}","quality":"Quality: {quality}",
     "edge":"Edge {pct}%","material":{"metal":"Metal. Carries shock, turns brittle in deep cold.","wood":"Wood. Burns, never carries shock.",
       "crystal":"Crystal. Holds a charge, and can be overcharged.","cloth":"Cloth and leather. Light and quiet. Catches fire.",
       "oilcloth":"Thalor oilcloth. Sheds rain, burns fast.","bone":"Bone. Carries nothing. Shatters when frozen."},
     "weight":"Weight {n}","worth":"Worth about {n} m","faction":"Works best with {faction} Standing Trusted or higher"},
   "hints":{"equip":"Equip","compare":"Compare","drop":"Drop","pocket":"Pocket","back":"Back","use":"Use","eat":"Eat","wear":"Wear"},
   "load":{"light":"Light load","medium":"Medium load","heavy":"Heavy load","over":"Too heavy to climb"},
   "drop_confirm":"Drop {item}? It stays where you leave it.","drop_key":"You can't drop this. Someone is counting on it."},
 "hands":{"title":"Hands","set":"Set {n}","left":"Left hand","right":"Right hand","weave":"Weave: {art}","dual":"Dual Cast: {cast}","twin":"Twin-Cast: {cast}",
   "grip":{"loose":"Loose grip","tight":"Tight grip","two":"Two hands"},"crystal":"{power} crystal, {charge}% charge","no_crystal":"No crystal: weapon only",
   "hints":{"set":"Set","hand":"Hand","change":"Change","grip":"Grip"},"same_power":"Same power in both hands: Twin-Cast"},
 "codex":{"chapters":{"people":"People","factions":"Factions and Standing","compass":"The Compass","field_notes":"Field Notes","creatures":"Creatures","places":"Places","letters":"Letters"},
   "unseen":"Not yet seen","entry_meta":"Day {day}, {place}","grammar":"Field Grammar: {a} + {b} → {result}",
   "creature":{"weak":"Weak to {stimulus}","tough":"Shrugs off {stimulus}","tell":"Watch for: {tell}"},"new_entry":"New Field Note"},
 "moves":{"title":"Moves","string":"String","timing":"{n} frames","window":"Window","perilous":"Perilous: get out of the way","deflect":"Deflect","weave":"Weave art"},
 "map":{"legend":{"you":"You","tracked":"Tracked","pin":"Your pin","shrine":"Crystal shrine","smith":"Smith","shop":"Shop","home":"Home","labyrinth":"Labyrinth","danger":"Danger","unknown":"Not yet walked"},
   "hints":{"move":"Move","zoom":"Zoom","pin":"Pin","track":"Track"},"pin_set":"Pin set","pin_clear":"Pin cleared"},
 "title":{"continue":"Continue","new":"New game","settings":"Settings","quit":"Quit","new_confirm":"Start a new life? Your saves stay where they are."}}
out("menus","Strings for the new menus (Menus and UI looks v1: shared look, pause, inventory, hands, codex, moves, map, title). The catalog and work order strings are in shops_v9.json and smith.json.",MENUS,prose=False)
lint({"q":MENUS["pause"]["system"]["quit_confirm"],"d":MENUS["inventory"]["drop_confirm"],"k":MENUS["inventory"]["drop_key"],"m":MENUS["inventory"]["detail"]["material"]},"menus")

# =============================== status and reactions ===============================
# Keyed by the built StatusIds; "art" names the HUD kit icon (UI_status_<art>) where they differ.
ST={
 "wet":("Wet","Soaked through.","Shock jumps further to you, and deep cold freezes you at once. Fire goes out. Dries off in time, faster by a fire."),
 "heated":("Heated","Warming up.","Keep the heat on and it starts to burn. Water cools it straight off."),
 "smolder":("Smouldering","About to catch.","One more touch of fire and it's alight."),
 "burn":("Burning","On fire.","Hurts every moment it lasts, and spreads to dry grass and cloth nearby. Water or a roll in mud puts it out."),
 "charred":("Charred","Burnt black.","The fire's gone out. What's left breaks easily."),
 "scorch":("Scorched","Scorched.","A mark left by fire. It does nothing more."),
 "chilled":("Chilled","Slow with cold.","Moves and swings slower. More cold freezes it solid. Heat thaws it."),
 "frozen":("Frozen","Iced in place.","Can barely move. A heavy blow or a ring of sound shatters the ice for big damage. Fire melts it."),
 "steam":("Steam","Lost in steam.","Hides you from sight while it lasts. Cold turns it back to water."),
 "oil":("Oiled","Coated in pitch.","Slick underfoot. A spark sets it alight in a flash. Clean water washes it off."),
 "charged":("Charged","Holding a charge.","The next shock stuns. Standing in water or on metal passes it on to everyone touching."),
 "stunned":("Stunned","Can't act.","A moment to strike freely. Every hit lands clean."),
 "bound":("Bound","Pulled in.","Draw holds them. They can't step away."),
 "detuned":("Detuned","Out of tune.","Thrum has put their power off key. Their casts come out weak."),
 "dazzled":("Dazzled","Blinded by light.","Can't see straight. Their swings go wide and they lose track of you."),
 "revealed":("Revealed","Seen.","Lit by Dawnlight. Can't hide, and its weak point shows."),
 "shrouded":("Shrouded","In shadow.","Hidden while you stay still in the dark."),
 "rattled":("Rattled","Shaken by sound.","Flinches at the next hit. Guards nearby heard it too."),
 "sludged":("Sludged","Coated in sludge.","Slow and heavy. Fire burns it off for a while. Clean water washes it away for good."),
 "calcified":("Calcified","Turning to stone.","Joints stiffen and it can't dodge. A heavy blow cracks it open."),
 "gripped":("Gripped","Held fast.","Something has hold of you. Struggle free or strike the thing holding you."),
 "staggered":("Staggered","Off balance.","Reeling from a heavy hit. The next one knocks them down."),
 "broken":("Guard broken","Guard broken.","Wide open. Close in and strike for a finisher."),
 "brittle":("Brittle","Brittle with cold.","Cold metal turns brittle. A heavy blow or a blast shatters it."),
 "hidden":("Hidden","Unseen.","Nobody knows where you are. Your first strike lands as a surprise."),
 "exposed":("Exposed","Seen.","They know where you are. Break line of sight to lose them."),
}
ART={"burn":"burning","oil":"oiled","smolder":"burning","heated":"burning"}
status={k:{"name":n,"short":s,"tip":t,**({"icon":"UI_status_"+ART.get(k,k)})} for k,(n,s,t) in ST.items()}
# The 12 cross reactions and 6 Aqua reactions as built (PolarityCaster.CrossReactions, PolarityCasterAqua.AquaReactions).
RX={
 "frozen_chain":("Hoarfrost","Volt","Frozen chain","Lightning leaps from one frozen foe to the next."),
 "glitter_mist":("Hoarfrost","Dawnlight","Glitter mist","A cloud of frost that throws light everywhere. Everyone inside is dazzled."),
 "hail_well":("Hoarfrost","Draw","Hail well","Draw pulls a storm of hail into one spot and drops it."),
 "shatter_blast":("Hoarfrost","Thrum","Shatter blast","The ring shatters everything frozen nearby."),
 "plasma_burst":("Pyre","Volt","Plasma burst","Fire and lightning meet and blow outward."),
 "solar_flare":("Pyre","Dawnlight","Solar flare","A burst of burning light. It blinds and scorches."),
 "firestorm":("Pyre","Draw","Firestorm","Draw drags the flames into a spinning column."),
 "flame_wave":("Pyre","Thrum","Flame wave","The ring throws a wall of fire forward."),
 "storm_well":("Volt","Draw","Storm well","Draw pulls foes together and the lightning finds them all."),
 "thunderclap":("Volt","Thrum","Thunderclap","A crack of thunder that stuns everyone close."),
 "lightstep_pull":("Dawnlight","Draw","Lightstep pull","Step through light and drag a foe in after you."),
 "radiant_step":("Dawnlight","Thrum","Radiant step","Step through light and land with a ringing blow."),
 "steam_veil":("Pyre","Aqua","Steam Veil","Water flashes to steam and hides you."),
 "black_ice":("Hoarfrost","Aqua","Black Ice","Water freezes underfoot. Foes slip and fall."),
 "conductive_surge":("Volt","Aqua","Conductive Surge","The water carries the shock to everyone standing in it."),
 "prism_mist":("Dawnlight","Aqua","Prism Mist","Light splits through the mist. Everyone inside is dazzled."),
 "maelstrom":("Draw","Aqua","Maelstrom","Draw spins the water into a whirl that drags foes in."),
 "breaker_wave":("Thrum","Aqua","Breaker Wave","The ring drives the water forward like a breaking sea."),
}
reactions={k:{"a":a,"b":b,"name":n,"tip":t} for k,(a,b,n,t) in RX.items()}
# World reactions (the reaction table; built rows only, plus the conduction rule the built game uses).
WORLD={
 "wet_volt":("Wet","Volt","Stunned","Shock jumps further through anyone wet."),
 "wet_hoarfrost":("Wet","Hoarfrost","Frozen","Wet skin freezes at once."),
 "burning_aqua":("Burning","Aqua","Steam","Water puts the fire out and fills the air with steam."),
 "oil_pyre":("Oiled","Pyre","Flash fire","Pitch goes up all at once."),
 "frozen_force":("Frozen","Thrum","Shatter","A heavy blow or a ring breaks the ice for big damage."),
 "water_volt":("Water","Volt","Electrified","The whole connected pool carries the shock. Ice never carries it."),
 "metal_volt":("Metal","Volt","Conducts","Shock runs along the metal to everything touching it."),
 "metal_hoarfrost":("Metal","Hoarfrost","Brittle","Cold metal turns brittle. Hit it hard and it shatters."),
 "metal_pyre":("Metal","Pyre","Nothing","Fire finds nothing to take on metal. The iron warms and cools again."),
 "water_hoarfrost":("Water","Hoarfrost","Ice","Water freezes into ice you can walk on."),
 "ice_pyre":("Ice","Pyre","Melt","Ice melts back into water."),
 "grass_pyre":("Dry grass","Pyre","Wildfire","Fire spreads through dry grass and brush. Wet grass won't catch."),
 "mud_pyre":("Mud","Pyre","Nothing","Mud won't burn. The fire dies on it."),
 "mud_hoarfrost":("Mud","Hoarfrost","Frozen mud","Mud freezes solid."),
 "dirt_aqua":("Bare earth","Aqua","Nothing","Bare earth drinks the water. The road stays a road."),
 "sludge_aqua":("Sludge","Aqua","Clean water","Clean water washes the sludge away for good."),
 "sludge_pyre":("Sludge","Pyre","Burns off","Fire burns the sludge off for a while. It comes back."),
 "steam_hoarfrost":("Steam","Hoarfrost","Wet","Cold turns the steam back to water on everything inside."),
 "crystal_volt":("Crystal","Volt","Charged","The crystal takes the charge. Too much and it blows."),
 "glyph_dawnlight":("Old stone","Dawnlight","Glyphs","Hidden marks glow on the ancient stone."),
 "rain_volt":("Rain","Volt","Wide shock","In rain, all open ground carries a spark further."),
}
world={k:{"a":a,"b":b,"result":r,"tip":t,"grammar":f"{a} + {b} → {r}"} for k,(a,b,r,t) in WORLD.items()}
for d in (status,reactions,world): lint({k:v["tip"] for k,v in d.items()},"status")
lint({k:v["short"] for k,v in status.items()},"status.short")
out("status","Status-effect tooltips (keyed by the built StatusIds, with the HUD kit's icon id), the 18 power reaction tooltips (12 cross, 6 Aqua, as built), and the world reaction lines with their Field Grammar entry.",
    {"status":status,"reactions":reactions,"world":world,"labels":{"stacks":"x{n}","time":"{n} s","helpful":"Helpful","harmful":"Harmful","field_grammar":"Field Grammar"}},prose=False)

# =============================== write ===============================
for d in OUTS:
    if not os.path.isdir(os.path.dirname(d)): continue
    os.makedirs(d,exist_ok=True)
    for n,o in FILES.items(): json.dump(o,open(f"{d}/{n}.json","w"),indent=1,ensure_ascii=False)
def count(o):
    if isinstance(o,dict): return sum(count(v) for k,v in o.items() if k not in ("schemaVersion","status","draft","about","source"))
    if isinstance(o,list): return sum(count(v) for v in o)
    return 1 if isinstance(o,str) else 0
for n,o in FILES.items(): print(n,count(o),"strings")
