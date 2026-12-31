shader_type canvas_item;

// Multiplies everything drawn so far by the light on each tile, and adds a faint glow in the air and
// water around bright lights.

uniform sampler2D screen : hint_screen_texture, filter_nearest, repeat_disable;
// Set by WorldLighting, with one pixel for each tile. RGB is the light of lamps, where values above 1
// are brighter than the artwork. Alpha is the share of the ocean's light.
uniform sampler2D light_map : filter_linear, repeat_disable;
uniform vec3 ocean_light = vec3(0.50, 0.60, 0.64);
// Keeps places that no light reaches just visible.
uniform vec3 darkness = vec3(0.17, 0.20, 0.22);
uniform float glow = 0.07;
// Share of lamp light that falls on the open ocean's distant background.
uniform float lamp_on_ocean = 0.12;

void fragment() {
	vec4 light = texture(light_map, UV);
	// Only open ocean has the ocean's full light. What is seen there is far behind any lamp.
	float open_ocean = smoothstep(0.75, 1.0, light.a);
	vec3 total = max(ocean_light * light.a, darkness) + light.rgb * mix(1.0, lamp_on_ocean, open_ocean);
	COLOR = vec4(texture(screen, SCREEN_UV).rgb * total + light.rgb * glow, 1.0);
}
