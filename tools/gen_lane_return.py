"""What rebuilding a district changes in its lanes and at its counters (Levels/SideStreetsReturn.cs): the closed lane houses that
stand empty until people come back, the families on the day they move in, and prices. Writes data/world/lane_return.json."""
import json, os
OUT = {
 "status": "DRAFT - Claude 12/31. Shares and prices are one a stage of the district (0 to 3). Made by tools/gen_lane_return.py.",
 "empty": [0.5, 0.32, 0.14, 0.0],
 "price": [1.0, 0.98, 0.95, 0.92],
 "says": {
  "prompt": "Try the door",
  "back": "{0} families are moving back into the lanes.",
  "price": ["", "Carts have started coming down this street again. Prices have eased a little.",
            "The street's busy, and the counter across the way is open too. Prices are lower.",
            "Every house here is lived in, and the carts come daily. You won't find it cheaper."],
  "nailed": ["The door is nailed shut. Somebody has scratched a date on it, more than a year old.", "Two planks and a rusted chain. Nobody lives here.",
             "You look through the gap. A table is laid for four, and the dust on it is thick.", "Nobody lives here. A child's height is marked on the door frame, up to about your belt."],
  "home": ["We've only just got the boards off. Come back when there's a chair.", "Is this about the noise? We had a year of quiet. We hated it.",
           "One moment! I've got the key somewhere. We've got keys again.", "If you're from next door, thank you for the soup."],
 },
 # said at the door on the day they move in, and later on the step
 "moving": ["Mind the bed. It went out of this door in one piece and it's coming back in four.", "Somebody told us there's a light in every window on the new street. We walked all night to see if it was true.",
            "I left the kettle on that hook when we ran. It's still there. It's still my kettle.", "My mother won't come in yet. She wants to look at it from out here first.",
            "Nine of us in one room at the relief hall. Tonight I'm going to shut a door."],
 "step": ["We've been back a while now. I still count the rooms.", "I sweep the step twice a day. It doesn't need it. I do.", "The nails left holes in the frame. I'm leaving them there.",
          "It's loud here these days. I lie awake and I listen to it.", "I used to know every face on this lane. I'm starting again, and I've got to eleven."],
}
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
json.dump(OUT, open(os.path.join(root, "data/world/lane_return.json"), "w"), indent=1, ensure_ascii=False)
print("lane_return.json")
