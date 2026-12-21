# The false moon's opening halls, room by room (2026-12-03, coordinator 21:19Z: gaps list item 1). The 8th labyrinth's first rooms
# [Oriid Direct - 16:15 - 12/02/2026]: "just a labyrinth so the player adjusts". Rooms from moon_blockout.py: moon_gate, moon_hall1 (the cold door),
# moon_hall2 (the Cult's scaffold), moon_hall3 (the long ramp). The player does not know they are inside a moon, so nothing here names it.
# Companion hall lines already exist (act5_companions/a5c_<id>_hall). The scaffold log's text is in documents.py (doc.labyrinths, "The scaffold log").
# Writes scripts/moon_halls/ (mh_*). DRAFT, placeholders for Luna.
import os, sys, re
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, conv, write, no_three, BAD
HERE=os.path.dirname(os.path.abspath(__file__))
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolor\b",r"\bposture\b",r"\b(temperance|chastity|diligence|kindness|charity|humility|patien(ce|t)|virtue)\b",r"\bmoon\b"]]
def cards(id,c,lines,sc,when,need=None,speaker=None):
    for w,l in lines:
        for b in X: assert not b.search(l),(id,l)
        no_three(id,l)
    conv(id,c,"n0",[N(f"n{i}",w,l,next=(f"n{i+1}" if i+1<len(lines) else None)) for i,(w,l) in enumerate(lines)],sc,when,speaker or lines[0][0],need=need)
NA="Narration"; P=lambda c:[f"comp.{c}.state=party"]

# ---------- moon_gate ----------
cards("mh_gate_in","The final gate closes behind the player. Save 1. Gravity is lighter (jump x1.3) and nothing says why.",[
 (NA,"The gate closes behind you as softly as a hand closing a door on someone asleep."),
 (NA,"Your next step carries you further than you meant it to. You put the next one down more carefully.")],
 "sc_5_04 (moon_gate)","On arriving through the final gate, after cs_5_moon_gate")
cards("mh_gate_jump","The first jump in the light gravity.",[
 (NA,"You come down slowly, as if the floor had to think about it.")],"sc_5_04 (moon_gate)","The player's first jump in moon_gate")

# ---------- moon_hall1: the cold door ----------
cards("mh_h1_dark","Entering the cold door: no light at all but the player's own Dawnlight.",[
 (NA,"No lamps. No windows. No seam of light under any door."),
 (NA,"The only light in here is the light you brought, and it doesn't reach the far wall.")],
 "sc_5_04 (moon_hall1)","On entering moon_hall1")
cards("mh_h1_breath","The breathing sound stops when the player stands still for 2 s.",[
 (NA,"Somewhere in the stone, something is breathing. Slow and deep and very far down."),
 (NA,"When you stop, it stops. When you move, it starts again, a little after you.")],
 "sc_5_04 (moon_hall1)","The first time the player stands still for 2 s in moon_hall1")
for cid,who,line in [("saiya","Saiya","It's warm. Stone isn't warm. I've sold a lot of stone."),
                     ("rhen","Rhen Windmane","Warm like a horse's flank after a long ride. I don't like that one bit."),
                     ("kaelin","Kaelin Windreed","It isn't a memory. It's happening now. I can't hear the end of it."),
                     ("lirael","Lirael Mossvein","There's a pulse in it. Slow. Like sap in winter, only it's never been winter here.")]:
    cards(f"mh_h1_warm_{cid}",f"Bark moon_warm: the player touches the warm wall with {who} in the party.",[(who,line)],
          "sc_5_04 (moon_hall1)","The player touches h1_warm_l or h1_warm_r",need=P(cid))
cards("mh_h1_wall","The far wall opens when Dawnlight is held on it for 3 s.",[
 (NA,"You hold your light on the far wall. For a long moment, nothing."),
 (NA,"Then the stone remembers it was ever a door, and lets you through.")],
 "sc_5_04 (moon_hall1)","When Dawnlight has been held on h1_far_wall for 3 s")
cards("mh_h1_wall_hint","Hint after 40 s in the hall without holding Dawnlight on the far wall.",[
 (NA,"Every other wall throws your light back at you. The far one drinks it.")],
 "sc_5_04 (moon_hall1)","40 s in moon_hall1 without the far wall lit")

# ---------- moon_hall2: the Cult's scaffold ----------
cards("mh_h2_enter","The Cult's scaffold: black iron catwalks up pale stone. Four thralls below, a Warden on the first walk, two Skirlers on the top.",[
 (NA,"Black iron catwalks climb the pale stone in three levels, bolted in by people who were in a hurry."),
 (NA,"Down here, black sludge lies in pools. Up there, something on four legs is waiting at the first rail.")],
 "sc_5_04 (moon_hall2)","On entering moon_hall2, before a5c_<id>_hall")
cards("mh_h2_iron","Chemistry twist: shock runs along the iron catwalks and hits every foe touching them; Aqua clears the sludge pools; the blade alone works too.",[
 (NA,"The catwalks are iron from end to end. Everything up there is standing on the same piece of metal.")],
 "sc_5_04 (moon_hall2)","The first time the player looks up at the catwalks (or 6 s in, whichever is first)")
cards("mh_h2_sludge","The first sludge pool the player wades into.",[
 (NA,"It pulls at your boots like it wants to keep them. Clean water would loosen its grip.")],
 "sc_5_04 (moon_hall2)","First step into a sludge pool in moon_hall2")
cards("mh_h2_tools","The priest's worn tools on the bench by the top walk: the Mender's.",[
 (NA,"A canvas roll of tools on the bench, the handles worn pale by one pair of hands."),
 (NA,"You've seen this roll before. In a lab under the city, on a table, beside a man who said he was helping.")],
 "sc_5_04 (moon_hall2)","Examining h2_bench (before or after taking the log)",need=["quest.main_sc_2_10.done"])
cards("mh_h2_tools_blind","The tools, for a player who never saw the Mender's lab.",[
 (NA,"A canvas roll of tools on the bench, the handles worn pale by one pair of hands. Somebody spent years up here, mending.")],
 "sc_5_04 (moon_hall2)","Examining h2_bench, without quest.main_sc_2_10.done",need=["!quest.main_sc_2_10.done"])
cards("mh_h2_clear","The scaffold is quiet.",[
 (NA,"The last of them goes still. The catwalks tick as they cool."),
 (NA,"Above the top walk the stone runs on white and bare. Nobody got a bolt into it.")],
 "sc_5_04 (moon_hall2)","All foes in moon_hall2 down")

# ---------- moon_hall3: the long ramp ----------
cards("mh_h3_ramp","The long ramp. No foes. The glow whitens and the sludge thins out the higher the player climbs.",[
 (NA,"A ramp, very long, very straight, rising into white."),
 (NA,"The higher you go, the less black there is underfoot, until there's none. Whatever the Cult was building, it never got this far.")],
 "sc_5_04 (moon_hall3)","On entering moon_hall3")
cards("mh_h3_marks","The seven hand marks at shoulder height, one per labyrinth. They glow for each labyrinth finished. Pure flavour.",[
 (NA,"Hand marks are pressed into the white stone at shoulder height. Seven of them, a stride apart."),
 (NA,"Some of them are glowing, very faintly. You put your own hand against the nearest. It fits.")],
 "sc_5_04 (moon_hall3)","Passing h3_names")
cards("mh_h3_marks_all","The seven hand marks, if every labyrinth was finished.",[
 (NA,"All seven glow. Every one fits your hand. Somebody walked this ramp before you and left them for you to find.")],
 "sc_5_04 (moon_hall3)","Passing h3_names with all seven labyrinths cleared (after mh_h3_marks)",
 need=["labyrinth.pyre.cleared","labyrinth.hoarfrost.cleared","labyrinth.volt.cleared","labyrinth.aqua.cleared","labyrinth.thrum.cleared","labyrinth.draw.cleared","labyrinth.dawnlight.cleared"])
cards("mh_h3_top","The top of the ramp: the door landing, Cassius waiting. The retry stone core_door is here.",[
 (NA,"At the top there is a landing. Beyond it stands a sealed door with a ring set in it like a knocker."),
 (NA,"In front of the door, someone is waiting, the way he has waited for everything.")],
 "sc_5_04 (moon_hall3)","Reaching the top of moon_hall3, before gf_cas_door_open and bs_archon_cassius_pre")
write(["/mnt/project-files/v9-plan/scripts/moon_halls",os.path.join(HERE,"moon_halls")],"The false moon's opening halls: when each plays","PLAY_WHEN.md")
