# Audio pack v1 (2026-12-03, coordinator 21:49Z: the story thread takes audio). One script writes:
#   systems/Music_cue_sheet_v2_OPTION.md + audio/music_cues_v2.json   (the cue sheet with the missing lucendra_* cues and the adaptive combat layers)
#   systems/SFX_list_v2_OPTION.md        + audio/sfx_list_v2.json     (every SFX, keyed to the build's AudioHooks ids or a proposed new id + hook point)
#   /mnt/project-files/audio/sfx/<id>.wav + /mnt/project-files/audio/manifest.json   (procedural placeholders for the core set)
# Binaries never go in the vault (AGENTS.md house rule 5): wavs live in project files and on Drive; the vault keeps this script and the JSON.
# Ids: existing = an id in scripts/Remiris/Audio/AudioCatalog.cs or data/ai_sfx_events.json on claude/v9-integration (the build plays it today);
#      new = a proposed id with the exact hook point (file and method) the build thread adds one Play call to.
import os, sys, json, zipfile, hashlib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
import audio_synth as S
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE)
OUT="/mnt/project-files/audio"; WAV=os.path.join(OUT,"sfx")
A=[]   # sfx rows
def sfx(id,group,desc,hook,core=False,gen=None,pos=True,bus="Effects",variants=1):
    A.append(dict(id=id,group=group,desc=desc,hook=hook,core=core,gen=gen,positional=pos,bus=bus,variants=variants))
EX="existing"   # hook text for ids the build already plays
def new(where): return "new: "+where

# ======================= weapons =======================
FAM={"slash":dict(sw=(400,2200,1200,5000),hit=lambda:S.mix(S.band(S.noise(0.12),1500,7000)*S.env(0.12,0.001,30),0.6*S.body_hit(0.14))),
     "pierce":dict(sw=(800,3500,2000,7000),hit=lambda:S.mix(S.click(0.03,3000,12000),0.5*S.body_hit(0.1))),
     "blunt":dict(sw=(150,900,300,1600),hit=lambda:S.mix(S.thud(130,50,0.3,10),0.5*S.body_hit(0.2))),
     "jab":dict(sw=(500,2500,900,4000),hit=lambda:S.mix(S.click(0.02,1500,8000),0.7*S.body_hit(0.09)))}
for f,p in FAM.items():
    sfx(f"swing_{f}","Weapons",f"{f.capitalize()} weapon swing, one per string step (pitch +-4% per step; the third step of a string heavier)",new("Combat/StanceCombat.cs, where a string step starts (today all families share `swing`)"),True,
        (lambda p=p: S.whoosh(0.2 if p['sw'][0]>300 else 0.3,*p['sw'][:2],sweep_to=p['sw'][2:])))
    sfx(f"hit_{f}",  "Weapons",f"{f.capitalize()} hit on flesh (the default struck material)",EX,True,p["hit"])
sfx("swing","Weapons","Generic swing (fallback for any family without its own)",EX,True,lambda:S.whoosh(0.18))
sfx("hit_unarmed","Weapons","Fist or kick on a body",EX,True,lambda:S.body_hit(0.1))
sfx("hit_heavy","Weapons","Heavy layer under the last step of a string, a maul heavy, or a finisher",EX,True,lambda:S.thud(70,34,0.35,7))
# per struck material: a layer played over the family hit
MAT={"metal":("Armour, Cult iron, a Warden's plate: ring",lambda:S.metal(1100,0.45,9)),
     "wood":("Shield, door, crate: knock",lambda:S.mix(S.partials(260,[1,2.3,3.9],[30,40,60],0.2),0.4*S.band(S.noise(0.05),400,3000)*S.env(0.05,0.001,60))),
     "stone":("Wall or rebuilt stone: grit and crack",lambda:S.mix(S.lp(S.noise(0.12),2500)*S.env(0.12,0.001,35),0.5*S.thud(150,90,0.12,30))),
     "ice":("Frozen body or ice: brittle crack",lambda:S.ice_crack(0.3)),
     "crystal":("Crystal: glassy ping with a hum",lambda:S.mix(S.metal(2200,0.6,6,0.6),0.2*S.glide(220,220,0.6)*S.env(0.6,0.01,4))),
     "sludge":("Thrall or sludge-coated foe: a dull, wet-free slap (no gore sounds)",lambda:S.mix(S.lp(S.noise(0.14),600)*S.env(0.14,0.001,22),0.4*S.glide(90,60,0.14)*S.env(0.14,0.001,20))),
     "ward":("A ward takes the hit and holds: a glass knock",lambda:S.mix(S.metal(1800,0.35,12,0.4),0.3*S.click(0.02,2000,9000)))}
for m,(d,g) in MAT.items():
    sfx(f"mat_{m}","Struck material",d+". Layered over hit_<family> by the struck body's material tag.",new("Combat/StanceCombat.cs hit landing: play mat_<material> at the hit point after hit_<family>"),True,g)
# defence and the posture system
sfx("block","Defence","Blade block (a clang)",EX,True,lambda:S.mix(S.metal(900,0.3,14),0.5*S.click(0.02)))
sfx("parry","Defence","Parry ring on the player's well-timed parry",EX,True,lambda:S.mix(S.metal(1500,0.6,6),0.4*S.click(0.015,4000,12000)))
sfx("deflect","Defence","Deflect of a perilous thrust: brighter and longer than parry, with a spark crackle",new("AI/EnemyMoves.cs where a perilous move is deflected (the foe clip's DEFLECT message)"),True,
    lambda:S.mix(S.metal(1900,0.9,4.5),0.5*S.crackle(0.25,120,4000,12000),0.3*S.click(0.02,5000,14000)))
sfx("guard_up","Defence","The parry window opens (context tap)",EX,True,lambda:S.band(S.noise(0.06),800,3000)*S.env(0.06,0.002,40))
sfx("dodge","Defence","Slide dodge (cloth and air)",EX,True,lambda:S.whoosh(0.22,200,1200,(600,2600)))
sfx("guard_clash","Defence","Guard blade on a Thrall (Prologue)",EX,True,lambda:S.mix(S.metal(800,0.25,16),0.5*S.body_hit(0.12)))
sfx("posture_hit","Posture","A foe's posture bar takes a big jump (Ringing blow, a deflect): a low knock under the hit",new("AI/EnemyPosture.cs TakePosture when the gain is over 25% of the bar"),True,lambda:S.thud(95,70,0.18,18))
sfx("posture_break","Posture","A foe's posture breaks: a crack plus a low drop, and the music cuts for one beat (see the music sheet)",new("AI/EnemyPosture.cs BreakPosture (replace today's `parry` there)"),True,
    lambda:S.mix(S.stone_break(0.5)*0.5,S.thud(60,28,0.7,4),0.4*S.ice_crack(0.25)))
sfx("finisher_crush","Posture","The crushing blow on a broken foe: the heaviest hit in the game",new("Combat/StanceCombat.cs where LastHitWasFinisher is set and the target was broken"),True,
    lambda:S.mix(S.thud(55,25,0.8,4),0.7*S.lp(S.noise(0.3),1500)*S.env(0.3,0.001,12),0.4*S.metal(500,0.5,8,0.5)))
sfx("player_posture_break","Posture","The player's own guard breaks: a dull clang and a breath out",new("the player's guard-break handler (combat.guard_break_stun)"),True,lambda:S.mix(S.metal(400,0.4,10,0.4),0.6*S.thud(100,50,0.3,9)))
sfx("player_hurt","Defence","The player takes a hit",EX,True,lambda:S.mix(S.body_hit(0.14),0.3*S.glide(200,140,0.14,"saw")*S.env(0.14,0.002,18)))
# weave arts
WV={"pyre":("Flame arc",lambda:S.mix(S.whoosh(0.3),S.fire_whump(0.6))),
    "hoarfrost":("Shatter slam",lambda:S.mix(S.thud(90,40,0.5,7),S.ice_crack(0.5))),
    "volt":("Lightning lunge",lambda:S.mix(S.whoosh(0.15,1000,5000,(3000,9000)),S.zap(0.4,220))),
    "aqua":("Undertow",lambda:S.mix(S.splash(0.6),0.5*S.sweep_band(S.noise(0.6),200,800,80,300)*S.env(0.6,0.05,3))),
    "thrum":("Ringing blow",lambda:S.mix(S.bell(330,1.2,3),0.6*S.thud(110,60,0.3,10))),
    "draw":("Reeling hook",lambda:S.mix(S.glide(60,140,0.5)*S.env(0.5,0.02,4),0.4*S.whoosh(0.5,100,600,(600,2000)))),
    "dawnlight":("Dawn cut",lambda:S.mix(S.whoosh(0.2,1500,6000,(3000,10000)),0.6*S.partials(880,[1,1.5,2,3],[5,6,8,10],0.7)))}
for p,(nm,g) in WV.items():
    sfx(f"weave_{p}","Weave arts",f"{nm}: the {p} weave art landing mid-string",new("Combat/StanceCombat.cs where WeaveArts.Apply runs (CurrentWeave)"),True,g)
# casts (existing ids keep the build's internal polarity names)
CASTS={"cast_thermal":("Pyre cast",lambda:S.fire_whump(0.45)),"cast_kinetic":("Hoarfrost cast",lambda:S.mix(S.hiss(0.4,4000,6),0.6*S.ice_crack(0.3))),
       "cast_electrostatic":("Volt cast",lambda:S.zap(0.3)),"cast_aqua":("Aqua cast (Douse spray)",lambda:S.mix(S.hiss(0.4,1200,5),0.6*S.splash(0.4))),
       "cast_resonant":("Thrum cast (a bell)",lambda:S.bell(440,1.0,3)),"cast_gravitational":("Draw cast (a low pull)",lambda:S.glide(95,45,0.45)*S.env(0.45,0.02,4)),
       "cast_luminous":("Dawnlight cast (a bright rise)",lambda:S.partials(1180,[1,1.5,2],[5,7,9],0.4)*np.minimum(1,S.t(0.4)/0.05)),
       "cast_refused":("Cast refused (no charge or blocked)",lambda:S.glide(170,140,0.12,"square")*S.env(0.12,0.002,20)*0.5)}
for i,(nm,g) in CASTS.items(): sfx(i,"Casts",nm,EX,True,g,pos=False)
sfx("overload_warning","Casts","Crystal overload warning tick",EX,True,lambda:S.glide(660,660,0.14)*S.env(0.14,0.002,12),pos=False)
sfx("overload_critical","Casts","Crystal overload critical",EX,True,lambda:S.glide(880,820,0.14,"square")*S.env(0.14,0.002,12)*0.5,pos=False)
sfx("overload_exploding","Casts","Crystal overload blast",EX,True,lambda:S.mix(S.lp(S.noise(0.7),3000)*S.env(0.7,0.001,4),S.thud(60,25,0.7,4)),pos=False)
sfx("spell_block","Casts","A Warden negates a quick cast",EX,True,lambda:S.mix(S.metal(520,0.3,12,0.5),0.4*S.lp(S.noise(0.2),800)*S.env(0.2,0.001,15)))
sfx("conduit_ring","Casts","A Thrum conduit rings",EX,True,lambda:S.bell(523,1.2,2.5))
# tells
sfx("enemy_tell","Tells","Ordinary windup: the cream glint (a short bright tick)",EX,True,lambda:S.mix(S.glide(2600,3200,0.08)*S.env(0.08,0.002,30),0.3*S.click(0.01,6000,14000)))
sfx("perilous_horn","Tells","PERILOUS: the crimson tell. A short low horn blast; also played for the perilous sweep and grab with a different last note",new("AI/EnemyMoves.cs where CurMove.Peril != None (replace today's `sting_chase` there)"),True,lambda:S.horn(98,0.55,0.94))
sfx("perilous_horn_sweep","Tells","Perilous sweep variant (the horn bends down: dodge)",new("same hook, Peril.Sweep"),True,lambda:S.horn(98,0.55,0.8))
sfx("perilous_horn_grab","Tells","Perilous grab variant (the horn bends up: get away)",new("same hook, Peril.Grab"),True,lambda:S.horn(98,0.55,1.12))
sfx("tell_chain","Tells","A foe's two-cut chain: a second, quieter glint",new("AI/EnemyMoves.cs where a chain starts (ChainsStarted++)"),True,lambda:S.glide(2200,2600,0.06)*S.env(0.06,0.002,40))
sfx("boss_phase","Tells","A boss enters its next phase",EX,True,lambda:S.mix(S.horn(73,1.0,0.9),0.6*S.thud(55,28,0.9,3)))
# foes (the AI archetype ids in data/ai_sfx_events.json)
ARCH={"guard":(180,"saw",0.6),"thrall":(95,"saw",1.0),"warden":(70,"saw",0.9),"pack":(260,"saw",0.8),"hulk":(55,"saw",1.0)}
for a,(f,w,grit) in ARCH.items():
    for ev,d,shape in [("alert",0.4,(1.0,1.25)),("tell",0.3,(1.0,1.4)),("hurt",0.2,(1.1,0.8)),("death",0.8,(1.0,0.5))]:
        sfx(f"ai.sfx.{a}.{ev}","Foes",f"{a} {ev} (voice placeholder: a filtered growl; thralls are mindless, no words)",EX,True,
            (lambda f=f,w=w,d=d,shape=shape,grit=grit: S.mix(S.lp(S.glide(f*shape[0],f*shape[1],d,w,vib=0.03,vibf=7),1400)*S.env(d,0.02,3/d),grit*0.5*S.band(S.noise(d),200,2000)*S.env(d,0.02,4/d))))
# ======================= elements (ElementEventKind, World/Elements/ElementGrid.cs) =======================
EL=[("Ignite","el_ignite","Dry fuel catches: a whump",lambda:S.fire_whump(0.6)),
    ("BurnOut","el_burnout","A fire goes out on its own: a soft collapse of crackle",lambda:S.crackle(0.6,25)*S.env(0.6,0.01,5)),
    ("Douse","el_douse","Water puts fire out: hiss",lambda:S.hiss(0.7,2500,4)),
    ("Steam","el_steam","Steam blooms (fire meets water)",lambda:S.mix(S.hiss(1.0,1500,2.5),0.4*S.lp(S.noise(1.0),600)*S.env(1.0,0.1,2.5))),
    ("Freeze","el_freeze","Water freezes into walkable ice: a creaking crackle",lambda:S.mix(S.ice_crack(0.6),0.4*S.hiss(0.6,6000,5))),
    ("Thaw","el_thaw","Ice melts back: drips",lambda:S.bubbles(0.8,8,900,2200)),
    ("Shatter","el_shatter","Ice or a frozen body shatters",lambda:S.mix(S.glass(0.7),S.ice_crack(0.5))),
    ("Electrify","el_electrify","A pool or metal goes live: a buzzing crack that spreads",lambda:S.mix(S.zap(0.5,120),0.4*S.glide(120,120,0.5,"square")*S.env(0.5,0.01,4))),
    ("Condense","el_condense","Steam turns back to water",lambda:S.bubbles(0.5,6,1200,2600)),
    ("Regrow","el_regrow","Burnt ground grows back (King's Restoration)",lambda:S.partials(392,[1,1.5,2],[3,4,5],0.9)*np.minimum(1,S.t(0.9)/0.2)*0.5),
    ("Fan","el_fan","Force fans a fire: a gust",lambda:S.whoosh(0.4,200,900,(400,1600))),
    ("StructureIgnite","el_struct_ignite","A structure catches fire (bigger whump)",lambda:S.mix(S.fire_whump(0.9),0.4*S.thud(80,50,0.5,6))),
    ("StructureBreak","el_struct_break","A structure breaks: see the per-material rows (break_<mat>)",lambda:S.wood_break(0.6)),
    ("Detonate","el_detonate","A blast",lambda:S.mix(S.lp(S.noise(1.0),2500)*S.env(1.0,0.001,4),S.thud(50,22,1.0,3))),
    ("GlyphGlow","el_glyph_glow","Hidden glyphs glow on ancient stone",lambda:S.partials(660,[1,1.5,2,2.5],[2,2.5,3,3.5],1.0)*np.minimum(1,S.t(1.0)/0.3)*0.5),
    ("Brittle","el_brittle","Cold metal turns brittle: a tight tick",lambda:S.mix(S.metal(3000,0.25,20,0.4),0.3*S.click(0.02,4000,12000))),
    ("Overcharge","el_overcharge","A crystal overcharges: a rising whine",lambda:S.glide(400,1600,0.8,"tri")*np.minimum(1,S.t(0.8)/0.6)*0.6),
    ("Cleanse","el_cleanse","Aqua washes sludge away for good: a clean pour",lambda:S.mix(S.splash(0.6),0.3*S.partials(880,[1,2],[4,6],0.6)))]
for kind,id,d,g in EL:
    sfx(id,"Elements",d+f" (ElementEventKind.{kind})",new(f"World/Elements/ElementWorld.cs Emit: map ElementEventKind.{kind} to `{id}` at e.At (one per event, rate-limited to 1 per 0.15 s per cell area)"),True,g)
sfx("el_fire_loop","Elements","Loop: burning ground near the listener (volume by burning cell count)",new("an ambience emitter reading ElementWorld.Grid.BurningCount"),True,lambda:S.mix(S.crackle(2.0,50),0.4*S.lp(S.noise(2.0),500)),bus="Ambience")
sfx("el_live_water_loop","Elements","Loop: live water hum while a pool is electrified",new("an emitter on electrified cells"),True,lambda:S.mix(0.5*S.glide(120,120,2.0,"square"),0.3*S.hp(S.noise(2.0),5000)*(np.random.default_rng(3).uniform(0,1,S.n(2.0))>0.85)),bus="Ambience")
sfx("el_rain_spark","Elements","Rain carries a spark across open ground (a skittering crackle)",new("ElementWorld.Electrify when Raining and the cell is outdoor ground"),True,lambda:S.crackle(0.6,140,3000,12000))
for m,g in [("timber",lambda:S.wood_break(0.7)),("stone",lambda:S.stone_break(0.9)),("metal",lambda:S.mix(S.metal(300,1.0,3),S.thud(90,40,0.6,6))),("ice",lambda:S.mix(S.glass(0.6),S.ice_crack(0.6))),
            ("glass",lambda:S.glass(0.7)),("crystal",lambda:S.mix(S.glass(0.8),0.4*S.glide(220,880,0.8,"tri")*S.env(0.8,0.01,4))),("rope",lambda:S.mix(S.band(S.noise(0.15),500,3000)*S.env(0.15,0.001,25),0.4*S.whoosh(0.3))),("cloth",lambda:S.band(S.noise(0.3),300,2500)*S.env(0.3,0.005,10))]:
    sfx(f"break_{m}","Destruction",f"A {m} structure breaks (StructMat.{m.capitalize()})",new("World/Elements/Breakable.cs break, by StructMat"),True,g)
sfx("break_creak","Destruction","A span strains before it gives",EX,True,lambda:S.mix(S.glide(90,48,0.5)*S.env(0.5,0.05,3),0.6*S.band(S.noise(0.5),200,900)*S.env(0.5,0.05,3)))
sfx("rock_impact","Destruction","A thrown rock lands (a 10 m noise)",EX,True,lambda:S.mix(S.click(0.03,1500,8000),0.5*S.thud(200,120,0.12,30)))
sfx("rock_throw","Destruction","A rock is thrown",EX,True,lambda:S.whoosh(0.15,300,2000,(800,3500)),pos=False)
sfx("lamp_shatter","Destruction","A lamp's glass breaks",EX,True,lambda:S.glass(0.5))
sfx("sludge_burn","Elements","Sludge hisses as it burns off",EX,True,lambda:S.mix(S.hiss(0.6,1500,4),0.5*S.crackle(0.6,30,500,3000)))
# reactions (PolarityCaster cross and Aqua reactions): one accent over the two casts
RX={"frozen_chain":lambda:S.mix(S.zap(0.4),S.ice_crack(0.4)),"glitter_mist":lambda:S.mix(S.hiss(0.8,5000,3),0.4*S.partials(1400,[1,1.5,2],[4,5,6],0.8)),
    "hail_well":lambda:S.mix(*[S.at(S.click(0.02,2000,9000),x) for x in np.linspace(0,0.7,24)],S.glide(80,50,0.8)*S.env(0.8,0.05,3)),"shatter_blast":lambda:S.mix(S.bell(300,0.8,4),S.glass(0.7)),
    "plasma_burst":lambda:S.mix(S.zap(0.4),S.fire_whump(0.6),S.thud(70,30,0.5,6)),"solar_flare":lambda:S.mix(S.fire_whump(0.6),0.6*S.partials(1200,[1,1.5,2],[4,5,6],0.6)),
    "firestorm":lambda:S.mix(S.fire_whump(1.0),S.whoosh(1.0,150,700,(300,1500))),"flame_wave":lambda:S.mix(S.bell(220,0.7,5),S.fire_whump(0.7)),
    "storm_well":lambda:S.mix(S.zap(0.6,90),S.glide(80,45,0.6)*S.env(0.6,0.02,3)),"thunderclap":lambda:S.mix(S.lp(S.noise(1.0),1200)*S.env(1.0,0.001,3),S.zap(0.3)),
    "lightstep_pull":lambda:S.mix(S.whoosh(0.25,2000,8000,(4000,11000)),S.glide(70,140,0.3)*S.env(0.3,0.01,8)),"radiant_step":lambda:S.mix(S.whoosh(0.25,2000,8000,(4000,11000)),S.bell(660,0.6,5)),
    "steam_veil":lambda:S.mix(S.hiss(1.0,1500,2.5),0.4*S.fire_whump(0.4)),"black_ice":lambda:S.mix(S.ice_crack(0.6),0.5*S.splash(0.4)),
    "conductive_surge":lambda:S.mix(S.splash(0.4),S.zap(0.6,140)),"prism_mist":lambda:S.mix(S.hiss(0.8,4000,3),0.5*S.partials(1000,[1,1.25,1.5,2],[3,4,5,6],0.8)),
    "maelstrom":lambda:S.mix(S.sweep_band(S.noise(1.0),100,500,400,1500)*S.env(1.0,0.1,2),S.bubbles(1.0,20)),"breaker_wave":lambda:S.mix(S.bell(260,0.6,5),S.lp(S.noise(0.9),2000)*S.env(0.9,0.05,3))}
for r,g in RX.items():
    sfx(f"rx_{r}","Reactions",f"Reaction accent: {r.replace('_',' ')} (plays over both casts)",new("Remiris/PolarityCaster.cs where a cross or Aqua reaction resolves (LastReaction)"),True,g)
# status on-apply ticks (StatusIds)
for s,g in [("wet",lambda:S.bubbles(0.25,4)),("burn",lambda:S.fire_whump(0.3)),("chilled",lambda:S.hiss(0.25,6000,10)),("frozen",lambda:S.ice_crack(0.35)),("charged",lambda:S.zap(0.2,300)*0.6),
            ("stunned",lambda:S.mix(S.zap(0.15,200),0.5*S.partials(1200,[1,1.3],[10,12],0.4))),("dazzled",lambda:S.partials(1500,[1,1.5,2],[8,9,10],0.35)),("rattled",lambda:S.bell(700,0.4,8)*0.6),
            ("oil",lambda:S.lp(S.noise(0.2),900)*S.env(0.2,0.01,12)),("sludged",lambda:S.lp(S.noise(0.3),500)*S.env(0.3,0.01,8)),("calcified",lambda:S.mix(S.stone_break(0.3)*0.5,S.click(0.02))),("revealed",lambda:S.partials(990,[1,2],[6,8],0.4))]:
    sfx(f"st_{s}","Status",f"Status applied: {s} (quiet; at most one per host per second)",new("World/StatusHost.cs OnStatusChanged when added"),True,g)
# ======================= UI (existing ids, Interface bus) =======================
for i,d,g in [("ui_move","Menu move",lambda:S.glide(880,880,0.04)*S.env(0.04,0.001,60)),("ui_confirm","Menu confirm",lambda:S.chime(660,990,0.12)),
              ("ui_back","Menu back",lambda:S.chime(660,440,0.12)),("ui_open","Menu open",lambda:S.glide(520,700,0.08)*S.env(0.08,0.002,25)),("ui_close","Menu close",lambda:S.glide(700,520,0.08)*S.env(0.08,0.002,25)),
              ("toggle","Toggle",lambda:S.click(0.03,1500,6000)),("save_done","Saved",lambda:S.chime(523,784,0.3)),("pickup","Pick up",lambda:S.chime(500,760,0.1)),
              ("equip","Equip",lambda:S.mix(S.metal(1200,0.12,30,0.4),0.4*S.click(0.02))),("consume","Eat or drink",lambda:S.mix(S.lp(S.noise(0.15),1200)*S.env(0.15,0.005,18),0.5*S.glide(400,800,0.18)*S.env(0.18,0.005,10))),
              ("upgrade","Upgrade chosen (smith grade done too)",lambda:S.mix(S.metal(800,0.6,6),S.chime(660,1320,0.4))),("objective_done","Objective complete",lambda:S.chime(523,1046,0.4)),
              ("story_card","A story card opens",lambda:S.glide(392,392,0.3)*S.env(0.3,0.05,5)),("polarity_select","Crystal hand change",lambda:S.glide(880,880,0.05)*S.env(0.05,0.001,40))]:
    sfx(i,"UI",d,EX,True,g,pos=False,bus="Interface")
for i,d,g in [("ui_buy","Shop: buy (coins)",lambda:S.mix(*[S.at(S.metal(2400+300*k,0.15,25,0.5),0.05*k) for k in range(3)])),("ui_sell","Shop: sell",lambda:S.mix(*[S.at(S.metal(2000-200*k,0.15,25,0.5),0.05*k) for k in range(2)])),
              ("ui_denied","Not enough marks or can't do that",lambda:S.glide(220,180,0.15,"square")*S.env(0.15,0.002,15)*0.4),("ui_codex_new","New Field Note",lambda:S.chime(784,1175,0.25)),
              ("smith_hammer","Smith's work order taken: three hammer strikes",lambda:S.mix(*[S.at(S.metal(700,0.3,10),0.25*k) for k in range(3)])),("forage_eat","Forage heal eaten",lambda:S.mix(S.lp(S.noise(0.2),1500)*S.env(0.2,0.005,15),0.3*S.chime(500,700,0.2)))]:
    sfx(i,"UI",d,new("UI/SmithPage.cs, the shop catalog, the codex toast and Pickups.cs eat"),True,g,pos=False,bus="Interface")
# ======================= listed only (no placeholder yet) =======================
for i,g,d,h in [("foot_<surface>","Movement","Footsteps per Surface (grass, planks, stone, metal, water, ice, mud, snow, ash, sludge), 4 variants each","new: player and foe step events"),
                ("climb_grab","Movement","Ledge grab and climb","new"),("land_light / land_heavy","Movement","Landing from a jump or a fall","new"),
                ("emb_<power>_loop","Embodiment","Embodiment body loop per power (fire roar, rime hiss, crackle, water flow, hum, pull, shimmer)","new: Embodiment start/stop"),
                ("keeper_<name>_*","Bosses","Keeper signature moves (Lamp slam, Drink the fire, Cinder rush, the Bride's ice steps, the Linesman's splice, the Bellwright's three bells)","new: BossMoves"),
                ("amb_<place>","Ambience","Ambience beds per district, region and labyrinth","new: ambience emitters"),
                ("vo_*","Voice","Voice is out of scope here (see the voice recording script)","n/a")]:
    sfx(i,g,d,h,False,None)

# ======================= music: v2 additions =======================
MISSING_CUES=[
 dict(id="lucendra_citadel_spine",group="District",where="Citadel Spine (the stair, the Muster yard, the Guard's quarter on the west hill)",loop="48 bars loop",stems="full set",emotion="Drilled, upright",motifs="Lucendra + Guard snare and whistle"),
 dict(id="lucendra_warrenrow",group="District",where="Warrenrow (the Rabbit Folk's quarter in the city, the rows under the wall)",loop="48 bars loop",stems="full set",emotion="Cramped, warm, wary",motifs="Lucendra + reed flute"),
 dict(id="lucendra_temple",group="District",where="The First King's temple and its road on Stone Day (Act 1 opening, a1_awaken)",loop="32 bars loop",stems="steps 0, 1, 2",emotion="Hushed, expectant",motifs="Lucendra, First King (reed, three notes)"),
 dict(id="lucendra_unmade",group="Ending",where="The Unmaking",loop="2:30 linear",stems="none",emotion="Undoing, a theme pulled apart thread by thread",motifs="Lucendra, played backwards into silence"),
 dict(id="lucendra_final",group="Ending",where="The Final King",loop="2:30 linear",stems="none",emotion="Crowned and alone",motifs="Lucendra over the First King's motif, in a minor key"),
 dict(id="lucendra_night",group="City",where="Any district at night when its own cue has no night stem (fallback)",loop="48 bars loop",stems="steps 1, 3, 4",emotion="Lamplit, thin",motifs="Lucendra on one fiddle"),
]
LAYERS=dict(
 about="Adaptive combat layers sit on top of steps 5 and 6. The fight sets three things the music listens to: the target's posture, a perilous tell, and a boss phase. All changes land on the next beat unless marked 'now'.",
 events=[
  dict(event="posture_rising",when="The player's current target is over 60% posture",music="Add the 'pressure' stem (ostinato strings, one octave up). Drops when the bar falls under 40%."),
  dict(event="posture_break",when="A foe breaks (EnemyPosture.BreakPosture)",music="NOW: cut every stem except the drone for one beat (the hit-stop silence), then a one-bar 'open' stem (low brass swell). If the finisher lands inside the bar, the full mix slams back on the next downbeat with a cymbal choke."),
  dict(event="finisher",when="finisher_crush lands",music="Downbeat slam: full mix back, plus a one-bar percussion fill. In a boss fight the finisher that ends a phase hands to boss_phase instead."),
  dict(event="perilous_tell",when="Any foe starts a perilous move (EnemyMoves, Peril != None)",music="NOW: duck the music 6 dB for 0.6 s so perilous_horn sits on top; no stinger. Three perilous tells inside 4 bars add the 'danger' stem (low tom pattern) for 8 bars."),
  dict(event="deflect",when="The player deflects a perilous move",music="sting_parry on the next beat (bright accent), and the duck releases at once."),
  dict(event="player_low",when="Player under 25% health",music="Filter the mix (low-pass to 2 kHz over 1 bar) and add the heartbeat stem; lifts when healed over 40%."),
  dict(event="weave_landed",when="A weave art lands",music="The power's motif, first two notes only, on the next beat, in the stem 'motif'. At most one per 2 bars."),
  dict(event="boss_phase",when="A boss enters its next phase (boss_phase hook)",music="Phase 1 = step 5 of the boss cue; phase 2 = step 6 (choir and motif); phase 3 = step 6 plus the boss's 'last' stem (its motif in augmentation). Each change plays boss_phase SFX and switches on the next downbeat after a one-bar riser."),
  dict(event="boss_broken",when="A boss's posture breaks",music="As posture_break, but the silence lasts a full bar and the 'open' stem is the boss's motif on low brass."),
  dict(event="fight_end",when="The last foe goes down",music="Two-bar tail of the combat stems, then step 2 for 8 s (the existing floor), then the normal fall."),
 ],
 stems_added=["pressure","open","danger","heartbeat","motif","last"],
 delivery="Each combat-capable cue (step 5 or 6) adds the six stems above at the combat tempo, same length and bar grid as its step 5/6 set. 'open' and 'last' are one bar and four bars; the others loop with the set.")
BOSS_PHASES=[
 dict(boss="Cinder Warden",cue="keeper_cinder_warden",phases="1 any answer, 2 blade-only ward (brass drops out: 'Bring steel'), 3 the braziers (choir begs)"),
 dict(boss="Rime Bride",cue="keeper_rime_bride",phases="1 celeste waltz, 2 the waltz one beat late (she copies you), 3 the waltz slows to a music box"),
 dict(boss="Linesman",cue="keeper_linesman",phases="1 node stem ticks per live post, 2 splice: the node stem stutters, 3 one post left: only the drone and one tick"),
 dict(boss="Drowned Mercy",cue="keeper_drowned_mercy",phases="1 basin stem per poisoned basin, each cleansed basin drops one; last basin = cello alone"),
 dict(boss="Bellwright",cue="keeper_bellwright",phases="bell stem on the beat; each phase adds a bell (1, 2, 3); his rings set the downbeat"),
 dict(boss="King's Shadow",cue="keeper_kings_shadow",phases="1 First King motif inverted, 2 the motif in both forms at once, 3 the inversion alone"),
 dict(boss="Last Listener",cue="keeper_last_listener",phases="1 near silence (Draw), 2 the silence breaks in pulses, 3 full"),
 dict(boss="Wade",cue="army_wade",phases="drone only until the first blow, then step 5; step 6 on the formation call; cut to drone on the kneel"),
 dict(boss="Cassius",cue="cult_choir",phases="step 5 at the door; step 6 at half health; the 'last' stem when his notches start going dark"),
 dict(boss="The Celestial",cue="celestial_moon / celestial_sky / celestial_ground",phases="one cue per tier, as in the v1 sheet; phase changes inside a tier use boss_phase"),
]

# ======================= write =======================
def main():
    os.makedirs(WAV,exist_ok=True)
    man=[]
    for k,r in enumerate(A):
        if not r["core"]: continue
        S.seed(int(hashlib.md5(r["id"].encode()).hexdigest()[:8],16))
        x=r["gen"](); fn=r["id"].replace(".","_")+".wav"
        dur=S.write(os.path.join(WAV,fn),x,-3.0 if r["bus"]!="Interface" else -9.0)
        man.append(dict(id=r["id"],file="sfx/"+fn,seconds=round(dur,3),group=r["group"],bus=r["bus"],positional=r["positional"],
                        status="existing id (the build plays it today)" if r["hook"]==EX else "new id",hook=None if r["hook"]==EX else r["hook"][5:],desc=r["desc"]))
    manifest=dict(schemaVersion=1,status="PLACEHOLDER",about="Procedural placeholder SFX for the combat and element core set, keyed to the build's AudioHooks ids (AudioCatalog.cs, ai_sfx_events.json) or a proposed new id with its hook point. 44.1 kHz mono 16-bit WAV. Replace one for one; keep the ids.",
                  source="Claude/scripts/audio_pack.py + audio_synth.py (numpy, no samples)",
                  loader="To use: AudioHooks.Stream(id) loads res://audio/sfx/<id with . as _>.wav when it exists and falls back to the AudioCatalog tone. New ids need an AudioCatalog entry too (or the file check runs first) and one Play call at the hook point.",
                  count=len(man),sounds=man)
    json.dump(manifest,open(os.path.join(OUT,"manifest.json"),"w"),indent=1)
    vd=os.path.join(ROOT,"audio"); os.makedirs(vd,exist_ok=True)
    json.dump(manifest,open(os.path.join(vd,"manifest.json"),"w"),indent=1)
    rows=[{k:v for k,v in r.items() if k!="gen"} for r in A]
    json.dump(dict(schemaVersion=1,status="DRAFT",count=len(rows),sfx=rows),open(os.path.join(vd,"sfx_list_v2.json"),"w"),indent=1)
    json.dump(dict(schemaVersion=1,status="DRAFT",added=MISSING_CUES,combatLayers=LAYERS,bossPhases=BOSS_PHASES),open(os.path.join(vd,"music_cues_v2.json"),"w"),indent=1)
    z=os.path.join(OUT,"ramiris_placeholder_sfx_v1.zip")
    with zipfile.ZipFile(z,"w",zipfile.ZIP_DEFLATED) as zf:
        zf.write(os.path.join(OUT,"manifest.json"),"manifest.json")
        for m in man: zf.write(os.path.join(OUT,m["file"]),m["file"])
    docs(man,rows)
    print("sfx rows",len(rows),"placeholders",len(man),"new ids",sum(1 for m in man if m["status"]=="new id"),"seconds",round(sum(m["seconds"] for m in man),1),"zip MB",round(os.path.getsize(z)/1e6,2))
def esc(s): return str(s).replace("|","/")
def docs(man,rows):
    G=[]
    for r in rows:
        if r["group"] not in G: G.append(r["group"])
    L=["POSITION SFX list v2 (Claude): OPTION, paper only. Generated by `Claude/scripts/audio_pack.py`. Replaces the SFX section of `Claude/systems/Music_brief_cue_sheet_SFX_v1_OPTION.md`. Placeholder sounds are procedural (numpy, no samples) and live outside the vault: `/mnt/project-files/audio/` and Drive (Projects / Ramiris audio (placeholders), https://drive.google.com/drive/folders/1GjSgm1ilhKor8HbIhqWtNsK95zBrSRoS). Binaries never go in the vault.","",
       "# SFX list v2 (DRAFT)","",f"Claude · 2026-12-03. **{len(rows)} rows**, **{len(man)} placeholder files** made by script. Data: `Claude/audio/sfx_list_v2.json`; manifest: `Claude/audio/manifest.json` (same as `/mnt/project-files/audio/manifest.json`).","",
       "## How the ids work","",
       "- **Existing** ids are the ones the build already plays through `AudioHooks.Play(id)` (`scripts/Remiris/Audio/AudioCatalog.cs`) or `AiSfx.Play` (`data/ai_sfx_events.json`). A placeholder file for these makes the build louder at once, with no code change past loading files.",
       "- **New** ids name the exact hook point: the file and method where the build thread adds one `AudioHooks.Play(id, position)` call.",
       "- **Two hooks to swap.** `EnemyPosture.BreakPosture` plays `parry` today: it should play `posture_break`. `EnemyMoves` plays `sting_chase` when a perilous move starts: it should play `perilous_horn` (or its sweep and grab variants).",
       "- **Struck material** is a second layer: `hit_<family>` then `mat_<material>` at the same point, so 4 families x 7 materials need 11 files.",
       "- **No gore sounds.** No wet hits, no tearing. Wounds give off light; their sound is a body thud.","",
       "## Mix rules","",
       "- Tells win: `enemy_tell` and `perilous_horn` duck everything else by 6 dB for their length. Voice ducks music but never tells.",
       "- One element event sound per 0.15 s per area; fire and live water use loops scaled by how many cells are active.",
       "- Interface sounds sit 6 dB under effects. The Reduce flashes setting has no audio side; nothing here is a flash.",""]
    for g in G:
        L+=[f"## {g}","","| Id | What | Hook | Placeholder |","|---|---|---|---|"]
        for r in rows:
            if r["group"]==g: L.append(f"| `{r['id']}` | {esc(r['desc'])} | {esc(r['hook'])} | {'yes' if r['core'] else 'later'} |")
        L.append("")
    open(os.path.join(ROOT,"systems","SFX_list_v2_OPTION.md"),"w").write("\n".join(L)+"\n")
    M=["POSITION Music cue sheet v2 (Claude): OPTION, paper only. Generated by `Claude/scripts/audio_pack.py`. Builds on `Claude/systems/Music_brief_cue_sheet_SFX_v1_OPTION.md` (the 69 cues, motifs and stingers there stand) and adds the missing cues, the adaptive combat layers and the boss phase plans. Data: `Claude/audio/music_cues_v2.json`.","",
       "# Music cue sheet v2 (DRAFT)","","Claude · 2026-12-03. The build's `data/audio/music.json` maps 10 districts, 7 endings and the steps 0 to 6. The game now has 12 districts and 9 endings, and the combat system has posture, perilous tells and boss phases the music does not hear yet.","",
       "## Cues added","","| Cue id | Group | Where | Loop / length | Stems | Emotion | Motifs |","|---|---|---|---|---|---|---|"]
    for c in MISSING_CUES: M.append(f"| {c['id']} | {c['group']} | {esc(c['where'])} | {c['loop']} | {c['stems']} | {c['emotion']} | {esc(c['motifs'])} |")
    M+=["","**For music.json:** add `citadel_spine` and `warrenrow` under `themes.districts`; add `the_unmaking` (`lucendra_unmade`, stinger `sting_end_the_unmaking`) and `the_final_king` (`lucendra_final`, stinger `sting_end_the_final_king`) under `endings`; `lucendra_temple` plays in the temple scenes; `lucendra_night` is the night fallback.","",
        "## Adaptive combat layers","",LAYERS["about"],"","| Event | When | Music |","|---|---|---|"]
    for e in LAYERS["events"]: M.append(f"| {e['event']} | {esc(e['when'])} | {esc(e['music'])} |")
    M+=["",f"**New stems:** {', '.join(LAYERS['stems_added'])}. {LAYERS['delivery']}","","## Boss phase plans","","| Boss | Cue | Phases |","|---|---|---|"]
    for b in BOSS_PHASES: M.append(f"| {b['boss']} | `{b['cue']}` | {esc(b['phases'])} |")
    M+=["","## The perilous horn","","The perilous tell is a sound effect, never a stinger: `perilous_horn`, a short low horn blast (about 0.55 s) that bends down for a sweep (dodge) and up for a grab (get away). The music ducks under it. It stays the same in every place so players learn it once.","",
        "## For the build thread","","- `MusicDirector` reads three new signals: the current target's posture fraction, `EnemyMoves.PerilousStarted` changes, and `boss_phase` with a phase number.",
        "- Until real stems exist the layers are silent; the event wiring can land first and be tested with the placeholder SFX.",""]
    open(os.path.join(ROOT,"systems","Music_cue_sheet_v2_OPTION.md"),"w").write("\n".join(M)+"\n")
if __name__=="__main__": main()
