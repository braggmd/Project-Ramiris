# Acts 4 to 5 connector pass (2026-12-03, coordinator relay 20:04Z): Kaelin's and Lirael's first-companion lines, barks for the
# districts as they go dark (Act 4, Q37: open, tense, locked down, lost), and connectors between the Act 4 and Act 5 beats.
# Same pattern as first_hours.py and mid_hours.py. Writes scripts/late_hours/ (talk). DRAFT.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, conv, write
HERE=os.path.dirname(os.path.abspath(__file__))
def bark(id, comment, who, lines, scene, when, need=None):
    nodes=[N(f"n{i}",who,l,next=(f"n{i+1}" if i+1<len(lines) else None)) for i,l in enumerate(lines)]
    conv(id,comment,"n0",nodes,scene,when,who,need=need)

# ---------- Kaelin in the party ----------
KA=[
 ("lh_ka_first_walk","First walk out with Kaelin after a3_kaelin_meet.",["It's loud out here. Not to you. The Shards hum all the way to the horizon.","I'll get used to it. I always say that."],"sc_3_03","First time travelling with Kaelin in the party",[]),
 ("lh_ka_shard_road","Passing a Whisper Shard on the road.",["That one's a woman singing to a baby. She's been singing for nine hundred years.","Leave it. She hasn't finished."],"sc_3_03","Within 20 m of any Whisper Shard with Kaelin, once",[]),
 ("lh_ka_archive","At the Inkward archive with Kaelin.",["Paper lies more politely than crystal does.","I still want to read all of it."],"sc_3_09","Inkward archive with Kaelin, first time",[]),
 ("lh_ka_draw_door","At the hidden Draw door with Kaelin.",["Something down there is remembering very hard.","I think it's remembering us."],"sc_3_07","At the Draw door, Kaelin in the party, first time",[]),
 ("lh_ka_tavern","Leaving a tavern with Kaelin.",["Everyone in there was telling the same story wrong.","I didn't correct them. I wanted to."],"sc_3_03","Leaving any tavern with Kaelin, first time",[]),
 ("lh_ka_clock","The first night after the Counter starts (sc_4_01).",["The Shards have all gone quiet at once.","They're listening for something. So am I."],"sc_4_01","After clock.on, Kaelin present, once",["clock.on"]),
 ("lh_ka_lost_district","Entering a lost district with Kaelin.",["No voices here. Not even old ones.","That's never happened before."],"sc_4_02","Entering any district in the lost state with Kaelin, once",[]),
 ("lh_ka_split_moon","The first night under the split moon.",["Every story I know says the moon is whole.","I'd like one story to be true. Just one."],"sc_4_06","After quest.main_sc_4_06.done, at night, Kaelin present, once",["quest.main_sc_4_06.done"]),
 ("lh_ka_trials","At the first King's Trial door with Kaelin.",["He comes back to the same place, over and over.","I know that feeling."],"sc_4_09","At any King's Trial door with Kaelin, first time",["key.late"]),
 ("lh_ka_tomb","At the First King's tomb with Kaelin.",["His last memory is in there. I'm afraid of it.","Go first. I'll be right behind you."],"sc_5_01","At the tomb door with Kaelin, once",[]),
]
for id,c,lines,sc,when,need in KA: bark(id,c,"Kaelin Windreed",lines,sc,when,need=["comp.kaelin.state=party"]+need)

# ---------- Lirael in the party ----------
LI=[
 ("lh_li_first_walk","First walk out with Lirael after a3_lirael_meet.",["Your boots are wrong. Your pace is wrong. You'll do.","Walk where I walk. The moss bruises."],"sc_3_04","First time travelling with Lirael in the party",[]),
 ("lh_li_burned","At a burned settlement with Lirael.",["Ash is good soil. That's no comfort to anyone.","Give it ten years. I'll come back and plant something."],"sc_3_04","Entering a burned settlement with Lirael, once",[]),
 ("lh_li_sludge","At a sludge site with Lirael.",["This was done on purpose. Nothing grows like that by accident.","Somebody should apologise to this water."],"sc_3_04","At any site with ws.sludge spread, Lirael present, once",[]),
 ("lh_li_city","First time in the city with Lirael.",["So much stone, and every crack has a weed in it.","Good. The weeds are winning."],"sc_3_04","Entering the city with Lirael, once",[]),
 ("lh_li_peaks","On the white pass with Lirael.",["Nothing up here wants to be mended. It's restful."],"sc_3_06","On the white pass with Lirael, once",[]),
 ("lh_li_tense","Walking through a tense district with Lirael.",["The lamps are flickering. People are pretending not to notice.","I hate pretending. Let's go fix something."],"sc_4_02","Entering a tense district with Lirael, once",[]),
 ("lh_li_infected","First time near the spreading infection (sc_4_04).",["It's growing like rot grows. Fast and stupid.","Rot can be cut. Remember that."],"sc_4_04","First infection enemy seen with Lirael present",[]),
 ("lh_li_wound","At the Verdant Heart in Act 4, if it was healed.",["It's still beating. Through all of this, it's still beating.","Thank you. I won't say it twice."],"sc_4_02","Verdant Veil in Act 4, after the Wound was healed, Lirael present",["ws.act>=4"]),
 ("lh_li_trials","At the first King's Trial door with Lirael.",["Second growth. The same tree, but older.","Be careful. Old wood splits."],"sc_4_09","At any King's Trial door with Lirael, first time",["key.late"]),
 ("lh_li_tomb","At the First King's tomb with Lirael.",["A desert, and one man's whole life buried in it.","Nothing grows here. I'll mind that later. Go."],"sc_5_01","At the tomb door with Lirael, once",[]),
]
for id,c,lines,sc,when,need in LI: bark(id,c,"Lirael Mossvein",lines,sc,when,need=["comp.lirael.state=party"]+need)

# ---------- the districts go dark (Act 4) ----------
DIST=[
 ("citadel_spine","Spine Guard",["The Spine's lost. We fell back to the gate.","The sergeant says we'll take it back. The sergeant says a lot."]),
 ("warrenrow","Warrenrow porter",["The digs are dark. Nobody's sweeping the steps now.","If you hear knocking down there, knock back. Twice."]),
 ("dustveil","Dustveil stall-keeper",["Dustveil's gone. I carried my whole stall out on my back.","It's not much of a stall. It was mine."]),
 ("inkward","Inkward copyist",["They burned the reading rooms. I saved one shelf.","The wrong shelf. It was all accounts."]),
 ("veinworks","Veinworks foreman",["The pylons went cold one after another. Then the lights. Then the people.","I counted them out. I'll count them back in."]),
 ("crown_terraces","Terrace gardener",["The Terraces are lost. Somebody shut the garden gate on the last ones out.","I'd like to know who. I'd like to meet them."]),
 ("lumen_ring","Lamp-tender",["The Ring is dark. Every lamp.","I'll light them again. Ask me when."]),
]
for d,who,lines in DIST:
    bark(f"lh_lost_{d}",f"Act 4. A refugee from {d.replace('_',' ').title()} after it is lost (Q37), at the nearest relief hall.",who,lines,"sc_4_02",
         f"Nearest relief hall or gate, after ws.district.{d}.state=lost, once",need=[f"ws.district.{d}.state=lost"])
bark("lh_tense_any","Act 4. Any district in the tense state: a parent calling children in.","Mother at a door",
 ["In! In, both of you. The lamps are doing that thing again.","No, you can't watch."],"sc_4_02","Any district in the tense state, at dusk, once per district",need=["ws.act>=4"])
bark("lh_lockdown_any","Act 4. Any district locked down: a Guard at the barricade.","Barricade Guard",
 ["Locked down. Nobody in, nobody out. That includes you.","...Fine. You. Quickly."],"sc_4_02","At any barricade of a locked-down district",need=["ws.act>=4"])

# ---------- Act 4 and Act 5 connectors ----------
bark("lh_clock_bell","After the Counter starts (sc_4_01): the bell-keeper.","Bell-keeper",
 ["The bell's ringing by itself. Low, every hour. Nobody's touching the rope.","I've kept this bell forty years. It never did that."],"sc_4_01","The Citadel bell, after clock.on, once",need=["clock.on"])
bark("lh_hunts_board","During the leader hunts (sc_4_03): a Guard board.","Guard clerk",
 ["The Cult's leaders are out in the open now. We've got names, at last.","Nobody wants the notices. I'll pin them up anyway."],"sc_4_03","Any Guard post board during the hunts",need=["clock.on"])
bark("lh_after_seal","The morning after the Seal Break (sc_4_06).","Katrina",
 ["You came home. I wasn't sure you would.","Look at the sky. No, don't. Eat first."],"sc_4_06","The household, the morning after quest.main_sc_4_06.done, once",need=["quest.main_sc_4_06.done"])
bark("lh_overtime_ready","Before Overtime (sc_4_07): a Veinworks mechanic with the hover bike.","Veinworks mechanic",
 ["She's fuelled. She's ugly. She'll outrun anything with legs.","Bring her back. Bring yourself back first."],"sc_4_07","The Veinworks yard, when overtime is set, once",need=["overtime"])
bark("lh_late_key","After the late key (sc_4_08): the Shrine-keeper.","Shrine-keeper",
 ["The old doors are open again. The second rooms are waiting behind them.","Nobody walks the same room twice. You'll see what I mean."],"sc_4_08","Any labyrinth shrine, after key.late, once",need=["key.late"])
bark("lh_tomb_road","On the road to the First King's tomb (sc_5_01).","Old pilgrim",
 ["Under the north-west temple? Nobody goes down there. It's a grave.","Well. Graves are for visiting. Go on, then."],"sc_5_01","The NW temple steps, Act 5, once",need=["ws.act>=5"])
bark("lh_before_door","Before the door (sc_5_02): the city at dusk, the false moon close.","Lamp-tender",
 ["The second moon's never been this close. It's gold at the edges tonight.","Whatever you're going up there to do, do it before the lamps run out."],"sc_5_02","The Lumen Ring, Act 5, before moon.entered, once",need=["ws.act>=5","!moon.entered"])
bark("lh_after_accounts","After the accounts (sc_5_03): a stranger in the street.","Stranger",
 ["You're the one. I don't know what you are, but you're the one.","Good luck. I don't think luck's the word. Good luck."],"sc_5_03","Any city street after quest.main_sc_5_03.done, once",need=["quest.main_sc_5_03.done"])

write(["/mnt/project-files/v9-plan/scripts/late_hours",os.path.join(HERE,"late_hours")],"Acts 4 to 5 connectors, Kaelin's and Lirael's first-companion lines: when each plays","PLAY_WHEN.md")
print("late_hours ok")
