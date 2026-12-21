# FINAL DRAFT additions for Acts 4 and 5 (coordinator relay 22:23Z, 12/02/2026): Cassius's encounters, the Summit memories,
# and the moon climb from the ring tower gate [Oriid via card - 17:21 - 12/02/2026: the ring-shaped tower on the walled island castle is the gate].
# Order in Act 5: the island castle -> the ring tower climb -> the gate -> the prison door (Cassius, a5_cassius) -> two memory rooms
# (Cassius's own memories of the Summit, loosed when he falls) -> the window room (a5_moon) -> the stair and the endings.
# Timeline: Claude/story/First_War_and_seal_timeline_v2_OPTION.md. The Celestial stays silent (canon). Placeholders for Luna.
from lib import *
import lib

# ----- Act 4: Cassius, face to face -----
conv("a4c_rooftop","Act 4, after the Overtime. Cassius appears on a roof beside the player. The only time he talks before the end.","a",[
 N("a","Cassius Thorne","Don't. If I wanted you dead you'd have died on the Dais when you were small.",next="b"),
 N("b","Cassius Thorne","I sat on a council once. We ran the whole world, very well, for a while. We were proud of how well.",options=[
  O("What happened?","c"),
  O("I don't care what you were.","d")]),
 N("c","Cassius Thorne","We were loud. Something heard us. I gave it what I thought it wanted, so it would leave the rest of us alone.",next="e"),
 N("d","Cassius Thorne","No. Nobody did, at the time either.",next="e"),
 N("e","Cassius Thorne","It didn't leave. It's been listening ever since. Lately it listens to you.",next="f"),
 N("f","Narration","He's gone. The roof tile where he stood is cold as a cellar floor.")],
 "sc_4_07a","On the Spine roof after the Overtime race, either result","Cassius Thorne")
conv("a4c_seal_break","Act 4, Choke 4's end: the Seal Break. Cassius on the Dais, where it began. Spared priests are spent here.","a",[
 N("a","Cassius Thorne","Same stone. You were smaller.",next="b"),
 N("b","Cassius Thorne","The ones you spared, I spend. That was always the arrangement. They knew it, mostly.",next="c"),
 N("c","Narration","Something on the other side of the crack turns, and notices you.",next="d"),
 N("d","Cassius Thorne","There. Now it knows your name too. Come up and tell it to me.")],
 "sc_4_08","At the end of Choke 4; line b plays only if any priest was spared","Cassius Thorne")

# ----- Act 5: the ring tower gate -----
conv("a5m_island","Act 5. The walled island castle. The Flame opens the way to the ring tower.","a",[
 N("a","Dame Ysra Vale","Every Head of the Flame is shown this tower on the night they're sworn in. We're told it's a bell tower that never got its bell.",next="b"),
 N("b","Dame Ysra Vale","None of us believed it. None of us ever went up, either. We were told only one person ever needs to.",options=[
  O("Who told you that?","c"),
  O("Open it.","d",set=["moon.gate_opened"])]),
 N("c","Dame Ysra Vale","The First King, in a letter Wren keeps under the third shelf. Open it, he wrote, when the moon splits. Not before.",next="d0"),
 N("d0","Dame Ysra Vale","Well. It's split.",options=[O("Open it.","d",set=["moon.gate_opened"])]),
 N("d","Dame Ysra Vale","Then go. We'll hold the stairs behind you. Whoever's left of us.")],
 "sc_5_00","At the island castle's ring tower after the Seal Break; Brother Wren speaks instead if Ysra is dead, Hesk if both are","Dame Ysra Vale (or Brother Wren, or Hesk)")
conv("a5m_climb","Act 5. Halfway up the ring tower. The stair keeps going past where the tower ends.","a",[
 N("a","Narration","You've climbed more steps than the tower has. Outside the arrow slits there is no city any more, only dark, and the second moon, very close.",next="b"),
 N("b","Saiya","Don't look down. There's nothing to look at, and that's worse.",next="c"),
 N("c","Rhen Windmane","I've ridden into storms that felt like this. You keep going because turning round takes longer.")],
 "sc_5_00","Halfway up the ring tower, with the companions present (each line plays only if that companion is with the player)","Narration, then companions")
conv("a5m_gate","Act 5. The top of the ring tower: the gate. The player doesn't know it leads to the moon.","a",[
 N("a","Narration","The stair ends in a ring of white stone standing on nothing. The air inside it is the colour of the second moon.",options=[
  O("Step through.","b",set=["moon.entered"]),
  O("Wait.","w")]),
 N("w","Narration","Behind you, far below, a bell starts counting. The city's bell. It is counting down.",options=[O("Step through.","b",set=["moon.entered"])]),
 N("b","Narration","Cold, then a floor under your feet. Grey halls, and a door with a ring set in it like a knocker. Someone is waiting behind it.")],
 "sc_5_01","At the top of the ring tower","none (narration card)")

# ----- Act 5: the Summit memories (after Cassius falls, his memories loose in the prison) -----
conv("a5m_summit_hall","Act 5, memory room 1. When Cassius falls, the prison plays his memories. The Summit hall, nine hundred years ago, the day the strongest people of the world gathered.","a",[
 N("a","Narration","The grey hall fills with colour: banners and glass, and hundreds of people in fine clothes shaking hands. This is a memory, and it isn't yours.",next="b"),
 N("b","Councillor","Thorne! You've outdone yourself. Every great house, every province. Well, nearly every one.",next="c"),
 N("c","Young Cassius","The Low March sent its regrets. Some governor, too busy with his harvest.",next="d"),
 N("d","Councillor","His loss. Today we stop it. Whatever's out there listening, it'll hear one voice from us, for once.",next="e"),
 N("e","Young Cassius","One voice. Yes. That's all it wants.")],
 "sc_5_03a","Entering memory room 1 after Cassius falls","Narration, the councillor, young Cassius")
conv("a5m_summit_offering","Act 5, memory room 2. The offering. Cassius asks the gathered strong to join hands; he believes he is saving everyone.","a",[
 N("a","Young Cassius","Join hands, please. All of you. It needs to feel us as one.",next="b"),
 N("b","Narration","They do. They're smiling. Somebody makes a joke about the speeches.",next="c"),
 N("c","Young Cassius","I'm sorry. It asked for the strongest, and you are the strongest. After this it will leave the rest of the world alone. I promise you that.",next="d"),
 N("d","Narration","The light goes out of the hall all at once, as if someone breathed in. When it comes back, he's the only one standing. He's still holding two hands.",next="e"),
 N("e","Narration","Outside the glass, the sky is opening.",options=[
  O("Look away.","f"),
  O("Keep watching.","g",set=["moon.summit_watched"])]),
 N("f","Narration","The memory lets you go."),
 N("g","Narration","It didn't leave. It came in through the place he'd made for it, and kept coming. The memory ends where the world did.")],
 "sc_5_03b","Entering memory room 2","Young Cassius, narration")
conv("a5m_cassius_last","Act 5. Cassius's last words, after his fight at the prison door (non-Shadow runs; a5_shadow_cassius covers the Shadow).","a",[
 N("a","Cassius Thorne","Nine hundred years of other people's lives. Keeping young is easy. Staying the same man isn't.",next="b"),
 N("b","Cassius Thorne","I thought I was saving everyone. I want someone to know that. It doesn't help. I'd still like it known.",options=[
  O("I'll remember.","c",set=["cassius.heard"]),
  O("Nobody will know.","d")]),
 N("c","Cassius Thorne","Then you're kinder than it is. Mind that. It'll try to fix it.",next="e"),
 N("d","Cassius Thorne","Good. That's fair.",next="e"),
 N("e","Narration","He comes apart into grey light, and the light runs down the walls, and the walls start to remember.")],
 "sc_5_02a","When Cassius's health breaks at the prison door","Cassius Thorne")

lib.write(["act5_moon","/mnt/project-files/v9-plan/scripts/act5_moon"],"Act 5, the moon climb and Cassius: when each conversation plays","PLAY_WHEN.md")
