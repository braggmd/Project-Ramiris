shader_type spatial;

// PROTOTYPE [GUESS]. One material for the festival street. Stones are a Voronoi break-up, not extra meshes.
uniform vec4 col_a : source_color = vec4(0.416, 0.345, 0.278, 1.0);
uniform vec4 col_b : source_color = vec4(0.357, 0.306, 0.255, 1.0);
uniform vec4 col_c : source_color = vec4(0.455, 0.376, 0.329, 1.0);
uniform vec4 col_d : source_color = vec4(0.478, 0.420, 0.345, 1.0);
uniform vec4 joint_col : source_color = vec4(0.227, 0.180, 0.133, 1.0);
uniform float stone_min = 0.45;
uniform float stone_max = 0.85;
uniform float joint_min = 0.02;
uniform float joint_max = 0.04;
uniform float pool_radius = 2.8;
uniform float pool_gain = 1.16;
uniform float rough_lo = 0.40;
uniform float rough_hi = 0.50;
uniform float field_rough = 0.86;
uniform int lamp_count = 0;
uniform vec2 lamps[20];

float hash21(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

void fragment() {
	vec2 p = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz;
	float scale = max(stone_min, 0.05);
	vec2 g = p / scale;
	vec2 base = floor(g);
	float best = 8.0;
	float second = 8.0;
	vec2 id = base;
	for (int j = -1; j <= 1; j++) {
		for (int i = -1; i <= 1; i++) {
			vec2 cell = base + vec2(float(i), float(j));
			float h = hash21(cell);
			float reach = mix(stone_min, stone_max, h) / scale;
			vec2 site = cell + vec2(hash21(cell + vec2(1.7, 0.0)), hash21(cell + vec2(0.0, 2.3))) * reach;
			float d = distance(g, site);
			if (d < best) {
				second = best;
				best = d;
				id = cell;
			} else if (d < second) {
				second = d;
			}
		}
	}
	float edge = (second - best) * scale;
	float seam = mix(joint_min, joint_max, hash21(id + vec2(4.0, 9.0)));
	float stone = smoothstep(seam * 0.45, seam, edge);
	float pick = hash21(id + vec2(8.0, 3.0));
	vec3 albedo = col_a.rgb;
	if (pick > 0.75) albedo = col_d.rgb;
	else if (pick > 0.5) albedo = col_c.rgb;
	else if (pick > 0.25) albedo = col_b.rgb;
	albedo = mix(joint_col.rgb, albedo, stone);
	float rough = field_rough;
	float near_lamp = pool_radius;
	for (int n = 0; n < 20; n++) {
		if (n < lamp_count) near_lamp = min(near_lamp, distance(p, lamps[n]));
	}
	if (lamp_count > 0 && near_lamp < pool_radius) {
		float t = 1.0 - near_lamp / pool_radius;
		albedo *= mix(1.0, pool_gain, t);
		rough = mix(rough_hi, rough_lo, t);
	}
	ALBEDO = albedo;
	ROUGHNESS = rough;
}
