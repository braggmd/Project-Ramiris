# Lore appendix: every name, place, term and faction, with its source and status. Writes the Luna-ready note
# Claude/story/Lore_appendix_glossary_v1_OPTION.md and the data file glossary/glossary.json (usable as an in-game codex seed).
# Status: CANON = in Projects/Project Ramiris/canon (read-only); ORIID = Oriid's direct words tagged in Claude notes (12/02) and not yet folded into canon;
# LUNA = Luna's name or wording in Team/Luna; DRAFT = Claude's invention, open to Luna's rewrite.
import json, os
S={"C":"`Projects/Project Ramiris/canon/canon.md`","DL":"`Projects/Project Ramiris/canon/deep-lore.md`","WF3":"`Projects/Project Ramiris/canon/World_Frame_III_locked_2026-11-28.md`",
 "SGC":"`Projects/Project Ramiris/canon/saiya-game-canon-v1.1.md`","CB":"`Claude/story/Character_bible_v1_OPTION.md`","MS":"`Claude/story/Main_story_v1_OPTION.md`",
 "LS":"`Claude/story/Labyrinth_stories_v2_OPTION.md`","LO":"`Claude/story/Labyrinths_and_power_order_v1_OPTION.md`","CE":"`Claude/story/Cult_enemy_bible_v1_OPTION.md`",
 "HL":"`Claude/story/Hybrid_lines_v1_OPTION.md`","EN":"`Claude/story/Endings_v1_OPTION.md`","RF":"`Claude/story/Rabbit_Folk_access_v1_OPTION.md`",
 "GP":"`Claude/story/Guarded_places_v1_OPTION.md`","MP":"`Claude/story/Level_design_moon_prison_v1_OPTION.md`","FB":"`Claude/story/Final_boss_Celestial_v1_OPTION.md`",
 "DS":"`Claude/systems/Districts_and_services_v1_OPTION.md`","SP":"`Claude/systems/Seats_of_power` (memory: ramiris-seats-of-power)","BK":"`Claude/systems/Bosses_and_Keepers_v1_OPTION.md`",
 "CA":"`Claude/story/Companion_arcs_v1_OPTION.md`","FW":"`Claude/story/First_War_and_seal_timeline_v2_OPTION.md`","WA":"`Claude/story/World_after_and_New_Game_plus_v1_OPTION.md`",
 "ES":"`Claude/story/Edge_storm_lore_v1_OPTION.md`","PD":"`Claude/systems/Powers_depth_pass_v1_OPTION.md`","LN":"`Team/Luna/Names_priests_and_age_stages_v2_OPTION.md`"}
G=[]
def g(cat,name,status,src,what,note=None):
    d={"cat":cat,"name":name,"status":status,"source":src,"what":what}
    if note: d["note"]=note
    G.append(d)
# ---------- The world and the cosmos ----------
W="World and cosmos"
g(W,"Tera Nova","CANON","DL","The planet. Most of it is dead; the First King's seal field keeps about a quarter alive")
g(W,"The green (the haven)","ORIID","MS","The one living spot on the dead planet, the whole play zone, seen from the false moon's window [Oriid Direct - 16:15 - 12/02/2026]","The canon quarter-of-the-planet figure and the 'one small green spot' image need one reading; the art makes it small")
g(W,"The Celestial (the Unknown)","CANON","WF3, DL","The being the First King sealed; the Cult of the Unknown worships it. The Unknown and the Celestial are the same being (WF3 item 27)","Oriid 12/02 refines it: a fallen angel who hates humanity, closer to Cthulhu than Lucifer, and (16:23) one higher-dimensional hive-like being corrupted through all seven sins. This replaces WF3's 'essentially Satan' reading")
g(W,"Remiris","CANON","C","The primal field everything runs on. Bend only, nothing created. Called Ramiri in World Frame III","Spelling: canon.md says Remiris, WF3 says Ramiri, Oriid said 'Ramirez' (16:23). Oriid (16:23) makes her a higher-dimensional being who watches over humanity; the Final boss note reads the field and the being as one. Luna to settle the spelling")
g(W,"Ramiris","ORIID","FB","The higher-dimensional being who watches over humanity like an angel and is where the world's healing and magic come from (Oriid 16:23). She steps in at the final stalemate as a body of light shaped like the player's female romance, or a medium-build human of light by default "+"[Oriid Direct - 16:43 - 12/02/2026]","Spelled with an A (Oriid 16:43). Canon names the field Remiris; one spelling to settle")
g(W,"Field Grammar","CANON","C","Literacy of Remiris as nature runs it. 60% repeats the First King's seal; 100% allows ascent. Oriid (card, 12/02): it is the 'total power' meter")
g(W,"The six polarities","CANON","C","Kinetic, Thermal, Electrostatic, Gravitational, Luminous, Resonant: the axes Remiris can be rerouted on","The seven powers map onto them; Aqua is the extra (systems ward codes)")
g(W,"The false moon","ORIID","MS, MP","The second, artificial moon: the Celestial's prison [Oriid Direct - 16:15 - 12/02/2026]. It looks like a real moon, but smaller than the natural moon and slightly yellowish gold [Oriid Direct - 14:50 - 12/03/2026]")
g(W,"The real moon","ORIID","MS","The larger, warm cream moon, cratered, that rises and sets. Both moons hang in every night sky from the Prologue")
g(W,"The edge storm (the White Wall)","ORIID","ES","The storm at the green's edge. Past it lie the ruins of the old war, never visited (Oriid 12/02). Rhen calls it the White Wall (DRAFT)")
g(W,"Dead zones","CANON","DL","Land the Celestial's descent killed; the dome holds them back")
g(W,"The sludge","DRAFT","MS, MP","Black corruption that covers the dead planet and seeps into the prison; the Mender's experiments use it. Aqua cleanses it")
g(W,"Calcification","ORIID","memory: ramiris-death-and-violence","Death outside the city: a flash of light, then the body becomes white stone (Oriid 12/02)")
g(W,"The regressor rule","ORIID","EN","Death never breaks the cycle: the player wakes at the last save. New Game+ reads as the next regression (DRAFT, WA)")
g(W,"Awakening","CANON","C, MS","The Prologue's turn from Observer to wielder; also, per Oriid (15:51 and 16:23, 12/02), the hidden higher state that lets the player meet the Celestial outside time","Two meanings in use; the second waits on Oriid's virtue-meters card")
g(W,"Ascension","CANON","DL, EN","Rerouting one's own frame with complete Field Grammar to unmake the Celestial. The ascender gives up two powers (CANON cost)")
g(W,"The seal","CANON","DL, FW","The First King's binding of the Celestial: his own Remiris burned to pin it. A re-seal needs a willing vessel")
g(W,"Seven sin and virtue pairs","CANON","DL","Wrath/Patience, Envy/Kindness, Lust/Chastity, Gluttony/Temperance, Sloth/Diligence, Greed/Charity, Pride/Humility","Pride/Humility is the First King's own pair [Oriid via card - 16:25 - 12/02/2026]")
# ---------- History ----------
H="History and the Kings"
for nm,era,pair,st,note in [("The First King","Era of Wrath","Wrath / Patience, and his own Pride / Humility","CANON","Sealed the Celestial and built the Pyre, Draw and Dawnlight labyrinths (Oriid 12/02; Pyre confirmed 16:51). Only human: he could not pass his own trial (Oriid 16:23)"),
 ("The Second King","Era of Ash","Envy / Kindness","CANON","Founded Luminis. Built Aqua's labyrinth (DRAFT)"),("The Third King","Era of Lust","Lust / Chastity","CANON","Built Hoarfrost's labyrinth (DRAFT)"),
 ("The Fourth King","Era of Gluttony","Gluttony / Temperance","CANON","His Echo walks the Pyre labyrinth (DRAFT)"),("The Fifth King, the Sloth King","Era of Sloth","Sloth / Diligence","CANON","Built Volt's labyrinth (DRAFT)"),
 ("The Sixth King, today's King","Era of Greed","Greed / Charity","CANON","The player's era. Built Thrum's labyrinth (DRAFT)"),("The Final King","the end of the cycle","all seven virtues","CANON","Never named to the player; whoever confronts the Celestial with every virtue")]:
    g(H,nm,st,"DL, LS",f"{era}. Pair: {pair}. {note}")
g(H,"The First War","ORIID","MS, FW","The war against the Celestial's descent and its army; Cassius has been alive since then (Oriid 12/02)")
g(H,"The army of the Unknown","ORIID","memory: ramiris-story-canon-1202","The First War's army; past lore that became today's Cult (Oriid 12/02)")
g(H,"The Four Horsemen's captains","CANON","DL","Remnant commanders who survived the seal in secret","Not yet placed in the Claude story; the six priests carry the Cult today")
g(H,"Luminis","CANON","DL","The Second King's city, the same city-line as Lucendra")
g(H,"The Charter","DRAFT","RF","The First King's compact with the Rabbit Folk, giving them Warrenrow")
# ---------- The city ----------
P="The city (Lucendra)"
g(P,"Lucendra, the City of Light","CANON","C","The dense vertical city at the centre of the green. Parkour is how people move")
for nm,what in [("Lumen Ring","The festival plaza ring and first build zone"),("Citadel Spine","The Citadel, the jail island and its causeway, and the guard road"),("Crown Terraces","The east plateau of old government houses and the rich plateau"),
 ("Inkward","The school hill: scholars, libraries, the Inkward Sentence"),("Warrenrow","The poor quarter and the digs; Rabbit Folk under the Charter"),("Dustveil","The market and main gate above, the undercity below"),("Veinworks","Industry and the docks")]:
    g(P,nm,"CANON","C, DS",what+" (cell names locked 2026-09-24; zone mapping DRAFT)")
for nm,what in [("Civic heart","The Council Hall and the civic square"),("Parkside","A park district"),("East farms","Farmland inside the walls"),("The Outskirts","The edge of the city by the green"),("Old Castle Town","The town around the Old Castle")]:
    g(P,nm,"DRAFT","DS",what)
g(P,"The Council Hall","ORIID","SP","A large new castle where the city's real business is done (Oriid 12/02)")
g(P,"The Old Castle","ORIID","SP","Publicly the King's house; secretly home to the King's knights, read as the Veiled Flame (Oriid 12/02)")
g(P,"The Citadel","ORIID","[Oriid Direct - 06:57 - 12/02/2026] via canon catch-up A11","A very large castle on a raised hill to the west, a bit over the Lumen Ring. It has a library and every room a city needs to host its events; its front half was never built. The climb from the Ring to the Citadel plays as a cutscene. (Replaces the star-bastion reading, 12/03)")
g(P,"The Gate Ward Office","CANON","CB","Katrina's office on the inner side of the Citadel gatehouse")
g(P,"The Spring Equinox Festival","CANON","C","The Prologue's festival night, attacked by the Cult")
g(P,"The NW temple","DRAFT","LO","The outer face of the First King's tomb, where the Awakening happens")
g(P,"The Listening Well","DRAFT","RF","The Rabbit Folk's meeting place in Warrenrow")
# ---------- Factions ----------
F="Factions"
g(W,"The King's hands","ORIID","FW","The King's guard: ten fingers for two hands. Each is weaker than a priest; three or four fight at priest level (Oriid 17:03, my reading of the strength rule)")
g(W,"Cassius's hand","ORIID","FW","The five priests besides Cassius, his fingers: the Cult's mirror of the King's hands (Oriid 17:03)")
g(W,"The eyes","ORIID","FW","Objects Cassius has imbued with a faint trace of his power. The Unknown sees through them; their holders may not know. Not Horcruxes (Oriid 17:03)")
g(W,"The Summit","DRAFT","FW","The meeting of the world's strongest that Cassius turned into the first offering (Oriid 17:03; the name is mine)")
for nm,st,src,what in [("City Guard","CANON","C","The public guard, commanded by a Triumvirate of three Citadel Heads"),("Order of the Veiled Flame","CANON","C","The elite, secretive royal order; the Cult's yin-yang mirror. Not a starting door"),
 ("Underground Syndicates","CANON","C","The underside; the Infamous door"),("Nobles and the Great Houses","CANON","C","Solari (light and fire crystal), Veyra (gravity and ore), Thalor (water, ice, essences)"),
 ("Scholars","CANON","C","Keepers of fragments and Field Grammar"),("Rabbit Folk","CANON","C","A hybrid people with city districts; the urban branch of the Warrenkin"),
 ("Warrenkin","CANON","C, RF","The wider Rabbit Folk lineage in the Frostshatter Peaks. Made by the First King, permanently (Oriid 12/02)"),
 ("Listeners","DRAFT","RF","Rabbit Folk who hear heartbeats through stone; the Warren's wardens"),
 ("Cult of the Unknown","CANON","C, WF3","Worships the Celestial. Six priest leaders; Wade leads its army"),("Beast Tribes","CANON","C","Four hostile sub-tribes born of Remiris experiments on cryo-animals. No trade, no alliances"),
 ("Windborne Clans","CANON","C","Riders of the Endless Reach, led by Khaness Stormrider"),("Grove Wardens","CANON","C","Keepers of the Whispering Groves under Matron Silverwhisper"),
 ("Verdant Kin","CANON","C","People of the Verdant Veil under Elder Thornwhisper"),("Reefborn","DRAFT","GP","The stilt people of the Azure Shallows"),
 ("The Council","DRAFT","EN","The city's governing body in the Council Hall; a group the Iron Seal can take"),
 ("Five City Factions (codex list)","CANON","C","Lumara Spire, Dustveil Undercity, Coral Throne, Forgeheart Citadel, Haven's Gate. Locked as a data model, nesting unfinished"),
 ("Five Core Factions (codex list)","CANON","C","Iron Spire Collective, Void Cartel, Eternal Flame Enclave, Ashen Reavers, Nexus Accord. Not yet used in the Claude story")]:
    g(F,nm,st,src,what)
# ---------- People ----------
N="People"
for nm,st,src,what in [("Cassius Thorne, the Archon","CANON","WF3 item 25 ('Just archon' [Oriid Direct - 20:25 - 11/30/2026]), CB","Head priest of the Cult and one of its six priests; the other five are his hand, his fingers (Oriid 17:03). A councillor of the colony's world government whose faction misused reality-bending technology; he offered the world's strongest at one meeting, believing it good, and the Celestial wiped the colony out. Turned slowly by the Unknown through contact and the objects he imbues (its eyes). Over 900 years old, kept young by sacrifice; irredeemable. Twists Patience"),
 ("Wade Merrick","CANON","WF3, CB","The Cult's Right Hand: leads its army, holds no priest rank, never speaks. Katrina's former fiancé"),
 ("Katrina Novák","CANON","CB","Guard secretary at the Gate Ward Office. Carries the child to the gate in the Prologue"),
 ("Aldric Rowland Sterling","CANON","CB","Commander of the King's Guard. Fights Wade to a draw at the Festival"),
 ("Saiya","CANON","SGC","Wandering merchant, Cult-made channeler. Gave up Dawn Light and Volt to escape. Long-lived. The natural Ascension candidate"),
 ("Rhen Windmane","CANON","CA","Windborne rider; companion. Favours Volt (surname and details DRAFT)"),
 ("Kaelin Windreed","CANON","CA","From the Whispering Groves; hears the Whisper Shards. Companion (surname DRAFT)"),
 ("Lirael Mossvein","CANON","CA","From the Verdant Veil; keeps the forest. Companion (surname DRAFT)"),
 ("Khaness Stormrider","CANON","C","Leader of the Windborne Clans"),("Matron Silverwhisper","CANON","C","Head of the Grove Wardens"),("Elder Thornwhisper","CANON","C","Elder of the Verdant Kin"),
 ("Brin Calder","LUNA","CB","Household parent, the Guard door"),("Esen Pell","LUNA","CB","Household parent, the clerks' door"),("Rook Vane","LUNA","CB","Household parent, the underside door"),("Tovik Reed","LUNA","CB","Household parent, the night door; the hidden fourth household"),
 ("Elder Irena Havel","LUNA","CB","Elder of the Rabbit Folk in Warrenrow"),("Hesper","LUNA","CB","Named in Luna's set (see Team/Luna)"),
 ("Ysolde Varn, the Almoner","LUNA","LN, CB","Priest; twists Charity. Hunt owner: the City Guard"),("Radomir Kessel, the Shepherd","LUNA","LN, CB","Priest; twists Humility. Hunt owner: the Syndicates"),
 ("Baltasar Ondrák, the Mender","LUNA","LN, CB","Priest; twists Kindness. Hunt owner: the Rabbit Folk"),("Konstantin Ruhl, the Reader","LUNA","LN, CB","Priest; twists Diligence. Hunt owner: the Scholars"),
 ("Mathilde Saur, the Chandler","LUNA","LN, CB","Priest; twists Temperance. Hunt owner: the Great Houses"),  # Ottilie Krenn (the Vestal) removed 12/03 per Luna A1: cut by Oriid 17:07 12/02; kept in git history
 ("Tobin Havel","DRAFT","RF","Irena's grandson; offers the neutral player a way to earn a door"),("Nim","DRAFT","RF","Fringe Rabbit Folk smuggler with hidden ears (renamed from Pell)"),
 ("The hooded child","DRAFT","RF","Rabbit Folk child who teaches the player to keep still at the Festival; Tobin's sister"),
 ("Edda Lorn","DRAFT","LS","The frozen guide spirit in the Ice Dungeon: the one the Third King swore to, left waiting at the bottom. The Rime Bride is the ice's copy of her waiting"),
 ("Hadda Rhenmark","DRAFT","GP","Keeper of the Windborne camp's door (helper: Arlo)"),("Mother Sela","DRAFT","GP","Keeper of the Reefborn stilts (helper: Odo)"),
 ("Ser Mirela Vost","DRAFT","GP","Keeper of the Old Castle's knight halls (helper: Bram)"),("Sergeant Ilse Dorn","DRAFT","GP","Keeper of the Council Hall vaults (helper: Wen)"),
 ("Sorrel","DRAFT","Region questlines","A Grove Warden who tracks the wrong chime")]:
    g(N,nm,st,src,what)
# ---------- Powers and labyrinths ----------
L="Powers, labyrinths and Keepers"
for i,(pw,code,lab,keep,virt,king) in enumerate([("Pyre","Thermal","The Lamp Cellars","The Cinder Warden","Temperance","The First King"),("Hoarfrost","Kinetic","The Ice Dungeon","The Rime Bride","Chastity","The Third King"),
  ("Volt","Electrostatic","Stormheart","The Linesman","Diligence","The Fifth King"),("Aqua","Aqua","The Azure Shallows","The Drowned Mercy","Kindness","The Second King"),
  ("Thrum","Resonant","Ironroot","The Bellwright","Charity","The Sixth King"),("Draw","Gravitational","The Deep Warren","The Last Listener","Humility","The First King"),("Dawnlight","Luminous","The Sunstone Waste","The King's Shadow","Patience","The First King (his tomb)")],1):
    g(L,pw,"ORIID","LO, LS",f"Power {i} in unlock order (Oriid 12/02). Ward code {code}. Labyrinth: {lab} (DRAFT name). Keeper: {keep} (DRAFT). Virtue: {virt}. Built by {king}")
g(L,"The false moon (the eighth labyrinth)","ORIID","MP","The final gate leads into the prison inside the false moon: three halls, Cassius at the door, the window room [Oriid Direct - 16:15 - 12/02/2026]")
g(L,"King's Trial","CANON","LS","A labyrinth's inner trial of character. Oriid (15:51, 12/02): the first visit is the King's Trial; a hidden second visit is the Awakening","Visit order waits on Oriid's lore confirmation")
g(L,"Echo","DRAFT","LS","A King's memory that walks a labyrinth ahead of the player and shows the way")
g(L,"Keeper","DRAFT","BK","The boss at the end of each labyrinth's first pass")
g(L,"Embodiment","CANON","C","Embodied Remiris: a temporary body enhancement. Each power has one; ultimates fire while Embodied (Oriid 12/02)")
g(L,"Ultra embodiment","ORIID","FB","The awakened form for the time-stop fight (Oriid 16:23); its verbs are DRAFT")
g(L,"Sync strike","DRAFT","PD","The blade strike that pays off a power's mark. Player text says 'sync'")
g(L,"Ward","ORIID","BK","A Cult adept's power shield only its answering power breaks. Tier 1 none, tier 2 fixed, tier 3 adapting (Oriid 12/02)")
g(L,"Whisper Shards","CANON","C","Memory crystals of the Whispering Groves; Kaelin hears them whole")
g(L,"Late materials","CANON","C","Aetherium, Veilshard, Teraforge")
# ---------- The Cult's creatures ----------
K="The Cult's creatures"
for nm in ["Pack Hunter","Warden","Hulk","Skirler","Binder"]:
    g(K,nm,"DRAFT","HL",f"One of the five hybrid lines the Cult makes (canon: five hybrid monsters; the line names are Claude's)")
g(K,"Thrall","DRAFT","HL, CE","A human the Cult has bound; the common Cult foe")
# ---------- The regions ----------
R="Regions"
for nm,what in [("Shattered Crowns","Two ranges: the Verdant Crowns (woodland, the Aetherium Observatory) and the Frostshatter Peaks (vast, snow, the Warrenkin)"),("Endless Reach","Great plains of golden grass, Thunderstep weather; the Windborne. Sky Sentinel Grove"),
 ("Whispering Groves","Buffer woodland with Chime Storms; the Grove Wardens. Whispering Shrine"),("Verdant Veil","The twilight forest of moving trees; the Verdant Kin. Ironroot Cathedral"),("Azure Expanse","The sea: the Shallows, the Veils, the Abyssal Graveyard"),
 ("Sunscar Wastes, Twin Mirrors, Green Belt, Veins of the Land, Elder Canopy","Overview-only regions")]:
    g(R,nm,"CANON","C",what)
# ---------- Systems words the story uses ----------
Y="Story systems"
for nm,st,src,what in [("The Heart","ORIID","RF, EN","The private good-evil track read from the major choices (Oriid 12/02). Bands: absolute good, good, neutral, evil, absolute evil. Separate from public fame"),
 ("Status Compass","CANON","C","Public legend on two axes: Known to Unknown, Notorious to Heroic"),("Faction Standing","CANON","C","Mechanical access per faction, -100 to +100"),
 ("Records","DRAFT","MS","Public facts the world remembers about the player's choices"),("Choke Points","CANON","C, WF3","Five unbreakable story actions at the starts and ends of chapters; a death restarts the checkpoint"),
 ("Lockdown","CANON","C","The city after the Festival; first free roam is Lockdown Day 1"),("Overtime","CANON","WF3","Act 4 mode if every priest but Cassius is dead: he gathers souls by mass killing and the player races the hover bike"),
 ("District Price","DRAFT","MS","Act 4: each district is in one of four states, from open to lost (Q37)"),("Soul rest","ORIID","CA","Where a sworn companion's soul goes on death outside the city; the claim brings them back (Oriid 12/02)"),
 ("The oath","DRAFT","CA","A companion's binding vow; after it their soul is tied to the player's"),("Major choices","DRAFT","`Claude/story/Major_choices_v1_OPTION.md`","The numbered choices that write the Heart")]:
    g(Y,nm,st,src,what)
# ---------- The endings ----------
E="Endings and their places"
for nm,st,what in [("The stair of seven","DRAFT","Best: light seven sockets and climb into the Celestial"),("The seal stone","DRAFT","Good or Temp: the First King's white stone; a vessel holds it"),("Cassius's iron ring","DRAFT","Iron Seal (evil run): pay with a group of strong-willed people"),
 ("The tether line","DRAFT","Damnation (evil run): put out the city's districts. The bloody route (Oriid 16:23)"),("The black seam","DRAFT","Redemption (evil run): walk in with empty hands"),
 ("Best, Good, Temp, Iron Seal, Damnation, Redemption","ORIID","The six endings; acts at places, never a menu [Oriid Direct - 15:50 - 12/02/2026]")]:
    g(E,nm,st,"EN, `Claude/scripts/endings/ending_places.json`",what)
STAT={"CANON":"in canon (read-only folder)","ORIID":"Oriid's direct word, not yet in canon","LUNA":"Luna's name or wording","DRAFT":"Claude's draft, open"}
lines=["POSITION Lore appendix v1 (Claude): OPTION, paper only. A glossary of every name, place, term and faction the Ramiris story uses, with its source and how settled it is. For Luna's review. Built by `Claude/scripts/glossary.py`, which also writes `Claude/scripts/glossary/glossary.json` as a seed for the in-game codex. Canon files are read-only and were not edited.","",
 "# Lore appendix: glossary (DRAFT)","","Claude · 2026-12-02. "+str(len(G))+" entries.","","## How to read it","",
 "- **CANON:** in `Projects/Project Ramiris/canon/`. **ORIID:** Oriid's own words from 12/02, tagged in Claude notes and not yet folded into canon. **LUNA:** Luna's name or wording. **DRAFT:** Claude's invention, yours to rewrite or replace.",
 "- Sources are abbreviated paths; the full path is in the source column. A note column flags conflicts to settle.","- To rename anything, say so once and Claude renames it in every note, script and data file.",""]
for cat in dict.fromkeys(x["cat"] for x in G):
    lines+=["## "+cat,"","| Name | Status | What it is | Source | Note |","|---|---|---|---|---|"]
    for x in [y for y in G if y["cat"]==cat]:
        src=", ".join(S.get(s.strip(),s.strip()) for s in x["source"].split(","))
        lines.append(f"| **{x['name']}** | {x['status']} | {x['what']} | {src} | {x.get('note','')} |")
    lines.append("")
lines+=["## Conflicts to settle (Luna)","",
 "1. **Remiris, Ramiri or Ramiris.** canon.md has Remiris for the field, World Frame III has Ramiri, and Oriid named the being Ramiris, with an A, on 12/02 for the being who watches over humanity. The Final boss note treats the field and the being as one, named Remiris.",
 "2. **The Celestial's nature.** World Frame III says 'essentially Satan'; Oriid on 12/02 said closer to Cthulhu, then a higher-dimensional hive-like being corrupted through the seven sins. The later words are used everywhere in Claude notes.",
 "3. **How big the green is.** Deep lore says the seal field covers about a quarter of Tera Nova; Oriid's window image is 'one small green spot'.",
 "4. **Awakening** names both the Prologue's first power and the hidden higher state. One of them may want a new word.",
 "5. **The codex faction lists** (five city, five core) are locked as a data model but unused in the story so far.",
 "6. **The Four Horsemen's captains** are canon remnants not yet placed in the Claude story.",""]
txt="\n".join(lines)+"\n"
for d in ["../story","/mnt/project-files/v9-plan/story"]:
    os.makedirs(d,exist_ok=True); open(d+"/Lore_appendix_glossary_v1_OPTION.md","w").write(txt)
for d in ["glossary","/mnt/project-files/v9-plan/scripts/glossary"]:
    os.makedirs(d,exist_ok=True); json.dump({"draft":True,"status_meaning":STAT,"entries":G},open(d+"/glossary.json","w"),indent=1,ensure_ascii=False)
print(len(G),"entries")
