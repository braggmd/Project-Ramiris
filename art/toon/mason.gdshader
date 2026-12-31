// 12/30: walls, roofs and paving built in code (Art/Mason.cs). Same light as toon_band (grounded stylized realism, cool
// terminator), but colour rides in the vertices and the surface pattern (ashlar, brick, boards, tiles, thatch, setts) is
// worked out here, so a whole house with its trim is ONE draw. No textures. Patterns fade out before they shimmer.
shader_type spatial;
render_mode diffuse_lambert;
uniform vec4 base : source_color = vec4(1.0);
uniform float kind = -1.0;      // -1: the pattern id rides in COLOR.a (id / 16); 0 or more: this one, from object space (CSG walls)
varying flat float v_kind;
varying vec2 v_uv;
varying vec3 v_col;
varying vec3 v_pos;
varying vec3 v_nrm;
void vertex() {
	v_kind = kind < 0.0 ? floor(COLOR.a * 16.0 + 0.5) : kind;
	v_col = pow(COLOR.rgb, vec3(2.2));
	v_uv = UV;
	v_pos = VERTEX;
	v_nrm = NORMAL;
}
float h1(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float vnoise(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(h1(i), h1(i + vec2(1.0, 0.0)), f.x), mix(h1(i + vec2(0.0, 1.0)), h1(i + vec2(1.0, 1.0)), f.x), f.y);
}
// courses of blocks: x = this block's shade (-1..1), y = how much joint, z = lit upper edge less shaded lower edge
vec3 courses(vec2 uv, vec2 size, float joint, float jitter, vec2 px) {
	float row = floor(uv.y / size.y);
	float x = uv.x / size.x + 0.5 * mod(row, 2.0) + jitter * h1(vec2(row, 7.0));
	vec2 f = vec2(fract(x), fract(uv.y / size.y));
	vec2 d = min(f, 1.0 - f) * size;
	float aa = max(px.x, px.y);
	float j = 1.0 - smoothstep(joint, joint + aa + 0.004, min(d.x, d.y));
	float edge = smoothstep(0.75, 0.97, f.y) - smoothstep(0.25, 0.03, f.y);
	float near = clamp(1.5 - 3.0 * aa / size.y, 0.0, 1.0);
	return vec3(h1(vec2(floor(x), row)) * 2.0 - 1.0, j, edge) * near;
}
void fragment() {
	vec2 uv = v_uv;
	if (kind >= 0.0) {
		vec3 n = abs(v_nrm);
		uv = n.y > 0.7 ? v_pos.xz : n.x > n.z ? v_pos.zy : v_pos.xy;
	}
	vec2 px = fwidth(uv);
	vec3 c = v_col * base.rgb;
	float mott = vnoise(uv * 0.7) * 0.6 + vnoise(uv * 3.1) * 0.4 - 0.5;
	float rough = 0.88, metal = 0.0;
	int k = int(v_kind + 0.5);
	vec3 w = vec3(0.0);
	if (k == 1) { c *= 1.0 + mott * 0.34; }                                                             // plaster
	else if (k == 2) { w = courses(uv, vec2(0.95, 0.42), 0.012, 0.3, px); c *= 1.0 + w.x * 0.12 - w.y * 0.45 + w.z * 0.07 + mott * 0.2; }     // ashlar
	else if (k == 3) { w = courses(uv, vec2(0.42, 0.14), 0.008, 0.1, px); c *= 1.0 + w.x * 0.2 - w.y * 0.3 + mott * 0.24; }                 // brick
	else if (k == 4 || k == 5) {                                                                        // boards: 4 lie flat, 5 stand
		vec2 b = k == 4 ? uv : uv.yx;
		w = courses(b, vec2(3.1, 0.24), 0.01, 0.8, px);
		c *= 1.0 + w.x * 0.2 - w.y * 0.55 + w.z * 0.08 + (vnoise(b * vec2(1.6, 26.0)) - 0.5) * 0.28 * clamp(1.5 - px.x * 30.0, 0.0, 1.0);
	}
	else if (k == 6) { w = courses(uv, vec2(0.34, 0.3), 0.012, 0.2, px); c *= 1.0 + w.x * 0.2 - w.y * 0.35 - w.z * 0.16 + mott * 0.28; }       // tiles and slates
	else if (k == 7) { float s = vnoise(uv * vec2(24.0, 2.2)) - 0.5; c *= 1.0 + s * 0.55 * clamp(1.6 - px.x * 26.0, 0.0, 1.0) + mott * 0.5; }   // thatch
	else if (k == 8) { w = courses(uv, vec2(0.62, 0.5), 0.022, 0.6, px); c *= 1.0 + w.x * 0.17 - w.y * 0.42 + mott * 0.3; }                 // setts
	else if (k == 9) { c *= 1.0 + mott * 0.3; rough = 0.5; metal = 0.35; }                              // copper, brass, iron
	else if (k == 10) { c *= 1.0 + mott * 0.75 + (vnoise(uv * 9.0) - 0.5) * 0.3 * clamp(1.5 - px.x * 9.0, 0.0, 1.0); }                       // earth, char, leaves
	else if (k == 11) { w = courses(uv, vec2(1.7, 1.2), 0.02, 0.4, px); c *= 1.0 + w.x * 0.1 - w.y * 0.38 + mott * 0.2; }                    // flagstones
	else if (k == 12) { rough = 0.12; metal = 0.2; }                                                   // dark glass
	else if (k == 13) { float s = vnoise(uv * vec2(34.0, 1.7)) - 0.5; c *= 1.0 + s * 0.9 * clamp(1.6 - px.x * 26.0, 0.0, 1.0) + mott * 0.4; }   // bark: ridges along the limb
	else { c *= 1.0 + mott * 0.14; }
	ALBEDO = clamp(c, vec3(0.0), vec3(1.0));
	ROUGHNESS = rough;
	METALLIC = metal;
	SPECULAR = k == 12 ? 0.6 : 0.25;
}
void light() {
	float d = dot(NORMAL, LIGHT);
	float w = clamp((d + 0.24) / 1.24, 0.0, 1.0) * ATTENUATION;
	vec3 cool = mix(vec3(0.72, 0.76, 1.0), vec3(1.0), smoothstep(0.0, 0.55, w));
	DIFFUSE_LIGHT += w * cool * LIGHT_COLOR / PI;
	DIFFUSE_LIGHT += (1.0 - smoothstep(0.0, 0.6, w)) * vec3(0.36, 0.36, 0.5) * 0.4 * LIGHT_COLOR / PI * (LIGHT_IS_DIRECTIONAL ? 1.0 : ATTENUATION);
	vec3 h = normalize(LIGHT + VIEW);
	float gloss = ROUGHNESS < 0.3 ? 120.0 : 28.0;
	bool dull = v_kind > 9.5 && v_kind < 10.5 || v_kind > 12.5;   // earth and bark do not shine
	if (!dull) SPECULAR_LIGHT += pow(clamp(dot(NORMAL, h), 0.0, 1.0), gloss) * clamp(d, 0.0, 1.0) * ATTENUATION * mix(0.7, 0.14, step(0.3, ROUGHNESS)) * LIGHT_COLOR;
}
