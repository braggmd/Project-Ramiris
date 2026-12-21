# Boss encounter scripts for the Cinder Warden rebuild and the seven labyrinth Keepers (2026-12-03, coordinator relay 20:10Z).
# Built for the combat pass (systems/Combat_weapons_and_weave_v1_OPTION.md): break bar, parries, crushing blows, weave arts.
# Intros are talk files (scripts/boss_fights/); fight lines are event-keyed data in scripts/encounters/boss_fight_lines_v1.json.
# The existing per-move lines (scripts/boss_talk/bs_keeper_*) stay as they are and play on the move tells. DRAFT.
import json, os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import N, O, conv, write, BAD
HERE=os.path.dirname(os.path.abspath(__file__)); ROOT=os.path.dirname(HERE)
X=BAD+[re.compile(p,re.I) for p in [r"\bfavou?r\b",r"\bcolor\b",r"\bposture\b",r"\b(temperance|chastity|diligence|kindness|charity|humility|patience|patient)\b",r"\b\w+, \w+,? and \w+\b"]]
def lint(s,w):
    for b in X: assert not b.search(s),(w,s)
EVENTS={"phase_2":"The first ward re-form (about 66 percent health).","phase_3":"The second re-form (about 33 percent).",
 "parried":"The player parries one of its swings.","broken":"Its break bar fills; it reels for its stagger time.",
 "last_quarter":"Health under 25 percent.","player_down":"The player falls; plays over the retry fade.","finished":"A crushing blow or finisher ends the fight.",
 "defeat":"The defeat line already in scripts/boss_talk (bs_keeper_<id>_defeat), copied here so the fight has one source."}
K={
"cinder_warden":dict(name="The Cinder Warden",lab="Pyre",
 intro=[("Narration","Six braziers burn round a pit of ash. Something in the ash stands up, wearing the fire like a coat."),
        ("The Cinder Warden","Another flame come to feed me. Good. I'm always hungry.")],
 lines=dict(phase_2="Your fire is mine now. Bring steel, if you have any.",
  phase_3="Light the braziers. Light them! ...Who put them out?",
  parried=["You turned it. Again, then.","Quick hands. Quick hands burn first."],
  broken=["My embers. They're scattering.","Hold. Hold, damn you!"],
  last_quarter="So little left to burn.",
  player_down="Get up. The lamps can wait. So can I.",
  finished="Ash. Only ash. That's all I was.",
  defeat="Go up the stair. Light only what you must."),
 notes="Rebuild: phase 1 any answer; phase 2 the blade-only ward, so the line points at steel; braziers heal the ward, so phase 3 begs for them. A parry or blade wear breaks the phase 2 ward."),
"rime_bride":dict(name="The Rime Bride",lab="Hoarfrost",
 intro=[("Narration","A woman of ice waits at the end of a bridge, veil down, very still."),
        ("The Rime Bride","Step when I step. Strike when I strike. That's the vow.")],
 lines=dict(phase_2="You're learning my steps. I've learned yours.",
  phase_3="Say something new. Anything. I'm tired of hearing myself.",
  parried=["Faithless. And quick.","You broke the rhythm. Good."],
  broken=["The veil. It's cracking.","Not yet. I'm not done waiting."],
  last_quarter="Is it over? Have you come to take me home?",
  player_down="Again. Every bride gets a second walk.",
  finished="There. Something kept, at last.",
  defeat="It's done. It's kept. Take it with you."),
 notes="She copies the player's last move one beat late; the lines nudge the player to vary."),
"linesman":dict(name="The Linesman",lab="Volt",
 intro=[("Narration","Cables sag between six switches. A figure in a lineman's harness hangs from the highest one, mending."),
        ("The Linesman","Mind the wire. I've only just fixed it. Again.")],
 lines=dict(phase_2="You cut it. I'll splice it. That's the job.",
  phase_3="Six switches. One of me. Somebody has to finish.",
  parried=["Clean break. I'll mend that too.","Steady hand. Shame to waste it."],
  broken=["The current's gone out of me.","Short. I've shorted."],
  last_quarter="I never once finished the line.",
  player_down="Back on the ladder. Everyone falls off once.",
  finished="Power's off. Finally, it's off.",
  defeat="The line holds. Finish the rest."),
 notes="Cut his circuits faster than he mends them. Wet floors carry his strikes."),
"drowned_mercy":dict(name="The Drowned Mercy",lab="Aqua",
 intro=[("Narration","Black water fills the basins. In the deepest one, a woman sits with her hands over a wound that will not close."),
        ("The Drowned Mercy","Are you hurt? Come here. Come closer. I'll make it stop.")],
 lines=dict(phase_2="Hold still. It only stings for a moment.",
  phase_3="Why won't you let me help you?",
  parried=["You pushed my hand away. Everyone does.","Gently. Please, gently."],
  broken=["I can't feel my hands.","The water's so cold now."],
  last_quarter="I remember. I was meant to guard something.",
  player_down="Rest. Rest. I'll be here when you wake.",
  finished="Quiet water. At last.",
  defeat="Clean. I'd forgotten what clean felt like. Thank you."),
 extra=dict(basins_cleaned="The basins run clear. She looks at her hands, then lies back in the water and sleeps."),
 notes="Two ways to win: defeat her, or clean the poisoned basins while dodging. The basins line ends that path."),
"bellwright":dict(name="The Bellwright",lab="Thrum",
 intro=[("Narration","Three great bells hang in the roots. Under them, a ringer as tall as three men waits for the beat, his hands rope-burned."),
        ("The Bellwright","Listen first. Then ring. Most never learn the first part.")],
 lines=dict(phase_2="Faster now. Keep up.",
  phase_3="All three bells. All at once. Hear it!",
  parried=["On the beat. Good ears.","You answered. Nobody answers."],
  broken=["Out of time. I'm out of time.","The rope. I've dropped the rope."],
  last_quarter="One more peal. Let me have one more.",
  player_down="You rang early. Start again. Count with me.",
  finished="Silence. Listen to it. Isn't it something?",
  defeat="The last ring fades. Somewhere in the trees, the Sixth King's story ends."),
 notes="Strike on the beat to break wards; the music carries the tells."),
"last_listener":dict(name="The Last Listener",lab="Draw",
 intro=[("Narration","At the bottom of the well, an old Listener sits by a small fire. The dark around you leans in slow as a held breath."),
        ("The Last Listener","Sit. It's a long one. If the dark pulls, let it pull. It only wants to hear too.")],
 lines=dict(pull_rises="Still there? Good. This next part is the hard part.",
  pull_strong="Hold on. Nearly there. Hold on to me.",
  stood_up="Going? ...That's all right. Most do. Come back for the end, if you can.",
  came_back="You came back. I saved your place.",
  finished="That's all of it.",
  defeat="That's all of it. Now someone up there knows."),
 notes="Not a fight. The pull grows while she talks; leaving early is allowed and noticed. Events here: pull_rises, pull_strong, stood_up, came_back, finished."),
"kings_shadow":dict(name="King's Shadow",lab="Dawnlight",
 intro=[("Narration","The tomb's light swings slowly round the room like the hand of a clock. Where it does not reach, a shape stands up in your own stance."),
        ("King's Shadow","You walked a long way to fight yourself. Let's see which of us learned more.")],
 lines=dict(phase_2="Every power you carry, I carry. Pick one. I'll pick its twin.",
  phase_3="No more tricks. Steel. Just steel.",
  parried=["He used to do that. You do it better.","There. That's the turn I never made."],
  broken=["The light. It's found me.","Not in the light. Not yet."],
  last_quarter="Wait for it. The light always comes round.",
  player_down="You struck first. So did he. Every time.",
  finished="It's quiet. He can sleep now.",
  defeat="The light finds the floor. It's quiet now. He can sleep."),
 notes="Breaks only count in the light; the last phase drops the ward and is blade and parry only."),
}
for k,d in K.items():
    for w,l in d["intro"]: lint(l,(k,"intro"))
    for e,v in list(d["lines"].items())+list(d.get("extra",{}).items()):
        for l in (v if isinstance(v,list) else [v]): lint(l,(k,e))
    conv(f"bf_{k}_intro",f"Boss intro, {d['name']} ({d['lab']} Keeper). Plays once before the fight; skipped on retry. Short so the fight starts fast.","a",
         [N("a",d["intro"][0][0],d["intro"][0][1],next="b"),N("b",d["intro"][1][0],d["intro"][1][1])],
         f"Labyrinth ({d['lab']})",f"Entering the {d['lab']} Keeper's arena, first time only",d["name"])
write(["/mnt/project-files/v9-plan/scripts/boss_fights",os.path.join(HERE,"boss_fights")],"Keeper fight intros: when each plays","PLAY_WHEN.md")
out=dict(schemaVersion=1,draft=True,status="DRAFT, story thread (Claude) 2026-12-03",
 about="Event-keyed lines for the seven labyrinth Keepers. One line per event; where a list is given, pick one at random. Never more than one Keeper line every 5 s, and the per-move lines in scripts/boss_talk win when both would play.",
 events=EVENTS,keepers={k:dict(name=d["name"],labyrinth=d["lab"],intro=f"bf_{k}_intro",lines=d["lines"],**({"extra":d["extra"]} if "extra" in d else {}),notes=d["notes"]) for k,d in K.items()})
json.dump(out,open(os.path.join(HERE,"encounters","boss_fight_lines_v1.json"),"w"),indent=1,ensure_ascii=False)
L=["POSITION Keeper fight scripts v1 (Claude): OPTION, paper only. Not canon. Luna owns final wording.","","# Keeper fight scripts: the Cinder Warden rebuild and the seven Keepers (DRAFT)","",
 "Claude · 2026-12-03. Written for the combat pass. The intros are talk files in `scripts/boss_fights/`, and the fight lines are in `scripts/encounters/boss_fight_lines_v1.json`, both made by `scripts/boss_fights.py`. The per-move lines in `scripts/boss_talk/` are kept and win when both would play.","",
 "| Event | When |","|---|---|"]+[f"| `{k}` | {v} |" for k,v in EVENTS.items()]
for k,d in K.items():
    L+=["",f"## {d['name']} ({d['lab']})","",f"*{d['notes']}*",""]
    for w,l in d["intro"]: L.append(f"- Intro, {w}: \"{l}\"")
    for e,v in list(d["lines"].items())+list(d.get("extra",{}).items()):
        L.append(f"- `{e}`: "+" / ".join(f"\"{x}\"" for x in (v if isinstance(v,list) else [v])))
open(os.path.join(ROOT,"story","Keeper_fight_scripts_v1_OPTION.md"),"w").write("\n".join(L)+"\n")
print("keepers",len(K))
