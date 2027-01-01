// The colors of each overlay from the low end of its scale to the high end. The world and the legend
// both use them. The number matches the Overlay enum.
const int PRESSURE = 1;

vec3 scale_color(int shown, float share) {
	if (shown == PRESSURE) {
		// Darker with depth, like a sea chart.
		vec3 shallow = vec3(0.86, 0.80, 0.62);
		vec3 middle = vec3(0.27, 0.52, 0.55);
		vec3 deep = vec3(0.09, 0.10, 0.27);
		return share < 0.4 ? mix(shallow, middle, share / 0.4) : mix(middle, deep, (share - 0.4) / 0.6);
	}
	// Thin air is a warning, so oxygen runs from red to cyan.
	vec3 none = vec3(0.72, 0.20, 0.16);
	vec3 thin = vec3(0.62, 0.55, 0.45);
	vec3 full = vec3(0.34, 0.82, 0.86);
	return share < 0.45 ? mix(none, thin, share / 0.45) : mix(thin, full, (share - 0.45) / 0.55);
}
