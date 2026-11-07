// One shared rune shader for every polarity seal (VFX brief §3 "One shared rune shader, many polarities").
// Draws a ring of Elder Futhark glyphs from the atlas (6x4 cells, white on transparent), tinted by the polarity color.
// Each glyph's cell index comes from remiris_futhark_glyph_atlas.json (RuneScript.cs encodes the polarity's name).
// reveal (0..1) writes the ring in clockwise with a burning edge; charge drives emission; overload_stage
// 0 Safe / 1 Warning / 2 Critical / 3 Exploding follows the art sheet's overload row.
// Plain uniforms (not instance uniforms) so it also runs on the Compatibility renderer used for screenshots.
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never;

uniform sampler2D atlas : source_color, filter_linear_mipmap, repeat_disable;
uniform int atlas_cols = 6;
uniform int atlas_rows = 4;
uniform int glyph_count = 12;
uniform int glyphs[32];
uniform vec4 axis_color : source_color = vec4(1.0);
uniform vec4 stage_color : source_color = vec4(1.0);
uniform vec4 rim_color : source_color = vec4(0.86, 0.72, 0.47, 1.0);
uniform float reveal : hint_range(0.0, 1.0) = 1.0;
uniform float charge : hint_range(0.0, 1.0) = 0.0;
uniform int overload_stage = 0;
uniform float spin = 0.25;          // turns per second
uniform float r_in = 0.62;          // glyph band, in UV radius (quad edge = 1.0)
uniform float r_out = 0.86;
uniform float fade : hint_range(0.0, 1.0) = 1.0;
uniform float stored_mark = 0.0;    // v7.1: >0.5 breaks the charge arc into dashes. A stored charge, not a live focus.

const float TAU_ = 6.28318530718;

float hash(float n) { return fract(sin(n) * 43758.5453); }

void fragment() {
    vec2 p = UV * 2.0 - 1.0;
    float r = length(p);
    float stage = float(overload_stage);
    // Critical: the seal wobbles and spins faster; Exploding: it expands outward as it shatters.
    float wob = stage >= 2.0 ? sin(TIME * 11.0) * 0.02 : 0.0;
    float expand = stage >= 3.0 ? 1.0 + 0.25 * fract(TIME * 1.5) : 1.0;
    r = r / expand + wob;
    float ang_static = atan(p.y, p.x);
    float a_static01 = fract(ang_static / TAU_ + 0.25);                // 0 at 12 o'clock
    float spin_rate = spin * (1.0 + stage * 0.8);
    float a01 = fract(a_static01 + TIME * spin_rate);

    // glyph band
    float band = (r - r_in) / (r_out - r_in);
    float slot = a01 * float(glyph_count);
    int idx = int(floor(slot)) % max(glyph_count, 1);
    float local = fract(slot);
    float g = 0.0;
    if (band >= 0.0 && band <= 1.0) {
        int cell = glyphs[idx];
        vec2 cr = vec2(float(cell % atlas_cols), float(cell / atlas_cols));
        // a little padding inside each slot so neighbouring glyphs don't touch
        vec2 luv = vec2(mix(-0.12, 1.12, local), 1.0 - band);
        if (luv.x >= 0.0 && luv.x <= 1.0)
            g = texture(atlas, (cr + luv) / vec2(float(atlas_cols), float(atlas_rows))).a;
    }

    // two thin rim lines (the gold seal), tinted toward the axis color
    float rim = smoothstep(0.018, 0.0, abs(r - (r_out + 0.05))) + smoothstep(0.012, 0.0, abs(r - (r_in - 0.04)));

    // Warning: hairline crack + amber flicker. Critical: radial cracks.
    float cracks = 0.0;
    if (stage >= 1.0) {
        float n = stage >= 2.0 ? 7.0 : 1.0;
        float ca = fract(a_static01 * n + hash(n));
        cracks = smoothstep(0.012, 0.0, abs(ca - 0.5)) * step(r_in - 0.08, r) * step(r, r_out + 0.08);
    }
    float flick = stage == 1.0 ? 0.65 + 0.35 * abs(sin(TIME * 14.0)) : 1.0;

    // reveal mask with a burning edge
    float mask = smoothstep(reveal + 0.001, reveal - 0.03, a_static01);
    float edge = smoothstep(0.05, 0.0, abs(a_static01 - reveal)) * step(reveal, 0.999) * step(0.001, reveal);

    float stage_mix = stage == 0.0 ? 0.0 : stage == 1.0 ? 0.35 : stage == 2.0 ? 0.6 : 0.85;
    vec3 col = mix(axis_color.rgb, stage_color.rgb, stage_mix);
    vec3 rimc = mix(rim_color.rgb, col, 0.5);

    // v7.0: the futhark band stays up (about 45% opacity). Charge is the outer ring, not a wipe of the glyphs.
    float track_r = r_out + 0.07;
    // Full stroke is about 2*ring_w of the seal radius. At the gameplay camera (~4 m, fov 75) that is ~6 px at 1080p and ~4 px at 720p.
    float ring_w = 0.034;
    float track = smoothstep(ring_w, 0.0, abs(r - track_r));
    float arc = track * step(a_static01, clamp(charge, 0.0, 1.0));
    // Stored charge is a dashed arc. A live focus stays a solid arc. Shape, not color.
    if (stored_mark > 0.5) {
        float seg = fract(a_static01 * 5.0);
        arc *= step(0.38, seg);
    }
    vec3 track_col = vec3(0.922, 0.937, 0.910); // #EBEFE8
    vec3 arc_col = mix(col, vec3(1.0), 0.35);

    float a = (g * 0.45 + rim * 0.25 + cracks * 0.9) * fade * flick;
    a += track * 0.15 * fade;
    a += arc * 0.95 * fade;
    a += edge * 0.35 * fade;
    ALBEDO = col * g * 0.45 + rimc * rim * 0.25 + track_col * track * 0.15 + arc_col * arc + stage_color.rgb * cracks;
    EMISSION = arc_col * arc * (0.4 + charge) + col * g * 0.15;
    ALPHA = clamp(a, 0.0, 1.0);
}
