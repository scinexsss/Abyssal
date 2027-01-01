"""Draws the equipment that decorates the outside of the base, each on a canvas of its size in tiles.

Run it with the names of decorations to draw only those. The hull is in front of the side that holds it.
"""

import math
import sys

import skia

from kit import Drawing, chamfered, circle, line, pipe_path, polygon, rect, thick, write

STEEL, STEEL_LIGHT, STEEL_DARK = "#4E5B65", "#7B868B", "#333D46"


def new(width, height):
    return Drawing(width * 128, height * 128)


def finish(d, name, seed):
    write(d, f"base/decorations/{name}", seed=seed, wear=1.4)


def foot(d, x0, x1, bottom, color=STEEL_DARK):
    """A plate that a roof piece is bolted down with."""
    d.shape(chamfered(x0, bottom - 22, x1, bottom + 20, 10, "ab"), color, 2, ink=5)


def ring(d, x0, y0, x1, y1, color="amber", height=5):
    d.shape(rect(x0, y0, x1, y1, 3), color, height, ink=4)


def dish_antenna():
    d = new(4, 3)
    foot(d, 130, 400, 384)
    d.shape(polygon((180, 366), (220, 296), (312, 296), (352, 366)), "navy", 2, ink=5)
    d.shape(rect(206, 322, 326, 340, 3), "navy_dark", 1.4, ink=3)
    d.shape(polygon((236, 300), (246, 214), (292, 214), (300, 300)), STEEL, 3, ink=5)
    ring(d, 228, 280, 306, 298)

    # The bowl is turned toward the surface, so it is an ellipse that leans back.
    d.save()
    turn = math.radians(-38)
    c, s = math.cos(turn), math.sin(turn)
    d.concat(c, -s, 262, s, c, 168, 0, 0, 1)
    d.shape(rect(-34, 8, 34, 64, 10), STEEL_DARK, 2, ink=5)
    bowl = skia.Path()
    bowl.moveTo(-150, -22)
    bowl.cubicTo(-120, 60, 120, 60, 150, -22)
    bowl.close()
    d.shape(bowl, STEEL, 3, ink=5)
    face = skia.Path().addOval(skia.Rect(-152, -56, 152, 14))
    d.shape(face, "#8C9596", 4, ink=5)
    d.shape(skia.Path().addOval(skia.Rect(-134, -48, 134, 6)), "#656F74", 2.4, ink=3)
    d.shape(skia.Path().addOval(skia.Rect(-70, -32, 70, -6)), "#566066", 2, ink=0)
    for x in (-96, 0, 96):
        d.groove((0, -20), (x, -46 if x == 0 else -38), width=2.5, alpha=0.4)
    for x in (-112, 112):
        d.shape(thick(line((x, -26), (0, -118)), 8), STEEL_LIGHT, 5, ink=4)
    d.shape(rect(-16, -140, 16, -104, 5), STEEL_DARK, 6, ink=4)
    ring(d, -12, -152, 12, -138)
    d.restore()
    finish(d, "dish_antenna", 91)


def antenna_mast():
    d = new(1, 4)
    foot(d, 20, 108, 512)
    d.shape(rect(44, 200, 84, 500), STEEL_DARK, 2, ink=5)
    d.shape(rect(54, 200, 66, 500), STEEL, 3, ink=0)
    for y in (250, 340, 430):
        d.shape(rect(36, y, 92, y + 18, 3), STEEL_LIGHT, 4, ink=4)
    d.shape(rect(52, 84, 76, 204), STEEL, 2.4, ink=5)
    d.shape(rect(61, 10, 67, 90), STEEL_LIGHT, 2, ink=4)
    ring(d, 46, 190, 82, 206)
    ring(d, 48, 78, 80, 92)
    for y, x0, x1 in ((120, 18, 110), (156, 28, 100)):
        d.shape(rect(x0, y, x1, y + 9, 2), STEEL_LIGHT, 3.4, ink=4)
        for x in (x0, x1 - 8):
            d.shape(rect(x, y - 14, x + 8, y + 20, 2), STEEL, 4, ink=4)
    d.shape(rect(80, 296, 116, 356, 5), "navy", 4, ink=5)
    d.shape(rect(88, 308, 108, 322, 2), "navy_dark", 3, ink=3)
    d.ink(pipe_path([(98, 356), (98, 470), (84, 486)], 14), 6)
    finish(d, "antenna_mast", 92)


def roof_unit():
    d = new(3, 2)
    foot(d, 14, 370, 256)
    d.shape(chamfered(26, 92, 306, 246, 26, "a"), "navy", 2, ink=6)
    d.shape(polygon((52, 92), (306, 92), (306, 118), (28, 118)), "navy_light", 3.4, ink=4)
    for x in (48, 178):
        d.shape(rect(x, 136, x + 108, 226, 5), "graphite", 1.4, ink=4)
        for y in range(146, 220, 14):
            d.shape(rect(x + 9, y, x + 99, y + 7, 2), STEEL, 2.6, ink=0)
    d.shape(rect(302, 128, 362, 246, 5), "#7B868B", 3, ink=5)
    d.shape(rect(314, 142, 350, 186, 4), STEEL_DARK, 2, ink=4)
    ring(d, 314, 204, 350, 216)
    d.shape(rect(112, 62, 196, 96, 4), STEEL, 1.6, ink=5)
    d.shape(rect(102, 48, 206, 68, 5), STEEL_LIGHT, 3, ink=5)
    d.shape(thick(pipe_path([(332, 132), (332, 74), (262, 74), (262, 98)], 20), 16), STEEL, 3, ink=5)
    finish(d, "roof_unit", 93)


def tank(d, x0, y0, x1, y1, color):
    """A tank on its side."""
    middle = (y0 + y1) / 2
    d.shape(rect(x0, y0, x1, y1, 40), color, 3, ink=6, slope=((0, y0), (0, y1), 2, 4))
    d.shape(rect(x0 + 34, y0 + 14, x1 - 34, y0 + 24, 4), "#98A1A2", 3.4, ink=0, alpha=0.5)
    for x in (x0 + 44, x1 - 64):
        d.shape(rect(x, y0 - 4, x + 20, y1 + 4, 3), STEEL_DARK, 5, ink=4)
    d.shape(rect((x0 + x1) / 2 - 20, middle - 13, (x0 + x1) / 2 + 20, middle + 13, 3), STEEL_DARK, 4.4, ink=3)


def tank_rack():
    d = new(4, 2)
    foot(d, 20, 492, 256)
    for x in (60, 236, 412):
        d.shape(rect(x, 170, x + 34, 246), STEEL_DARK, 1.4, ink=5)
    tank(d, 26, 92, 250, 206, "#7B868B")
    tank(d, 262, 92, 486, 206, "#5E6B75")
    ring(d, 346, 88, 372, 210, height=5.4)
    d.shape(rect(18, 198, 494, 218, 3), STEEL, 4.6, ink=5)
    d.shape(thick(pipe_path([(138, 94), (138, 52), (374, 52), (374, 94)], 22), 14), "amber", 3, ink=5)
    for x in (138, 374):
        d.shape(rect(x - 15, 78, x + 15, 92, 2), STEEL_LIGHT, 4.5, ink=4)
    d.shape(circle(256, 52, 17), STEEL_DARK, 5, ink=5)
    finish(d, "tank_rack", 94)


def vent_stack():
    d = new(2, 2)
    foot(d, 14, 242, 256)
    for x, top in ((34, 74), (142, 118)):
        d.shape(rect(x + 8, top, x + 72, 244), STEEL, 2, ink=5, slope=((x + 8, 0), (x + 40, 0), 1.2, 2.8))
        d.shape(chamfered(x - 6, top - 30, x + 86, top + 12, 14, "ab"), "navy_light", 4, ink=5)
        d.shape(rect(x + 4, top + 16, x + 76, top + 34, 2), "graphite", 1, ink=4)
        ring(d, x + 2, 210, x + 78, 226)
    d.shape(thick(pipe_path([(106, 176), (124, 176), (124, 190), (150, 190)], 6), 12), STEEL_LIGHT, 3, ink=4)
    finish(d, "vent_stack", 95)


def sensor_dome():
    d = new(4, 1)
    foot(d, 10, 502, 128)
    d.shape(polygon((58, 112), (112, 46), (164, 26), (348, 26), (400, 46), (454, 112)), "navy", 3, ink=6)
    d.shape(polygon((120, 48), (168, 30), (344, 30), (392, 48)), "navy_light", 4, ink=4)
    for x in (150, 226, 302):
        d.shape(chamfered(x, 62, x + 58, 92, 8), "#1A3440", 2, ink=4)
        d.groove((x + 12, 84), (x + 26, 70), width=3, alpha=0.3)
    for x in (92, 402):
        ring(d, x, 88, x + 20, 102)
    d.shape(rect(246, 2, 254, 30), STEEL_LIGHT, 2, ink=4)
    finish(d, "sensor_dome", 96)


def wall_pipes():
    d = new(1, 5)
    for x, width, color, top in ((98, 24, STEEL, 34), (54, 20, "amber", 92)):
        path = pipe_path([(150, top), (x, top), (x, 640 - top), (150, 640 - top)], 30)
        d.shape(thick(path, width), color, 3, ink=5)
        d.shape(thick(path, width * 0.4), color, 3.7, ink=0)
    for y in (170, 310, 450):
        d.shape(rect(36, y, 140, y + 20, 3), STEEL_LIGHT, 5, ink=5)
    d.shape(rect(34, 360, 84, 420, 5), STEEL_DARK, 5, ink=5)
    d.shape(circle(59, 390, 15), "ceramic_dark", 6, ink=4)
    finish(d, "wall_pipes", 97)


def wall_box():
    d = new(1, 2)
    d.shape(rect(-20, 34, 24, 64), STEEL_DARK, 1.4, ink=5)
    d.shape(rect(-20, 172, 24, 202), STEEL_DARK, 1.4, ink=5)
    d.shape(chamfered(8, 22, 92, 214, 14, "bc"), "#6C777D", 3, ink=6)
    d.shape(rect(22, 42, 78, 118, 4), STEEL_DARK, 2.2, ink=4)
    for y in (56, 74, 92):
        d.shape(rect(32, y, 68, y + 7, 2), "black", 1.4, ink=0)
    ring(d, 24, 136, 76, 152)
    d.shape(rect(40, 168, 60, 196, 3), STEEL_LIGHT, 4.4, ink=4)
    d.ink(pipe_path([(70, 212), (70, 244), (-10, 244)], 18), 8)
    finish(d, "wall_box", 98)


def under_pipes():
    d = new(4, 1)
    for depth, width, color, inset in ((66, 24, STEEL, 30), (30, 16, "amber", 76)):
        path = pipe_path([(inset, -10), (inset, depth), (512 - inset, depth), (512 - inset, -10)], 26)
        d.shape(thick(path, width), color, 3, ink=5)
        d.shape(thick(path, width * 0.4), color, 3.7, ink=0)
    for x in (150, 340):
        d.shape(rect(x, -10, x + 22, 88, 3), STEEL_LIGHT, 5, ink=5)
    d.shape(rect(226, 48, 286, 86, 5), STEEL_DARK, 5, ink=5)
    finish(d, "under_pipes", 99)


def railing():
    d = new(3, 1)
    for x in (14, 184, 354):
        d.shape(rect(x, 22, x + 16, 140), "amber", 3, ink=5)
        d.shape(rect(x - 6, 112, x + 22, 132, 2), STEEL_DARK, 4, ink=4)
    d.shape(rect(18, 66, 366, 78), "amber", 2.4, ink=5)
    d.shape(rect(4, 12, 380, 28, 7), "amber", 4, ink=5)
    finish(d, "railing", 100)


DECORATIONS = [dish_antenna, antenna_mast, roof_unit, tank_rack, vent_stack, sensor_dome, wall_pipes, wall_box, under_pipes, railing]

if __name__ == "__main__":
    wanted = sys.argv[1:]
    for decoration in DECORATIONS:
        if not wanted or decoration.__name__ in wanted:
            decoration()
