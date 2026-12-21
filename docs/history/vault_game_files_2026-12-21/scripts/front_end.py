# Tutorial coaching lines, and title, menu and loading-screen text (coordinator relay 22:19Z, 12/02/2026).
# Coaching rule (Oriid 15:20, no babying): the world teaches. A line is said by someone in the scene or thought by the player.
# No button names, arrows, glows or repeated nags. Each line shows once; a few have one second nudge after repeated failure, then silence forever.
# Pictures (the built "use", "attack", "stealth-hold" icons) are the systems thread's; this file is words only. Placeholders for Luna.
import json, os, re
BAD=[re.compile(r"\bcombo\b",re.I), re.compile(r",\s*not\s+\w+",re.I), re.compile(r"\bnot\s+\w+,\s*but\b",re.I),
     re.compile(r"\b(press|click|tap|button|hold [A-Z]|LB|RB|LT|RT)\b")]
def chk(o):
    if isinstance(o,str):
        for b in BAD: assert not b.search(o), o
    elif isinstance(o,dict): [chk(v) for v in o.values()]
    elif isinstance(o,list): [chk(v) for v in o]

# id, verb, when (trigger), speaker ("thought" = the player's own passing thought), line, second nudge or None, where
C=[
 # --- The opening hour: each verb is taught by someone already in the scene ---
 ("sprint","Sprinting","Tam starts the race at the plaza edge","Tam","Race you to the halo stair!",None,"sc_p_02"),
 ("use","Using things","Standing by the lamp-tender's held-out wick","Lamp-tender","Steady hands? Here.",None,"sc_p_02"),
 ("climb","Climbing low ledges","The tag children call from the stall roofs","Stall kid","Ground is lava! Get up here!",None,"sc_p_02"),
 ("throw","Throwing","At the bell post with pebbles in reach","Stall keeper","Ring the bell and the sweet's yours.","Lob it. Bells don't like being hit straight.","sc_p_02"),
 ("noise_turns","Noise draws eyes","The rung bell turns the Guard round","Stall keeper","Everyone looks when a bell goes. Remember that.",None,"sc_p_02"),
 ("hold_still","Keeping still","Moving in the crawl-gap during the speech","thought","Don't move. Don't breathe loud.",None,"sc_p_03"),
 ("run_noise","Running is loud","The first Thrall turns towards the running crowd","Man in the crowd","Don't run! They hear running!",None,"sc_p_04"),
 ("stealth_hold","Hiding in a gap","The hooded child pulls the player under the cart","Hooded child","Still. They hear breathing.",None,"sc_p_05"),
 ("darkness","Darkness hides you","The south lamps go out on the lamp row","Guard on a balcony","Keep to the dark side!","thought: The light's where they look.","escape"),
 ("lure","Throwing to move a foe","The bell at the end of the alley, with a Thrall between","thought","Everyone looks when a bell goes.","thought: Ring it. Then go the other way.","escape"),
 ("grab","Escaping a grab","The first grab at the blind corner","thought","Twist! Get loose!",None,"escape"),
 ("parry","The parry","The Pack Hunter crouches on the Citadel stair","thought","It crouches before it jumps. Meet it.","thought: Wait for the crouch. Then meet it.","sc_p_07"),
 # --- Act 1 and after: first time only ---
 ("lockdown_doors","Choosing a household","Lockdown Day 1, the first door","thought","Four doors. One of them will take you in.",None,"sc_1_01"),
 ("wanted","Being seen doing wrong","The first crime someone witnesses","Witness","Guard! Guard, that one!",None,"Act 1"),
 ("lose_wanted","Losing the Guard","Wanted, and out of sight of every Guard","thought","Out of sight. Stay out of sight and they'll give up.",None,"Act 1"),
 ("pick_lock","Picking a lock","The first locked door with a pick in the pack","Rook Vane","Feel for the pin that sticks. The rest are liars.",None,"sc_1_05"),
 ("save_bed","Sleeping and saving","The first bed in the household","thought","Sleep. Things look different in the morning.",None,"Act 1"),
 ("work_board","Work orders","The first work-order board","Garran Holt","Board by the gate. Bring them back done.",None,"Act 1"),
 ("first_cast","The first power","Pyre's first room, after 45 s without a cast","thought","(Uses hints.json pyre. This entry only links it.)",None,"Pyre"),
 ("ward_fixed","A ward that won't break","The first hit on a tier 2 ward with the wrong power","thought","It didn't even notice. Something else, then.",None,"Act 2"),
 ("ward_adapting","An adapting ward","The second hit on a tier 3 ward with the same power","thought","It learned that one. Change it up.",None,"Act 2"),
 ("dodge","Dodging","The first heavy attack that can't be parried","Garran Holt","Some blows you don't meet. You leave.",None,"Spine yard"),
 ("lock_on","Watching one foe","The first fight with three or more foes","Garran Holt","Pick one. Watch the shoulder. Never the weapon.",None,"Spine yard"),
 ("companion_order","Asking a companion","The first fight beside a companion","Saiya","Tell me where you want me. I'm not a mind reader.",None,"Act 2"),
 ("cook","Cooking","The first hearth with raw food in the pack","thought","Raw fish. A fire. Somebody's done this before.",None,"Act 1"),
 ("craft","Mending gear","The first workbench with a broken blade","thought","The edge is gone. The bench isn't.",None,"Act 1"),
 ("travel","Travel posts","The first travel post","Carter","Cart leaves on the hour. Sit anywhere that isn't the goat.",None,"Act 2"),
 ("journal","Heard-of leads","The first lead overheard","thought","Somebody should look into that. Maybe me.",None,"Act 1"),
 ("fall_death","Death outside the city","The first death outside the walls (shown on reload)","thought","White stone. Then nothing. Then morning.",None,"Act 2"),
 ("swim","Swimming","The first deep water","thought","Deep. Keep your head up and kick.",None,"Act 2"),
 ("virtue_first","The first virtue shift","The first time a virtue meter moves","thought","That felt like it mattered.",None,"Act 1"),
]
coach={"schemaVersion":1,"status":"DRAFT","draft":True,
 "about":"Tutorial coaching lines. Each shows once, as a subtitle line from the speaker or a passing thought (italic, no portrait). A second nudge, where there is one, shows after the verb fails three times in that spot. After that the game never repeats it. Settings: Coaching lines on/off (default on); on Harsh second nudges are off.",
 "rule":"[Oriid Direct - 15:20 - 12/02/2026] coach without babying: the world teaches; no button names, arrows or glows in text.",
 "source":"Claude/scripts/front_end.py (story thread)",
 "lines":{i:{"verb":v,"when":w,"speaker":s,"line":l,"nudge":n,"where":wh} for i,v,w,s,l,n,wh in C}}

FE={"schemaVersion":1,"status":"DRAFT","draft":True,
 "about":"Title screen, front-end menus and loading-screen tips. Adds to ui.json's title strings (ingame_text.py), which stay as they are. {braces} are filled by the game.",
 "source":"Claude/scripts/front_end.py (story thread)",
 "title":{
  "logo":"RAMIRIS",
  "prompt":"Begin",
  "menu":{"continue":"Continue","new":"New game","load":"Load","settings":"Settings","credits":"Credits","quit":"Quit"},
  "continue_detail":"{place} · {play_time}",
  "new_confirm":"Start a new life in the city? Your saves stay where they are.",
  "quit_confirm":"Leave the city for now?",
  "ngplus":{"label":"Again ({cycle})","detail":"Nobody remembers. You do. The foes get a little harder each time.",
            "confirm":"Wake on the Festival night again? Your soul comes with you. The world starts fresh.",
            "rebirth_heading":"The same soul. Any body.","rebirth_new":"Be born in a new body","rebirth_keep":"Keep this body",
            "rebirth_detail":"Change everything you wear to meet the world. Everything you are stays.","final":"The cycle is closed. This life was the last."}},
 "new_game":{
  "heading":"Who were you, the night the grates opened?",
  "origins":{
   "family":{"name":"Loving family","line":"A warm flat off the spoke street, a door left on the latch, and a promise to be home before the horn."},
   "orphan":{"name":"Orphan","line":"A shelter yard, a rope stall, and a stair nobody follows you down."},
   "escaped":{"name":"Escaped","line":"Fifteen marks on a wall, and two hundred and twelve steps to count."}},
  "difficulty_heading":"How hard should the city be?",
  "difficulty":{
   "Harsh":{"name":"Harsh","line":"Fewer hits, a tighter parry, louder footsteps. The city as it is."},
   "Easier":{"name":"Easier","line":"More hits, a wider parry, quieter feet. The same city, and the same story."}},
  "difficulty_note":"You can change this any time. No ending or reward depends on it.",
  "name_prompt":"Your name","start":"Go to the Festival"},
 "saves":{"auto":"Checkpoint","slot":"Slot {n}","empty":"Empty","overwrite":"Save over {place}?","saved":"Saved.",
  "nothing":"Nothing to save yet.","old_build":"This save is from an older build. It will be brought up to date when it loads.",
  "load_confirm":"Load {place}? Anything since your last save will be lost."},
 "settings_extra":{"coaching":"Coaching lines","coaching_detail":"People and your own thoughts point things out the first time. Off: nobody does."},
 "loading":{"default":"The city is waking.","city":"The streets fill.","region":"The road goes on.","labyrinth":"The door remembers you.","moon":"…","ngplus":"Again."},
 "credits_heading":"Made by",
 "tips":[
  # play tips, said as the world would say them
  "A bell turns every head in the street. Ring one you aren't standing next to.",
  "Thralls hear running. Walk past and they may never look.",
  "Shadows hide a child. Light shows one to everyone.",
  "Some blows you don't meet. Watch for the ones nobody could parry, and leave.",
  "Watch the shoulder. The weapon only follows it.",
  "A ward that shrugs off one power may crack under another.",
  "Priests' wards learn. Hit one the same way twice and it will be ready the third time.",
  "You can save anywhere. The city won't hold it against you.",
  "Die outside the walls and you wake at your last save, with everything you learned.",
  "A Guard who saw you will remember your face for a while. Out of sight, out of mind, eventually.",
  "Work-order boards pay in coin and in names. The Guard reads both.",
  "Locked doors have a pin that sticks. The rest are liars.",
  "Cooked food heals more than raw. Most things do.",
  "Every labyrinth teaches one power. The King's Trials teach you to use the old ones in new ways.",
  "A stuck puzzle can wait. The labyrinth remembers where you left it.",
  "Companions fight better when you tell them where you want them.",
  "Overheard talk ends up in your journal as a lead. Listen to people.",
  "Carts leave the travel posts on the hour.",
  "Rest at a bed or a shrine to pass the night and save.",
  "Your choices move your virtues. Nobody tells you which way. You'll feel it.",
  # world tips
  "The city's Festival marks the night of the Equinox. Nobody has missed one in living memory.",
  "There are two moons. Old folk won't look at the second one for long.",
  "The King's guard is two hands of five fingers. One hand you can see.",
  "The Council Hall runs the city. The Old Castle is where the King lives, they say.",
  "The Rabbit Folk keep to the mountains. They are older than the city, and they remember it.",
  "The edge storm has never let anyone through. Nobody is sure anyone has tried.",
  "Field Grammar is the language the First King used to seal the dark. Its third page was left unfinished.",
  "Powers are rare. Most people who fight carry steel.",
  "The Windborne move camp at noon. Ask them why and they'll tell you noon said so.",
  "Wardens of the Whispering Groves can name every tree by its note.",
  "Seven Kings, seven eras. This one is the Era of Greed.",
  "Every district of the city has its own bell. You'll learn them.",
 ]}
chk(coach["lines"]); chk({k:v for k,v in FE.items() if k not in ("about","source")})
for d in ["text","/mnt/project-files/v9-plan/scripts/text"]:
    os.makedirs(d,exist_ok=True)
    json.dump(coach,open(os.path.join(d,"coaching.json"),"w"),indent=1,ensure_ascii=False)
    json.dump(FE,open(os.path.join(d,"front_end.json"),"w"),indent=1,ensure_ascii=False)
print("coaching",len(C),"tips",len(FE["tips"]))
