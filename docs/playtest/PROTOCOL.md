# Playtest protocol (one tester)

Branch `cursor/v75-two-hand-0396`. Play from the Godot 4.7.2 .NET editor on Windows 10, with the keyboard and a PlayStation-style pad. One session is 20–30 minutes and produces one log.

## Before you start

1. Pull this branch. In the editor, confirm the title still says the v7.4 build label. That label has not moved yet. The log records the git commit on its own.
2. A debug build starts logging when F3 has no saved choice. Press F3 and check **Session log**. An amber **LOG** mark stays in the top-right while it is on. That choice is saved, so a restart keeps whatever you last set.
3. Press **Open logs** once, so you know where the file will be. Then close F3.

Other ways, this launch only (they do not change the saved choice):

- Command line, after `--`: `--session-log`. `--session-log=off` forces it off for this launch.
- Environment variable `REMIRIS_SESSION_LOG=1` or `=0`.

While the switch is off, nothing is written.

## The half hour

Use the pad for the first pass and the keyboard for the second where a chord is named both ways. If something feels wrong, say so out loud and write one line. The log does not record your notes.

1. **Test grounds (about 3 min).** From the title, open Test Grounds. F10 opens the room list. Load **Combat + Casting**. F2, **Bandages**, if the belt is empty.
2. **Weapon two-hand (about 4 min).** Cleaver in the left hand. Pad: hold L2, press Square. It should go Tight, and the other item is stashed. Press L2 + Square again. It should come back. Keyboard: hold Q, click the left mouse button, then the same chord again. Swing once loose and once tight. Do not expect Down + L1, or Circle + a trigger, to two-hand.
3. **Reload and bandage (about 2 min).** E, and Down + Square, each once. D-pad Up for a bandage. Up must not install a magazine.
4. **Twin-Cast (about 6 min).** Put Pyre on the left and Hoarfrost on the right (mouse wheel, or the pad wheel). Hold L2, press Square. The HUD should say TC and the right slot should still say Hoarfrost. Hold R2, press Square. TC should switch to Hoarfrost. Press that chord again to leave TC. Repeat the enter chord with Q + the left mouse button.
5. **Dual cast (about 4 min).** Leave Twin-Cast off, different powers in the two hands. Release both triggers together. Then do it again, letting go of the second trigger a little later. Charge one heavy and let the other hand go during it, once barely charged and once well charged.
6. **Store (about 2 min).** Hold a cast past half the circle and press R1. It should store and fade. Press that trigger again. It should resume what is left. Hold a short charge, under half, and press R1. It should cancel.
7. **Embodiment (about 3 min).** R1 + Triangle. TC should be that power the whole time. Hold both triggers at a full charge once. Leave embodiment and check the previous hands are back.
8. **Rooms (about 4 min).** F10: **Movement Course**, then **Elements** (step the element with left and right), then **Teleport Range**, then **Empty Room**. Change one F3 number and set it back.

Stop while the LOG mark is still up. If the game dies, the file already on disk is still usable.

## What to write by hand

- Which chord you used (pad or keyboard) when something misfired.
- Whether Twin-Cast left the other slot alone, and whether the second hand switched it.
- Whether a stored charge felt early, late, or empty.
- Any hitch, wrong camera, or a hit that ignored you or a dummy.

## The file

F3, **Open logs**. The file is `session_YYYYMMDD_HHMMSS_<commit>.jsonl`. A long session adds `_p2` and `_p3` beside it. Send every part from that session, plus your handwritten notes. The folder is Godot's user data for the project named `Remiris Core-Loop Test v7.4`, under `logs`. On Windows that is inside `%APPDATA%\Godot\app_userdata\`.

## Reading it back

From the repo:

```
python tools/session_log_summary.py path\to\session_....jsonl
```

A folder works too. It prints counts, casts per power, deaths, and fps percentiles. The field list is `docs/playtest/SESSION_LOG.md`.
