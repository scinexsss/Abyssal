shader_type canvas_item;

#include "res://lighting/light.gdshaderinc"

// Draws one solid material. The tile's own texture holds the distance to the nearest outlined side,
// and the surface is painted in world coordinates, so that it runs on from tile to tile.

// The lower half of the atlas repeats the upper half for tiles that are filled to their corners.
const vec2 ATLAS_TILES = vec2(16.0, 32.0);
const float FIRST_FILLED_ROW = 16.0;
const float PIXELS_PER_TILE = 32.0;
// Distance, in pixels, that a full value in the tile's texture stands for.
const float DISTANCE_RANGE = 16.0;

uniform sampler2D surface : source_color, filter_linear_mipmap, repeat_enable;
uniform float surface_size = 256.0;
// How far, in pixels, the outline wanders into the tile. Zero gives straight edges.
uniform float roughness = 0.0;
uniform float ink_width = 2.6;
uniform vec3 ink_color : source_color = vec3(0.012, 0.02, 0.026);
uniform float rim_width = 2.4;
uniform float rim_strength = 0.55;

varying vec2 world_position;
varying vec4 tint;

void vertex() {
	world_position = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
	tint = COLOR;
}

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

void fragment() {
	// Sampling stays inside this tile's part of the atlas, because its neighbors there are unrelated.
	vec2 atlas = UV * ATLAS_TILES;
	vec2 cell = floor(atlas);
	vec2 in_tile = atlas - cell;
	const float MARGIN = 0.5 / PIXELS_PER_TILE;
	vec2 here = clamp(in_tile, MARGIN, 1.0 - MARGIN);
	vec2 below = vec2(here.x, min(here.y + 2.0 / PIXELS_PER_TILE, 1.0 - MARGIN));
	float outline = texture(TEXTURE, (cell + here) / ATLAS_TILES).r * DISTANCE_RANGE;
	float outline_below = texture(TEXTURE, (cell + below) / ATLAS_TILES).r * DISTANCE_RANGE;

	float wander = roughness * (0.7 * noise(world_position / 9.0) + 0.3 * noise(world_position / 3.5));
	float depth = outline - wander;

	vec3 color = texture(surface, world_position / surface_size).rgb;
	float faces_up = clamp((outline_below - outline) * 0.6, 0.0, 1.0);
	float rim = smoothstep(ink_width, ink_width + 0.8, depth)
		* (1.0 - smoothstep(ink_width + rim_width * 0.5, ink_width + rim_width, depth));
	color *= 1.0 + rim_strength * rim * faces_up;
	color = mix(ink_color, color, smoothstep(ink_width - 0.8, ink_width + 0.4, depth));

	float filled = step(FIRST_FILLED_ROW, cell.y);
	COLOR = vec4(color, max(filled, smoothstep(-0.4, 0.6, depth))) * tint;
	COLOR.rgb *= light_on(world_position, vec2(0.0));
}
