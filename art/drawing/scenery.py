"""Draws loose rock, coral and kelp for the seabed. Each stands on the bottom of its canvas."""

import math

import numpy as np
import skia

from kit import Drawing, line, polygon, thick, write

ROCK = ("#3A454E", "#2F3941", "#252D34", "#4A565E")


def boulder(d, x, foot, width, height, seed):
    """A broken block: a flat top that catches the light, and darker faces that meet along ridges."""
    rng = np.random.default_rng(seed)
    wobble = lambda size: (rng.random() - 0.5) * size
    left, right = x - width / 2, x + width / 2
    top = foot - height
    lean = wobble(0.34)
    rim = [(left, foot + 20), (left + width * 0.03, foot - height * (0.34 + wobble(0.1))),
           (left + width * (0.2 + lean * 0.3 + wobble(0.06)), top + height * (0.2 + max(lean, 0) + wobble(0.08))),
           (left + width * (0.46 + lean), top),
           (left + width * (0.76 + lean * 0.3 + wobble(0.06)), top + height * (0.2 + max(-lean, 0) + wobble(0.1))),
           (right - width * 0.04, foot - height * (0.4 + wobble(0.12))), (right, foot + 20)]
    d.shape(polygon(*rim), ROCK[1], 2, ink=5)
    ridge_left = (left + width * (0.3 + lean * 0.4), top + height * (0.46 + wobble(0.08)))
    ridge_right = (left + width * (0.62 + lean * 0.5), top + height * (0.4 + wobble(0.08)))
    base_left = (left + width * (0.24 + wobble(0.08)), foot + 20)
    base_right = (left + width * (0.68 + wobble(0.08)), foot + 20)
    faces = [
        ([rim[1], rim[2], ridge_left, base_left, rim[0]], ROCK[1], 1.6),
        ([ridge_left, ridge_right, base_right, base_left], ROCK[0], 2.2),
        ([ridge_right, rim[4], rim[5], rim[6], base_right], ROCK[2], 1.8),
        ([rim[2], rim[3], rim[4], ridge_right, ridge_left], ROCK[3], 2.8),
    ]
    for points, color, level in faces:
        d.shape(polygon(*points), color, level, ink=2.5)
    for _ in range(max(2, int(width / 60))):
        sx, sy = x + wobble(width * 0.5), foot - height * (0.15 + 0.35 * rng.random())
        d.groove((sx, sy), (sx + wobble(20), sy + height * 0.16), width=2.5, alpha=0.6)
    d.ink(polygon(*rim), 5)


def rocks_large():
    d = Drawing(256, 128)
    boulder(d, 48, 128, 92, 62, 3)
    boulder(d, 212, 128, 76, 46, 4)
    boulder(d, 126, 128, 164, 96, 8)
    write(d, "ocean/scenery/rocks_large", seed=81, wear=1.5)


def rocks_wide():
    """A low outcrop, three tiles wide."""
    d = Drawing(384, 192)
    boulder(d, 300, 192, 160, 104, 12)
    boulder(d, 60, 192, 110, 66, 13)
    boulder(d, 168, 192, 250, 138, 14)
    boulder(d, 250, 192, 80, 40, 15)
    write(d, "ocean/scenery/rocks_wide", seed=82, wear=1.5)


def rocks_small():
    d = Drawing(128, 64)
    boulder(d, 46, 64, 72, 34, 5)
    boulder(d, 96, 64, 42, 22, 6)
    write(d, "ocean/scenery/rocks_small", seed=83, wear=1.5)


def coral():
    """Blunt branches that fork upward."""
    d = Drawing(128, 128)
    rng = np.random.default_rng(9)
    limbs = []

    def branch(x, y, angle, length, width):
        tip = (x + math.sin(angle) * length, y - math.cos(angle) * length)
        limbs.append(((x, y), tip, width))
        if length > 15:
            for turn in (-0.55, 0.42):
                branch(*tip, angle + turn + (rng.random() - 0.5) * 0.3, length * 0.7, width * 0.78)

    for x, lean in ((50, -0.45), (64, 0.05), (78, 0.5)):
        branch(x, 130, lean, 31, 10)
    whole = skia.Path()
    for start, end, width in limbs:
        whole.addPath(thick(line(start, end), width, skia.Paint.kRound_Cap))
    whole = skia.Simplify(whole)
    d.shape(whole, "#6E3632", 2, ink=5)
    for start, end, width in limbs:
        d.shape(thick(line(start, end), width * 0.45, skia.Paint.kRound_Cap), "#8A4A42", 2.8, ink=0)
    write(d, "ocean/scenery/coral", seed=84)


def kelp(name, width, height, stems, seed):
    """Swaying stems with leaves to either side, the farther ones darker."""
    d = Drawing(width, height)
    rng = np.random.default_rng(seed)
    for i in range(stems):
        near = i / max(stems - 1, 1)
        base = width * (0.5 + ((i * 0.618) % 1 - 0.5) * 0.5)
        tall = height * (0.66 + 0.3 * rng.random())
        phase = rng.random() * 6
        sway = lambda rise: base + 9 * math.sin(phase + rise / 42) * min(1, rise / 70)
        leaf_color, stem_color = (("#2C4A3E", "#223B32"), ("#3B5E48", "#2C4A3A"))[near >= 0.5]
        stem = [(sway(r), height - r) for r in range(-10, int(tall), 12)]
        d.shape(thick(line(*stem), 5), stem_color, 1 + near, ink=3)
        side = 1 if i % 2 else -1
        for rise in range(14, int(tall), 15):
            reach = 30 * (1 - 0.5 * rise / tall)
            x, y = sway(rise), height - rise
            path = skia.Path()
            path.moveTo(x, y + 3)
            path.cubicTo(x + side * reach * 0.3, y - 2, x + side * reach * 0.8, y - 6, x + side * reach, y - 22)
            path.cubicTo(x + side * reach * 0.55, y - 18, x + side * reach * 0.15, y - 12, x, y - 3)
            path.close()
            d.shape(path, leaf_color, 2 + near, ink=3)
            side = -side
    write(d, f"wildlife/species/{name}", seed=85)


if __name__ == "__main__":
    rocks_large()
    rocks_wide()
    rocks_small()
    coral()
    kelp("kelp_tall", 128, 384, 4, 3)
    kelp("kelp_short", 128, 192, 5, 8)
