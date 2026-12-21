# Direction data, part 2: every other cutscene file. Shots are tuples (light, block, sfx[, music]); counts are checked against the JSON.
from cutscene_direction_data1 import CS_DIR
def D(id,job,light,cue,step,plan,art,cues,shots):
    CS_DIR[id]=dict(job=job,light=light,music=dict(cue=cue,step=step,plan=plan),art=art,cues=cues,
                    shots=[dict(light=s[0],block=s[1],sfx=s[2],**({"music":s[3]} if len(s)>3 else {})) for s in shots])
ENV="art/tools/ramiris_slice_environments.html"; POR="art/tools/dialogue_portraits.html"; CAST="art/tools/cast_lineup.html"; CPOR="art/tools/companion_portraits.html"

D("cs_p_cascade","The attack begins. Fast, clean and quiet: kills read as flash and fall, never as gore.",
 "Dusk going blue. The lit lamps stay amber; the grates throw cold light upward. Kills are a pale flash, then a body falling in silhouette.",
 "festival_attack","linear 1:30","`festival_attack` runs through the whole sequence and into the escape; the Cassius motif sits on the horn and the strings stay out of it. The horn's third note is held under the crowd's scream. No music during the three kills.",
 [ENV,"art/tools/slice_cast.html (Thrall)",POR+" (Cassius neutral)","art/tools/lumen_ring_crowds.html"],["festival_attack","sting_cassius"],[
 ("Amber lamps, sky blue; the herald small on the Dais","Crowd frozen mid-turn toward the horn","Three horn notes, each lower than the last; the third is held. `story_card` plays on the caption","festival_attack in on note one"),
 ("Grate bars lit from below in cold grey","Grates lift one by one along the west spoke; Thralls rise out of the dark","Iron on stone; a low growl; no gore sounds"),
 ("Cassius on the Dais, lit by the last amber, scarlet pupils a faint warm point","He descends one step and speaks to the crowd, courteous, eye contact with no one","His line is dry and unraised; the crowd noise ducks 8 dB under it","sting_cassius, four notes a tritone apart on bells"),
 ("Guard A in profile, a flash of pale light from outside frame","Guard A falls without a sound; the helm rolls out of frame","One soft flash tone and a drop of weight. No wound sounds"),
 ("Guard B same angle mirrored; the flash a little brighter","Falls the same way, a half-beat faster","Flash tone a semitone lower. Nothing else"),
 ("Guard C front-on; the flash is behind the camera and lights only Guard C's face","Guard C reaches for a sword that is already on the floor","Flash, fall, then three heartbeats of near-silence"),
 ("High wide: light folds around Cassius, a ring of cool light that closes on itself","He steps once and is gone; the crowd turns as one","A single scream, then many; the fold has no sound at all (his teleport is the only canon teleport)")])

D("cs_p_citadel_stair","A monster's bite and a stranger's kindness. The child's pain is shown by the camera staying low; the wound is never shown.",
 "Dusk blue at the stair, amber from lamps above; Wade is a grey shape in filed-down Guard plate, cool, no heraldry.",
 "festival_attack","tail then silence","`festival_attack` tails off into a held low string when the hunter lands; from the knight's arrival there is no score, only a low cello drone that stops when he leaves (Wade's cue: a drone, never a tune).",
 [ENV,"art/tools/cast_lineup.html (Wade: brown hair, blue eyes, grey Cult tabard in later acts; here filed-off Guard plate)",CPOR+" (Wade, gesture romance faces)",POR+" (Katrina: afraid, then neutral)"],["festival_attack","army_wade"],[
 ("Stair lit amber at the top, hunter a black shape on the rail","Hunter vaults the rail; Katrina steps in front of the child","A claw scrape on iron and a hunter's laugh cut short"),
 ("Child's-eye height; the forearm lit by a lamp, shadow blue-violet","The bite lands; the camera stays on the child's face and shoulder, never the wound","A sharp breath. A glassy hum so faint it could be the lamp (the wound glows faintly, no blood)"),
 ("Plate catches the last amber; no crest, no colour","The knight takes the stair three steps at a time, sword already out","Plate on stone; his breath is steady and loud in the quiet","Cello drone begins (Wade)"),
 ("Cool side light; the hunter reflected in the plate","Wade's blade is in the hunter before the camera finds it; the hunter falls away dust-white","One clean hit, one fall. No wet sound. The drone holds"),
 ("Low, close, warm key from the lamp above; Wade's hand on the child's forearm","He kneels and presses the wound closed with both hands, two beats longer than needed","Everything drops out except the cello drone and the child's breathing"),
 ("Plate catches the lamp, face in helm shadow","He stands, turns, goes down the stair without a word","Footsteps going down, fading. The drone stops with his last step","Drone ends"),
 ("Katrina at close-up, amber from beside, eyes wet","She watches him go and says his name, uncertainly","'...Wade?' in a small, flat voice with no echo; room tone only")])

D("cs_1_time_skip","Years pass in four lines. The warmth of a household is the point; the cost is quiet.",
 "Winter dusk, the Ring's lamps relit cell by cell. Amber lamp pools in snow-blue shadow; the household's windows warmer than the street.",
 "lucendra","step 1 to 2","`lucendra` (Home, warmth) comes in softly on the first lamp and stays at town level; the festival band motif returns once, as a single fiddle phrase in shot 2, because the city has begun to be a city again. No Cassius motif here.",
 [ENV,POR+" (Brin Calder, the household)","art/tools/lucendra_landmarks.html"],["lucendra"],[
 ("Blue winter dusk, lamps relit one cell at a time in amber, snow-blue shadows","Child small in the plaza, a lamp-tender lighting the row behind","Footsteps in snow, a taper's tick; `story_card` plays on the caption","lucendra in, soft, one flute line"),
 ("Warm window light on faces, a table with bowls","The household asks no questions: someone passes a bowl without a word","Cutlery, a stove, low voices that stop and start"),
 ("Evening, lamp row in amber, two figures sharing a ledge","Friends laugh; rivals pass close without speaking","Laughter, then the same pair, one cold nod","fiddle phrase from the festival tune, once"),
 ("Teen in lamplight, a hint of the observatory ridge behind","The teen looks down the lamp row, the same streets, and walks on","Quiet room tone; the flute line resolves a step flat")])

D("cs_1_awakening","A stone says yes. The power arrives as a hand and there is no explosion; the temple keeper's apology is the emotional beat.",
 "Temple interior in amber, a column of dusk through a high window onto the stone. Flame in the Hand's lantern is the only saturated colour (Pyre orange).",
 "region_verdant_crowns","step 0","No score until the Hand appears. Then a single low flame breath (wanted cue) and the First King motif on reed, three notes of Dawnlight's fifths. Silence returns for the keeper's last line.",
 [ENV,"art/tools/kings_hands.html (a man's hand holding a flame)",POR+" (Temple keeper: afraid, kindly)","art/tools/lucendra_landmarks.html (Aetherium Observatory)"],["motif_pyre","sting_level"],[
 ("Soft amber, dust in the dusk beam; the teen's face in half light","Keeper stands apart, hands folded; the teen steps toward the stone","Room tone, stone-cold air, footsteps; the keeper's line quiet and ordinary"),
 ("Extreme close: palm on the stone, the stone warm; faint orange under the skin","The hand rests; nothing visible, then a tremor","A single low breath, like a lamp catching","motif_pyre one note, held"),
 ("The Hand's flame, steady orange, lighting a sleeve of pale cloth only","A man's hand holds a flame and points west, shaking","Flame breath; reed note (First King), then silence","First King reed, three open fifths"),
 ("Cool dusk over the ridge, observatory a small dark mass, one amber window","Nothing moves; wind in the grass","Wind only, far off a bell"),
 ("Keeper in soft amber, eyes red-rimmed","He lowers his head and says it kindly, as to a child","His line carries; the temple's reverb is allowed one second of tail")])

D("cs_1_pyre_gate","A door shaped like a kind thing opens warm. The place feels like it grew here.",
 "Cold iron door #3a3634 with rust bands, warm amber from inside; behind it, pitch-dark cave with Pyre-orange channel lines.",
 "motif_pyre","step 0 to 3","No music in the room outside. When the door opens the Pyre motif enters as slow rising fourths in low brass, one line only. Labyrinth rule: silent until the Trial or boss, so the cue fades after shot 2.",
 [ENV,"art/Labyrinth_doors_and_cast_concepts_v1_OPTION.md","art/tools/labyrinth_gates.html"],["motif_pyre","sting_labyrinth_door"],[
 ("Cold grey iron against amber; a thin warm line appears at the seam","The teen stands at arm's length, hand not yet on the door","Iron groans slowly and gives; a puff of warm air; `sting_labyrinth_door` (Pyre motif, slow)","sting_labyrinth_door"),
 ("Dolly-in tracking through the door, buried dusk sky visible far above; pitch channels glowing orange along the floor","Root tunnels fan out; nothing moves","Wind from inside, low and warm; a distant drip","motif_pyre fades under"),
 ("The teen in profile, amber on one side, blue-violet on the other","A slow breath, then a first step across the sill","Footstep on stone, then silence","none")])

D("cs_1_second_cascade","The same horror, bigger, and now the household is beside you. Warmth against the dark.",
 "Dusk blue again, the plaza lit by the household's lamps. Grates throw cold light upward; Wade's wolves are grey on grey.",
 "festival_attack","1:30 as needed","`festival_attack` returns with the grates and a bigger orchestration of the same four-note figure; it drops to a single sustained string when the household steps up (shot 3), then the fight lifts to step 5.",
 [ENV,"art/tools/slice_cast.html (Thrall, Warden, Handler)","art/tools/lumen_ring_crowds.html"],["festival_attack","sting_spotted"],[
 ("High wide: grates lifting along every spoke","Crowd already moving to the doors; fewer stay than last time","Many iron slabs lifting at once; the low answer from below returns","festival_attack in"),
 ("Cold light from below; the Warden's wolves in a quiet line","A Warden walks the pack forward as a shepherd would","Pack breathing, claws on stone; no growls, no voice"),
 ("Amber lamp pools around the household, who carry kitchen blades and lamps","Household members step up beside you, some of them, the ones the Compass brought","One warm clarinet line under the strings; stand-up steps in unison","strings hold, one voice"),
 ("Mid shot of the teen at the front, breath in the cold","A glance at the household, then the grates","The strings step up to step 5 on the teen's first step","step 5 combat")])

D("cs_2_open_map","The first time the world is bigger than the city and death keeps its shape. Wonder, then a chill.",
 "Open light, wide sky at dusk, grass gold-green; the edge storm a pale wall at the horizon. White stone figures are pale cream under the sun, shadows soft violet.",
 "region_east_farms","step 0 to 1","The score stays out for the first view: wind and grass only. On the white-stone travellers there is no music at all; the `calcify` sound plays once as a memory (the crackle then four seconds of wind). The region tune returns, distant, when the camera is back on the player.",
 ["art/tools/world_regions.html","art/Region_concepts_Azure_Veil_Crowns_v1_OPTION.md","art/World_regions_and_edges_v1_OPTION.md"],["region_east_farms","sting_calcify"],[
 ("Wide gold-green grass under dusk, the pale wall of the edge storm on the horizon","The road runs out to the grass; nothing moves","Wind and grass, a bird, then nothing"),
 ("Three white figures on the road, cool cream, soft violet shadows","Travellers mid-stride, frozen; one with a hand on a friend's shoulder","Wind only; the calcify crackle once, very quiet","sting_calcify tail"),
 ("Player in quiet amber rim light, grass moving behind","A held look at the road; a breath out","Wind drops; distant tune returns","region_east_farms, distant")])

D("cs_2_spine_gate","The Cult brings a flock; the Guard holds a gate; a shepherd is warm and horrible. The gate is held by a man's promise.",
 "Dusk-blue plain, the Spine gate in amber, beasts a long dark line. Radomir Kessel is lit by his own lantern: warm, gentle, wrong.",
 "hunt_horns","step 3 to 4","`hunt_horns` begins as a low drone under the shepherd's line; his scene has no melody (he sings a work-song under the beasts' breath). Horns arrive only when Aldric speaks and the fight lifts.",
 [ENV,"art/tools/keepers_priests.html (Radomir Kessel)",POR+" (Aldric)","art/tools/hybrids.html"],["hunt_horns"],[
 ("High wide, blue plain with a line of dark beasts and one gate of amber","Guards on the wall, a few on the road; the line of beasts does not hurry","Breath of many animals; a gate chain; no music","none"),
 ("Dusk key from the left; a big man in grey walks behind, scratching a hunter's head","Radomir passes among the beasts like a farmer in a field","A low work-song hummed off-key; a leather-and-metal crunch","none"),
 ("His lantern lights his face from below, kind eyes","He speaks gently to the beasts and to the wall","The line is warm and slow; one beast sighs back","hunt_horns drone in"),
 ("Aldric on the wall, amber on gold braid, grey in the hair","He holds the door; a hand on the gate bar","His line is level; the gate chain tightens","none"),
 ("Wide from behind the gate, beasts coming into the lamp pools","The line begins to run; guards draw","Horns, then the pack's first roar","hunt_horns step 4")])

D("cs_3_bell","The city's oldest decision, in a quiet room with a lever. Weight over spectacle.",
 "High tower room in late dusk, amber lamp low, the city's lamps below like a sea of orange pins. Brass catches warm light, never white.",
 "lucendra","step 0 to 1","Silence until the lever shot, then a single bell tone (the Citadel bell, in-world). The Lucendra motif enters only after the player acts.",
 ["art/Dawnlight_keeper_kings_hands_Lucendra_landmarks_art_v1_OPTION.md (Citadel)","art/tools/citadel_options.html",POR+" (Aldric: neutral)"],["lucendra"],[
 ("Wide from far below: the tower against a blue-violet sky, one amber window high up","Nothing moves; a bird passes","Wind high up; far-off city murmur"),
 ("Close on a brass lever, two stops, amber on the brass","The lever waits; the player's hand shown as shadow at the edge","Mechanism tick, a loose gear settling"),
 ("Aldric half in amber, half in blue","He leans on a rail and says it plainly","His line is calm; the city's murmur rises one notch below the window")])

D("cs_3_warrenkin_gate","Welcome, with a test. A hidden people watch from every crack.",
 "Cold blue snow-light; a child-sized door in grey rock, a thin amber line from inside. Long ears as silhouettes against pale stone, still.",
 "region_frostshatter_peaks","step 0 to 1","Wind only on the climb. When the elder speaks, a reed flute enters (Rabbit Folk colour), kindly and exact; no strings.",
 ["art/tools/rabbit_folk_warren.html","art/Keepers_priests_rabbit_folk_art_v1_OPTION.md",POR+" (Irena: neutral, one ear folded)"],["region_frostshatter_peaks"],[
 ("Wide, snow-blue, a door no taller than a child in a rock face","The player alone, small in the snow","Wind and the creak of rope; no score"),
 ("Dusk blue with amber pinpoints inside gaps; ears as dark shapes","Faces at every gap, all still","Wind drops; a single reed note from somewhere above","reed flute, one note"),
 ("The elder at eye level, amber from the door behind","The elder looks the player over, one ear tilting","Her line is level and exact; no echo","reed flute holds")])

D("cs_4_counter_starts","The ritual begins in the dark and a woman far above hears it. A cold, procedural cruelty.",
 "Deep core: old thin light, grey-green; the Cult's ranks are cool grey robes in tiers, candles amber-small. Cassius is the only warm point (scarlet pupils).",
 "cult_choir","step 3","`cult_choir` (the out-of-tune Cult choir with backwards bells) starts on the word 'Begin' and holds as the ranks answer. It cuts hard on shot 4 when the Listener lifts her head (a single held quiet).",
 ["art/tools/tomb_moon_priests.html","art/tools/cast_lineup.html (Cassius)","art/Final_boss_Celestial_art_v1_OPTION.md"],["cult_choir","sting_cassius"],[
 ("Wide vertical shot down into the core, tiers of grey robes receding","Ranks stand; Cassius at the centre of the lowest tier","Candle flames; a long wooden creak; nothing else","none"),
 ("Cassius at eye level, one candle's amber on silver hair","He speaks to the ranks, courteous, unhurried","His line is quiet; the room echoes it a half-second late","sting_cassius on the last word"),
 ("Whole wide of the ranks, cool grey","Ranks answer together, bowing once","'Begun.' in unison, flat; backwards bells on the end","cult_choir in"),
 ("Warrenrow at dusk, amber windows, a lone woman at a window","The Listener lifts her head as if called","The choir drops out mid-note; a high room tone, then a single thread of the old song","cult_choir out")])

D("cs_4_late_key","A hand with no face offers a key. Every door you closed opens once more.",
 "A labyrinth room, relit; the First King's hand is pale gold with no face; the key is a warm fleck. Dusk light on stone.",
 "motif_dawnlight","step 0 to 1","No score at first. The Dawnlight motif (open fifths on solo horn) enters under the key shot and resolves on the last shot.",
 ["art/tools/kings_hands.html","art/tools/labyrinth_interiors.html"],["motif_dawnlight"],[
 ("Soft amber, the room relit lamp by lamp","The player enters through a door that is already open","Footsteps, a lamp lit, then silence"),
 ("The hand is lit gold from within; background in blue shadow","It holds out a key and says nothing","A single horn note, very quiet","motif_dawnlight in"),
 ("Wide: doors across the labyrinth opening one by one in a ripple of amber","Every door you closed opens; the player stands at the centre","A chain of soft latches; the horn resolves","motif_dawnlight resolves")])

D("cs_5_accounts","The city counts. The scene works because nobody performs.",
 "Dawn grey over the Ring, lamps going out one by one; faces in soft cool light. Warm amber only on those holding lamps.",
 "lucendra_broken","step 1 to 0","`lucendra_broken` plays at a low level under shot 1 and fades before names are read; the names have no music. The last line is spoken over silence.",
 [ENV,"art/tools/lumen_ring_crowds.html",POR+" (household parent)"],["lucendra_broken"],[
 ("Wide high of the Ring at dawn, cool grey, lamps dying in sequence","The crowd gathers slowly around a reader on the Dais","Footsteps, a tin cup, a cough; broken tune very faint","lucendra_broken, low"),
 ("Tracking shot over faces, soft, each face lit by a hand-held lamp","A woman nods at a name; a man closes his eyes","The names are read by an ordinary voice, no music, no echo","music out"),
 ("The player at the edge of the crowd, small, dawn light","They listen to the account of what they did; the moon visible, pale","Silence; one bird; the moon's tone is absent: it is quiet on purpose")])

D("cs_5_tomb","A waiting figure in a desert of light. The King kept the best for last.",
 "A desert under a slow sun: Dawnlight gold and white, shadows soft violet, the sun below clipping. The Echo is a figure of pale light.",
 "region_kings_tomb","step 0","The King's cue: Dawnlight's fifths under a slow processional march on low strings and reed, only as ambience. No Cassius motif, no Celestial tone. The echo's presence is marked by one horn note.",
 ["art/tools/labyrinth_interiors_2.html (Dawnlight)","art/tools/kings_hands.html","art/Tomb_moon_approach_priests_art_v1_OPTION.md"],["region_kings_tomb","motif_dawnlight"],[
 ("Wide, gold sand under a low sun, long violet shadows","The player at a stairhead, small","Wind over sand; a low processional drone","region_kings_tomb in"),
 ("Long lens: a figure of pale light at the tomb mouth, shimmering","The Echo waits, one hand open","A single horn note, held; the march steps once","motif_dawnlight, one note"),
 ("Player, warm gold rim, violet shadow","A step forward","Footsteps in sand; march resolves quietly")])

D("cs_5_door","The last door: Cassius has had time to think of what to say. Courtesy as menace.",
 "Core light, old and thin, grey-green with candle-amber; Cassius lit by his own candle, scarlet pupils warm; the priests who lived kneel in grey with their faces lowered.",
 "cult_choir","step 3 to 5","The choir drops to a single sustained note on the first shot, bells rung backwards under his line. On the player's shot the strings begin; the fight cue takes over when the first blow lands.",
 ["art/tools/tomb_moon_priests.html","art/tools/keepers_priests.html (priests)",POR+" (Cassius neutral)"],["cult_choir","sting_cassius"],[
 ("Wide from the door, grey-green core light, amber candles","The core, tiered, lit low","A drip, a candle crackle","cult_choir sustained note"),
 ("Cool shadow; faces lowered, amber on hair","The surviving priests kneel; some visibly shake","Soft breath and cloth, no words","none"),
 ("Cassius close, candle amber under the chin, scarlet pupils warm","He smiles a little; he speaks to the player as to a guest","His line is quiet and clear; bells struck backwards under","sting_cassius"),
 ("The player in profile, a held beat","The player draws, or doesn't","A single breath; the choir shifts up a half-step","step 5 when action begins")])

D("cs_5_moon_gate","A gate that waited nine hundred years for one word of light. The whole film's resolve in a held note.",
 "A line of light with a hole in it; Dawnlight gold-white, the hole filling with a clean cream light, never clipped. Behind it, the black-violet of the sky.",
 "motif_dawnlight","step 0","A single held horn note as the line closes (wanted cue); the choir chord arrives only on 'Then it opens.' Nothing else plays.",
 ["art/tools/moon_prison.html","art/tools/labyrinth_gates.html"],["motif_dawnlight","celestial_moon"],[
 ("Soft dusk, the gate a faint line in the air","A hole in the line; a figure approaches","Wind; the line hums at very low volume"),
 ("Close on the hole: Dawnlight fills it slowly","The line closes with a clean seam","One held horn note, a single open fifth","motif_dawnlight, held note"),
 ("Wide pull-back; the gate opens, a black sky behind it","Light stops, then widens","The note ends; a deep exhale of air; the Celestial's tone appears faint","choir chord, then celestial_moon tone")])

D("cs_5_celestial","The prison seen from inside. The thing in it does not notice you yet, which is the horror.",
 "Black-violet sky, cold white moonlight with bruise-purple shadows. The chained shape is scale only, never a face. No warm light except the player's own.",
 "celestial_moon","steps 0, 3","One high cold sine-like tone, growing very slowly, for all three shots (the Celestial's cue is no tune). No other music.",
 ["art/Moon_prison_concept_v2_OPTION.md","art/tools/moon_prison.html","art/Final_boss_Celestial_art_v1_OPTION.md"],["celestial_moon","sting_celestial"],[
 ("Ultra wide inside the hollow, the vast shape at the far edge of the light","The player is a speck on a ledge","The tone alone; a distant chain's slow creak","celestial_moon tone in"),
 ("Long lens, the shape's flank filling the frame, never a face","It does not look at you","The tone rises 3 dB; a deep sub-bass felt in the chest and barely heard"),
 ("Player in amber rim from their own lamp","A small step forward","A breath; the tone holds, unchanged","none")])

# ---------- Endings and epilogue ----------
D("cs_end_ascension","The release. Warmth turning to light, then a world returning.",
 "Stopped sky: every healing light you ever used turns the same way, warm gold, never white. Ramiris's light is a soft cream; the second moon's faint gold going clear.",
 "lucendra_whole","3:00 linear","`lucendra_whole` begins on shot 1 (the lights turning) and plays through; Ramiris's motif (the Lucendra theme inverted and slowed on a solo voice) enters on the hand-over; the Dawnlight choir chord arrives at the Celestial's end.",
 ["art/tools/seven_endings.html (Ascension)","art/tools/remiris_light_body.html","art/Rebirth_endings_Remiris_art_v1_OPTION.md"],["lucendra_whole","sting_end_ascension"],[
 ("Wide, a stopped sky in soft gold as many lights turn together","Every light you used in the game turns the same way at once","A high drift of strings; the sound of lamps being lit across a city","lucendra_whole in"),
 ("Medium two-shot: player and a woman made of light, cream and gold","Light takes a shape you know; hands overlap","A single solo voice (Ramiris motif) under; breath, no words","Ramiris solo voice"),
 ("Ultra wide, the Celestial a dark vast shape","It comes apart like wet paper; there is no scream","The choir chord lands; `story_card` plays on the caption","Dawnlight choir"),
 ("Wide, the window; time restarts, the second moon goes clear","Light returns to the world; people look up","Wind, a rooster; the strings find home","lucendra_whole resolves"),
 ("Very wide, one moon over green, a little wider","Nothing moves","Silence; a single glockenspiel note","fade")])
D("cs_end_saiya","A loss with grace. A girl takes the lamp and keeps someone.",
 "Stair of seven, steps lit in Aqua blue-gold; each lit step going dark behind her. Silver circlet and white hair catch the blue.",
 "lucendra_whole_aqua","3:00 linear","`lucendra_whole_aqua`: Aqua's rocking 6/8 lullaby on clarinet and harp, one step slower than the original. It thins to the clarinet alone as she climbs, and the pin shot is silent.",
 ["art/tools/companion_portraits.html (Saiya revealed: white hair down, silver circlet, Aqua-blue dress)","art/tools/seven_endings.html (Saiya's Ascension)"],["lucendra_whole_aqua","sting_end_saiyas_ascension"],[
 ("Medium two-shot, blue-gold rim on her face","She takes the lamp and does not look back","Cloth, a lamp handle; no words (her line is separate)","lucendra_whole_aqua in, clarinet"),
 ("High wide up the stair","Each lit step goes dark behind her as she climbs","A step; the lullaby thins to clarinet only","clarinet alone"),
 ("Black frame, 1.5 s, the player's blink","Nothing; the cut is the blink","Silence"),
 ("Close on a crescent pin on the top step, warm","Nothing moves","A faint warm hum; a single clarinet note","clarinet note"),
 ("Wide: the sky's long tear and a new scar on the Reach; the second moon fades","Light settles","The lullaby returns whole for one bar and ends","lucendra_whole_aqua resolves")])
D("cs_end_watch","The Watch: a vigil taken up with open hands.",
 "Window room, cold white with violet shadow; the light leaves the player's hands one colour at a time, ending in plain amber.",
 "lucendra_watch","2:30 linear","`lucendra_watch` begins quiet, a vigil; the First King's march walks under it. No resolve on the last chord: unresolved by design.",
 ["art/tools/seven_endings.html (The Watch)"],["lucendra_watch","sting_end_the_watch"],[
 ("Close on hands on stone, colours leaving one by one","Palms flat","Seven soft notes, one per colour, each dropping out","lucendra_watch in"),
 ("Medium, cool white","The last light goes; the stone stays warm","A breath; the march steps once"),
 ("Wide through the window: a white line closes the planet's sky","Nothing moves","The line's closing is a soft latch; the strings hold a suspended chord"),
 ("Medium: the player lifts both hands","Takes them off the stone; it lets them","Silence after the chord; footsteps leave","lucendra_watch ends unresolved")])
D("cs_end_parting","The Parting: a companion stays kneeling while the player steps out.",
 "Ring of light, soft cream; the vessel's own colour on their hands. Everyone else in blue-violet.",
 "lucendra_parting","2:30 linear","`lucendra_parting` thins to one line as the player steps out. The companion's own motif plays once on their words.",
 ["art/tools/seven_endings.html (The Parting)","art/tools/companion_portraits.html"],["lucendra_parting","sting_end_the_parting"],[
 ("Medium on the kneeling companion, cream ring","They set both hands on the stone","Stone and breath; the companion's motif on one instrument"),
 ("Close, cream key","They speak (a5_vessel line)","Their line is soft; the music waits"),
 ("Medium from the side","The player steps out of the ring and does not look back","A single step; the music thins to one line"),
 ("Wide: a white seam closes on the second moon","Still kneeling when the seam is done; then they rise, smaller","The seam's latch; the line ends on a single note","lucendra_parting ends")])
D("cs_end_redemption","Mending is slow. Empty hands and a grey seam.",
 "Cold grey, no warm colour; a seam of grey on the moon. The player's hands are bare.",
 "lucendra_redemption","2:30 linear","`lucendra_redemption`: Lucendra broken, then slowly whole. It begins in a minor key and adds one major note per shot.",
 ["art/tools/seven_endings.html (Redemption)"],["lucendra_redemption","sting_end_redemption"],[
 ("Medium on bare hands","The seam opens; the player steps in","A hush; one minor note","lucendra_redemption in"),
 ("Close on the face, tears not shown","Every power goes out and every deed with it","Each power's hum leaves in turn"),
 ("Wide: a grey seam closes the second moon","Nothing moves","The seam's latch; one major note","one major note"),
 ("Medium from behind, the player walks back out; colder","A breath","Footsteps, cold wind; the theme finishes whole")])
D("cs_end_iron","The Iron Seal: order that works exactly as promised.",
 "Cold blue-white, iron ring dark with a hot orange seam; the second moon goes black.",
 "lucendra_iron","2:00 linear","`lucendra_iron`: Lucendra as a march on snare and whistle. It steps in time through every shot.",
 ["art/tools/seven_endings.html (Iron Seal)"],["lucendra_iron","sting_end_iron_seal"],[
 ("Close on the last token entering the ring","The ring takes it like a mouth","One iron click; the march's first beat","lucendra_iron in"),
 ("Medium: the player, the ring, cool light","The city's people stop at once","A single stop; the march's rests"),
 ("Wide: the second moon goes black","Nothing moves","A low iron toll"),
 ("Medium: the ring cools","The player breathes out","The march ends on its first beat")])
D("cs_end_damnation","Emptiness. The save ends in one light going out.",
 "Dim, desaturated; each district green goes dark in turn; the player's light is the last point.",
 "celestial_tone","1:30 then silence","The Celestial tone alone, no strings, no choir. Silence on the last frame.",
 ["art/tools/seven_endings.html (Damnation)"],["celestial_tone","sting_end_damnation"],[
 ("Wide: the green on the map goes dark district by district","Nothing moves","The tone, rising, a soft clicking"),
 ("Very wide: the moon-dark breaks like a dish","The sky folds","A dull shatter, no wet sound"),
 ("Medium: half the lamps do not return","The player stands, half-lit","Quiet; a single lamp's hum"),
 ("Close: the last light goes out","Nothing moves","Silence; `story_card` plays on the caption")])
D("cs_end_unmaking","The Unmaking: the world goes dark like a page browning, and the player remembers it.",
 "Warm to brown to black: green goes dark from the edge in. The window is the only light.",
 "lucendra_unmade","2:00 linear","PROPOSED cue (brief in story/Music_cue_briefs_Unmaking_FinalKing_Embodiment_v1_OPTION.md): the city tune on a music box loses one thing per shot, plays backwards for two bars on the Ring shot, and ends whole and small. No Celestial tone.",
 ["art/tools/seven_endings.html (The Unmaking)"],["lucendra_unmade","sting_end_the_unmaking"],[
 ("Medium: the glass; the show stops","Nothing moves","The tone drops in pitch a half-step"),
 ("Wide: the green browns inward","Nothing moves","Dry paper sounds, no music"),
 ("Very wide: the Ring, the Spine, paper flags, district by district","Each district goes dark in turn","A distant tune played backwards, very quiet"),
 ("Ultra wide: the room creases like a page","The window folds over the stair","A fold, a breath"),
 ("Medium: the player alone","Eyes open","Silence"),
 ("Close: a pull back to a small body in a bed","The player is small again","`story_card`; a single clear bell")])
D("cs_end_final_king","The seventh life: a small player finishes it. Loss, patience and a grey world slowly green.",
 "Seven sockets burn in seven colours; Dawnlight gold dominates; the black planet greys, then greens at the edges.",
 "lucendra_final","3:00 linear","PROPOSED cue (brief in story/Music_cue_briefs_Unmaking_FinalKing_Embodiment_v1_OPTION.md): the seven motifs enter one by one on the sockets and end on Lucendra whole; the Celestial tone is cut off once and absent after. `sting_end_the_final_king` closes.",
 ["art/tools/seven_endings.html (The Final King)","art/tools/remiris_light_body.html"],["lucendra_final","sting_end_the_final_king"],[
 ("Medium: seven sockets burning in seven colours","The sockets light in turn","Seven motifs, one at a time","each motif on its socket"),
 ("Ultra wide: the Celestial, vast, brief","It does not fight long","A short crash; the tone breaks"),
 ("Close: the player is small this time","A held breath","Quiet; one clarinet note"),
 ("Wide: the second moon comes apart like an eggshell and burns white","Pieces fall and burn","A bright eggshell crack; a choir chord"),
 ("Wide: the black world greys at the edges, then greens","Nothing moves","The strings lift one step per beat"),
 ("Very wide: the edge storm thins to mist and lifts","The Reach comes into sun","Wind, then a rooster"),
 ("Close: the player's face; dawn","A breath out","`sting_end_the_final_king`; Lucendra whole, resolved")])
D("cs_ep_home","The only line Wade speaks. No music; the quiet is the scene.",
 "End-of-day amber, an office with paper stacks; Wade's helm in his hand; plain warm light.",
 "none","silence","No music under Wade's line. A low cello drone, his cue, plays only as he removes the helm and stops on his first word.",
 [CAST,CPOR+" (Wade, Katrina)",POR+" (Katrina)"],["army_wade"],[
 ("Wide from the corner, amber lamp, paper stacks","A long day's end; Katrina at the desk, straightening papers","Paper, a clock; the room's tone","none"),
 ("Medium: Wade at the door, helm in both hands","He takes the helm off","A buckle, a breath; cello drone starts","cello drone in"),
 ("Close on Katrina's hands, stopping","She stops straightening papers","A paper held a moment too long"),
 ("Close on Wade's face; warm side light","He speaks","'I'm home.' No music, drone out on the first word","drone out")])
