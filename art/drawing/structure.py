"""Draws the base's pressure hull in quarters of tiles, and the corners of its rooms.

Every quarter is drawn as if it were the top left one and then mirrored, which also covers upright
walls, because those are level ones turned over the diagonal. HullTileSet.cs reads the sheets, so both
must agree on the layout.
"""

from kit import INK, Drawing, chamfered, line, polygon, rect, write

TILE, QUARTER, MARGIN = 128, 64, 16
CELL = QUARTER + 2 * MARGIN
VARIANTS = 8
JOINED, ROOM, SEA = range(3)

# Depths of the layers of a hull, measured from its face.
RIM = 22
GROOVE = 31
BAND = 24

CORNER_CUT = 64
TRIM_REACH = 48
TRIM_CELL = QUARTER + 2 * TRIM_REACH

CLAMPS = (0, 4)


def mirror(drawing, corner):
    """Turns the top left quarter of a tile, whose origin is the tile's corner, into another one."""
    drawing.concat(-1 if corner % 2 else 1, 0, TILE if corner % 2 else 0,
                   0, -1 if corner >= 2 else 1, TILE if corner >= 2 else 0, 0, 0, 1)


def swap(drawing):
    drawing.concat(0, 1, 0, 1, 0, 0, 0, 0, 1)


def core(drawing):
    drawing.shape(rect(-MARGIN, -MARGIN, TILE, TILE), "navy", 2, ink=0)


def room_edge(drawing, end=TILE):
    """The pale frame around a room, with the dark seal that holds it."""
    drawing.shape(rect(-MARGIN, GROOVE, end, TILE), "navy_dark", 2, ink=0,
                  slope=((0, GROOVE), (0, 64), 1.2, 2.0), fade=((0, GROOVE), (0, 60), "navy"))
    drawing.shape(rect(-MARGIN, 0, end, GROOVE), "graphite", 0.6, ink=0)
    drawing.shape(rect(-MARGIN, 0, end, RIM), "ceramic", 3, ink=4, slope=((0, 0), (0, RIM), 3.4, 2.6))
    drawing.ink(line((-MARGIN, 1), (end, 1)), INK)


def sea_edge(drawing, end=TILE):
    """The outside of the hull: an armor band, and a shell that curves away behind it."""
    drawing.shape(rect(-MARGIN, BAND, end, TILE), "navy_dark", 2, ink=0,
                  slope=((0, BAND), (0, 64), 1.0, 2.0), fade=((0, BAND), (0, 60), "navy"))
    drawing.shape(rect(-MARGIN, 0, end, BAND), "navy_light", 3, ink=4, slope=((0, 0), (0, BAND), 2.2, 3.2))
    drawing.ink(line((-MARGIN, 1), (end, 1)), INK + 2)


def straight(drawing, end, variant, is_first):
    """One half of a level run. `is_first` tells whether it is the left or upper half of its tile."""
    (room_edge if end == ROOM else sea_edge)(drawing)
    along = variant % 4
    starts, ends = along == 1 and is_first, along == 3 and not is_first
    if end == SEA:
        sea_details(drawing, variant, starts or ends)
    elif starts or ends or variant == 6:
        drawing.groove((3 if variant != 6 else 64, 4), (3 if variant != 6 else 64, RIM), width=4)
    if variant in CLAMPS:
        clamp(drawing, end)


def sea_details(drawing, variant, is_end):
    """Armor plates lie between the clamps. They are ceramic above and below, where light reaches them."""
    if variant % 4 == 0:
        return
    start = 3 if is_end else -MARGIN
    drawing.shape(rect(start, 0, TILE, BAND - 2), "slate", 4, ink=4, slope=((0, 0), (0, BAND), 3.6, 4.2))
    drawing.ink(line((start, 1), (TILE, 1)), INK + 2)
    if variant in (2, 6):
        drawing.shape(rect(22, 7, TILE, BAND - 8, 3), "graphite", 2.6, ink=0)
    if variant in (1, 5):
        drawing.groove((40, 46), (TILE, 46), width=3, alpha=0.55)
    if variant == 7:
        drawing.shape(rect(30, 38, TILE, 56, 4), "navy_dark", 1.4, ink=3)


def clamp(drawing, end):
    """A hull clamp around the shell, which hides where two sections meet."""
    drawing.shade(rect(2, 0, TILE, TILE), 0.45, blur=6)
    if end == SEA:
        sea_clamp(drawing)
        drawing.shape(rect(40, 34, TILE, 44, 3), "navy_dark", 4.2, ink=3)
    else:
        body = rect(12, 0, TILE, TILE)
        drawing.shape(body, "navy", 5)
        drawing.shape(chamfered(8, 0, TILE, RIM + 4, 7, "d"), "ceramic_dark", 6, slope=((0, 0), (0, RIM + 4), 6.6, 5.6))
        drawing.groove((36, 6), (36, RIM - 2), width=3)
        drawing.shape(rect(40, 42, TILE, 50, 3), "navy_dark", 4.2, ink=3)


def outer_corner(drawing, side, end):
    """A corner that is open on both sides, such as the end of a lone wall."""
    depth, radius = (RIM, 14) if ROOM in (side, end) else (BAND, 40)
    color = {ROOM: "ceramic", SEA: "navy_light"}
    drawing.shape(rect(0, 0, 400, 400, radius), color[side], 3, ink=0)
    if side != end:
        drawing.save()
        drawing.clip(polygon((-4, -4), (400, -4), (400, 400)))
        drawing.shape(rect(0, 0, 400, 400, radius), color[end], 3, ink=0)
        drawing.restore()
    drawing.shape(rect(depth, depth, 400, 400, max(radius - depth, 4)), "navy", 2, ink=4)
    drawing.ink(rect(1, 1, 400, 400, radius), INK + 2)


def bend(drawing):
    """The large round corner of the hull, over a whole tile."""
    drawing.shape(rect(0, 0, 600, 600, TILE), "navy_light", 2.6, ink=0)
    drawing.shape(rect(BAND, BAND, 600, 600, TILE - BAND), "navy", 2, ink=4)
    drawing.shape(rect(54, 54, 600, 600, TILE - 54), "navy", 2.8, ink=3)
    drawing.ink(rect(1, 1, 600, 600, TILE), INK + 2)


def inner_corner(drawing, past):
    """Structure on all sides. Only the tile past the corner may be open."""
    if past == JOINED:
        return
    color, depth = ("ceramic", RIM) if past == ROOM else ("navy_light", BAND)
    drawing.shape(rect(-MARGIN, -MARGIN, depth, depth), color, 3, ink=4)
    drawing.ink(rect(-MARGIN, -MARGIN, 1, 1), INK + 2)


def lamp(drawing):
    """A lamp on a level face, which stands out of it a little."""
    drawing.shape(chamfered(10, -8, TILE - 10, RIM + 5, 9, "abcd"), "#3A3C3D", 5)
    drawing.shape(rect(18, -3, TILE - 18, RIM - 1, 5), "amber", 5.6, ink=3)
    tube = rect(25, 2, TILE - 25, RIM - 6, 6)
    drawing.shape(tube, "ivory", 5.4, ink=3)
    drawing.light(tube, "#F5A93F", halo=13, blur=2)


def sea_clamp(drawing):
    """The part of a clamp that stands out of the hull."""
    drawing.shape(polygon((12, TILE), (12, 6), (26, -11), (TILE - 26, -11), (TILE - 12, 6), (TILE - 12, TILE)), "navy", 5,
                  slope=((0, 0), (0, 60), 5, 6))
    drawing.shape(polygon((29, -8), (TILE - 29, -8), (TILE - 20, 16), (20, 16)), "navy_light", 6, ink=3)


def column_of(drawing, column, variant, is_first):
    """Draws one of the shapes that HullTileSet.Piece picks."""
    core(drawing)
    if column < 3:
        inner_corner(drawing, column)
    elif column < 5:
        straight(drawing, column - 2, variant, is_first[0])
    elif column < 7:
        swap(drawing)
        straight(drawing, column - 4, variant, is_first[1])
    elif column < 11:
        outer_corner(drawing, 1 + (column - 7) // 2, 1 + (column - 7) % 2)


def draw_pieces():
    columns = 14
    drawing = Drawing(columns * CELL, 4 * VARIANTS * CELL)
    for corner in range(4):
        for variant in range(VARIANTS):
            for column in range(columns):
                drawing.save()
                drawing.translate(column * CELL, (corner * VARIANTS + variant) * CELL)
                drawing.clip(rect(0, 0, CELL, CELL))
                drawing.translate(MARGIN - corner % 2 * QUARTER, MARGIN - corner // 2 * QUARTER)
                mirror(drawing, corner)
                if column < 11:
                    # The sea cuts into the shape, so nothing may be drawn past an open face.
                    column_of(drawing, column, variant, (corner % 2 == 0, corner < 2))
                elif column == 11:
                    bend(drawing)
                elif column == 12:
                    drawing.concat(-1, 0, TILE, 0, 1, 0, 0, 0, 1)
                    bend(drawing)
                elif column == 13:
                    drawing.concat(1, 0, 0, 0, -1, TILE, 0, 0, 1)
                    bend(drawing)
                drawing.restore()
    write(drawing, "world/hull/pieces", glow=True)


def ring(near, far):
    """The part of a room's frame that crosses its corner, between two depths behind the face."""
    def edge(depth):
        bend_at = CORNER_CUT - depth * 0.414
        end = QUARTER + TRIM_REACH
        return [(end, -depth), (bend_at, -depth), (-depth, bend_at), (-depth, end)]
    return polygon(*edge(far), *reversed(edge(near)))


def room_corner(drawing):
    """The cut corner of a room. It reaches over the hull around it, to turn its frame."""
    reach = CORNER_CUT - GROOVE * 0.414
    drawing.shape(polygon((reach, -GROOVE), (-GROOVE, reach), (-GROOVE, -GROOVE)), "navy_dark", 2, ink=0,
                  fade=((12, 12), (-22, -22), "navy"))
    drawing.clip(polygon((-60, -60), (QUARTER, -60), (QUARTER, QUARTER), (-60, QUARTER)))
    drawing.shape(ring(RIM, GROOVE), "graphite", 0.6, ink=0)
    drawing.shape(ring(0, RIM), "ceramic", 3, ink=4)


def half(drawing, part):
    """A part that is as wide as a tile comes from two quarters, which each draw their half."""
    drawing.clip(rect(-TRIM_REACH, -TRIM_REACH, QUARTER, QUARTER))
    part(drawing)


TRIM = [
    room_corner,
    lambda d: half(d, lamp),
    lambda d: (swap(d), half(d, lamp)),
    lambda d: half(d, lambda d: (d.clip(rect(-60, -60, TILE, 17)), sea_clamp(d))),
    lambda d: (swap(d), half(d, lambda d: (d.clip(rect(-60, -60, TILE, 17)), sea_clamp(d)))),
]


def draw_trim():
    """What lies over the pieces and reaches past its own quarter."""
    drawing = Drawing(4 * TRIM_CELL, len(TRIM) * TRIM_CELL)
    for row, part in enumerate(TRIM):
        for corner in range(4):
            drawing.save()
            drawing.translate(corner * TRIM_CELL, row * TRIM_CELL)
            drawing.clip(rect(0, 0, TRIM_CELL, TRIM_CELL))
            drawing.translate(TRIM_REACH - corner % 2 * QUARTER, TRIM_REACH - corner // 2 * QUARTER)
            mirror(drawing, corner)
            part(drawing)
            drawing.restore()
    write(drawing, "world/hull/trim", glow=True)


if __name__ == "__main__":
    draw_pieces()
    draw_trim()
