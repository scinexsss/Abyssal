"""Draws the panels behind the base's rooms.

The sheet is twelve tiles wide and three high: the row under a ceiling, a row that can repeat, and the
row above a floor, with a margin around it all. It repeats sideways. HullTileSet.cs reads it, so both
must agree on this layout. The wall stays dim and plain, so that people and machines stand out.
"""

from kit import Drawing, chamfered, pipe_path, rect, thick, write

TILE, MARGIN = 128, 16
COLUMNS = 12
WIDTH, HEIGHT = COLUMNS * TILE, 3 * TILE
TOP, LOW = 52, 296


def pillar(d, x):
    """A rib of the hull, deeper than the panels."""
    d.shape(rect(x - 26, -MARGIN, x + 26, HEIGHT + MARGIN), "#33363A", 1.2, ink=4)
    d.shape(rect(x - 15, -MARGIN, x + 15, HEIGHT + MARGIN), "#3D4247", 1.9, ink=3)


def plate(d, x0, y0, x1, y1, color="panel", cut=10, height=1.5):
    d.shape(chamfered(x0 + 5, y0 + 5, x1 - 5, y1 - 5, cut), color, height, ink=3)


def vent(d, x0, y0, x1, y1):
    d.shape(rect(x0, y0, x1, y1, 5), "panel_dark", 2.2, ink=3)
    for y in range(int(y0) + 11, int(y1) - 6, 13):
        d.shape(rect(x0 + 10, y, x1 - 10, y + 5, 2), "black", 1, ink=0)


def locker(d, x0, x1):
    """A cupboard built into the wall, over the height of the panels."""
    d.shape(rect(x0, 74, x1, 368, 5), "#52575E", 1.9, ink=4)
    d.shape(rect(x0 + 11, 86, x1 - 11, 356, 4), "#5A6168", 1.4, ink=3)
    for y in range(104, 150, 14):
        d.shape(rect(x0 + 26, y, x1 - 26, y + 5, 2), "black", 0.8, ink=0)
    d.shape(rect(x1 - 30, 212, x1 - 22, 244, 3), "ceramic_dark", 2.6, ink=3)


def conduit(d, points, width=11, color="#4E535A"):
    path = pipe_path(points, 18)
    d.shade(thick(path, width + 12), 0.35, blur=5)
    d.shape(thick(path, width), color, 2.8, ink=4)
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        x, y = (x0 + x1) / 2, (y0 + y1) / 2
        across = (9, 5) if x0 == x1 else (5, 9)
        d.shape(rect(x - across[0], y - across[1], x + across[0], y + across[1], 2), "#60666F", 3.2, ink=3)


def socket(d, x, y):
    d.shape(rect(x - 17, y - 21, x + 17, y + 21, 4), "#6F7680", 2.2, ink=3)
    d.shape(rect(x - 8, y - 12, x + 8, y + 2, 2), "graphite", 1.5, ink=0)


def draw():
    d = Drawing(WIDTH + 2 * MARGIN, HEIGHT + 2 * MARGIN)
    d.translate(MARGIN, MARGIN)
    for shift in (-WIDTH, 0, WIDTH):
        d.save()
        d.translate(shift, 0)
        d.clip(rect(0 if shift >= 0 else WIDTH - MARGIN, -MARGIN, WIDTH if shift <= 0 else MARGIN, HEIGHT + MARGIN))
        bays(d)
        d.restore()
    write(d, "world/hull/walls", seed=11, wear=1.3)


def bays(d):
    d.shape(rect(-MARGIN, -MARGIN, WIDTH + MARGIN, HEIGHT + MARGIN), "#2A2D31", 0.4, ink=0)

    # A service duct runs under the whole ceiling, and a kick plate above the whole floor.
    d.shape(rect(-MARGIN, 8, WIDTH + MARGIN, 42), "#3A3E43", 1.4, ink=4)
    for x in range(64, WIDTH, 192):
        d.groove((x, 12), (x, 38), alpha=0.6)
    d.shape(rect(-MARGIN, 352, WIDTH + MARGIN, HEIGHT + MARGIN), "#34383C", 1.2, ink=4)

    # First bay: two wide panels, the lower one with a recess.
    plate(d, 26, TOP, 230, 220)
    plate(d, 230, TOP, 358, 220, "#5A6068")
    plate(d, 26, 220, 358, 350, "#4E535A")
    d.shape(rect(60, 252, 200, 316, 5), "#43484D", 0.8, ink=3)
    d.groove((68, 262), (192, 262), alpha=0.35)
    vent(d, 262, 92, 330, 140)
    socket(d, 298, 282)

    # Second bay: a cupboard, and a tall panel crossed by a conduit.
    locker(d, 412, 502)
    plate(d, 508, TOP, 742, 196, "#5F666E")
    plate(d, 508, 196, 742, 350, "#4C5157")
    d.shape(rect(560, 84, 690, 108, 4), "#6D747E", 2.2, ink=3)
    d.groove((572, 96), (678, 96), alpha=0.5)
    conduit(d, [(532, 42), (532, 168), (532, 352)])

    # Third bay: a plain bay with a recess at hand height, kept quiet for machines in front of it.
    plate(d, 794, TOP, 1126, 176)
    d.groove((960, 60), (960, 168), alpha=0.5)
    plate(d, 794, 176, 940, 350, "#4C5157")
    plate(d, 940, 176, 1126, 350, "#535960")
    vent(d, 826, 236, 908, 300)
    socket(d, 1078, 224)
    conduit(d, [(820, 42), (820, 78), (1100, 78), (1100, 42)], 10)

    # Fourth bay: stacked panels beside a cable run.
    plate(d, 1178, TOP, 1370, 176, "#5A6068")
    plate(d, 1178, 176, 1370, 350)
    plate(d, 1370, TOP, WIDTH - 26, 350, "#474C52")
    d.shape(rect(1206, 206, 1342, 318, 6), "#585E65", 1, ink=3)
    d.groove((1274, 210), (1274, 314), alpha=0.5)
    for x in (1404, 1426, 1448, 1474):
        d.shape(rect(x - 6, 42, x + 6, 352), "#373B3F" if x % 4 else "#6E5A3C", 2.2, ink=3)
    for y in (110, 290):
        d.shape(rect(1390, y, 1490, y + 15, 3), "#6A717B", 3, ink=3)

    for x in (0, 384, 768, 1152, WIDTH):
        pillar(d, x)

    # The ceiling keeps the light off the top of the wall.
    d.shade(rect(-60, -60, WIDTH + 60, 6), 0.7, blur=16)
    d.shade(rect(-60, HEIGHT - 4, WIDTH + 60, HEIGHT + 60), 0.55, blur=12)


if __name__ == "__main__":
    draw()
