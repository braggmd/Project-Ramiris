// 12/30: everything a Mason mesh lights up, one draw. COLOR.a: under 0.75 = a window (dark glass by day, lit by `rm_night`),
// over it = a lamp, a crystal or a seam in the ground, which burns day and night.
shader_type spatial;
render_mode diffuse_lambert;
global uniform float rm_night;   // 1 after dusk; one number for every copy of this material, merged ones too
varying vec3 v_col;
varying flat float v_win;
void vertex() { v_col = pow(COLOR.rgb, vec3(2.2)); v_win = COLOR.a < 0.75 ? 1.0 : 0.0; }
void fragment() {
	float on = mix(1.0, rm_night, v_win);
	ALBEDO = mix(vec3(0.03, 0.04, 0.06), v_col * 0.4, on);
	float warm = v_win > 0.5 ? 0.72 + 0.45 * UV.y : 1.0;      // a lit room is brighter low down, by the lamp... and the pane is not one flat card
	EMISSION = v_col * mix(1.35, 1.0 * warm, v_win) * on;
	ROUGHNESS = 0.25;
	SPECULAR = 0.5;
}
