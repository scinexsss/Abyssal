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

from PIL import Image, ImageDraw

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
    screen(1.175, 1.155, 1.425, 1.385, -0.265, 1)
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
    wheel(1.18, 1.78, 0.075, -0.1)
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


def screen(x0, z0, x1, z1, near, seed):
    """A dark display with a graph and a few lines of readings."""
    random.seed(seed)
    wide, high = x1 - x0, z1 - z0
    box(x0, z0, x1, z1, near, near + 0.05, "screen", 0.003)
    points = []
    for i in range(8):
        points.append((x0 + wide * (0.08 + 0.84 * i / 7), z0 + high * random.uniform(0.50, 0.88)))
    for (ax, az), (bx, bz) in zip(points, points[1:]):
        tube([(ax, az), (bx, bz)], 0.006, near - 0.004, "cyan")
    for i in range(3):
        z = z0 + high * (0.10 + 0.12 * i)
        box(x0 + wide * 0.08, z, x0 + wide * random.uniform(0.35, 0.90), z + high * 0.05, near - 0.006, near, "cyan", 0)


def wheel(x, z, radius, depth, surface="amber"):
    """A valve handwheel that faces the viewer."""
    studio.bpy.ops.mesh.primitive_torus_add(
        major_radius=radius, minor_radius=radius * 0.17, location=(x, depth, z), rotation=(math.pi / 2, 0, 0))
    studio.finish(studio.bpy.context.object, surface)
    for i in range(3):
        angle = math.pi * i / 3
        across, up = radius * math.cos(angle), radius * math.sin(angle)
        tube([(x - across, z - up), (x + across, z + up)], radius * 0.12, depth, surface)


def gauge(x, z, radius, depth):
    cylinder(x, z, radius, 0.04, "Y", depth, "brass")
    cylinder(x, z, radius * 0.78, 0.05, "Y", depth, "sheet")
    box(x - radius * 0.07, z, x + radius * 0.07, z + radius * 0.62, depth - 0.035, depth, "rubber", 0)


def organic_reactor():
    """Organic matter drops in through the hopper on the left and burns behind the round window. The
    generator stands on the right. Four tiles wide and three high."""
    box(0.05, 0.0, 3.95, 0.14, -0.46, 0.46, "dark", 0.02)
    for x in (0.18, 0.95, 1.7, 2.45, 3.2, 3.82):
        bolt(x, 0.07, -0.46)

    # Combustion vessel, banded and bolted.
    loft([(0.16, 1.75, 0.60, 0.42), (0.30, 1.75, 0.80, 0.45), (0.45, 1.75, 0.84, 0.45), (1.85, 1.75, 0.84, 0.45),
          (2.08, 1.75, 0.74, 0.42), (2.22, 1.75, 0.50, 0.34), (2.27, 1.75, 0.26, 0.2)], "steel", 64)
    for z in (0.42, 1.90):
        cylinder(1.75, z, 0.86, 0.10, surface="hull", sides=64).scale[1] = 0.56
        for i in range(-4, 5):
            bolt(1.75 + i * 0.18, z, -0.48 + 0.018 * i * i, 0.02)
    for x in (1.02, 2.38):
        box(x, 0.14, x + 0.12, 0.62, -0.50, 0.3, "hull", 0.02)

    # Furnace door with its window.
    cylinder(1.75, 1.15, 0.52, 0.10, "Y", -0.48, "hull")
    for i in range(12):
        angle = math.pi * i / 6
        bolt(1.75 + 0.455 * math.cos(angle), 1.15 + 0.455 * math.sin(angle), -0.53, 0.026)
    studio.bpy.ops.mesh.primitive_torus_add(
        major_radius=0.34, minor_radius=0.045, location=(1.75, -0.54, 1.15), rotation=(math.pi / 2, 0, 0))
    studio.finish(studio.bpy.context.object, "brass")
    cylinder(1.75, 1.15, 0.32, 0.01, "Y", -0.54, "fire", 0)
    random.seed(6)
    for i in range(9):
        # Tongues of flame, taller toward the middle.
        x = 1.75 - 0.24 + i * 0.06
        tall = (0.42 - 1.3 * abs(x - 1.75)) * random.uniform(0.7, 1.15)
        prism([(x - 0.045, 0.86), (x + 0.045, 0.86), (x + 0.03, 0.86 + tall * 0.5), (x + random.uniform(-0.03, 0.03), 0.86 + tall)],
              -0.552, -0.548, "warm", 0)
    for offset in (-0.14, 0.0, 0.14):
        box(1.75 + offset - 0.014, 0.85, 1.75 + offset + 0.014, 1.45, -0.565, -0.54, "dark", 0.004)
    box(1.73 - 0.3, 1.135, 1.77 + 0.3, 1.165, -0.568, -0.54, "dark", 0.004)
    box(2.24, 1.04, 2.36, 1.26, -0.56, -0.44, "steel", 0.02)
    box(1.42, 0.53, 2.08, 0.585, -0.48, -0.40, "amber", 0.005)

    # Hopper and feed screw.
    prism([(0.16, 1.62), (0.96, 1.62), (0.80, 1.14), (0.36, 1.14)], -0.36, 0.30, "hull", 0.02)
    box(0.12, 1.60, 1.00, 1.70, -0.40, 0.34, "steel", 0.02)
    box(0.20, 1.69, 0.92, 1.75, -0.34, 0.28, "amber", 0.01)
    box(0.47, 1.745, 0.65, 1.79, -0.10, -0.04, "pale", 0.01)
    cylinder(0.58, 1.02, 0.17, 0.26, surface="steel")
    cylinder(0.70, 0.82, 0.15, 0.72, "X", -0.06, "steel")
    for x in (0.38, 0.62, 0.86):
        cylinder(x, 0.82, 0.175, 0.05, "X", -0.06, "hull")
    box(0.22, 0.14, 0.94, 0.64, -0.30, 0.28, "hull", 0.02)
    for i in range(5):
        box(0.34, 0.24 + i * 0.07, 0.82, 0.265 + i * 0.07, -0.315, -0.28, "dark", 0.003)

    # Generator. Its fan is a separate part.
    box(2.72, 0.14, 3.86, 1.30, -0.36, 0.34, "hull", 0.03)
    box(2.78, 0.20, 3.80, 1.24, -0.375, -0.30, "steel", 0.02)
    cylinder(3.29, 0.72, 0.43, 0.06, "Y", -0.38, "hull")
    cylinder(3.29, 0.72, 0.385, 0.02, "Y", -0.41, "rubber", 0)
    for x in (2.85, 3.73):
        for z in (0.27, 1.17):
            bolt(x, z, -0.38, 0.022)
    cylinder(2.62, 0.72, 0.14, 0.24, "X", -0.10, "steel")

    # Controls on top of the generator.
    prism([(2.80, 1.30), (3.78, 1.30), (3.78, 1.74), (3.68, 1.84), (2.80, 1.84)], -0.28, 0.26, "hull", 0.02)
    box(2.87, 1.40, 3.29, 1.76, -0.30, -0.25, "dark", 0.012)
    screen(2.90, 1.43, 3.26, 1.73, -0.305, 2)
    gauge(3.44, 1.64, 0.07, -0.29)
    gauge(3.62, 1.64, 0.07, -0.29)
    cylinder(3.53, 1.43, 0.042, 0.03, "Y", -0.285, "dark")
    box(2.80, 1.285, 3.78, 1.325, -0.37, -0.2, "amber", 0.005)

    # Exhaust and steam.
    cylinder(1.75, 2.42, 0.17, 0.40, surface="hull")
    cylinder(1.75, 2.40, 0.215, 0.07, surface="steel")
    tube([(1.75, 2.55), (1.75, 2.72), (0.42, 2.72), (0.42, 3.1)], 0.10, 0.0, "steel")
    for x, z, axis in ((1.28, 2.72, "X"), (0.86, 2.72, "X"), (0.42, 2.86, "Z")):
        cylinder(x, z, 0.135, 0.06, axis, 0.0, "hull")
    tube([(2.18, 2.0), (2.18, 2.34), (3.40, 2.34), (3.40, 1.80)], 0.055, -0.06, "brass")
    cylinder(2.78, 2.34, 0.085, 0.14, "X", -0.06, "hull")
    wheel(2.78, 2.34, 0.10, -0.19)
    for x in (2.40, 3.18):
        cylinder(x, 2.34, 0.08, 0.04, "X", -0.06, "brass")
    color, relief, glow = studio.render(0, 0, 4, 3)
    glow, fire = studio.cut(glow, 1.40, 0.80, 2.10, 1.50)
    studio.save(FOLDER, "organic_reactor", studio.outlined(color), relief, glow)
    studio.save(FOLDER, "organic_reactor_fire", fire)


def organic_reactor_rotor():
    """The generator's fan, centered on the origin."""
    for i in range(7):
        angle = 2 * math.pi * i / 7
        blade = []
        for radius, sweep in ((0.08, -0.35), (0.34, -0.12), (0.355, 0.28), (0.09, 0.45)):
            blade.append((radius * math.cos(angle + sweep), radius * math.sin(angle + sweep)))
        prism(blade, -0.05, 0, "steel", 0.008)
    cylinder(0, 0, 0.10, 0.1, "Y", -0.04, "brass")
    bolt(0, 0, -0.1, 0.045)
    shoot("organic_reactor_rotor", -0.375, -0.375, 0.375, 0.375)


def medium_battery():
    """Stacked cells in a rack. One tile wide and two high."""
    box(0.08, 0.0, 0.92, 0.12, -0.36, 0.36, "dark", 0.015)
    box(0.13, 0.12, 0.87, 1.66, -0.24, 0.30, "dark", 0.02)
    for x in (0.10, 0.80):
        box(x, 0.12, x + 0.10, 1.70, -0.33, 0.30, "hull", 0.015)
        for z in (0.22, 0.70, 1.18, 1.60):
            bolt(x + 0.05, z, -0.33, 0.016)
    for i in range(4):
        z = 0.16 + i * 0.32
        box(0.215, z, 0.785, z + 0.28, -0.29, 0.2, "steel", 0.03)
        box(0.245, z + 0.04, 0.44, z + 0.24, -0.305, -0.25, "hull", 0.012)
        for line in range(3):
            box(0.27, z + 0.075 + line * 0.05, 0.415, z + 0.095 + line * 0.05, -0.312, -0.28, "dark", 0.002)
        box(0.50, z + 0.10, 0.74, z + 0.17, -0.305, -0.25, "dark", 0.006)
        box(0.515, z + 0.113, 0.725, z + 0.157, -0.31, -0.25, "cyan", 0.002)
    box(0.13, 1.45, 0.87, 1.68, -0.30, 0.28, "hull", 0.02)
    box(0.13, 1.452, 0.87, 1.485, -0.312, -0.2, "amber", 0.003)
    gauge(0.33, 1.58, 0.062, -0.31)
    cylinder(0.68, 1.58, 0.038, 0.03, "Y", -0.305, "dark")
    for x in (0.30, 0.70):
        cylinder(x, 1.74, 0.085, 0.14, surface="rubber")
        cylinder(x, 1.83, 0.045, 0.10, surface="brass")
    tube([(0.30, 1.85), (0.30, 1.93), (0.70, 1.93), (0.70, 1.85)], 0.025, 0.0, "rubber")
    shoot("medium_battery", 0, 0, 1, 2)


def plant_pot(width, height):
    """A trough on feet, filled with soil, with a drip line along its rim."""
    for x in (0.12, width - 0.24):
        box(x, 0.0, x + 0.12, 0.10, -0.28, 0.28, "dark", 0.012)
    rim = height
    prism([(0.10, 0.08), (width - 0.10, 0.08), (width - 0.04, rim - 0.07), (0.04, rim - 0.07)], -0.34, 0.34, "hull", 0.03)
    box(0.02, rim - 0.10, width - 0.02, rim - 0.02, -0.38, 0.38, "steel", 0.018)
    box(0.07, rim - 0.06, width - 0.07, rim, -0.32, 0.32, "leather", 0.02)
    box(0.16, rim * 0.42, width - 0.16, rim * 0.42 + 0.035, -0.352, -0.2, "amber", 0.004)
    count = round(width * 2)
    for i in range(count):
        x = 0.16 + (width - 0.32) * i / (count - 1)
        bolt(x, rim - 0.06, -0.38, 0.016)
    tube([(0.0, rim + 0.03), (width, rim + 0.03)], 0.018, -0.30, "brass")


def medium_plant_pot():
    plant_pot(2, 0.62)
    shoot("medium_plant_pot", 0, 0, 2, 2)


def small_plant_pot():
    plant_pot(1, 0.44)
    shoot("small_plant_pot", 0, 0, 1, 1)


def sea_grass(width, root, height, seed, count):
    """Broad ribbons that bend outward at the tip."""
    random.seed(seed)
    for i in range(count):
        x = 0.14 + (width - 0.28) * (i + random.uniform(0.2, 0.8)) / count
        tall = (height - root) * random.uniform(0.62, 0.97)
        lean = (x / width - 0.5) * 0.22 + random.uniform(-0.07, 0.07)
        depth = random.uniform(-0.22, 0.22)
        left, right = [], []
        for step in range(9):
            t = step / 8
            middle = x + lean * t * t + 0.02 * math.sin(t * 5 + i)
            half = 0.034 * (1 - t ** 3) + 0.003
            left.append((middle - half, root - 0.06 + tall * t))
            right.append((middle + half, root - 0.06 + tall * t))
        prism(left + right[::-1], depth - 0.012, depth + 0.012, "weed", 0.006)


def medium_plant_pot_plants():
    sea_grass(2, 0.62, 1.9, 5, 20)
    shoot("medium_plant_pot_plants", 0, 0, 2, 2)


def small_plant_pot_plants():
    sea_grass(1, 0.44, 0.97, 9, 10)
    shoot("small_plant_pot_plants", 0, 0, 1, 1)


def seat(width, cushions):
    """Upholstery on a welded frame. Seats are about half a meter high."""
    for x in (0.14, width - 0.24):
        box(x, 0.0, x + 0.10, 0.18, -0.34, 0.34, "steel", 0.012)
    box(0.08, 0.14, width - 0.08, 0.24, -0.40, 0.36, "steel", 0.02)
    for x in (0.22, width / 2, width - 0.22):
        bolt(x, 0.19, -0.40, 0.016)
    box(0.20, 0.24, width - 0.20, 1.06, 0.12, 0.36, "leather", 0.06)
    inner = (width - 0.50) / cushions
    for i in range(cushions):
        left = 0.25 + i * inner
        box(left + 0.008, 0.25, left + inner - 0.008, 0.47, -0.37, 0.25, "blanket", 0.055)
        box(left + 0.012, 0.46, left + inner - 0.012, 1.00, -0.04, 0.22, "blanket", 0.06)
        bolt(left + inner / 2, 0.73, -0.045, 0.02)
    for x in (0.06, width - 0.28):
        box(x, 0.22, x + 0.22, 0.66, -0.41, 0.33, "blanket", 0.07)
        box(x + 0.03, 0.645, x + 0.19, 0.685, -0.34, 0.20, "leather", 0.018)


def couch():
    seat(3, 3)
    pillow = box(2.24, 0.48, 2.62, 0.80, -0.24, -0.10, "cloth", 0.06)
    pillow.rotation_euler = (0, math.radians(3), 0)
    shoot("couch", 0, 0, 3, 2)


def armchair():
    seat(2, 1)
    shoot("armchair", 0, 0, 2, 2)


def coffee_table():
    """A salvaged hatch plate on legs, with a mug, a tablet and a book."""
    for x in (0.20, 1.70):
        box(x, 0.0, x + 0.10, 0.42, -0.30, -0.20, "steel", 0.012)
        box(x, 0.0, x + 0.10, 0.42, 0.20, 0.30, "steel", 0.012)
    box(0.24, 0.12, 1.76, 0.16, -0.26, 0.26, "hull", 0.01)
    box(0.08, 0.41, 1.92, 0.49, -0.38, 0.36, "hull", 0.02)
    box(0.12, 0.485, 1.88, 0.505, -0.35, 0.33, "steel", 0.008)
    for x in (0.18, 1.0, 1.82):
        bolt(x, 0.45, -0.38, 0.015)
    cylinder(0.50, 0.575, 0.055, 0.14, depth=-0.12, surface="sheet")
    studio.bpy.ops.mesh.primitive_torus_add(
        major_radius=0.038, minor_radius=0.010, location=(0.57, -0.12, 0.575), rotation=(math.pi / 2, 0, 0))
    studio.finish(studio.bpy.context.object, "sheet")
    box(1.10, 0.505, 1.48, 0.55, -0.26, 0.05, "cloth", 0.008)
    box(1.14, 0.55, 1.46, 0.585, -0.24, 0.02, "blanket", 0.008)
    box(0.44, 0.16, 0.98, 0.24, -0.20, 0.18, "panel", 0.02)
    shoot("coffee_table", 0, 0, 2, 1)


def suit_locker():
    """Three open bays, each with a suit on its hanger. Three tiles wide and two high."""
    box(0.03, 0.0, 2.97, 0.12, -0.40, 0.40, "dark", 0.015)
    box(0.05, 0.12, 2.95, 1.96, 0.20, 0.34, "dark", 0.01)
    box(0.03, 1.80, 2.97, 1.97, -0.38, 0.34, "hull", 0.025)
    for x in (0.03, 0.985, 1.935, 2.89):
        box(x, 0.10, x + 0.08, 1.82, -0.36, 0.30, "hull", 0.015)
        for z in (0.24, 0.95, 1.68):
            bolt(x + 0.04, z, -0.36, 0.016)
    for i in range(3):
        middle = 0.55 + i * 0.95
        box(middle - 0.32, 1.765, middle + 0.32, 1.80, -0.30, -0.14, "warm", 0)
        box(middle - 0.16, 1.85, middle + 0.16, 1.905, -0.39, -0.3, "amber", 0.004)
        # The suit, seen from the front.
        for side in (-1, 1):
            loft([(0.20, middle + side * 0.10, 0.078, 0.08), (0.50, middle + side * 0.10, 0.09, 0.09),
                  (0.84, middle + side * 0.085, 0.10, 0.10)], "suit")
            box(middle + side * 0.10 - 0.085, 0.12, middle + side * 0.10 + 0.085, 0.24, -0.20, 0.10, "rubber", 0.03)
            loft([(0.70, middle + side * 0.295, 0.050, 0.055), (1.0, middle + side * 0.275, 0.062, 0.065),
                  (1.26, middle + side * 0.215, 0.068, 0.07)], "suit")
            loft([(0.60, middle + side * 0.30, 0.03, 0.03), (0.70, middle + side * 0.295, 0.05, 0.05)], "rubber")
            cylinder(middle + side * 0.295, 0.71, 0.058, 0.035, surface="brass")
        loft([(0.78, middle, 0.17, 0.12), (1.0, middle, 0.185, 0.13), (1.22, middle, 0.20, 0.13), (1.33, middle, 0.13, 0.11)], "suit")
        loft([(0.82, middle, 0.19, 0.14), (0.87, middle, 0.19, 0.14)], "hull")
        box(middle - 0.09, 0.98, middle + 0.09, 1.10, -0.18, -0.08, "hull", 0.012)
        cylinder(middle, 1.345, 0.14, 0.05, surface="brass")
        ball(middle, 1.50, 0.175, surface="suit")
        ball(middle, 1.50, 0.145, -0.065, "visor", (1, 0.9, 0.9))
        studio.bpy.ops.mesh.primitive_torus_add(
            major_radius=0.125, minor_radius=0.018, location=(middle, -0.145, 1.50), rotation=(math.pi / 2, 0, 0))
        studio.finish(studio.bpy.context.object, "brass")
    shoot("suit_locker", 0, 0, 3, 2)


def lock_panel():
    """A wall panel with a screen, a lever and two buttons. One tile."""
    box(0.20, 0.16, 0.80, 0.90, -0.10, 0.0, "hull", 0.03)
    for x in (0.255, 0.745):
        for z in (0.215, 0.845):
            bolt(x, z, -0.10, 0.018)
    box(0.29, 0.52, 0.71, 0.80, -0.125, 0, "dark", 0.015)
    screen(0.32, 0.55, 0.68, 0.77, -0.13, 3)
    box(0.29, 0.455, 0.71, 0.48, -0.112, 0, "amber", 0.003)
    for x, surface in ((0.36, "brass"), (0.49, "steel")):
        cylinder(x, 0.33, 0.045, 0.05, "Y", -0.11, surface)
    box(0.60, 0.23, 0.69, 0.42, -0.115, 0, "dark", 0.01)
    box(0.625, 0.30, 0.665, 0.41, -0.18, -0.1, "pale", 0.012)
    tube([(0.50, 0.17), (0.50, -0.1)], 0.030, -0.04, "steel")
    shoot("lock_panel", 0, 0, 1, 1)


def oxygen_refill_station():
    """Two tanks and a hose with a suit coupling. It stands outside. One tile wide and two high."""
    box(0.06, 0.0, 0.94, 0.12, -0.38, 0.38, "dark", 0.015)
    for x in (0.16, 0.84):
        bolt(x, 0.06, -0.38)
    for x, top in ((0.30, 1.30), (0.68, 1.12)):
        loft([(0.12, x, 0.12, 0.12), (0.18, x, 0.165, 0.165), (top - 0.14, x, 0.165, 0.165), (top - 0.03, x, 0.12, 0.12),
              (top + 0.02, x, 0.05, 0.05)], "amber", 32)
        for z in (0.32, top - 0.28):
            cylinder(x, z, 0.172, 0.05, surface="hull")
        cylinder(x, top + 0.05, 0.05, 0.09, surface="brass")
    box(0.44, 0.12, 0.54, 1.74, 0.10, 0.22, "hull", 0.012)
    tube([(0.30, 1.38), (0.30, 1.48), (0.68, 1.48), (0.68, 1.20)], 0.026, 0.0, "brass")
    box(0.22, 1.50, 0.78, 1.88, -0.16, 0.16, "hull", 0.025)
    box(0.27, 1.60, 0.52, 1.82, -0.175, -0.1, "dark", 0.01)
    screen(0.29, 1.62, 0.50, 1.80, -0.18, 4)
    gauge(0.65, 1.72, 0.075, -0.17)
    box(0.22, 1.525, 0.78, 1.555, -0.172, -0.1, "amber", 0.003)
    box(0.30, 1.88, 0.70, 1.93, -0.13, 0.12, "steel", 0.01)
    box(0.34, 1.862, 0.66, 1.885, -0.17, -0.12, "warm", 0)
    tube([(0.74, 1.50), (0.88, 1.30), (0.90, 0.80), (0.80, 0.42), (0.62, 0.40), (0.52, 0.62), (0.50, 0.86)], 0.024, -0.26, "rubber")
    cylinder(0.50, 0.92, 0.045, 0.12, depth=-0.26, surface="brass")
    shoot("oxygen_refill_station", 0, 0, 1, 2)


def observation_window():
    """Thick glass in a bolted pressure frame. The ocean behind shows through. Three tiles wide and two high."""
    def rim(inset, near, far, surface, cut, hole):
        """A frame with cut corners, built from its eight sides so that the middle stays open."""
        def corners(d, c):
            x0, z0, x1, z1 = d, d, 3 - d, 2 - d
            return [(x0 + c, z0), (x1 - c, z0), (x1, z0 + c), (x1, z1 - c), (x1 - c, z1), (x0 + c, z1), (x0, z1 - c), (x0, z0 + c)]
        outer, inner = corners(inset, cut), corners(hole, max(cut, 0.26) * 0.8)
        for i in range(8):
            j = (i + 1) % 8
            prism([outer[i], outer[j], inner[j], inner[i]], near, far, surface, 0.01)

    # The wall is open behind the whole fixture, so a plate fills the corners around the frame.
    rim(0, 0.05, 0.30, "panel", 0.001, 0.12)
    rim(0.04, -0.16, 0.30, "hull", 0.26, 0.20)
    rim(0.16, -0.10, 0.34, "steel", 0.22, 0.27)
    for x in (1.0, 2.0):
        box(x - 0.055, 0.22, x + 0.055, 1.78, -0.12, 0.30, "hull", 0.015)
        for z in (0.30, 1.70):
            bolt(x, z, -0.13, 0.022)
    for i in range(7):
        for z in (0.12, 1.88):
            bolt(0.42 + i * 0.36, z, -0.165, 0.022)
    for z in (0.55, 1.0, 1.45):
        for x in (0.12, 2.88):
            bolt(x, z, -0.165, 0.022)
    color, relief, _ = studio.render(0, 0, 3, 2)

    # The glass tints what is behind it a little and catches the lamps in two slanted streaks.
    meter = studio.PIXELS_PER_METER
    glass = Image.new("RGBA", color.size, (30, 74, 84, 34))
    streaks = Image.new("RGBA", color.size)
    for x, wide in ((0.45, 0.16), (0.70, 0.05), (1.55, 0.22), (2.45, 0.10)):
        ImageDraw.Draw(streaks).polygon(
            [(px * meter, py * meter) for px, py in ((x, 0), (x + wide, 0), (x + wide - 0.7, 2), (x - 0.7, 2))],
            (196, 220, 222, 20))
    glass.alpha_composite(streaks)
    outside = Image.new("L", color.size)
    ImageDraw.Draw(outside).rectangle((0.2 * meter, 0.2 * meter, 2.8 * meter, 1.8 * meter), 255)
    pane = Image.composite(glass, Image.new("RGBA", color.size), outside)
    pane.alpha_composite(studio.outlined(color))
    studio.save(FOLDER, "observation_window", pane, relief)


def floodlight():
    """A lamp on a short mast that lights the seabed to its right. One tile wide and two high."""
    box(0.22, 0.0, 0.78, 0.09, -0.30, 0.30, "dark", 0.015)
    for x in (0.30, 0.70):
        bolt(x, 0.05, -0.30)
    cylinder(0.50, 0.66, 0.055, 1.16, surface="hull")
    for z in (0.16, 0.86):
        cylinder(0.50, z, 0.082, 0.07, surface="steel")
    tube([(0.58, 0.12), (0.62, 0.40), (0.60, 0.98), (0.50, 1.20)], 0.018, -0.07, "rubber")
    box(0.40, 1.16, 0.60, 1.30, -0.12, 0.12, "steel", 0.015)

    # The head points to the right and 20 degrees down.
    turn = math.radians(-20)

    def at(x, z):
        return 0.50 + x * math.cos(turn) - z * math.sin(turn), 1.46 + x * math.sin(turn) + z * math.cos(turn)

    def part(points, near, far, surface, bevel=0.012):
        prism([at(x, z) for x, z in points], near, far, surface, bevel)

    part([(-0.24, -0.10), (0.10, -0.19), (0.30, -0.19), (0.30, 0.19), (0.10, 0.19), (-0.24, 0.10)], -0.20, 0.20, "amber", 0.02)
    for i in range(4):
        x = -0.22 + i * 0.065
        part([(x, -0.17), (x + 0.025, -0.17), (x + 0.025, 0.17), (x, 0.17)], -0.215, 0.20, "hull", 0.005)
    part([(0.28, -0.215), (0.35, -0.215), (0.35, 0.215), (0.28, 0.215)], -0.225, 0.22, "steel", 0.01)
    part([(0.34, -0.17), (0.385, -0.13), (0.385, 0.13), (0.34, 0.17)], -0.19, 0.19, "warm", 0.008)
    part([(0.12, 0.215), (0.42, 0.25), (0.42, 0.275), (0.12, 0.245)], -0.22, 0.20, "dark", 0.006)
    part([(-0.04, -0.30), (0.04, -0.30), (0.04, 0.03), (-0.04, 0.03)], -0.25, -0.21, "steel", 0.008)
    shoot("floodlight", 0, 0, 1, 2)


FIXTURES = (
    bed, ladder, oxygen_synthesizer, oxygen_synthesizer_rotor, hatch, hatch_frame, organic_reactor, organic_reactor_rotor,
    medium_battery, medium_plant_pot, medium_plant_pot_plants, small_plant_pot, small_plant_pot_plants, couch, armchair,
    coffee_table, suit_locker, lock_panel, oxygen_refill_station, observation_window, floodlight)


def main(names):
    for draw in FIXTURES:
        if not names or draw.__name__ in names:
            studio.reset(samples=40)
            draw()


if __name__ == "__main__":
    main(sys.argv[1:])
