"""Shared Blender setup for all of the game's rendered sprites: scale, camera, light, materials,
simple modeling helpers and rendering.

Everything is modeled in meters, where one tile is one meter. X points right, Z points up and the
camera looks along Y, so smaller Y is nearer to the player. All sprites share this camera and light,
which is what makes them look like parts of one world.
"""

import math
import tempfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector
from PIL import Image

PIXELS_PER_METER = 128
GAME = Path(__file__).resolve().parents[2] / "game"

FRONT = "Y"


def reset(samples=40, even=False):
    """Empties the scene and sets up the light shared by every sprite.

    With `even`, surfaces have no uneven tone. Tiles need that, because their neighbors change. The
    game adds the unevenness to them afterward, in one pattern that runs across all tiles.
    """
    global _even
    _even = even
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _materials.clear()
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.cycles.seed = 1
    scene.render.film_transparent = True
    scene.view_settings.view_transform = "Standard"

    # Suns light everything equally wherever it stands, so tiles rendered apart still match.
    _sun((-0.55, -0.75, 1.0), 3.0, (1.0, 0.95, 0.88), 12)
    _sun((0.9, -0.8, 0.15), 0.7, (0.75, 0.88, 1.0), 40)
    _sun((0.0, -1.0, 0.1), 0.6, (1.0, 1.0, 1.0), 60)
    world = bpy.data.worlds.new("World")
    scene.world = world
    world.use_nodes = True
    background = world.node_tree.nodes["Background"]
    background.inputs["Color"].default_value = (0.40, 0.44, 0.48, 1)
    background.inputs["Strength"].default_value = 0.45


def _sun(toward, strength, color, softness_degrees):
    light = bpy.data.lights.new("Sun", "SUN")
    light.energy = strength
    light.color = color
    light.angle = math.radians(softness_degrees)
    sun = bpy.data.objects.new("Sun", light)
    sun.rotation_euler = Vector(toward).to_track_quat("Z", "Y").to_euler()
    bpy.context.collection.objects.link(sun)


# --- Materials -----------------------------------------------------------------------------------

_materials = {}
_even = False

# Color, metallic, roughness, and how much bare metal shows on worn edges.
SURFACES = {
    "hull": ((0.040, 0.046, 0.050), 0.50, 0.52, 0.90),
    "steel": ((0.105, 0.112, 0.114), 0.55, 0.46, 0.90),
    "dark": ((0.026, 0.030, 0.033), 0.50, 0.60, 0.45),
    "panel": ((0.112, 0.103, 0.091), 0.15, 0.65, 0.35),
    "pale": ((0.300, 0.300, 0.280), 0.30, 0.50, 0.45),
    "brass": ((0.300, 0.185, 0.070), 0.90, 0.38, 0.30),
    "amber": ((0.480, 0.215, 0.035), 0.10, 0.60, 0.60),
    "rubber": ((0.016, 0.017, 0.018), 0.00, 0.80, 0.00),
    "sheet": ((0.420, 0.400, 0.350), 0.00, 0.90, 0.00),
    "blanket": ((0.150, 0.062, 0.030), 0.00, 0.95, 0.00),
    "cloth": ((0.052, 0.070, 0.082), 0.00, 0.92, 0.00),
    "cloth_dark": ((0.026, 0.032, 0.038), 0.00, 0.92, 0.00),
    "leather": ((0.040, 0.027, 0.019), 0.00, 0.60, 0.10),
    "skin_tan": ((0.520, 0.280, 0.175), 0.00, 0.60, 0.00),
    "skin_brown": ((0.235, 0.105, 0.058), 0.00, 0.58, 0.00),
    "skin_fair": ((0.640, 0.350, 0.240), 0.00, 0.60, 0.00),
    "hair_brown": ((0.075, 0.036, 0.018), 0.00, 0.60, 0.00),
    "hair_black": ((0.022, 0.018, 0.020), 0.00, 0.55, 0.00),
    "hair_ginger": ((0.330, 0.105, 0.028), 0.00, 0.62, 0.00),
    "cloth_slate": ((0.060, 0.098, 0.122), 0.00, 0.92, 0.22),
    "cloth_rust": ((0.235, 0.085, 0.034), 0.00, 0.92, 0.22),
    "cloth_moss": ((0.088, 0.110, 0.054), 0.00, 0.92, 0.22),
    "cloth_cream": ((0.380, 0.320, 0.225), 0.00, 0.92, 0.10),
    "cloth_red": ((0.300, 0.045, 0.030), 0.00, 0.92, 0.00),
    "suit": ((0.250, 0.225, 0.180), 0.00, 0.80, 0.25),
    "visor": ((0.020, 0.075, 0.090), 0.70, 0.12, 0.00),
    "rock": ((0.090, 0.098, 0.105), 0.00, 0.90, 0.25),
    "weed": ((0.030, 0.095, 0.060), 0.00, 0.80, 0.00),
    "silver": ((0.200, 0.270, 0.280), 0.35, 0.38, 0.00),
    "mud": ((0.150, 0.092, 0.048), 0.00, 0.70, 0.00),
    "belly": ((0.330, 0.270, 0.190), 0.00, 0.75, 0.00),
    "fin": ((0.075, 0.105, 0.110), 0.00, 0.70, 0.00),
    "fin_mud": ((0.085, 0.048, 0.025), 0.00, 0.75, 0.00),
    "coral": ((0.230, 0.060, 0.075), 0.00, 0.80, 0.00),
}

GLOWS = {
    "cyan": (0.07, 0.40, 0.44),
    "screen": (0.008, 0.055, 0.065),
    "fire": (0.85, 0.20, 0.03),
    "green": (0.10, 0.80, 0.28),
    "warm": (1.00, 0.62, 0.27),
}


def material(name):
    if name not in _materials:
        _materials[name] = _glow(name) if name in GLOWS else _surface(name)
    return _materials[name]


def _glow(name):
    made = bpy.data.materials.new(name)
    made.use_nodes = True
    shader = made.node_tree.nodes["Principled BSDF"]
    shader.inputs["Base Color"].default_value = (*GLOWS[name], 1)
    shader.inputs["Emission Color"].default_value = (*GLOWS[name], 1)
    shader.inputs["Emission Strength"].default_value = 1.0
    return made


def _surface(name):
    """A painted surface with uneven tone, bare worn edges and dirt in its corners."""
    color, metallic, roughness, wear = SURFACES[name]
    made = bpy.data.materials.new(name)
    made.use_nodes = True
    nodes, links = made.node_tree.nodes, made.node_tree.links
    shader = nodes["Principled BSDF"]
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness

    # World coordinates let the pattern run on from one object to the next.
    geometry = nodes.new("ShaderNodeNewGeometry")
    noise = nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 4.5
    noise.inputs["Detail"].default_value = 9
    noise.inputs["Roughness"].default_value = 0.62
    links.new(geometry.outputs["Position"], noise.inputs["Vector"])
    tone = nodes.new("ShaderNodeValToRGB")
    tone.color_ramp.interpolation = "EASE"
    low, high = tone.color_ramp.elements
    low.position, high.position = 0.36, 0.68
    low.color = (*[c * 0.62 for c in color], 1)
    high.color = (*[min(1, c * 1.28) for c in color], 1)
    links.new(noise.outputs["Fac"], tone.inputs["Fac"])
    painted = (*color, 1) if _even else tone.outputs["Color"]
    patches = 0.5 if _even else noise.outputs["Fac"]

    if wear > 0:
        # Where a rounded version of the surface points elsewhere than the real one, there is an edge.
        rounded = nodes.new("ShaderNodeBevel")
        rounded.samples = 3
        rounded.inputs["Radius"].default_value = 0.022
        same = nodes.new("ShaderNodeVectorMath")
        same.operation = "DOT_PRODUCT"
        links.new(rounded.outputs["Normal"], same.inputs[0])
        links.new(geometry.outputs["Normal"], same.inputs[1])
        edge = _math(nodes, links, "SUBTRACT", 1, same.outputs["Value"])
        edge = _math(nodes, links, "MULTIPLY", edge, 9 * wear, clamp=True)
        edge = _math(nodes, links, "MULTIPLY", edge, patches)
        painted = _mix(nodes, links, "MIX", edge, painted, (0.46, 0.44, 0.40, 1))

    dirt = nodes.new("ShaderNodeAmbientOcclusion")
    dirt.samples = 4
    dirt.inputs["Distance"].default_value = 0.16
    painted = _mix(nodes, links, "MULTIPLY", 0.9, painted, dirt.outputs["Color"])
    links.new(painted, shader.inputs["Base Color"])
    return made


def _math(nodes, links, operation, a, b, clamp=False):
    node = nodes.new("ShaderNodeMath")
    node.operation = operation
    node.use_clamp = clamp
    for socket, value in zip(node.inputs, (a, b)):
        if isinstance(value, bpy.types.NodeSocket):
            links.new(value, socket)
        else:
            socket.default_value = value
    return node.outputs[0]


def _mix(nodes, links, blend, factor, a, b):
    node = nodes.new("ShaderNodeMix")
    node.data_type = "RGBA"
    node.blend_type = blend
    for socket, value in ((node.inputs[0], factor), (node.inputs[6], a), (node.inputs[7], b)):
        if isinstance(value, bpy.types.NodeSocket):
            links.new(value, socket)
        else:
            socket.default_value = value
    return node.outputs[2]


# --- Modeling ------------------------------------------------------------------------------------


def finish(thing, surface, bevel=0.0):
    thing.data.materials.append(material(surface))
    if bevel:
        rounding = thing.modifiers.new("Bevel", "BEVEL")
        rounding.width = bevel
        rounding.segments = 2
        rounding.limit_method = "ANGLE"
    return thing


def box(x0, z0, x1, z1, near, far, surface="steel", bevel=0.012):
    """A block between two corners, reaching from depth `near` to depth `far`."""
    return prism([(x0, z0), (x1, z0), (x1, z1), (x0, z1)], near, far, surface, bevel)


def prism(points, near, far, surface="steel", bevel=0.012):
    """A flat outline of (x, z) points given thickness."""
    count = len(points)
    area = sum(points[i - 1][0] * points[i][1] - points[i][0] * points[i - 1][1] for i in range(count))
    if area < 0:
        points = points[::-1]
    vertices = [(x, near, z) for x, z in points] + [(x, far, z) for x, z in points]
    faces = [tuple(range(count)), tuple(range(2 * count - 1, count - 1, -1))]
    faces += [(i, i + count, (i + 1) % count + count, (i + 1) % count) for i in range(count)]
    mesh = bpy.data.meshes.new("Prism")
    mesh.from_pydata(vertices, [], faces)
    thing = bpy.data.objects.new("Prism", mesh)
    bpy.context.collection.objects.link(thing)
    return finish(thing, surface, bevel)


def cylinder(x, z, radius, length, axis="Z", depth=0.0, surface="steel", bevel=0.01, sides=40):
    turn = {"Z": (0, 0, 0), "X": (0, math.pi / 2, 0), FRONT: (math.pi / 2, 0, 0)}[axis]
    bpy.ops.mesh.primitive_cylinder_add(
        radius=radius, depth=length, location=(x, depth, z), rotation=turn, vertices=sides
    )
    thing = bpy.context.object
    for polygon in thing.data.polygons:
        polygon.use_smooth = len(polygon.vertices) == 4 and sides > 8
    return finish(thing, surface, bevel)


def ball(x, z, radius, depth=0.0, surface="steel", stretch=(1, 1, 1), turn=0.0):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=radius, location=(x, depth, z), segments=32, ring_count=20)
    thing = bpy.context.object
    thing.scale = stretch
    thing.rotation_euler = (0, turn, 0)
    bpy.ops.object.shade_smooth()
    return finish(thing, surface)


def loft(sections, surface="cloth", sides=28):
    """A smooth body through elliptical sections (z, middle x, half width, half depth), lowest first."""
    vertices, faces = [], []
    for z, x, wide, deep in sections:
        for i in range(sides):
            angle = 2 * math.pi * i / sides
            vertices.append((x + wide * math.cos(angle), deep * math.sin(angle), z))
    for ring in range(len(sections) - 1):
        for i in range(sides):
            a, b = ring * sides + i, ring * sides + (i + 1) % sides
            faces.append((a, b, b + sides, a + sides))
    faces.append(tuple(range(sides))[::-1])
    faces.append(tuple(range(len(vertices) - sides, len(vertices))))
    mesh = bpy.data.meshes.new("Loft")
    mesh.from_pydata(vertices, [], faces)
    for polygon in mesh.polygons:
        polygon.use_smooth = True
    thing = bpy.data.objects.new("Loft", mesh)
    bpy.context.collection.objects.link(thing)
    smoothing = thing.modifiers.new("Smooth", "SUBSURF")
    smoothing.levels = smoothing.render_levels = 2
    return finish(thing, surface)


def bolt(x, z, depth, radius=0.02):
    return cylinder(x, z, radius, 0.03, FRONT, depth, "steel", 0.004, 6)


def tube(points, radius=0.04, depth=0.0, surface="steel"):
    """A pipe through (x, z) points with a fitting at each bend."""
    curve = bpy.data.curves.new("Tube", "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = radius
    curve.bevel_resolution = 5
    line = curve.splines.new("POLY")
    line.points.add(len(points) - 1)
    for point, (x, z) in zip(line.points, points):
        point.co = (x, depth, z, 1)
    thing = bpy.data.objects.new("Tube", curve)
    bpy.context.collection.objects.link(thing)
    curve.materials.append(material(surface))
    for x, z in points[1:-1]:
        ball(x, z, radius * 1.3, depth, surface)
    return thing


# --- Rendering -----------------------------------------------------------------------------------


def render(x0, z0, x1, z1, scale=1.0):
    """Renders a rectangle of the scene in meters and returns its color, relief and glow images.

    Relief is a normal map in Godot's layout: red points right, green up and blue to the viewer.
    """
    scene = bpy.context.scene
    width, height = x1 - x0, z1 - z0
    camera = bpy.data.cameras.new("Camera")
    camera.type = "ORTHO"
    camera.ortho_scale = max(width, height)
    holder = bpy.data.objects.new("Camera", camera)
    holder.location = ((x0 + x1) / 2, -20, (z0 + z1) / 2)
    holder.rotation_euler = (math.pi / 2, 0, 0)
    bpy.context.collection.objects.link(holder)
    scene.camera = holder
    scene.render.resolution_x = round(width * PIXELS_PER_METER * scale)
    scene.render.resolution_y = round(height * PIXELS_PER_METER * scale)

    color = _shoot(scene)
    relief = _shoot_relief(scene)
    glow = _shoot_glow(scene)
    bpy.data.objects.remove(holder)
    if glow:
        color = _dark(color, glow)
    return color, relief, glow


def _dark(color, glow):
    """Darkens what glows, because the game lays the glow over it only while it is on."""
    pixels = np.asarray(color).astype(float)
    pixels[..., :3] *= 1 - 0.88 * np.asarray(glow.split()[3])[..., None] / 255
    return Image.fromarray(pixels.round().astype(np.uint8))


def _shoot(scene):
    with tempfile.NamedTemporaryFile(suffix=".png") as file:
        scene.render.filepath = file.name
        bpy.ops.render.render(write_still=True)
        return Image.open(file.name).convert("RGBA").copy()


def _shoot_relief(scene):
    made = bpy.data.materials.new("Relief")
    made.use_nodes = True
    nodes, links = made.node_tree.nodes, made.node_tree.links
    nodes.clear()
    geometry = nodes.new("ShaderNodeNewGeometry")
    apart = nodes.new("ShaderNodeSeparateXYZ")
    together = nodes.new("ShaderNodeCombineXYZ")
    emission = nodes.new("ShaderNodeEmission")
    output = nodes.new("ShaderNodeOutputMaterial")
    links.new(geometry.outputs["Normal"], apart.inputs[0])
    for source, sign, target in (("X", 0.5, 0), ("Z", 0.5, 1), ("Y", -0.5, 2)):
        scaled = _math(nodes, links, "MULTIPLY", apart.outputs[source], sign)
        links.new(_math(nodes, links, "ADD", scaled, 0.5), together.inputs[target])
    links.new(together.outputs[0], emission.inputs["Color"])
    links.new(emission.outputs[0], output.inputs["Surface"])

    layer = scene.view_layers[0]
    samples, denoise = scene.cycles.samples, scene.cycles.use_denoising
    layer.material_override = made
    scene.view_settings.view_transform = "Raw"
    scene.cycles.samples, scene.cycles.use_denoising = 12, False
    image = _shoot(scene)
    layer.material_override = None
    scene.view_settings.view_transform = "Standard"
    scene.cycles.samples, scene.cycles.use_denoising = samples, denoise
    flat = Image.new("RGBA", image.size, (128, 128, 255, 255))
    return Image.alpha_composite(flat, image).convert("RGB")


def _shoot_glow(scene):
    """Renders only glowing parts, or returns None when there are none."""
    things = [thing for thing in scene.objects if thing.type in ("MESH", "CURVE")]
    dark = [t for t in things if not any(m and m.name in GLOWS for m in t.data.materials)]
    if len(dark) == len(things):
        return None
    for thing in dark:
        thing.is_holdout = True
    strength = scene.world.node_tree.nodes["Background"].inputs["Strength"]
    before, strength.default_value = strength.default_value, 0
    suns = [thing for thing in scene.objects if thing.type == "LIGHT"]
    for sun in suns:
        sun.hide_render = True
    image = _shoot(scene)
    for thing in dark:
        thing.is_holdout = False
    for sun in suns:
        sun.hide_render = False
    strength.default_value = before
    return image


def cut(image, x0, z0, x1, z1):
    """Moves a rectangle, in meters from the lower left, out of an image that stands on the origin.
    Returns the image without it and a picture of the same size with only it."""
    area = (round(x0 * PIXELS_PER_METER), image.height - round(z1 * PIXELS_PER_METER),
            round(x1 * PIXELS_PER_METER), image.height - round(z0 * PIXELS_PER_METER))
    rest, part = image.copy(), Image.new(image.mode, image.size)
    part.paste(image.crop(area), area)
    rest.paste(Image.new(image.mode, (area[2] - area[0], area[3] - area[1])), area)
    return rest, part


def outlined(image, width=2):
    """Adds the thin dark outline that every free-standing sprite has."""
    alpha = np.asarray(image.split()[3]).astype(float) / 255
    padded = np.pad(alpha, width)
    height, wide = alpha.shape
    grown = alpha.copy()
    for y in range(-width, width + 1):
        for x in range(-width, width + 1):
            if x * x + y * y <= width * width + 1:
                grown = np.maximum(
                    grown, padded[width + y : width + y + height, width + x : width + x + wide])
    ink = np.zeros((*alpha.shape, 4), np.uint8)
    ink[..., :3] = (5, 9, 11)
    ink[..., 3] = grown * 255
    return Image.alpha_composite(Image.fromarray(ink), image)


def save(folder, name, color, relief=None, glow=None):
    """Saves a sprite as name.png, with name_relief.png and name_glow.png when it has them."""
    target = GAME / folder
    target.mkdir(parents=True, exist_ok=True)
    for suffix, image in (("", color), ("_relief", relief), ("_glow", glow)):
        if image is not None:
            image.save(target / f"{name}{suffix}.png", optimize=True)
