shader_type canvas_item;

// Draws a plant that stands on the bottom of its picture and sways in the current, in the light around it.

#include "res://lighting/light.gdshaderinc"

// How far the top moves to each side, as a share of the plant's height.
uniform float sway = 0.05;
uniform float speed = 0.7;

varying vec2 world_position;
varying float facing;

void vertex() {
	facing = sign(MODEL_MATRIX[0].x);
	vec2 root = MODEL_MATRIX[3].xy;
	float height = (1.0 - UV.y) / TEXTURE_PIXEL_SIZE.y;
	VERTEX.x += height * sway * sin(TIME * speed + root.x * 0.02);
	world_position = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}

void fragment() {
	vec2 relief = texture(NORMAL_TEXTURE, UV).xy * 2.0 - 1.0;
	COLOR.rgb *= light_on(world_position, vec2(relief.x * facing, -relief.y));
}
