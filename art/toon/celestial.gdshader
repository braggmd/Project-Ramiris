// 12/31 [DRAFT - Claude]: the Celestial's flesh, one draw: the mass and every limb. A limb's skin is laid round a curve worked out here from four
// points the game moves (ctrl, four a limb, in the body's own frame); the mass only breathes.
shader_type spatial;
render_mode diffuse_lambert;
uniform vec3 ctrl[112];
uniform float breath = 1.0;      // how far the mass swells
uniform float limp = 0.0;        // 1: nothing moves by itself any more
uniform vec4 skin : source_color = vec4(0.2, 0.13, 0.27, 1.0);
uniform vec4 edge : source_color = vec4(0.46, 0.32, 0.72, 1.0);
varying float v_t;
varying float v_limb;
varying vec3 v_at;
vec3 bez(vec3 a, vec3 b, vec3 c, vec3 d, float t) { float u = 1.0 - t; return a * u * u * u + b * 3.0 * u * u * t + c * 3.0 * u * t * t + d * t * t * t; }
vec3 way(vec3 a, vec3 b, vec3 c, vec3 d, float t) { float u = 1.0 - t; return (b - a) * u * u + (c - b) * 2.0 * u * t + (d - c) * t * t; }
void vertex() {
	v_limb = UV2.x; v_t = UV.x;
	if (UV2.x >= 0.0) {
		int i = int(UV2.x + 0.5) * 4; float t = UV.x;
		vec3 a = ctrl[i], b = ctrl[i + 1], c = ctrl[i + 2], d = ctrl[i + 3];
		vec3 n = cross(b - a, d - a) + vec3(0.0013, 0.0007, 0.0021); n = normalize(n);
		vec3 f = normalize(way(a, b, c, d, t) + vec3(0.0, -0.0001, 0.0));
		vec3 s = normalize(cross(f, n)); n = normalize(cross(s, f));
		vec3 p = bez(a, b, c, d, t); float own = UV2.x * 2.39; float live = (1.0 - limp) * smoothstep(0.1, 1.0, t);
		p += (n * sin(t * 6.0 - TIME * 1.4 + own) + s * cos(t * 5.0 - TIME * 1.1 + own * 1.7)) * live * 0.16;
		vec3 o = n * cos(UV.y) + s * sin(UV.y); float r = UV2.y * (1.0 + 0.07 * sin(t * 46.0 + own));   // ringed, like a worm
		VERTEX = p + o * r; NORMAL = o; v_at = vec3(UV.y, t * 9.0, own);
	} else {
		float q = sin(TIME * 0.9 + VERTEX.y * 1.7 + VERTEX.x * 2.1) + 0.5 * sin(TIME * 1.7 + VERTEX.z * 3.0);
		v_at = VERTEX * 1.6; VERTEX += NORMAL * q * 0.045 * breath * (1.0 - 0.7 * limp);
	}
}
float h1(vec3 p) { p = fract(p * 0.1031); p += dot(p, p.zyx + 31.32); return fract((p.x + p.y) * p.z); }
float noise(vec3 p) {
	vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(h1(i), h1(i + vec3(1,0,0)), f.x), mix(h1(i + vec3(0,1,0)), h1(i + vec3(1,1,0)), f.x), f.y), mix(mix(h1(i + vec3(0,0,1)), h1(i + vec3(1,0,1)), f.x), mix(h1(i + vec3(0,1,1)), h1(i + vec3(1,1,1)), f.x), f.y), f.z);
}
void fragment() {
	float k = noise(v_at * 1.3) * 0.65 + noise(v_at * 4.1) * 0.35;
	vec3 c = skin.rgb * mix(0.3, 1.5, k * k * 1.5);
	if (v_limb >= 0.0) c *= mix(1.1, 0.55, v_t);
	float rim = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	ALBEDO = c; ROUGHNESS = mix(0.26, 0.6, k); SPECULAR = 0.45;
	EMISSION = edge.rgb * rim * 0.16;   // told apart from the dark behind it, never an outline
}
