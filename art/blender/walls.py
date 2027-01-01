"""Renders the panels behind the base's rooms.

The sheet is four tiles wide and three high: the row under a ceiling, a row that can repeat, and the
row above a floor, with a margin around it all. HullTileSet.cs reads it, so both must agree on this
layout.
"""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import studio
from studio import bolt, box, cylinder, tube

WIDTH, HEIGHT = 4, 3
MARGIN = 16 / studio.PIXELS_PER_METER


def panel(x0, z0, x1, z1, surface="panel"):
    box(x0 + 0.035, z0 + 0.035, x1 - 0.035, z1 - 0.035, -0.03, 0.1, surface, 0.018)
    for x in (x0 + 0.085, x1 - 0.085):
        for z in (z0 + 0.085, z1 - 0.085):
            bolt(x, z, -0.03, 0.013)


def vent(x, z):
    box(x - 0.26, z - 0.17, x + 0.26, z + 0.17, -0.06, 0, "steel", 0.015)
    box(x - 0.22, z - 0.13, x + 0.22, z + 0.13, -0.065, 0, "dark", 0)
    for i in range(5):
        box(x - 0.22, z - 0.115 + i * 0.05, x + 0.22, z - 0.095 + i * 0.05, -0.085, 0, "steel", 0.004)


def junction_box(x, z):
    box(x - 0.13, z - 0.17, x + 0.13, z + 0.17, -0.11, 0, "hull", 0.02)
    box(x - 0.09, z - 0.02, x + 0.09, z + 0.12, -0.12, 0, "steel", 0.01)
    box(x - 0.09, z - 0.12, x + 0.09, z - 0.085, -0.115, 0, "amber", 0.004)


def build(left):
    box(left, -0.5, left + WIDTH, HEIGHT + 0.5, 0, 0.2, "dark", 0)
    for i in range(WIDTH // 2):
        x = left + i * 2
        # Tall seams line up with the joints between tiles, so the middle row can repeat.
        panel(x + 0.09, 2, x + 1.91, 2.70)
        panel(x + 0.09, 1, x + 1, 2)
        panel(x + 1, 1, x + 1.91, 2)
        panel(x + 0.09, 0.30, x + 1.91, 1)
        box(x + 0.09, -0.5, x + 1.91, 0.29, -0.05, 0.1, "hull", 0.015)
        box(x + 0.09, 0.285, x + 1.91, 0.315, -0.055, 0.1, "amber", 0.004)
        for side in (x, x + 2):
            box(side - 0.09, -0.5, side + 0.09, HEIGHT + 0.5, -0.13, 0.1, "hull", 0.025)
            box(side - 0.035, -0.5, side + 0.035, HEIGHT + 0.5, -0.155, 0.1, "steel", 0.012)
            for z in (0.5, 1.5, 2.5):
                bolt(side - 0.063, z, -0.13, 0.013)
                bolt(side + 0.063, z, -0.13, 0.013)

    # Services run along under the ceiling, in front of the ribs.
    for z, radius, surface in ((2.86, 0.055, "steel"), (2.765, 0.022, "brass"), (2.715, 0.016, "rubber")):
        tube([(left - 0.5, z), (left + WIDTH + 0.5, z)], radius, -0.20, surface)
    for i in range(-1, WIDTH + 1):
        cylinder(left + i + 0.5, 2.86, 0.072, 0.05, "X", -0.20, "hull")

    vent(left + 1, 2.38)
    junction_box(left + 2.55, 2.42)
    tube([(left + 2.55, 2.58), (left + 2.55, 2.75)], 0.014, -0.08, "rubber")
    tube([(left + 3.62, 2.75), (left + 3.62, 0.62), (left + 3.75, 0.62)], 0.018, -0.07, "brass")


def main():
    studio.reset(samples=24, even=True)
    # The same length of wall stands on both sides, so the ends of the sheet match when it repeats.
    for left in (-WIDTH, 0, WIDTH):
        build(left)
    color, relief, _ = studio.render(-MARGIN, -MARGIN, WIDTH + MARGIN, HEIGHT + MARGIN)
    studio.save("world/hull", "walls", color, relief)


if __name__ == "__main__":
    main()
