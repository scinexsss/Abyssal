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
uniform sampler2D relief : filter_linear_mipmap, repeat_enable, hint_normal;
uniform float surface_size = 512.0;
// How far, in pixels, the outline wanders into the tile. Zero gives straight edges.
uniform float roughness = 0.0;
uniform float ink_width = 1.5;
// How much of the line is left between two solids.
uniform float seam_strength = 0.6;
uniform vec3 ink_color : source_color = vec3(0.012, 0.02, 0.026);
uniform float rim_width = 1.8;
uniform float rim_strength = 0.35;
// Pale silt that settles on ledges.
uniform vec3 silt_color : source_color = vec3(0.50, 0.49, 0.43);
uniform float silt_depth = 6.0;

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
	// Slow changes in tone across many tiles hide that the surface repeats.
	color *= 0.80 + 0.40 * noise(world_position / 210.0) * (0.6 + 0.8 * noise(world_position / 67.0));
	float faces_up = clamp((outline_below - outline) * 0.6, 0.0, 1.0);
	float filled = step(FIRST_FILLED_ROW, cell.y);
	float silt = silt_depth * (0.35 + 1.0 * noise(vec2(world_position.x / 14.0, world_position.y / 40.0)));
	float settled = (1.0 - filled) * faces_up * (1.0 - smoothstep(silt - 1.5, silt + 1.5, depth));
	color = mix(color, silt_color * (0.85 + 0.3 * noise(world_position / 3.0)), 0.75 * settled);
	float rim = smoothstep(ink_width, ink_width + 0.8, depth)
		* (1.0 - smoothstep(ink_width + rim_width * 0.5, ink_width + rim_width, depth));
	color *= 1.0 + rim_strength * rim * faces_up;
	float line = 1.0 - smoothstep(ink_width - 0.8, ink_width + 0.6, depth);
	color = mix(color, ink_color, line * mix(1.0, seam_strength, filled));

	vec2 facing = texture(relief, world_position / surface_size).xy * 2.0 - 1.0;
	facing.y = -facing.y;
	COLOR = vec4(color, max(filled, smoothstep(-0.4, 0.6, depth))) * tint;
	COLOR.rgb *= light_on(world_position, facing);
}
