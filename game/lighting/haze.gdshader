shader_type canvas_item;
render_mode blend_premul_alpha;

// Adds a faint glow to the air and water around lamps, and hides everything that no lamp reaches. It is
// drawn over the whole world, so that the distant ocean and things that glow are hidden too.

#include "res://lighting/light.gdshaderinc"

uniform float strength = 0.028;

varying vec2 world_position;

void vertex() {
	world_position = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}

void fragment() {
	COLOR = vec4(lamp_light(tile_light_at(world_position).rgb) * strength, 1.0 - visibility_at(world_position));
}
