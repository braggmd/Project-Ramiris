# Map sheet art (DRAFT, art thread 2026-12-04)

- `map_sheet_2048.png`: the hand-drawn base sheet. Square; map metres -4600..4600 on both axes (4000 marked x 1.15, as UI/MapPage.cs), x east = right, z south = down, city at the centre. Frame at +-4000 with the SE corner cut on x + z = 5650 (the Warren gap stays unmarked). No compass words, no labels (the page draws its own).
- `map_fog_1024.png`: tileable fog paper for unexplored land (opaque; mask it per fog cell, tile it at any scale).
- `icons/`: 128 px with alpha: waystone, labyrinth, settlement, raider_camp, quest_pin, player_arrow (points up; rotate to the player's heading).
- Not in git yet (LFS binaries): run `tools/fetch_map_art.sh` to copy them from project files `v9-map/art/`.
- Drawn by the vault tool `Claude/art/tools/map/draw_map.py` from data/world/map.json and data/levels/world_blockout.json; re-run it when the map data moves.
