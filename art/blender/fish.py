"""Renders the fish that can be caught. They face right, and the tail is a picture of its own so that
the game can move it. Both pictures of a fish have the same size and place.

Run it from any folder: python art/blender/fish.py
"""

import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import studio
from studio import ball, loft, prism


def body(sections, middle, surface):
    """A body along X through (x, height above the middle, half height, half depth), from the tail on."""
    made = loft([(x, -rise, tall, deep) for x, rise, tall, deep in sections], surface)
    made.rotation_euler = (0, math.pi / 2, 0)
    made.location = (0, 0, middle)
    return made


def eye(x, z, radius, depth):
    ball(x, z, radius, depth, "sheet")
    ball(x + radius * 0.2, z, radius * 0.6, depth - radius * 0.65, "rubber")


def glintfin_body():
    """Small and quick, with a row of lights along its side."""
    body([(0.24, 0, 0.022, 0.016), (0.36, 0, 0.062, 0.035), (0.54, 0.004, 0.112, 0.055),
          (0.70, 0.002, 0.108, 0.056), (0.83, -0.004, 0.066, 0.040), (0.90, -0.008, 0.018, 0.014)], 0.25, "silver")
    prism([(0.44, 0.335), (0.50, 0.455), (0.56, 0.43), (0.68, 0.345)], -0.008, 0.008, "fin", 0.003)
    prism([(0.46, 0.165), (0.44, 0.085), (0.52, 0.11), (0.58, 0.155)], -0.008, 0.008, "fin", 0.003)
    prism([(0.66, 0.235), (0.55, 0.165), (0.58, 0.225), (0.64, 0.262)], -0.075, -0.063, "fin", 0.003)
    eye(0.805, 0.275, 0.024, -0.036)
    for i in range(6):
        ball(0.34 + i * 0.066, 0.262 + 0.006 * math.sin(i), 0.011, -0.030 - 0.024 * math.sin(math.pi * (i + 1) / 7), "cyan")
    return 1, 0.5


def glintfin_tail():
    prism([(0.27, 0.25), (0.08, 0.40), (0.05, 0.38), (0.13, 0.25), (0.05, 0.12), (0.08, 0.10)], -0.008, 0.008, "fin", 0.003)
    return 1, 0.5


def mudback_body():
    """Heavy and slow, with a blunt head and a ridge along its back."""
    body([(0.46, 0.02, 0.05, 0.04), (0.66, 0.03, 0.13, 0.09), (0.98, 0.03, 0.245, 0.16), (1.30, 0.0, 0.265, 0.18),
          (1.58, -0.04, 0.215, 0.15), (1.74, -0.07, 0.13, 0.09), (1.80, -0.08, 0.05, 0.04)], 0.5, "mud")
    body([(0.70, -0.045, 0.05, 0.05), (1.00, -0.135, 0.085, 0.150), (1.35, -0.170, 0.100, 0.168), (1.62, -0.170, 0.075, 0.125), (1.76, -0.130, 0.030, 0.05)], 0.5, "belly")
    for i in range(6):
        x, tall = 0.78 + i * 0.13, 0.13 - 0.016 * abs(i - 2)
        root = 0.5 + 0.03 + 0.17 + 0.075 * math.sin(math.pi * (i + 1) / 7)
        prism([(x, root - 0.06), (x - 0.05, root + tall), (x + 0.03, root + tall * 0.7), (x + 0.12, root - 0.03)],
              -0.014, 0.014, "fin_mud", 0.004)
    prism([(0.86, 0.30), (0.74, 0.14), (0.88, 0.17), (1.02, 0.27)], -0.012, 0.012, "fin_mud", 0.004)
    prism([(1.36, 0.42), (1.06, 0.23), (1.10, 0.36), (1.30, 0.50)], -0.225, -0.205, "fin_mud", 0.006)
    eye(1.60, 0.545, 0.040, -0.125)
    prism([(1.66, 0.375), (1.79, 0.392), (1.79, 0.404), (1.66, 0.388)], -0.12, -0.08, "rubber", 0.002)
    return 2, 1


def mudback_tail():
    prism([(0.52, 0.52), (0.30, 0.76), (0.16, 0.74), (0.20, 0.52), (0.16, 0.30), (0.30, 0.28)], -0.014, 0.014, "fin_mud", 0.006)
    return 2, 1


def main():
    for draw in (glintfin_body, glintfin_tail, mudback_body, mudback_tail):
        studio.reset(samples=40)
        width, height = draw()
        color, relief, glow = studio.render(0, 0, width, height)
        studio.save("wildlife/species", draw.__name__, studio.outlined(color), relief, glow)


if __name__ == "__main__":
    main()
