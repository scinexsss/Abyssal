"""Renders the small animals that drift in the distance, each centered on its canvas.

Run it from any folder: python art/blender/sea_life.py
"""

import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import studio
from studio import loft, prism, tube


def fish():
    """A slender fish that faces right. Only ever seen small and far away."""
    body = loft([(-0.34, 0, 0.012, 0.010), (-0.24, 0, 0.040, 0.025), (-0.05, 0, 0.088, 0.045), (0.12, 0, 0.096, 0.05),
                 (0.26, 0, 0.066, 0.04), (0.34, 0, 0.018, 0.015)], "pale")
    body.rotation_euler = (0, math.pi / 2, 0)
    for side in (-1, 1):
        prism([(-0.31, 0), (-0.47, side * 0.13), (-0.41, 0)], -0.006, 0.006, "pale", 0.003)
    prism([(0.06, 0.08), (-0.08, 0.155), (-0.14, 0.06)], -0.005, 0.005, "pale", 0.003)


def jellyfish():
    """A bell with trailing arms, lit from inside."""
    loft([(-0.02, 0, 0.21, 0.20), (0.02, 0, 0.225, 0.21), (0.12, 0, 0.19, 0.18), (0.20, 0, 0.11, 0.10), (0.235, 0, 0.02, 0.02)], "pale")
    for i in range(5):
        x = -0.16 + i * 0.08
        tube([(x + 0.02 * math.sin(i * 2 + z * 1.4), -0.02 - z * 0.055) for z in range(8)], 0.007, 0, "cyan")
    studio.ball(0, 0.09, 0.055, -0.20, "cyan", (1.6, 0.5, 0.8))


def main():
    for draw in (fish, jellyfish):
        studio.reset(samples=40)
        draw()
        color, _, glow = studio.render(-0.5, -0.5, 0.5, 0.5)
        if glow:
            color.alpha_composite(glow)
        studio.save("ocean/sea_life", draw.__name__, color)


if __name__ == "__main__":
    main()
