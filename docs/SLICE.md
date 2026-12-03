# The Prologue-to-Pyre slice (DRAFT build)

This build plays the game from the Festival night to the Pyre labyrinth cleared, driven by the quest files in `data/quests/` along the route `data/tests/routes/slice_v1.json`. Story words are drafts (`[DRAFT - Claude]`); nothing in it is canon until Oriid says so.

## Run it

Needs Godot 4.7 (.NET build) and the .NET 8 SDK.

```
dotnet build RemirisTest.sln
godot --path . -- --chapter=1.1 --quest-campaign
```

Useful switches, all after the `--`:

- `--quest-campaign` plays the slice route. `--quest-campaign=<route>` plays another file from `data/tests/routes/`.
- `--quest-demo` plays the route with no hands on it, holding each card about 3 seconds (`--quest-demo=<seconds>` to change). For video captures.
- `--quest-skip-to=<quest id>` jumps ahead, for example `--quest-skip-to=q_lab_pyre` to start at the labyrinth.

## What plays

1. Origin choice and the Festival night as talk cards on the plaza (the Festival course rooms exist under `--level=festival` and are not joined to this route yet).
2. Act 1 in the slice rooms: shelter, muster stair, relief hall, shrine and the First King's temple stone. You walk to each speaker.
3. The child grows to teen and adult from the story's own flags.
4. The Pyre labyrinth: six rooms, then the Cinder Warden. The first Embodiment happens to the player during the fight.

The objective line shows the journal's goal for the current quest. The stamina bar is hidden, and no power is shown on the HUD until Pyre is held. Choices hand out items, marks and virtue weight from `data/story/feeds.json` (prototype numbers).

## Known placeholders

- Rooms are grey block-outs with draft lighting.
- The Prologue is cards on the plaza.
- One step is set by the driver when it cannot be played yet: the Pyre Echo flag (`labyrinth.pyre.echo`).
- No voice, draft music cues only.

## Check it

```
bash scripts/dev/check.sh campaign    # the slice route, start to finish
bash scripts/dev/check.sh full        # everything
```
