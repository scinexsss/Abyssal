"""Draws everyone in the colony, their clothes and the diving suit, as layers for the character rig.

Name one or more people or outfits to draw only those:

    python art/blender/characters.py mara diving_suit

People are about five heads tall and stand turned toward the right, with their limbs hanging
straight down. Every layer is a picture of the same canvas, CANVAS, so layers lie exactly on top of each
other, and every body has its joints at the places in JOINTS. That lets everyone wear every outfit and
use every movement. CharacterRig.tscn has its joints at the same places. A layer can be painted over or
replaced by one from an artist as long as it keeps to them.
"""

import math
import sys
from dataclasses import dataclass
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import bpy
import numpy as np
from mathutils.bvhtree import BVHTree
from PIL import Image, ImageDraw

import illustrate
import studio
from human import SEGMENTS, Human, assets
from illustrate import step
from studio import Matrix, Vector, box, cylinder, loft

# Left, bottom, right and top in meters, from the ground between the feet.
CANVAS = (-0.5, -0.0625, 0.5, 1.9375)
# The part of the canvas with the face, drawn once for each expression.
FACE = (-0.125, 1.34375, 0.25, 1.71875)
FACE_COLUMNS = 4

# How far people turn from the viewer toward the right.
TURN = math.radians(42)

# Joints of the left side in meters, for someone who faces the viewer.
JOINTS = {
    "hip": (0.088, 0, 0.82), "knee": (0.094, -0.012, 0.44), "ankle": (0.098, 0.01, 0.085),
    "shoulder": (0.150, 0, 1.235), "elbow": (0.180, 0.012, 0.99), "wrist": (0.186, -0.02, 0.765),
    "fingertip": (0.178, -0.05, 0.58), "neck": (0, 0, 1.315), "head": (0, -0.03, 1.475),
}

ARM = ("upper_arm", "lower_arm", "hand")
LEG = ("upper_leg", "lower_leg", "foot")


# --- People --------------------------------------------------------------------------------------

@dataclass
class Person:
    """A body, a face and hair. `shape` lists targets of the base body, see human.Human."""

    shape: dict
    skin: str
    hair: str
    hair_color: tuple
    brows: str = "eyebrow001"
    eyes: str = "brown"
    bulk: float = 1.1
    head: float = 1.40
    beard: bool = False


@dataclass
class Outfit:
    """Clothes, fitted to the body of `wearer`. `cloth` gives the colors of their materials by name,
    and `part` says which of them a place on the clothes' texture belongs to."""

    wearer: str
    clothes: str
    shoes: str
    cloth: dict
    part: callable
    shoe_color: tuple = (0.25, 0.20, 0.165)
    gear: callable = None
    skirted: tuple = ()
    # How much thicker than work clothes, in meters, and the color of gloves that belong to it.
    padding: float = 0.0
    gloves: tuple = None


MALE = "macrodetails/universal-male-young"
FEMALE = "macrodetails/universal-female-young"

PEOPLE = {
    "player": Person(
        {"macrodetails/caucasian-male-young": 0.65, "macrodetails/asian-male-young": 0.35,
         f"{MALE}-averagemuscle-averageweight": 0.5, f"{MALE}-maxmuscle-averageweight": 0.5},
        "young_caucasian_male", "short04", (0.20, 0.155, 0.13), eyes="darkbrown"),
    "mara": Person(
        {"macrodetails/african-female-young": 0.7, "macrodetails/caucasian-female-young": 0.3,
         f"{FEMALE}-averagemuscle-averageweight": 0.5, f"{FEMALE}-maxmuscle-averageweight": 0.5},
        "young_african_female", "rehmanpolanski_hair_bun_brown", (0.145, 0.115, 0.115), "eyebrow009", "darkbrown", 1.08),
    "tomas": Person(
        {"macrodetails/caucasian-male-young": 0.6, "macrodetails/caucasian-male-old": 0.4,
         f"{MALE}-maxmuscle-averageweight": 0.5, f"{MALE}-averagemuscle-maxweight": 0.5},
        "middleage_caucasian_male", "short01", (0.31, 0.215, 0.15), "eyebrow006", "deepblue", 1.14, beard=True),
}


# --- Expressions ---------------------------------------------------------------------------------

def _both(name, amount):
    return {f"{name.format(side)}": amount for side in ("left", "right")}


CLOSED = _both("eye-{}-closure", 1.0)

# Shapes of the face for each FaceExpression of the game, in its order. They stay small on purpose.
EXPRESSIONS = {
    "calm": {},
    "happy": {"mouth-corner-puller": 0.55, **_both("eye-{}-slit", 0.3)},
    "focused": {**_both("eyebrows-{}-down", 0.7), **_both("eye-{}-slit", 0.3), "mouth-compression": 0.5},
    "tired": {**_both("eye-{}-closure", 0.45), **_both("eyebrows-{}-inner-up", 0.5), "mouth-depression": 0.4},
    "stressed": {**_both("eyebrows-{}-inner-up", 0.7), **_both("eyebrows-{}-down", 0.4), **_both("eye-{}-opened-up", 0.5),
                 "mouth-retraction": 0.6, "mouth-parling": 0.4},
    "sad": {**_both("eyebrows-{}-inner-up", 1.0), **_both("eye-{}-closure", 0.2), "mouth-depression": 0.8},
    "surprised": {**_both("eyebrows-{}-up", 0.9), **_both("eye-{}-opened-up", 0.9), "mouth-open": 0.45},
    "asleep": CLOSED,
}


# --- Bodies --------------------------------------------------------------------------------------

def _along(start, end, to_start, to_end, thickness):
    """Moves a limb from one pair of joints to another and sets how thick it is."""
    before, after = end - start, to_end - to_start
    longer = np.linalg.norm(after) / np.linalg.norm(before)
    before, after = before / np.linalg.norm(before), after / np.linalg.norm(after)
    x, y, z = np.cross(before, after)
    cross = np.array([[0, -z, y], [z, 0, -x], [-y, x, 0]])
    turn = np.eye(3) + cross + cross @ cross / (1 + before @ after)
    move = turn @ (thickness * np.eye(3) + (longer - thickness) * np.outer(before, before))
    return _about(move, start, to_start)


def _about(move, point, to):
    return np.c_[move, np.asarray(to) - move @ point]


def _pose(human, person, turn=TURN):
    """The matrices that bring a body's joints to JOINTS and turn it to the right."""
    moves = {}
    place = {name: np.array(at, float) for name, at in JOINTS.items()}
    at = human.joint
    hips = (at("upperleg01.L____head") + at("upperleg01.R____head")) / 2
    neck, head = at("neck01____head"), at("head____head")
    tall = (place["neck"][2] - place["hip"][2]) / (neck[2] - hips[2])
    wide = place["shoulder"][0] / at("upperarm01.L____head")[0]
    moves["torso"] = _about(np.diag((wide, person.bulk, tall)), hips, (0, 0, place["hip"][2]))
    tall = (place["head"][2] - place["neck"][2]) / (head[2] - neck[2])
    moves["neck"] = _about(np.diag((1.18, 1.18, tall)), neck, place["neck"])
    moves["head"] = _about(np.eye(3) * person.head, head, place["head"])
    for side, mirror in (("L", 1), ("R", -1)):
        here = {name: where * (mirror, 1, 1) for name, where in place.items()}
        for part, bone, lower, start, end, thickness in (
            ("upper_arm", "upperarm01", "lowerarm01", "shoulder", "elbow", person.bulk * 0.96),
            ("lower_arm", "lowerarm01", "wrist", "elbow", "wrist", person.bulk * 1.05),
            ("upper_leg", "upperleg01", "lowerleg01", "hip", "knee", person.bulk),
            ("lower_leg", "lowerleg01", "foot", "knee", "ankle", person.bulk * 1.06),
        ):
            moves[f"{part}.{side}"] = _along(
                at(f"{bone}.{side}____head"), at(f"{lower}.{side}____head"), here[start], here[end], thickness)
        wrist, knuckle = at(f"wrist.{side}____head"), at(f"finger3-1.{side}____head")
        down = here["fingertip"] - here["wrist"]
        down *= 1.12 * np.linalg.norm(knuckle - wrist) / np.linalg.norm(down)
        moves[f"hand.{side}"] = _along(wrist, knuckle, here["wrist"], here["wrist"] + down, 1.14)
        moves[f"foot.{side}"] = _about(np.eye(3) * 1.12, at(f"foot.{side}____head"), here["ankle"])
    turn = np.array(Matrix.Rotation(turn, 3, "Z"))
    return np.einsum("ij,sjk->sik", turn, np.array([moves[name] for name in SEGMENTS]))


def across(x, y):
    """Where a point of someone who faces the viewer is from left to right once they are turned."""
    return x * math.cos(TURN) - y * math.sin(TURN)


class Drawing:
    """One scene with its materials, drawn layer by layer."""

    def __init__(self):
        studio.reset()
        illustrate.reset()
        self._tints = {}
        self._hard = {}

    def surface(self, tint=None, contrast=0.5, picture=None, folds=None, cut=False, strength=0.75, seen=True, face=False, one_sided=False):
        number = illustrate.FACE + sum(n >= illustrate.FACE for n in self._tints) if face else len(self._tints) + 1
        self._tints[number] = (tint, contrast)
        textures = assets() / "textures"
        return illustrate.surface(
            number, tint or (1, 1, 1), picture and textures / picture, folds and textures / folds,
            textures / picture if cut else None, strength, "seen" if seen else None, one_sided)

    def add(self, piece, surfaces, seen=None, choose=None, smooth=1):
        """Adds a piece of a body. `seen` says for each point how much it belongs to the layer."""
        if seen is not None:
            kept = seen[piece.faces].max(1) > 0
            if not kept.any():
                return None
            seen = seen[np.unique(piece.faces[kept])]
            piece = piece.only(kept)
            choose = None if choose is None else choose[kept]
        mesh = bpy.data.meshes.new("Piece")
        mesh.from_pydata(piece.points.tolist(), [], [tuple(map(int, face)) for face in piece.faces])
        corners = np.concatenate([np.asarray(seam) for seam in piece.seams])
        mesh.uv_layers.new().data.foreach_set("uv", piece.uvs[corners].astype(np.float32).ravel())
        for surface in surfaces:
            mesh.materials.append(surface)
        mesh.polygons.foreach_set("use_smooth", np.ones(len(mesh.polygons), bool))
        if choose is not None:
            mesh.polygons.foreach_set("material_index", choose)
        shown = mesh.attributes.new("seen", "FLOAT", "POINT")
        shown.data.foreach_set("value", np.ones(len(piece.points)) if seen is None else seen)
        thing = bpy.data.objects.new("Piece", mesh)
        bpy.context.collection.objects.link(thing)
        if smooth:
            smoothing = thing.modifiers.new("Smooth", "SUBSURF")
            smoothing.levels = smoothing.render_levels = smooth
        return thing

    def equip(self, model):
        """Adds what `model` builds with the helpers of studio, for someone who faces the viewer."""
        before = set(bpy.data.objects)
        model()
        bpy.context.view_layer.update()
        for thing in set(bpy.data.objects) - before:
            thing.matrix_world = Matrix.Rotation(TURN, 4, "Z") @ thing.matrix_world
            for slot in thing.material_slots:
                name = slot.material.name
                if name not in self._hard:
                    self._hard[name] = self.surface(EQUIPMENT[name], 0, seen=False, one_sided=True)
                slot.material = self._hard[name]

    def clear(self):
        """Removes the models and keeps the surfaces."""
        for thing in [thing for thing in bpy.context.scene.objects if thing.type in ("MESH", "CURVE")]:
            bpy.data.objects.remove(thing)

    def draw(self, area=CANVAS):
        return illustrate.render(area, illustrate.PIXELS_PER_METER, self._tints)


def _seen(share, least):
    """Where a layer ends: a surface is cut where this falls below one half."""
    return np.clip(0.5 * share / least, 0, 1)


def _limb(piece, parts, side):
    return piece.share(*(f"{part}.{side}" for part in parts))


def _height_fade(drawn, low, high):
    """Goes from 0 at height `low` to 1 at height `high`, for each row of a drawing."""
    rows = drawn["alpha"].shape[0]
    heights = CANVAS[3] - (np.arange(rows) + 0.5) / rows * (CANVAS[3] - CANVAS[1])
    return step(low, high, heights)[:, None]


def _layers(drawing, pieces):
    """Draws the torso, arms and legs of pieces given as (piece, surfaces, chosen surfaces).

    Each layer runs on a little past its joint and fades out there, over the same cloth of the layer
    below it. That is what hides where the limbs are attached.
    """
    shoulder, hip = JOINTS["shoulder"][2], JOINTS["hip"][2]
    arms = [_limb(piece, ARM, "L") + _limb(piece, ARM, "R") for piece, _, _ in pieces]
    legs = [_limb(piece, LEG, "L") + _limb(piece, LEG, "R") for piece, _, _ in pieces]
    # The torso keeps the top of the sleeves, which the arms then fade out over.
    shares = {"torso": [np.maximum(_seen(1 - arm, 0.12), piece.points[:, 2] > shoulder - 0.075) * (leg < 0.97)
                        for (piece, _, _), arm, leg in zip(pieces, arms, legs)]}
    for name, side in (("near", "R"), ("far", "L")):
        shares[f"{name}_arm"] = [_seen(_limb(piece, ARM, side), 0.3) for piece, _, _ in pieces]
        shares[f"{name}_leg"] = [_seen(_limb(piece, LEG, side), 0.12) for piece, _, _ in pieces]
    for layer, seen in shares.items():
        for (piece, surfaces, chosen), part in zip(pieces, seen):
            drawing.add(piece, surfaces, part, chosen)
        drawn = drawing.draw()
        drawing.clear()
        if layer == "torso":
            fade = _height_fade(drawn, hip - 0.13, hip - 0.05)
        elif "arm" in layer:
            fade = 1 - _height_fade(drawn, shoulder - 0.05, shoulder + 0.02)
        else:
            fade = 1 - _height_fade(drawn, hip + 0.06, hip + 0.12)
        yield layer, drawn, fade


# --- Equipment -----------------------------------------------------------------------------------

# Colors of the surfaces of studio when they are drawn on people.
EQUIPMENT = {
    "hull": (0.20, 0.225, 0.235), "steel": (0.40, 0.42, 0.42), "dark": (0.135, 0.145, 0.15),
    "brass": (0.50, 0.40, 0.245), "rubber": (0.125, 0.13, 0.135),
    "leather": (0.335, 0.25, 0.175), "warm": (1.0, 0.86, 0.62),
}


class Wearer:
    """The outside of a dressed body that faces the viewer, to fit equipment to."""

    def __init__(self, piece):
        kept = piece.share("torso")[piece.faces].min(1) > 0.4
        self._tree = BVHTree.FromPolygons(piece.points.tolist(), piece.faces[kept].tolist())

    def at(self, around, height):
        """The surface in one direction, where 0 is the front and 90 the person's left, and which way it faces."""
        out = Vector((math.sin(math.radians(around)), -math.cos(math.radians(around)), 0))
        place, _, _, _ = self._tree.ray_cast(out + Vector((0, 0, height)), -out)
        return place, out

    def strap(self, path, width, surface, lift=0.008, closed=False):
        """A flat strap along (direction, height) points."""
        spots = [self.at(around, height) for around, height in path]
        places = [place + out * lift for place, out in spots]
        # It is pulled tight over the folds under it.
        for _ in range(2):
            before, after = (places[-1], places[0]) if closed else (places[0], places[-1])
            padded = [before, *places, after]
            places = [(a + 2 * b + c) / 4 for a, b, c in zip(padded, padded[1:], padded[2:])]
        vertices, faces = [], []
        for i, (place, (_, out)) in enumerate(zip(places, spots)):
            ahead = places[(i + 1) % len(places) if closed else min(i + 1, len(places) - 1)]
            behind = places[i - 1 if closed or i else 0]
            side = (ahead - behind).cross(out).normalized() * width / 2
            vertices += [place - side, place + side, place - side - out * lift * 2, place + side - out * lift * 2]
        for i in range(len(places) if closed else len(places) - 1):
            a, b = 4 * i, 4 * ((i + 1) % len(places))
            faces += [(a, a + 1, b + 1, b), (a, b, b + 2, a + 2), (a + 1, a + 3, b + 3, b + 1)]
        mesh = bpy.data.meshes.new("Strap")
        mesh.from_pydata(vertices, [], faces)
        thing = bpy.data.objects.new("Strap", mesh)
        bpy.context.collection.objects.link(thing)
        return studio.finish(thing, surface)

    def belt(self, height, width, surface, lift=0.01):
        return self.strap([(around, height) for around in range(0, 360, 12)], width, surface, lift, closed=True)

    def mount(self, around, height, model, lift=0.0):
        """Builds something at the origin that faces the viewer, and puts it on the surface."""
        before = set(bpy.data.objects)
        model()
        bpy.context.view_layer.update()
        place, out = self.at(around, height)
        move = Matrix.Translation(place + out * lift) @ Matrix.Rotation(math.radians(around), 4, "Z")
        for thing in set(bpy.data.objects) - before:
            thing.matrix_world = move @ thing.matrix_world


def pouch(width=0.09, height=0.11, deep=0.045, surface="leather"):
    def model():
        box(-width / 2, -height / 2, width / 2, height / 2, -deep, 0.01, surface, 0.012)
        box(-width / 2 - 0.004, height * 0.12, width / 2 + 0.004, height / 2 + 0.006, -deep - 0.008, 0.01, surface, 0.008)
        box(-0.010, 0.0, 0.010, height * 0.2, -deep - 0.014, 0, "brass", 0.003)
    return model


def radio():
    box(-0.030, -0.045, 0.030, 0.045, -0.034, 0.01, "dark", 0.008)
    box(-0.020, 0.008, 0.020, 0.030, -0.039, 0, "steel", 0.002)
    cylinder(0.018, 0.085, 0.006, 0.09, depth=-0.015, surface="dark", bevel=0.001)


def wrench():
    box(-0.011, -0.15, 0.011, 0.03, -0.024, -0.010, "steel", 0.003)
    box(-0.026, 0.02, 0.026, 0.055, -0.026, -0.008, "steel", 0.006)


def satchel(wearer):
    """A bag at the hip on a strap across the chest, and a radio."""
    wearer.strap([(around, 0.93 + 0.0033 * (around + 70)) for around in range(-70, 46, 8)], 0.032, "leather", 0.012)
    wearer.mount(-64, 0.865, pouch(0.15, 0.13, 0.05), 0.02)
    wearer.mount(-16, 1.165, radio, 0.006)


def tool_belt(wearer):
    wearer.belt(0.885, 0.045, "leather", 0.014)
    wearer.mount(-62, 0.845, pouch(0.085, 0.115), 0.012)
    wearer.mount(12, 0.855, pouch(0.07, 0.085, 0.035), 0.012)
    wearer.mount(-25, 0.84, wrench, 0.016)


def chest_rig(wearer):
    wearer.mount(-32, 1.175, radio)
    wearer.belt(0.885, 0.04, "leather", 0.012)
    wearer.mount(-58, 0.84, pouch(0.08, 0.12), 0.012)
    wearer.mount(30, 0.865, pouch(0.06, 0.07, 0.035), 0.012)


# --- Diving suit -----------------------------------------------------------------------------------

# Middle and half sizes of the helmet's shell, in meters, and its window in angles from straight ahead.
HELMET = (0, 0.008, 1.585)
SHELL = (0.162, 0.180, 0.190)
WINDOW = (math.radians(64), math.radians(39))


def _shell(around, outward, grow=1.0):
    """A point of the helmet `outward` from straight ahead, in the direction `around`."""
    forward, aside = math.cos(outward), math.sin(outward)
    way = np.array((aside * math.cos(around), -forward, aside * math.sin(around)))
    # Between a ball and a can, which is stronger than it is pretty.
    reach = (abs(way[0] / SHELL[0]) ** 2.5 + abs(way[1] / SHELL[1]) ** 2.5 + abs(way[2] / SHELL[2]) ** 2.5) ** (-1 / 2.5)
    return Vector(np.array(HELMET) + way * reach * grow)


def _window_edge(around):
    wide, high = WINDOW
    return (abs(math.cos(around) / wide) ** 3.2 + abs(math.sin(around) / high) ** 3.2) ** (-1 / 3.2)


def _dome(first, last, surface, grow=1.0, rings=24, sides=72):
    """Part of the shell, between two angles from straight ahead that may depend on the direction."""
    turns = [2 * math.pi * i / sides for i in range(sides)]
    vertices = [_shell(turn, first(turn) + (last - first(turn)) * ring / rings, grow) for ring in range(rings + 1) for turn in turns]
    faces = [(r * sides + i, (r + 1) * sides + i, (r + 1) * sides + (i + 1) % sides, r * sides + (i + 1) % sides)
             for r in range(rings) for i in range(sides)]
    mesh = bpy.data.meshes.new("Dome")
    mesh.from_pydata(vertices, [], faces)
    mesh.polygons.foreach_set("use_smooth", np.ones(len(faces), bool))
    thing = bpy.data.objects.new("Dome", mesh)
    bpy.context.collection.objects.link(thing)
    return studio.finish(thing, surface)


def _hose(points, radius, surface="rubber"):
    """A smooth round hose or rim through points in space."""
    curve = bpy.data.curves.new("Hose", "CURVE")
    curve.dimensions, curve.bevel_depth, curve.bevel_resolution = "3D", radius, 4
    line = curve.splines.new("NURBS")
    line.points.add(len(points) - 1)
    for point, place in zip(line.points, points):
        point.co = (*place, 1)
    line.use_endpoint_u, line.order_u = True, 3
    thing = bpy.data.objects.new("Hose", curve)
    bpy.context.collection.objects.link(thing)
    curve.materials.append(studio.material(surface))
    return thing


def helmet():
    """A clamped metal shell with one thick window, a lamp, a side port and an air valve."""
    _dome(_window_edge, math.pi, "steel")
    turns = [2 * math.pi * i / 72 for i in range(73)]
    _hose([_shell(turn, _window_edge(turn) + 0.02, 1.01) for turn in turns], 0.017, "brass")
    for turn in turns[3:72:9]:
        place = _shell(turn, _window_edge(turn) + 0.02, 1.07)
        studio.bolt(place.x, place.z, place.y, 0.009)
    # Only what the viewer can see: the other side would show through the window.
    _hose([_shell(math.radians(a), math.radians(98), 1.012) for a in range(90, 201, 10)], 0.009, "hull")
    cylinder(-0.162, 1.575, 0.046, 0.03, "X", 0.045, "hull", 0.006)
    cylinder(-0.176, 1.575, 0.031, 0.02, "X", 0.045, "brass", 0.004)
    box(-0.137, 1.737, -0.075, 1.790, -0.12, -0.01, "hull", 0.012)
    cylinder(0, 1.411, 0.140, 0.045, surface="brass", depth=0.01)
    cylinder(0, 1.387, 0.152, 0.02, surface="hull", depth=0.01)


def helmet_lamp():
    cylinder(-0.106, 1.763, 0.021, 0.012, studio.FRONT, -0.124, "warm", 0.002)


def helmet_back():
    """The dark inside of the shell, which shows around the head."""
    _dome(lambda turn: 0.0, math.radians(100), "dark", 0.97)


def diving_gear(wearer):
    """Bottles on the back, a chest plate that carries the helmet, a harness and a weight belt."""
    for side in (-1, 1):
        cylinder(side * 0.078, 1.10, 0.068, 0.40, depth=0.225, surface="steel", bevel=0.03)
        cylinder(side * 0.078, 1.325, 0.022, 0.06, depth=0.235, surface="brass", bevel=0.004)
    box(-0.14, 0.96, 0.14, 1.0, 0.15, 0.31, "hull", 0.008)
    box(-0.14, 1.17, 0.14, 1.205, 0.15, 0.31, "hull", 0.008)
    _hose([(-0.078, 0.235, 1.35), (-0.13, 0.22, 1.40), (-0.185, 0.14, 1.45), (-0.19, 0.06, 1.545)], 0.014)
    loft([(1.235, 0, 0.165, 0.150), (1.27, 0, 0.160, 0.155), (1.32, 0, 0.138, 0.140), (1.395, 0, 0.128, 0.130)], "steel")
    for side in (-1, 1):
        wearer.strap([(side * around, height) for around, height in
                      ((40, 1.30), (36, 1.26), (32, 1.21), (30, 1.15), (31, 1.08), (34, 1.0), (38, 0.94))], 0.036, "leather", 0.012)
    wearer.belt(1.075, 0.034, "leather", 0.012)
    wearer.belt(0.905, 0.052, "rubber", 0.014)
    for around in (-95, -68, -14, 14, 68):
        wearer.mount(around, 0.90, lambda: box(-0.036, -0.036, 0.036, 0.036, -0.034, 0.01, "hull", 0.009), 0.014)
    wearer.mount(0, 1.085, lambda: box(-0.03, -0.026, 0.03, 0.026, -0.026, 0.01, "brass", 0.005), 0.012)

    def gauge():
        cylinder(0, 0, 0.036, 0.03, studio.FRONT, -0.012, "brass", 0.005)
        cylinder(0, 0, 0.027, 0.01, studio.FRONT, -0.028, "dark", 0.001)
    wearer.mount(-33, 1.19, gauge, 0.014)
    _hose([wearer.at(a, z)[0] + wearer.at(a, z)[1] * 0.02 for a, z in ((-36, 1.15), (-42, 1.05), (-58, 0.99), (-80, 1.0))], 0.009)


# --- Outfits -------------------------------------------------------------------------------------

def field_jacket_part(u, v):
    if v > 0.55 and u < 0.6:
        return "trousers"
    shirt = (0.55 < u < 0.7 and v < 0.32) or (u > 0.82 and 0.24 < v < 0.56) or (v < 0.22 and u < 0.2)
    return "shirt" if shirt or (0.6 < u < 0.8 and 0.55 < v < 0.65) else "jacket"


def work_shirt_part(u, v):
    return "trousers" if 0.33 < u < 0.73 else "belt" if v < 0.32 and u < 0.32 else "shirt"


def overalls_part(u, v):
    return "shirt" if u > 0.32 and v < 0.34 else "overalls"


OUTFITS = {
    "field_jacket": Outfit(
        "player", "male_casualsuit05", "shoes04",
        {"jacket": ((0.29, 0.385, 0.395), 0.3), "shirt": ((0.70, 0.52, 0.34), 0.1), "trousers": ((0.325, 0.36, 0.415), 0.15)},
        field_jacket_part, gear=satchel, skirted=("jacket", "shirt")),
    "overalls": Outfit(
        "mara", "male_worksuit01", "shoes04",
        {"overalls": ((0.30, 0.385, 0.465), 0.3), "shirt": ((0.60, 0.37, 0.28), 0.12)},
        overalls_part, gear=tool_belt, skirted=("shirt",)),
    "work_shirt": Outfit(
        "tomas", "male_casualsuit01", "shoes04",
        {"shirt": ((0.50, 0.485, 0.395), 0.25), "belt": ((0.20, 0.15, 0.11), 0.4), "trousers": ((0.30, 0.285, 0.285), 0.15)},
        work_shirt_part, gear=chest_rig, skirted=("shirt", "belt")),
    "diving_suit": Outfit(
        "player", "male_casualsuit01", "shoes04",
        {"canvas": ((0.51, 0.455, 0.355), 0.0)}, lambda u, v: "canvas", (0.17, 0.17, 0.17),
        gear=diving_gear, padding=0.02, gloves=(0.19, 0.19, 0.185)),
}


# --- Layers --------------------------------------------------------------------------------------

def face_surfaces(drawing, person):
    brow = tuple(c * 0.8 for c in person.hair_color)
    skin = f"skin_{person.skin}.jpg"
    return (drawing.surface(None, 0.5, skin, face=True),
            drawing.surface(tuple(c * 1.05 for c in person.hair_color), 0.5, skin, face=True),
            drawing.surface(None, 0, f"eyes_{person.eyes}.png", cut=True, seen=False, face=True),
            drawing.surface(brow, 0.2, f"eyebrows_{person.brows}.png", cut=True, seen=False, face=True),
            drawing.surface((0.10, 0.07, 0.06), 0, "eyelashes_eyelashes01.png", cut=True, seen=False, face=True))


def add_head(drawing, person, surfaces, human, moves):
    skin, beard, *others = surfaces
    head = human.body().posed(moves)
    drawing.add(head, [skin, beard], _seen(head.share("head"), 0.22), _bearded(human) if person.beard else None)
    for worn, surface in zip(("eyes_high-poly", f"eyebrows_{person.brows}", "eyelashes_eyelashes01"), others):
        drawing.add(human.wear(worn).posed(moves), [surface], smooth=0)


def _bearded(human):
    """Marks the faces of the skin on the jaw, the chin and around the mouth, as 1."""
    mouth, eyes = human.joint("oris05____head"), human.joint("eye.L____head")
    body = human.body()
    x, y, z = np.array([body.points[face].mean(0) for face in body.faces]).T
    tall = eyes[2] - mouth[2]
    back = y - mouth[1]
    below = z < mouth[2] + 0.10 * tall + back * 0.24
    lips = (np.abs(x) < 0.45 * tall) & (np.abs(z - mouth[2] + 0.07 * tall) < 0.15 * tall)
    return (below & ~lips & (back < 2.2 * tall) & (body.share("head")[body.faces].mean(1) > 0.5)).astype(int)


def draw_person(name):
    person = PEOPLE[name]
    human = Human(person.shape)
    moves = _pose(human, person)
    folder = f"characters/people/{name}"
    drawing = Drawing()
    skin = [drawing.surface(None, 0.5, f"skin_{person.skin}_bare.jpg")]
    body = human.body().posed(moves)
    for layer, drawn, fade in _layers(drawing, [(body, skin, None)]):
        if "leg" not in layer:
            # Bare arms end lower than sleeves, or the skin would show through where a sleeve fades out.
            bare = 1 - _height_fade(drawn, 1.13, 1.19) if "arm" in layer else _height_fade(drawn, 1.06, 1.11)
            illustrate.save(folder, {"torso": "neck"}.get(layer, layer), drawn, bare)

    surfaces = face_surfaces(drawing, person)
    frames = []
    for closed in (False, True):
        for shape in EXPRESSIONS.values():
            units = {f"expression/units/caucasian/{unit}": amount for unit, amount in {**shape, **(CLOSED if closed else {})}.items()}
            shown = Human({**person.shape, **units})
            add_head(drawing, person, surfaces, shown, moves)
            if not frames:
                whole = drawing.draw()
                # The jaw runs on into the neck of the layer below without a line.
                illustrate.save(folder, "head", whole, edge=_height_fade(whole, 1.47, 1.52))
            frames.append(illustrate.finish(drawing.draw(FACE), edge=0))
            drawing.clear()
    illustrate.save_sheet(folder, "face", frames, FACE_COLUMNS)

    hair = drawing.surface(person.hair_color, 0.4, f"hair_{person.hair}.png", cut=True, seen=False)
    # The head hides the hair behind it.
    head = human.body().posed(moves)
    drawing.add(head, [illustrate.holdout()], _seen(head.share("head", "neck"), 0.5))
    drawing.add(human.wear(f"hair_{person.hair}").posed(moves).swelled(0.006), [hair])
    illustrate.save(folder, "hair", illustrate.smoothed(drawing.draw(), 0.0028))


def draw_outfit(name):
    outfit = OUTFITS[name]
    person = PEOPLE[outfit.wearer]
    human = Human(person.shape)
    drawing = Drawing()
    names = list(outfit.cloth)
    clothes = human.wear(f"outfit_{outfit.clothes}")
    middles = np.array([clothes.uvs[seam].mean(0) for seam in clothes.seams])
    chosen = np.array([names.index(outfit.part(u, 1 - v)) for u, v in middles])
    if "trousers" in names:
        # Patches and seams of the legs have places of their own on the texture.
        below = np.array([clothes.points[face, 2].mean() for face in clothes.faces]) < human.joint("upperleg01.L____head")[2] - 0.2
        chosen[below] = names.index("trousers")
    hanging = np.unique(clothes.faces[np.isin(chosen, [names.index(part) for part in outfit.skirted])])
    for side in "LR":
        for part in LEG:
            leg = SEGMENTS.index(f"{part}.{side}")
            clothes.weights[hanging, SEGMENTS.index("torso")] += clothes.weights[hanging, leg]
            clothes.weights[hanging, leg] = 0
    cloth = [drawing.surface(*outfit.cloth[part], f"outfit_{outfit.clothes}.jpg", f"outfit_{outfit.clothes}_normal.jpg")
             for part in names]
    leather = [drawing.surface(outfit.shoe_color, 0.5, f"outfit_{outfit.shoes}.jpg", f"outfit_{outfit.shoes}_normal.jpg")]
    moves = _pose(human, person)
    shoes = human.wear(f"shoes_{outfit.shoes}").posed(moves)
    # Their socks reach up inside the trousers and would show through thin ones.
    shoes = shoes.only(shoes.points[shoes.faces, 2].max(1) < JOINTS["ankle"][2] + 0.06)
    pieces = [(clothes.posed(moves).swelled(outfit.padding), cloth, chosen),
              (shoes.swelled(outfit.padding * 0.7), leather, None)]
    if outfit.gloves:
        hands = human.body()
        hands = hands.only(hands.share("hand.L", "hand.R")[hands.faces].min(1) > 0.1)
        pieces.append((hands.posed(moves).swelled(0.009), [drawing.surface(outfit.gloves)], None))
    for layer, drawn, fade in _layers(drawing, pieces):
        illustrate.save(f"characters/outfits/{name}", layer, drawn, fade)

    facing = clothes.posed(_pose(human, person, turn=0)).swelled(outfit.padding)
    drawing.add(pieces[0][0], [illustrate.holdout()], _seen(clothes.share("torso"), 0.5))
    drawing.equip(lambda: outfit.gear(Wearer(facing)))
    illustrate.save(f"characters/outfits/{name}", "gear", drawing.draw())


def draw_helmet():
    """The helmet of the diving suit, in layers behind and in front of the head, and the light of its lamp."""
    drawing = Drawing()
    for layer, models in (("helmet_back", [helmet_back]), ("helmet", [helmet, helmet_lamp]), ("helmet_glow", [helmet_lamp])):
        for model in models:
            drawing.equip(model)
        drawn = drawing.draw()
        drawing.clear()
        if layer == "helmet":
            _glaze(drawn)
        illustrate.save("characters/outfits/diving_suit", layer, drawn)


def _glaze(drawn):
    """Paints glass in the window: a little of the sea's color, and two slanted reflections."""
    rows, columns = drawn["alpha"].shape
    edge = [_shell(turn, _window_edge(turn)) for turn in np.linspace(0, 2 * math.pi, 73)]
    scale = columns / (CANVAS[2] - CANVAS[0])
    outline = [((across(p.x, p.y) - CANVAS[0]) * scale, (CANVAS[3] - p.z) * scale) for p in edge]
    window = Image.new("L", (columns, rows))
    ImageDraw.Draw(window).polygon(outline, fill=1)
    glass = np.asarray(window) * (1 - drawn["alpha"])
    down, right = np.mgrid[:rows, :columns] / scale
    slant = (right - 0.45 * (HELMET[2] - CANVAS[3] + down) - 0.5) % 1
    shine = ((slant > 0.045) & (slant < 0.085)) | ((slant > 0.10) & (slant < 0.113))
    clear = glass * np.where(shine, 0.22, 0.07)
    drawn["color"] = np.where(glass[..., None] > 0, np.where(shine[..., None], (0.75, 0.88, 0.90), (0.20, 0.42, 0.46)), drawn["color"])
    drawn["alpha"] = drawn["alpha"] + clear


if __name__ == "__main__":
    for wanted in sys.argv[1:] or [*PEOPLE, *OUTFITS, "helmet"]:
        if wanted in PEOPLE:
            draw_person(wanted)
        elif wanted in OUTFITS:
            draw_outfit(wanted)
        else:
            draw_helmet()
