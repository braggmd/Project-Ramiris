// 12/31 [DRAFT - Claude]: the round membrane of white light at the head of the Stair of Seven. Something many-limbed hangs behind it,
// only ever half seen, with a row of pale eyes. `there` 0: it has come out to play.
shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled, shadows_disabled;
uniform float there : hint_range(0.0, 1.0) = 1.0;
float h(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float n2(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h(i), h(i + vec2(1,0)), f.x), mix(h(i + vec2(0,1)), h(i + vec2(1,1)), f.x), f.y); }
void fragment() {
	vec2 p = UV * 2.0 - 1.0; p.y = -p.y; float r = length(p), t = TIME;
	if (r > 1.0) discard;
	float veil = n2(p * 3.0 + vec2(t * 0.05, -t * 0.08)) * 0.6 + n2(p * 8.0 - vec2(0.0, t * 0.12)) * 0.4;
	float body = 1.0 - smoothstep(0.26, 0.62, length((p - vec2(0.12, 0.62)) * vec2(0.62, 0.66)) + (n2(p * 3.2 + 3.0 + t * 0.03) - 0.5) * 0.42);
	float arms = 0.0;
	for (int i = 0; i < 13; i++) {
		float k = float(i), a = 2.95 + k * 0.29 + 0.5 * sin(k * 5.3) + 0.10 * sin(t * 0.23 + k * 1.9);
		vec2 d = vec2(cos(a), sin(a)), q = (p - vec2(0.12, 0.55)) * 0.60; float along = dot(q, d), across = dot(q, vec2(-d.y, d.x)) - 0.24 * sin(along * (3.0 + fract(k * 0.37) * 4.0) + k * 2.1 + t * 0.31) * along;
		arms = max(arms, (1.0 - smoothstep(0.0, 1.0, abs(across) / max(0.01, 0.15 * (1.08 - along)))) * step(0.0, along) * (1.0 - smoothstep(0.55 + 0.4 * fract(k * 0.61), 1.02, along)));
	}
	float shade = clamp(max(body, arms * 0.85), 0.0, 1.0) * (0.72 + 0.28 * veil) * there;
	vec3 c = mix(vec3(0.62, 0.70, 0.86), vec3(0.96, 0.98, 1.0), smoothstep(0.30, 0.75, veil));
	c = mix(c, vec3(0.030, 0.018, 0.055), shade * 0.93);
	float eyes = 0.0;
	for (int i = 0; i < 5; i++) { float k = float(i) - 2.0; vec2 e = vec2(k * 0.185 + 0.08 + 0.03 * sin(k * 4.0), 0.50 - k * k * 0.022 + 0.035 * sin(k * 2.7)); float blink = smoothstep(0.0, 0.06, abs(fract(t * 0.07 + float(i) * 0.31) - 0.5)); eyes += 1.0 - smoothstep(0.55, 1.0, length((p - e) / vec2(0.050 - 0.006 * abs(k), 0.017 * blink + 0.001))); }
	c += vec3(0.86, 0.92, 0.80) * clamp(eyes, 0.0, 1.0) * there;
	c += vec3(0.5, 0.6, 0.8) * smoothstep(0.86, 0.99, r);
	ALBEDO = c * 0.72;
}
