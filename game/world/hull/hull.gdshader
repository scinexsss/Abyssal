shader_type canvas_item;

// Draws hull pieces and wall panels. Grime is laid over them in world coordinates, so that pieces
// that repeat do not look the same everywhere.

#include "res://lighting/light.gdshaderinc"

uniform sampler2D grime : filter_linear_mipmap, repeat_enable;
uniform float grime_size = 384.0;
uniform float grime_strength = 0.8;
// Whether the texture's specular slot holds what glows. HullTileSet puts it there.
uniform bool has_glow = false;
// Set by HullView, for lamps that run low.
uniform vec3 glow_tint : source_color = vec3(1.0);

varying vec2 world_position;

void vertex() {
	world_position = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
}

void fragment() {
	vec2 relief = texture(NORMAL_TEXTURE, UV).xy * 2.0 - 1.0;
	vec3 wear = texture(grime, world_position / grime_size).rgb * 2.0;
	COLOR.rgb *= mix(vec3(1.0), wear, grime_strength) * light_on(world_position, vec2(relief.x, -relief.y));
	if (has_glow) {
		vec4 glow = texture(SPECULAR_SHININESS_TEXTURE, UV);
		COLOR.rgb = mix(COLOR.rgb, glow.rgb * glow_tint, glow.a);
	}
}
