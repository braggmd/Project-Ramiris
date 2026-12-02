# Cutscene files

One file per cutscene in `data/cutscenes/NAME.json`. Comments (`// ...`) are allowed. The player is locked, the HUD and world
labels hide, and holding **Jump** skips. Shipped files are `[DRAFT - Claude]` until Oriid and Luna replace the staging and words.

```json
{
  "id": "festival_speech",          // must match the file name
  "title": "The Archon speaks",
  "draft": true,                    // shows the [DRAFT - Claude] tag on screen
  "anchor": "plaza_center",         // positions are metres from: plaza_center, player, or world
  "actors": [
    { "id": "cassius", "kind": "robed", "pos": [0, 1.5, 4.6], "yaw": 180, "height": 1.92,
      "shirt": "#3A1418", "pants": "#1E0C0E", "hair": "#C8C8C8", "label": "" },
    { "id": "rank_left", "kind": "robed", "pos": [-13, 0.05, 6], "yaw": 250, "count": 8, "step": [0, 0, 1.6] }
  ],
  "shots": [
    { "seconds": 6.0, "fov": 38, "from": [-2.2, 0.9, 20], "to": [-1.6, 0.9, 17.5], "look_actor": "cassius",
      "who": "Cassius", "line": "The city lights its lamps tonight and calls it a festival.",
      "answer": "The ranks: \"Kept.\"", "sound": "story_card" }
  ]
}
```

**Positions** are `[x, y, z]` in metres: y is up, and in the plaza the Equinox Dais top is y 1.5. **yaw** is degrees; 180 faces +z.

**Actors.** `kind` is `human`, `robed` (grey cult robe) or `thrall` (crouched stand-in). `count` and `step` lay a row of the same
actor: the n-th body stands at `pos + step * n`. `label` puts a name over the first body. Colours are hex.

**Shots** play in order. `from` is where the camera starts; `to` (optional) is where it drifts to. It looks at `look` (a point)
or `look_actor` (an actor id). `fov` is the lens: 35 is tight, 60 is wide. `who` and `line` are the subtitle. `answer` is a
second caption that appears part-way through, for a crowd reply. `sound` is an id from `Audio/AudioCatalog.cs`.

**Limits** (checked): a shot is 0.2 to 20 s, a cutscene at most 90 s, a row at most 24 bodies, fov 20 to 110.

**Check and preview**

```
bash scripts/dev/check.sh data                                   # every problem, in plain words
godot --path . -- --cutscene=festival_speech --cutscene-hold=3   # freeze on shot 3
bash scripts/dev/shot.sh /tmp/s3.png 8 --cutscene=festival_speech --cutscene-hold=3   # same, as a picture, no screen needed
```

From code: `await Cutscene.Play(root, player, "festival_speech");`
