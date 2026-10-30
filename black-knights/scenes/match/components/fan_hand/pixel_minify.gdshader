shader_type canvas_item;

// For pixel art drawn smaller (and turned) than its texture: one nearest sample per screen pixel
// would skip whole rows and columns, so each screen pixel checks a small grid over its own area
// and keeps the brightest texel. Thin light lines survive and nothing gets blurred.

uniform int samples : hint_range(1, 4) = 2;

varying vec4 tint;

void vertex() {
	tint = COLOR; // modulate; in fragment() COLOR already has the (nearest) texel multiplied in
}

void fragment() {
	vec2 pixel = fwidth(UV);
	vec4 brightest = vec4(0.0);
	float best = -1.0;
	for (int x = 0; x < samples; x++) {
		for (int y = 0; y < samples; y++) {
			vec2 offset = (vec2(float(x), float(y)) + 0.5) / float(samples) - 0.5;
			vec4 c = texture(TEXTURE, clamp(UV + offset * pixel, vec2(0.0), vec2(1.0)));
			float luma = dot(c.rgb, vec3(0.299, 0.587, 0.114)) * c.a + c.a * 0.001;
			if (luma > best) {
				best = luma;
				brightest = c;
			}
		}
	}
	COLOR = brightest * tint;
}
