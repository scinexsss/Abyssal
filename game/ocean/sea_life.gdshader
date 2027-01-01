shader_type canvas_item;

// Moves the distant animals of SeaLife. Each one beats at its own moment, from its instance number.

// How far the tail swings, as a share of the animal's length.
uniform float wag = 0.0;
// How far the body widens and narrows.
uniform float pulse = 0.0;
// Beats, in radians per second.
uniform float beat = 6.0;

void vertex() {
	float phase = TIME * beat + float(INSTANCE_ID) * 2.4;
	// The head leads and the tail follows, so only the back half moves much.
	VERTEX.x += VERTEX.x * wag * 0.5 * sin(phase) * step(VERTEX.x, 0.0);
	VERTEX.y += -VERTEX.x * wag * sin(phase) * step(VERTEX.x, 0.0);
	VERTEX.x *= 1.0 + pulse * sin(phase);
	VERTEX.y *= 1.0 - pulse * 0.6 * sin(phase);
}
