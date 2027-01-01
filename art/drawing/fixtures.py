"""Draws machines and furniture, each on a canvas of its size in tiles.

Run it with the names of fixtures to draw only those. Lights, flames and turning parts are pictures of
their own, which the fixture's scene places and the game switches on.
"""

import math
import sys

import numpy as np
import skia
from PIL import Image

from kit import (GAME, INK, PIXELS_PER_METER, Drawing, chamfered, circle, line, pipe_path, polygon, rect, save, thick, write)

FOLDER = "base/fixtures"


def new(width, height):
    """A canvas in tiles."""
    return Drawing(width * 128, height * 128)


def finish(drawing, name, seed=1, glow=False):
    write(drawing, f"{FOLDER}/{name}", seed=seed, glow=glow)


def write_light(drawing, name):
    """Saves only what gives light."""
    save(drawing.finish()[2], GAME / FOLDER / f"{name}.png")


def bolts(d, *points, color="ceramic_dark", height=5):
    for x, y in points:
        d.shape(circle(x, y, 5), color, height, ink=3)


def hazard(d, x0, y0, x1, y1, step=26):
    """A warning strip, amber with slanted dark bars."""
    d.shape(rect(x0, y0, x1, y1, 3), "amber", 5, ink=4)
    d.save()
    d.clip(rect(x0 + 3, y0 + 3, x1 - 3, y1 - 3))
    tall = y1 - y0
    for x in range(int(x0), int(x1) + step, step):
        d.shape(polygon((x, y1), (x + tall * 0.7, y0), (x + tall * 0.7 + step * 0.45, y0), (x + step * 0.45, y1)),
                "graphite", 5, ink=0)
    d.restore()


def pipe(d, points, width=18, color="amber", bend=24, height=3):
    """A round pipe with flanges at its ends."""
    path = pipe_path(points, bend)
    d.shape(thick(path, width), color, height, ink=INK)
    d.shape(thick(path, width * 0.45), color, height + 0.7, ink=0)
    for (x, y), (nx, ny) in ((points[0], points[1]), (points[-1], points[-2])):
        across = width * 0.5 + 6
        upright = x == nx
        sign = (ny > y) - (ny < y) if upright else (nx > x) - (nx < x)
        box = rect(x - across, min(y, y + sign * 12), x + across, max(y, y + sign * 12), 2) if upright \
            else rect(min(x, x + sign * 12), y - across, max(x, x + sign * 12), y + across, 2)
        d.shape(box, color, height + 1.2, ink=4)


def screen(d, x0, y0, x1, y1, rows=3, graph=False):
    """A cyan display, whose light is on the glow picture."""
    d.shape(rect(x0, y0, x1, y1, 5), "graphite", 3, ink=4)
    glass = rect(x0 + 6, y0 + 6, x1 - 6, y1 - 6, 2)
    d.shape(glass, "#16343A", 2.4, ink=0)
    d.light(glass, "#1F5A62", core=None, halo=8)
    wide, tall = x1 - x0 - 24, y1 - y0 - 24
    if graph:
        points = [(x0 + 12 + wide * i / 6, y0 + 12 + tall * v) for i, v in enumerate((.8, .5, .62, .2, .45, .3, .1))]
        d.light(thick(line(*points), 5), "#8FE6EC", core=None, halo=4)
        return
    for i in range(rows):
        y = y0 + 12 + tall * i / max(rows - 1, 1) - 3
        d.light(rect(x0 + 12, y, x0 + 12 + wide * (1, 0.6, 0.8, 0.5)[i % 4], y + 6, 2), "#8FE6EC", core=None, halo=3)


def ladder():
    d = new(1, 1)
    for x in (22, 88):
        d.shape(rect(x + 2, -20, x + 16, 148), "graphite", 1, ink=0)
    for y in (18, 82):
        d.shape(rect(30, y, 98, y + 14, 3), "amber", 2.6, ink=5)
        d.shape(rect(44, y + 3, 84, y + 6), "#AE905A", 3, ink=0)
    for x in (20, 90):
        d.shape(rect(x, -20, x + 18, 148), "amber", 4, ink=5, slope=((x, 0), (x + 18, 0), 3.7, 4.2))
    for x in (29, 99):
        d.shape(rect(x - 12, 48, x + 12, 66, 2), "#664A1D", 4.8, ink=4)
    finish(d, "ladder", 21)


def observation_window():
    d = new(3, 2)
    d.shape(rect(-9, -9, 393, 265), "#2B2D30", 0.4, ink=0)
    outer = chamfered(8, 8, 376, 248, 56)
    opening = chamfered(58, 54, 326, 202, 38)
    d.shape(outer, "#3B3E41", 2)
    d.shape(chamfered(24, 22, 360, 234, 50), "#55585A", 3, ink=4)
    d.shape(chamfered(38, 36, 346, 220, 46), "#7A7D7C", 5, ink=5)
    d.shape(chamfered(50, 47, 334, 209, 41), "graphite", 3, ink=4)
    for x in (88, 192, 296):
        bolts(d, (x, 29), (x, 227), color="#5B5E5F")
    for y in (92, 164):
        bolts(d, (31, y), (353, y), color="#5B5E5F")

    # The glass is left open, so that the real ocean shows through it, and only catches some light.
    picture, relief, _ = d.finish(23)
    cut = Drawing(d.width, d.height)
    cut.shape(opening, "ivory", 1, ink=0)
    hole = cut.finish(wear=0)[0][..., 3]
    shine = Drawing(d.width, d.height)
    shine.clip(opening)
    for x, width in ((110, 44), (168, 12), (262, 22)):
        shine.shape(polygon((x + 60, 40), (x + 60 + width, 40), (x - 40 + width, 220), (x - 40, 220)), "#739197", 1, ink=0, alpha=0.10)
    glass = shine.finish(wear=0)[0]
    glass[..., 3] = glass[..., 3] * hole
    picture = picture * (1 - hole[..., None]) + glass * hole[..., None]
    relief[..., :2] = relief[..., :2] * (1 - hole[..., None]) + 0.5 * hole[..., None]
    edge = Drawing(d.width, d.height)
    edge.ink(opening, 6)
    rim = edge.finish(wear=0)[0]
    alpha = rim[..., 3:]
    picture[..., :3] = picture[..., :3] * (1 - alpha) + rim[..., :3] * alpha
    picture[..., 3:] = picture[..., 3:] + alpha * (1 - picture[..., 3:])
    save(picture, GAME / FOLDER / "observation_window.png")
    save(relief, GAME / FOLDER / "observation_window_relief.png")


def hatch():
    """A sliding door seen along the wall it closes. The frame stays when the door is open."""
    frame = new(1, 2)
    frame.shape(rect(10, -10, 118, 266), "#2C3136", 0.8, ink=0)
    for x in (4, 100):
        frame.shape(rect(x, -10, x + 24, 266), "#5D6164", 2, ink=5)
    frame.shape(rect(-4, -8, 132, 20), "amber", 4, ink=5)
    hazard(frame, -4, 236, 132, 260)
    finish(frame, "hatch_frame", 31)

    door = new(1, 2)
    door.shape(rect(34, -8, 94, 240, 4), "#4A5359", 3, ink=5, slope=((34, 0), (94, 0), 3, 3.6))
    door.shape(rect(44, 22, 84, 112, 5), "#606A70", 4, ink=4)
    door.shape(rect(44, 128, 84, 214, 5), "#606A70", 4, ink=4)
    door.shape(rect(54, 40, 74, 82, 9), "#1B3A44", 3, ink=4)
    door.shape(rect(56, 146, 72, 184, 4), "amber", 5.4, ink=4)
    door.shape(rect(34, 218, 94, 238), "graphite", 3.8, ink=4)
    finish(door, "hatch", 32)


def bed():
    d = new(3, 1)
    d.shape(rect(18, 72, 366, 126), "#26292C", 0.6, ink=0)
    for x0, x1 in ((34, 138), (142, 246), (250, 352)):
        d.shape(rect(x0, 88, x1, 122, 3), "#6A6E6F", 2, ink=4)
        d.shape(rect((x0 + x1) / 2 - 18, 99, (x0 + x1) / 2 + 18, 106, 3), "graphite", 3, ink=0)
    d.shape(rect(24, 58, 358, 80, 8), "#A19E96", 2.4, ink=5)
    blanket = skia.Path()
    blanket.moveTo(128, 52)
    blanket.cubicTo(180, 46, 260, 54, 300, 49)
    blanket.cubicTo(330, 47, 346, 52, 352, 58)
    blanket.lineTo(354, 80)
    blanket.lineTo(128, 80)
    blanket.close()
    d.shape(blanket, "#724324", 3.4, ink=5, slope=((0, 48), (0, 80), 4, 2.6))
    d.shape(polygon((128, 51), (162, 48), (164, 80), (128, 80)), "#ACA79D", 4, ink=4)
    d.shape(polygon((226, 50), (246, 51), (246, 80), (226, 80)), "#895A2F", 3.7, ink=3)
    d.groove((186, 54), (192, 74), width=3, alpha=0.3)
    d.groove((292, 54), (286, 74), width=3, alpha=0.3)
    d.shape(rect(30, 36, 104, 62, 12), "#B1ADA4", 3.8, ink=5, slope=((0, 36), (0, 62), 4.6, 3.2))
    d.shape(rect(14, 76, 368, 92, 2), "#797D7C", 4.4, ink=5)
    for x, top in ((8, 10), (356, 36)):
        d.shape(rect(x, top, x + 18, 128, 3), "#797D7C", 5, ink=5)
    d.shape(rect(12, 14, 52, 28, 4), "#4C565C", 5.6, ink=4)
    d.light(rect(28, 23, 48, 28, 2), "#F2B45A", halo=6, blur=1)
    finish(d, "bed", 41, glow=True)


def organic_reactor():
    """A generator: fuel goes in on the left, the fire shows in the middle, and it is run on the right."""
    d = new(4, 3)
    pipe(d, [(92, 250), (34, 250), (34, 20)], 16)
    pipe(d, [(250, 130), (250, 40), (430, 40), (430, 230)], 20, bend=30)
    d.shape(rect(150, 44, 186, 130), "#5E686D", 2)
    d.shape(rect(142, 84, 194, 102, 3), "#676C6C", 3)

    d.shape(rect(44, 340, 404, 384), "#2F373D", 1.5)
    shell = chamfered(56, 112, 392, 366, 58, "ab")
    d.shape(shell, "#4E5B65", 2, ink=5, slope=((0, 112), (0, 366), 1, 3))
    for x0, x1 in ((84, 128), (330, 372)):
        d.shape(chamfered(x0, 106, x1, 372, 22, "a" if x0 < 200 else "b"), "#39444D", 3.6, ink=5)
    d.shape(polygon((140, 112), (318, 112), (326, 168), (132, 168)), "#707677", 4, ink=5, slope=((0, 112), (0, 168), 2.8, 4.2))
    d.shape(rect(132, 168, 326, 366, 3), "#818584", 4.4, ink=5)
    d.groove((134, 290), (324, 290), width=4, alpha=0.7)
    window = chamfered(150, 186, 308, 274, 24)
    d.shape(window, "#6B7376", 5.2, ink=5)
    d.shape(chamfered(160, 195, 298, 265, 20), "#3A2212", 3.4, ink=5)
    d.shape(rect(150, 306, 206, 352, 4), "#59636A", 5, ink=4)
    for y in (316, 328, 340):
        d.shape(rect(158, y, 198, y + 5, 2), "graphite", 4, ink=0)
    bolt = polygon((270, 300), (248, 330), (264, 330), (256, 356), (284, 322), (267, 322), (280, 300))
    d.shape(bolt, "amber", 4.5, ink=3)
    d.shape(rect(56, 222, 104, 286, 5), "#5A6163", 5, ink=5)
    d.shape(rect(66, 232, 94, 276, 3), "#454F55", 4.2, ink=4)
    d.shape(rect(76, 242, 84, 266, 3), "amber", 6, ink=4)

    # The console, with the fan that cools the generator under its screen.
    d.shape(rect(408, 226, 500, 384, 4), "#6E787C", 3, ink=5)
    d.shape(polygon((400, 168), (486, 156), (504, 232), (408, 232)), "#797E7E", 4, ink=5)
    display = polygon((414, 180), (476, 171), (488, 218), (420, 218))
    d.shape(display, "#16343A", 3, ink=4)
    d.light(display, "#1F5A62", core=None, halo=8)
    d.light(thick(line((426, 208), (440, 194), (450, 202), (462, 184), (476, 196)), 5), "#8FE6EC", core=None, halo=4)
    d.shape(circle(454, 310, 42), "#4C565C", 4, ink=5)
    d.shape(circle(454, 310, 33), "black", 1, ink=4)
    for x in (420, 488):
        bolts(d, (x, 244), (x, 372))
    finish(d, "organic_reactor", 51, glow=True)

    fire = new(4, 3)
    inside = chamfered(162, 197, 296, 263, 19)
    fire.light(inside, "#E8862B", core=None, halo=14)
    fire._canvases["glow"].save()
    fire._canvases["glow"].clipPath(inside, doAntiAlias=True)
    for x, width, color in ((174, 26, "#FFC55E"), (212, 34, "#FFE3A0"), (258, 26, "#FFC55E")):
        fire.light(rect(x, 206, x + width, 254, 8), color, core="#FFF4D2", halo=7, blur=6)
    fire._canvases["glow"].restore()
    write_light(fire, "organic_reactor_fire")
    rotor("organic_reactor_rotor", 96, 31)


def rotor(name, size, radius):
    d = Drawing(size, size)
    middle = size / 2
    for i in range(5):
        angle = math.tau * i / 5
        tip = [(middle + math.cos(angle + turn) * radius * reach, middle + math.sin(angle + turn) * radius * reach)
               for turn, reach in ((0, 0.2), (0.1, 0.95), (0.75, 0.95), (0.9, 0.25))]
        d.shape(polygon(*tip), "#676C6C", 2, ink=3)
    d.shape(circle(middle, middle, radius * 0.28), "amber", 3, ink=3)
    finish(d, name, 52)


def medium_battery():
    """A rack of four cells. Each bar of the charge is one of them."""
    d = new(1, 2)
    for x in (34, 74):
        d.shape(rect(x, 14, x + 22, 46, 3), "#4C565C", 2, ink=4)
    pipe(d, [(45, 20), (45, 8), (85, 8), (85, 20)], 8, "#676C6C", 6)
    d.shape(rect(8, 36, 120, 252, 6), "#686E6F", 2, ink=5)
    d.shape(rect(18, 70, 110, 242, 3), "graphite", 1, ink=4)
    d.shape(rect(16, 244, 112, 256), "graphite", 1.5)
    d.shape(rect(26, 47, 62, 61, 3), "#5C666B", 3, ink=3)
    d.shape(circle(87, 54, 8), "black", 3, ink=3)
    lights = new(1, 2)
    for i in range(4):
        y = 76 + i * 41
        d.shape(rect(24, y, 104, y + 36, 4), "#59636A", 3, ink=4)
        d.shape(rect(32, y + 11, 96, y + 25, 3), "#15252A", 2, ink=3)
        lights.light(rect(36, y + 14, 92, y + 22, 2), "#4FD0DB", core="#D8FBFF", halo=5, blur=2)
    finish(d, "medium_battery", 61)
    write_light(lights, "medium_battery_glow")


def glass_tank(d, x0, y0, x1, y1, liquid, level, light=None):
    """A pressure tank with a wide window on what is in it."""
    middle = (x0 + x1) / 2
    d.shape(rect(x0 + 6, y0, x1 - 6, y1, 26), "#696F70", 3, ink=5, slope=((x0, 0), (middle, 0), 1.6, 3.6))
    d.shape(rect(x0, y0 + 30, x1, y0 + 44, 3), "#878B8A", 4.4, ink=4)
    d.shape(rect(x0, y1 - 32, x1, y1 - 18, 3), "#878B8A", 4.4, ink=4)
    d.shape(rect(x0 + 6, y0 + 46, x1 - 6, y1 - 34), "#223A42", 3, ink=5)
    surface = y0 + 46 + (y1 - y0 - 80) * (1 - level)
    inside = rect(x0 + 10, surface, x1 - 10, y1 - 37)
    d.shape(inside, liquid, 3, ink=0)
    d.shape(rect(x0 + 10, surface, x1 - 10, surface + 5), "#8DABAD", 3.2, ink=0)
    for bx, by, size in ((.3, .3, 4), (.62, .45, 6), (.4, .68, 5), (.7, .8, 4)):
        d.shape(circle(x0 + (x1 - x0) * bx, surface + (y1 - 40 - surface) * by, size), "#7DA4A7", 3.3, ink=0)
    d.shape(rect(x0 + 15, y0 + 50, x0 + 22, y1 - 42, 3), "#A4B4B4", 3, ink=0, alpha=0.55)
    if light:
        d.light(inside, light, core=None, halo=10)


def oxygen_synthesizer():
    """Draws sea water into its tank and splits oxygen off it."""
    d = new(2, 2)
    pipe(d, [(66, 58), (66, 26), (232, 26), (232, 110)], 15, "amber", 20)
    d.shape(rect(6, 234, 250, 256), "graphite", 1.5)
    glass_tank(d, 20, 44, 112, 236, "#3A7077", 0.72)
    d.shape(rect(126, 62, 246, 236, 6), "#737879", 3, ink=5)
    d.shape(rect(136, 72, 190, 122, 4), "graphite", 3, ink=4)
    screen(d, 138, 74, 188, 120, 3)
    d.shape(circle(203, 86, 9), "black", 4, ink=3)
    bolts(d, (228, 86), (203, 110), (228, 110), color="#6B7477")
    d.groove((130, 134), (242, 134), width=4)
    d.shape(circle(182, 187, 41), "#5C666B", 4, ink=5)
    d.shape(circle(182, 187, 32), "black", 1, ink=4)
    pipe(d, [(104, 214), (136, 214)], 14, "#5B6264", 4)
    finish(d, "oxygen_synthesizer", 62, glow=True)
    rotor("oxygen_synthesizer_rotor", 64, 28)


def leaf(d, x, y, length, lean, width, color, height):
    tip = (x + lean, y - length)
    path = skia.Path()
    path.moveTo(x - width / 2, y)
    path.cubicTo(x - width * 0.7, y - length * 0.45, x + lean * 0.35 - width * 0.4, y - length * 0.75, *tip)
    path.cubicTo(x + lean * 0.55 + width * 0.5, y - length * 0.7, x + width * 0.8, y - length * 0.4, x + width / 2, y)
    path.close()
    d.shape(path, color, height, ink=4)
    d.groove((x, y - 6), (x + lean * 0.3, y - length * 0.6), width=2, alpha=0.3)


def plants(name, width, height, foot, count, tallest):
    rng = np.random.default_rng(count)
    d = Drawing(width, height)
    order = rng.permutation(count)
    for rank, i in enumerate(order):
        x = width * (0.09 + 0.82 * (i + 0.5) / count)
        length = tallest * (0.62 + 0.38 * rng.random())
        color = ("#35593F", "#466C45", "#587C4C", "#3D6349")[i % 4]
        leaf(d, x, foot, length, (rng.random() - 0.5) * 46, 15 if width > 200 else 12, color, 1 + rank * 0.25)
    finish(d, name, 63)


def medium_plant_pot():
    d = new(2, 2)
    d.shape(polygon((10, 178), (246, 178), (232, 246), (24, 246)), "#686E6F", 2, ink=5)
    d.shape(rect(4, 172, 252, 192, 4), "#878B8A", 4, ink=5)
    d.shape(rect(44, 206, 212, 226, 4), "#5C666B", 3, ink=4)
    for x in (30, 196):
        d.shape(rect(x, 244, x + 30, 256), "graphite", 1)
    finish(d, "medium_plant_pot", 64)
    plants("medium_plant_pot_plants", 256, 256, 184, 15, 158)


def small_plant_pot():
    d = new(1, 1)
    d.shape(polygon((16, 78), (112, 78), (102, 126), (26, 126)), "#686E6F", 2, ink=5)
    d.shape(rect(10, 72, 118, 90, 4), "#878B8A", 4, ink=5)
    d.shape(rect(44, 100, 84, 110, 3), "#5C666B", 3, ink=3)
    finish(d, "small_plant_pot", 65)
    plants("small_plant_pot_plants", 128, 128, 80, 9, 66)


def sofa(name, seats):
    """Cushions between two arms, on a steel base. People sit at half a meter."""
    width = seats * 128
    d = Drawing(width, 256)
    d.shape(rect(14, 226, width - 14, 246), "#4C565C", 1)
    for x in (22, width - 44):
        d.shape(rect(x, 242, x + 22, 256), "graphite", 1)
    edge = 34
    cushions = max(1, round((width - 2 * edge) / 104))
    wide = (width - 2 * edge) / cushions
    for i in range(cushions):
        x = edge + i * wide
        d.shape(rect(x, 122, x + wide, 210, 12), "#6A3D24", 2, ink=5, slope=((0, 122), (0, 210), 2.8, 1.8))
        d.groove((x + 16, 136), (x + wide - 16, 136), width=3, alpha=0.25)
    for i in range(cushions):
        x = edge + i * wide
        d.shape(rect(x, 192, x + wide, 230, 9), "#734328", 3.4, ink=5, slope=((0, 192), (0, 230), 4.2, 2.8))
    for x in (6, width - 42):
        d.shape(rect(x, 164, x + 36, 234, 10), "#5F351D", 4, ink=5, slope=((0, 164), (0, 234), 4.8, 3.4))
    finish(d, name, 66)


def couch():
    sofa("couch", 3)


def armchair():
    sofa("armchair", 2)


def coffee_table():
    d = new(2, 1)
    d.shape(rect(34, 96, 222, 106), "#5C666B", 1.5, ink=4)
    d.shape(rect(66, 84, 128, 96, 2), "#6A3D24", 2, ink=4)
    for x in (22, 212):
        d.shape(rect(x, 76, x + 22, 128), "#6E787C", 2)
    d.shape(rect(8, 62, 248, 80, 5), "#878B8A", 4, ink=5)
    d.shape(pipe_path([(66, 44), (78, 44), (78, 56), (66, 56)], 4), "ceramic", 2, ink=0)
    d.ink(pipe_path([(66, 46), (78, 46), (78, 57), (66, 57)], 5), 4)
    d.shape(rect(46, 38, 68, 63, 3), "#A16632", 3, ink=4)
    d.shape(rect(148, 52, 206, 63, 2), "navy_light", 3, ink=4)
    d.shape(rect(154, 43, 200, 53, 2), "#9E9B93", 3, ink=4)
    finish(d, "coffee_table", 67)


SUIT_LAYERS = ("far_arm", "pack", "far_leg", "near_leg", "helmet_back", "helmet", "torso", "near_arm")
SUIT_PIXELS_PER_METER = 297


def suit_locker():
    """Three open bays, with a suit in each."""
    d = new(3, 2)
    d.shape(rect(6, 6, 378, 252, 6), "#686E6F", 2, ink=5)
    d.shape(rect(12, 236, 372, 256), "graphite", 2.5)
    for i in range(3):
        x = 16 + i * 119
        d.shape(chamfered(x, 24, x + 113, 236, 14, "ab"), "#1E2529", 0.6, ink=5)
        d.shape(rect(x + 30, 12, x + 83, 27, 4), "amber", 4, ink=4)
        d.light(rect(x + 36, 16, x + 77, 23, 3), "#F2A33C", halo=8, blur=2)
    picture, relief, glow = d.finish(68)
    for i in range(3):
        hang_suit(picture, relief, 72 + i * 119)
    for suffix, array in (("", picture), ("_relief", relief), ("_glow", glow)):
        save(array, GAME / FOLDER / f"suit_locker{suffix}.png")


def hang_suit(picture, relief, middle, size=0.84, bottom=18):
    """Puts the diving suit that the characters wear into a bay, without anyone in it."""
    worn = GAME / "characters/outfits/diving_suit"
    for name in SUIT_LAYERS:
        layer = Image.open(worn / f"{name}.png").convert("RGBA")
        small = tuple(round(side * size * PIXELS_PER_METER / SUIT_PIXELS_PER_METER) for side in layer.size)
        left, top = middle - small[0] // 2, picture.shape[0] - small[1] - bottom
        place = (slice(top, top + small[1]), slice(left, left + small[0]))
        color = np.asarray(layer.resize(small, Image.LANCZOS)) / 255
        bumps = np.asarray(Image.open(worn / f"{name}_relief.png").convert("RGBA").resize(small, Image.LANCZOS)) / 255
        alpha = color[..., 3:]
        picture[place] = picture[place] * (1 - alpha) + np.concatenate([color[..., :3], np.ones_like(alpha)], 2) * alpha
        relief[place] = relief[place] * (1 - alpha) + bumps * alpha


def lock_panel():
    d = new(1, 1)
    d.shape(rect(58, 100, 70, 148), "#5C666B", 1)
    d.shape(rect(24, 14, 104, 108, 8), "#797E7E", 3, ink=5)
    screen(d, 34, 24, 94, 64, 3)
    d.shape(rect(36, 76, 62, 98, 3), "amber", 5, ink=4)
    bolts(d, (78, 80), (94, 80), (78, 95), (94, 95), color="#5C666B")
    finish(d, "lock_panel", 69, glow=True)


def oxygen_refill_station():
    """Two tanks and a hose with a suit coupling. It stands outside."""
    d = new(1, 2)
    d.shape(rect(6, 238, 122, 256), "graphite", 1.5)
    hose = pipe_path([(106, 62), (120, 62), (120, 190), (84, 190), (84, 150)], 16)
    for x0, x1, top in ((12, 60, 92), (64, 108, 112)):
        d.shape(rect((x0 + x1) / 2 - 7, top - 30, (x0 + x1) / 2 + 7, top + 12), "#5B6264", 1.5, ink=4)
        d.shape(rect(x0, top, x1, 242, 20), "amber", 3, ink=5, slope=((x0, 0), ((x0 + x1) / 2, 0), 2, 3.6))
        for y in (134, 214):
            d.shape(rect(x0 - 2, y, x1 + 2, y + 12, 2), "#4C565C", 4.4, ink=4)
    d.shape(thick(hose, 9), "#343C42", 5, ink=4)
    d.shape(rect(74, 140, 94, 158, 3), "ceramic", 6, ink=4)
    d.shape(rect(18, 12, 108, 74, 6), "#797E7E", 4, ink=5)
    screen(d, 26, 24, 68, 64, 3)
    d.shape(circle(87, 44, 13), "ivory", 5, ink=4)
    d.groove((87, 44), (93, 36), width=4, alpha=1)
    d.shape(rect(36, 2, 90, 16, 4), "amber", 4, ink=4)
    d.light(rect(42, 5, 84, 12, 3), "#F2A33C", halo=7, blur=2)
    finish(d, "oxygen_refill_station", 70, glow=True)


def floodlight():
    """A lamp on a mast, turned a little down. The scene's beam starts at its glass."""
    d = new(1, 2)
    d.shape(rect(18, 238, 86, 256), "graphite", 1.5)
    d.shape(rect(40, 96, 62, 242), "#4E5B65", 2, ink=5, slope=((40, 0), (52, 0), 1.4, 2.6))
    d.shape(rect(34, 150, 68, 166, 2), "amber", 3.4, ink=4)
    d.ink(pipe_path([(70, 92), (78, 130), (64, 176)], 20), 6)
    turn = 0.349
    d.save()
    c, s = math.cos(turn), math.sin(turn)
    d.concat(c, -s, 64, s, c, 70, 0, 0, 1)
    for x in (-50, -40, -30):
        d.shape(rect(x, -20, x + 8, 20, 2), "#5C666B", 2, ink=4)
    d.shape(polygon((-26, -20), (20, -28), (20, 28), (-26, 20)), "#4E5B65", 3, ink=5)
    d.shape(rect(18, -33, 36, 33, 4), "#676C6C", 4, ink=5)
    glass = rect(34, -24, 44, 24, 4)
    d.shape(glass, "ivory", 4.5, ink=4)
    d.light(glass, "#FFDFA8", halo=12, blur=2)
    d.restore()
    d.shape(polygon((40, 104), (62, 104), (70, 64), (54, 58), (40, 66)), "#39444D", 5, ink=5)
    finish(d, "floodlight", 71, glow=True)


FIXTURES = [
    ladder, observation_window, hatch, bed, organic_reactor, medium_battery, oxygen_synthesizer, medium_plant_pot,
    small_plant_pot, couch, armchair, coffee_table, suit_locker, lock_panel, oxygen_refill_station, floodlight,
]

if __name__ == "__main__":
    wanted = sys.argv[1:]
    for fixture in FIXTURES:
        if not wanted or fixture.__name__ in wanted:
            fixture()
