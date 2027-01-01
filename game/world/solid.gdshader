shader_type canvas_item;

// Draws one solid material. The tile's own texture holds the distance to the nearest outlined side.

#include "res://world/ground.gdshaderinc"

// The lower half of the atlas repeats the upper half for tiles that are filled to their corners.
const vec2 ATLAS_TILES = vec2(16.0, 32.0);
const float FIRST_FILLED_ROW = 16.0;
const float PIXELS_PER_TILE = 32.0;
// Distance, in pixels, that a full value in the tile's texture stands for.
const float DISTANCE_RANGE = 16.0;

// How far, in pixels, the outline wanders into the tile. Zero gives straight edges.
uniform float roughness = 0.0;

varying vec2 world_position;
varying vec4 tint;

void vertex() {
	world_position = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
	tint = COLOR;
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

	float faces_up = clamp((outline_below - outline) * 0.6, 0.0, 1.0);
	float filled = step(FIRST_FILLED_ROW, cell.y);
	COLOR = vec4(paint_ground(world_position, depth, faces_up, filled), max(filled, smoothstep(-0.4, 0.6, depth))) * tint;
}
