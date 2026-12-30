// 12/30: the city from far off (World/Skyline.cs). Everything beyond a few hundred metres shares this one surface: colour in
// the vertices, the material's shade and glow packed into UV2, its kind of light in UV.y. Same light as the kit surfaces it
// stands in for, without their patterns, so the change-over at 260 m does not show. `rm_wet` and `rm_snow` as in the kit.
shader_type spatial;
render_mode diffuse_lambert;
global uniform float rm_wet;
global uniform float rm_snow;
global uniform float rm_night;
varying vec3 v_col;
varying vec3 v_shade;     // the turned-away side's colour, as a share of the lit one
varying vec3 v_glow;
varying flat float v_plain;    // 1: plain Lambert, as Godot's own material
varying flat float v_weather;  // 1: takes rain and snow
vec3 lin(vec3 c) { return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(0.04045, c)); }
vec3 unpack(float f) { return vec3(floor(f / 65536.0), floor(mod(f, 65536.0) / 256.0), mod(f, 256.0)) / 255.0; }
void vertex() {
	float m = floor(UV.y + 0.5), kind = mod(m, 4.0);
	v_plain = mod(kind, 2.0);
	v_weather = floor(kind / 2.0);
	v_col = lin(COLOR.rgb);
	v_shade = clamp(lin(unpack(UV2.x)) / max(v_col, vec3(0.002)), vec3(0.0), vec3(1.0));
	v_glow = lin(unpack(UV2.y)) * floor(m / 4.0) / 64.0 * mix(1.0, rm_night, UV.x);   // UV.x 1: a window, dark by day
}
void fragment() {
	float up = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y;
	float wet = rm_wet * v_weather;
	vec3 a = v_col * mix(vec3(1.0), vec3(0.61, 0.65, 0.73), wet);
	a = mix(a, vec3(0.93, 0.95, 0.98), rm_snow * v_weather * smoothstep(0.35, 0.75, up));
	ALBEDO = a;
	EMISSION = v_glow;
	ROUGHNESS = 0.85;
	SPECULAR = 0.25;
}
void light() {
	float d = dot(NORMAL, LIGHT);
	if (v_plain > 0.5) { DIFFUSE_LIGHT += clamp(d, 0.0, 1.0) * ATTENUATION * LIGHT_COLOR / PI; }
	else {
		float w = clamp((d + 0.22) / 1.22, 0.0, 1.0) * ATTENUATION;
		vec3 sh = v_shade / max(max(v_shade.r, v_shade.g), max(v_shade.b, 0.001));
		DIFFUSE_LIGHT += w * mix(mix(vec3(1.0), sh, 0.45), vec3(1.0), smoothstep(0.0, 0.55, w)) * LIGHT_COLOR / PI;
		DIFFUSE_LIGHT += (1.0 - smoothstep(0.0, 0.6, w)) * v_shade * 0.4 * LIGHT_COLOR / PI * (LIGHT_IS_DIRECTIONAL ? 1.0 : ATTENUATION);
	}
}
