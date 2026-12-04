#!/usr/bin/env python3
"""[DRAFT - Claude] quests thread 12/04 (v10 silent content): the 27 story road meetings as talks.
data/world/world_content.json's "road" list (story thread) had a speaker, lines and choices for each meeting, and
WorldContent.RoadPick could pick one, but nothing ever played it. This writes one talk per meeting
(data/dialogue/<road id>.json): the lines in order (unquoted lines are narration), then the choices; each choice sets
roadmeet.<id>.<n>, and on the talk's end Systems/TalkSpots hands that choice to WorldContent.Choose (the deed, a lead or
an item). The ride tick (RoadWatch) picks a meeting before it rolls a road event, sharing one gap between the two.
Run: python3 tools/gen_road_talks.py
"""
import json, os, re

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
HEAD = "// [DRAFT - Claude] story road meeting as a talk (quests thread 12/04). Built by tools/gen_road_talks.py from data/world/world_content.json; edit the meeting there.\n"


def load(p):
    return json.loads(re.sub(r"^\s*//.*$", "", open(p, encoding="utf-8").read(), flags=re.M))


def node_of(i, line, who):
    s = line.strip()
    if s.startswith('"') and s.endswith('"') and s.count('"') == 2:
        return {"id": f"l{i}", "who": who, "line": s[1:-1]}
    return {"id": f"l{i}", "who": "Narration", "line": s}


def main():
    w = load(os.path.join(ROOT, "data/world/world_content.json"))
    n = 0
    for e in w["road"]:
        rid = e["id"]
        nodes = [node_of(i, l, e["who"]) for i, l in enumerate(e["lines"])]
        for a, b in zip(nodes, nodes[1:]): a["next"] = b["id"]
        last = nodes[-1]
        last.pop("next", None)
        ask = {"id": "ask", "who": "Narration", "line": "What do you do?", "options": []}
        if e["choices"]:
            last["next"] = "ask"
            for k, c in enumerate(e["choices"]):
                ask["options"].append({"text": c["label"], "goto": f"r{k}", "set": [f"roadmeet.{rid}.{k}"]})
                nodes_r = {"id": f"r{k}", "who": "Narration", "line": c["result"]}
                nodes.append(nodes_r)
            nodes.insert(len(e["lines"]), ask)
        d = {"id": rid, "draft": True, "start": "l0", "nodes": nodes}
        with open(os.path.join(ROOT, "data/dialogue", rid + ".json"), "w", encoding="utf-8") as fh:
            fh.write(HEAD + json.dumps(d, indent=2, ensure_ascii=False) + "\n")
        n += 1
    print(f"{n} road meetings written as talks")


if __name__ == "__main__":
    main()
