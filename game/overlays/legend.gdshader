shader_type canvas_item;

// Draws an overlay's scale as a bar, from its low end on the left to its high end.

#include "res://overlays/scale.gdshaderinc"

uniform int overlay = 1;

void fragment() {
	COLOR = vec4(scale_color(overlay, UV.x), 1.0);
}
