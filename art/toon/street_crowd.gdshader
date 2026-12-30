// 12/30: the street's crowd (Art/StreetCrowd.cs). Every townsperson of one kind is one MultiMesh, so a whole street of
// people is a dozen draws. The body is posed here: "poses" holds each bone's matrix for every frame of the walk, the run
// and the stand (3 texels a bone, one row a frame), and each vertex knows its two bones (CUSTOM0).
// INSTANCE_CUSTOM: x = step phase, y = how much they are moving, z = how much of that is running, w = who they are.
shader_type spatial;
uniform sampler2D poses : filter_nearest, repeat_disable;
uniform float idle_len = 4.0;
uniform ivec3 frames = ivec3(16, 12, 24);   // walk, run, stand
varying flat float v_glow;
varying vec3 v_col;

void pose(int start, int count, float u, float w, ivec2 bone, float w1, inout vec4 r0, inout vec4 r1, inout vec4 r2) {
	float f = fract(u) * float(count);
	int a = int(f) % count;
	int b = (a + 1) % count;
	f = fract(f);
	for (int k = 0; k < 2; k++) {
		float bw = (k == 0 ? 1.0 - w1 : w1) * w;
		if (bw < 0.002) continue;
		int x = (k == 0 ? bone.x : bone.y) * 3;
		r0 += bw * mix(texelFetch(poses, ivec2(x, start + a), 0), texelFetch(poses, ivec2(x, start + b), 0), f);
		r1 += bw * mix(texelFetch(poses, ivec2(x + 1, start + a), 0), texelFetch(poses, ivec2(x + 1, start + b), 0), f);
		r2 += bw * mix(texelFetch(poses, ivec2(x + 2, start + a), 0), texelFetch(poses, ivec2(x + 2, start + b), 0), f);
	}
}

void vertex() {
	ivec2 bone = ivec2(CUSTOM0.xy * 255.0 + 0.5);
	vec4 who = INSTANCE_CUSTOM;
	vec4 r0 = vec4(0.0), r1 = vec4(0.0), r2 = vec4(0.0);
	float walk = who.y * (1.0 - who.z), run = who.y * who.z, stand = 1.0 - who.y;
	if (walk > 0.002) pose(0, frames.x, who.x, walk, bone, CUSTOM0.z, r0, r1, r2);
	if (run > 0.002) pose(frames.x, frames.y, who.x, run, bone, CUSTOM0.z, r0, r1, r2);
	if (stand > 0.002) pose(frames.x + frames.y, frames.z, TIME / idle_len * (0.85 + 0.3 * who.w) + who.w * 7.0, stand, bone, CUSTOM0.z, r0, r1, r2);
	vec4 p = vec4(VERTEX, 1.0);
	VERTEX = vec3(dot(r0, p), dot(r1, p), dot(r2, p));
	NORMAL = normalize(vec3(dot(r0.xyz, NORMAL), dot(r1.xyz, NORMAL), dot(r2.xyz, NORMAL)));
	v_col = pow(COLOR.rgb, vec3(2.2));
	v_glow = step(0.75, CUSTOM0.w);
	if (CUSTOM0.w > 0.25 && v_glow < 0.5) {   // cloth: each person's own dye over the kind's colours
		float h = fract(who.w * 5.0);
		vec3 dye = h < 0.2 ? vec3(1.0) : h < 0.4 ? vec3(1.25, 0.95, 0.72) : h < 0.6 ? vec3(0.78, 0.98, 1.32) : h < 0.8 ? vec3(0.88, 1.12, 0.8) : vec3(1.4, 0.82, 0.74);
		float l = dot(v_col, vec3(0.3, 0.6, 0.1));
		v_col = mix(v_col, l * dye, 0.55) * (0.6 + 0.42 * fract(who.w * 37.0));
	}
}

void fragment() {
	ALBEDO = v_col;
	ROUGHNESS = mix(0.78, 0.3, v_glow);
	RIM = 0.25;
	RIM_TINT = 0.5;
	EMISSION = v_col * 1.6 * v_glow;
}
