# Game files moved out of the vault (12/21/2026)

Until 12/21 Claude kept copies of game files (scripts, dialogue JSON, data, patches, art tools, voice sheets) in the Obsidian vault under `Claude/`. Oriid ruled on 12/21 that the vault holds design docs and research notes only, and game files live in this repo.

Before the vault copies were removed, every one of them (5,775 files) was compared by content against every branch and commit of this repo. 4,237 were already here, byte for byte. This folder holds the other 1,538, which had no exact copy anywhere in this repo's history. Most are older drafts of files that exist here today in a later form (for example quest and talk JSON from before the 12/13 dialogue merge), plus work that was only ever kept in the vault: voice line sheets, art and capture tools, and early patch files.

These files are history and reference. Nothing here is loaded by the game or the tests:

- `.gdignore` keeps Godot from importing the folder.
- The three C# files are saved as `.cs.txt` so the build does not compile them: `code/diagnostics/FlightRecorder.cs.txt`, `code/systems3/QaRunner.cs.txt` and `code/systems3/QuestCampaign.cs.txt`.

The paths below mirror the vault's old `Claude/<path>` layout, so `scripts/quests/x.json` here was `Claude/scripts/quests/x.json` in the vault. The vault's git history still has every original file.

- `art/` 231 files
- `audio/` 2 files
- `code/` 125 files
- `data/` 47 files
- `import/` 167 files
- `levels/` 1 files
- `scripts/` 422 files
- `voice/` 542 files
