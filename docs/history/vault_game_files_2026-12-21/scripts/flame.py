# The Veiled Flame's Test: the Tithe Book errand (Act 3). Replaces the cut Vestal errand (Oriid card 17:07; Story holes decided v1, #1).
# Follows a3_old_castle_invite (veiled_flame.invited). Ysra sets it, Orren goes along, and the player lifts the Almoner's Tithe Book
# from her Warrenrow hall. Passing sets veiled_flame.test_passed, which opens kf_vale_after_test, kf_wren_archive and kf_mask_meet.
# Placeholders for Luna.
from lib import *
import lib

conv("vf_back_door","Act 3. The Old Castle's back door. Dame Ysra Vale sets the Flame's Test.","a",[
 N("a","Dame Ysra Vale","You used the door. Good. Most people knock on the front and ask for the King. He doesn't come down.",next="b"),
 N("b","Dame Ysra Vale","The Almoner feeds Warrenrow, and for every bowl she writes a name. The names go in a book. We want the book.",options=[
  O("Why don't you take it yourselves?","c"),
  O("Where is it?","d")]),
 N("c","Dame Ysra Vale","Because they know our faces, and every time we come they've moved the night before. They don't know yours yet.",next="d"),
 N("d","Dame Ysra Vale","Under her hall, behind the bread ovens. Orren will walk you to the street. Past that you're alone.",options=[
  O("I'll bring it.","e",set=["veiled_flame.test_on"]),
  O("And if I don't?","f")]),
 N("f","Dame Ysra Vale","Then you walk back out the door, and it forgets you. No harm done. No second door, either.",next="e2"),
 N("e2","Dame Ysra Vale","Well?",options=[O("I'll bring it.","e",set=["veiled_flame.test_on"]),O("Not for you.","no")]),
 N("e","Dame Ysra Vale","Bring it unread, if you can manage it. People change when they read lists of names."),
 N("no","Dame Ysra Vale","Pity. Mind the step on the way out.")],
 "Act 3, the Old Castle back door","Entering by the back door (needs veiled_flame.invited)","Dame Ysra Vale")
conv("vf_orren_walk","Act 3. Orren walks the player to the Warrenrow street, and stops there.","a",[
 N("a","Orren Mask","This is as far as I go. I've been seen on this street too often. Somehow they always know when I'm coming.",next="b"),
 N("b","Orren Mask","The ovens run all night. The heat hides you, and the noise hides more. Go.")],
 "Act 3, Warrenrow","Reaching the street above the Almoner's hall (needs veiled_flame.test_on)","Orren Mask")
conv("vf_tithe_book","Act 3. Behind the ovens: the Tithe Book. Every bowl of soup, and every name written beside it.","a",[
 N("a","Narration","The book is heavy and warm from the ovens. Each page is a street. Each line is a family, a bowl, and a small sheaf drawn beside some of the names.",options=[
  O("Take the whole book to the Flame.","whole",set=["veiled_flame.book=whole"]),
  O("Tear out the families who only came for soup. Take the rest.","torn",set=["veiled_flame.book=torn"],heart="good"),
  O("Read it first.","read")]),
 N("read","Narration","The sheaf names are the ones she has asked for more than bread: a key, a door left open, a son. The rest only ate.",options=[
  O("Take the whole book to the Flame.","whole",set=["veiled_flame.book=whole","veiled_flame.book_read"]),
  O("Tear out the families who only came for soup. Take the rest.","torn",set=["veiled_flame.book=torn","veiled_flame.book_read"],heart="good")]),
 N("whole","Narration","You close it. Somewhere above, an oven door clangs, and a woman laughs at something a child said."),
 N("torn","Narration","The torn pages go into the oven fire. Nobody will come for those families. Not the Flame, and not her.")],
 "Act 3, under the Almoner's hall","Reaching the ovens","Narration")
conv("vf_test_passed","Act 3. Ysra takes the book. The Test is passed.","a",[
 N("a","Dame Ysra Vale","You came back. Most do, actually. It's the coming back with it that's rare.",options=[
  O("Hand her the book.","d",need=["veiled_flame.book=whole"],set=["veiled_flame.test_passed"]),
  O("Hand her the book, pages missing.","b",need=["veiled_flame.book=torn"],set=["veiled_flame.test_passed"])]),
 N("b","Dame Ysra Vale","Pages missing. You read it, then.",next="c"),
 N("c","Dame Ysra Vale","I'd have done the same at your age. Don't tell Orren. He'd want the soup families too, just to be sure.",next="d"),
 N("d","Dame Ysra Vale","The Flame doesn't swear in its friends. We just stop locking the door. Welcome.")],
 "Act 3, the Old Castle","Bringing the Tithe Book back; sets veiled_flame.test_passed","Dame Ysra Vale")

lib.write(["veiled_flame","/mnt/project-files/v9-plan/scripts/veiled_flame"],"The Veiled Flame's Test: when each conversation plays","PLAY_WHEN.md")
