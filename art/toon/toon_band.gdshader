// Ramiris props and proxies: GROUNDED STYLIZED REALISM (Oriid's card 12/09: the Workshop toon look is retired).
// The file keeps its old name and uniforms so every proxy material, the BodyMerge palette and the batchers keep working.
// Look: smooth wrapped light (no flat bands), a soft cool terminator tinted by `shade`, a broad low specular, physical
// lamp falloff and a faint dusk rim. Dusk light and Blend proportions are unchanged.
shader_type spatial;
render_mode diffuse_lambert;
uniform vec4 albedo : source_color = vec4(0.8, 0.8, 0.8, 1.0);
uniform vec4 shade : source_color = vec4(0.35, 0.33, 0.4, 1.0);
uniform vec4 emission : source_color = vec4(0.0, 0.0, 0.0, 1.0);
// Old band settings, kept so saved materials load and BodyMerge's shared-setting check still reads them. Only band_soft
// is used now: it widens the wrap a touch (0.02 default = the house look).
uniform float band_lit = 0.45;
uniform float band_mid = 0.05;
uniform float band_soft = 0.02;
uniform float rim = 0.0;          // dusk rim, 0 for most props
uniform vec4 rim_color : source_color = vec4(1.0, 0.82, 0.55, 1.0);
void fragment() {
	ALBEDO = albedo.rgb;
	EMISSION = emission.rgb;
	ROUGHNESS = 0.85;
	SPECULAR = 0.25;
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
	float d = dot(NORMAL, LIGHT);
	// Wrapped Lambert: light rolls a little past the terminator, like skin, cloth and weathered stone.
	float wrap = 0.22 + band_soft;
	float w = clamp((d + wrap) / (1.0 + wrap), 0.0, 1.0);
	w *= ATTENUATION;                          // sun: shadow; lamps: Godot's physical falloff
	// The terminator leans toward the material's shade hue (cool blue-violet at dusk), never toward black.
	vec3 a = max(lin(albedo.rgb), vec3(0.002));
	vec3 sh = lin(shade.rgb) / a;
	sh /= max(max(sh.r, sh.g), max(sh.b, 0.001));
	vec3 tint = mix(mix(vec3(1.0), sh, 0.4), vec3(1.0), smoothstep(0.0, 0.55, w));
	DIFFUSE_LIGHT += w * tint * LIGHT_COLOR / PI;
	// Bounce: the turned-away side still picks up a cool share of each light, in the shade colour (sky and street
	// bounce a real city would give; keeps shapes readable at dusk without flat bands). Not on shadowed sun faces.
	vec3 bounce = clamp(lin(shade.rgb) / a, vec3(0.0), vec3(1.0));
	DIFFUSE_LIGHT += (1.0 - smoothstep(0.0, 0.6, w)) * bounce * 0.4 * LIGHT_COLOR / PI * (LIGHT_IS_DIRECTIONAL ? 1.0 : ATTENUATION);
	// Broad, low specular: a worn sheen, not plastic.
	vec3 h = normalize(LIGHT + VIEW);
	float s = pow(clamp(dot(NORMAL, h), 0.0, 1.0), 28.0) * clamp(d, 0.0, 1.0) * ATTENUATION;
	SPECULAR_LIGHT += s * 0.18 * LIGHT_COLOR;
	float r = rim * pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 4.0) * smoothstep(0.0, 0.2, d) * ATTENUATION;
	DIFFUSE_LIGHT += lin(rim_color.rgb) / a * r * 0.6 * LIGHT_COLOR / PI;
}
