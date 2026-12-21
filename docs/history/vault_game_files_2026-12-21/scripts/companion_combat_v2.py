# Companion combat and field banter v2 (2026-12-04, coordinator relay 01:51Z).
# Adds to the v1 callouts (companion_combat.py -> encounters/companion_combat_base.json):
#   * new in-fight events: the amber tell, the three perils, a Warden's challenge and honour duel, a Warden falling, the Hulk going
#     berserk and its left-hand variants, a leaderless pack breaking, element setups (wet + Volt, frozen + a heavy blow, dry + fire,
#     metal + shock, steam as cover), and the oath weave ready (trust 60 payoff, progression thread).
#   * v1's "white glow" tell lines rewritten for the crimson tell (the art thread's tell kit).
#   * field lines (text/companion_field.json): a line per region and per weather, for each companion.
#   * road and camp banter between two companions (companion_banter2/), gated by both companions' trust.
# Wade never speaks: his lines are gestures, written as narration (never recorded). Writes encounters/companion_combat_v2.json
# (drop-in for the game's data/text/companion_combat.json), text/companion_field.json, companion_banter2/ and
# story/Companion_combat_and_banter_v2_OPTION.md.
import json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, BAD, no_three
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE)
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolou?r\b",r"\bposture\b",r"\bcombo\b",r"\blamp-?bearer\b",r"\bblood\b",r"\bbleed",
  r"\b(temperance|chastity|diligence|kindness|charity|humility|patience|virtue)\b",r"\b(Celestial|prison|vessel|Unknown|Ramiris|regression|moons?|Cassius)\b",
  r"\b(button|press|LT|RT|LB|RB)\b",r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b"]]
ERR=[]
def lint(t,w,cap=110):
    try:
        for b in X: assert not b.search(t),(w,t,b.pattern[:24])
        no_three(w,t); assert len(t)<=cap,(w,len(t),cap,t)
    except AssertionError as e: ERR.append(e.args)
    return t
base=json.load(open(os.path.join(HERE,"encounters","companion_combat_base.json")))
EV={
 "unblockable_tell":"(v2 wording) A foe starts a perilous move near the player: crimson ring, white diamond, horn.",
 "tell_amber":"A foe starts an ordinary attack on the player: amber ring and '!'. At most once a fight, early in the game (trust under 30).",
 "peril_thrust":"A perilous thrust (Peril.Thrust) winds up at the player: parry or dodge.",
 "peril_sweep":"A perilous sweep (Peril.Sweep): dodge only.",
 "peril_grab":"A perilous grab (Peril.Grab): dodge only, or be held.",
 "warden_challenge":"A Warden offers the player an honour duel (Act 1 west road and later). The companion steps back.",
 "warden_duel_hold":"The duel is running; the companion stands off with the pack (said once).",
 "warden_falls":"A Warden dies (ai.sfx.warden.falls).",
 "hulk_berserk":"A Hulk goes berserk when its Warden dies (Squads.AnyBerserk).",
 "hulk_claw":"First sight of the crushing-claw Hulk (thrall_hulk_claw) in this fight.",
 "hulk_shield":"First sight of the shield Hulk (thrall_hulk_shield) in this fight.",
 "pack_panic":"A leaderless pack breaks (ai.sfx.pack.panic): two or fewer Pack Hunters run.",
 "setup_wet_volt":"A foe stands in water or is soaked, and the player holds Volt.",
 "setup_frozen_heavy":"A foe is frozen or brittle; a heavy blow or Thrum shatters it.",
 "setup_dry_fire":"Foes stand on dry grass, pitch or straw, and the player holds Pyre.",
 "setup_metal_shock":"Foes stand on or touch connected metal, and the player holds Volt.",
 "setup_steam_cover":"Steam fills the fight (water on fire): a chance to slip away or flank.",
 "oath_weave_ready":"Trust 60 payoff (companion.<id>.payoff60): the companion's oath weave is ready with the player's next weave.",
 "duel_stand_off":"AI companion head: a Warden duel starts and the companion stands back (CompanionStandOff).",
 "setup_burn":"AI companion head: dry brush or pitch under a foe and the player holds Pyre.",
 "setup_shock":"AI companion head: foes in water and someone holds Volt.",
 "setup_drop":"AI companion head: a cracked span or beam over the foes.",
 "setup_freeze":"AI companion head: a soaked foe and the player holds Hoarfrost.",
 "setup_sprung":"AI companion head: a set-up just went off."}
NEW={
"saiya":{
 "unblockable_tell":["Red ring! Don't block that, move!","That one goes through steel. Get clear."],
 "tell_amber":["Yellow ring, that's an ordinary swing. Block it or turn it."],
 "peril_thrust":["Thrust coming. Turn it or step off the line."],"peril_sweep":["Low! Jump the... no, just get out of it!"],
 "peril_grab":["It wants to grab you. Don't let it hug you."],
 "warden_challenge":["It wants you alone. Fine. I'll stand where I can throw salt if it cheats."],
 "warden_duel_hold":["I'm watching the pack. You watch the big one."],
 "warden_falls":["The big one's down. Watch the rest go stupid."],
 "hulk_berserk":["The big lump's lost its keeper. It's not thinking now. Neither should you. Move!"],
 "hulk_claw":["That one's got a pincer. Don't get in it."],"hulk_shield":["Shield on that one. Go round. I always do."],
 "pack_panic":["They're running. Let them. Nobody pays us by the head."],
 "setup_wet_volt":["They're standing in water. If you've a spark, now's when."],
 "setup_frozen_heavy":["It's frozen stiff. Hit it hard and it'll break like a plate."],
 "setup_dry_fire":["Dry grass under them. Light it and stand upwind."],
 "setup_metal_shock":["They're all on the iron. One spark, the whole lot."],
 "setup_steam_cover":["Steam. Lovely. I'll be behind them before it clears."],
 "oath_weave_ready":["Ready when you are. Your trick, my knife, same breath."],
 "duel_stand_off":["Your fight. I'll keep its friends busy.","Go on. I won't cut in. Probably."],
 "setup_burn":["That brush is dry as bone. Light it.","It's standing in pitch. Do the honours."],
 "setup_shock":["They're all paddling. Give them your spark."],
 "setup_drop":["Look up. That beam's begging for it."],
 "setup_freeze":["It's soaked. Freeze it where it stands."],
 "setup_sprung":["Ha. That worked.","Oh, I liked that."]},
"rhen":{
 "unblockable_tell":["Red ring! Off the line, that rides through shields!","Crimson on it! Clear out, now!"],
 "tell_amber":["Amber ring, that's a plain swing. Meet it."],
 "peril_thrust":["Lance thrust! Parry it, or let it pass!"],"peril_sweep":["Sweep! Don't stand for it, ride out of it!"],
 "peril_grab":["It's reaching! Don't get caught!"],
 "warden_challenge":["One on one? The Clans would call that honest. Go. I'll hold the pack."],
 "warden_duel_hold":["Nobody's breaking that circle. Them or me."],
 "warden_falls":["Their leader's down! Now they're just a herd!"],
 "hulk_berserk":["It's gone mad! Give it room, then take it!"],
 "hulk_claw":["Claw on the big one! Mind your arms!"],"hulk_shield":["Shield! Get a spark behind it, or ride round it!"],
 "pack_panic":["They're scattering! Let them run. We've won the field."],
 "setup_wet_volt":["They're soaked! I'll light them up. Or you do!"],
 "setup_frozen_heavy":["It's frozen! One heavy blow!"],
 "setup_dry_fire":["The grass is dry as tinder. Burn them out!"],
 "setup_metal_shock":["Iron under them! Give it a charge!"],
 "setup_steam_cover":["Can't see a thing in this steam. Neither can they. Ride in!"],
 "oath_weave_ready":["I'm with you. Your weave, my storm. Now!"],
 "duel_stand_off":["I'll hold here. Win it.","Your fight. I'm watching the herd."],
 "setup_burn":["Grass is dry. Fire would do the rest."],
 "setup_shock":["They're in the water. Want my storm or yours?"],
 "setup_drop":["That span's cracked. Bring it down on them."],
 "setup_freeze":["Wet through. Freeze them."],
 "setup_sprung":["The pool's lit. Stay out of it!","Water and lightning. Never fails."]},
"kaelin":{
 "unblockable_tell":["That one can't be stopped. Step aside!","Crimson ring. Don't guard. Move."],
 "tell_amber":["An ordinary swing. Guard it, and listen for the next."],
 "peril_thrust":["Thrust. Turn it with your guard, just as it lands."],"peril_sweep":["Low sweep. Out of its reach."],
 "peril_grab":["It means to hold you. Don't let it."],
 "warden_challenge":["It's asking for you, and it means it. I'll keep its pack quiet."],
 "warden_duel_hold":["I'm ringing at the pack so they keep their distance. Go."],
 "warden_falls":["It's gone quiet. The others don't know what to do."],
 "hulk_berserk":["It's screaming inside. It can't hear anything now. Careful."],
 "hulk_claw":["It has a crushing claw. Stay out of its reach."],"hulk_shield":["Its shield rings. I can crack it open."],
 "pack_panic":["The pack's broken. They're running."],
 "setup_wet_volt":["They're wet. A spark would travel right through them."],
 "setup_frozen_heavy":["It's frozen. Let me ring it, or hit it hard."],
 "setup_dry_fire":["It's dry here. Fire would spread fast."],
 "setup_metal_shock":["The metal's all connected. I can hear it."],
 "setup_steam_cover":["The steam hides us. Quiet now."],
 "oath_weave_ready":["I'm with you. Weave, and I'll ring it through."],
 "duel_stand_off":["I'll stand off. Make it count.","Your duel. I won't touch it."],
 "setup_burn":["There's dry brush under them. Burn it?"],
 "setup_shock":["They're standing in water! Shock it!"],
 "setup_drop":["Cracked stone over them. One good knock."],
 "setup_freeze":["They're soaked. Ice them!"],
 "setup_sprung":["Down it comes!","It worked! It actually worked!"]},
"lirael":{
 "unblockable_tell":["Away! That one won't be turned.","Crimson! Let it pass you."],
 "tell_amber":["Just a swing. Guard it, you'll be fine."],
 "peril_thrust":["Thrust! Turn it aside, or step away."],"peril_sweep":["It's sweeping low! Step back!"],
 "peril_grab":["Don't let it take hold of you!"],
 "warden_challenge":["It wants a fair fight? Then I'll keep the others back. Don't die, please."],
 "warden_duel_hold":["I'm here. If you fall, I'll be there before it can strike."],
 "warden_falls":["It's down. The rest are lost without it."],
 "hulk_berserk":["It's lost its mind! Keep away from it!"],
 "hulk_claw":["That claw will crush bone. Stay back from it."],"hulk_shield":["It's hiding behind that shield. Get round it."],
 "pack_panic":["They're fleeing. Let them go."],
 "setup_wet_volt":["I've soaked them! Shock them now!"],
 "setup_frozen_heavy":["They're frozen solid! Break them!"],
 "setup_dry_fire":["Dry ground. If you burn it, I'll put out what we don't want burning."],
 "setup_metal_shock":["They're all on metal. Careful, so are you."],
 "setup_steam_cover":["Steam! Stay low, it hides us both."],
 "oath_weave_ready":["Ready. Weave with me, and I'll carry the water through it."],
 "duel_stand_off":["I'm here if it goes wrong. Go.","I'll keep back. Honour it."],
 "setup_burn":["The grass will catch. Mind the wind."],
 "setup_shock":["They're in the water. One spark."],
 "setup_drop":["The beam above them is weak."],
 "setup_freeze":["They're wet. Frost will hold them."],
 "setup_sprung":["There. Now finish it."]},
"wade":{
 "unblockable_tell":["He bellows once and throws his arm wide: get away from it."],
 "tell_amber":["He taps his sword twice against his gauntlet: an ordinary blow."],
 "peril_thrust":["He drops his blade low, pointing at the thrust."],"peril_sweep":["He jumps back and pulls the player with him."],
 "peril_grab":["He gets between the player and the reaching hand."],
 "warden_challenge":["He plants his sword point-down and steps back to watch the pack."],
 "warden_duel_hold":["He stands at the circle's edge. Nothing in the pack moves while he's there."],
 "warden_falls":["He nods once at the fallen Warden. Respect, of a kind."],
 "hulk_berserk":["He moves to meet the berserk Hulk himself, grinning."],
 "hulk_claw":["He points at the claw, then at his own gauntlet, and shakes his head."],"hulk_shield":["He hammers the shield with his sword to turn it toward him."],
 "pack_panic":["He watches them run, and doesn't follow."],
 "setup_wet_volt":["He kicks water at the foes and looks at the player's hands."],
 "setup_frozen_heavy":["He brings his sword down on the frozen foe like a woodsman."],
 "setup_dry_fire":["He scuffs the dry grass with his boot and looks at the player."],
 "setup_metal_shock":["He steps off the iron and waves the player off it."],
 "setup_steam_cover":["He vanishes into the steam. A moment later something screams."],
 "oath_weave_ready":["He raises his sword beside the player's hand and waits."],
 "duel_stand_off":["He plants his sword point-down and turns his back on the duel to watch the pack."],
 "setup_burn":["He kicks dry brush toward the foe's feet and looks at your fire hand."],
 "setup_shock":["He points his sword at the water round their feet, then at your storm hand."],
 "setup_drop":["He points up at the cracked span over them."],
 "setup_freeze":["He taps the soaked foe with the flat of his blade and looks at you."],
 "setup_sprung":["He nods once."]}}
for c,m in NEW.items():
    assert set(m)==set(EV),(c,set(EV)^set(m))
    for k,v in m.items():
        for l in v: lint(l,f"{c}.{k}")
OUT=json.loads(json.dumps(base))
OUT["status"]="DRAFT, story thread (Claude) 2026-12-04, v2"
OUT["events"]=dict(OUT["events"]); OUT["events"].update(EV)
for c,m in NEW.items(): OUT["companions"][c]["lines"].update(m)
json.dump(OUT,open(os.path.join(HERE,"encounters","companion_combat_v2.json"),"w"),indent=1,ensure_ascii=False)

# ---------- field lines: regions and weather ----------
REG=["old_castle","verdant_crowns","ice_range","kings_tomb","whispering_groves","twin_mirrors","endless_reach","east_farms","verdant_veil","azure_expanse","frostshatter_peaks"]
WX=["rain","storm","snow","fog","heat","wind","chime_storm","thunderstep","veil_storm","war_currents"]
FIELD={
"saiya":{"region":["Knights. They never pay for anything. They just remember you.","Quarry crews always want salt. I should bring a cart up.",
  "Cold enough to sell ice to the ice-cutters. Almost.","Don't knock on the tomb door. I mean it.","Trees that ring. Lovely. Can we go?",
  "Still water. I don't like things I can see myself in.","So much grass, and not one buyer in it.","Farmers haggle worse than anyone. I love farmers.",
  "It's dark at noon in here. That's a dealer's kind of light.","Saltmouth sells everything. Even things that aren't for sale.","Nobody comes up here. Which means nobody's selling anything. Which means why are we here?"],
 "weather":["Rain's bad for business. Good for sneaking.","If lightning hits you, I'm not carrying you.","Snow. My boots were not made for snow.",
  "Fog. Keep a hand on your purse.","Too hot to haggle.","Wind's taking my good mood with it.","The trees are singing again. I hate it when they're in tune.",
  "Stand away from anything tall and wet. I've seen what this does.","The trees moved. I want that noted.","The sea's angry. Let it be angry without us."]},
"rhen":{"region":["Old stone and older men. The Clans never needed a castle.","Good hills. Bad wind. Fair trade.","The cold here is honest. It tells you it'll kill you.",
  "The tomb... my people sing about a King who went in. They don't sing about him coming out.","The Groves talk too much. Give me grass that keeps its mouth shut.",
  "Two lakes and a wall of stone between them. Horses won't drink there.","Home. Smell that. Grass and storm.","Fenced and tame. The horses are bored.",
  "No sky in here. I don't trust a place without sky.","The sea's the Reach with water instead of grass. I still don't like it.","The White Wall's close. My bones know it."],
 "weather":["Rain on the grass. The herds will be happy.","Thunder's Crown is talking tonight.","Snow. The horses hate it more than I do.",
  "Can't see the ground in this. Ride slow.","Heat like this, the grass catches fire on its own.","Good wind. Ride faster.","Chimes. Like a hundred tiny bells on a hundred tiny horses.",
  "The storm's charging the craters. Stay off them.","The trees are walking. I didn't think I'd ever say that.","Currents like these took my great-uncle. Let's not go out."]},
"kaelin":{"region":["The knights listen better than they talk. I like them.","The Observatory hums when the sun goes down. Can you hear it?","The ice is old. It remembers being water.",
  "Something under the tomb is listening. Not unkindly. Just listening.","Home. The chimes are glad you came.","The lakes are holding their breath.",
  "The grass hums when the storms come. Rhen calls it singing.","The ground here is tired. Good tired.","The trees here have voices so deep I feel them in my teeth.",
  "The sea has too many voices. I can't hear any of them clearly.","It's very quiet up here. Too quiet. Something is holding the noise in."],
 "weather":["Rain makes the stones talk.","The storm's loud. I can't hear anything else.","Snow muffles everything. I like it.","Fog. The Groves get loud in fog.",
  "Heat makes the stone ring sharp.","The wind's carrying voices from far off.","Listen. The chimes are saying something.","The storm is full of noise. Stay close.",
  "The trees are moving. They're not angry. They're looking for something.","The sea is shouting today."]},
"lirael":{"region":["Old walls. They keep the healers out as well as the trouble.","The quarry dust gets in the lungs. I'd like to bring them masks.",
  "Frostbite starts in the fingers. Keep your hands moving.","It's still here. The tomb. It feels like a held breath.","The Wardens make good salve. I'll trade with them.",
  "Clean water. Do you know how rare that is now?","The Clans patch their wounds with grass and stubbornness. It works, mostly.","The farms feed everyone. Nobody remembers to feed the farms.",
  "Home. Breathe it in. Slowly. Something's wrong with the air.","The sea. I've never... Ash wants to see it. I'll tell her what it's like.","The cold up here would stop a heart. Keep moving."],
 "weather":["Good rain. The roots are drinking.","Get under something. Lightning doesn't care who you are.","Snow's lovely until your feet are wet.","Fog keeps the fever in. Breathe through cloth.",
  "Drink water. More than that.","The wind's carrying seeds. Spring is coming somewhere.","The chimes always make me feel better. I don't know why.",
  "Stay out of the craters. I've seen what the storm does to people.","The trees are moving. Hold my hand if you need to.","The water's pulling hard. Stay on the shore."]},
"wade":{"region":["He looks up at the castle a long time, then away.","He rests his hand on a quarry stone and nods, as if greeting it.","He doesn't seem to feel the cold.",
  "He stops at the edge of the tomb road and won't go further for a moment.","He flicks a chime with one finger and listens to it ring.","He looks at his own face in the still lake, then breaks it with a stone.",
  "He stands in the grass with his eyes closed, letting the wind push at him.","He picks up a dropped apple and puts it back on the cart.","He keeps his hand on his sword the whole time.",
  "He watches the sea without blinking.","He looks out from the peak a long time, then holds out a hand to help the player up."],
 "weather":["He tips his face up into the rain.","He watches the lightning, counting under his breath.","He brushes snow off the player's shoulder without a word.",
  "He walks closer in the fog.","He takes off his gauntlet and wipes his brow.","He leans into the wind.","He tilts his head at the chimes.",
  "He steps between the player and the tallest tree.","He watches the trees move, sword half drawn.","He stands at the waterline and won't go further."]}}
F={}
for c,m in FIELD.items():
    assert len(m["region"])==len(REG) and len(m["weather"])==len(WX),c
    F[c]={"region":{r:lint(l,f"{c}.region.{r}",120) for r,l in zip(REG,m["region"])},"weather":{w:lint(l,f"{c}.wx.{w}",120) for w,l in zip(WX,m["weather"])}}
json.dump({"schemaVersion":1,"draft":True,"about":"Companion field lines. region.<map region id>: said once on first entering that region with this companion. weather.<id>: said at most once per weather change, out of combat. Wade's lines are gestures (narration, never recorded). Ids: map.json regions; weather ids from the weather thread (chime_storm, thunderstep, veil_storm, war_currents are region weathers).","companions":F},
          open(os.path.join(HERE,"text","companion_field.json"),"w"),indent=1,ensure_ascii=False)

# ---------- banter between two companions (camp, and the second party slot after Act 4) ----------
NA="Narration"
NM={"saiya":"Saiya","rhen":"Rhen Windmane","kaelin":"Kaelin","lirael":"Lirael Mossvein","wade":"Wade"}
BL=[]
def pair(a,b,tier,lines):
    fid=f"cb_{a}_{b}_{tier}"
    nodes=[]
    for i,(w,t) in enumerate(lines):
        lint(t,fid,170); nodes.append(N(f"n{i}",NM.get(w,w),t,next=f"n{i+1}" if i+1<len(lines) else None))
    gate=30 if tier=="1" else 60
    need=[f"party.with.{a}",f"party.with.{b}",f"companion.{a}.payoff{gate}",f"companion.{b}.payoff{gate}"]
    if tier=="2": need.append(f"scene.cb_{a}_{b}_1")
    conv(fid,f"Banter, {NM[a]} and {NM[b]}, tier {tier} (both trust {gate}+).","n0",nodes,"companion banter",
         f"At camp, or on the road when both are in the party, once both trust the player {gate}+","",need=need); BL.append((fid,a,b,tier))
pair("saiya","rhen","1",[("rhen","You sell things to people who need them, at prices they can't pay."),("saiya","I sell things to people who want them. Need costs extra."),("rhen","The Clans would call that theft."),("saiya","The Clans would call it Tideday. I've traded with them.")])
pair("saiya","rhen","2",[("saiya","Your horse bit me."),("rhen","She bites people she likes."),("saiya","Then she'll be pleased to hear I've stopped charging you for oats."),("rhen","...She'll be pleased. So am I.")])
pair("saiya","kaelin","1",[("kaelin","You hum when you count money."),("saiya","I do not."),("kaelin","A little tune. Three notes over and over."),(NA,"Saiya goes quiet, and doesn't count again for the rest of the walk.")])
pair("saiya","kaelin","2",[("saiya","That tune. The three notes. A man used to hum it, where I was kept."),("kaelin","I'm sorry. I won't mention it again."),("saiya","No. Mention it. I want to hear it from someone who isn't him.")])
pair("saiya","lirael","1",[("lirael","Your hands are cut. Let me see."),("saiya","Knife work. They heal."),("lirael","They heal crooked. Hold still. I won't charge you."),("saiya","That's the most frightening thing anyone's said to me all week.")])
pair("saiya","lirael","2",[("saiya","Your four. The children. I've a crate of salt pork and a crate of honey in the cart."),("lirael","I can't pay for that."),("saiya","Good. It's not for sale.")])
pair("saiya","wade","1",[("saiya","You never say anything. Do you know how restful that is?"),(NA,"Wade shrugs."),("saiya","Exactly. Perfect. Do it again.")])
pair("saiya","wade","2",[(NA,"Wade sets a carved wooden coin on the edge of Saiya's cart and walks on."),("saiya","...It's a fake. Badly made. Lovely. I'm keeping it.")])
pair("rhen","kaelin","1",[("rhen","You stand very still when you listen."),("kaelin","You never stand still at all."),("rhen","The Clans say a still rider is a dead rider."),("kaelin","The Groves say a loud one is.")])
pair("rhen","kaelin","2",[("kaelin","The storm on the Reach. I heard it from the Groves last night. It sounded like hooves."),("rhen","My great-great-grandmother's herd, maybe. Still riding."),("kaelin","Then they sounded happy.")])
pair("rhen","lirael","1",[("lirael","You ride with a cracked rib."),("rhen","Every rider rides with a cracked rib."),("lirael","Not in my company. Sit down."),("rhen","...Yes, healer.")])
pair("rhen","lirael","2",[("rhen","When Ash sees the sea, bring her to the Reach after. I'll put her on a horse."),("lirael","She'll fall off."),("rhen","Everyone falls off. That's how you learn to get back on.")])
pair("rhen","wade","1",[("rhen","You'd make a fine rider. You've the build for it."),(NA,"Wade looks at Rhen's horse. The horse looks back. Neither blinks."),("rhen","...Or not.")])
pair("rhen","wade","2",[(NA,"Wade ties a rider's knot in a strip of leather. Badly. He hands it to Rhen."),("rhen","Wrong way round. ...I'll wear it anyway.")])
pair("kaelin","lirael","1",[("kaelin","Your forest sounds like a cathedral."),("lirael","It is one. A very old one. It's coughing now."),("kaelin","I heard that too. I didn't want to say.")])
pair("kaelin","lirael","2",[("lirael","Your mother. You never say her name."),("kaelin","If I say it, I'll hear her. In the shards. Every time."),("lirael","Then say it once, with me here. I'll hold your hand while you hear her.")])
pair("kaelin","wade","1",[("kaelin","You're very loud inside. Did you know?"),(NA,"Wade looks at her for a long time, then looks away.")])
pair("kaelin","wade","2",[("kaelin","It's quieter in you today."),(NA,"Wade nods once, and walks a little closer to her for the rest of the road.")])
pair("lirael","wade","1",[("lirael","Let me see that shoulder."),(NA,"Wade turns away."),("lirael","Then I'll see it while you sleep. I'm very patient."),(NA,"Wade sighs and sits down.")])
pair("lirael","wade","2",[(NA,"Wade sets a smooth sea-stone in Lirael's hand."),("lirael","For Ash? ...She'll love it. She'll ask where it came from."),(NA,"Wade points down the hill, toward the sea.")])
for e in ERR: print("LINT",e)
assert not ERR
write([os.path.join(HERE,"companion_banter2"),"/mnt/project-files/v9-plan/scripts/companion_banter2"],"Companion pair banter: when each file plays","PLAY_WHEN.md")
# ---------- doc ----------
L=["POSITION Companion combat and banter v2 (Claude): OPTION, paper only. Words are DRAFT for Luna.","",
"# Companion combat callouts, field lines and banter (v2, DRAFT)","",
"Claude, story thread, 2026-12-04 (coordinator relay 01:51Z). Made by `scripts/companion_combat_v2.py`. Builds on v1 (`scripts/companion_combat.py`, now writing `encounters/companion_combat_base.json`).","",
"- `scripts/encounters/companion_combat_v2.json`: a drop-in for the game's `data/text/companion_combat.json`. It has v1's 21 events and 18 new ones per companion, and the perilous-tell lines are reworded for the crimson tell.",
"- `scripts/text/companion_field.json`: a line per region and per weather for each companion.",
f"- `scripts/companion_banter2/`: {len(BL)} conversations between pairs of companions, two tiers per pair.","",
"Wade never speaks. His lines are gestures, written as narration and never recorded.","",
"## New in-fight events (hooks for combat)","","| Event | When it fires |","|---|---|"]
L+=[f"| `{k}` | {v} |" for k,v in EV.items()]
L+=["","Each event keeps v1's limits: one callout every `CompanionCalloutGap`, never during a cutscene, and a line never repeats twice in a row.","",
"## In-fight lines","","| Event | Saiya | Rhen | Kaelin | Lirael | Wade |","|---|---|---|---|---|---|"]
for k in EV: L.append(f"| `{k}` | "+" | ".join(" / ".join(NEW[c][k]) for c in ["saiya","rhen","kaelin","lirael","wade"])+" |")
L+=["","## Field lines","","Each region line plays once, on first entering that region with the companion. Each weather line plays at most once per weather change, out of combat.",""]
for c in FIELD:
    L+=[f"### {NM[c]}","","| Where or weather | Line |","|---|---|"]+[f"| {r} | {l} |" for r,l in F[c]["region"].items()]+[f"| {w} | {l} |" for w,l in F[c]["weather"].items()]+[""]
L+=["## Banter between companions","",
"The party has one companion until Act 4, and possibly two after (a guess in the companion systems doc). So pair banter plays at camp, or on the road once two companions travel together. Tier 1 needs both at trust 30 or more (`companion.<id>.payoff30`). Tier 2 needs both at 60 or more, and tier 1 already played.","",
"| File | Pair | Tier |","|---|---|---|"]+[f"| `{f}` | {NM[a]} and {NM[b]} | {t} |" for f,a,b,t in BL]
L+=["","## Hooks","",
"- **Combat:** fire the 18 new events. Nearly all of them read counters that already exist: `PerilTellShown` and `CurrentPeril`, the Warden duel mode, `Squads.AnyBerserk`, the AI director's sound cues, and the element state on foes (Wet, Frozen, Burn, Steam) plus what's under them.",
"- **Companions (camp):** set `party.with.<id>` while a companion is in the party or at the same camp, so pair banter can play.",
"- **Weather:** the weather ids here are the weather thread's names, plus the region storms (`chime_storm`, `thunderstep`, `veil_storm`, `war_currents`). Rename to your ids and the text follows.",""]
open(os.path.join(ROOT,"story","Companion_combat_and_banter_v2_OPTION.md"),"w").write("\n".join(L))
print("events",len(EV),"field",sum(len(v['region'])+len(v['weather']) for v in F.values()),"banter",len(BL))
