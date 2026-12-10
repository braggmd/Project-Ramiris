// v10 grounded look (art thread 12/09): the dusk sky Oriid liked in Framer's "Ramiris Core" board. Slate-blue top, an
// apricot band at the horizon, soft cumulus lit gold on the sun side with cool slate undersides, haze low down.
// Static (no TIME), so the radiance map is built once. Colours are uniforms so other moods can reuse it.
shader_type sky;

uniform vec3 top_color : source_color = vec3(0.16, 0.22, 0.32);
uniform vec3 horizon_color : source_color = vec3(0.92, 0.66, 0.45);
uniform vec3 ground_color : source_color = vec3(0.12, 0.11, 0.12);
uniform vec3 haze_color : source_color = vec3(0.55, 0.52, 0.55);
uniform vec3 cloud_lit : source_color = vec3(1.0, 0.72, 0.45);
uniform vec3 cloud_shade : source_color = vec3(0.27, 0.29, 0.38);
uniform vec3 sun_glow : source_color = vec3(1.0, 0.75, 0.45);
uniform float horizon_curve = 0.6;
uniform float coverage : hint_range(0.0, 1.0) = 0.5;
uniform float cloud_scale = 1.5;
uniform float energy = 1.0;

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1, 0)), u.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), u.x), u.y);
}
float fbm(vec2 p) {
	float v = 0.0, a = 0.5;
	for (int k = 0; k < 6; k++) { v += a * noise(p); p = p * 2.03 + vec2(17.3, 9.1); a *= 0.5; }
	return v;
}
float clouds(vec2 uv) {
	float base = fbm(uv * vec2(1.0, 1.8));   // a little stretched along the wind
	return smoothstep(coverage, coverage + 0.22, base);
}

void sky() {
	vec3 d = normalize(EYEDIR);
	vec3 sd = LIGHT0_ENABLED ? normalize(LIGHT0_DIRECTION) : normalize(vec3(-0.9, 0.1, 0.3));
	float h = d.y;
	float t = pow(smoothstep(0.0, 0.2, h), horizon_curve);
	// warmer toward the sun along the horizon
	float toward = clamp(dot(normalize(vec3(d.x, 0.0, d.z)), normalize(vec3(sd.x, 0.0, sd.z))) * 0.5 + 0.5, 0.0, 1.0);
	vec3 hz = mix(mix(haze_color, horizon_color, 0.55), horizon_color, toward);
	vec3 col = mix(hz, top_color, t);
	float g = max(dot(d, sd), 0.0);
	col += sun_glow * (pow(g, 8.0) * 0.35 + pow(g, 200.0) * 1.2) * smoothstep(-0.02, 0.05, h);
	if (h > 0.0) {
		vec2 uv = d.xz / (h + 0.12) * cloud_scale;
		float c = clouds(uv);
		// lit from the sun side: density a little toward the sun vs here
		vec2 toSun = normalize(sd.xz + vec2(1e-4)) * 0.12;
		float c2 = clouds(uv + toSun);
		float lit = clamp(0.3 + (c - c2) * 3.0 + (1.0 - c) * 0.5, 0.0, 1.0);
		lit = mix(lit, 1.0, pow(g, 3.0) * 0.6);
		vec3 cc = mix(cloud_shade, cloud_lit, lit * (0.55 + 0.45 * toward));
		float fade = smoothstep(0.01, 0.08, h) * (1.0 - smoothstep(0.25, 0.7, h) * 0.75);
		col = mix(col, cc, c * fade);
	} else {
		col = mix(hz * 0.6, ground_color, clamp(-h * 6.0, 0.0, 1.0));
	}
	COLOR = col * energy;
}
