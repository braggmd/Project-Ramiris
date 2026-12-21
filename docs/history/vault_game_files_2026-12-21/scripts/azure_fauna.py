# Azure Expanse story layer, part 1: the eight sea and sky creatures. 2026-12-04, coordinator relay 03:57Z.
# Sources: the art thread's sea fauna set (v9-sea-fauna README: bodies and moves) and combat 0035 (AI/ChargedFauna.cs:
# kits, perils, counters, weaknesses). Writes:
#   text/fauna_lines.json   per creature: local hearsay (ambient NPC lines in the Expanse), two rumours, and the
#                            companions' lines: sight (first sight), peril (its perilous move winds up), weak (a nudge
#                            toward its weakness after a while with no progress). Wade's are gestures.
#   story/Azure_Expanse_creatures_v1_OPTION.md
# The foe codex entries (foe_codex.py) are updated to match the kits. Lore stays as hearsay: what the Reefborn and the
# Stormcallers say, never the narrator's truth, so no canon is fixed here.
import os, re, sys, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import BAD, no_three
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE)
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolou?r\b",r"\bcombo\b",r"\bblood\b",r"\bposture\b",r"\b(north|south|east|west)",
  r"\b(Celestial|prison|vessel|Unknown|Ramiris|regression|moons?)\b",r"\b(LMB|RMB|LT|RT|LB|RB|Ctrl|button)\b",
  r"\b(temperance|chastity|diligence|kindness|charity|humility|patience)\b",r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b"]]
ERR=[]
def chk(k,t,cap=140):
    try:
        for b in X:
            if b.pattern.startswith(r"\b(Celestial") and "Wade" in t: pass
            assert not b.search(t),(k,t,b.pattern[:20])
        assert "Wade" not in t,(k,t); no_three(k,t); assert len(t)<=cap,(k,len(t),t)
    except AssertionError as e: ERR.append(e.args)
C={}
def cr(id,name,where,lore,rumours,comps):
    for w,t in lore: chk(id+".lore",t)
    for w,t in rumours: chk(id+".rumour",t)
    for c,evs in comps.items():
        for ev,t in evs.items(): chk(f"{id}.{c}.{ev}",t)
    C["wl_"+id]={"name":name,"where":where,"lore":[{"who":w,"line":t} for w,t in lore],
                 "rumours":[{"who":w,"line":t} for w,t in rumours],"companions":comps}

cr("luminous_koi","Luminous Koi","The Shallows at night, round the Focusing Blooms",
 [("Reefborn diver","Follow the koi at night and you'll find the blooms. They feed where the light is."),
  ("Fisher","Never net a koi. Bad luck for a month, and they glow in the net till dawn.")],
 [("Reefborn child","I counted the koi under our stilts. There's fewer this year. Nobody listens."),
  ("Old fisher","When the koi go dark all at once, a storm's a day off. Every time.")],
 {"saiya":{"sight":"Glowing fish. Of course the fish glow. Why wouldn't they."},
  "rhen":{"sight":"Look at them. Like sparks under the water."},
  "kaelin":{"sight":"Oh. Oh, they're beautiful. Don't splash. Please don't splash."},
  "lirael":{"sight":"The water's alive with them. Something in this sea is very old and very kind."},
  "wade":{"sight":"He crouches at the edge of the water and watches the glow drift past his boots."}})

cr("reef_warden","Reef Warden","The reef breaks of the Shallows",
 [("Reefborn diver","The old turtles keep the reef. Leave the coral be and they'll leave you be."),
  ("Mother Sela","A warden's shell carries every storm it's lived through. Count the rings sometime. From a distance.")],
 [("Reefborn diver","Saw a warden rear up at a Legion skiff. Skiff's still in two pieces on the bar."),
  ("Stormcaller","Sing to a warden and it settles. Calm water, calm beast. We've known that forever.")],
 {"saiya":{"sight":"That's a turtle the size of a house. I'm going round.","peril":"It's rearing! The water's going to come with it!","weak":"Shock it! It's soaked through and it hates lightning!"},
  "rhen":{"sight":"Easy. It's guarding something. Don't step on the coral.","peril":"Tide slam! Get clear of the water!","weak":"Wet shell, open sky. Give it your storm."},
  "kaelin":{"sight":"It's watching us. It's really old, isn't it?","peril":"It's going to slam! Jump back!","weak":"Calm it with water? Or Volt. Volt hurts it most, I think."},
  "lirael":{"sight":"Don't fight it if you don't have to. Water calms it. Let me show you.","peril":"It's rearing! Off the wet stone!","weak":"Aqua settles it. If it won't settle, lightning will stop it."},
  "wade":{"sight":"He lowers his sword and steps back off the coral, slowly.","peril":"He shoves you out of the wash as it rears.","weak":"He looks at the soaked shell, then at your storm hand."}})

cr("azure_drake","Azure Drake","Low over the Veils at dusk",
 [("Reefborn diver","Drakes fly the Veils at dusk. If one circles your boat twice, row for the stilts."),
  ("Stormcaller","The drakes dive at anything that glints. Wear dull steel on the water.")],
 [("Fisher","A drake took a whole net of fish off my boat. Net and all. I kept the boat."),
  ("Harbour hand","Frost on a drake's wings and it falls like a stone. Ask anyone in Saltmouth.")],
 {"saiya":{"sight":"Drake! Up there! Don't stand where it can see you shine.","peril":"It's diving! Move!","weak":"Freeze its wings and it can't dive. Then it's just a big lizard."},
  "rhen":{"sight":"A drake. Watch it wheel. It'll come down out of the sun.","peril":"Here it comes! Sidestep and hit it as it climbs!","weak":"Hoarfrost! Stiffen those wings!"},
  "kaelin":{"sight":"It's beautiful. It's also looking right at us.","peril":"Dive! It's diving!","weak":"Ice on its wings! It can't dive with ice on its wings!"},
  "lirael":{"sight":"It hunts the shine on the water. Keep your blade low.","peril":"It's coming down! Out of its line!","weak":"Cold slows it. Frost the wings."},
  "wade":{"sight":"He tilts his blade so it stops catching the light.","peril":"He jerks his chin at the sky and steps aside.","weak":"He breathes on his gauntlet as if it were cold, then points at the drake."}})

cr("sky_whale","Sky Whale","The sky over the Expanse on calm days",
 [("Reefborn elder","The whales swim the sky when the sea is too small for them. That's what my mother told me."),
  ("Stormcaller","Nobody hunts a sky whale. Nobody who came home, anyway.")],
 [("Reefborn child","A whale went over so low I could see barnacles on its belly. It sang. The windows hummed."),
  ("Fisher","When the whales come down to the sandbars, the deep's in a bad mood. Stay in harbour.")],
 {"saiya":{"sight":"Is that... a whale? In the sky? I'm not even going to ask."},
  "rhen":{"sight":"Look up. Don't speak. Just look."},
  "kaelin":{"sight":"It's singing. Can you hear it? The whole sky's humming."},
  "lirael":{"sight":"Let it pass. Some things should only ever be watched."},
  "wade":{"sight":"He stops walking and watches it cross the whole sky before he moves again."}})

cr("abyssal_siren","Abyssal Siren","The drowned dark of the Abyssal Graveyard",
 [("Stormcaller","If you hear singing in the Graveyard, sing back louder. Or go home."),
  ("Drowned Legion deserter","We lost a whole watch to the singing. They walked off the deck smiling.")],
 [("Reefborn diver","The sirens hate a ringing note. Strike a bell and the song breaks. My uncle swore by it."),
  ("Stormcaller","The lure's the bait and the arms are the hook. Never swim toward a light down there.")],
 {"saiya":{"sight":"Something's down there with a light on a string. No. Absolutely not.","peril":"It's singing! Don't let it pull you! Hit it!","weak":"Ring it! A good ringing blow and it chokes on its own song!"},
  "rhen":{"sight":"That glow isn't a lamp. Stay back from it.","peril":"The song! Fight the pull, then strike while it sings!","weak":"Thrum! Break its song!"},
  "kaelin":{"sight":"I can hear it. It's... it's pretty. Why is it pretty?","peril":"I'm being pulled! Stop it singing!","weak":"Thrum silences it! I read that! Ring it!"},
  "lirael":{"sight":"Don't look at the lure. Look at the arms.","peril":"It's singing! Hold your ground and hit it!","weak":"A ringing blow will break the song. Thrum."},
  "wade":{"sight":"He takes a step toward the glow. Then he stops and shakes his head hard.","peril":"He grabs your shoulder and holds you against the pull.","weak":"He raps his blade on a rock. It rings. He points at the siren."}})

cr("trench_behemoth","Trench Behemoth","The deepest water of the Abyssal Graveyard",
 [("Stormcaller","There's one of it. Only one. The Graveyard is its house and the wrecks are its plates."),
  ("Reefborn elder","It doesn't hunt. It waits. Everything down there comes to it in the end.")],
 [("Drowned Legion deserter","It bites on a beat: gape and bite, then rest. Count it out or don't go down."),
  ("Stormcaller","Light hurts its eyes. They've never seen any. A bright flare and it reels.")],
 {"saiya":{"sight":"That's not a fish. That's a cliff with teeth.","peril":"It's opening! Get out of its mouth!","weak":"Light! Blind the thing and hit the lures!"},
  "rhen":{"sight":"Count the bites. It gapes and bites, then rests. We strike on the rest.","peril":"Gape! Clear the line!","weak":"Dawnlight in its eyes. Then the lures."},
  "kaelin":{"sight":"It's so big I can't see the end of it.","peril":"It's going to bite! Move, move!","weak":"Dawnlight! It's never seen light! Use it!"},
  "lirael":{"sight":"It doesn't want us. It's just hungry. That's worse.","peril":"Its mouth! Away from its mouth!","weak":"Blind it with light, then strike the lures after each bite."},
  "wade":{"sight":"He sets his feet wide and starts counting under his breath.","peril":"He hauls you back by the collar as the jaws come down.","weak":"He shields his eyes against an imaginary glare and points at the beast."}})

cr("veil_phantom","Veil Phantom","The Veils at night",
 [("Stormcaller","We bless the drowned so they don't come back as rags. Mostly it works."),
  ("Reefborn diver","A phantom carries a light it can't put out. Fire scares it. Nothing else does.")],
 [("Fisher","It wrapped round a skiff and the skiff came up empty. Clean. Like nobody'd ever been in it."),
  ("Stormcaller","Burn the rags and the light inside goes thin. Then you can hurt it.")],
 {"saiya":{"sight":"A ghost with a lamp in it. I want to go home.","peril":"It's spreading! It wants to wrap you! Get out!","weak":"Burn its rags! Fire! Now!"},
  "rhen":{"sight":"Pale thing in the water. Keep it in front of you.","peril":"Wings out! Dodge the wrap!","weak":"Pyre. Burn it. Its light won't change."},
  "kaelin":{"sight":"It's got ribs. Why does it have ribs?","peril":"It's going to wrap you! Roll!","weak":"Fire! Its rags burn! Or pull its light out with Draw!"},
  "lirael":{"sight":"Poor thing. It was drowned once. I'm almost sure of it.","peril":"Don't let it close round you!","weak":"Its ward never changes. Fire, or Draw."},
  "wade":{"sight":"He makes a small sign over his heart that you haven't seen him make before.","peril":"He kicks you clear as its wings fold in.","weak":"He holds his hand to the nearest flame, then points at the rags."}})

cr("barnacle_hulk","Barnacle Hulk","The rocks of the tide line",
 [("Reefborn child","Don't sit on the big rocks at low tide. Some of them aren't rocks."),
  ("Fisher","Its shell turns a blade. Its belly doesn't. Wait for the claws to come up.")],
 [("Reefborn diver","A ringing blow cracks the shell. My cousin did it with a pot. Don't ask."),
  ("Harbour hand","One woke under a picnic in Saltmouth. They still talk about the pie.")],
 {"saiya":{"sight":"That rock just looked at me.","peril":"It's got hold! Pinch! Get loose!","weak":"Hit it when the claws go up. The red bit's soft."},
  "rhen":{"sight":"Watch the rocks. One of them's breathing.","peril":"Claws open! It's going to grab!","weak":"Ring the shell and it cracks. Thrum!"},
  "kaelin":{"sight":"Is that rock moving? That rock's moving.","peril":"It's going to pinch you!","weak":"Its belly! When the claws come up, its belly!"},
  "lirael":{"sight":"Leave it be if it's sleeping. Let sleeping rocks lie.","peril":"Its claws! Back off!","weak":"The shell turns blades. Crack it with a ringing blow."},
  "wade":{"sight":"He taps the nearest boulder with his boot before he trusts it.","peril":"He catches the claw on his blade and shoves it wide.","weak":"He lifts both fists over his head, then points at the soft red underside."}})

for e in ERR: print("LINT",e)
assert not ERR, len(ERR)
assert len(C)==8
json.dump({"draft":True,"about":("Azure Expanse creatures [DRAFT - Claude 2026-12-04]. Keyed by creature id. lore and rumours are "
  "ambient NPC lines in the Expanse (hearsay, not narration). companions: sight once per companion per creature "
  "(flag companion.<id>.saw.<creature>); peril when the creature's perilous move winds up (combat 0035 kits); weak once a "
  "fight after about 20 s with the creature above half health. The koi and the sky whale have sight only. Wade's lines are "
  "gestures."),"creatures":C},open(os.path.join(HERE,"text","fauna_lines.json"),"w"),indent=1,ensure_ascii=False)
n=sum(len(v["lore"])+len(v["rumours"])+sum(len(x) for x in v["companions"].values()) for v in C.values())
D=["POSITION Azure Expanse creatures v1 (Claude): OPTION, paper only. Lore is hearsay from the Reefborn, the Stormcallers, the fishers and the Drowned Legion, so nothing here fixes canon.","",
   "# Azure Expanse creatures v1 (DRAFT)","",f"Claude · 2026-12-04. Data: `Claude/scripts/text/fauna_lines.json` ({n} lines, made by `azure_fauna.py`). The foe codex entries are updated to match combat's kits (patch 0035).","",
   "## How they play","","- **Lore and rumours:** ambient lines for Expanse locals and the rumour board.",
   "- **Companion sight:** once per companion per creature, the first time it's in view.",
   "- **Peril:** the companion calls the creature's perilous move as it winds up.",
   "- **Weak:** once a fight, after about 20 s with the creature still above half health, the companion nudges toward its weakness.",""]
for k,v in C.items():
    D+=[f"## {v['name']} (`{k}`)","",f"Where: {v['where']}.",""]
    for l in v["lore"]+v["rumours"]: D.append(f"- {l['who']}: \"{l['line']}\"")
    D+=["","| Companion | Sight | Peril | Weak |","|---|---|---|---|"]
    for c,ev in v["companions"].items(): D.append(f"| {c} | {ev.get('sight','')} | {ev.get('peril','')} | {ev.get('weak','')} |")
    D.append("")
D+=["## Friction","","- Wade's veil phantom gesture (a sign over his heart) is a small new habit for him. Easy to cut.",
    "- \"The whales swim the sky when the sea is too small for them\" is a Reefborn saying, not an origin. The real origin of the charged creatures stays open for Oriid."]
open(os.path.join(ROOT,"story","Azure_Expanse_creatures_v1_OPTION.md"),"w").write("\n".join(D)+"\n")
print("creatures",len(C),"lines",n)
