#!/usr/bin/env python3
"""Audio and music direction v2 (2026-12-04, coordinator relay 01:19Z). Writes systems/Audio_and_music_v2_OPTION.md.
v1 (archive/Audio_and_music_v1_OPTION.md) stays the base for Oriid's music decisions; v2 adds combat layers driven by the
AI director's tension, regional ambience and weather beds, the Warden / Cult / Cassius / false-moon themes, and a master
SFX list read from the build (AudioCatalog.cs, AudioHooks calls, data/ai_sfx_events.json, audio/sfx/*.wav) plus the
sound cues the story text asks for (combat_barks.json sounds_only, living_world.json). DRAFT."""
import json, os, re, glob, shutil
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE); MIR="/mnt/project-files/v9-plan"
GAME=os.environ.get("RAMIRIS_GAME","/home/user/v9r3")
def jl(p): return json.loads(re.sub(r"(?m)^\s*//.*$","",open(p).read()))
cat=open(f"{GAME}/scripts/Remiris/Audio/AudioCatalog.cs").read()
CAT=dict(re.findall(r'\["([a-z0-9_.]+)"\]\s*=\s*new\([^;]*?Note:\s*"([^"]*)"',cat))
CATIDS=set(re.findall(r'\["([a-z0-9_.]+)"\]\s*=',cat))
WAV={os.path.splitext(os.path.basename(p))[0] for p in glob.glob(f"{GAME}/audio/**/*.wav",recursive=True)}
CALLS={}
for f in glob.glob(f"{GAME}/scripts/Remiris/**/*.cs",recursive=True):
    if "/Tests/" in f: continue
    for m in re.finditer(r'AudioHooks\.(Play|Placeholder)\w*\(\s*"([A-Za-z0-9_.]+)"',open(f,errors="ignore").read()):
        CALLS.setdefault(m.group(2),set()).add(os.path.basename(f)[:-3])
AI=jl(f"{GAME}/data/ai_sfx_events.json")
BARKS=json.load(open(os.path.join(HERE,"encounters/combat_barks_v1.json")))
LW=json.load(open(os.path.join(HERE,"text/living_world.json")))

def group(i):
    for p,g in [("ui_","Interface"),("ui","Interface"),("sting","Music stingers"),("weave_","Powers"),("cast_","Powers"),("overload","Powers"),("el_","Elements"),("rx_","Element reactions"),
                ("st_","Status"),("mat_","Materials"),("break_","Breakables"),("hit_","Melee"),("swing","Melee"),("parry","Melee"),("block","Melee"),("guard_","Melee"),("posture","Melee"),
                ("player_posture","Melee"),("deflect","Melee"),("finisher","Melee"),("dodge","Melee"),("perilous","Foe tells"),("enemy_tell","Foe tells"),("tell_","Foe tells"),
                ("thrall_","Foes"),("hulk_","Foes"),("ai_sfx","Foes"),("skill_","Grab escape"),("heartbeat","Player state"),("player_hurt","Player state"),("child_hit","Player state")]:
        if i.startswith(p): return g
    return "World and story"
ids=sorted((CATIDS|set(CALLS)|WAV)-{"id"})
rows={}
for i in ids:
    st="placeholder file" if i in WAV else ("generated tone" if i in CATIDS else "no sound")
    rows.setdefault(group(i),[]).append((i,st,", ".join(sorted(CALLS.get(i,[])))[:50] or "by catalog id",CAT.get(i,"")))
n_file=sum(1 for i in ids if i in WAV); n_tone=sum(1 for i in ids if i not in WAV and i in CATIDS); n_none=len(ids)-n_file-n_tone

L=["POSITION Audio and music v2 (Claude): OPTION, paper only. Builds on v1 (now in `Claude/archive/`), which keeps Oriid's music decisions.","",
"# Audio and music direction v2 (DRAFT)","",
"Claude · 2026-12-04. Coordinator relay 01:19Z.","",
"**This adds four things to v1:**",
"- combat music layers driven by the AI director's tension;",
"- regional ambience and weather beds;",
"- themes for the Wardens, the Cult, Cassius and the false moon;",
"- a master list of every sound the code calls for, and what exists.","",
"**Still in force from v1:**",
"- Oriid's music call (`[Oriid Direct - 15:10 - 12/02/2026]`): warm retro orchestra and sparse ambience, with adaptive music that follows the player and a clearly stronger layer for combat.",
"- The MGS2 baseline (`[Oriid Direct - 15:11 - 12/02/2026]`): write each place's combat piece first, then strip it down for the calmer states.",
"- The silence rule.","",
"**Built today:**",
"- `MusicDirector.cs` has three placeholder stems (Calm, Caution, Combat).",
"- `data/audio/music.json` holds the seven-step map, the themes, stingers, bosses and weather filters.",
f"- **{len(ids)} sound ids:** {n_file} have a placeholder `.wav` in `audio/sfx/`, {n_tone} are generated tones only, and {n_none} have no sound at all. **No recorded sound or music exists yet.**","",
"## 1. Combat music driven by the director's tension","",
"The music steps (0 to 6) stay as in `music.json`. In a fight, the AI director's tension (0 to 1, `EncounterDirector.cs`) picks the layer within steps 4 to 6, and its pacing states shape it:","",
"| Director state | What it means | What the music does |","|---|---|---|",
"| **Build** (tension under 0.4) | Foes are closing and tickets are filling | Step 4: thin strings, the pulse, percussion coming in. The place's tune is still on top. |",
"| **Fight** (0.4 to 0.75) | A normal fight | Step 5: combat drums, driving strings, brass. |",
"| **Peak** (over 0.75, or the player has been on top for 8 s) | The director adds half a ticket for 10 s | Step 5 plus an extra brass and percussion accent bar on every downbeat. |",
"| **Lull** (the 5 s after a Peak) | The director gives a breath | Drums drop out for one bar, and strings hold a note. That's the cue to reset. |",
"| **Breather** (player under 30% health) | One ticket less | The brass drops and a low heartbeat-like kick joins on the beat, matching the `heartbeat` hook. |",
"| **Relax** (fight over) | No new spawns for 45 s | One step down every two bars to step 2 or 1, then the silence rule. |",
"| **Big fight** (boss, captain, Keeper, Trial) | | Step 6: combat plus choir and the fight's own motif (section 3). |","",
"**Fight events with their own cue:**",
"- **A Warden's challenge** (a duel with the pack stood off): every layer drops except a war drum and the Warden's horn call. That's the duel bed, and the pack's silence is part of it. The full fight returns if the pack joins.",
"- **The Warden falls** (the leaderless pack): a stinger, `sting_pack_breaks`, a cut-off horn note. Then the drums lose their pattern for two bars while the pack panics. A pack in panic is no longer an army.",
"- **A Hulk goes berserk:** the percussion doubles in speed for as long as it lives.",
"- **Perilous moves** keep their horn (`perilous_horn`, plus the grab and sweep versions). It ducks the music by 6 dB for its length, so a tell is never lost in the mix (v1: tells always win the mix).",
"- **Co-op:** one track, set by the bigger of the two fights (v1).","",
"## 2. Ambience and weather beds, by region","",
"Each region has a day bed and a night bed on the Ambience bus. Weather adds a layer on top, and `music.json`'s filters (low-pass, level, reverb) still apply to everything.","",
"| Region | Day bed | Night bed | Its own weather layers |","|---|---|---|---|",
"| City (Lucendra) | Market chatter, carts, bells on the hour, the Veinworks' hum | Tavern spill, the watch's whistles, dogs far off | Rain on tile roofs and gutters; storm thunder off the bell tower |",
"| Endless Reach | Wind through grass that never stops, distant herds, a hawk | Crickets, wind, the herd shifting | Wind gusts that carry far sounds closer; a dry storm crackle near Thunder's Crown |",
"| Verdant Crowns | High wind, falling scree, the Observatory's wind-vanes | Cold wind, the creak of the Observatory | Snow mutes everything; wind off the peaks |",
"| Ice range | Ice ticking, wind over snow fields | Deep cracks in the ice, nearly silent | Snow (all sound softened, footfalls loud) |",
"| Whispering Groves | Leaves that seem to talk, birdsong, slow creaks | Owls, the leaves louder than by day | Rain dripping through canopy layers; fog makes the leaves louder (the Groves 'get loud in fog') |",
"| Twin Mirrors | Lapping water, reeds, a boat bell | Frogs, still water | Wind brings waves; fog takes the far shore away |",
"| Verdant Veil and East Farms | Ringing trees (Thrum's woods), farm animals, scythes | Insects, the trees humming low | Heat: cicadas, everything slower; rain: the trees ring |",
"| Azure Expanse | Surf, gulls, rigging | Surf, buoy bells | Low tide: drips and wreck-creaks; war currents: a deep roar under the surf; storm: boats knocking |",
"| Frostshatter Peaks | Screaming ridge wind, ice falls, the Warrenkin's distant drums | Wind, then silence | Snow; wind 'screaming off the ridge' |",
"| Old Castle | The pond, the causeway's water, rooks in the tower | Pond frogs, the tower creaking | Fog: the pond steams; rain floods the causeway |",
"| The rotting edge | Wind with nothing in it, the edge storm's far rumble | The storm closer | The edge storm is always there |","",
"**Labyrinths** keep v1's silence rule: only the place and the power's own tones.",
"**The Cult's corruption** adds a sour layer near Cult signs (v1): a faint out-of-tune choir and backwards bells under any bed.","",
"## 3. Themes","",
"- **The Wardens: the Horn and the Law.**",
"  - Instruments: a low bone horn (the Herald's) and a frame drum, in a slow, ceremonial 3/4. It's the one Cult-side theme with dignity, because they have honour.",
"  - The horn call is the challenge cue (section 1).",
"  - **Each captain gets a variation:**",
"    - **Ysgar:** the horn slowed, with a long held note. Old and patient.",
"    - **Hessa:** the horn high and thin, cut short, cold.",
"    - **Korrund:** no horn, only the drum, heavy and even. The wall.",
"  - On a captain's death the horn plays the call once more and stops mid-phrase.",
"  - **What the music never does:** let the theme go warm. A Warden never turns (Oriid 12/04).",
"- **The Cult:**",
"  - v1's faction sound stays: an out-of-tune choir and bells struck backwards.",
"  - **In combat:** the choir sings a slow chant under the combat drums, always a little behind the beat, like something that doesn't belong to the music.",
"  - **Beasts and thralls never get the choir.** No beast works with humans (Oriid 12/04), so their fights use the place's own combat layer with the sour layer.",
"- **Cassius:** his own theme, kept separate from the Cult choir that `music.json` uses for him now.",
"  - An old court dance from before the First War: a slow pavane on viol and harpsichord, in an old mode. He has lived through every era, so his music is from the oldest one.",
"  - In his three phases the dance speeds up and the Cult choir joins it, until the two become one piece in phase 3.",
"  - His stinger is the dance's opening bar played backwards.",
"- **The false moon:**",
"  - v1 holds: no tune, only a high, cold tone that grows louder near the end.",
"  - **Inside it** (sc_5_04): the cold door's breathing sound stops when the player stands still (block-out). The scaffold has the Cult's sour layer. The long ramp has only the tone, rising in pitch with each of the seven hand marks.",
"  - **The window room:** the tone stops dead when the window opens. Then there's silence, then the ending's own music.",
"- **Lucendra's theme, the power motifs and the companion motifs** are as v1.","",
"**Changes to `music.json`:**",
"- `bosses.archon_cassius.motif` becomes `cassius_pavane` (was `cult_choir`). The Cult choir stays as his layer.",
"- New stingers: `sting_pack_breaks` and `sting_captain_falls`.",
"- New motifs: `warden_horn`, `ysgar`, `hessa`, `korrund`.","",
"## 4. Master SFX list","",
"**What the status words mean:**",
"- **placeholder file:** a generated tone saved as a `.wav` in `audio/sfx/`. Nothing is recorded yet.",
"- **generated tone:** made at runtime from `AudioCatalog.cs`, with no file.",
"- **no sound:** the code calls it, but nothing plays.","",
"Every row still needs a real sound.",""]
for g in sorted(rows):
    L+=[f"### {g} ({len(rows[g])})","","| Id | Status | Called from | Catalog note |","|---|---|---|---|"]
    L+=[f"| `{i}` | {s} | {c} | {n} |" for i,s,c,n in rows[g]]
    L.append("")
arch=AI["archetypes"]; evs=AI["events_per_archetype"]
L+=["### Foe barks: the `ai.sfx.<archetype>.<event>` door (data/ai_sfx_events.json)","",
f"{len(arch)} archetypes × {len(evs)} events = {len(arch)*len(evs)} ids, played silently through `AiSfx.cs` (`AudioHooks.Placeholder`). Placeholder files exist only for alert, hurt, tell and death (`ai_sfx_<archetype>_<event>.wav`).","",
"| Archetype | Files | Silent |","|---|---|---|"]
for a in arch:
    have=[e for e in evs if f"ai_sfx_{a}_{e}" in WAV]
    L.append(f"| {a} | {', '.join(have) or '—'} | {', '.join(e for e in evs if e not in have)} |")
L+=["",
"**Conflicts with Oriid's rulings:**",
"- `warden.yield`, `warden.retreat`, `hulk.yield`, `hulk.retreat`, `thrall.yield` and `thrall.retreat` should never fire. Wardens can't surrender, and no Warden or thrall flees (Oriid 12/04, 11/25).",
"- `pack.retreat` is right: it's the leaderless rout of two or fewer, per Oriid's card. `pack.yield` should never fire.",
"- I suggest the AI thread drops those ids, or asserts they never play.","",
"### Missing foe archetypes","",
"There are no `ai.sfx` ids yet for these, and the story text already describes their sounds:",
"- Binder, Skirler, Cultist, Cult Adept.",
"- The three Hulk variants (open hand, claw, shield).",
"- The four Beast tribes (Hollowhorn, Stiltwing, Rimeback, Brinejaw).",
"- Wildlife (by group).",""]
L+=["### Sound cues the story text asks for (`combat_barks.json` sounds_only and `living_world.json`)","","| Cue | From | Description |","|---|---|---|"]
for k,v in BARKS.get("sounds_only",{}).items(): L.append(f"| `bark.{k}` | combat_barks | {v} |")
for sec in ("wildlife_sounds","leaderless_pack_sounds","berserk_hulk_sounds","slack_thrall_sounds"):
    for k,v in LW[sec].items(): L.append(f"| `{sec.split('_sounds')[0]}.{k}` | living_world | {v} |")
L+=["","None of these cues has an id in the build yet. The AI and combat threads choose the ids; these names are suggestions.","",
"### Voice","",
"- **Warden barks:** 30 lines, recorded in a growled, formal voice. One voice per captain, plus a generic Warden.",
"- **Townsfolk and Guard** (`living_world.json`): a small pool of voices, two each for male, female, old and young.",
"- **The player** isn't voiced: grunts from the chosen voice set (`Coop_text_v1`).",
"- **Wade** is silent all game (v1). The TTS placeholder plan is in `TTS_placeholder_plan_v1_OPTION.md`.","",
"## 5. Build order (suggested)","",
"1. Real sounds for the **foe tells** and the **perilous horns**. They carry the fight, and the HUD is hidden.",
"2. Melee, block and parry, plus the player's state sounds (heartbeat, hurt).",
"3. The director-driven music layers (section 1), with a single place's piece written combat-first (MGS2 method).",
"4. Region beds and weather layers.",
"5. Themes (Warden horn, Cassius pavane), and the false-moon tone.",
"6. Everything else, by how often it plays (`AudioHooks.PlayCount` in a route run is the measure).",""]
d=os.path.join(ROOT,"systems/Audio_and_music_v2_OPTION.md"); open(d,"w").write("\n".join(L))
r=os.path.relpath(d,ROOT); os.makedirs(os.path.dirname(os.path.join(MIR,r)),exist_ok=True); shutil.copy(d,os.path.join(MIR,r))
print(len(ids),"ids;",n_file,"files;",n_tone,"tones;",n_none,"none;",{g:len(v) for g,v in rows.items()})
