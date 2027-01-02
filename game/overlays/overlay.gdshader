shader_type canvas_item;

// Colors tiles by their place on the scale of the shown overlay. Pressure looks like a depth chart,
// with contour lines. Oxygen is a grid of bubbles that grow with it. So the two differ by more than
// color. Like the world itself, it shows nothing where the player cannot see.

#include "res://lighting/light.gdshaderinc"
#include "res://overlays/scale.gdshaderinc"

const float KILOPASCALS_PER_LINE = 100.0;

uniform int overlay = 1;
// One pixel per tile, in the unit of the overlay. Tiles without a value are below zero.
uniform sampler2D values : filter_nearest, repeat_disable;
uniform vec2 tiles = vec2(1.0);
// The ends of the overlay's scale. Pressure runs between them logarithmically.
uniform float low;
uniform float high = 1.0;

// Whether a contour line runs between two tiles.
float is_line(float here, float there) {
	return step(0.0, there) * step(0.5, abs(floor(here / KILOPASCALS_PER_LINE) - floor(there / KILOPASCALS_PER_LINE)));
}

vec4 draw_pressure(float pressure, vec2 uv) {
	float share = clamp(log(max(pressure, low) / low) / log(high / low), 0.0, 1.0);
	vec2 in_tile = fract(uv * tiles) - 0.5;
	vec2 next_tile = sign(in_tile) / tiles;
	float across = is_line(pressure, texture(values, uv + vec2(next_tile.x, 0.0)).r) * step(0.47, abs(in_tile.x));
	float along = is_line(pressure, texture(values, uv + vec2(0.0, next_tile.y)).r) * step(0.47, abs(in_tile.y));
	return vec4(mix(scale_color(PRESSURE, share), vec3(0.8, 0.9, 0.9), 0.5 * max(across, along)), 0.68);
}

vec4 draw_oxygen(float density, vec2 uv) {
	float share = clamp(density / high, 0.0, 1.0);
	vec2 grid = uv * tiles * 2.0;
	float radius = 0.06 + 0.20 * sqrt(share);
	float soft = fwidth(grid.x);
	float bubble = 1.0 - smoothstep(radius - soft, radius + soft, length(fract(grid) - 0.5));
	vec3 color = scale_color(overlay, share);
	return mix(vec4(color * 0.30, 0.62), vec4(color, 0.90), bubble);
}

varying vec2 world_position;

void vertex() {
	world_position = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}

void fragment() {
	float value = texture(values, UV).r;
	if (value < 0.0) {
		// Solids and tiles without a value recede, so that the overlay stands out.
		COLOR = vec4(0.015, 0.022, 0.028, 0.62);
	} else {
		COLOR = overlay == PRESSURE ? draw_pressure(value, UV) : draw_oxygen(value, UV);
	}
	COLOR.a *= visibility_at(world_position);
}
