// v9 co-op prototype (OPTION). Drawn over the main view (P1). Shows P2's view on P2's side of a line through the
// screen centre, perpendicular to the on-screen direction from P1 to P2 (a Voronoi split). The line can sit at any angle.
shader_type canvas_item;

uniform vec2 dir = vec2(1.0, 0.0);      // screen direction P1 -> P2, normalised, y down
uniform vec2 size = vec2(1280.0, 720.0); // overlay size in pixels
uniform float line_px = 4.0;            // divider width
uniform vec4 line_color : source_color = vec4(0.84, 0.80, 0.72, 1.0);   // warm light grey: reads on the night plaza, not team-coloured

void fragment() {
	vec2 p = (UV - 0.5) * size;
	float s = dot(p, dir);
	float half_w = line_px * 0.5;
	if (s < -half_w) {
		discard;   // P1's side: the main view underneath shows through
	}
	vec4 view_b = texture(TEXTURE, UV);
	float on_line = 1.0 - smoothstep(half_w - 0.75, half_w + 0.75, abs(s));
	COLOR = mix(vec4(view_b.rgb, 1.0), line_color, on_line * step(0.5, line_px));
}
