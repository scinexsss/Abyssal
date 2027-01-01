"""Renders the body parts and faces of everyone in the colony, and the diving suit they share.

Name one or more people, or "suit", to render only those:

    python art/blender/characters.py mara suit

Characters are about three heads tall and face right, turned a little toward the viewer so that both
eyes show. Each part is modeled with the joint it turns on at the origin, and rendered on the canvas
listed in PARTS. CharacterRig.tscn places the parts by the same numbers, so everyone can use every
movement. A part can be painted over as long as its joint stays where it is.
"""

import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

from PIL import Image, ImageDraw, ImageFilter

import studio
from studio import Matrix, ball, bolt, box, cylinder, loft, prism, tube

# Canvas of each part in meters: left, bottom, right, top.
HEAD = (-0.5, -0.25, 0.5, 0.75)
PARTS = {
    "head": HEAD,
    "torso": (-0.5, -0.25, 0.5, 0.75),
    "upper_arm": (-0.25, -0.375, 0.25, 0.125),
    "lower_arm": (-0.25, -0.4375, 0.25, 0.1875),
    "upper_leg": (-0.25, -0.375, 0.25, 0.125),
    "lower_leg": (-0.25, -0.375, 0.4375, 0.125),
}

# How far heads turn from the viewer toward the right.
TURN = math.radians(38)


def turned(model, angle=TURN):
    """Models something that faces the viewer, then turns it to the right about the vertical axis."""
    before = set(studio.bpy.data.objects)
    model()
    studio.bpy.context.view_layer.update()
    for thing in set(studio.bpy.data.objects) - before:
        thing.matrix_world = Matrix.Rotation(angle, 4, "Z") @ thing.matrix_world


def across(x, depth):
    """Where a point of a turned model ends up from left to right."""
    return x * math.cos(TURN) - depth * math.sin(TURN)


# --- Shared pieces -------------------------------------------------------------------------------


def skull(skin, jaw=0.17, cheek=0.215, brow=0.205, chin=0.0):
    """A head with a neck and ears. Wider jaws and longer chins make different people."""
    loft([(-0.10, 0, 0.075, 0.075), (0.0, 0, 0.078, 0.078), (0.08, 0, 0.08, 0.08)], skin)
    loft([(0.0 - chin, 0, jaw * 0.55, 0.11), (0.035 - chin * 0.6, 0, jaw * 0.92, 0.160), (0.12, 0, cheek, 0.190),
          (0.22, 0, cheek * 0.99, 0.198), (0.32, 0, brow, 0.196), (0.41, 0, brow * 0.84, 0.168), (0.46, 0, brow * 0.45, 0.09)], skin)
    for side in (-1, 1):
        ball(side * (cheek + 0.005), 0.20, 0.052, 0.0, skin, (0.55, 0.8, 1.15))


def glove(surface, size=1.0, cuff=None):
    """A big hand with a thumb and three fingers, half closed."""
    if cuff:
        loft([(-0.190, 0, 0.066 * size, 0.07), (-0.165, 0, 0.078 * size, 0.08), (-0.120, 0, 0.082 * size, 0.082), (-0.105, 0, 0.066 * size, 0.07)], cuff)
    ball(0.005, -0.235, 0.074 * size, 0, surface, (0.95, 0.8, 1.0))
    for i, depth in enumerate((-0.05, 0.0, 0.05)):
        ball(0.030, -0.290 - 0.006 * (i == 1), 0.034 * size, depth * size, surface, (0.95, 0.85, 1.35), -0.5)
    ball(0.072 * size, -0.228, 0.030 * size, -0.035, surface, (0.9, 0.9, 1.5), 0.5)


def boot(surface, size=1.0, sole="rubber"):
    """A chunky boot with a thick sole. The ground is 0.30 below the knee."""
    loft([(-0.27, -0.005, 0.098 * size, 0.10), (-0.20, -0.008, 0.098 * size, 0.10), (-0.10, -0.006, 0.100 * size, 0.10), (-0.075, -0.006, 0.104 * size, 0.105)], surface)
    loft([(-0.275, 0.055, 0.150 * size, 0.105), (-0.245, 0.055, 0.156 * size, 0.11), (-0.195, 0.048, 0.130 * size, 0.10), (-0.155, 0.02, 0.085 * size, 0.08)], surface)
    box(-0.108 * size, -0.300, 0.222 * size, -0.262, -0.115, 0.10, sole, 0.014)
    for z in (-0.185, -0.145):
        tube([(0.03, z), (0.098, z - 0.012)], 0.009, -0.095, "cloth_cream")


def sleeve(surface, size=1.0):
    loft([(-0.215, 0, 0.066 * size, 0.07), (-0.12, 0, 0.080 * size, 0.08), (-0.03, 0, 0.088 * size, 0.088), (0.03, 0, 0.076 * size, 0.076),
          (0.065, 0, 0.036, 0.036)], surface)


def forearm(surface, size=1.0):
    loft([(-0.160, 0, 0.060 * size, 0.062), (-0.08, 0, 0.070 * size, 0.07), (0.0, 0, 0.070 * size, 0.07), (0.045, 0, 0.042, 0.045)], surface)


def thigh(surface, size=1.0):
    loft([(-0.27, 0, 0.088 * size, 0.09), (-0.15, 0, 0.102 * size, 0.10), (-0.03, 0, 0.118 * size, 0.115), (0.05, 0, 0.106 * size, 0.10), (0.09, 0, 0.05, 0.05)], surface)


def shin(surface, size=1.0):
    loft([(-0.13, 0, 0.100 * size, 0.10), (-0.05, 0, 0.096 * size, 0.096), (0.02, 0, 0.088 * size, 0.088), (0.07, 0, 0.05, 0.05)], surface)
    loft([(-0.125, 0, 0.112 * size, 0.112), (-0.085, 0, 0.114 * size, 0.114)], surface)


def trunk(surface, hips=0.165, belly=0.185, chest=0.195):
    """A compact torso from the hips, at 0, to the collar, at 0.5."""
    loft([(-0.10, 0, hips * 0.90, 0.14), (-0.03, 0, hips, 0.155), (0.08, 0, belly, 0.170), (0.20, 0.004, belly, 0.175),
          (0.33, 0.004, chest, 0.175), (0.42, 0, chest * 0.88, 0.155), (0.485, -0.004, chest * 0.48, 0.095), (0.505, -0.004, chest * 0.38, 0.08)], surface)


def belt(surface="leather", size=0.178):
    loft([(-0.02, 0, size, 0.172), (0.035, 0, size + 0.004, 0.176)], surface)
    box(0.06, -0.022, 0.125, 0.038, -0.178, -0.13, "brass", 0.008)


# --- The player ----------------------------------------------------------------------------------


def player_head():
    def model():
        skull("skin_tan")
        ball(0, 0.160, 0.056, -0.212, "skin_tan", (1.0, 1.0, 0.88))
        # Thick hair swept up and forward into a tuft that never lies flat.
        loft([(0.20, 0, 0.222, 0.13), (0.30, 0, 0.232, 0.19), (0.38, 0, 0.222, 0.20), (0.46, 0, 0.170, 0.16), (0.50, 0, 0.07, 0.07)], "hair_brown").location.y = 0.045
        for x, z, lean, size, depth in (
                (-0.155, 0.400, -0.75, 0.068, -0.13), (-0.085, 0.435, -0.55, 0.078, -0.14), (0.005, 0.460, -0.35, 0.084, -0.14),
                (0.095, 0.465, -0.10, 0.082, -0.13), (0.165, 0.425, 0.25, 0.070, -0.11), (0.04, 0.510, -0.45, 0.066, -0.06), (-0.10, 0.480, -0.80, 0.066, -0.04)):
            ball(x, z, size, depth, "hair_brown", (0.62, 0.75, 1.45), -lean)
        for side in (-1, 1):
            ball(side * 0.205, 0.255, 0.04, -0.04, "hair_brown", (0.5, 1, 1.5))

    turned(model)


def player_torso():
    trunk("cloth_slate")
    belt()
    # A quilted work vest over the overalls, and a red neckerchief.
    loft([(0.06, 0, 0.194, 0.182), (0.20, 0.004, 0.198, 0.188), (0.33, 0.004, 0.207, 0.188), (0.415, 0, 0.186, 0.168)], "leather")
    tube([(0.095, 0.40), (0.105, 0.22), (0.098, 0.065)], 0.009, -0.178, "brass")
    box(-0.10, 0.12, 0.01, 0.215, -0.205, -0.15, "leather", 0.016)
    box(-0.10, 0.195, 0.01, 0.225, -0.212, -0.15, "cloth_slate", 0.008)
    box(-0.085, 0.31, -0.015, 0.345, -0.205, -0.15, "amber", 0.006)
    loft([(0.43, 0.0, 0.118, 0.125), (0.47, 0.004, 0.128, 0.130), (0.515, 0.0, 0.098, 0.10)], "cloth_red")
    prism([(0.03, 0.455), (0.135, 0.455), (0.095, 0.335)], -0.190, -0.14, "cloth_red", 0.014)


def player_upper_arm():
    sleeve("cloth_slate")
    loft([(-0.10, 0, 0.088, 0.088), (-0.055, 0, 0.092, 0.092)], "amber")


def player_lower_arm():
    forearm("cloth_slate")
    glove("leather", 1.0, "leather")


def player_upper_leg():
    thigh("cloth_slate")
    box(-0.06, -0.20, 0.05, -0.085, -0.135, -0.07, "cloth_slate", 0.018)


def player_lower_leg():
    shin("cloth_slate")
    boot("leather")


# --- Mara, who looks after the machines -----------------------------------------------------------


def mara_head():
    def model():
        skull("skin_brown", jaw=0.185, cheek=0.222)
        ball(0, 0.158, 0.056, -0.206, "skin_brown", (1.40, 0.95, 0.85))
        # Curls spill out above and behind a headband that holds a pair of goggles.
        loft([(0.16, 0, 0.215, 0.12), (0.28, 0, 0.245, 0.19), (0.38, 0, 0.240, 0.20), (0.46, 0, 0.17, 0.15)], "hair_black").location.y = 0.06
        for x, z, depth, size in (
                (-0.24, 0.16, 0.04, 0.070), (-0.265, 0.26, 0.03, 0.080), (-0.25, 0.37, 0.0, 0.085), (-0.18, 0.455, -0.03, 0.085),
                (-0.08, 0.495, -0.05, 0.088), (0.03, 0.505, -0.05, 0.090), (0.13, 0.475, -0.04, 0.086), (0.215, 0.40, 0.0, 0.084),
                (0.255, 0.30, 0.03, 0.078), (0.245, 0.20, 0.05, 0.068), (-0.12, 0.47, -0.13, 0.065), (0.0, 0.48, -0.14, 0.068), (0.10, 0.46, -0.13, 0.062)):
            ball(x, z, size, depth, "hair_black")
        loft([(0.345, 0, 0.212, 0.203), (0.395, 0, 0.198, 0.192)], "amber")
        for side in (-1, 1):
            cylinder(side * 0.078, 0.395, 0.066, 0.07, "Y", -0.205, "brass")
            cylinder(side * 0.078, 0.395, 0.050, 0.08, "Y", -0.207, "visor")

    turned(model)


def mara_torso():
    trunk("cloth_cream", 0.182, 0.205, 0.200)
    # Bib overalls with a full pocket, and a tool belt that has seen some use.
    loft([(-0.10, 0, 0.168, 0.15), (-0.02, 0, 0.190, 0.166), (0.10, 0, 0.212, 0.182), (0.20, 0, 0.212, 0.186)], "cloth_rust")
    prism([(-0.055, 0.17), (0.165, 0.17), (0.145, 0.355), (-0.035, 0.355)], -0.202, -0.10, "cloth_rust", 0.018)
    for x0, x1 in ((-0.030, -0.085), (0.135, 0.105)):
        tube([(x0, 0.34), (x0 * 0.9 + x1 * 0.1, 0.42), (x1, 0.475)], 0.020, -0.155, "cloth_rust")
        cylinder(x0, 0.335, 0.020, 0.03, "Y", -0.208, "brass")
    box(0.0, 0.205, 0.11, 0.30, -0.216, -0.18, "cloth_rust", 0.012)
    tube([(0.030, 0.28), (0.030, 0.345)], 0.010, -0.212, "steel")
    tube([(0.070, 0.28), (0.075, 0.335)], 0.009, -0.212, "amber")
    belt("leather", 0.196)
    box(-0.13, -0.10, -0.015, 0.03, -0.225, -0.15, "leather", 0.02)
    tube([(-0.095, -0.01), (-0.10, 0.085)], 0.013, -0.205, "steel")
    ball(-0.10, 0.095, 0.022, -0.205, "steel")
    tube([(-0.05, -0.01), (-0.045, 0.065)], 0.016, -0.205, "cloth_red")


def mara_upper_arm():
    sleeve("cloth_cream", 1.08)
    loft([(-0.215, 0, 0.082, 0.082), (-0.165, 0, 0.088, 0.088)], "cloth_cream")


def mara_lower_arm():
    forearm("skin_brown", 1.05)
    glove("amber", 1.12, "amber")


def mara_upper_leg():
    thigh("cloth_rust", 1.08)


def mara_lower_leg():
    shin("cloth_rust", 1.06)
    box(-0.045, -0.055, 0.085, 0.055, -0.125, -0.06, "leather", 0.022)
    boot("leather", 1.05)


# --- Tomas, the diver ------------------------------------------------------------------------------


def tomas_head():
    def model():
        skull("skin_fair", jaw=0.150, cheek=0.192, brow=0.188, chin=0.02)
        # A long nose that arrives before the rest of the face.
        nose = ball(0, 0.175, 0.040, -0.232, "skin_fair", (0.85, 1.75, 0.95))
        nose.rotation_euler = (0.28, 0, 0)
        loft([(-0.085, 0, 0.055, 0.07), (-0.04, 0, 0.115, 0.13), (0.03, 0, 0.165, 0.178), (0.09, 0, 0.196, 0.190), (0.135, 0, 0.198, 0.150),
              (0.20, 0, 0.196, 0.10)], "hair_ginger").location.y = -0.006
        for side in (-1, 1):
            ball(side * 0.060, 0.118, 0.040, -0.205, "hair_ginger", (1.75, 0.8, 0.75), side * 0.30)
        # A knitted cap pulled down to the brows.
        loft([(0.325, 0, 0.190, 0.190), (0.340, 0, 0.222, 0.220), (0.372, 0, 0.232, 0.230), (0.405, 0, 0.222, 0.220), (0.420, 0, 0.190, 0.190)], "cloth_cream")
        loft([(0.38, 0, 0.200, 0.198), (0.45, 0, 0.180, 0.178), (0.505, 0, 0.115, 0.115), (0.525, 0, 0.05, 0.05)], "cloth_red")
        for i in range(18):
            angle = math.pi * 2 * i / 18
            ball(0.226 * math.sin(angle), 0.372, 0.020, -0.224 * math.cos(angle), "cloth_cream", (1, 1, 2.0))
        ball(0, 0.540, 0.045, 0, "cloth_cream")

    turned(model)


def tomas_torso():
    trunk("cloth_cream", 0.145, 0.150, 0.178)
    # A striped jersey under an open work jacket.
    for z in (0.09, 0.165, 0.24, 0.315):
        loft([(z, 0.003, 0.160 + 0.05 * z, 0.170), (z + 0.033, 0.003, 0.162 + 0.05 * z, 0.171)], "cloth")
    prism([(-0.172, -0.045), (0.015, -0.045), (-0.010, 0.25), (-0.055, 0.445), (-0.150, 0.415), (-0.190, 0.25)], -0.188, 0.15, "cloth_moss", 0.035)
    prism([(0.155, -0.02), (0.175, -0.02), (0.192, 0.25), (0.150, 0.415), (0.120, 0.445), (0.150, 0.25)], -0.170, 0.12, "cloth_moss", 0.016)
    box(-0.135, 0.04, -0.035, 0.135, -0.206, -0.16, "cloth_moss", 0.014)
    box(-0.130, 0.285, -0.065, 0.315, -0.204, -0.16, "amber", 0.006)
    belt("leather", 0.156)
    loft([(0.455, 0, 0.095, 0.10), (0.52, 0, 0.088, 0.092)], "cloth_cream")


def tomas_upper_arm():
    sleeve("cloth_moss", 0.94)


def tomas_lower_arm():
    forearm("cloth_moss", 0.94)
    glove("skin_fair", 1.0)
    loft([(-0.172, 0, 0.066, 0.068), (-0.135, 0, 0.070, 0.07)], "cloth_cream")


def tomas_upper_leg():
    thigh("cloth", 0.92)


def tomas_lower_leg():
    shin("cloth", 0.92)
    boot("rubber", 1.0, "cloth_cream")


# --- The diving suit -------------------------------------------------------------------------------

# Middle and size of the round helmet, from the neck joint.
DOME = (0.02, 0.255, 0.355)


def suit_helmet_back():
    """The inside of the helmet, behind the head."""
    x, z, radius = DOME
    cylinder(x, z, radius * 0.97, 0.05, "Y", 0.20, "dark", sides=64)


def suit_helmet():
    """Everything in front of the head except the glass, which finish_helmet adds."""
    x, z, radius = DOME
    for size, thick, depth, surface in ((0.965, 0.046, -0.10, "brass"), (1.0, 0.040, 0.02, "suit")):
        studio.bpy.ops.mesh.primitive_torus_add(
            major_radius=radius * size, minor_radius=thick, location=(x, depth, z), rotation=(math.pi / 2, 0, 0),
            major_segments=72, minor_segments=18)
        studio.bpy.ops.object.shade_smooth()
        studio.finish(studio.bpy.context.object, surface)
    for i in range(10):
        angle = math.pi * 2 * (i + 0.5) / 10
        bolt(x + radius * 0.965 * math.cos(angle), z + radius * 0.965 * math.sin(angle), -0.15, 0.019)
    loft([(-0.135, 0, 0.20, 0.19), (-0.10, 0, 0.215, 0.20), (-0.065, 0, 0.19, 0.18)], "brass")
    # The lamp sits on top like a miner's.
    box(x - 0.055, z + radius + 0.01, x + 0.075, z + radius + 0.085, -0.09, 0.05, "hull", 0.016)
    cylinder(x + 0.082, z + radius + 0.048, 0.040, 0.04, "X", -0.02, "warm")
    # A valve on the side to fiddle with.
    cylinder(x - radius - 0.015, z + 0.02, 0.052, 0.07, "X", -0.06, "brass")


def finish_helmet(color):
    """Adds the glass: a faint tint, a darker edge and two reflections."""
    x, z, radius = DOME
    big = 4
    glass = Image.new("RGBA", (color.width * big, color.height * big))
    draw = ImageDraw.Draw(glass)
    meter = studio.PIXELS_PER_METER * big
    cx, cy, r = (x - HEAD[0]) * meter, (HEAD[3] - z) * meter, radius * 0.96 * meter
    for i in range(16):
        ring = r * (1 - i * 0.022)
        draw.ellipse((cx - ring, cy - ring, cx + ring, cy + ring), (70, 150, 160, max(18, 74 - i * 5)))
    shine = Image.new("RGBA", glass.size)
    draw = ImageDraw.Draw(shine)
    draw.arc((cx - r * 0.80, cy - r * 0.80, cx + r * 0.80, cy + r * 0.80), 196, 250, (226, 244, 244, 130), round(r * 0.10))
    draw.arc((cx - r * 0.80, cy - r * 0.80, cx + r * 0.80, cy + r * 0.80), 258, 268, (226, 244, 244, 120), round(r * 0.10))
    draw.arc((cx - r * 0.84, cy - r * 0.84, cx + r * 0.84, cy + r * 0.84), 20, 62, (180, 224, 226, 60), round(r * 0.05))
    glass.alpha_composite(shine.filter(ImageFilter.GaussianBlur(big)))
    glass = glass.resize(color.size, Image.LANCZOS)
    glass.alpha_composite(color)
    return glass


def suit_torso():
    # Two fat tanks stand out behind the back.
    for x, depth in ((-0.335, 0.08), (-0.285, -0.10)):
        loft([(-0.02, x, 0.07, 0.07), (0.03, x, 0.108, 0.108), (0.38, x, 0.108, 0.108), (0.45, x, 0.065, 0.065)], "amber").location.y = depth
        cylinder(x, 0.475, 0.034, 0.07, depth=depth, surface="brass")
        for z in (0.08, 0.32):
            cylinder(x, z, 0.114, 0.034, depth=depth, surface="hull")
    loft([(-0.11, 0, 0.170, 0.16), (-0.03, 0, 0.205, 0.19), (0.10, 0, 0.228, 0.205), (0.24, 0.004, 0.228, 0.205), (0.36, 0.004, 0.222, 0.20),
          (0.44, 0, 0.19, 0.17), (0.50, 0, 0.14, 0.13)], "suit")
    loft([(-0.035, 0, 0.214, 0.20), (0.025, 0, 0.222, 0.205)], "hull")
    tube([(-0.285, 0.50), (-0.20, 0.565), (-0.10, 0.50)], 0.024, -0.10, "rubber")
    tube([(-0.17, 0.44), (-0.155, 0.22), (-0.17, 0.02)], 0.022, -0.185, "hull")
    # The gauge box on the chest.
    box(-0.03, 0.13, 0.17, 0.32, -0.262, -0.14, "hull", 0.022)
    box(-0.005, 0.225, 0.075, 0.295, -0.272, -0.25, "cyan", 0.005)
    cylinder(0.120, 0.255, 0.034, 0.03, "Y", -0.265, "brass")
    for i in range(3):
        cylinder(0.01 + i * 0.045, 0.175, 0.013, 0.03, "Y", -0.265, ("amber", "cloth_red", "steel")[i])
    tube([(-0.08, 0.47), (0.02, 0.40), (0.06, 0.31)], 0.020, -0.215, "rubber")


def suit_upper_arm():
    loft([(-0.215, 0, 0.092, 0.092), (-0.12, 0, 0.106, 0.105), (-0.03, 0, 0.112, 0.11), (0.035, 0, 0.095, 0.095), (0.075, 0, 0.045, 0.045)], "suit")
    loft([(-0.13, 0, 0.110, 0.110), (-0.085, 0, 0.113, 0.113)], "amber")


def suit_lower_arm():
    loft([(-0.165, 0, 0.082, 0.082), (-0.08, 0, 0.096, 0.095), (0.0, 0, 0.094, 0.094), (0.05, 0, 0.055, 0.055)], "suit")
    loft([(-0.190, 0, 0.088, 0.088), (-0.145, 0, 0.092, 0.092)], "brass")
    glove("rubber", 1.22)


def suit_upper_leg():
    loft([(-0.27, 0, 0.108, 0.108), (-0.15, 0, 0.126, 0.122), (-0.03, 0, 0.138, 0.135), (0.05, 0, 0.122, 0.12), (0.09, 0, 0.055, 0.055)], "suit")
    loft([(-0.20, 0, 0.126, 0.125), (-0.155, 0, 0.130, 0.128)], "hull")


def suit_lower_leg():
    loft([(-0.24, 0, 0.104, 0.104), (-0.14, 0, 0.118, 0.115), (-0.04, 0, 0.114, 0.112), (0.03, 0, 0.104, 0.10), (0.07, 0, 0.055, 0.055)], "suit")
    loft([(-0.215, 0, 0.116, 0.116), (-0.17, 0, 0.122, 0.12)], "brass")
    # Stubby flippers with ribs.
    loft([(-0.285, 0.02, 0.125, 0.11), (-0.235, 0.015, 0.12, 0.105), (-0.20, 0.0, 0.10, 0.095)], "rubber")
    prism([(-0.085, -0.300), (0.325, -0.300), (0.350, -0.262), (0.20, -0.205), (0.05, -0.185)], -0.16, 0.14, "rubber", 0.012)
    for depth in (-0.165, -0.05):
        tube([(0.07, -0.188), (0.20, -0.206), (0.335, -0.258)], 0.014, depth, "hull")


# --- Faces -----------------------------------------------------------------------------------------

# The layers of a face and their variants, which are the rows and columns of face.png. They must
# match CharacterFace.cs.
EYES = ("open", "tired", "closed", "happy", "wide")
BROWS = ("calm", "worried", "focused", "raised", "sad")
MOUTHS = ("calm", "smile", "frown", "open", "teeth")

INK = (28, 18, 18, 255)
WHITE = (216, 207, 190, 255)
EYE_Z = 0.245
# Far eyes look narrower. Middle and half width from left to right, for the near eye and the far one.
EYE_SHAPES = ((across(-0.088, -0.185), 0.060), (across(0.092, -0.185), 0.047))
EYE_HEIGHT = 0.068


class Pen:
    """Draws one variant of a face layer, in meters from the neck joint, at four times its size."""

    def __init__(self):
        self.scale = studio.PIXELS_PER_METER * 4
        self.image = Image.new("RGBA", (round((HEAD[2] - HEAD[0]) * self.scale), round((HEAD[3] - HEAD[1]) * self.scale)))
        self.draw = ImageDraw.Draw(self.image)

    def at(self, x, z):
        return (x - HEAD[0]) * self.scale, (HEAD[3] - z) * self.scale

    def oval(self, x, z, wide, high, color):
        left, top = self.at(x - wide, z + high)
        right, bottom = self.at(x + wide, z - high)
        self.draw.ellipse((left, top, right, bottom), color)

    def line(self, points, width, color=INK):
        """A smooth stroke that gets thinner toward its ends."""
        (x0, z0), (x1, z1), (x2, z2) = points
        for i in range(61):
            t = i / 60
            x = (1 - t) ** 2 * x0 + 2 * t * (1 - t) * x1 + t * t * x2
            z = (1 - t) ** 2 * z0 + 2 * t * (1 - t) * z1 + t * t * z2
            radius = width / 2 * (0.45 + 0.55 * math.sin(math.pi * t))
            self.oval(x, z, radius, radius, color)

    def finished(self):
        return self.image.resize((self.image.width // 4, self.image.height // 4), Image.LANCZOS)


def draw_eyes(state, person):
    pen = Pen()
    for x, wide in EYE_SHAPES:
        if state == "closed" or state == "happy":
            bend = -0.045 if state == "closed" else 0.085
            pen.line([(x - wide, EYE_Z - 0.01), (x, EYE_Z - 0.01 + bend), (x + wide, EYE_Z - 0.01)], 0.020)
            continue
        grow = 1.14 if state == "wide" else 1
        high = EYE_HEIGHT * grow
        pen.oval(x, EYE_Z, wide * grow + 0.008, high + 0.008, INK)
        pen.oval(x, EYE_Z, wide * grow, high, WHITE)
        low = EYE_Z - (0.018 if state == "tired" else 0.004)
        pupil = 0.78 if state == "wide" else 1
        pen.oval(x + wide * 0.22, low, wide * 0.62 * pupil, 0.044 * pupil, person["iris"])
        pen.oval(x + wide * 0.25, low, wide * 0.36 * pupil, 0.026 * pupil, INK)
        pen.oval(x + wide * 0.02, low + 0.018, wide * 0.19, 0.012, (255, 252, 244, 255))
        if state == "wide":
            continue

        # The upper lid hangs over the eye, which is what keeps people from staring.
        edge = EYE_Z + (0.006 if state == "tired" else 0.042)
        lid = Image.new("L", pen.image.size)
        left, top = pen.at(x - wide - 0.008, EYE_Z + high + 0.008)
        right, bottom = pen.at(x + wide + 0.008, EYE_Z - high - 0.008)
        ImageDraw.Draw(lid).ellipse((left, top, right, bottom), fill=255)
        ImageDraw.Draw(lid).rectangle((left, pen.at(x, edge)[1], right, bottom + 1), fill=0)
        pen.image.paste(Image.new("RGBA", pen.image.size, person["lid"]), (0, 0), lid)
        share = math.sqrt(1 - ((edge - EYE_Z) / high) ** 2)
        reach = (wide + 0.008) * share
        pen.line([(x - reach, edge), (x, edge + 0.008), (x + reach, edge)], 0.020)
        if state == "tired":
            # Bags under the eyes.
            pen.line([(x - wide * 0.7, EYE_Z - high - 0.016), (x, EYE_Z - high - 0.036), (x + wide * 0.7, EYE_Z - high - 0.016)], 0.011,
                     (*person["lid"][:3], 190))
    return pen.finished()


def draw_brows(state, person):
    """Height and slant do most of the acting. Slant is how far the inner ends rise."""
    height, slant = {"calm": (0, 0.0), "worried": (0.016, 0.034), "focused": (-0.022, -0.036), "raised": (0.034, 0.004), "sad": (-0.004, 0.030)}[state]
    pen = Pen()
    for (x, wide), inner in zip(EYE_SHAPES, (1, -1)):
        z = EYE_Z + 0.098 + height
        reach = wide * 1.12
        pen.line([(x - reach, z - 0.010 - slant * inner), (x, z + 0.020), (x + reach, z - 0.010 + slant * inner)], person["brow"], person["hair"])
    return pen.finished()


def draw_mouth(state, person):
    pen = Pen()
    x, z = across(0.008, -0.19), person["mouth"]
    if state == "calm":
        pen.line([(x - 0.050, z), (x, z - 0.010), (x + 0.046, z + 0.004)], 0.016)
    elif state == "smile":
        pen.line([(x - 0.070, z + 0.022), (x, z - 0.050), (x + 0.060, z + 0.026)], 0.019)
    elif state == "frown":
        pen.line([(x - 0.052, z - 0.016), (x, z + 0.030), (x + 0.046, z - 0.014)], 0.017)
    elif state == "open":
        pen.oval(x, z - 0.006, 0.040, 0.036, INK)
        pen.oval(x, z - 0.022, 0.025, 0.014, (150, 62, 54, 255))
    else:
        pen.oval(x, z, 0.062, 0.028, INK)
        pen.oval(x, z, 0.052, 0.018, WHITE)
        for i in (-1, 0, 1):
            pen.line([(x + i * 0.026, z + 0.018), (x + i * 0.026, z), (x + i * 0.026, z - 0.018)], 0.007)
        pen.line([(x - 0.052, z), (x, z), (x + 0.052, z)], 0.006)
    return pen.finished()


def draw_face(person):
    """All layers of a face on one sheet."""
    size = round((HEAD[2] - HEAD[0]) * studio.PIXELS_PER_METER)
    sheet = Image.new("RGBA", (size * len(EYES), size * 3))
    for row, (states, draw) in enumerate(((EYES, draw_eyes), (BROWS, draw_brows), (MOUTHS, draw_mouth))):
        for column, state in enumerate(states):
            sheet.paste(draw(state, person), (column * size, row * size))
    return sheet


# The color of a person's brows, eyelids and eyes, the thickness of their brows and the height of their mouth.
PEOPLE = {
    "player": {"hair": (62, 41, 30, 255), "lid": (132, 102, 86, 255), "iris": (70, 104, 112, 255), "brow": 0.034, "mouth": 0.072},
    "mara": {"hair": (30, 24, 26, 255), "lid": (84, 59, 49, 255), "iris": (92, 56, 30, 255), "brow": 0.030, "mouth": 0.066},
    "tomas": {"hair": (132, 72, 34, 255), "lid": (154, 119, 105, 255), "iris": (74, 110, 84, 255), "brow": 0.042, "mouth": 0.050},
}


def shoot(folder, part, canvas, model, finishing=None):
    studio.reset(samples=40)
    model()
    color, relief, glow = studio.render(*canvas)
    color = studio.outlined(color, 1)
    studio.save(f"characters/{folder}", part, finishing(color) if finishing else color, relief, glow)


def main(names):
    for person, looks in PEOPLE.items():
        if not names or person in names:
            for part, canvas in PARTS.items():
                shoot(person, part, canvas, globals()[f"{person}_{part}"])
            studio.save(f"characters/{person}", "face", draw_face(looks))
    if not names or "suit" in names:
        shoot("suit", "helmet_back", HEAD, suit_helmet_back)
        shoot("suit", "helmet", HEAD, suit_helmet, finish_helmet)
        for part, canvas in PARTS.items():
            if part != "head":
                shoot("suit", part, canvas, globals()[f"suit_{part}"])


if __name__ == "__main__":
    main(sys.argv[1:])
