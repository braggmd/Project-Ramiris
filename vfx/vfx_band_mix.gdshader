// Matter: smoke, steam, ash, dust, water, sludge, stone chips, splinters, ice shards.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://vfx/vfx_band.gdshaderinc"
uniform sampler2D depth_tex : hint_depth_texture, filter_linear;
uniform float soft_depth = 0.4;  // metres; fades where the quad meets geometry
void fragment() {
	vec4 c = band_color(UV, COLOR);
	float scene_z = texture(depth_tex, SCREEN_UV).r;
	vec4 p = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, scene_z, 1.0);
	float d = -p.z / p.w + VERTEX.z;
	ALBEDO = c.rgb; ALPHA = c.a * clamp(d / soft_depth, 0.0, 1.0);
}
