// Art kit surface: GROUNDED STYLIZED REALISM (Oriid 12/09: no toon shading; anchors Elden Ring, Sekiro, Halo; shapes
// read like Jak, Ratchet, Sly, Dark Cloud). The file keeps its old name and uniforms so ToonKit, ClimateDress, the batchers
// and saved materials keep working. Smooth wrapped light, cool blue-violet terminator (never black), soft specular, wet
// sheen. Pair with art/kit/lighting/dusk_environment.tres. Godot 4.7, Forward+ and Compatibility.
shader_type spatial;
render_mode diffuse_lambert;

uniform vec4 albedo : source_color = vec4(0.6, 0.55, 0.5, 1.0);
uniform sampler2D albedo_texture : source_color, filter_linear_mipmap, hint_default_white;
uniform vec4 emission : source_color = vec4(0.0, 0.0, 0.0, 1.0);
uniform float emission_energy = 0.0;
// Old band settings, kept so saved materials load. band_soft widens the light wrap and shadow_level sets the bounce.
uniform float band_low : hint_range(0.0, 1.0) = 0.33;
uniform float band_high : hint_range(0.0, 1.0) = 0.66;
uniform float band_soft : hint_range(0.0, 0.2) = 0.02;   // edge softness; 0 = hard
uniform float shadow_level : hint_range(0.0, 1.0) = 0.27; // brightness of the shadow band
uniform float mid_level : hint_range(0.0, 1.0) = 0.6;
// Shadows go blue-violet, never black.
uniform vec4 shadow_tint : source_color = vec4(0.62, 0.66, 0.92, 1.0);
uniform vec4 rim_color : source_color = vec4(1.0, 0.82, 0.62, 1.0);
uniform float rim_strength : hint_range(0.0, 1.0) = 0.06;
// Rim only on walls and bodies: fades out on up-facing surfaces (floors, roofs) so large ground never washes out.
uniform float rim_floor_cut : hint_range(0.0, 1.0) = 0.6;
uniform float rim_width : hint_range(0.0, 1.0) = 0.35;
uniform float saturation : hint_range(0.0, 2.0) = 1.0;
// v9 regional art (DRAFT, 12/04): weather on every toon surface, set each frame by WeatherLook (project shader globals).
// rm_wet 0..1 darkens and cools what is out in the rain; rm_snow 0..1 settles white on up-facing faces.
// weather_cover 0 keeps a material dry (indoor sets, emissive lamps, characters' faces can opt out).
global uniform float rm_wet;
global uniform float rm_snow;
uniform float weather_cover : hint_range(0.0, 1.0) = 1.0;

void fragment() {
	vec3 c = albedo.rgb * texture(albedo_texture, UV).rgb;
	float l = dot(c, vec3(0.299, 0.587, 0.114));
	vec3 a = mix(vec3(l), c, saturation);
	float upw = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).y;
	float wet = rm_wet * weather_cover;
	a *= mix(1.0, 0.68, wet);
	a = mix(a, a * vec3(0.9, 0.96, 1.08), wet);
	float snow = rm_snow * weather_cover * smoothstep(0.35, 0.75, upw);
	a = mix(a, vec3(0.93, 0.95, 0.98), snow);
	ALBEDO = a;
	// weathered surfaces; wet up-facing ground turns glossy
	ROUGHNESS = mix(0.82, 0.3, wet * smoothstep(0.5, 0.9, upw));
	SPECULAR = 0.4;
	EMISSION = emission.rgb * emission_energy;
	float rim = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 1.0 / max(rim_width, 0.01));
	rim *= 1.0 - smoothstep(rim_floor_cut, 0.95, upw);
	// wet ground catches a faint cool sky sheen
	EMISSION += vec3(0.05, 0.07, 0.1) * wet * smoothstep(0.6, 1.0, upw) * pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	EMISSION += rim_color.rgb * rim * rim_strength * c;
}

void light() {
	float d = dot(NORMAL, LIGHT);
	float wrap = 0.18 + band_soft;
	float w = clamp((d + wrap) / (1.0 + wrap), 0.0, 1.0) * ATTENUATION;
	// the terminator leans blue-violet (shadow_tint), fading to neutral in full light
	vec3 tint = mix(mix(vec3(1.0), shadow_tint.rgb, 0.55), vec3(1.0), smoothstep(0.0, 0.5, w));
	DIFFUSE_LIGHT += w * tint * LIGHT_COLOR / PI;
	// bounce: the turned-away side keeps a cool share of the light (shadow_level of it), so dusk shapes stay readable
	DIFFUSE_LIGHT += (1.0 - smoothstep(0.0, 0.6, w)) * shadow_tint.rgb * shadow_level * 1.3 * LIGHT_COLOR / PI * (LIGHT_IS_DIRECTIONAL ? 1.0 : ATTENUATION);
	vec3 h = normalize(LIGHT + VIEW);
	float gloss = mix(24.0, 96.0, 1.0 - ROUGHNESS);
	SPECULAR_LIGHT += pow(clamp(dot(NORMAL, h), 0.0, 1.0), gloss) * clamp(d, 0.0, 1.0) * ATTENUATION * mix(0.12, 0.5, 1.0 - ROUGHNESS) * LIGHT_COLOR;
}
