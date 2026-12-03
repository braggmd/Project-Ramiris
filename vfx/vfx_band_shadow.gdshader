// Shadow and Draw: true black that eats light, with a thin violet rim. Core and mid are black; edge is the rim.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://vfx/vfx_band.gdshaderinc"
uniform float rim_glow : hint_range(0.0, 3.0) = 1.4;
void fragment() {
	vec4 c = band_color(UV, COLOR);
	float rim = 1.0 - smoothstep(band_mid - 0.05, band_mid, texture(shape_tex, UV).r);
	ALBEDO = mix(c.rgb, edge_color.rgb * rim_glow, rim);  // unshaded: the rim is brightened directly, no emission pass
	ALPHA = c.a;
}
