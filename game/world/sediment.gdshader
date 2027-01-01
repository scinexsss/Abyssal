shader_type canvas_item;

// Draws loose sediment on the ground. UV.x is the distance in pixels below its surface, and UV.y goes
// from 0 at the surface to 1 where it has faded into the ground behind it.

#include "res://world/ground.gdshaderinc"

varying vec2 world_position;

void vertex() {
	world_position = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}

void fragment() {
	// Low waves across the slope show that it is loose, and fade where it gets deep.
	float wave = sin(world_position.x / 7.0 + UV.x / 2.6 + 5.0 * noise(world_position / 40.0));
	vec3 color = paint_ground(world_position, UV.x, 1.0, 0.0);
	color *= 1.0 + 0.07 * wave * smoothstep(4.0, 9.0, UV.x);
	COLOR = vec4(color, smoothstep(-0.2, 0.9, UV.x) * (1.0 - smoothstep(0.72, 1.0, UV.y)));
}
