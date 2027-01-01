// The surface of the ground, painted in world coordinates so that it runs on from tile to tile.

#include "res://lighting/light.gdshaderinc"

uniform sampler2D surface : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D relief : filter_linear_mipmap, repeat_enable, hint_normal;
uniform float surface_size = 512.0;
// Smooths the surface, in steps of half its detail.
uniform float surface_blur = 0.0;
uniform float ink_width = 1.5;
// How much of the line is left between two solids.
uniform float seam_strength = 0.6;
uniform vec3 ink_color : source_color = vec3(0.012, 0.02, 0.026);
uniform float rim_width = 1.8;
uniform float rim_strength = 0.35;
// Pale silt that settles on ledges.
uniform vec3 silt_color : source_color = vec3(0.50, 0.49, 0.43);
uniform float silt_depth = 6.0;

float hash(vec2 cell) {
	cell = fract(cell * vec2(0.1031, 0.1030));
	cell += dot(cell, cell.yx + 33.33);
	return fract((cell.x + cell.y) * cell.x);
}

float noise(vec2 point) {
	vec2 cell = floor(point);
	vec2 f = fract(point);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash(cell), hash(cell + vec2(1.0, 0.0)), f.x),
		mix(hash(cell + vec2(0.0, 1.0)), hash(cell + vec2(1.0, 1.0)), f.x),
		f.y);
}

// The color of the ground in its light. `depth` is the distance in pixels behind its outline, `faces_up`
// is 1 under an upper edge, and `filled` is 1 where the outline is only a seam to another solid.
vec3 paint_ground(vec2 place, float depth, float faces_up, float filled) {
	vec3 color = texture(surface, place / surface_size, surface_blur).rgb;
	// Slow changes in tone across many tiles hide that the surface repeats.
	color *= 0.80 + 0.40 * noise(place / 210.0) * (0.6 + 0.8 * noise(place / 67.0));
	float silt = silt_depth * (0.35 + 1.0 * noise(vec2(place.x / 14.0, place.y / 40.0)));
	float settled = (1.0 - filled) * faces_up * (1.0 - smoothstep(silt - 1.5, silt + 1.5, depth));
	color = mix(color, silt_color * (0.85 + 0.3 * noise(place / 3.0)), 0.75 * settled);
	float rim = smoothstep(ink_width, ink_width + 0.8, depth)
		* (1.0 - smoothstep(ink_width + rim_width * 0.5, ink_width + rim_width, depth));
	color *= 1.0 + rim_strength * rim * faces_up;
	float line = 1.0 - smoothstep(ink_width - 0.8, ink_width + 0.6, depth);
	color = mix(color, ink_color, line * mix(1.0, seam_strength, filled));

	vec2 facing = texture(relief, place / surface_size, surface_blur).xy * 2.0 - 1.0;
	return color * light_on(place, vec2(facing.x, -facing.y));
}
