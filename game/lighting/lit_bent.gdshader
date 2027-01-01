shader_type canvas_item;

// Like lit.gdshader, for pictures whose parts are turned in different directions. It finds out from the
// drawn surface itself which way the picture's right and down point.

#include "res://lighting/light.gdshaderinc"

varying vec2 world_position;

void vertex() {
	world_position = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}

void fragment() {
	vec2 relief = texture(NORMAL_TEXTURE, UV).xy * 2.0 - 1.0;
	vec2 place_x = dFdx(UV);
	vec2 place_y = dFdy(UV);
	vec2 world_x = dFdx(world_position);
	vec2 world_y = dFdy(world_position);
	float turn = sign(place_x.x * place_y.y - place_x.y * place_y.x);
	vec2 right = normalize((world_x * place_y.y - world_y * place_x.y) * turn);
	vec2 down = normalize((world_y * place_x.x - world_x * place_y.x) * turn);
	COLOR.rgb *= light_on(world_position, right * relief.x - down * relief.y);
}
