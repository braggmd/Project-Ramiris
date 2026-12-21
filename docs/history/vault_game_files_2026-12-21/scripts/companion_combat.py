# Companions in combat (2026-12-03, coordinator relay 20:54Z): a combat role for each companion (weapon family, power, what they do,
# their tandem with the player's weave arts) and their in-fight callouts, in a form the combat thread can build from.
# Sources: v9-data/data/companions/*.json (power and fightingStyle kept as given), systems/Combat_weapons_and_weave_v1_OPTION.md
# (strings, the break bar, crushing blows, weave arts), systems/Companion_systems_v1_OPTION.md (one slot, four orders, combo set-up),
# encounters/combat_barks_v1.json (their parry, break and crushing-blow barks already exist; this adds the rest).
# Writes scripts/encounters/companion_combat_base.json (v2 adds to it: companion_combat_v2.py). DRAFT.
import os, sys, re, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import no_three, BAD
HERE=os.path.dirname(os.path.abspath(__file__))
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolor\b",r"\bposture\b",r"\bcombo\b",r"\blamp-bearer\b",
   r"\b(temperance|chastity|diligence|kindness|charity|humility|patience|virtue)\b",r"\b(button|press [A-Z]|LT|RT|LB|RB)\b"]]
def lint(w,s):
    for b in X: assert not b.search(s),(w,s)
    no_three(w,s)
EVENTS={
 "unblockable_tell":"A foe starts a white-glow move near the player (dodge, never guard).",
 "behind_you":"A foe starts a windup behind the player, out of the camera.",
 "ward_<power>":"The player's target wears this ward and the player has hit it twice with a power it ignores. Names what answers it.",
 "foe_broken_by_companion":"The companion's hits fill a foe's break bar. Tells the player to finish it.",
 "tandem_ready":"The companion has set up a mark the player's next weave art can set off (see tandem).",
 "tandem_done":"The player's weave art sets off the companion's mark.",
 "player_low":"The player drops under 25 percent health.",
 "self_low":"The companion drops under 25 percent health.",
 "self_down":"The companion is knocked out of the fight (wakes after the fight, or per the death rules outside the city).",
 "revived_player":"The companion helps the player up (co-op off, once per fight).",
 "order_follow":"Order: Follow.","order_hold":"Order: Hold.","order_target":"Order: Go after this target.","order_power":"Order: Use your power here.",
 "fight_won":"Last foe down."}
WARDS=["pyre","hoarfrost","volt","aqua","thrum","draw","dawnlight"]
C={}
C["saiya"]=dict(name="Saiya",weapon="twin_stilettos",family="jab",power=None,
 role="The knife. Fast, close and always behind the target. She has no power (canon: she paid Dawn Light and Volt to escape the lab), so she fights with steel and what she carries. She is the best at finishing broken foes and the worst at taking hits.",
 ai=["Circles to the target's back and strings Jab (x2 damage from behind).","Never trades hits: dodges out of any windup and comes back after it.","When a foe is broken she goes for it first; her Gut stab on a reeling foe counts as a crushing blow.","Throws a salt flask once per fight at the foe nearest the player when the player drops under 25 percent (blinds it for 2 s)."],
 power_order="She has no power. 'Use your power here' makes her throw her salt flask at the spot (blind for 2 s), once per fight.",
 tandem=dict(mark="Opened up: her flank cuts lower the target's guard so its break bar fills 25 percent faster for 6 s.",sets_off="Any weave art from the player on an opened-up target fills the rest of its break bar at once.",why="She does the work at the back; the player's art takes the credit at the front. It suits her."),
 lines={"unblockable_tell":["White! Move, don't block!","That one doesn't stop for a sword. Get clear."],
  "behind_you":["Behind you.","Your back. I've got the other one."],
  "ward_pyre":"It's wrapped in fire. Water or frost, whichever you've got.",
  "ward_hoarfrost":"Ice on that one. Burn it, or ring it till it cracks.",
  "ward_volt":"It's buzzing. Douse it, or drag it off its feet.",
  "ward_aqua":"Water. Freeze it or put a spark through it.",
  "ward_thrum":"It's humming at you. Pull at it, or light it up.",
  "ward_draw":"It pulls. Ring it loose, or give it a shock.",
  "ward_dawnlight":"Bright one. Drag it, or burn brighter.",
  "foe_broken_by_companion":["I've opened it. Your turn.","It's reeling. Finish it before it remembers."],
  "tandem_ready":["Its guard's thin at the back. Hit it with something loud.","I've cut it open. Now your trick."],
  "tandem_done":["That's a fair split.","Good. I'll send you the bill."],
  "player_low":["You're bleeding all over my good mood. Back off a step.","Breathe. I've got the front for a moment."],
  "self_low":["I'm cut. Not badly. Mostly."],
  "self_down":["Go on without me. I'll catch up. I always do."],
  "revived_player":"Up. You can thank me with money.",
  "order_follow":"Right behind you.","order_hold":"Fine. I'll mind the shop.","order_target":"That one? Done.","order_power":"Salt in the eyes, coming up.",
  "fight_won":["That's the lot. Check your pockets.","Quiet again. I hate how fast it goes quiet."]})
C["rhen"]=dict(name="Rhen Windmane",weapon="clan_sickle_sword",family="slash",power="volt",
 role="The rider's blade. Wide slashes that hit two foes at once, and Volt that charges a foe for the player's arts. He holds the middle of a fight and draws the crowd onto himself.",
 ai=["Fights at mid range with the Slash string; its last swing hits everything in a wide arc.","Charges the strongest foe near the player with Volt every 12 s (marks it charged).","Shocks any pool a group of foes is standing in, and never one the player is standing in.","Calls out wet foes and goes for them first."],
 power_order="Volt at the spot: if it's a pool, the whole pool. If it's a foe, that foe is charged. If it's a crystal or metal, it's charged too.",
 tandem=dict(mark="Charged: his Volt leaves a foe charged for 8 s.",sets_off="Undertow on a charged foe makes it wet and charged at once: a burst that stuns everything within 3 m. Lightning lunge into a charged foe chains to the two nearest foes.",why="He rides at them, the player finishes. The Clans' way."),
 lines={"unblockable_tell":["Off the line! That one rides through shields!","White on it. Clear out, now!"],
  "behind_you":["On your tail!","Behind. I see him."],
  "ward_pyre":"Fire ward. Water puts it out, or frost.",
  "ward_hoarfrost":"Cold ward. Fire, or ring the ice off it.",
  "ward_volt":"It's wearing my kind of storm. Drown it, or pull it down.",
  "ward_aqua":"Water on it. Let me give it a shock. Or freeze it.",
  "ward_thrum":"It sings. Pull the song out of it, or blind it.",
  "ward_draw":"Heavy ward. Ring it, or let me charge it.",
  "ward_dawnlight":"It shines. Drag it into the dark, or burn it.",
  "foe_broken_by_companion":["He's down in the saddle. Take him!","Broken! Your strike!"],
  "tandem_ready":["That one's charged. Soak it or run it through.","Charged and waiting for you."],
  "tandem_done":["Ha! The whole herd felt that.","Like a storm across the grass."],
  "player_low":["Fall back to me. I'll hold the line.","You're hurt. Behind me, for a breath."],
  "self_low":["I'm hit. I've ridden worse."],
  "self_down":["Down. Don't wait for me. Ride on."],
  "revived_player":"Up. A rider gets back in the saddle.",
  "order_follow":"With you.","order_hold":"Holding here.","order_target":"Riding for him.","order_power":"Storm coming. Stand clear of the water.",
  "fight_won":["Field's ours.","That's the last of them. Breathe."]})
C["kaelin"]=dict(name="Kaelin Windreed",weapon="quarterstaff",family="blunt",power="thrum",
 role="The breaker. Slow staff blows that fill break bars fastest, and Thrum that rattles a foe's guard and cracks walls and wards. She makes foes reel so the player can finish them.",
 ai=["Uses the Blunt string on the foe with the fullest break bar; her Overhead fills 40 percent on its own.","Rattles the foe the player is fighting with Thrum every 14 s (marks it rattled: its guard drops for 4 s).","Rings cracked walls and glass in reach when the player is near them, and calls them out.","Stays out of the front line between blows; she is the worst at taking hits after Saiya."],
 power_order="Thrum at the spot: rattles every foe in 4 m, rings cracked rebuilt stone apart, and shatters ice and glass.",
 tandem=dict(mark="Rattled: her Thrum drops a foe's guard for 4 s.",sets_off="Ringing blow on a rattled foe breaks it outright. Shatter slam on a rattled group breaks every foe in it with a bar over half.",why="She finds the note; the player plays it loud."),
 lines={"unblockable_tell":["That one can't be stopped. Step aside!","White glow. Don't guard. Move."],
  "behind_you":["Behind you!","Your back. Turn!"],
  "ward_pyre":"Thermal ward. Water or frost will answer it.",
  "ward_hoarfrost":"A cold ward. Flame, or my ringing.",
  "ward_volt":"Charged ward. Water grounds it. So does a pull.",
  "ward_aqua":"Water ward. Frost locks it. Lightning goes through it.",
  "ward_thrum":"It hums in my key. A pull undoes it, or light.",
  "ward_draw":"Heavy ward. Let me ring it, or shock it.",
  "ward_dawnlight":"A bright ward. Draw it down, or fire.",
  "foe_broken_by_companion":["There. It's reeling.","Its guard's gone. Now!"],
  "tandem_ready":["I've rattled it. One loud blow will do it.","Its guard's down for a breath. Strike!"],
  "tandem_done":["Beautiful. Like a bell.","The whole guard went. Did you hear it?"],
  "player_low":["You need a moment. I'll keep them off you.","Breathe. Step behind me."],
  "self_low":["I'm not built for this part."],
  "self_down":["I'm down. Keep going. I'll listen from here."],
  "revived_player":"Up. Slowly. There.",
  "order_follow":"With you.","order_hold":"I'll keep this spot.","order_target":"That one. Yes.","order_power":"Ringing it now. Cover your ears.",
  "fight_won":["It's quiet again.","Is that all of them? I think that's all of them."]})
C["lirael"]=dict(name="Lirael Mossvein",weapon="thalor_boarding_spear",family="pierce",power="aqua",
 role="The reach and the mend. Long spear thrusts that keep foes off the player, and Aqua that soaks foes for the player's arts and mends the player once per fight. She controls space.",
 ai=["Fights at the far end of the Pierce string's reach; Driving lunge closes on foes going for the player.","Soaks the biggest group with Aqua every 12 s (marks them wet) and puts out fire near the player.","Mends the player once per fight under 30 percent health (not in co-op).","Holds a chokepoint on Hold; foes that reach her are pushed back by her spear."],
 power_order="Aqua at the spot: soaks every foe in 4 m and fills it as a pool. If it's fire, it goes out in steam.",
 tandem=dict(mark="Wet: her Aqua leaves foes wet for 10 s.",sets_off="Shatter slam on wet foes freezes them solid (a free crushing blow on each). Lightning lunge into wet foes shocks the whole wet group.",why="She sets the water; the player decides what it becomes."),
 lines={"unblockable_tell":["Away! That one won't be turned.","White! Let it pass you."],
  "behind_you":["Behind you. Mind.","At your back!"],
  "ward_pyre":"Fire ward. Let me drown it. Frost works too.",
  "ward_hoarfrost":"Frost ward. Warm it, or sing it apart.",
  "ward_volt":"Storm ward. My water grounds it. So does a pull.",
  "ward_aqua":"Water like mine. Freeze it, or set a spark in it.",
  "ward_thrum":"It rings. A pull quiets it, or the light.",
  "ward_draw":"It pulls at everything. Ring it, or shock it.",
  "ward_dawnlight":"It glows. Draw it down, or burn past it.",
  "foe_broken_by_companion":["It's open. Take it.","It's reeling. Go."],
  "tandem_ready":["They're soaked. Make them ice, or make them sing.","Wet through. Your move."],
  "tandem_done":["Like a winter pond.","There. Still as roots."],
  "player_low":["Hold still. Let me mend that.","You're hurt. Come here."],
  "self_low":["I'm hurt. I'll keep."],
  "self_down":["I'm down. Bring me back to the trees, if it comes to that."],
  "revived_player":"There. Up. Gently.",
  "order_follow":"With you.","order_hold":"No one gets past here.","order_target":"I see it.","order_power":"Water, coming down.",
  "fight_won":["It's over. Let the ground rest.","All still now."]})
C["wade"]=dict(name="Wade Merrick",weapon="knights_sword",family="slash",power=None,
 role="The wall. The best sword at the door (Good branch only, from the Act 4 door). Heavy blows and an iron guard that draws foes onto him. Silent: every callout is a gesture the camera can catch, and the HUD shows it as a small icon.",
 ai=["Steps between the player and the strongest foe and holds it with his iron guard (Gauntlet raised; takes no damage from the front for 2.5 s).","Uses the Slash string with a two-handed grip; his charged heavy on a broken foe is a crushing blow.","Never takes a kill the player is closer to.","Parries any foe's string aimed at the player if he is in reach (once per 10 s)."],
 power_order="No power. 'Use your power here' makes him plant himself at the spot in iron guard and hold it until told otherwise.",
 tandem=dict(mark="Held: a foe locked against his guard stands still for 3 s.",sets_off="Any weave art on a held foe lands as if it were broken. Flame arc round a held group sets all of them burning.",why="He holds them still. The player does the rest. He has done this for someone before."),
 lines={"unblockable_tell":["He shoves the player clear with his gauntlet and takes the hit on his own shoulder."],
  "behind_you":["He turns his helm sharply toward the player's back and points with the sword."],
  "foe_broken_by_companion":["He knocks the foe's guard wide and steps aside for the player."],
  "tandem_ready":["He locks a foe against his gauntlet and looks at the player."],
  "tandem_done":["He nods once."],
  "player_low":["He plants himself in front of the player with his sword low. He doesn't move."],
  "self_low":["He lowers his sword for a breath, then lifts it again."],
  "self_down":["He goes to one knee with the sword point down, and stays there."],
  "revived_player":"He holds out his gauntlet. When the player takes it, he pulls them up in one move.",
  "order_follow":"He raises two fingers to his helm.","order_hold":"He drives the sword point into the ground.","order_target":"He points the sword at the target.","order_power":"He raises his gauntlet and sets his feet.",
  "fight_won":["He cleans the blade on his cloak and sheathes it."]})
for k,c in C.items():
    if k!="wade":
        for w in WARDS: assert f"ward_{w}" in c["lines"],(k,w)
    for ev,v in c["lines"].items():
        for l in (v if isinstance(v,list) else [v]): lint(f"{k}.{ev}",l)
    for t in c["tandem"].values(): lint(k,t)
out={"schemaVersion":1,"draft":True,"status":"DRAFT, story thread (Claude) 2026-12-03",
 "about":"Companion combat roles and in-fight callouts. One companion in the party (a second slot from Act 4 per _rules.json). Callouts follow the banter rule 'one_callout_only' in combat: at most one callout per 6 s, never over a foe bark or a boss line, and boss phase lines always win. Pick lines at random; never the same line twice in a row. Ward callouts fire only after the player has hit a warded target twice with a power it ignores, and at most once per foe. Wade is silent (rules: silent): his 'lines' are gestures for the animator and a HUD icon, never voiced.",
 "source":"Claude/scripts/companion_combat.py; v9-data/data/companions/*.json; systems/Combat_weapons_and_weave_v1_OPTION.md; systems/Companion_systems_v1_OPTION.md",
 "events":EVENTS,"companions":C}
json.dump(out,open(os.path.join(HERE,"encounters","companion_combat_base.json"),"w"),indent=1,ensure_ascii=False)
n=sum(len(v) if isinstance(v,list) else 1 for c in C.values() for v in c["lines"].values())
print("companions",len(C),"lines",n)
