shader_type canvas_item;

// Tilts a flat texture (the table, rendered in a SubViewport) back like a plane seen from the
// player's seat: the far (top) edge is narrower, and rows shrink towards it. Projective, so
// spacing stays perspective-correct.
//
// Shrinking pixel art with one nearest sample per screen pixel skips whole source rows and
// columns (broken card edges, missing pixels in numbers). Each screen pixel therefore looks at a
// grid of samples over its own area and keeps the brightest one: the light lines and glyphs on
// the dark cards always survive, and the result stays a single unblended texel (no blur).

/// Width of the far edge relative to the near (bottom) edge.
uniform float far_width : hint_range(0.3, 1.0) = 0.86;
/// Samples per screen pixel along each axis (1 = plain nearest sampling).
uniform int samples : hint_range(1, 4) = 2;
/// false = average the samples instead (smoother, but blurry).
uniform bool keep_brightest = true;

vec2 project(vec2 uv) {
	float w = mix(far_width, 1.0, uv.y);
	return vec2((uv.x - 0.5) / w + 0.5, uv.y / w);
}

void fragment() {
	vec2 pixel = fwidth(UV); // this screen pixel's size in UV
	vec4 sum = vec4(0.0);
	vec4 brightest = vec4(0.0);
	float best = -1.0;
	for (int x = 0; x < samples; x++) {
		for (int y = 0; y < samples; y++) {
			vec2 offset = (vec2(float(x), float(y)) + 0.5) / float(samples) - 0.5;
			vec2 source = project(UV + offset * pixel);
			if (source.x >= 0.0 && source.x <= 1.0 && source.y >= 0.0 && source.y <= 1.0) {
				vec4 c = texture(TEXTURE, source);
				sum += vec4(c.rgb * c.a, c.a); // premultiplied, so transparent samples don't darken
				float luma = dot(c.rgb, vec3(0.299, 0.587, 0.114)) * c.a + c.a * 0.001;
				if (luma > best) {
					best = luma;
					brightest = c;
				}
			}
		}
	}
	float count = float(samples * samples);
	if (sum.a <= 0.0) {
		discard;
	}
	COLOR = keep_brightest ? brightest : vec4(sum.rgb / sum.a, sum.a / count);
}
