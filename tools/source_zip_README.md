# Run Ramiris in your own Godot

This zip is the game's source at one commit (the build stamp is in the file name), with the art the repo doesn't carry already in place.

## One-time setup
1. Install **Godot 4.7.2 .NET** (the "Godot Engine - .NET" download, not the standard one): https://godotengine.org/download/archive/4.7.2-stable/
2. Install the **.NET 8 SDK** (Windows x64 installer): https://dotnet.microsoft.com/download/dotnet/8.0

## Each new build
1. Unzip anywhere (a fresh folder each time is simplest).
2. Open Godot, click **Import**, pick `project.godot` in the unzipped folder, then **Import & Edit**.
   The first open imports the art; it takes a few minutes.
3. Press the **Build** button (hammer, top right) once, then **Run Project** (F5 or the play arrow).

Running from Godot shows errors live in the **Output** and **Debugger** tabs at the bottom; screenshots of those help.

## Logs to send after a session
- Every run writes `logs/run_<date>_<time>.log` in the unzipped folder (next to `project.godot`).
- If the game crashed, the next start writes `logs/CRASH_<date>_<time>.txt` and the title screen says so.
- Send the newest run log (and any CRASH file). Settings > Debug > **Open logs folder** opens it.

## While playing
- **Home** shows the frame clock at the bottom (run time and frame). Say the time when you note something.
- **Insert**, or **both sticks clicked together** on a pad, drops a numbered MARK in the log ("mark 3: the kid ran off").
