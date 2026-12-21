# The Shadow path and the Veiled Flame, grown out (2026-12-03, coordinator 21:19Z: gaps list item 4).
# Shadow: after a5_shadow_lamp ("Offer it up.", power.shadow, dawn.sacrificed) the dark twin of Dawnlight runs from the tomb to the window room.
#   Adds the first use, each remaining companion's answer, the false moon's halls for a player with no Dawnlight (the cold door opens to the
#   Shadow too, so the path stays playable), the Celestial noticing, and the window room's places going dark (Claude/story/Cult_and_the_Shadow_v2).
# Flame: Door (sc_3_12a), Errand (veiled_flame/vf_*) and Test (faction_lines/fl_flame_surrendered) existed. Adds the Test's aftermath,
#   the Oath (Act 4), an Act 4 night job, and the Turn (Epilogue, Crown path) in two versions (crown.knives).
# Writes scripts/shadow_flame/ (sh_*, vf_*). DRAFT, placeholders for Luna.
import os, sys, re
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, no_three, BAD
HERE=os.path.dirname(os.path.abspath(__file__))
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolor\b",r"\bposture\b",r"\blamp-bearer\b",r"\b(temperance|chastity|diligence|kindness|charity|humility|patien(ce|t)|virtue)\b"]]
def lint(w,s):
    for b in X: assert not b.search(s),(w,s)
    no_three(w,s)
NA="Narration"; SH=["power.shadow"]; CH="The Celestial (chorus)"
def scene(id,comment,sc,when,need,speaker,spec):
    nodes=[]
    for nid,who,line,nx in spec:
        lint(id,line)
        if isinstance(nx,list):
            for o in nx: lint(id,o[0])
            nodes.append(N(nid,who,line,options=[O(t,g,set=s,heart=h,standing=st) for t,g,s,h,st in nx]))
        else: nodes.append(N(nid,who,line,next=nx))
    conv(id,comment,spec[0][0],nodes,sc,when,speaker,need=need)
def cards(id,c,lines,sc,when,need=None,speaker=None):
    scene(id,c,sc,when,need,speaker or lines[0][0],[(f"n{i}",w,l,(f"n{i+1}" if i+1<len(lines) else None)) for i,(w,l) in enumerate(lines)])

# ======================= The Shadow path =======================
cards("sh_first_dark","The first Shadow cast after the tomb. Where Dawnlight lit a circle, the Shadow takes one away.",[
 (NA,"You reach for the light out of habit. Something else answers. The ground round your feet goes darker than the night, and for a breath there's no sound at all."),
 (NA,"It came quickly. It felt glad to be asked.")],"Act 5, after the tomb","The first Shadow cast after a5_shadow_echo",need=SH)
for cid,who,lines in [
 ("rhen","Rhen Windmane",["The horses won't come near you now. I'm still here. Don't make me sorry for it.","My grandmother said there's a wind that blows the wrong way across the Reach. You smell like it."]),
 ("kaelin","Kaelin Windreed",["Every Shard on my belt went quiet when you came out of that tomb. They're afraid of you.","I've heard what Cassius sounded like at the Summit. You sound a little like that now."]),
 ("lirael","Lirael Mossvein",["The moss under your feet is dying where you stand. Did you know? It's very slow, but it is.","I'll walk with you to the end. I'll be walking a little to the side."])]:
    cards(f"sh_{cid}",f"{who}'s answer to the Shadow, at the first rest after the tomb. They stay; nothing here clears a flag.",[(who,l) for l in lines],
          "Act 5, after the tomb",f"First rest after the tomb with power.shadow, if {who} is in the party",need=SH+[f"comp.{cid}.state=party"])
cards("sh_wade","Wade, if he still walks with the player (good branch): a gesture card. He moves to the player's off side, where he can see their hands.",[
 (NA,"Wade looks at you for a long moment. Then he moves round to your other side, where he can see your hands, and stays there.")],
 "Act 5, after the tomb","First rest after the tomb with power.shadow and companion.wade.loyal",need=SH+["companion.wade.loyal"],speaker="Wade Merrick (gesture card)")
cards("sh_gate","The final gate for a Shadow wielder: it opens to darkness (a5_shadow_echo).",[
 (NA,"The gate opens onto nothing lit. It lets you in anyway. It recognises the shape of what you gave up.")],
 "sc_5_04 (moon_gate)","Arriving through the final gate with power.shadow (replaces mh_gate_in)",need=SH)
cards("sh_h1_wall","The cold door for a player with no Dawnlight: the far wall opens to the Shadow held on it for 3 s. Playability rule for the build: h1_far_wall accepts power shadow as well as dawnlight.",[
 (NA,"You hold the dark against the far wall. The stone doesn't remember being a door. It simply stops being there, as if it had been asked by someone it knew.")],
 "sc_5_04 (moon_hall1)","When the Shadow has been held on h1_far_wall for 3 s (replaces mh_h1_wall)",need=SH)
cards("sh_h1_dark","The cold door with no light at all: the player walks it by the breathing sound.",[
 (NA,"No lamps, and you brought no light. The breathing is all there is to walk by. It's closer than it was.")],
 "sc_5_04 (moon_hall1)","On entering moon_hall1 with power.shadow (replaces mh_h1_dark)",need=SH)
cards("sh_cel_notice","The Celestial notices the Shadow at the start of tier 2. Sparse, drawn out, faintly amused.",[
 (CH,"Ah."),(CH,"You brought me an empty hand. Like him."),(CH,"How thoughtful.")],
 "celestial_sky, tier 2 start","On entering tier 2 with power.shadow, after cel_tear",need=SH)
cards("sh_window_places","In the window room: the places of light go dark for a Shadow wielder. Only the iron ring, the tether line and the black seam answer (deep_blockouts endings rule).",[
 (NA,"Five places in the great room. Two of them were made for light, and they stay dark as you pass, like doors that won't open for a stranger."),
 (NA,"The other three are waiting for you. They've been waiting a long time.")],
 "sc_5_05","Entering the window room with power.shadow, after the stalemate",need=SH)

# ======================= The Veiled Flame =======================
YV="Dame Ysra Vale"; OR="Orren Mask"; F="quest.faction_veiled_flame."
cards("vf_test_refused","The Test's aftermath if the player refused to kill the surrendered cultist (fl_flame.refused).",[
 (YV,"I heard. You told a knight of the Flame no, to her face, over a man who'd have killed you a week ago."),
 (YV,"Good. Some of us would have done it. There used to be fewer of those."),
 (OR,"I'd have done it.")],"Act 3 to 4, the Old Castle","The next visit to the Old Castle after fl_flame.refused",need=["fl_flame.refused"],speaker=YV)
cards("vf_test_killed","The Test's aftermath if the player killed him (fl_flame.killed).",[
 (YV,"It's done, then. The Flame doesn't keep prisoners, and now neither do you."),
 (NA,"Orren doesn't look up from the map. He moves a pin, and his hand stays on it a little longer than it needs to.")],
 "Act 3 to 4, the Old Castle","The next visit to the Old Castle after fl_flame.killed",need=["fl_flame.killed"],speaker=YV)
scene("vf_oath","Oath: sworn in the Old Castle in Act 4, only after the Test. Sets "+F+"oath and veiled_flame.sworn.",
 "Act 4, the Old Castle","Act 4, at the Old Castle, after veiled_flame.test_passed and either Test outcome",
 ["veiled_flame.test_passed","fl_flame.refused|fl_flame.killed"],YV,[
 ("a",NA,"The great hall of the Old Castle at midnight, every shutter closed. A dozen knights in grey stand round the walls. Nobody has lit the fire.","b"),
 ("b",YV,"The Flame was the King's own. He hasn't come down in years. We swear to the city now, which is harder, because the city never says thank you.","c"),
 ("c",YV,"Kneel, if you're staying. Walk out the back door, if you're not. Nobody here will think less of you. Orren might.",[
   ("Kneel.","kneel",[F+"oath","veiled_flame.sworn"],None,{"guard":1}),("Walk out.","walk",None,None,None)]),
 ("kneel",NA,"Nobody touches your shoulders with a sword. Each knight comes past and lays one hand flat on your back for a moment before going. Orren comes last, and leaves his hand there a heartbeat longer.",None),
 ("walk",YV,"Then the door forgets you, as I promised. Mind the step.",None)])
cards("vf_dark_job","Act 4, a Flame night job in the dark districts: the knights cut a Cult courier line over the rooftops; Orren and the player hold a roof while the courier's bag is burned.",[
 (OR,"Courier comes over the Spine roofs at the second bell. He carries the names of who's still lit in each district. We burn the bag. That's all."),
 (OR,"Wet slates up there. If he has a friend with lightning, stand in the gutter and you'll be sorry.")],
 "Act 4, the Old Castle","Act 4, at the Old Castle, after veiled_flame.sworn, before the dark districts' second stage",need=["veiled_flame.sworn"],speaker=OR)
cards("vf_turn_crown","Turn: the Epilogue on the Crown path. The crowned player inherits the Flame.",[
 (NA,"The night after the crowning, someone knocks at the back door of the Old Castle. Three short knocks, then one long one."),
 (YV,"The Flame belonged to the King. Now that's you. We're yours, as long as you never ask us for the thing we wouldn't do."),
 (YV,"You know what it is. You were asked it once yourself.")],
 "sc_e_02","Epilogue, after ep_crown_council, if ws.leader=crown and veiled_flame.sworn and not crown.knives",need=["ws.leader=crown","veiled_flame.sworn","!crown.knives"],speaker=NA)
cards("vf_turn_knives","Turn: the Epilogue on the Crown path with crown.knives. The Flame comes, and some of it does not stay.",[
 (NA,"The night after the crowning, a knock at the back door of the Old Castle. Fewer knights than there should be."),
 (YV,"You told the temple keeper you'd keep our knives for your enemies. Some of us heard. Those ones have gone home."),
 (OR,"I stayed. Somebody should be in the room when you ask.")],
 "sc_e_02","Epilogue, after ep_crown_council, if ws.leader=crown and crown.knives and veiled_flame.sworn",need=["ws.leader=crown","crown.knives","veiled_flame.sworn"],speaker=NA)
write(["/mnt/project-files/v9-plan/scripts/shadow_flame",os.path.join(HERE,"shadow_flame")],"The Shadow path and the Veiled Flame, grown out: when each plays","PLAY_WHEN.md")
