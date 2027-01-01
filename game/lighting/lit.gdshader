shader_type canvas_item;

// Draws a sprite or tile in the light around it. The texture's normal map gives the surface relief.

#include "res://lighting/light.gdshaderinc"

varying vec2 world_position;
varying vec2 right;
varying vec2 down;

void vertex() {
	world_position = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
	right = normalize(MODEL_MATRIX[0].xy);
	down = normalize(MODEL_MATRIX[1].xy);
}

void fragment() {
	vec2 relief = texture(NORMAL_TEXTURE, UV).xy * 2.0 - 1.0;
	COLOR.rgb *= light_on(world_position, right * relief.x - down * relief.y);
}
