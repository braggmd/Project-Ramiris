// Ramiris toon band for props and proxies (DRAFT, art thread). Workshop toon render: three flat bands, no outlines.
// Lit colour, a mid band (45% lit + 55% shade) and the shade colour. Thresholds match render_glb.py previews.
shader_type spatial;
render_mode diffuse_lambert, specular_disabled;
uniform vec4 albedo : source_color = vec4(0.8, 0.8, 0.8, 1.0);
uniform vec4 shade : source_color = vec4(0.35, 0.33, 0.4, 1.0);
uniform vec4 emission : source_color = vec4(0.0, 0.0, 0.0, 1.0);
uniform float band_lit = 0.45;
uniform float band_mid = 0.05;
uniform float band_soft = 0.02;
uniform float rim = 0.0;          // dusk rim, 0 for most props
uniform vec4 rim_color : source_color = vec4(1.0, 0.82, 0.55, 1.0);
void fragment() {
	// Albedo is the lit colour, so ambient light tints by the surface colour; light() divides it back out.
	ALBEDO = albedo.rgb;
	EMISSION = emission.rgb;
}
vec3 lin(vec3 c) {
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
	// Compatibility does not linearize source_color uniforms read in light(); do it here so all renderers match.
	return mix(c / 12.92, pow((c + 0.055) / 1.055, vec3(2.4)), step(0.04045, c));
#else
	return c;
#endif
}
void light() {
	// The sun bands on light times shadow. Lamps band on the light's angle only, and their distance falloff is three bands
	// of its own (full near, two thirds, one third, none past the range), so a lit room is not lit to the far wall.
	float d = dot(NORMAL, LIGHT) * (LIGHT_IS_DIRECTIONAL ? ATTENUATION : 1.0);
	float fall = LIGHT_IS_DIRECTIONAL ? 1.0
		: (smoothstep(0.0, 0.04, ATTENUATION) + smoothstep(0.33 - band_soft, 0.33 + band_soft, ATTENUATION) + smoothstep(0.66 - band_soft, 0.66 + band_soft, ATTENUATION)) / 3.0;
	float lit = smoothstep(band_lit - band_soft, band_lit + band_soft, d);
	float mid = smoothstep(band_mid - band_soft, band_mid + band_soft, d);
	vec3 a = lin(albedo.rgb), sh = lin(shade.rgb);
	vec3 mid_col = mix(sh, a, 0.45);
	vec3 c = mix(mix(sh, mid_col, mid), a, lit);
	float r = rim * pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 4.0) * step(0.05, d);
	DIFFUSE_LIGHT += (c + lin(rim_color.rgb) * r) / max(a, vec3(0.002)) * LIGHT_COLOR / PI * fall;
}
