# Direction data, part 3 (2026-12-03): the Seventh Gate opening (rb_seventh_*), the Celestial's tier 1 to 2 turn (cel_notice, cel_tear) and the tier 1 fight frame.
# The art thread's storyboards (art/Cutscene_storyboards_v1_OPTION.md) proposed notes for 14 frames. Story thread: CONFIRMED where the note matches canon and the file,
# REPLACED where it needed a change, and every node of each file now has a beat (the board only covered 9 of the 17 nodes of the three Seventh Gate files).
from cutscene_direction_data1 import TALK
SB="art/tools/storyboards/"
SEVENTH_ART=["art/tools/ramiris_slice_environments.html (Festival plaza, Dais, crawl-gap; the child's room is a home interior, no sheet yet)","art/tools/kings_hands.html (the First King is the same figure as his Hands, here Dawnlight from the knee down)","art/tools/moon_prison.html (the cracked moon seen from the gate)",SB+"sb_seventh_gate.html"]
CEL_ART=["art/Final_boss_Celestial_art_v1_OPTION.md (the tone is the design; no face in tier 1, a partly human face comes and goes in tier 2)","art/tools/moon_prison.html","art/tools/celestial_final_fight.html",SB+"sb_celestial_reveal.html"]

TALK["rb_seventh_wake"]=dict(
 title="The Seventh Gate: the child wakes", kind="talk", scene="New Game+ run 7, the opening before the Dais (rb_run_7 hands off here)",
 job="The seventh life starts as small as the first. Warmth and a toy sword, and the player knows what the sword will have to do.",
 length="About 20 s",
 camera_rule="Locked, eye level with a child in bed, no moves except one 3 percent push on the last beat. No cut to a wide of the house.",
 light="Dawn, the only dawn look in the opening: warm cream on the sheets, the room in soft blue shadow. The sword on the chair catches the beam like steel.",
 music=dict(cue="none",step="silence",plan="No score. Breathing, birds and a board creaking are the whole sound. The First King's reed is saved for the gate."),
 art=SEVENTH_ART,cues=[],
 beats={
 "l1":dict(cam="Normal 45 deg, eye level, locked; the bed fills the lower half",light="Dawn through the window, cream on the sheets, the room in soft blue shadow",block="The child lies awake, eyes open and calm",sfx="Slow breathing close to the mic; birds far off",music="none"),
 "l2":dict(cam="Long 35 deg, locked on the chair by the window",light="Dawn beam across the chair; the painted blade catches it like steel",block="Nothing moves",sfx="A board creaks somewhere in the house",music="none"),
 "l2_s2":dict(cam="Hold the long shot; do not cut",light="The beam shifts a hand's width as the sun clears the roof opposite",block="Nothing moves; the line is allowed to land",sfx="The house is quiet; someone downstairs sets a cup on a table",music="none"),
 "l3":dict(cam="Slow push 3 percent over 5 s toward the sword's grip",light="The same beam, now on the grip and the child's hand reaching into frame",block="The hand closes on the grip and lifts the sword a finger's width, then holds",sfx="Wood on wood, a small weight. No music",music="none")})

TALK["rb_seventh_dais"]=dict(
 title="The Seventh Gate: the Dais, one last time", kind="talk", scene="New Game+ run 7, the Dais speech (replaces pro_speech for this run)",
 job="The player may hide one more time, or step into the light. Cassius sees the child, says it kindly, and the night happens anyway.",
 length="About 30 s",
 camera_rule="Same rule as pro_speech: locked inside the crawl-gap at 0.6 m while hiding. If the player walks out the camera stays low and locked on the plaza side. No cut to a wide until the last beat.",
 light="Dusk. The crawl-gap is blue-violet shadow with a thin amber rim, the Dais cloth is King's blue, the grey robes are cool shapes against amber stone, and the second moon is up. The child's toy sword is a pale line at the edge of frame.",
 music=dict(cue="festival_band",step="in-world, then silence, then one sting",plan="The band is muffled through the stage and cuts mid-bar if the player walks out. Nothing plays under the speech (silence rule). `sting_cassius` lands once, on the last 'Not yet'. `festival_attack` enters low on the grates' answer in the last beat and carries on as in the first run."),
 art=SEVENTH_ART,cues=["festival_band","sting_cassius","festival_attack"],
 beats={
 "a":dict(cam="Locked 0.6 m inside the gap, the same frame as the first Dais speech shot",light="Blue-violet gap with a thin amber rim; dusk beyond",block="The toy sword lies at the edge of frame. Nobody is watching the Dais steps",sfx="Festival band, muffled through the stage",music="festival_band (in-world)"),
 "a_s2":dict(cam="Slow pan right 15 deg to the Dais steps, still 0.6 m, locked",light="The lamp row dark down one side; amber on pale paving",block="Guards and robes pass the steps and none looks down",sfx="The band fades down a notch; boots on stone",music="festival_band (in-world)"),
 "hide":dict(cam="Hold on the child's face in the gap, low, 40 deg",light="Blue-violet shadow with the amber rim on the cheek",block="The child pulls the sword in and sits very still",sfx="Breathing, held; the crowd's murmur far away",music="none"),
 "hide_s2":dict(cam="Pull back 10 percent over 4 s to the gap and the steps",light="The amber rim dims as a robe passes the gap",block="Nothing moves. The line is allowed to land",sfx="The band stops mid-bar. A single horn note, low",music="none"),
 "walk":dict(cam="Normal 45 deg from the plaza side, low, locked",light="The child steps into the lamp pool on King's blue cloth; grey robes cool along the balcony above",block="Every grey figure turns its head at once",sfx="The crowd goes very quiet; a cloth rustle runs along the balcony",music="none (silence rule)"),
 "walk_s2":dict(cam="Hold the same frame; do not cut",light="The pool of lamplight stays on the child; the rest of the plaza goes a degree darker",block="The child stands still with the sword down",sfx="Silence. One lamp flame snaps",music="none"),
 "w2":dict(cam="High angle over Cassius's shoulder, 40 deg, looking down at the child",light="Lamp amber on the child; Cassius a cool shape, silver hair the bright note",block="He studies the child for a breath, then speaks to the child alone",sfx="His voice dry and almost kind; no reverb",music="sting_cassius on the last 'Not yet'"),
 "w3":dict(cam="Cut to a wide from the Dais front, 70 deg, raised, locked; the grates in the far paving",light="Cold light climbs out of the grates; the amber lamps stay amber",block="He lifts his hand; the speech goes on without the child and the grates open anyway",sfx="A low iron answer under the paving, once; the speech resumes muffled",music="festival_attack, low, enters on the grates")})

TALK["rb_seventh_gate"]=dict(
 title="The Seventh Gate: the last door", kind="talk", scene="New Game+ run 7, the child at the seventh gate (rb_seventh_sword hands off here)",
 job="The smallest the gate has ever seen. The First King meets the player at the height of his knee and opens the way to the thing that has waited longest.",
 length="About 35 s",
 camera_rule="Locked throughout, no cut. The First King is only ever a faint Dawnlight figure from the knee down, never a face. The gate line never leaves the upper third until the last beat tilts up.",
 light="Black-violet sky, one line of Dawnlight (#FFE296) with a hole in it, and the seven power colours hung round the child at shoulder height. The King is warm against the cold sky.",
 music=dict(cue="celestial_moon",step="silence, reed, tone",plan="The First King's reed enters on the first line as one held note and returns as three open fifths under his voice. The gate opens without a sound; only `celestial_moon`'s faint tone enters on the last line, low, so it reads as the thing behind the gate."),
 art=SEVENTH_ART,cues=["celestial_moon"],
 beats={
 "l1":dict(cam="Normal 45 deg, eye level, locked; the gate line crosses the upper third",light="The gate is a line of Dawnlight with a hole in it; seven power colours hang round the child at shoulder height",block="The child stands still; the seven lights circle once",sfx="A low air tone; the seven lights each hum on their own pitch",music="First King reed, one held note"),
 "l1_s2":dict(cam="Ultra-wide 85 deg, ground level, locked; the gate line rises out of frame",light="Black-violet sky; the line of light is the only bright thing",block="The child is a speck at the base of the line",sfx="Wind only",music="none"),
 "l2":dict(cam="Normal 50 deg, low, locked; the child beside a standing figure of Dawnlight seen only from the knee down",light="The King is a faint Dawnlight shape, never a face; warm against the cold sky",block="The child looks up. The light stoops slightly",sfx="His voice close and dry, a little amused, as in the Pyre cellar",music="First King reed, three open fifths"),
 "l2_s2":dict(cam="Wide 80 deg, raised, locked, tilted up; the gate opens on the cracked moon",light="The line parts; behind it the small gold prison moon, bruised",block="The child walks into the opening with the toy sword low",sfx="The gate opens without a sound; the Celestial tone, faint",music="celestial_moon tone enters")})

TALK["cel_notice"]=dict(
 title="The Celestial: the turn from tier 1 to tier 2", kind="talk", scene="Moon prison, the stair of seven, socket 7 lit with the player on the top step",
 job="Something that was never in the room comes in. The player has been played with; now they are looked at.",
 length="About 22 s",
 camera_rule="The wide from tier 1 holds for the first beat and then pushes in slowly. No cut. The player stays small at the bottom of frame. The Celestial never speaks in these lines.",
 light="All seven sockets burn on the stair; the light bands of tier 1 are gone. A Shadow-violet ripple (#6A3A8A) runs down from the dark above into the body. The window onto the dead planet stays behind.",
 music=dict(cue="celestial_moon",step="drop to silence, swell, one tone",plan="Every hum and the tier 1 tone cut together on the first line. `celestial_moon` rises 6 dB under l2_s2 and l2_s3 as a pressure swell, then holds. Nothing plays on the last line. Tier 2's music enters on `cel_tear`."),
 art=CEL_ART,cues=["celestial_moon"],
 beats={
 "l1":dict(cam="Same wide as tier 1, held; the player on the top step",light="All seven sockets burn; the bands of light are gone",block="Limbs drop and hang. Nothing moves for two seconds",sfx="Every hum cuts at once. Silence",music="none"),
 "l2":dict(cam="Hold; begin a push of 3 percent over 5 s",light="The room dims a degree, the window brighter by contrast",block="Nothing moves; the player does not breathe",sfx="Silence, then the sound of the room itself, a distant drip",music="none"),
 "l2_s2":dict(cam="Continue the push, normal 50 deg",light="A ripple of Shadow-violet runs down from the dark above into the body",block="The body fills from the top down like water rising in a glass",sfx="A deep pressure swell, felt more than heard",music="celestial_moon tone rises 6 dB"),
 "l2_s3":dict(cam="Hold at normal 50 deg",light="The violet settles to a steady glow in the chest and head",block="The body's hands lift an inch, like a hand coming out of water",sfx="The swell crests and holds; one breath in the room",music="celestial_moon tone, held"),
 "l3":dict(cam="Long 35 deg, eye level, locked, on the row of eyes; the player small at the bottom of frame",light="The row of pale eyes opens, left to right; a partly human face comes and goes in the middle",block="Tier 2, inhabited. It looks straight at the player for the first time",sfx="Seven soft clicks as the eyes open; then nothing",music="none until the first word")})

TALK["cel_tear"]=dict(
 title="The Celestial: the tear and the stopped sky", kind="talk", scene="Moon prison, tier 2 start, after cel_notice",
 job="The first word, the room torn like paper, and the proof that time has stopped for everyone except the player.",
 length="About 25 s",
 camera_rule="Wide to start, then the camera stays level with the player as the seam opens. In the last two beats it pans slowly across the frozen companions at the player's eye height, and the player is the only thing that moves in frame.",
 light="Behind the tear, the stopped sky over the city: grey-blue, rain hanging in strings of glass. The companions are lit from the sky side, pale and still. The room's own light stays Shadow-violet and cold.",
 music=dict(cue="celestial_moon",step="tier 2 enters on the tear",plan="Tier 2's music enters on the tear, a choir of swallowed voices under the paper sound. It drops to the Celestial tone alone for the stopped-sky beats, and only the player's breath is added on the last line."),
 art=CEL_ART,cues=["celestial_moon","celestial_sky"],
 beats={
 "l1":dict(cam="Tight long 30 deg on the face, eye level, locked",light="The face is half human, half the row of eyes; violet from below",block="The mouth moves a half second after the voice",sfx="A choir of swallowed voices, slow and monotone, saying the words in unison",music="none until the tear"),
 "l2":dict(cam="Wide 75 deg; the room splits down a ragged seam",light="Behind the tear, grey-blue; the seam edges glow pale",block="It tears the room like a page; time stops for everyone but the player",sfx="The tear sounds like paper, very large and very slow",music="Tier 2 music enters on the tear"),
 "l2_s2":dict(cam="Slow push through the seam to the stopped sky over the city",light="Grey-blue sky, no wind; the city lamps small and amber far below",block="Nothing moves in the sky",sfx="The choir drops out; only the Celestial tone, faint",music="celestial_moon tone alone"),
 "l2_s3":dict(cam="Pan across the frozen companions at eye height, 45 deg, ending on the player's hand",light="Rain hangs in strings of glass; the companions are lit pale from the sky side",block="Each companion is mid-word and mid-step. The player's hand moves; nothing else does",sfx="Only the player's breath. A drop of glass rain ticks once against a sword",music="none")})

# A fight frame with no talk file: the board's frame 4 of the Celestial reveal.
FIGHTS={"celestial_tier1":dict(
 title="The Celestial: tier 1, the puppet", kind="fight", scene="Moon prison, the stair of seven, tier 1 (celestial.json tier 1)",
 job="The body moves like a marionette with nobody inside and plays its games. It is never fighting, only playing.",
 camera_rule="Wide 70 deg, raised, locked: the giant window behind, the stair of seven in front. The camera never gives the body a face.",
 light="The window shows the dead planet: black sludge and one green zone. Light bands cross the room in the sweep game, always a hum before each band.",
 sfx="The sweep: a rising hum before each band. It never speaks in tier 1.",
 music=dict(cue="celestial_moon",step="low tone",plan="`celestial_moon` tone, low and steady. No battle score in tier 1; the music enters with the tier 2 turn."),
 art=CEL_ART,cues=["celestial_moon"],
 notes="Tier 1 is a puppet: no eyes, no voice, no aim at the player. The torn-paper and stopped-sky beats belong to tier 2 (cel_tear).")}
