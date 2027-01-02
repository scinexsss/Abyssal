// What the player can see, worked out by PlayerSight.

// How much of each tile can be seen, from 0 to 1.
global uniform sampler2D tile_visibility : filter_linear, repeat_disable;
// Top left corner and size of the area it covers, in world pixels.
global uniform vec4 tile_visibility_area;

float visibility_at(vec2 world_position) {
	return texture(tile_visibility, (world_position - tile_visibility_area.xy) / tile_visibility_area.zw).r;
}
