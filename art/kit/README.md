# Art kit: the locked look (12/02/2026)

Oriid locked three things on 12/02/2026 through style test rounds:
- **Workshop toon** rendering: three flat light bands, no ink outlines, and a slight colour lift.
- **Dusk** as the signature light: amber lamp pools against cool blue shadow.
- People in **blend proportions**, halfway between the maquettes and "grounded": about 1:7 heads, hard brows and jaw, hands slightly large.

The test page and notes are in the vault at `Claude/art/Art_style_honing_v1_OPTION.md`.

The kit is opt-in. Nothing in the game uses it until a scene asks for it, so existing scenes and tests are unchanged.

| File | What it is |
|---|---|
| `shaders/workshop_toon.gdshader` | The toon shader. It takes an `albedo` colour and an optional `albedo_texture`, plus `emission` and `emission_energy` for lamps, windows and power colours. `band_low`/`band_high` set where the bands fall. `shadow_tint` keeps shadows blue-violet, never black. `rim_*` adds a soft warm rim, and `saturation` adds the colour lift. |
| `lighting/dusk_environment.tres` | Dusk sky with a warm horizon and blue-violet top, blue ambient, light fog, mild glow and +10% saturation. Linear tonemap keeps the bands crisp. |
| `lighting/dusk_lighting.tscn` | WorldEnvironment, plus `DuskSun` (low, warm, energy 0.85, with shadows) and `SkyFill` (cool, 0.3, no shadows). |
| `lighting/street_lamp_light.tscn` | Amber OmniLight3D for gas lamps: 9 m range, no shadow. |
| `characters/blend_base_a.obj/.mtl/.tscn` | Base figure A, 1.80 m tall (fits the player capsule of 1.83 m). Feet sit on y = 0 and it faces -Z. |
| `characters/blend_base_b.obj/.mtl/.tscn` | Base figure B, 1.70 m tall, narrower. |
| `art_preview.tscn` | Both figures under dusk lighting with a lamp. Open it in the editor to see the look. |
| `scripts/Remiris/Art/ToonKit.cs` | `ToonKit.Apply(root)` swaps opaque, lit StandardMaterial3D materials (on MeshInstance3D surfaces, material overrides and CSG) for toon copies with the same colour. Transparent and unshaded materials such as VFX, runes and HUD markers are left alone. `ToonKit.Make(colour, glow, energy)` creates a toon material, and `ToonKit.UseDusk(root)` sets the dusk Environment. |
| `scripts/Remiris/Art/ToonApplier.cs` | A node you drop on a scene root. It applies toon on ready, and the dusk Environment too if you tick `UseDuskEnvironment`. |

The base figures are **proportion stand-ins**, built from simple shapes and coloured by part (skin, cloth, boots, hair). They are not rigged. They set the height, head size, limb lengths and silhouette for the real character meshes. Replace them once rigged meshes exist.

## Using it

- To see the plaza in the locked look, add a `ToonApplier` (with `UseDuskEnvironment` on) under `LumenRingPlaza`, or call `ToonKit.Apply(plaza); ToonKit.UseDusk(plaza);` after it loads. Existing tests read the player's StandardMaterial3D, so leave the player out or update those checks.
- New props: use `ToonKit.Make(...)`, or a ShaderMaterial with the toon shader. One flat colour per part is enough.
- Glow: keep emission energy at about 2 or below so lit windows stay coloured rather than white. Power colours should be the only saturated hues at night.

## Tests

Tag `art` (`-- --tag art`) runs four checks. The shader loads. Apply converts only opaque, lit materials. The dusk scene loads and its sun is warm. Both figures have the right height, keep their feet on y = 0, and turn toon on ready.

Written without a local Godot or .NET install, so it has **not been compiled or run yet**. The first engine run should be `dotnet build` and then the `art` tag.
