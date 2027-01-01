shader_type canvas_item;

// The open ocean behind the world: water that darkens with depth, faint shafts of light, rows of
// rock that fade with distance, hydrothermal vents and drifting specks. Lamps in the world are too far
// away to light it.

#include "res://lighting/light.gdshaderinc"

// Set by OceanBackground, in world pixels.
uniform vec2 view_center;
uniform vec2 view_size = vec2(1280.0, 720.0);
uniform float horizon;

uniform vec3 shallow_color : source_color = vec3(0.115, 0.36, 0.45);
uniform vec3 deep_color : source_color = vec3(0.035, 0.14, 0.185);
uniform vec3 rock_color : source_color = vec3(0.012, 0.04, 0.055);
uniform vec3 plume_color : source_color = vec3(0.16, 0.56, 0.62);
uniform vec3 ember_color : source_color = vec3(1.0, 0.42, 0.12);
uniform float shaft_strength = 0.2;
// The water in front of everything, which keeps even the nearest rock from turning black.
uniform vec3 haze_color : source_color = vec3(0.055, 0.227, 0.286);
uniform float haze_strength = 0.28;
// Paints detail on the rock of the nearer layers.
uniform sampler2D rock_surface : source_color, filter_linear_mipmap, repeat_enable;

const int ROCK_LAYERS = 3;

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

// Height of the rock in one layer above that layer's base line.
float ridge(float x, float layer) {
	float hills = noise(vec2(x / 520.0, layer * 17.0));
	float crags = noise(vec2(x / 130.0, layer * 17.0 + 3.0));
	// Raising the noise to a power leaves most of the ground low, with a few tall spires.
	float spires = pow(noise(vec2(x / 190.0, layer * 17.0 + 11.0)), 5.0);
	float height = hills * 190.0 + crags * 70.0 + spires * 420.0;
	// Sharp notches, deeper on high ground, give the rock a broken edge.
	float notches = abs(noise(vec2(x / 44.0, layer * 17.0 + 7.0)) - 0.5) * 0.30
		+ abs(noise(vec2(x / 15.0, layer * 17.0 + 13.0)) - 0.5) * 0.12;
	return height * (0.9 + notches);
}

vec3 water(vec2 uv, vec2 center) {
	float depth = clamp(uv.y * 0.75 + (center.y - horizon) / 2600.0 + 0.12, 0.0, 1.0);
	vec3 color = mix(shallow_color, deep_color, depth);

	// Shafts lean to one side and sway slowly.
	float across = uv.x * 3.2 + uv.y * 0.9 + center.x / 5000.0;
	float shafts = noise(vec2(across * 2.3, TIME * 0.05)) * noise(vec2(across * 5.1 + 9.0, TIME * 0.08));
	color += shallow_color * shafts * shaft_strength * 4.0 * pow(1.0 - uv.y, 1.6);

	// Slow, large changes in brightness keep the water from looking flat.
	float murk = noise((uv * view_size + center * 0.1) / 260.0 + TIME * 0.01);
	return color * (0.88 + 0.24 * murk);
}

// Adds the plume and the glowing chimney of the vents that stand on one layer.
vec3 add_vents(vec3 color, vec2 point, float layer, float haze) {
	const float SPACING = 1500.0;
	float cell = floor(point.x / SPACING);
	float vent_x = (cell + 0.25 + 0.5 * hash(vec2(cell, layer + 40.0))) * SPACING;
	float rise = point.y + ridge(vent_x, layer);
	float dx = point.x - vent_x;
	// The plume widens and wanders as it rises.
	float height = max(-rise, 0.0);
	float drift = (noise(vec2(height / 90.0 - TIME * 0.35, cell)) - 0.5) * height * 0.32;
	float width = 9.0 + height * 0.13;
	float plume = exp(-pow((dx - drift) / width, 2.0)) * exp(-height / 210.0) * step(rise, 12.0);
	plume *= 0.45 + 0.9 * noise(vec2((dx - drift) / 16.0, height / 34.0 - TIME * 0.9));
	color += plume_color * plume * 0.85 * haze;

	float flicker = 0.85 + 0.15 * noise(vec2(TIME * 2.0, cell));
	float ember = exp(-length(vec2(dx, rise * 0.8)) / 26.0);
	return color + ember_color * ember * 0.75 * flicker * haze;
}

// Specks of falling debris, one at most in each cell of a grid.
float specks(vec2 point, float size) {
	point += vec2(TIME * 5.0, -TIME * 9.0);
	vec2 cell = floor(point / size);
	vec2 offset = vec2(hash(cell), hash(cell + 71.0)) * 0.8 + 0.1;
	float distance_to_speck = length(point - (cell + offset) * size);
	float brightness = hash(cell + 133.0);
	return brightness * brightness * (1.0 - smoothstep(0.6, 1.9, distance_to_speck));
}

void fragment() {
	vec2 from_center = (UV - 0.5) * view_size;
	// Slow currents bend what is seen through them, by no more than a pixel or two.
	from_center += 1.6 * (vec2(noise(from_center / 70.0 + TIME * 0.25), noise(from_center / 70.0 - TIME * 0.2 + 9.0)) - 0.5);
	vec3 color = water(UV, view_center);

	for (int i = 0; i < ROCK_LAYERS; i++) {
		float layer = float(i);
		float nearness = (layer + 1.0) / float(ROCK_LAYERS);
		// Farther layers follow the camera more closely, so they seem to move less.
		float parallax = 0.12 + 0.22 * layer;
		vec2 point = from_center + vec2(view_center.x, view_center.y - horizon) * parallax;
		point.y -= 150.0 + 90.0 * layer;

		color = add_vents(color, point, layer, 0.35 + 0.65 * nearness);

		float inside = point.y + ridge(point.x, layer);
		// Far above the rock the exponentials below would grow without limit.
		float into = max(inside, 0.0);
		vec3 rock = mix(deep_color * 1.05, rock_color, nearness * 0.85);
		// Nearer rock shows more of its surface. Tall faces stretch it downward.
		vec3 surface = texture(rock_surface, vec2(point.x + point.y * 0.25, point.y * 0.45) / (520.0 + 160.0 * layer)).rgb;
		rock *= mix(1.0, dot(surface, vec3(0.9)) * 2.2, 0.30 + 0.60 * nearness);
		// Light from above catches the crest and fades down the face. Deep down the murk takes over.
		rock += shallow_color * (0.10 * exp(-into / 7.0) + 0.13 * exp(-into / 90.0) * nearness);
		rock = mix(rock, water(UV, view_center) * 0.72, (1.0 - nearness) * 0.45 + 0.25 * smoothstep(60.0, 420.0, inside));
		color = mix(color, rock, smoothstep(-0.8, 0.8, inside));
	}

	color = mix(color, haze_color, haze_strength);
	color += vec3(0.5, 0.8, 0.85) * 0.30 * specks(from_center + view_center * 0.5, 74.0);
	color += vec3(0.5, 0.8, 0.85) * 0.45 * specks(from_center + view_center * 0.8 + 31.0, 118.0);

	// A little noise hides the bands that smooth dark colors would show.
	color += (hash(FRAGCOORD.xy) - 0.5) / 255.0;
	COLOR = vec4(color * OCEAN_LIGHT, 1.0);
}
