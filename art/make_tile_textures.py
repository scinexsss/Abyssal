"""Draws the seamless surface textures of the solid materials into game/world/textures.

Needs Python 3 with numpy and Pillow. Run it from any folder: python3 art/make_tile_textures.py
Textures are painted as if fully lit, because the game's lighting darkens them. A texture covers
8 by 8 tiles, and the game adds outlines and rounded corners by itself.
"""

from pathlib import Path

import numpy as np
from PIL import Image

SIZE = 256
TILE = 32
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


def rock(seed, color, columns, rows, contrast, crack_width, crack_darkness):
    rng = np.random.default_rng(seed)
    crack, shade, slope = stones(rng, columns, rows, warp=9)
    # Shading in a few flat steps looks painted. Smooth shading looks like plastic.
    light = 0.78 + contrast * (shade - 0.5) + contrast * np.round(slope * 3) / 3
    light += 0.22 * (np.round(layered_noise(rng, 8) * 6) / 6 - 0.5)
    ink = np.clip(crack / (crack_width * (0.4 + 1.2 * noise(rng, 16))), 0, 1)
    light *= 1 - crack_darkness * (1 - ink)
    return paint(color, light), rng


def basalt():
    pixels, _ = rock(3, (112, 118, 128), 6, 8, 0.34, 3.4, 0.8)
    save("basalt", pixels)


def dirt():
    pixels, rng = rock(5, (128, 101, 80), 7, 10, 0.20, 3.0, 0.5)
    for _ in range(46):
        cx, cy, radius = rng.uniform(0, SIZE), rng.uniform(0, SIZE), rng.uniform(2, 5)
        dx = (X - cx + SIZE / 2) % SIZE - SIZE / 2
        dy = ((Y - cy + SIZE / 2) % SIZE - SIZE / 2) * 1.4
        distance = np.hypot(dx, dy)
        pixels[distance < radius + 1.5] *= 0.5
        pixels[distance < radius] = np.array((140, 124, 108)) * rng.uniform(0.7, 1)
        pixels[(distance < radius) & (dx + dy > radius * 0.3)] *= 0.7
    save("dirt", pixels)


def sand():
    rng = np.random.default_rng(7)
    bend = layered_noise(rng, 4, 3) * 60
    band = np.sin((Y + bend) * 2 * np.pi * 12 / SIZE)
    light = 0.80 + 0.07 * np.round(band * 2) / 2
    light += 0.16 * (np.round(layered_noise(rng, 8) * 6) / 6 - 0.5)
    light *= 1 - 0.35 * (band < -0.95) * (noise(rng, 16) > 0.45)
    speck = rng.random((SIZE, SIZE))
    light *= np.where(speck > 0.985, 0.7, np.where(speck < 0.01, 1.2, 1))
    save("sand", paint((168, 150, 122), light))


def plate(rng, width, height):
    """One hull plate with a lit upper edge, a dark seam and a bolt in each corner."""
    y, x = np.mgrid[0:height, 0:width].astype(float)
    light = np.full((height, width), 0.74 + rng.uniform(-0.07, 0.07))
    light += 0.06 * (1 - y / height)
    light[1:3, :] = 1.0
    light[:, 1:2] = 0.88
    light[-3:, :] = 0.5
    light[:, -2:] = 0.55
    light[0, :] = light[:, 0] = 0.22
    for cy in (8, height - 8):
        for cx in (8, width - 8):
            distance = np.hypot(x - cx, y - cy)
            light[distance < 3] = 0.35
            light[distance < 2] = 1.0
    return light


def steel_light():
    rng = np.random.default_rng(11)
    light = np.zeros((SIZE, SIZE))
    for row in range(0, SIZE, TILE):
        # Rows are staggered like brickwork, and wrap around the edge of the texture.
        start = TILE * (row // TILE % 2)
        for column in range(0, SIZE, TILE * 2):
            columns = np.arange(start + column, start + column + TILE * 2) % SIZE
            light[row : row + TILE, columns] = plate(rng, TILE * 2, TILE)
    light *= 0.86 + 0.28 * np.round(layered_noise(rng, 8) * 8) / 8
    return light


def steel():
    save("steel", paint((86, 91, 97), steel_light()))


def lamp():
    pixels = np.zeros((SIZE, SIZE, 3))
    rng = np.random.default_rng(13)
    y, x = np.mgrid[0:TILE, 0:TILE].astype(float)
    tile = paint((86, 91, 97), np.full((TILE, TILE), 0.6 + rng.uniform(0, 0.05)))
    inside = np.maximum(np.abs(x - 15.5) - 11, np.abs(y - 15.5) - 5)
    tile[inside < 3] = (18, 17, 18)
    tile[inside < 1] = (236, 142, 48)
    tile[inside < -1.5] = (255, 206, 128)
    for row in range(0, SIZE, TILE):
        for column in range(0, SIZE, TILE):
            pixels[row : row + TILE, column : column + TILE] = tile
    save("lamp", pixels)


if __name__ == "__main__":
    for draw in (basalt, dirt, sand, steel, lamp):
        draw()
