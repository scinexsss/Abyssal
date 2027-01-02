shader_type canvas_item;

// Hides what the player cannot see. It is drawn over the whole world, so that the distant ocean and
// things that glow are hidden too.

#include "res://sight/sight.gdshaderinc"

varying vec2 world_position;

void vertex() {
	world_position = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}

void fragment() {
	COLOR = vec4(0.0, 0.0, 0.0, 1.0 - visibility_at(world_position));
}
