// Ramiris VFX toon band (DRAFT, art thread). Shared by vfx_band_add, vfx_band_mix and vfx_band_shadow.
// Three flat bands (core, mid, edge) cut from a soft shape mask, no outlines, matching the Workshop toon look.
// The particle process material drives COLOR.a over life (alpha curve); the bands slide toward the core as it fades.
uniform vec4 core_color : source_color = vec4(1.0, 0.82, 0.48, 1.0);
uniform vec4 mid_color : source_color = vec4(1.0, 0.48, 0.18, 1.0);
uniform vec4 edge_color : source_color = vec4(0.88, 0.27, 0.16, 1.0);
uniform float band_core : hint_range(0.0, 1.0) = 0.66;
uniform float band_mid : hint_range(0.0, 1.0) = 0.33;
uniform float band_floor : hint_range(0.0, 0.5) = 0.04;   // below this the mask is cut (no soft fringe)
uniform float soft_edge : hint_range(0.0, 0.2) = 0.03;    // 0 = hard toon step; 0.03 keeps the steps from aliasing
uniform float life_shrink : hint_range(0.0, 1.0) = 0.5;   // how far the bands slide inward as the particle ages
uniform float glow_boost : hint_range(1.0, 4.0) = 1.0;    // >1 only on additive light effects, feeds the Environment glow
uniform bool billboard = true;
uniform sampler2D shape_tex : hint_default_white, filter_linear_mipmap;  // red channel: soft mask (radial, tongue, streak, shard)

void vertex() {
	if (billboard) {
		mat4 bb = mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
		bb = bb * mat4(vec4(length(MODEL_MATRIX[0].xyz), 0.0, 0.0, 0.0), vec4(0.0, length(MODEL_MATRIX[1].xyz), 0.0, 0.0), vec4(0.0, 0.0, length(MODEL_MATRIX[2].xyz), 0.0), vec4(0.0, 0.0, 0.0, 1.0));
		MODELVIEW_MATRIX = VIEW_MATRIX * bb;
	}
}

vec4 band_color(vec2 uv, vec4 vcol) {
	float life = vcol.a;                       // 1 at birth, 0 at death (alpha curve)
	float m = texture(shape_tex, uv).r * mix(1.0, life, life_shrink);
	float a_edge = smoothstep(band_floor, band_floor + soft_edge, m);
	float a_mid = smoothstep(band_mid, band_mid + soft_edge, m);
	float a_core = smoothstep(band_core, band_core + soft_edge, m);
	vec3 col = mix(mix(edge_color.rgb, mid_color.rgb, a_mid), core_color.rgb, a_core) * vcol.rgb;
	float a = a_edge * mix(edge_color.a, mix(mid_color.a, core_color.a, a_core), a_mid);
	return vec4(col * glow_boost, a);
}
