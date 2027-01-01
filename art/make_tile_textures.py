"""Draws the seamless surface textures of rock, dirt and sand, and the grime on hulls, into
game/world/textures.

Needs Python 3 with numpy and Pillow. Run it from any folder: python3 art/make_tile_textures.py
Textures are painted as if fully lit, because the game's lighting darkens them. A texture covers
16 by 16 tiles, and the game adds outlines and rounded corners by itself. Each has a <name>_relief.png,
a normal map that lets it catch light from the side.
"""

from multiprocessing import Pool
from pathlib import Path

import numpy as np
from PIL import Image

SIZE = 1024
OUTPUT = Path(__file__).resolve().parent.parent / "game" / "world" / "textures"

Y, X = np.mgrid[0:SIZE, 0:SIZE].astype(float)


def noise(rng, cells):
    """Smooth noise from 0 to 1 that repeats at the edges of the texture."""
    grid = rng.random((cells, cells))
    gx, gy = X * cells / SIZE, Y * cells / SIZE
    x0, y0 = gx.astype(int), gy.astype(int)
    fx, fy = gx - x0, gy - y0
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    x1, y1 = (x0 + 1) % cells, (y0 + 1) % cells
    top = grid[y0, x0] * (1 - fx) + grid[y0, x1] * fx
    bottom = grid[y1, x0] * (1 - fx) + grid[y1, x1] * fx
    return top * (1 - fy) + bottom * fy


def layered_noise(rng, cells, octaves=4):
    total = sum(noise(rng, cells * 2**i) / 2**i for i in range(octaves))
    return total / sum(1 / 2**i for i in range(octaves))


def stones(rng, columns, rows, warp):
    """Irregular stones. Returns the distance to the nearest crack, a shade per stone, and a
    slope that is positive on the upper left of each stone."""
    cell_w, cell_h = SIZE / columns, SIZE / rows
    px = X + (noise(rng, 16) - 0.5) * warp
    py = Y + (noise(rng, 16) - 0.5) * warp
    first = np.full((SIZE, SIZE), np.inf)
    second = first.copy()
    shade, slope = np.zeros_like(first), np.zeros_like(first)
    for row in range(rows):
        for column in range(columns):
            cx = (column + 0.5 * (row % 2) + rng.uniform(0.15, 0.85)) * cell_w
            cy = (row + rng.uniform(0.15, 0.85)) * cell_h
            tone = rng.random()
            dx = (px - cx + SIZE / 2) % SIZE - SIZE / 2
            dy = (py - cy + SIZE / 2) % SIZE - SIZE / 2
            distance = np.hypot(dx / cell_w, dy / cell_h)
            nearer = distance < first
            second = np.where(nearer, first, np.minimum(second, distance))
            first = np.where(nearer, distance, first)
            shade = np.where(nearer, tone, shade)
            slope = np.where(nearer, -(dx / cell_w + 1.6 * dy / cell_h), slope)
    return (second - first) * min(cell_w, cell_h), shade, slope


def paint(color, brightness):
    return np.array(color, float)[None, None, :] * brightness[..., None]


def save(name, pixels):
    OUTPUT.mkdir(parents=True, exist_ok=True)
    Image.fromarray(np.clip(pixels, 0, 255).astype(np.uint8)).save(OUTPUT / f"{name}.png", optimize=True)


def save_relief(name, height):
    """Turns heights, in pixels, into a normal map with green pointing up."""
    right = (np.roll(height, 1, 1) - np.roll(height, -1, 1)) / 2
    up = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) / 2
    normal = np.stack([right, up, np.ones_like(height)], -1)
    normal /= np.linalg.norm(normal, axis=-1, keepdims=True)
    save(f"{name}_relief", normal * 127.5 + 127.5)


def rock(seed, color, columns, rows, contrast, crack_width, crack_darkness):
    """Broken stone in painterly strokes. Returns its pixels, its heights and its random numbers."""
    rng = np.random.default_rng(seed)
    crack, shade, slope = stones(rng, columns, rows, warp=34)
    strokes = layered_noise(rng, 24, 4)
    light = 0.80 + contrast * (shade - 0.5) + contrast * 0.55 * np.tanh(slope * 1.6)
    # Broad strokes of a few tones, with soft edges, look painted. Fine noise alone looks like static.
    light += 0.26 * (0.6 * np.round(strokes * 7) / 7 + 0.4 * strokes - 0.5)
    ink = np.clip(crack / (crack_width * (0.3 + 1.4 * noise(rng, 32))), 0, 1)
    light *= 1 - crack_darkness * (1 - ink) ** 1.5
    # A thin worn edge beside each crack.
    light += 0.13 * np.exp(-(((crack - crack_width * 1.9) / (crack_width * 0.6)) ** 2)) * (slope > 0.1)
    tint = (layered_noise(rng, 6, 3) - 0.5)[..., None] * np.array((16, 2, -16))
    height = 9 * np.tanh(crack / 14) + 7 * (strokes - 0.5)
    return paint(color, light) + tint, height, rng


def basalt():
    """Lava that cracked into columns as it cooled."""
    pixels, height, _ = rock(3, (94, 101, 111), 15, 6, 0.30, 5, 0.66)
    save("basalt", pixels)
    save_relief("basalt", height)


def dirt():
    """Packed soil with faint clods and scattered pebbles."""
    pixels, height, rng = rock(5, (106, 84, 67), 13, 19, 0.09, 6, 0.16)
    for _ in range(110):
        cx, cy, radius = rng.uniform(0, SIZE), rng.uniform(0, SIZE), rng.uniform(5, 15)
        dx = (X - cx + SIZE / 2) % SIZE - SIZE / 2
        dy = ((Y - cy + SIZE / 2) % SIZE - SIZE / 2) * rng.uniform(1.2, 1.7)
        distance = np.hypot(dx, dy) + 5 * (noise(rng, 64) - 0.5)
        inside = np.clip((radius - distance) / 2, 0, 1)[..., None]
        shadow = np.clip((radius + 4 - np.hypot(dx - 1, dy - 3)) / 4, 0, 1)[..., None]
        pebble = np.array((128, 117, 104)) * rng.uniform(0.65, 1) * (1 - 0.30 * np.tanh((dx + dy) / radius))[..., None]
        pixels = pixels * (1 - 0.4 * shadow) * (1 - inside) + pebble * inside
        height += 5 * np.sqrt(np.clip(1 - distance / radius, 0, 1))
    save("dirt", pixels)
    save_relief("dirt", height)


def sand():
    rng = np.random.default_rng(7)
    bend = layered_noise(rng, 5, 4) * 300
    layers = (Y + bend) / SIZE * 14
    band = np.sin(layers * 2 * np.pi)
    strokes = layered_noise(rng, 24, 4)
    light = 0.80 + 0.08 * band + 0.18 * (np.round(strokes * 7) / 7 - 0.5)
    # Thin dark seams where one layer of sediment ends, broken here and there.
    light *= 1 - 0.30 * np.clip((-band - 0.93) / 0.05, 0, 1) * np.clip((noise(rng, 20) - 0.42) * 6, 0, 1)
    grain = rng.random((SIZE, SIZE))
    light *= 1 + 0.10 * (grain - 0.5)
    tint = (layered_noise(rng, 6, 3) - 0.5)[..., None] * np.array((18, 2, -18))
    save("sand", paint((150, 134, 110), light) + tint)
    save_relief("sand", 7 * band + 9 * (strokes - 0.5))


def grime():
    """Stains and scuffs that the game lays over all hull and wall pieces. Gray leaves them unchanged."""
    rng = np.random.default_rng(17)
    stains = layered_noise(rng, 4, 5)
    # Drips are much taller than wide.
    streaks = noise(rng, 64)
    for _ in range(96):
        streaks = np.maximum(streaks, np.roll(streaks, 1, axis=0) * 0.996)
    scuffs = layered_noise(rng, 16, 3)
    light = 0.5 + 0.55 * (stains - 0.5) - 0.05 * np.clip((streaks - 0.8) * 5, 0, 1) + 0.12 * (scuffs - 0.5)
    save("grime", paint((255, 252, 246), light))


if __name__ == "__main__":
    with Pool() as pool:
        for done in [pool.apply_async(draw) for draw in (basalt, dirt, sand, grime)]:
            done.get()
