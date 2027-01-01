// The light on every tile near the view, worked out by WorldLighting. Each shader that draws something
// in the world applies it, which lets surfaces catch light from its own direction and lets screens and
// lamps ignore it.

// RGB is the light of lamps, where values above 1 are brighter than the artwork. Alpha is the share of
// the ocean's light.
global uniform sampler2D tile_light : filter_linear, repeat_disable;
// Top left corner and size of the lit area, in world pixels.
global uniform vec4 tile_light_area;
// Lamp light below which nothing can be seen, and from which everything can.
global uniform vec2 sight_range;

const vec3 OCEAN_LIGHT = vec3(0.56, 0.64, 0.66);
// Fills the shadows between lamps. Where no lamp reaches, haze.gdshader covers everything in black.
const vec3 DARKNESS = vec3(0.17, 0.20, 0.22);
const float RELIEF = 0.55;
// Distance, in world pixels, over which the direction of the light is measured.
const float REACH = 20.0;

vec4 tile_light_at(vec2 world_position) {
	return texture(tile_light, (world_position - tile_light_area.xy) / tile_light_area.zw);
}

float light_strength(vec2 world_position) {
	vec4 light = tile_light_at(world_position);
	return dot(light.rgb, vec3(0.4, 0.4, 0.2)) + light.a * 0.6;
}

// How much can be seen at a place, from 0 to 1. Only lamps count: the ocean is too deep for daylight.
float visibility_at(vec2 world_position) {
	vec3 light = tile_light_at(world_position).rgb;
	return smoothstep(sight_range.x, sight_range.y, max(light.r, max(light.g, light.b)));
}

// Lamps make pools of light: what is left of theirs far away is dimmed further.
vec3 lamp_light(vec3 light) {
	return light * (0.3 + 0.55 * max(light.r, max(light.g, light.b)));
}

// The light on a surface. `facing` is how far it leans right and down in the world, from -1 to 1.
vec3 light_on(vec2 world_position, vec2 facing) {
	vec4 light = tile_light_at(world_position);
	vec3 total = max(OCEAN_LIGHT * light.a, DARKNESS) + lamp_light(light.rgb);
	// Close to a lamp the light levels off, so that pale surfaces keep their color.
	vec3 excess = max(total - 1.0, vec3(0.0));
	total = min(total, vec3(1.0)) + 0.75 * (1.0 - exp(-excess));
	vec2 toward = vec2(
		light_strength(world_position + vec2(REACH, 0.0)) - light_strength(world_position - vec2(REACH, 0.0)),
		light_strength(world_position + vec2(0.0, REACH)) - light_strength(world_position - vec2(0.0, REACH)));
	toward /= max(length(toward), 0.25);
	return total * (1.0 + RELIEF * dot(facing, toward));
}
