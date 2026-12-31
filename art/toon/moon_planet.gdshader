// 12/31 [DRAFT - Claude]: the dead planet in the moon prison's window: black-violet sludge, dull seas, crack lines, a thin bruised
// air, and one green haven inside its ring of grey storm, with the lamps of the Ring on it. One sphere, one draw, its own light.
shader_type spatial;
render_mode unshaded, fog_disabled;
uniform vec3 haven = vec3(0.40, 0.17, -0.90);
uniform vec3 sun = vec3(0.62, 0.55, -0.42);
uniform float dark : hint_range(0.0, 12.0) = 0.0;   // how many of the twelve districts have gone out
varying vec3 v_p;
varying vec3 v_n;
varying vec3 v_w;
void vertex() { v_p = normalize(VERTEX); v_n = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); v_w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
float h(vec3 p) { p = fract(p * 0.1031); p += dot(p, p.zyx + 31.32); return fract((p.x + p.y) * p.z); }
float n3(vec3 p) {
	vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(h(i), h(i + vec3(1,0,0)), f.x), mix(h(i + vec3(0,1,0)), h(i + vec3(1,1,0)), f.x), f.y),
		mix(mix(h(i + vec3(0,0,1)), h(i + vec3(1,0,1)), f.x), mix(h(i + vec3(0,1,1)), h(i + vec3(1,1,1)), f.x), f.y), f.z);
}
float fbm(vec3 p) { float a = 0.5, s = 0.0; for (int i = 0; i < 5; i++) { s += a * n3(p); p = p * 2.07 + 7.3; a *= 0.5; } return s; }
void fragment() {
	vec3 p = v_p;
	float warp = fbm(p * 3.0 + 5.0), land = fbm(p * 4.0 + warp * 2.4);
	vec3 c = mix(vec3(0.020, 0.018, 0.024), vec3(0.082, 0.070, 0.098), smoothstep(0.38, 0.62, land));
	c = mix(c, vec3(0.022, 0.032, 0.040), smoothstep(0.50, 0.40, warp) * 0.8);                                   // the seas, dull
	float vein = 1.0 - smoothstep(0.0, 0.022, abs(fbm(p * 7.0 + warp * 3.0) - 0.5)); c += vec3(0.080, 0.056, 0.100) * vein * 0.8;
	float away = acos(clamp(dot(p, normalize(haven)), -1.0, 1.0)), edge = away + (fbm(p * 26.0) - 0.5) * 0.030;
	float lit = clamp(dot(v_n, normalize(sun)) * 1.25 + 0.16, 0.0, 1.0);
	float in_h = 1.0 - smoothstep(0.108, 0.122, edge), storm = smoothstep(0.108, 0.130, edge) * (1.0 - smoothstep(0.145, 0.205, edge));
	vec3 green = mix(vec3(0.09, 0.26, 0.08), vec3(0.24, 0.42, 0.13), fbm(p * 40.0));
	vec3 side = normalize(cross(normalize(haven), vec3(0.0, 1.0, 0.0))), top = cross(side, normalize(haven)); vec2 q = vec2(dot(p, side), dot(p, top));
	green = mix(green, vec3(0.05, 0.22, 0.42), 1.0 - smoothstep(0.022, 0.028, length((q - vec2(0.036, -0.022)) * vec2(1.0, 1.5)) + (fbm(p * 60.0) - 0.5) * 0.012));   // the lake
	green = mix(green, vec3(0.85, 0.90, 0.96), 1.0 - smoothstep(0.016, 0.030, length(q - vec2(-0.056, 0.030)) + (fbm(p * 70.0) - 0.5) * 0.03));                         // the snow
	c = c * (0.22 + lit * 1.5);
	c = mix(c, green * (0.42 + lit * 0.75), in_h);
	c = mix(c, vec3(0.34, 0.36, 0.42) * (0.25 + lit * 0.9) * (0.7 + 0.6 * fbm(p * 34.0 + TIME * 0.02)), storm * 0.85);
	float ring = 0.0; for (int i = 0; i < 12; i++) { float a = float(i) * 0.5236; float on = step(dark, 11.5 - float(i)); ring += on * (1.0 - smoothstep(0.0018, 0.0050, length(q - vec2(cos(a), sin(a)) * 0.030))); }
	c += vec3(1.0, 0.72, 0.32) * ring * 1.3;
	c = mix(c, c * vec3(0.45, 0.40, 0.50), in_h * dark / 16.0);
	float rim = 1.0 - clamp(dot(normalize(CAMERA_POSITION_WORLD - v_w), v_n), 0.0, 1.0);
	c += vec3(0.30, 0.27, 0.42) * pow(rim, 4.0) * (0.16 + lit * 0.8);
	ALBEDO = c * mix(0.42, 0.62, in_h);
}
