import json, os
T={"schema":"ramiris.personal_step.draft-1","status":"OPTION, DRAFT. Placeholder lines; Luna owns wording. The game fills {tokens} from the save and the play profile.",
"rules":[
 "Each labyrinth has two sides [Oriid Direct - 16:38 - 12/02/2026]: the King's Trial is the virtue side, and this step is the Awakening side, the anti-virtue: the room stages the player's own sin of that pair. It opens behind the King's Trial once that element's tree is at tier 5 (Pentagram v2.2a); a power carried into New Game+ at tier 5 opens both sides in one visit. Otherwise the door shows the 'locked' line.",
 "The game picks the FIRST source in the list whose selector finds something in this save. If none match, it uses the fallback.",
 "The step reads only the host's save in co-op. A guest is a witness.",
 "The step never punishes: exploits and reverts are allowed (Oriid). It only notices.",
 "The player's Echo (their own light figure) walks ahead and repeats what they did. The goal is to do it differently, or the same on purpose.",
 "Passing sets labyrinth.<element>.own_step and opens that element's Ascension fork (Pentagram v2.2a)."],
"tokens":{
 "{promise_text}":"Records: text of a broken promise","{promise_npc}":"Records: who the broken promise was made to",
 "{companion}":"name of a companion","{place}":"a district or region name","{scene_name}":"display name of a scene",
 "{revert_count}":"profile: number of reverts on this save","{death_count}":"profile: deaths on this save",
 "{longest_wait_min}":"profile: longest single time the player stood still in minutes","{item}":"most-used item or power","{quest_name}":"display name of a quest"},
"locked_line":"The seal doesn't answer you yet.",
"steps":[]}
def step(el,virtue,room,goal,sources,fallback,pass_line):
    T["steps"].append({"element":el,"virtue":virtue,"room":room,"goal":goal,"sources":sources,"fallback":fallback,"pass_line":pass_line})
step("pyre","Temperance","The Kept Room","Leave the thing whole this time. Fire is available everywhere in the room; using it on the thing fails the step (reset, never death).",
 [{"selector":"flag ws.infected=burned_with OR ws.infected=burned_after","stage":"The street you burned in {place}, rebuilt in light, every window lit.","line":"You burned this once. It's here again. It's yours to leave standing."},
  {"selector":"flag lirael.wound_burned","stage":"The grove you burned, green again, Lirael's people in it.","line":"The grove stands. So does the fire in your hand."},
  {"selector":"flag fest.took_satchel","stage":"The Festival stall, the runner pinned, the satchel on their shoulder.","line":"Please. I only carried. The satchel is right there."},
  {"selector":"any flag *.stand_dark OR *.stand_iron","stage":"The priest's ledger or rolls you kept, on a table, with a lamp beside it.","line":"You kept it. You can burn it now, or keep it again."}],
 {"stage":"A single lamp, and a room full of pitch.","line":"Light only what you need."},"You left it whole.")
step("hoarfrost","Chastity","The Promise Bridge","Cross a one-person ice bridge to the person you broke a promise to, and carry them back across in step. The bridge melts if you let go.",
 [{"selector":"Records: any broken promise, most recent first","stage":"{promise_npc} on the far side of the chasm.","line":"You said you would {promise_text}."},
  {"selector":"flag ws.wade_branch=killed OR ws.wade_branch=ugly","stage":"Wade, across the chasm, helm off.","line":"(He says nothing. He holds out his hand.)"},
  {"selector":"flag !hoar_lantern_delivered","stage":"The frozen guide, still frozen.","line":"Carry my lantern to the bottom. I can't, anymore."}],
 {"stage":"The guide spirit, free, waiting to cross with you.","line":"You kept your word. Keep it once more."},"You came back for them.")
step("volt","Diligence","The Long Line","Finish the one thing you left unfinished longest, as one unbroken circuit. Stopping resets it.",
 [{"selector":"quests started and not finished, oldest first","stage":"{quest_name}, laid out as a circuit across the highland.","line":"You started this. The switch is still warm."},
  {"selector":"companion test skipped (comp.*.joined without *.test flag)","stage":"{companion}'s test, waiting at the end of the line.","line":"You never answered me."},
  {"selector":"side quest promise open (Records: open promise)","stage":"{promise_npc}, still waiting.","line":"Did you forget, or did you choose?"}],
 {"stage":"A circuit as long as the horizon.","line":"All of it. No shortcuts."},"Finished.")
step("aqua","Kindness","The Wounded Tide","Heal what you left hurt. Everything in the room is wounded, including what attacks you.",
 [{"selector":"companion lost to stone and never claimed back","stage":"{companion}, in white stone, in the shallows.","line":"(The stone is warm. Water runs off it like tears.)"},
  {"selector":"district lost in Act 4 (district.*.state=lost)","stage":"{place}, under water, its lamps out.","line":"We held as long as you said."},
  {"selector":"flag fest.mercy.left","stage":"The Festival runner, still pinned under the stall.","line":"Please. I didn't light anything."},
  {"selector":"flag kaelin.shard_sold OR saiya.monastery_sold OR ws.rf.state=sold","stage":"The people you sold, at the water's edge.","line":"You knew where we lived."}],
 {"stage":"A Rabbit Folk child, hurt, at the last door. The one the Second King walked past.","line":"(She looks up at you.)"},"Nothing in here is hurt anymore.")
step("thrum","Charity","The Thirteenth Door","Give up the thing you use most, for the length of the room. It is returned at the end.",
 [{"selector":"profile: most-used item","stage":"A door that rings with the sound of {item}.","line":"Leave what you came with."},
  {"selector":"profile: highest-affinity power","stage":"A door that hums in {item}'s key.","line":"Leave what you are best at."}],
 {"stage":"A door that asks for your name.","line":"Leave who you came as."},"It comes back to you, with something added.")
step("draw","Humility","The Returned Moment","Live with an outcome you once undid. If the save has reverts, the room replays the first one; this time the player cannot change the result, and walks on.",
 [{"selector":"profile: first revert on this save (scene id and what changed)","stage":"{scene_name}, exactly as it was before you went back.","line":"You've lived this before. {revert_count} times, all told. This time, stay."},
  {"selector":"profile: a deleted-slot echo in lineage","stage":"A blank nameplate on the wall.","line":"Someone ended here. You remember them a little."}],
 {"stage":"A quiet walk in the dark, carried the last stretch by a Listener.","line":"You never went back. That's its own kind of humble."},"You let it be.")
step("dawnlight","Patience","The Long Wait","Wait in the light as long as you have ever waited, measured from the profile. The room offers fights in the dark the whole time; fighting resets the wait.",
 [{"selector":"profile: death_count > 0","stage":"Every place you died, marked in light across the Waste.","line":"You fell {death_count} times. You got up {death_count} times. Wait now."},
  {"selector":"profile: longest_wait_min","stage":"An hourglass with {longest_wait_min} minutes of sand.","line":"You've been patient before. Once more."}],
 {"stage":"The slow sun, crossing once.","line":"Wait with me."},"The light arrives.")
# v1: each step is the labyrinth's anti-virtue (Awakening) side. Sin pairs: systems thread's virtue design and the canon King sequence; Pride/Humility is the First King's (Oriid card 16:25).
SIN={"pyre":("Gluttony","The Kept Room: what you consumed, set back in front of you"),"hoarfrost":("Lust","The Promise Bridge: someone you held without keeping faith"),
 "volt":("Sloth","The Long Line: what you left undone"),"aqua":("Envy","The Wounded Tide: who you left hurt while you looked at what others had"),
 "thrum":("Greed","The Thirteenth Door: the thing you won't let go of"),
 "draw":("Pride","The Throne Well (draw_blockout.json sides.awakening); the save-built staging below plays on the well's walls as the player climbs"),
 "dawnlight":("Wrath","The Unanswered Hall (dawnlight_blockout.json sides.awakening); the save-built staging below is what the King's Shadow taunts the player with")}
for st in T["steps"]:
    sin,what=SIN[st["element"]]; st["side"]="awakening (anti-virtue)"; st["sin"]=sin; st["sideNote"]=what; st["flag"]=f"labyrinth.{st['element']}.own_step"
for d in ["/home/user/oriid-s-obsidian-library/Claude/scripts/labyrinths","/mnt/project-files/v9-plan/scripts/labyrinths"]:
    os.makedirs(d,exist_ok=True); json.dump(T,open(d+"/personal_steps.json","w"),indent=1,ensure_ascii=False)
print(len(T["steps"]))
