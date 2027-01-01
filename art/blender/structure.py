"""Renders the pieces that hulls, floors and walls are drawn from.

Run with the Python that has bpy installed: python art/blender/structure.py

The game draws each structural tile as four quarters. What a quarter shows depends on what lies
beyond its two outer sides and past its corner: more structure, a room or the sea. HullPieces.cs reads
the sheet, so both must agree on its layout: one column per shape, and one row for each variant of
each corner.
"""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

from PIL import Image

import studio
from studio import bolt, box, prism, tube

JOINED, ROOM, SEA = "joined", "room", "sea"

# (beyond the left or right side, beyond the top or bottom side, past the corner)
SHAPES = [
    (JOINED, JOINED, JOINED),
    (JOINED, JOINED, ROOM),
    (JOINED, JOINED, SEA),
    (JOINED, ROOM, None),
    (JOINED, SEA, None),
    (ROOM, JOINED, None),
    (SEA, JOINED, None),
    (ROOM, ROOM, None),
    (ROOM, SEA, None),
    (SEA, ROOM, None),
    (SEA, SEA, None),
]
BRACKET, LAMP_FLAT, LAMP_UPRIGHT = 11, 12, 13
COLUMNS = 14

# Direction from the middle of the tile to the quarter's corner.
CORNERS = [(-1, 1), (1, 1), (-1, -1), (1, -1)]

# Variants repeat along a straight run: a rib, a plain tile, a service hatch, a plain tile.
RIB, HATCH = 0, 2
VARIANTS = 4

SPACING = 1.25
OVERRUN = 0.25
QUARTER_PIXELS = studio.PIXELS_PER_METER // 2
# Each quarter keeps some of what lies around it, or shrunken views would mix in the next quarter.
MARGIN = 16
CELL = QUARTER_PIXELS + 2 * MARGIN


class Quarter:
    """Places parts by distance from the middle of the tile: `u` toward the side, `w` toward the top
    or bottom."""

    def __init__(self, x, z, corner):
        self.x, self.z = x, z
        self.right, self.up = corner

    def point(self, u, w):
        return self.x + self.right * u, self.z + self.up * w

    def box(self, u0, w0, u1, w1, near, surface="hull", bevel=0.012, far=0.3):
        (x0, z0), (x1, z1) = self.point(u0, w0), self.point(u1, w1)
        box(min(x0, x1), min(z0, z1), max(x0, x1), max(z0, z1), near, far, surface, bevel)

    def shape(self, points, near, surface="hull", bevel=0.012, far=0.3):
        prism([self.point(u, w) for u, w in points], near, far, surface, bevel)

    def bolt(self, u, w, depth, radius=0.02):
        bolt(*self.point(u, w), depth, radius)


def swapped(q, upright):
    """Lets one description serve level and upright runs, by exchanging the two directions."""
    if not upright:
        return q.box, q.bolt
    return (
        lambda u0, w0, u1, w1, *rest, **more: q.box(w0, u0, w1, u1, *rest, **more),
        lambda u, w, *rest, **more: q.bolt(w, u, *rest, **more),
    )


def middle(q, reach_u, reach_w, variant, upright):
    """The plating between the two faces of a wall or floor."""
    q.box(-OVERRUN, -OVERRUN, reach_u, reach_w, 0.0, "dark", 0)
    put, screw = swapped(q, upright)
    along = reach_w if upright else reach_u
    seam_here = variant in (RIB, HATCH) and (q.up == 1 if upright else q.right == -1)
    end = 0.485 if seam_here else along
    put(-OVERRUN, -OVERRUN, end, 0.255, -0.05, "hull", 0.014)
    if seam_here:
        put(0.515, -OVERRUN, along, 0.255, -0.05, "hull", 0.014)
        screw(0.44, 0.19, -0.055, 0.018)
    if variant == HATCH:
        put(-0.3, -0.17, 0.3, 0.17, -0.085, "steel", 0.02)
        put(-0.24, -0.11, 0.24, 0.11, -0.095, "hull", 0.015)
        screw(0.265, 0.14, -0.09, 0.014)


def room_face(q, reach, variant, upright):
    """The side of a structure that borders a room."""
    put, screw = swapped(q, upright)
    if not upright and q.up == 1:
        # Floor: an open grating over dark beams.
        put(-OVERRUN, 0.45, reach, 0.5, -0.30, "steel", 0.012)
        step = 0.125
        for i in range(-3, 8):
            put(i * step + 0.03, 0.345, i * step + 0.095, 0.45, -0.20, "steel", 0.006)
        put(-OVERRUN, 0.30, reach, 0.345, -0.22, "hull", 0.010)
        return

    # Ceilings and walls: a thick rim, and a service channel behind it.
    put(-OVERRUN, 0.415, reach, 0.5, -0.26, "steel", 0.018)
    put(-OVERRUN, 0.27, reach, 0.30, -0.12, "hull", 0.008)
    if upright:
        ends = [q.point(0.355, -OVERRUN), q.point(0.355, reach)]
    else:
        ends = [q.point(-OVERRUN, 0.355), q.point(reach, 0.355)]
    tube(ends, 0.032, -0.05, "brass" if not upright else "steel")
    if variant == RIB:
        put(-0.09, 0.0, 0.09, 0.5, -0.29, "steel", 0.018)
        screw(0.0, 0.46, -0.295)
        screw(0.0, 0.12, -0.295)
    elif variant != HATCH:
        put(-0.05, 0.29, 0.05, 0.42, -0.13, "dark", 0.01)


def sea_face(q, reach, variant, upright):
    """The armored side of a structure that borders the sea."""
    put, screw = swapped(q, upright)
    put(-OVERRUN, 0.20, reach, 0.47, -0.20, "hull", 0.035)
    put(-OVERRUN, 0.40, reach, 0.5, -0.12, "steel", 0.025)
    put(-OVERRUN, 0.275, reach, 0.295, -0.205, "dark", 0)
    if variant == RIB:
        put(-0.12, 0.05, 0.12, 0.5, -0.31, "hull", 0.03)
        put(-0.05, 0.10, 0.05, 0.46, -0.34, "steel", 0.02)
        screw(0.085, 0.42, -0.315)
        screw(0.085, 0.16, -0.315)


def corner_of_faces(q, side, end):
    """An outer corner, where two faces meet. Corners toward the sea are cut at a wide angle."""
    by_sea = SEA in (side, end)
    cut = 0.36 if by_sea else 0.14

    def band(inner, outer, near, surface, bevel):
        def path(offset):
            # Keeps the slanted part as wide as the straight parts.
            slant = max(0.0, cut - (0.5 - offset) * 0.586)
            return [(-OVERRUN, offset), (offset - slant, offset), (offset, offset - slant), (offset, -OVERRUN)]

        q.shape(path(outer) + path(inner)[::-1], near, surface, bevel)

    q.shape(
        [(-OVERRUN, -OVERRUN), (0.45, -OVERRUN), (0.45, 0.45 - cut), (0.45 - cut, 0.45), (-OVERRUN, 0.45)],
        0.0, "dark", 0)
    q.shape(
        [(-OVERRUN, -OVERRUN), (0.255, -OVERRUN), (0.255, 0.255 - cut * 0.4), (0.255 - cut * 0.4, 0.255), (-OVERRUN, 0.255)],
        -0.05, "hull", 0.014)
    if by_sea:
        band(0.20, 0.47, -0.20, "hull", 0.03)
        band(0.40, 0.50, -0.12, "steel", 0.025)
        band(0.275, 0.295, -0.205, "dark", 0)
        for u, w in ((0.36, 0.09), (0.09, 0.36)):
            q.bolt(u, w, -0.21)
    else:
        band(0.415, 0.50, -0.26, "steel", 0.018)
        band(0.27, 0.30, -0.12, "hull", 0.008)


def inner_corner(q, past):
    """A plate that joins two faces around a corner that structure wraps."""
    if past == ROOM:
        q.box(0.25, 0.25, 0.5, 0.5, -0.27, "steel", 0.02)
        q.box(0.5, 0.415, 0.5 + OVERRUN, 0.5, -0.26, "steel", 0.018)
        q.box(0.415, 0.5, 0.5, 0.5 + OVERRUN, -0.26, "steel", 0.018)
    else:
        q.box(0.16, 0.16, 0.5, 0.5, -0.21, "hull", 0.03)
    q.bolt(0.40, 0.40, -0.275)
    q.bolt(0.31, 0.31, -0.275)


def bracket(q):
    """A brace in the corner of a room, drawn in front of everything in it."""
    q.shape([(0.5, 0.5), (0.5, 0.06), (0.44, 0.06), (0.06, 0.44), (0.06, 0.5)], -0.30, "steel", 0.02, 0.0)
    q.shape([(0.48, 0.48), (0.48, 0.20), (0.20, 0.48)], -0.31, "hull", 0.012, 0.0)
    q.bolt(0.43, 0.43, -0.315, 0.022)


def lamp(q, upright):
    """A light strip set into the face of a wall, floor or ceiling."""
    put, screw = swapped(q, upright)
    put(-OVERRUN, 0.27, 0.42, 0.5, -0.34, "dark", 0.02)
    put(-OVERRUN, 0.33, 0.34, 0.46, -0.352, "warm", 0.01)
    screw(0.385, 0.40, -0.345, 0.016)


def build(q, column, variant):
    if column == BRACKET:
        bracket(q)
    elif column == LAMP_FLAT:
        lamp(q, upright=False)
    elif column == LAMP_UPRIGHT:
        lamp(q, upright=True)
    else:
        side, end, past = SHAPES[column]
        beyond = 0.5 + OVERRUN
        if side == end == JOINED:
            q.box(-OVERRUN, -OVERRUN, beyond, beyond, -0.05, "hull", 0.0)
            if past != JOINED:
                inner_corner(q, past)
        elif side == JOINED or end == JOINED:
            upright = end == JOINED
            middle(q, 0.5 if upright else beyond, beyond if upright else 0.5, variant, upright)
            face = room_face if ROOM in (side, end) else sea_face
            face(q, beyond, variant, upright)
        else:
            corner_of_faces(q, side, end)


def main():
    studio.reset(samples=14, even=True)
    rows = len(CORNERS) * VARIANTS
    places = {}
    for row in range(rows):
        corner = CORNERS[row // VARIANTS]
        for column in range(COLUMNS):
            x, z = column * SPACING, -row * SPACING
            build(Quarter(x, z, corner), column, row % VARIANTS)
            # The top left of the quarter, counted from the middle of its tile.
            places[column, row] = (x + min(0, corner[0] * 0.5), z + max(0, corner[1] * 0.5))

    left, top = -1.0, 1.0
    width, height = COLUMNS * SPACING + 0.25, rows * SPACING + 0.5
    images = studio.render(left, top - height, left + width, top)
    sheets = []
    for image in images:
        sheet = Image.new(image.mode, (COLUMNS * CELL, rows * CELL))
        for (column, row), (x, z) in places.items():
            px = round((x - left) * studio.PIXELS_PER_METER) - MARGIN
            py = round((top - z) * studio.PIXELS_PER_METER) - MARGIN
            sheet.paste(image.crop((px, py, px + CELL, py + CELL)), (column * CELL, row * CELL))
        sheets.append(sheet)
    studio.save("world/hull", "pieces", *sheets)


if __name__ == "__main__":
    main()
