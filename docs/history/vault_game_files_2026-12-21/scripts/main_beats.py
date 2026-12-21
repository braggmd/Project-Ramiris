# Main quest audit fills (2026-12-03, coordinator relay 20:42Z: audit Act 1 to the endings for missing beats and fill them).
# The audit (story/Main_quest_audit_v1_OPTION.md) found main scenes with no talk or one thin line: the vaults (sc_3_02), the Lattice hub
# (sc_3_11), Choke 3's fight (sc_2_14), the Mender's lab first face (sc_2_10), the Preview Chamber (sc_2_12), the Act 4 leader hunts
# (sc_4_03), Unknown Pressure (sc_4_04), and Rebuild the Ring (sc_e_06), the one Epilogue scene with no talk.
# The scene id in each file's play rule is what puts it on its q_main quest. Writes scripts/main_beats/ (talk). DRAFT.
import os, sys, re
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, no_three, BAD
HERE=os.path.dirname(os.path.abspath(__file__))
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolor\b",r"\bcombo\b",r"\blamp-bearer\b",r"\b(temperance|chastity|diligence|kindness|charity|humility|patience|virtue)\b"]]
def lint(w,s):
    for b in X: assert not b.search(s),(w,s)
    no_three(w,s)
def cards(id,c,lines,scene,when,need=None,speaker=None):
    for w,l in lines: lint(id,l)
    conv(id,c,"n0",[N(f"n{i}",w,l,next=(f"n{i+1}" if i+1<len(lines) else None)) for i,(w,l) in enumerate(lines)],scene,when,speaker or lines[0][0],need=need)
NA="Narration"; SAIYA=["comp.saiya.state=party"]; RHEN=["comp.rhen.state=party"]; KAELIN=["comp.kaelin.state=party"]

# ---------- sc_2_10 the Mender's lab: the first face ----------
cards("mb_mender_face","sc_2_10: the Mender's first face. He is gentle at a sickbed of half-made hybrids, then leaves through a tank.",[
 (NA,"At the end of the outer room, a man in a clean apron sits by a bed with a hand on the sheet. Whatever is under it breathes too fast."),
 ("Baltasar Ondrák, the Mender","Shh. You'll wake them. Some of them have only just learned how to sleep."),
 ("Baltasar Ondrák, the Mender","Come back when you can be quiet. I'd like to show you what they're becoming.")],
 "sc_2_10","On reaching the sickbed row in the lab's outer room (cult.mender_lab)",speaker=NA)
cards("mb_mender_tank","sc_2_10: he climbs into a tank and is gone; the sludge trail goes on down.",[
 (NA,"He steps into a tank as calmly as getting into a bath, and pulls the lid shut. It drains with a long sigh. The tank is empty."),
 (NA,"The black trail goes on under the floor, deeper than the digs.")],
 "sc_2_10","When the player moves toward him at the sickbed",speaker=NA)
# ---------- sc_2_12 the Preview Chamber ----------
cards("mb_preview","sc_2_12: the Preview Chamber, the first polarity puzzle under pressure.",[
 (NA,"A Crucible chamber with a warm plate and a cold plate set in the floor. The door between them hums when either is stood on."),
 ("Wall plaque","OPPOSITES OPEN DOORS. THE SAME THING TWICE CLOSES THEM.")],
 "sc_2_12","Entering the Preview Chamber",speaker=NA)
cards("mb_preview_flood","sc_2_12: the chamber starts to flood; the puzzle must be finished under pressure.",[
 (NA,"Water pours in round the edges of the floor. The plates go under first. You'll have to solve it wet, and fast.")],
 "sc_2_12","When the flood starts in the Preview Chamber",speaker=NA)
cards("mb_preview_done","sc_2_12: the door opens; the polarity rule is learned.",[
 (NA,"Warm and cold at once, and the door folds back. The water drains through the floor as if it had only been testing you too.")],
 "sc_2_12","Solving the Preview Chamber",speaker=NA)
# ---------- sc_2_14 Choke 3, the Spine gate: the fight beats ----------
cards("mb_choke3_assault","sc_2_14: the Beast assault on the Spine gate, Kessel walking behind it.",[
 (NA,"The road below the Spine gate is moving. Beasts, a whole tide of them, and behind them, walking slowly with a crook over his shoulder, one big man."),
 ("Radomir Kessel, the Shepherd","Easy, all of you. There's room for everyone.")],
 "sc_2_14","Choke 3 start, on the gate wall",speaker=NA)
conv("mb_choke3_moment","sc_2_14, Moment 3: hold the line or counter-charge. The gate holds either way.","a",[
 N("a","Guard captain","They'll be at the gate in a minute. Do we hold the wall, or go out and meet them?",options=[
  O("Hold the line. Nobody leaves the wall.","hold",set=["choke3=hold"]),
  O("Open the gate. We go to them.","charge",set=["choke3=charge"])]),
 N("hold","Guard captain","The wall it is. Shields up, and mind the people behind you.",next="end"),
 N("charge","Guard captain","Out, then. Stay close to the kid with the powers.",next="end"),
 N("end",NA,"Below, the first Beast reaches the gate and stops to sniff it, the way a dog sniffs a door it has smelled before.")],
 "sc_2_14","Choke 3, as the assault reaches the gate","Guard captain")
cards("mb_choke3_warden","sc_2_14: the Warden that drives the assault; breaking it unchains the Hulk.",[
 (NA,"In the middle of the tide, a Warden rings as it walks, and every Beast within earshot moves to its beat. Break that, and they stop being an army.")],
 "sc_2_14","The first sight of the Warden in Choke 3",speaker=NA)
cards("mb_choke3_hulk","sc_2_14: the Warden breaks; the Hulk's chain goes slack; Kessel withdraws through the pens.",[
 (NA,"The Warden goes quiet. Behind it, the Hulk's chain goes slack, and it turns on the Beasts nearest it."),
 ("Radomir Kessel, the Shepherd","Ah. There goes the big one. Never mind. There'll be another season."),
 (NA,"He walks back down the road without hurrying. The gate is still standing.")],
 "sc_2_14","Breaking the Warden in Choke 3",speaker=NA)
cards("mb_choke3_rhen","sc_2_14 with Rhen.",[
 ("Rhen","My people would have ridden at them already. Your people build walls. Today I think yours are right.")],
 "sc_2_14","Choke 3 start with Rhen in the party",need=RHEN)
# ---------- sc_3_02 the vaults: no powers; materials, conduit realizations and Field Grammar ----------
cards("mb_vaults_in","sc_3_02: entering the first vault. Powers go quiet; the vaults are about seeing how the world is written.",[
 (NA,"The vault door shuts behind you and your powers go still, the way a room goes still when somebody important walks in."),
 (NA,"There's nothing to burn in here and nothing to freeze. There are walls covered in old writing, and the writing is moving very slightly.")],
 "sc_3_02","Entering the first of the three vaults (vault.key held)",speaker=NA)
cards("mb_vault_veil","sc_3_02: the Whispering Veil. Curtains of sound; the grammar piece is heard before it is read.",[
 (NA,"Curtains of something like silk hang across the Whispering Veil, and each one whispers a word when you brush it."),
 (NA,"Walk them in the right order and the words make a line. It's a line of Field Grammar, and now you know it the way you know a song.")],
 "sc_3_02","Entering the Whispering Veil",speaker=NA)
cards("mb_vault_sunscar","sc_3_02: the Sunscar Depths. A shaft of light writes the grammar on the floor as the day turns.",[
 (NA,"A shaft of light comes down through the Sunscar Depths and crawls across a floor of black glass. Where it passes, letters burn up out of the glass and fade."),
 (NA,"You follow it all the way round. By the end you've read a sentence the sun takes a whole day to write.")],
 "sc_3_02","Entering the Sunscar Depths",speaker=NA)
cards("mb_vault_mire","sc_3_02: the Abyssal Mire. The grammar is under the water; the player reads it by touch.",[
 (NA,"Black water to the knee, and under it carved stone. You can't see the letters. You can feel them, with your feet, one step at a time."),
 (NA,"Halfway across, you realise the mire isn't hiding the writing. It's keeping it warm.")],
 "sc_3_02","Entering the Abyssal Mire",speaker=NA)
cards("mb_vaults_out","sc_3_02: the realization; the powers wake again, and the player sees the conduit they run through.",[
 (NA,"When the last vault opens, your powers come back all at once. For a breath you can see the lines they run along, through you and out into the world."),
 (NA,"They were always there. You'd only ever felt them from the inside.")],
 "sc_3_02","Leaving the third vault",speaker=NA)
cards("mb_vaults_kaelin","sc_3_02 with Kaelin, a Scholar.",[
 ("Kaelin","I've read about these my whole life. Reading about them was easier. In books they don't move.")],
 "sc_3_02","Entering the first vault with Kaelin in the party",need=KAELIN)
# ---------- sc_3_11 the Lattice hub ----------
cards("mb_lattice","sc_3_11: the Lattice hub opens. The cells' quests are posted together.",[
 (NA,"With the cells open, the Lattice comes alive. House runners and Vein Court clerks all want a word with you at once."),
 ("Lattice clerk","You're the one with the key. Everyone's got a door they want opened. Take a number. Take several.")],
 "sc_3_11","Entering the Lattice after sc_3_01 (vault.key held)",speaker=NA)
cards("mb_lattice_choice","sc_3_11: Warrior or Soldier, said once, before the last Lattice quest.",[
 ("Lattice clerk","Last thing. The Vein Court asks everyone. Do you fight for yourself or for the line next to you?"),
 (NA,"Nobody writes the answer down. Everybody remembers it.")],
 "sc_3_11","Before the last Lattice quest (the Warrior or Soldier choice is in its quest)",speaker="Lattice clerk")
# ---------- sc_4_03 the leader hunts: the Clock versions ----------
cards("mb_clock_hunts","sc_4_03: the Clock starts the leader hunts; each living priest has moved near the core.",[
 (NA,"The bell is counting now. Every priest you left alive has gone to ground near the core, and every one of them is feeding it."),
 (NA,"Find them before it runs out. They'll fight harder this time. They've stopped pretending to be anything else.")],
 "sc_4_03","Act 4, the Clock starts (clock.on), if any priest lives",speaker=NA)
for pid,name,line in [("almoner","Ysolde Varn, the Almoner","No soup today. I've given away the last of it."),
 ("shepherd","Radomir Kessel, the Shepherd","The flock's thin this year. I'll make do with you."),
 ("mender","Baltasar Ondrák, the Mender","No more patients. Only the one, and it's very sick."),
 ("reader","Konstantin Ruhl, the Reader","I found the last line. I'm reading it now. Listen."),
 ("chandler","Mathilde Saur, the Chandler","The account's closing. Everything I'm owed, I'm taking tonight.")]:
    cards(f"mb_clock_{pid}",f"sc_4_03: the {pid}'s Clock hunt opens at its new site near the core.",[(name,line)],"sc_4_03",
          f"Reaching the {pid}'s Clock site, if campaign.priest.dead.{pid} and campaign.priest.spared.{pid} are both unset",need=[f"!campaign.priest.dead.{pid}",f"!campaign.priest.spared.{pid}"])
cards("mb_clock_kneel","sc_4_03: a priest let go in Act 3 does not run; they kneel in the ring for Cassius.",[
 (NA,"Word comes up from the core. The priest you let go isn't hiding. They're kneeling in the ring by the door, waiting for him."),
 (NA,"There's nothing to chase. You'll see them again at the door.")],
 "sc_4_03","At the Clock start, once, if any campaign.priest.spared.* is set",speaker=NA)
# ---------- sc_4_04 Unknown Pressure ----------
cards("mb_pressure","sc_4_04: the infection enemy spreads from the core, district to district.",[
 (NA,"Grey creeps out from the core along the gutters, the way damp creeps up a wall. Where it touches a doorstep, the door doesn't open again."),
 ("Warrenrow neighbour","It came up the drain in the night. We stuffed rags in it. Rags don't stop it.")],
 "sc_4_04","Act 4, the first district the infection reaches",speaker=NA)
cards("mb_pressure_clean","sc_4_04: the player clears an infected street.",[
 (NA,"You burn the grey back off the stones and wash the last of it into the drain. A door opens down the street, slowly. Somebody looks out.")],
 "sc_4_04","The first infected street cleared",speaker=NA)
# ---------- sc_3_05 Saiya's clock: the three later warnings and both outcomes (only stage 1, a3_saiya_clock, existed) ----------
for st,line in [(2,"The Cult's been asking at the gate again. Twice this week. I counted."),
                (3,"Smoke on the road past the monastery last night. Somebody's burning the hedges to see better."),
                (4,"If we don't go tonight, we don't go. I mean it. I won't ask again.")]:
    cards(f"mb_saiya_clock_{st}",f"sc_3_05: Saiya's clock, warning stage {st} of 4.",[("Saiya",line)],"sc_3_05",
          f"When the monastery clock reaches stage {st}, if neither the run nor the fall has happened",need=["!saiya.monastery_early","!saiya.monastery_sold"])
cards("mb_saiya_saved","sc_3_05: the monastery reached in time. The rite can be finished at the tomb in Act 5.",[
 (NA,"You reach the monastery ahead of the Cult. The old door is still on its hinges, and the room behind it is still whole."),
 ("Saiya","It's still here. All of it. Whatever I left behind, I can come back for it now.")],
 "sc_3_05","Reaching the monastery before stage 4 runs out (saiya.monastery_early)",need=["saiya.monastery_early"],speaker=NA)
cards("mb_saiya_late","sc_3_05: too late. The monastery has fallen.",[
 (NA,"Smoke, and a door off its hinges. The room behind it has been gone through by people who knew what they were looking for."),
 (NA,"Saiya stands in the doorway a long time. She doesn't go in.")],
 "sc_3_05","Reaching the monastery after stage 4 has run out",need=["!saiya.monastery_early","!saiya.monastery_sold"],speaker=NA)
# ---------- sc_e_06 Rebuild the Ring: the last image ----------
cards("mb_rebuild","sc_e_06: Rebuild the Ring, the last hub; the people the player chose come to work.",[
 (NA,"The Ring at morning, with scaffolds up. People you know are carrying stone, arguing about where it goes, and laughing when it falls over."),
 (NA,"Someone hands you a hammer. Nobody asks if you're tired.")],
 "sc_e_06","Epilogue, after the other Epilogue scenes; the Ring rebuild hub opens",speaker=NA)
cards("mb_last_image_ended","sc_e_06: the last image on Best. The false moon is gone.",[
 (NA,"At dusk you climb the scaffold to the top of the Ring. The sky is clear all the way up. Only one moon now, the old pale one."),
 (NA,"Below you, the city lights its windows one by one.")],
 "sc_e_06","The last image, if ws.ending=best",need=["ws.ending=best"],speaker=NA)
cards("mb_last_image_sealed","sc_e_06: the last image on every other ending. The false moon is sealed.",[
 (NA,"At dusk you climb the scaffold to the top of the Ring. Two moons rise. The small gold one is quiet. Sealed, for now."),
 (NA,"Below you, the city lights its windows one by one. Somebody will have to watch that moon. Somebody always does.")],
 "sc_e_06","The last image, if ws.ending is set and is not best",need=["ws.ending","!ws.ending=best"],speaker=NA)
write(["/mnt/project-files/v9-plan/scripts/main_beats",os.path.join(HERE,"main_beats")],"Main quest fills from the audit: when each plays","PLAY_WHEN.md")
