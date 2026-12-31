// 12/31 [DRAFT - Claude]: a pale eye with a faint slit, looking down its own -Z. The instance colour is the eye's own light.
shader_type spatial;
render_mode unshaded;
varying vec3 v_p; varying vec3 v_c;
void vertex() { v_p = VERTEX; v_c = COLOR.rgb; }
void fragment() {
	vec3 n = normalize(v_p); float front = smoothstep(0.35, 0.6, -n.z);
	float slit = (1.0 - smoothstep(0.03, 0.1, abs(n.x) + 0.2 * n.y * n.y)) * front;
	ALBEDO = mix(v_c * mix(0.42, 1.0, front), v_c * 0.4, slit);
}
