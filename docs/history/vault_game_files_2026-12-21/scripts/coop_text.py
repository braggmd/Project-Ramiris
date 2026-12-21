#!/usr/bin/env python3
"""Co-op text (2026-12-03, coordinator relay 22:05Z): names, codex lines and tutorial prompts for the 28 tandem moves, co-op
callouts between the two player characters, Holm's yard for two, and player-facing wording for the co-op status posts.
Source of truth for the tandems: the co-op thread's Coop/TandemArts.cs (patch 0011 on v9-coop-int): 21 pairs and 7 twins.
Names follow the build; three renames are proposed (see RENAMES) and the build's name stays in 'buildName' so either can ship.
Writes scripts/text/coop_text.json, talk files in scripts/coop_talk/, story/Coop_text_v1_OPTION.md, mirrors all to project files.
The player is not voiced (TTS plan): callouts are floating-talk captions over the speaker, with a grunt from their chosen voice set.
No button names anywhere: the game puts the player's own control glyph beside a prompt. DRAFT."""
import json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, no_three
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE); MIR="/mnt/project-files/v9-plan"
X=[re.compile(p,re.I) for p in [r"\bcombo\b",r",\s*not\s+\w+",r"\bnot\s+\w+,\s*but\b",r"\bfavou?r\b",r"\bcolor\b",r"lamp-bearer",r"\bposture\b",
   r"\b(temperance|chastity|diligence|kindness|charity|humility|patien\w*|virtue)\b",r"\b(press|button|trigger|bumper|LB|RB|LT|RT|mouse|click|F11)\b",
   r"\b(Celestial|moon|eclipse|Wade|Rabbit)\b"]]+[re.compile(r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b")]
def lint(s,w):
    for b in X: assert not b.search(s),(w,s,b.pattern)
    no_three(w,s); return s

POWER={"Thermal":"Pyre","Kinetic":"Hoarfrost","Electrostatic":"Volt","Aqua":"Aqua","Resonant":"Thrum","Gravitational":"Draw","Luminous":"Dawnlight"}
ART={"Thermal":"Flame arc","Kinetic":"Shatter slam","Electrostatic":"Lightning lunge","Aqua":"Undertow","Resonant":"Ringing blow","Gravitational":"Reeling hook","Luminous":"Dawn cut"}
# Proposed renames: build name -> name. Reasons in the doc.
RENAMES={"Thermal crack":"Steam crack","Undertow pull":"Drowning knot","Eclipse hook":"Blinding hook"}
# (a, b, build name, codex line (in-world flavour), what it does (plain, matches the build row))
T=[
 ("Thermal","Kinetic","Thermal crack","Heat on frozen flesh does what neither could alone.","A burst of steam round the foe and a deep crack in its guard."),
 ("Thermal","Electrostatic","Arc bloom","The spark finds the flame and the flame opens like a flower.","Every foe close by is thrown back and set alight."),
 ("Thermal","Aqua","Scald veil","Water thrown on fire, on purpose this time.","A cloud of steam that soaks foes nearby and blinds them for a moment."),
 ("Thermal","Resonant","Bellows","The ring breathes on the fire, and the fire answers.","Fire runs out round the foe and it reels."),
 ("Thermal","Gravitational","Ember tether","Whatever burns gets company.","The burning foe drags every foe near it into one blaze."),
 ("Thermal","Luminous","Sunfire","Dawn and flame from two hands make one noon.","Foes nearby are dazzled and catch fire."),
 ("Kinetic","Electrostatic","Glass shock","Frozen through, then struck. Glass is honest about what it is.","The foe goes rigid and its guard shatters."),
 ("Kinetic","Aqua","Deep freeze","Soaked to the bone, then the cold arrives all at once.","The foe freezes solid and the ground round it ices over."),
 ("Kinetic","Resonant","Shatterbell","Every frost has a note it can't survive.","The foe's guard breaks outright."),
 ("Kinetic","Gravitational","Ice anchor","Frozen, then held. It goes nowhere.","The frozen foe is pinned to the ground."),
 ("Kinetic","Luminous","Frost prism","Light through ice goes everywhere at once.","Every foe nearby is dazzled."),
 ("Electrostatic","Aqua","Live tide","Wet ground was always a bad place to stand.","Everyone standing near is shocked still and left charged."),
 ("Electrostatic","Resonant","Thunderclap","Charge and note go off together. The yard dogs hear it streets away.","A clap that throws every foe nearby."),
 ("Electrostatic","Gravitational","Lightning reel","The hook runs down the charge and brings back everything on the line.","Every foe nearby is reeled in and stunned for a breath."),
 ("Electrostatic","Luminous","Sunbolt","A white bolt with nowhere to hide from it.","Foes nearby are stunned and shown, even through walls."),
 ("Aqua","Resonant","Riptide ring","The note rolls the water outward like a stone in a pond.","Foes nearby are soaked and knocked back."),
 ("Aqua","Gravitational","Undertow pull","The current and the hook pull the same way.","Every foe nearby is soaked and dragged into a knot."),
 ("Aqua","Luminous","Dawn spring","Clean water and morning light. Old remedies.","Both of you are healed, and foes nearby are shown."),
 ("Resonant","Gravitational","Hammer and anvil","One pulls them in. The other is waiting.","The foe is pulled onto the blow and its guard takes a huge hit."),
 ("Resonant","Luminous","Clarion","A ringing light that carries.","Every foe nearby is shown and rattled."),
 ("Gravitational","Luminous","Eclipse hook","Dazzled, then dragged. They never see the second hand.","The dazzled foe is dragged out of its stance."),
]
TWIN_LINE={"Thermal":"Two fires make one, and it is bigger than both.","Kinetic":"Two frosts meet and the ground forgets it was ever warm.",
 "Electrostatic":"Two flashes from two sides, close enough to be one.","Aqua":"Two currents, one undertow.","Resonant":"Two notes in tune. The guard can't hold either.",
 "Gravitational":"Two hooks, one catch.","Luminous":"Two dawns at once. Nothing in the arc is hidden."}
def tandems():
    out=[]
    for a,b,name,line,does in T:
        r=dict(id=f"{a}+{b}",powers=[POWER[a],POWER[b]],arts=[ART[a],ART[b]],buildName=name,name=RENAMES.get(name,name),
               codex=lint(line,name),does=lint(does,name),banner=f"Tandem: {RENAMES.get(name,name)}",art_fx=f"KT_fx_tandem_{POWER[a][:2].lower()}_{POWER[b][:2].lower()}")
        out.append(r)
    for p in POWER:
        nm=f"Twin {ART[p].lower()}"
        out.append(dict(id=f"twin:{p}",powers=[POWER[p],POWER[p]],arts=[ART[p],ART[p]],buildName=nm,name=nm,codex=lint(TWIN_LINE[p],nm),
                        does="The same art from both of you at once lands twice as hard on the foe's guard.",banner=f"Tandem: {nm}",art_fx=f"KT_fx_tandem_twin_{POWER[p][:2].lower()}"))
    names=[r["name"] for r in out]; assert len(names)==28 and len(set(names))==28
    for r in out: assert len(r["name"])<=22 and len(r["codex"])<=90 and len(r["does"])<=90,(r["name"])
    return out
CODEX_PAGE={"title":"Tandems","intro":lint("When two of you land weave arts on the same foe, close together in time, the two arts meet. Every pair of powers makes its own tandem. The same art from both of you makes a twin.","codex"),
 "locked":"Not yet seen. Land this pair together to fill the page.","count":"{seen} of 28 seen"}
# Tutorial prompts: shown once per save to both players, never in a solo game. Glyphs beside them come from bindings.
PROMPTS=[
 ("cp_join","a second player is joining","Joining at the next quiet moment.","joining"),
 ("cp_split","the two players first walk apart","Walk apart and the screen splits. Walk back and it joins again.","split screen"),
 ("cp_steady","a partner is staggered, stunned or grabbed","Stay beside your partner and hold Use to steady them.","steady"),
 ("cp_revive","a partner goes down","Your partner is down. Stay beside them and hold Use to get them up.","revive"),
 ("cp_tether","a partner falls far behind","Too far apart. Hold to pull your partner to you.","tether pull"),
 ("cp_mark","the first weave art lands in a two-player fight","Your art marks the foe for a moment. If your partner weaves into it now, the two meet.","the tandem mark"),
 ("cp_tandem","the first tandem goes off","A tandem. Each pair of powers makes its own. Find them all in the codex.","tandems"),
 ("cp_twin","the first twin goes off","The same art from both of you makes a twin. It hits the guard twice as hard.","twins"),
 ("cp_cooldown","a third weave art lands on a foe that just took a tandem","A foe that just took a tandem needs a breath before it can take another.","tandem cooldown"),
 ("cp_keeper","the first Keeper fight with two players","A Keeper turns to whoever is nearer. Take turns being nearer.","Keepers in co-op"),
 ("cp_leave","either player leaves","Leaving at the next quiet moment. Everything you earned goes with you.","leaving"),
]
# Player-facing wording for the co-op status posts already in the build (CoopSession, CoopAssists, TandemArts).
STATUS={
 "p2_joined":"{p2} joined.","p2_left":"{p2} left. Everything they earned is saved.","p2_pad_left":"{p2}'s controller is gone. They leave at the next quiet moment.",
 "waiting":"Co-op waiting: {why}.","partner_down":"{name} is down. Stay beside them and hold Use.","partner_up":"{name} is back up.",
 "you_revived":"You got {name} back up.","revived_you":"{name} got you back up.","pulled_back":"Pulled back to {name}.","you_down":"You went down. Back in a moment.",
 "tandem":"Tandem: {tandem}",
 "why":{"combat":"a fight is on","scene":"a scene is playing","child":"this part is played alone","down":"the first player is down","menu":"a menu is open"}}
# Callouts between the two player characters. Floating talk over the speaker plus a grunt from their voice set (6 sets in the
# character creator). Short on purpose: two to six words. One per player per 6 s, never during story talk. {name} is the partner's name.
CALLOUTS={
 "partner_joins":["About time.","There you are.","Room for one more."],
 "partner_down":["{name}!","No. Get up.","Hold on, I'm coming."],
 "revive_done":["Up you get.","On your feet.","Not today."],
 "got_revived":["Owe you one.","Thanks. Again.","Back in it."],
 "steady_given":["I've got you.","Shake it off.","Breathe. Go."],
 "tether_pulled":["Keep up.","This way.","Stay close."],
 "mark_set":["Now! With me!","Hit it now!","It's open!"],
 "tandem_fired":["That worked.","Again sometime.","Did you see that?","Ha!"],
 "twin_fired":["Same thought.","Great minds.","Together!"],
 "partner_break":["It's reeling. Finish it!","Guard's gone!","Yours!"],
 "partner_finisher":["Nice.","Clean.","That's how it's done."],
 "partner_parry":["Good catch.","Saw that coming?","Lovely."],
 "perilous_on_partner":["Watch out!","Behind you!","Move!"],
 "low_health":["I need a moment.","I'm hurt.","Cover me."],
 "split_far":["Where are you?","Come find me.","I'll wait."],
 "keeper_turns":["It's on you now!","Your turn!","It wants you!"],
 "loot_shared":["Found something.","Over here.","Split it later."],
 "partner_leaves":["See you soon.","Go safe.","Next time."],
}
def holm_two():
    H="Sergeant Holm"; C="Holm's yard for two. Plays instead of the solo file while two players are in (needs coop.two)."
    def y(id,c,nodes,when,need):
        for n in nodes:
            lint(n["line"],id); [lint(o["text"],id) for o in n.get("options",[])]
        conv(id,C+" "+c,nodes[0]["id"],nodes,"sc_1_06",when,H,need=need)
    y("ob_yard2_intro","Either player near the gate calls him.",[
     N("a",H,"Two of you! Good. Stone Day bouts. Everyone gets knocked down once, and now you can pick each other up.",options=[
      O("Teach us.","yes",set=["ob.yard.on"]),O("We've had lessons.","skip",set=["ob.yard.skipped"])]),
     N("yes",H,"Two practice blades. Mind the edges. There aren't any, but mind them anyway."),
     N("skip",H,"Then you can both show me some other day. The yard's here on the way back.")],
     "Either seat passes the Guard yard gate after act1.temple.called, two players in",["act1.temple.called","coop.two"])
    y("ob_yard2_string","Lesson 1. Either player's string completes it.",[
     N("a",H,"Swing. Swing again before the first one's done. And again. Both of you, and don't hit each other.",next="b"),
     N("b",H,"Three in a row, the last one heavy. That's a string. Stop halfway and it starts over. Watch each other's rhythm. Everyone has one.")],
     "First swing in the yard with ob.yard.on, two players in",["ob.yard.on","coop.two"])
    y("ob_yard2_parry","Lesson 2. The knight swings at whoever is nearer.",[
     N("a",H,"Now he swings at you. Whoever he's facing, meet his blade right as it lands. The other one, watch the timing.",next="b"),
     N("b",H,"Too early and you're waving. Too late and you're on the floor. Right on the ring of it.")],
     "After the first full string, two players in",["ob.yard.on","coop.two"])
    y("ob_yard2_break","Lesson 3. After the first parry by either player.",[
     N("a",H,"See him rock? Clean hits wear his guard down, and a parry wears it most. Two of you wear it twice as fast.",next="b"),
     N("b",H,"One keeps him busy, the other gets round the side. When his guard goes, he reels.")],
     "After the first parry in the yard, two players in",["ob.yard.on","coop.two"])
    y("ob_yard2_finish","Lesson 4. The knight is broken.",[
     N("a",H,"He's open. Finish him, whoever's closer. Don't both swing. Somebody always gets clipped.",next="b"),
     N("b","Sparring knight","...Ow. Both of you? Really?")],
     "The first time the sparring knight is broken, two players in",["ob.yard.on","coop.two"])
    y("ob_yard2_wall","Lesson 5. The cracked panel.",[
     N("a",H,"Last thing. That panel's rebuilt stone, and it's cracked. Hit it hard enough and it comes down. Hit it together and it comes down faster.",next="b"),
     N("b",H,"The old grey stone round the temple never breaks. Learn to tell them apart.",options=[O("Break the panel.","c",set=["ob.yard.done"])]),
     N("c",H,"There. Now go and put your hands on a rock. Come back and tell me if anything happened.")],
     "After the finisher lesson, two players in",["ob.yard.on","coop.two"])
    y("ob_yard2_after","Back past the yard after the Awakening, two players in. The one hint about tandems before the first one.",[
     N("a",H,"Look at the pair of you. Something's changed. Don't tell me, I can see it.",next="b"),
     N("b",H,"Old soldier's advice. When two of you hit the same thing at the same moment, with whatever you've got in your hands, it hits harder than both. Try it.")],
     "Passing the yard after a1_awaken, two players in",["aging.adult","coop.two"])
YARD_PROMPTS=[
 ("yp_two_blades","Holm's yard, two players","Each of you has a practice blade. Hits here are soft.","the yard for two"),
 ("yp_either","Holm's yard, two players","Either of you can finish a lesson. You don't both need to.","shared lessons"),
 ("yp_steady","Holm's yard, a player knocked down","Knocked down? Your partner can stay beside you and hold Use to get you up faster.","steady"),
 ("yp_flank","Holm's yard, break lesson","Get round the side while your partner holds the knight's attention.","flanking"),
]
def main():
    tn=tandems()
    pr=[dict(id=i,trigger=t,text=lint(x,i),teaches=k) for i,t,x,k in PROMPTS]
    yp=[dict(id=i,where=w,text=lint(x,i),teaches=k) for i,w,x,k in YARD_PROMPTS]
    def walk(o,w):
        if isinstance(o,str): lint(o,w)
        elif isinstance(o,dict): [walk(v,w+"/"+k) for k,v in o.items()]
        elif isinstance(o,list): [walk(v,w) for v in o]
    walk(STATUS,"status"); walk(CALLOUTS,"callouts")
    for k,v in CALLOUTS.items():
        for s in v: assert len(s.split())<=6,(k,s)
    holm_two()
    J=dict(schemaVersion=1,draft=True,state="DRAFT, story thread (Claude) 2026-12-03",
      about="Co-op text. Tandems are keyed to Coop/TandemArts.cs (id = the two Polarity names as TandemArts.Key builds them; twin:<Polarity> for echoes). 'name' is the name to show; 'buildName' is the name in the code today (three renames proposed). Prompts show once per save to both players, never solo, with the player's own control glyph beside 'Use' and 'hold'. Callouts are floating talk over the speaking player plus a grunt from their voice set, at most one per player per 6 s, never during story talk.",
      source="Claude/scripts/coop_text.py; tandem list from the co-op thread (TandemArts.cs, v9-coop-int patch 0011)",
      tandems=tn,renames=RENAMES,codexPage=CODEX_PAGE,prompts=pr,yardPrompts=yp,callouts=CALLOUTS,status=STATUS,
      buildAsk="Set story flag coop.two while a second player is in (clear it when they leave), so Holm's yard plays the ob_yard2_* files instead of ob_yard_*.")
    for d in [os.path.join(ROOT,"scripts/text"),MIR+"/scripts/text"]:
        os.makedirs(d,exist_ok=True); json.dump(J,open(os.path.join(d,"coop_text.json"),"w"),indent=1,ensure_ascii=False)
    write([MIR+"/scripts/coop_talk",os.path.join(HERE,"coop_talk")],"Co-op talk: Holm's yard for two, when each file plays","PLAY_WHEN.md")
    md(J)
    print("tandems",len(tn),"prompts",len(pr)+len(yp),"callout events",len(CALLOUTS),"lines",sum(len(v) for v in CALLOUTS.values()))
def md(J):
    L=["POSITION Co-op text v1 (Claude): OPTION, paper only. Names, codex lines and tutorial prompts for the 28 tandem moves, callouts between the two player characters, Holm's yard for two, and wording for the co-op status posts. Tandems follow the co-op thread's built list; three renames are proposed. Luna owns final wording.\n",
       "# Co-op text v1 (DRAFT)\n",
       "Claude · 2026-12-03. Data: `Claude/scripts/text/coop_text.json` and the talk files in `Claude/scripts/coop_talk/`, generated by `Claude/scripts/coop_text.py`. Tandem list: `Coop/TandemArts.cs` (co-op thread, 21 pairs and 7 twins). Art: Co-op tandem moves looks v1 (https://claude.ai/artifact/Nk5EnFkzd9iAUyssS36ccm), which already uses the build's names.\n",
       "## Tandems\n",
       "The banner reads **Tandem: <name>**. The codex line is the flavour on the Tandems codex page; the second line says what it does, matching the build row.\n",
       "| Powers | Arts that meet | Name | Codex | What it does |","|---|---|---|---|---|"]
    for r in J["tandems"]:
        nm=f"**{r['name']}**"+(f" (build: {r['buildName']})" if r["name"]!=r["buildName"] else "")
        L.append(f"| {' + '.join(r['powers'])} | {' + '.join(r['arts'])} | {nm} | {r['codex']} | {r['does']} |")
    L+=["","### Proposed renames\n",
        "- **Thermal crack → Steam crack.** \"Thermal\" is a code word for Pyre and Hoarfrost together; players never see it. Steam is what the move makes.",
        "- **Undertow pull → Drowning knot.** Undertow is already Aqua's own weave art, so its twin is \"Twin undertow\". Two moves named Undertow would blur in the codex.",
        "- **Eclipse hook → Blinding hook.** An eclipse needs a moon, and the moon is on the spoiler guard. Blinding says what it does.",
        "The build's names still work: the data keeps both, and the art kit's effect ids don't change.\n",
        "### Codex page\n",f"**{J['codexPage']['title']}.** {J['codexPage']['intro']}\n",f"Unseen entry: \"{J['codexPage']['locked']}\" Counter: \"{J['codexPage']['count']}\"\n",
        "## Tutorial prompts\n","Shown once per save to both players, never in a solo game. The game puts the player's own control glyph beside **Use** and **hold**.\n",
        "| Id | When | Text |","|---|---|---|"]
    for p in J["prompts"]: L.append(f"| `{p['id']}` | {p['trigger']} | {p['text']} |")
    L+=["","## Holm's yard for two\n",
        "Holm's lines when two players are in. They replace the solo files one for one (same lessons, same flags), so the build's yard code only picks the file. **Build ask:** set the story flag `coop.two` while a second player is in, and clear it when they leave.\n"]
    for fid in ["intro","string","parry","break","finish","wall","after"]:
        L.append(f"- `ob_yard2_{fid}.json`")
    L+=["","Sample, the intro: *\"Two of you! Good. Stone Day bouts. Everyone gets knocked down once, and now you can pick each other up.\"* The after file carries the one hint about tandems before the first one fires: *\"When two of you hit the same thing at the same moment, with whatever you've got in your hands, it hits harder than both. Try it.\"*\n",
        "**Yard prompt cards:**\n"]+[f"- `{p['id']}`: {p['text']}" for p in J["yardPrompts"]]
    L+=["","## Callouts between the two players\n",
        "The player isn't voiced, so these are floating talk over the speaking player, with a grunt from the voice set they chose in the character creator. Two to six words. At most one per player every 6 s, and never during story talk. They follow the Talk in fights setting: Fewer drops the ones marked as chatter (tandem, twin, partner parry, partner finisher, loot).\n",
        "| Event | Lines |","|---|---|"]
    for k,v in J["callouts"].items(): L.append(f"| `{k}` | {' / '.join(v)} |")
    L+=["","## Co-op status posts\n","Player-facing wording for the posts the build makes today (`CoopSession`, `CoopAssists`, `TandemArts`). Names replace \"Player 1\" and \"Player 2\" where the build knows them.\n","| Key | Text |","|---|---|"]
    for k,v in J["status"].items():
        if isinstance(v,str): L.append(f"| `{k}` | {v} |")
    L+=["","Waiting reasons: "+"; ".join(f"`{k}` \"{v}\"" for k,v in J["status"]["why"].items())+".\n",
        "## Friction\n",
        "- **The names are the co-op thread's**, kept wherever they read well. Only three change, and the build can keep its own names until Oriid or Luna picks.",
        "- **The status posts name inputs today** (\"Hold Use\", F11). The text here keeps \"hold Use\" with the glyph beside it and drops the key names.",
        "- **The yard for two needs one flag** (`coop.two`); everything else already exists.",
        "- **Callouts give the player a few words.** The player isn't voiced; these are captions with a grunt. If Oriid wants the player wordless, drop the callout table and keep the grunts."]
    t="\n".join(L)+"\n"
    for d in [os.path.join(ROOT,"story"),MIR+"/story"]:
        os.makedirs(d,exist_ok=True); open(os.path.join(d,"Coop_text_v1_OPTION.md"),"w").write(t)
main()
