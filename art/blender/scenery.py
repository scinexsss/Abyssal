"""Renders plants and loose rock for the seabed, and the small animals that drift in the distance.

Each plant or rock stands on the bottom of its canvas. Animals are centered on theirs.
"""

import math
import random
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import studio
from studio import bpy, finish, loft, prism, tube


def boulder(seed, x, size, height, depth=0.0):
    """A rock with flat broken faces, sunk a little into the ground."""
    random.seed(seed)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=1, location=(x, depth, height * 0.35))
    rock = bpy.context.object
    planes = []
    for _ in range(16):
        angle, rise = random.uniform(0, 2 * math.pi), random.uniform(-0.6, 1)
        flat = math.sqrt(1 - rise * rise) if abs(rise) < 1 else 0
        planes.append(((flat * math.cos(angle), flat * math.sin(angle), rise), random.uniform(0.62, 0.9)))
    for vertex in rock.data.vertices:
        for normal, reach in planes:
            past = sum(a * b for a, b in zip(vertex.co, normal)) - reach
            if past > 0:
                for axis in range(3):
                    vertex.co[axis] -= normal[axis] * past
    rock.scale = (size, size * 0.8, height * 0.75)
    return finish(rock, "rock")


def rocks_large():
    boulder(1, 0.95, 0.62, 0.95)
    boulder(2, 0.38, 0.34, 0.48, -0.3)
    boulder(3, 1.58, 0.30, 0.38, -0.35)
    return 2, 1


def rocks_small():
    boulder(5, 0.40, 0.27, 0.32)
    boulder(6, 0.72, 0.17, 0.20, -0.15)
    return 1, 0.5


def kelp(seed, stems, height):
    random.seed(seed)
    for i in range(stems):
        base = 0.5 + (i - (stems - 1) / 2) * 0.16
        tall = height * random.uniform(0.62, 0.95)
        phase, depth = random.uniform(0, 6), random.uniform(-0.2, 0.2)

        def sway(z):
            return base + 0.075 * math.sin(phase + z * 3.2) * min(1, z * 1.5)

        steps = 14
        tube([(sway(tall * k / steps), tall * k / steps) for k in range(steps + 1)], 0.012, depth, "weed")
        z = 0.12
        side = 1
        while z < tall:
            # Leaves alternate, and get smaller toward the tip.
            reach = 0.20 * (1 - 0.55 * z / tall)
            leaf = loft([(0, 0, 0.006, 0.004), (reach * 0.35, side * reach * 0.22, 0.036, 0.006),
                         (reach * 0.8, side * reach * 0.42, 0.027, 0.005), (reach * 1.25, side * reach * 0.5, 0.004, 0.003)], "weed", 12)
            leaf.location = (sway(z), depth, z)
            side = -side
            z += 0.085


def kelp_tall():
    kelp(3, 4, 2.9)
    return 1, 3


def kelp_short():
    kelp(8, 5, 1.4)
    return 1, 1.5


def coral():
    random.seed(11)

    def branch(x, z, angle, length, radius):
        if length < 0.06:
            studio.ball(x, z, radius * 1.5, surface="coral")
            return
        tip_x, tip_z = x + math.sin(angle) * length, z + math.cos(angle) * length
        tube([(x, z), (tip_x, tip_z)], radius, random.uniform(-0.05, 0.05), "coral")
        for turn in (-0.42, 0.38):
            branch(tip_x, tip_z, angle + turn + random.uniform(-0.12, 0.12), length * 0.74, radius * 0.78)

    branch(0.5, 0, 0, 0.21, 0.036)
    return 1, 1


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
    for draw in (rocks_large, rocks_small, coral, kelp_tall, kelp_short):
        studio.reset(samples=40)
        width, height = draw()
        color, relief, _ = studio.render(0, 0, width, height)
        folder = "wildlife/species" if draw in (kelp_tall, kelp_short) else "ocean/scenery"
        studio.save(folder, draw.__name__, studio.outlined(color), relief)
    for draw in (fish, jellyfish):
        studio.reset(samples=40)
        draw()
        color, _, glow = studio.render(-0.5, -0.5, 0.5, 0.5)
        if glow:
            color.alpha_composite(glow)
        studio.save("ocean/sea_life", draw.__name__, color)


if __name__ == "__main__":
    main()
