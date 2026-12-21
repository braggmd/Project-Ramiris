#!/usr/bin/env python3
"""The People page: an in-game who's-who that fills in as the story goes. Coordinator relay 2026-12-03 22:25Z ("keep
going with the next highest-value gap"). Nothing player-facing named the cast: the build has 60+ speakers and no page
that says who they are. Each entry has stages. Stage one opens when a talk file with one of the entry's speaker names
first plays (new flag people.met.<id>, set from the speaker list), later stages open on flags the build already sets.
Hidden entries show no slot until met. The first stage of every visible entry passes the spoiler guard; later stages
open only after the thing they name has happened.
Writes scripts/text/people_codex.json and story/People_codex_v1_OPTION.md, mirrors to project files. DRAFT, Claude."""
import json, os, re, sys, shutil
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import no_three
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE); MIR="/mnt/project-files/v9-plan"
SPOIL=re.compile(re.search(r'^SPOIL=r"(.*)"$',open(os.path.join(HERE,"tips_and_grammar.py")).read(),re.M).group(1))
X=[re.compile(p,re.I) for p in [r"\bcombo\b",r",\s*not\s+\w+",r"\bnot\s+\w+,\s*but\b",r"\bfavou?r\b",r"\bcolor\b",r"lamp-bearer",r"\bposture\b",
   r"\b(temperance|chastity|diligence|kindness|charity|humility|patien\w*|virtues?)\b",r"\b(press|button|trigger|bumper|LB|RB|LT|RT|mouse|click)\b",
   r"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b",r"\bblood\w*\b|\bgore\b",r"\bvestal\b"]]
ERR=[]
def lint(s,w,spoil_ok=False):
    try:
        for b in X: assert not b.search(s),(w,s,b.pattern)
        if not spoil_ok: assert not SP(s),(w,s,"spoiler")
        no_three(w,s); assert len(s)<=160,(w,len(s))
    except AssertionError as ex: ERR.append(ex)
    return s
def SP(s): return SPOIL.search(s)

GROUPS=[("companions","Companions"),("household","Your household"),("city","The city"),("remembered","Remembered"),
        ("regions","Out in the regions"),("cult","The Cult"),("old_castle","The Old Castle"),("well","The Listening Well"),("past","Long ago")]
E=[]
def p(i,g,name,speakers,stages,hidden=False): E.append(dict(id=i,group=g,name=name,speakers=speakers,stages=stages,hidden=hidden))
M=lambda i:f"people.met.{i}"
# stage tuples: (gate, text) or (gate, text, new name)
p("saiya","companions","Saiya",["Saiya"],[
 ("companion.saiya.met","A wandering merchant in a hooded travel cloak. Polite and guarded, with a silver tongue for prices."),
 ("companion.saiya.joined","She travels with you now. Her Aqua heals, and she knows what power costs the one who carries it."),
 ("companion.saiya.loyal","She has stopped turning the crescent pin at her collar when she talks to you."),
 ("companion.saiya.oath","She swore an oath to you. She keeps what she swears.")])
p("rhen","companions","Rhen Windmane",["Rhen Windmane","Rhen"],[
 ("companion.rhen.met","A rider of the Windborne Clans who laughs at danger."),
 ("companion.rhen.recruited","He rides with you. His Volt lance has a hook for pulling people out of trouble."),
 ("companion.rhen.loyal","He used to check the sky before he answered you. Now he just answers."),
 ("companion.rhen.oath","He swore an oath to you, Clan fashion, on the open grass.")])
p("kaelin","companions","Kaelin Windreed",["Kaelin Windreed","Kaelin"],[
 ("companion.kaelin.met","A soft-spoken reader of Whisper Shards from the Whispering Groves."),
 ("companion.kaelin.recruited","She travels with you. The shards at her wrist chime when memories are near."),
 ("companion.kaelin.loyal","She no longer covers the shards with her hand when you speak."),
 ("companion.kaelin.oath","She swore an oath to you, then asked to hear yours back.")])
p("lirael","companions","Lirael Mossvein",["Lirael Mossvein","Lirael"],[
 ("companion.lirael.met","A tall woman of the Verdant Veil, with living vines grown into the seams of her leathers."),
 ("companion.lirael.recruited","She travels with you and keeps every green thing she passes alive."),
 ("companion.lirael.loyal","She touches your door frame the way she touches trees."),
 ("companion.lirael.oath","She swore an oath to you over a living root.")])
p("wade","companions","Wade Merrick",["Wade Merrick","Wade"],[
 ("campaign.wade.first_meeting","A hardened knight in dark plate who fights for the Cult. He never speaks."),
 ("companion.wade.loyal","He walks with you now. He still doesn't speak, but he holds a wound closed for you longer than he needs to."),
 ("companion.wade.oath","He gave you his oath with a nod and a gauntlet on your shoulder.")],hidden=True)
p("brin","household","Brin Calder",["Brin Calder","Brin"],[
 (M("brin"),"A Guard veteran with a limp from an old stair fall. The jokes always come a beat late."),
 ("household.brin","Your household. Brin taught you a stance, and that running the right way is half of soldiering.")])
p("pell","household","Esen Pell",["Esen Pell"],[
 (M("pell"),"A clerk with ink on one thumb who counts out loud."),
 ("household.pell","Your household. Esen taught you sums, and what a ledger hides.")])
p("rook_vane","household","Rook Vane",["Rook Vane"],[
 (M("rook_vane"),"Thin and quick-handed, in a coat with too many pockets. Every answer is a question."),
 ("household.rook","Your household. Rook taught you a lie, and when to tell it.")])
p("tovik","household","Tovik Reed",["Tovik Reed"],[
 (M("tovik"),"Quiet, always in a doorway. Says yes with a whistle."),
 ("household.tovik","Your household. Tovik taught you a hiding place, and how to be still in it.")])
p("katrina","city","Katrina Novák",["Katrina","Katrina Novák"],[
 (M("katrina"),"The Guard clerk who got you up the Citadel stair on Festival night."),
 ("wade.thread","She keeps asking after one name in the Guard's books. She straightens papers when she's upset."),
 ("companion.wade.loyal","Wade came home. She has stopped straightening papers.")])
p("aldric","city","Aldric Sterling",["Aldric Sterling"],[
 ("king_finger.sterling.met","Commander of the King's Guard, in a sun cuirass and red cape. He counts the exits of every room he enters."),
 ("king_finger.sterling.dead","He held the Citadel stair to the end.")])
p("holt","city","Garran Holt",["Garran Holt"],[
 (M("holt"),"The Guard's drillmaster, with a mace and a whistle. Spars with anyone who asks."),
 ("king_finger.holt.sparred","You sparred. The verdict: you drop your guard on the left.")])
p("brand","city","Sela Brand",["Sela Brand"],[
 (M("brand"),"Field captain of the King's Guard. Her lance is touched with Volt."),
 ("king_finger.brand.dead","She fell on the east wall when the Beasts came.")])
p("holm","city","Sergeant Holm",["Sergeant Holm"],[
 (M("holm"),"A guard post sergeant who runs the training yard and hands out honest work.")])
p("katrina_none","city","",[],[])  # placeholder removed below
p("horne","remembered","Tamsin Horne",[],[("king_finger.names_heard","The King's herald. Killed on the Dais on Festival night.")])
p("arden","remembered","Pip Arden",[],[("king_finger.names_heard","A message runner of sixteen. Killed on the Dais, shielding the herald.")])
p("fane","remembered","Nell Fane",[],[("king_finger.names_heard","A novice in plain clothes on the Dais. Hers was the first thrown knife of its kind you saw."),
 ("king_finger.fane.knife_taken","You carry her knife.")])
p("edda","regions","Edda Lorn",["Edda Lorn"],[
 (M("edda"),"A guide in the Ice Dungeon, frozen where she waited."),
 ("labyrinth.hoarfrost.keeper","The ice let her go. She said it was only how long she waited.")])
p("khaness","regions","Khaness Stormrider",["Khaness Stormrider"],[(M("khaness"),"Leader of the Windborne Clans of the Endless Reach. Respect is the price of everything.")])
p("silverwhisper","regions","Matron Silverwhisper",["Matron Silverwhisper"],[(M("silverwhisper"),"Head of the Grove Wardens, who keep the Whisper Shards safe.")])
p("thornwhisper","regions","Elder Thornwhisper",["Elder Thornwhisper"],[(M("thornwhisper"),"Elder of the Verdant Kin, who tend the Verdant Heart.")])
p("cassius","cult","Cassius",["Cassius Thorne","Cassius"],[
 ("cassius.heard","The Archon. He spoke at the Festival, and three of the King's Guard died on the Dais."),
 ("campaign.cassius.dead","He had waited a very long time. It ended with you.")],hidden=True)
p("almoner","cult","Ysolde Varn",["Ysolde Varn"],[
 (M("almoner"),"Benefactor of the relief halls. She remembers every child's name. \"Eat first. Talk after.\""),
 ("people.met.almoner_title","The Cult's Almoner. Her halls fed the city, and fed the rite.","Ysolde Varn, the Almoner"),
 ("campaign.priest.dead.almoner","She is dead."),("campaign.priest.spared.almoner","You let her go. Her letters still come.")])
p("chandler","cult","Mathilde Saur",["Mathilde Saur"],[
 (M("chandler"),"A careful official with a ledger under one arm. She counts what the city can afford."),
 ("people.met.chandler_title","The Cult's Chandler. She rations the city's power until the streets go dim.","Mathilde Saur, the Chandler"),
 ("campaign.priest.dead.chandler","She is dead."),("campaign.priest.spared.chandler","You let her go.")])
p("shepherd","cult","Radomir Kessel, the Shepherd",["Radomir Kessel, the Shepherd"],[
 (M("shepherd"),"The Cult's beastmaster. He calls himself the servant of everything he tends."),
 ("campaign.priest.dead.shepherd","He is dead."),("campaign.priest.spared.shepherd","You let him go.")],hidden=True)
p("mender","cult","Baltasar Ondrák, the Mender",["Baltasar Ondrák, the Mender"],[
 (M("mender"),"A gentle healer in a rubber apron who hums to his hybrids."),
 ("campaign.priest.dead.mender","He is dead."),("campaign.priest.spared.mender","You let him go.")],hidden=True)
p("reader","cult","Konstantin Ruhl, the Reader",["Konstantin Ruhl, the Reader"],[
 (M("reader"),"A soft-spoken scholar with ink-black fingertips who cites his sources."),
 ("campaign.priest.dead.reader","He is dead."),("campaign.priest.spared.reader","You let him go.")],hidden=True)
p("vale","old_castle","Dame Ysra Vale",["Dame Ysra Vale"],[
 (M("vale"),"The veiled knight who invited you in. She heads an order that keeps out of sight."),
 ("king_finger.vale.dead","She died where she stood, at the Seal Break.")],hidden=True)
p("mask","old_castle","Orren Mask",["Orren Mask"],[
 (M("mask"),"The order's hunter of Cult cells. Twenty years, and never a priest caught."),
 ("king_finger.mask.told","You told him about the ring. He broke it."),
 ("king_finger.mask.ring_used","You kept his ring's secret, and used it.")],hidden=True)
p("wren","old_castle","Brother Callum Wren",["Brother Wren"],[(M("wren"),"The order's archivist. He keeps the First King's real letters.")],hidden=True)
p("hesk","old_castle","Hesk",["Hesk"],[(M("hesk"),"Keeper of the jail island, on a chain of keys."),("king_finger.hesk.jail_opened","Hesk opened the jail when you asked.")],hidden=True)
p("hesper","well","Hesper",["Hesper"],[(M("hesper"),"Keeper of the Listening Well. Out there they judge your deeds. Down here she reads what's under them.")],hidden=True)
p("irena","well","Elder Irena Havel",["Elder Irena Havel"],[(M("irena"),"A council elder of her people. Old and small, and she hears everything.")],hidden=True)
p("first_king","past","The First King",["The First King","First King"],[("campaign.awakened","The first of the Kings, long gone. You saw him when your hand touched the stone.")])
E=[e for e in E if e["id"]!="katrina_none"]

out=[]
for e in E:
    lint(e["name"],e["id"],e["hidden"])
    st=[]
    for k,s in enumerate(e["stages"]):
        gate,text=s[0],s[1]
        lint(text,f"{e['id']}#{k}",spoil_ok=e["hidden"] or k>0)
        d={"gate":gate,"text":text}
        if len(s)>2: d["name"]=lint(s[2],e["id"],True)
        st.append(d)
    o=dict(id=e["id"],group=e["group"],name=e["name"],stages=st)
    if e["speakers"]: o["speakers"]=e["speakers"]
    if e["hidden"]: o["hidden"]=True
    out.append(o)
for x in ERR: print("LINT",x)
assert not ERR
UI={"title":"People","count":"{met} people met","locked":"Not yet met","newLine":"New in People: {name}"}
for k,v in UI.items(): lint(v,"ui."+k)
data={"schemaVersion":1,"status":"DRAFT","source":"Claude/scripts/people_codex.py",
 "note":"Stage one opens on its gate. A gate of the form people.met.<id> is new: the game sets it the first time a talk file whose speaker matches one of the entry's speakers plays. Later stages show below the earlier ones. A stage with name renames the entry from then on. Hidden entries show no slot until their first stage opens. The page carries into New Game+.",
 "groups":[dict(id=a,name=b) for a,b in GROUPS],"ui":UI,"entries":out}
pj=os.path.join(HERE,"text/people_codex.json"); json.dump(data,open(pj,"w"),indent=1,ensure_ascii=False)

new=sorted({s["gate"] for o in out for s in o["stages"] if s["gate"].startswith("people.met.")})
L=["POSITION People page v1 (Claude): OPTION, paper only. An in-game who's-who that fills in as the story goes, keyed to the build's speaker names and story flags.","",
 "# People page v1 (DRAFT)","",f"Claude · 2026-12-03. Data: `Claude/scripts/text/people_codex.json` ({len(out)} people). Re-run `python3 Claude/scripts/people_codex.py`.","",
 "## Why","","The build has more than 60 named speakers and no page that tells the player who anyone is. The Foe Codex covers what you fight. This covers who you talk to.","",
 "## How it works","",
 "- **Stages.** Each person opens with one line and gains lines as the story moves. Later lines sit under the earlier ones, so the page reads as a short history.",
 "- **Gates.** Most stages use flags the build already sets (`companion.*`, `household.*`, `king_finger.*`, `campaign.priest.*`, `cassius.heard`, `campaign.awakened`).",
 f"- **New flags ({len(new)}):** `people.met.<id>`. The game sets one the first time a talk file plays whose speaker is on that entry's `speakers` list. The two title flags (`people.met.almoner_title`, `people.met.chandler_title`) fire on the speaker names with the title (`Ysolde Varn, the Almoner`, `Mathilde Saur, the Chandler`).",
 "- **Renames.** The Almoner and the Chandler first appear under their own names. The entry takes the title only when the player hears it.",
 f"- **Hidden** ({sum(1 for o in out if o.get('hidden'))}): Wade, Cassius, three priests seen first by title, the Old Castle four and the Listening Well two. They show no slot until met.",
 "- **Spoiler check.** The first line of every visible entry passes the spoiler guard. Later lines name what has already happened, so they open after it.",
 "- **New Game+:** the page carries over.","",
 "## Entries",""]
for gid,gname in GROUPS:
    rows=[o for o in out if o["group"]==gid]
    if not rows: continue
    L+=[f"### {gname}","","| Person | Gate | Line |","|---|---|---|"]
    for o in rows:
        for k,s in enumerate(o["stages"]):
            nm=(o["name"]+(" *(hidden)*" if o.get("hidden") else "")) if k==0 else ("↳ "+s["name"] if "name" in s else "↳")
            L.append(f"| {nm} | `{s['gate']}` | {s['text']} |")
    L.append("")
L+=["## For the game thread","",
 "- When `Converse` starts a file, set `people.met.<id>` for every entry whose `speakers` holds the speaker name, then show `ui.newLine` once.",
 "- Show stages in order, each only when its gate holds. A stage with `name` renames the entry.",
 "- The build still holds `campaign.priest.*.vestal` flags. The Vestal was cut, so the page has no entry for her.","",
 "## Guesses (minor calls, Claude)","",
 "- Every line is mine, written from the Character bible, the King's hands note and the companions note.",
 "- Left out on purpose: the keepers of the guarded places, Veneer and the Sixth King. Their story isn't settled enough to write a safe line. Shopkeepers and one-scene speakers are also left out.",
 "- The Prologue dead are under Remembered and open when the player hears their names on the names stair.",
 "- The household parents get no pronouns, because the notes don't give them.",""]
dp=os.path.join(ROOT,"story/People_codex_v1_OPTION.md"); open(dp,"w").write("\n".join(L))
for f in (pj,dp):
    r=os.path.relpath(f,ROOT); os.makedirs(os.path.dirname(os.path.join(MIR,r)),exist_ok=True); shutil.copy(f,os.path.join(MIR,r))
print(len(out),"people;",len(new),"new flags")
