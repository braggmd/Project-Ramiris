// Light-giving effects: fire, sparks, Volt, Dawnlight, Hoarfrost glitter, cast circles.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://vfx/vfx_band.gdshaderinc"
void fragment() { vec4 c = band_color(UV, COLOR); ALBEDO = c.rgb; ALPHA = c.a; }
