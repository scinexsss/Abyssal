"""Draws models as illustrations: local color, one directional light in two soft tones, and fine ink
where shapes and materials end. Blender renders each of these separately and they are put together here.
"""

import math
import tempfile

import bpy
import numpy as np
from mathutils import Vector
from PIL import Image

import studio

# Pictures are drawn this many times larger than they are saved, which keeps the lines fine and even.
OVERSIZE = 3
# Pixels of a meter in the saved pictures of people, twice those of the base. It keeps faces sharp up close.
PIXELS_PER_METER = 256
LIGHT = (-0.34, -0.80, 0.78)
INK = np.array((0.055, 0.060, 0.070))
# The light from behind that sets people apart from dark rooms and water.
RIM = np.array((0.80, 0.30, 0.52))

# Color of the light left in shade, where light turns into shade, and in creases, as shares of the full light.
SHADE = np.array((0.40, 0.45, 0.60))
TURNING = np.array((1.10, 0.93, 0.86))
CREASE = np.array((0.52, 0.48, 0.55))
RIM_COLOR = np.array((0.62, 0.80, 0.86))


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _passes.clear()
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.use_denoising = False
    scene.cycles.use_adaptive_sampling = False
    scene.cycles.max_bounces = 1
    scene.cycles.transparent_max_bounces = 32
    scene.cycles.seed = 1
    scene.render.use_persistent_data = True
    # Every picture samples the middle of a pixel, so that they all fit together exactly.
    scene.cycles.filter_width = 0.01
    scene.render.film_transparent = True
    scene.view_settings.view_transform = "Raw"
    scene.render.image_settings.file_format = "OPEN_EXR"
    light = bpy.data.lights.new("Key", "SUN")
    light.energy, light.angle = math.pi, math.radians(5)
    key = bpy.data.objects.new("Key", light)
    key.rotation_euler = Vector(LIGHT).to_track_quat("Z", "Y").to_euler()
    bpy.context.collection.objects.link(key)


_passes = {}


# Materials from this number on are parts of a face, which get no ink between them. The second
# is a beard and the third the eyes.
FACE = 50


def surface(number, color, picture=None, folds=None, opacity=None, fold_strength=1.0, seen=None, one_sided=False):
    """A material that can show each of its properties by itself.

    `number` tells it apart from the others, `picture` and `folds` are texture files, `opacity` is a
    texture whose alpha cuts the surface, and `seen` names a point attribute that does the same. The
    inside of a one-sided surface is clear.
    """
    made = bpy.data.materials.new(f"Surface{number}")
    made.use_nodes = True
    nodes, links = made.node_tree.nodes, made.node_tree.links
    nodes.clear()

    def texture(path, plain):
        node = nodes.new("ShaderNodeTexImage")
        node.image = bpy.data.images.load(str(path), check_existing=True)
        if plain:
            node.image.colorspace_settings.name = "Non-Color"
        return node

    def emission(source):
        node = nodes.new("ShaderNodeEmission")
        if isinstance(source, bpy.types.NodeSocket):
            links.new(source, node.inputs["Color"])
        else:
            node.inputs["Color"].default_value = (*source, 1)
        return node.outputs[0]

    shapes = nodes.new("ShaderNodeNewGeometry")
    direction = shapes.outputs["Normal"]
    if folds:
        bent = nodes.new("ShaderNodeNormalMap")
        bent.inputs["Strength"].default_value = fold_strength
        links.new(texture(folds, True).outputs["Color"], bent.inputs["Color"])
        direction = bent.outputs["Normal"]

    lit = nodes.new("ShaderNodeBsdfDiffuse")
    lit.inputs["Color"].default_value = (1, 1, 1, 1)
    links.new(direction, lit.inputs["Normal"])

    crease = nodes.new("ShaderNodeAmbientOcclusion")
    crease.samples = 1
    crease.inputs["Distance"].default_value = 0.09
    links.new(direction, crease.inputs["Normal"])

    halved = nodes.new("ShaderNodeVectorMath")
    halved.operation = "MULTIPLY_ADD"
    halved.inputs[1].default_value = halved.inputs[2].default_value = (0.5, 0.5, 0.5)
    links.new(direction, halved.inputs[0])

    # Number, distance from the viewer, and how squarely the surface faces the viewer.
    place = nodes.new("ShaderNodeSeparateXYZ")
    links.new(shapes.outputs["Position"], place.inputs[0])
    label = nodes.new("ShaderNodeCombineXYZ")
    label.inputs[0].default_value = number
    links.new(place.outputs["Y"], label.inputs[1])

    shaders = {
        "color": emission(texture(picture, True).outputs["Color"] if picture else color),
        "light": lit.outputs[0],
        "crease": emission(crease.outputs["Color"]),
        "normal": emission(halved.outputs[0]),
        "label": emission(label.outputs[0]),
    }
    cuts = []
    if opacity:
        cuts.append(texture(opacity, False).outputs["Alpha"])
    if seen:
        attribute = nodes.new("ShaderNodeAttribute")
        attribute.attribute_name = seen
        cuts.append(attribute.outputs["Fac"])
    if one_sided:
        outside = nodes.new("ShaderNodeMath")
        outside.operation = "SUBTRACT"
        outside.inputs[0].default_value = 1
        links.new(shapes.outputs["Backfacing"], outside.inputs[1])
        cuts.append(outside.outputs[0])
    output = nodes.new("ShaderNodeOutputMaterial")
    if cuts:
        cut = cuts[0]
        for other in cuts[1:]:
            both = nodes.new("ShaderNodeMath")
            both.operation = "MULTIPLY"
            links.new(cut, both.inputs[0])
            links.new(other, both.inputs[1])
            cut = both.outputs[0]
        solid = nodes.new("ShaderNodeMath")
        solid.operation = "GREATER_THAN"
        solid.inputs[1].default_value = 0.5
        links.new(cut, solid.inputs[0])
        clear = nodes.new("ShaderNodeBsdfTransparent")
        for name, shader in shaders.items():
            mix = nodes.new("ShaderNodeMixShader")
            links.new(solid.outputs[0], mix.inputs[0])
            links.new(clear.outputs[0], mix.inputs[1])
            links.new(shader, mix.inputs[2])
            shaders[name] = mix.outputs[0]
    _passes[made.name] = (made, output, shaders)
    return made


def _shoot(name, samples):
    for made, output, shaders in _passes.values():
        made.node_tree.links.new(shaders[name], output.inputs["Surface"])
    scene = bpy.context.scene
    scene.cycles.samples = samples
    with tempfile.NamedTemporaryFile(suffix=".exr") as file:
        scene.render.filepath = file.name
        bpy.ops.render.render(write_still=True)
        loaded = bpy.data.images.load(file.name)
        loaded.colorspace_settings.name = "Non-Color"
        pixels = np.empty(len(loaded.pixels), np.float32)
        loaded.pixels.foreach_get(pixels)
        pixels = pixels.reshape(loaded.size[1], loaded.size[0], 4)[::-1].copy()
        bpy.data.images.remove(loaded)
    return pixels


def blurred(values, radius):
    """A Gaussian blur of an array of numbers."""
    reach = max(1, math.ceil(radius * 2.5))
    weights = np.exp(-0.5 * (np.arange(-reach, reach + 1) / radius) ** 2)
    weights /= weights.sum()
    for axis in (0, 1):
        padded = np.pad(values, [(reach, reach) if a == axis else (0, 0) for a in range(values.ndim)], "edge")
        values = sum(w * np.take(padded, range(i, i + values.shape[axis]), axis) for i, w in enumerate(weights))
    return values


def step(low, high, values):
    share = np.clip((values - low) / (high - low), 0, 1)
    return share * share * (3 - 2 * share)


def render(area, density, tints):
    """Everything known about what is seen in `area` (left, bottom, right, top in meters)."""
    whole, area = area, _occupied(area, density)
    x0, z0, x1, z1 = area
    scene = bpy.context.scene
    camera = bpy.data.cameras.new("Camera")
    camera.type, camera.ortho_scale = "ORTHO", max(x1 - x0, z1 - z0)
    holder = bpy.data.objects.new("Camera", camera)
    holder.location = ((x0 + x1) / 2, -20, (z0 + z1) / 2)
    holder.rotation_euler = (math.pi / 2, 0, 0)
    bpy.context.collection.objects.link(holder)
    scene.camera = holder
    scene.render.resolution_x = round((x1 - x0) * density * OVERSIZE)
    scene.render.resolution_y = round((z1 - z0) * density * OVERSIZE)
    shots = {name: _shoot(name, samples) for name, samples in
             (("color", 1), ("light", 12), ("crease", 24), ("normal", 1), ("label", 1))}
    bpy.data.objects.remove(holder)
    drawn = _illustrate(shots, density * OVERSIZE, tints)
    edges = [round(side * density) * OVERSIZE for side in
             (whole[3] - z1, z0 - whole[1], x0 - whole[0], whole[2] - x1)]
    return {name: np.pad(values, (edges[:2], edges[2:], (0, 0))[: values.ndim]) for name, values in drawn.items()}


def _occupied(area, density):
    """The part of an area that the models reach, with a margin, on whole pixels. Saves drawing what is empty."""
    bpy.context.view_layer.update()
    low, high = np.array(area[:2]), np.array(area[2:])
    points = []
    for thing in bpy.context.scene.objects:
        held = [slot.material.name for slot in thing.material_slots]
        if thing.type in ("MESH", "CURVE") and "Holdout" not in held:
            points.append(np.array([thing.matrix_world @ Vector(corner) for corner in thing.bound_box])[:, [0, 2]])
    points = np.concatenate(points)
    first = low + np.floor((points.min(0) - 0.04 - low).clip(0) * density) / density
    last = high - np.floor((high - points.max(0) - 0.04).clip(0) * density) / density
    return (*first, *last)


def _illustrate(shots, scale, tints):
    alpha = (shots["color"][..., 3] > 0.5).astype(float)
    number = np.round(shots["label"][..., 0]).astype(int) * (alpha > 0)
    depth = np.where(alpha > 0, shots["label"][..., 1], 5)
    color = shots["color"][..., :3].astype(float)

    # Textures keep only their broad changes, recolored: paint instead of photographed cloth.
    for which, (tint, contrast) in tints.items():
        here = number == which
        if not here.any():
            continue
        weight = blurred(here.astype(float), 0.004 * scale) + 1e-6
        smooth = blurred(color * here[..., None], 0.004 * scale) / weight[..., None]
        if tint is None:
            color[here] = smooth[here]
        else:
            tone = smooth @ (0.3, 0.59, 0.11)
            usual = max(np.median(tone[here]), 0.02)
            color[here] = np.array(tint) * ((tone[here] / usual).clip(0.3, 2.2) ** contrast)[:, None]

    beard = number == FACE + 1
    if beard.any():
        # Hair thins out into the skin around it, in strokes that run down.
        skin = (number == FACE) | beard
        near = blurred(beard.astype(float), 0.007 * scale) / np.maximum(blurred(skin.astype(float), 0.007 * scale), 1e-3)
        rough = np.random.default_rng(1).normal(size=number.shape)
        for _ in range(round(0.006 * scale)):
            rough = (rough + np.roll(rough, 1, 0)) / 2
        rough /= rough.std()
        bare = blurred(color * (number == FACE)[..., None], 0.02 * scale)
        bare /= np.maximum(blurred((number == FACE).astype(float), 0.02 * scale), 1e-3)[..., None]
        thick = step(0.25, 0.80, near + 0.10 * rough)[..., None] * 0.9
        hair = np.median(color[beard], 0) * (1 + 0.10 * rough[..., None])
        plain = np.where(beard[..., None], bare, color)
        color = np.where(skin[..., None], plain * (1 - thick) + hair * thick, color)
        number = np.where(beard, FACE, number)

    normal = blurred(shots["normal"][..., :3] * alpha[..., None], 0.0025 * scale) * 2 - alpha[..., None]
    skin = number >= FACE
    light = blurred(shots["light"][..., 0], 0.0035 * scale)
    lit = step(0.24, 0.40, light)
    tone = (0.90 * lit + 0.10 * step(0.55, 0.95, light))[..., None]
    crease = step(0.30, 0.85, blurred(shots["crease"][..., 0], 0.004 * scale))[..., None]
    # Eyes keep their own light, or they would be lost under the brows at the size of the game.
    eyes = number == FACE + 2
    tone[eyes] = crease[eyes] = 1
    turning = (4 * lit * (1 - lit))[..., None] * np.where(skin, 1.0, 0.45)[..., None]
    painted = color * (SHADE + (1 - SHADE) * tone) * (CREASE + (1 - CREASE) * crease)
    painted *= 1 + (TURNING - 1) * turning

    grazing = 1 + normal[..., 1]
    rim = step(0.42, 0.62, grazing) * step(0.25, 0.55, normal @ RIM) * step(0.35, 0.8, crease[..., 0]) * ~eyes
    painted += (RIM_COLOR * (0.10 + 0.45 * color)) * rim[..., None]

    ink = _ink(number, depth, alpha, scale)[..., None]
    painted = painted * (1 - ink) + _line(painted) * ink
    return {"color": painted, "alpha": alpha, "normal": shots["normal"][..., :3]}


def _line(color):
    """The color of a line on a surface: a deeper, richer version of its own."""
    gray = color.mean(-1, keepdims=True)
    return np.clip(gray + (color - gray) * 1.25, 0, 1) * 0.34 + INK * 0.25


def _ink(number, depth, alpha, scale):
    """Fine lines where something nearer ends, and fainter ones between materials."""
    number = np.minimum(number, FACE)
    face = number == FACE
    nearer, between = np.zeros(number.shape), np.zeros(number.shape)
    for y, x in ((0, 1), (0, -1), (1, 0), (-1, 0)):
        other = np.roll(depth, (y, x), (0, 1))
        inside = (alpha > 0) & (other < 4)
        nearer = np.maximum(nearer, (other - depth > np.where(face, 0.045, 0.026)) & inside)
        between = np.maximum(between, (np.roll(number, (y, x), (0, 1)) != number) & inside)
    width = 0.0016 * scale
    lines = np.maximum(nearer, 0.6 * between)
    return np.minimum(1, blurred(lines, width) * width * 2.4) * (alpha > 0)


def holdout():
    """A material that hides what is behind it and leaves the picture clear there."""
    made = bpy.data.materials.new("Holdout")
    made.use_nodes = True
    nodes, links = made.node_tree.nodes, made.node_tree.links
    nodes.clear()
    shader = nodes.new("ShaderNodeHoldout")
    links.new(shader.outputs[0], nodes.new("ShaderNodeOutputMaterial").inputs["Surface"])
    return made


def _reduce(values):
    height, width = values.shape[0] // OVERSIZE, values.shape[1] // OVERSIZE
    return values.reshape(height, OVERSIZE, width, OVERSIZE, -1).mean((1, 3))


def finish(drawn, fade=None, edge=1.0):
    """Brings a drawing down to its saved size and returns its color and relief.

    `fade` is the share of each point that stays, and `edge` how strong the dark contour around it is.
    """
    alpha, color = drawn["alpha"], drawn["color"]
    fade = np.ones_like(alpha) if fade is None else np.broadcast_to(fade, alpha.shape)
    # Less than one pixel of ink, and none where the layer runs on into another.
    contour = np.clip(blurred(alpha, OVERSIZE * 0.5) * 2.4, 0, 1) * (1 - alpha) * 0.8 * fade ** 2 * edge
    share = _reduce(alpha * fade + contour)
    flat = _reduce((color * (alpha * fade)[..., None]) + INK * 0.6 * contour[..., None]) / np.maximum(share, 1e-6)
    picture = np.concatenate([np.clip(flat, 0, 1), share], -1)

    plain = np.array((0.5, 0.0, 0.5))
    facing = np.where(alpha[..., None] > 0, drawn["normal"], plain)
    facing = _reduce(blurred(facing, OVERSIZE * 0.8)) * 2 - 1
    relief = np.stack([facing[..., 0], facing[..., 2], -facing[..., 1]], -1) * 0.5 + 0.5
    return (Image.fromarray((picture * 255).round().astype(np.uint8), "RGBA"),
            Image.fromarray((np.clip(relief, 0, 1) * 255).round().astype(np.uint8), "RGB"))


def smoothed(drawn, radius):
    """Rounds the edges of a drawing over `radius` meters, for hair cut out by a coarse texture."""
    scale = PIXELS_PER_METER * OVERSIZE * radius
    alpha = drawn["alpha"]
    near = blurred(alpha, scale)
    around = blurred(drawn["color"] * alpha[..., None], scale) / np.maximum(near, 1e-3)[..., None]
    color = np.where(alpha[..., None] > 0, drawn["color"], around)
    return {**drawn, "color": color, "alpha": step(0.35, 0.65, near)}


def save(folder, name, drawn, fade=None, edge=1.0):
    studio.save(folder, name, *finish(drawn, fade, edge))


def save_sheet(folder, name, frames, columns):
    """Saves finished frames of equal size in one picture, row by row."""
    wide, high = frames[0][0].size
    for index, suffix in enumerate(("", "_relief")):
        sheet = Image.new(frames[0][index].mode, (columns * wide, math.ceil(len(frames) / columns) * high))
        for i, frame in enumerate(frames):
            sheet.paste(frame[index], (i % columns * wide, i // columns * high))
        studio.save(folder, name + suffix, sheet)
