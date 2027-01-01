"""Renders furniture, machines and doors. Name one or more to render only those:

    python art/blender/fixtures.py bed oxygen_synthesizer

Each fixture is modeled with its lower left corner at the origin, and fills the width and height it has
in fixtures.json. Parts that move are rendered on their own.
"""

import math
import random
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import studio
from studio import ball, bolt, box, cylinder, loft, prism, tube

FOLDER = "base/fixtures"


def shoot(name, x0, z0, x1, z1, outline=True):
    color, relief, glow = studio.render(x0, z0, x1, z1)
    studio.save(FOLDER, name, studio.outlined(color) if outline else color, relief, glow)


def bed():
    """A bunk with a welded frame, drawers and a reading lamp. Three tiles wide and one high."""
    for x in (0.10, 2.72):
        box(x, 0.02, x + 0.10, 0.93 if x < 1 else 0.70, -0.38, -0.28, "steel")
        box(x, 0.02, x + 0.10, 0.93 if x < 1 else 0.70, 0.28, 0.38, "steel")
    box(0.12, 0.42, 0.18, 0.90, -0.30, 0.30, "hull", 0.02)
    box(2.74, 0.36, 2.80, 0.66, -0.30, 0.30, "hull", 0.02)
    box(0.14, 0.86, 0.17, 0.93, -0.34, 0.34, "steel")
    box(0.16, 0.30, 2.76, 0.42, -0.42, 0.36, "steel", 0.02)
    for x in (0.50, 1.45, 2.40):
        bolt(x, 0.36, -0.42, 0.016)
    for x in (0.24, 1.08, 1.92):
        box(x, 0.06, x + 0.78, 0.29, -0.36, 0.30, "panel", 0.018)
        box(x + 0.28, 0.19, x + 0.50, 0.215, -0.39, -0.35, "steel", 0.006)
        box(x + 0.05, 0.085, x + 0.16, 0.12, -0.367, -0.34, "amber", 0.003)
    box(0.20, 0.42, 2.72, 0.57, -0.37, 0.33, "sheet", 0.05)

    # The blanket hangs over the edge in soft folds.
    random.seed(4)
    blanket = [(1.02, 0.40)]
    x = 1.02
    while x < 2.66:
        x += 0.13
        blanket.append((min(x, 2.70), 0.385 + random.uniform(-0.018, 0.018)))
    blanket += [(2.72, 0.60), (2.2, 0.625), (1.7, 0.61), (1.25, 0.63), (1.0, 0.615)]
    prism(blanket, -0.405, 0.34, "blanket", 0.03)
    prism([(0.98, 0.45), (1.24, 0.45), (1.26, 0.645), (0.97, 0.632)], -0.415, 0.34, "sheet", 0.025)
    pillow = loft([(0.55, 0.52, 0.22, 0.26), (0.60, 0.52, 0.29, 0.30), (0.67, 0.53, 0.28, 0.28), (0.725, 0.55, 0.18, 0.2)], "sheet")
    pillow.rotation_euler = (0, math.radians(-7), 0)
    tube([(0.19, 0.80), (0.30, 0.86), (0.36, 0.84)], 0.012, -0.20, "steel")
    box(0.33, 0.79, 0.45, 0.83, -0.26, -0.14, "hull", 0.01)
    box(0.345, 0.782, 0.435, 0.793, -0.25, -0.15, "warm", 0)
    shoot("bed", 0, 0, 3, 1)


def ladder():
    """One tile of ladder, which repeats downward."""
    for z in range(-1, 2):
        for x in (0.20, 0.72):
            box(x, z, x + 0.08, z + 1, -0.32, -0.20, "steel", 0.012)
            box(x + 0.022, z, x + 0.058, z + 1, -0.335, -0.3, "hull", 0)
        for step in range(4):
            level = z + 0.125 + step * 0.25
            cylinder(0.5, level, 0.022, 0.46, "X", -0.25, "pale")
            for x in (0.29, 0.71):
                cylinder(x, level, 0.034, 0.025, "X", -0.25, "steel")
        for x in (0.10, 0.80):
            box(x, z + 0.44, x + 0.10, z + 0.56, -0.26, 0.0, "hull", 0.012)
            bolt(x + 0.05, z + 0.5, -0.26, 0.018)
    # The outline would close off the ends that must join the next tile.
    shoot("ladder", 0, 0, 1, 1, outline=False)


def oxygen_synthesizer():
    """Seawater enters low on the left, a pump drives it through the pressure vessel, and oxygen leaves
    through the brass pipe. Two tiles wide and two high."""
    box(0.04, 0.0, 1.96, 0.11, -0.40, 0.40, "dark", 0.015)
    for x in (0.14, 0.72, 1.28, 1.86):
        bolt(x, 0.055, -0.40)

    # Pressure vessel in its frame.
    for x in (0.07, 0.87):
        box(x, 0.11, x + 0.07, 1.50, -0.30, 0.30, "hull", 0.012)
    box(0.07, 0.115, 0.94, 0.25, -0.32, 0.30, "hull", 0.015)
    loft([(0.28, 0.505, 0.20, 0.20), (0.33, 0.505, 0.31, 0.31), (0.42, 0.505, 0.325, 0.325), (1.30, 0.505, 0.325, 0.325),
          (1.42, 0.505, 0.30, 0.30), (1.51, 0.505, 0.18, 0.18), (1.54, 0.505, 0.06, 0.06)], "pale", 40)
    for z in (0.42, 1.30):
        cylinder(0.505, z, 0.35, 0.085, surface="hull", sides=56)
        for i in range(7):
            angle = math.pi * (i + 0.5) / 7
            cylinder(0.505 + 0.345 * math.cos(angle), z, 0.016, 0.12, depth=-0.345 * math.sin(angle), surface="steel", sides=6)
    for z in (0.60, 1.12):
        cylinder(0.505, z, 0.332, 0.035, surface="brass", sides=56)
    box(0.385, 0.64, 0.625, 1.08, -0.375, -0.30, "hull", 0.03)
    box(0.435, 0.69, 0.575, 1.03, -0.385, -0.30, "cyan", 0.02)
    for z in (0.665, 0.86, 1.055):
        for x in (0.41, 0.60):
            bolt(x, z, -0.375, 0.011)
    box(0.40, 0.31, 0.61, 0.345, -0.34, -0.28, "amber", 0.004)

    # Pump housing with cooling fins. The rotor behind its guard is a separate part.
    box(1.08, 0.11, 1.90, 0.98, -0.30, 0.30, "steel", 0.03)
    box(1.12, 0.15, 1.72, 0.94, -0.315, -0.28, "hull", 0.015)
    for i in range(8):
        box(1.75, 0.20 + i * 0.09, 1.95, 0.225 + i * 0.09, -0.33, 0.2, "dark", 0.004)
    cylinder(1.42, 0.54, 0.29, 0.06, "Y", -0.33, "steel")
    cylinder(1.42, 0.54, 0.245, 0.02, "Y", -0.355, "rubber", 0)
    for i in range(8):
        angle = math.pi * i / 4 + 0.2
        bolt(1.42 + 0.268 * math.cos(angle), 0.54 + 0.268 * math.sin(angle), -0.36, 0.013)

    # Controls.
    box(1.10, 0.98, 1.72, 1.03, -0.27, 0.25, "amber", 0.005)
    prism([(1.10, 1.03), (1.74, 1.03), (1.74, 1.40), (1.66, 1.48), (1.10, 1.48)], -0.24, 0.22, "hull", 0.02)
    box(1.15, 1.13, 1.45, 1.41, -0.26, -0.22, "dark", 0.012)
    box(1.175, 1.155, 1.425, 1.385, -0.265, -0.22, "cyan", 0.004)
    for x in (1.53, 1.64):
        cylinder(x, 1.17, 0.045, 0.04, "Y", -0.25, "brass")
        cylinder(x, 1.17, 0.035, 0.05, "Y", -0.25, "sheet")
        box(x - 0.004, 1.17, x + 0.004, 1.197, -0.285, -0.26, "rubber", 0)
    cylinder(1.585, 1.33, 0.038, 0.03, "Y", -0.245, "dark")

    # Seawater in, oxygen out.
    tube([(0.0, 0.33), (0.30, 0.33)], 0.05, -0.18, "steel")
    tube([(0.72, 0.33), (1.14, 0.33)], 0.045, -0.16, "steel")
    for x in (0.03, 0.985):
        cylinder(x, 0.33, 0.078, 0.045, "X", -0.17, "hull")
    tube([(0.505, 1.50), (0.505, 1.78), (1.84, 1.78), (1.84, 0.9)], 0.045, 0.0, "brass")
    tube([(1.84, 1.78), (1.84, 2.1)], 0.045, 0.0, "brass")
    cylinder(0.505, 1.60, 0.085, 0.06, surface="brass")
    cylinder(1.18, 1.78, 0.07, 0.12, "X", 0.0, "hull")
    cylinder(1.18, 1.86, 0.014, 0.10, surface="steel")
    studio.bpy.ops.mesh.primitive_torus_add(
        major_radius=0.075, minor_radius=0.014, location=(1.18, -0.1, 1.78), rotation=(math.pi / 2, 0, 0))
    studio.finish(studio.bpy.context.object, "amber")
    for i in range(3):
        angle = math.pi * i / 3
        across, up = 0.07 * math.cos(angle), 0.07 * math.sin(angle)
        tube([(1.18 - across, 1.78 - up), (1.18 + across, 1.78 + up)], 0.009, -0.1, "amber")
    shoot("oxygen_synthesizer", 0, 0, 2, 2)


def oxygen_synthesizer_rotor():
    """The pump's impeller, centered on the origin so that it can turn."""
    for i in range(6):
        angle = 2 * math.pi * i / 6
        blade = []
        for radius, sweep in ((0.05, -0.35), (0.21, -0.1), (0.225, 0.3), (0.06, 0.5)):
            blade.append((radius * math.cos(angle + sweep), radius * math.sin(angle + sweep)))
        prism(blade, -0.05, 0, "steel", 0.008)
    cylinder(0, 0, 0.065, 0.1, "Y", -0.04, "brass")
    bolt(0, 0, -0.1, 0.03)
    shoot("oxygen_synthesizer_rotor", -0.25, -0.25, 0.25, 0.25)


def hatch():
    """The leaf of a pressure door, one tile wide and two high."""
    prism([(0.27, 0.02), (0.73, 0.02), (0.78, 0.08), (0.78, 1.92), (0.73, 1.98), (0.27, 1.98), (0.22, 1.92), (0.22, 0.08)],
          -0.16, 0.16, "hull", 0.03)
    for z0, z1 in ((0.10, 0.62), (1.38, 1.90)):
        box(0.29, z0, 0.71, z1, -0.20, 0, "steel", 0.03)
        prism([(0.34, z0 + 0.06), (0.42, z0 + 0.06), (0.66, z1 - 0.06), (0.58, z1 - 0.06)], -0.212, 0, "amber", 0.006)
    for z in (0.10, 0.36, 0.64, 1.36, 1.64, 1.90):
        for x in (0.245, 0.755):
            bolt(x, z, -0.165, 0.016)
    box(0.25, 0.66, 0.75, 1.34, -0.21, 0, "hull", 0.04)
    studio.bpy.ops.mesh.primitive_torus_add(
        major_radius=0.17, minor_radius=0.024, location=(0.5, -0.29, 1.0), rotation=(math.pi / 2, 0, 0))
    studio.finish(studio.bpy.context.object, "pale")
    for i in range(3):
        angle = math.pi * i / 3 + 0.3
        across, up = 0.165 * math.cos(angle), 0.165 * math.sin(angle)
        tube([(0.5 - across, 1.0 - up), (0.5 + across, 1.0 + up)], 0.017, -0.28, "pale")
    cylinder(0.5, 1.0, 0.05, 0.12, "Y", -0.27, "brass")
    for z in (0.78, 1.22):
        box(0.19, z - 0.035, 0.81, z + 0.035, -0.235, -0.1, "steel", 0.012)
    shoot("hatch", 0, 0, 1, 2)


def hatch_frame():
    """What the door slides in, one tile wide and two high."""
    for x0, x1 in ((0.06, 0.20), (0.80, 0.94)):
        box(x0, 0, x1, 2, -0.26, 0.2, "steel", 0.02)
        box(x0 + 0.045, 0, x1 - 0.045, 2, -0.275, 0.2, "hull", 0.008)
        for z in (0.2, 0.73, 1.27, 1.8):
            box(x0 - 0.02, z - 0.05, x1 + 0.02, z + 0.05, -0.30, 0.1, "hull", 0.014)
            bolt((x0 + x1) / 2, z, -0.30, 0.018)
    box(0.20, 0, 0.80, 2, 0.05, 0.2, "dark", 0)
    shoot("hatch_frame", 0, 0, 1, 2, outline=False)


FIXTURES = (bed, ladder, oxygen_synthesizer, oxygen_synthesizer_rotor, hatch, hatch_frame)


def main(names):
    for draw in FIXTURES:
        if not names or draw.__name__ in names:
            studio.reset(samples=40)
            draw()


if __name__ == "__main__":
    main(sys.argv[1:])
