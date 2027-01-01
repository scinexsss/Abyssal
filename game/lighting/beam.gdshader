shader_type canvas_item;
render_mode blend_add;

// The visible part of a beam in the water, drawn on a rectangle that starts at the lamp and points
// along the beam. It fades where the tiles' light does, so solid ground stops it.

#include "res://lighting/light.gdshaderinc"

uniform vec3 color : source_color = vec3(1.0, 0.82, 0.58);
uniform float strength = 0.3;
// Half the width of the beam at the lamp and at the far end, as shares of the rectangle's height.
uniform float near_width = 0.03;
uniform float far_width = 0.45;

varying vec2 world_position;

void vertex() {
	world_position = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}

void fragment() {
	float across = abs(UV.y - 0.5) / mix(near_width, far_width, UV.x);
	float body = pow(max(1.0 - across * across, 0.0), 1.5);
	float fade = pow(1.0 - UV.x, 1.6);
	vec3 arriving = clamp(tile_light_at(world_position).rgb * 2.0, 0.0, 1.0);
	COLOR = vec4(color * body * fade * strength * arriving, 1.0);
}
