"""Draws the parts of the supports under the base. FoundationView.cs puts them together, so both must
agree on where each part is on the sheet.
"""

from kit import Drawing, chamfered, polygon, rect, write

WIDTH = 1800


def bracket(d):
    """Holds the hull. 256 by 96."""
    d.shape(polygon((34, 2), (222, 2), (222, 46), (192, 78), (64, 78), (34, 46)), "#33424F", 2, ink=5)
    d.shape(chamfered(56, 4, 200, 88, 10, "cd"), "#7F8788", 4, ink=5)
    d.shape(rect(80, 26, 176, 62, 5), "#4C565C", 2.8, ink=4)
    for x in (10, 222):
        d.shape(chamfered(x, 2, x + 24, 26, 8, "cd"), "#4C565C", 3)


def column(d):
    """A box column with a ladder of plates between two rails. 112 by 128, repeats downward."""
    d.shape(rect(4, -20, 108, 148), "#3A434A", 1.5, ink=5)
    d.shape(rect(36, -20, 78, 148), "#2B3238", 0.8, ink=4)
    for y in (-4, 60, 124):
        d.shape(rect(36, y, 78, y + 12), "#596266", 1.6, ink=3)
    d.shape(rect(14, -20, 40, 148), "#8B9292", 4, ink=4, slope=((14, 0), (40, 0), 3.4, 4.2))
    d.shape(rect(74, -20, 98, 148), "#7A8182", 4, ink=4, slope=((74, 0), (98, 0), 4.2, 3.4))


def collar(d):
    """The moving part that levels the column. 176 by 96."""
    d.shape(rect(22, 30, 154, 110), "#4A5358", 2)
    for x in (34, 64, 94, 124):
        d.shape(rect(x, 34, x + 18, 110), "#6B7477", 3, ink=3)
    d.shape(chamfered(8, 4, 168, 40, 8), "amber", 5, ink=5, slope=((0, 4), (0, 40), 5.5, 4.8))
    d.groove((20, 30), (156, 30), width=3, alpha=0.35)


def footing(d):
    """A cast footing, wider below. 448 by 192. Its lowest part carries on in the skirt."""
    d.shape(polygon((68, 6), (380, 6), (436, 200), (12, 200)), "#6E706E", 2, ink=5,
            slope=((0, 0), (0, 192), 2, 2.8))
    d.shape(polygon((68, 6), (380, 6), (388, 34), (60, 34)), "#A3A5A1", 3, ink=4)
    d.shape(polygon((136, 6), (312, 6), (334, 200), (114, 200)), "#80827F", 3.4, ink=5,
            slope=((0, 0), (0, 192), 3.4, 4.2))
    d.shape(polygon((136, 6), (312, 6), (315, 34), (133, 34)), "#B3B5B0", 4.4, ink=4)
    for points in (((160, 92), (212, 92)), ((240, 138), (300, 138)), ((56, 110), (92, 110)), ((352, 84), (384, 84))):
        d.groove(*points, width=3, alpha=0.4)
    for x in (154, 284):
        d.shape(rect(x, 52, x + 12, 64, 6), "#5A5D5D", 5, ink=3)


def skirt(d):
    """The footing where it reaches down a slope. 448 by 128, repeats downward."""
    d.shape(rect(12, -20, 436, 148), "#5F6160", 2, ink=5)
    d.shape(rect(114, -20, 334, 148), "#6F716E", 3.4, ink=5)
    d.groove((16, 64), (432, 64), width=4, alpha=0.5)


def pile(d):
    """The steel pile below the footing. 96 by 128, repeats downward."""
    d.shape(rect(14, -20, 82, 148), "#3E474D", 2, ink=5, slope=((14, 0), (52, 0), 1, 3))
    d.shape(rect(26, -20, 42, 148), "#5B6569", 3.2, ink=0)
    d.shape(rect(8, 50, 88, 72, 3), "#4F595E", 4, ink=5)


def joint(d):
    """A plate where two braces meet. 96 by 96."""
    d.shape(chamfered(10, 10, 86, 86, 22), "#59636A", 4, ink=5)
    for x in (34, 62):
        for y in (34, 62):
            d.shape(rect(x - 6, y - 6, x + 6, y + 6, 6), "#343C42", 5, ink=3)


def beam(d):
    """A brace, which is cut to length. 1800 by 64."""
    d.shape(rect(-20, 5, WIDTH + 20, 59), "#333B41", 3, ink=5)
    d.shape(rect(-20, 8, WIDTH + 20, 22), "#525C62", 3.8, ink=3)
    for x in range(150, WIDTH, 300):
        d.shape(rect(x, 7, x + 14, 57), "#2A3136", 4, ink=3)


# The heavy parts are drawn smaller than they are and enlarged.
SIZE = 1.25

# Each part with its place on the sheet and its size before it is enlarged.
PARTS = [
    (bracket, 0, 0, 256, 96, SIZE),
    (collar, 320, 0, 176, 96, SIZE),
    (column, 544, 0, 112, 128, SIZE),
    (pile, 688, 0, 96, 128, SIZE),
    (joint, 816, 0, 96, 96, 1),
    (footing, 0, 176, 448, 192, SIZE),
    (skirt, 576, 176, 448, 128, SIZE),
    (beam, 0, 432, 1800, 64, 1),
]


def draw():
    d = Drawing(WIDTH, 496)
    for part, x, y, width, height, size in PARTS:
        d.save()
        d.translate(x, y)
        d.concat(size, 0, 0, 0, size, 0, 0, 0, 1)
        d.clip(rect(0, 0, width, height))
        part(d)
        d.restore()
    write(d, "world/hull/supports", seed=5, wear=1.4)


if __name__ == "__main__":
    draw()
