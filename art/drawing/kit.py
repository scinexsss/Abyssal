"""The drawing kit behind the base's flat art: shapes with an ink line, lit from above.

A shape is drawn with a color and a height. Once all shapes are drawn, the heights shade every edge
and give the relief map, so a mirrored shape is still lit from above. 128 pixels are one meter.
"""

import math
from pathlib import Path

import numpy as np
import skia
from PIL import Image

PIXELS_PER_METER = 128
INK = 4
GAME = Path(__file__).resolve().parents[2] / "game"

# What lamps shine on is drawn darker than it should look, because their light is stronger than 1. Under
# a lamp "ceramic" comes out as #C3C8C7 and "ivory" as #F3E1BF. The hull is lit by the ocean only.
COLORS = {
    "navy": "#20354F",
    "navy_light": "#2F4C6C",
    "navy_dark": "#142335",
    "slate": "#506577",
    "ceramic": "#8C9190",
    "ceramic_dark": "#6B7272",
    "panel": "#6E6B67",
    "panel_dark": "#4C4B4A",
    "graphite": "#252C32",
    "black": "#11161A",
    "amber": "#B98438",
    "rust": "#A85E2C",
    "cyan": "#69B8C1",
    "ivory": "#B5A88F",
    "concrete": "#8B8C88",
    "ink": "#080D13",
}


def rgba(color, alpha=1.0):
    text = COLORS.get(color, color).lstrip("#")
    r, g, b = (int(text[i:i + 2], 16) / 255 for i in (0, 2, 4))
    return skia.Color4f(r, g, b, alpha)


def rect(x0, y0, x1, y1, radius=0):
    return skia.Path().addRRect(skia.RRect.MakeRectXY(skia.Rect(x0, y0, x1, y1), radius, radius))


def polygon(*points):
    return skia.Path().addPoly([skia.Point(*p) for p in points], True)


def chamfered(x0, y0, x1, y1, cut, corners="abcd"):
    """A rectangle with cut corners: a top left, b top right, c bottom right, d bottom left."""
    a, b, c, d = (cut if name in corners else 0 for name in "abcd")
    return polygon((x0 + a, y0), (x1 - b, y0), (x1, y0 + b), (x1, y1 - c),
                   (x1 - c, y1), (x0 + d, y1), (x0, y1 - d), (x0, y0 + a))


def circle(x, y, radius):
    return skia.Path().addCircle(x, y, radius)


def line(*points):
    path = skia.Path()
    path.moveTo(*points[0])
    for point in points[1:]:
        path.lineTo(*point)
    return path


def pipe_path(points, bend):
    """A line whose corners are rounded."""
    path = skia.Path()
    path.moveTo(*points[0])
    for here, after in zip(points[1:-1], points[2:]):
        path.arcTo(*here, *after, bend)
    path.lineTo(*points[-1])
    return path


def thick(path, width, cap=skia.Paint.kButt_Cap):
    """The outline of a line of some width, as a shape."""
    paint = skia.Paint(Style=skia.Paint.kStroke_Style, StrokeWidth=width, StrokeCap=cap,
                       StrokeJoin=skia.Paint.kRound_Join)
    result = skia.Path()
    paint.getFillPath(path, result)
    return skia.Simplify(result)


def noise(width, height, cell, seed):
    """Smooth noise from 0 to 1 whose sides meet, so that it can repeat."""
    rng = np.random.default_rng(seed)
    cells = (max(1, round(height / cell[1])), max(1, round(width / cell[0])))
    grid = rng.random(cells)
    y, x = np.arange(height) * cells[0] / height, np.arange(width) * cells[1] / width
    y0, x0 = y.astype(int), x.astype(int)
    fy, fx = (y - y0)[:, None], (x - x0)[None]
    fy, fx = fy * fy * (3 - 2 * fy), fx * fx * (3 - 2 * fx)
    y1, x1 = (y0 + 1) % cells[0], (x0 + 1) % cells[1]
    top = grid[y0][:, x0] * (1 - fx) + grid[y0][:, x1] * fx
    bottom = grid[y1][:, x0] * (1 - fx) + grid[y1][:, x1] * fx
    return top * (1 - fy) + bottom * fy


def blurred(field, sigma):
    radius = math.ceil(sigma * 3)
    kernel = np.exp(-0.5 * (np.arange(-radius, radius + 1) / sigma) ** 2)
    kernel /= kernel.sum()
    for axis in (0, 1):
        pad = [(0, 0)] * field.ndim
        pad[axis] = (radius, radius)
        wide = np.pad(field, pad, mode="edge")
        field = np.apply_along_axis(lambda row: np.convolve(row, kernel, "valid"), axis, wide)
    return field


class Drawing:
    """A picture in the making: color, height, ink and glow."""

    def __init__(self, width, height):
        self.width, self.height = width, height
        info = skia.ImageInfo.Make(width, height, skia.kRGBA_F32_ColorType, skia.kPremul_AlphaType)
        self._surfaces = {name: skia.Surface.MakeRaster(info) for name in ("color", "relief", "ink", "glow")}
        self._canvases = {name: surface.getCanvas() for name, surface in self._surfaces.items()}

    def _each(self, call):
        for canvas in self._canvases.values():
            call(canvas)

    def save(self):
        self._each(lambda c: c.save())

    def restore(self):
        self._each(lambda c: c.restore())

    def translate(self, x, y):
        self._each(lambda c: c.translate(x, y))

    def concat(self, *nine):
        self._each(lambda c: c.concat(skia.Matrix.MakeAll(*nine)))

    def clip(self, path):
        self._each(lambda c: c.clipPath(path, doAntiAlias=False))

    def shape(self, path, color, height=1.0, ink=INK, alpha=1.0, slope=None, fade=None):
        """Fills a shape and draws its ink line, hiding what is under it.

        `slope` is (start, end, height at start, height at end), for surfaces that curve or lean.
        `fade` is (start, end, other color), for a change of color across the shape.
        """
        fill = skia.Paint(AntiAlias=True, Color4f=rgba(color, alpha))
        if fade:
            start, end, other = fade
            fill.setShader(skia.GradientShader.MakeLinear(
                [skia.Point(*start), skia.Point(*end)], [rgba(color).toColor(), rgba(other).toColor()]))
        self._canvases["color"].drawPath(path, fill)
        level = skia.Paint(AntiAlias=True, Color4f=skia.Color4f(height / 8, height / 8, height / 8, alpha))
        if slope:
            start, end, first, last = slope
            shades = [skia.Color4f(h / 8, h / 8, h / 8, 1).toColor() for h in (first, last)]
            level.setShader(skia.GradientShader.MakeLinear([skia.Point(*start), skia.Point(*end)], shades))
        self._canvases["relief"].drawPath(path, level)
        self._canvases["ink"].drawPath(path, skia.Paint(AntiAlias=True, BlendMode=skia.BlendMode.kClear))
        if ink:
            self.ink(path, ink)

    def ink(self, path, width=INK, alpha=1.0, color="ink"):
        self._canvases["ink"].drawPath(path, skia.Paint(
            AntiAlias=True, Style=skia.Paint.kStroke_Style, StrokeWidth=width, Color4f=rgba(color, alpha),
            StrokeJoin=skia.Paint.kRound_Join, StrokeCap=skia.Paint.kRound_Cap))

    def groove(self, *points, width=3, alpha=0.7):
        """A seam between plates."""
        self.ink(line(*points), width, alpha)

    def shade(self, path, alpha, blur=0, color="ink"):
        """Darkens, or tints, part of what is drawn so far. Used for contact shadows and stains."""
        paint = skia.Paint(AntiAlias=True, Color4f=rgba(color, alpha))
        if blur:
            paint.setMaskFilter(skia.MaskFilter.MakeBlur(skia.kNormal_BlurStyle, blur))
        paint.setBlendMode(skia.BlendMode.kSrcATop)
        self._canvases["color"].drawPath(path, paint)

    def light(self, path, color, core="#FFF6DC", halo=10, blur=3):
        """Something that gives light: a bright core, its color and a soft halo."""
        canvas = self._canvases["glow"]
        if halo:
            canvas.drawPath(path, skia.Paint(AntiAlias=True, Color4f=rgba(color, 0.5),
                                            MaskFilter=skia.MaskFilter.MakeBlur(skia.kNormal_BlurStyle, halo)))
        canvas.drawPath(path, skia.Paint(AntiAlias=True, Color4f=rgba(color)))
        if core:
            bounds = path.getBounds()
            inset = min(bounds.width(), bounds.height()) * 0.28
            middle = rect(bounds.left() + inset, bounds.top() + inset, bounds.right() - inset, bounds.bottom() - inset, inset)
            canvas.save()
            canvas.clipPath(path, doAntiAlias=True)
            canvas.drawPath(middle, skia.Paint(AntiAlias=True, Color4f=rgba(core, 0.95),
                                              MaskFilter=skia.MaskFilter.MakeBlur(skia.kNormal_BlurStyle, blur)))
            canvas.restore()

    def _array(self, name):
        return self._surfaces[name].toarray(colorType=skia.kRGBA_F32_ColorType).astype(np.float64)

    def finish(self, seed=1, wear=1.0):
        """Returns color, relief and glow as arrays of rgba from 0 to 1."""
        color, ink, glow = self._array("color"), self._array("ink"), self._array("glow")
        height = self._array("relief")[..., 0] * 8
        fine, broad = blurred(height, 1.3), blurred(height, 5)
        right = np.gradient(fine, axis=1) + 0.5 * np.gradient(broad, axis=1)
        down = np.gradient(fine, axis=0) + 0.5 * np.gradient(broad, axis=0)

        # Light falls from above. A surface that rises downward faces up.
        lit = np.clip(down * 1.5 + right * 0.25, -1, 1)
        h, w = height.shape
        mottle = (noise(w, h, (90, 60), seed) - 0.5) * 0.14 + (noise(w, h, (22, 9), seed + 1) - 0.5) * 0.09 \
            + (noise(w, h, (4, 3), seed + 2) - 0.5) * 0.05
        rgb = color[..., :3]
        # Dirt stays in the low places beside higher parts, and in patches elsewhere.
        cavity = np.clip(blurred(height, 9) - height, 0, 1) * 0.28
        patches = np.clip(noise(w, h, (46, 70), seed + 3) + 0.5 * noise(w, h, (9, 14), seed + 4) - 0.85, 0, 1) * 0.35
        rgb = rgb * ((1 + wear * mottle) * (1 - cavity) * (1 - wear * patches))[..., None]
        rgb = np.where(lit[..., None] > 0,
                       rgb * (1 + 0.55 * lit[..., None]) + np.array([0.30, 0.31, 0.32]) * lit[..., None],
                       rgb * (1 + 0.62 * lit[..., None]))
        line_alpha = ink[..., 3:]
        alpha = color[..., 3:]
        rgb = rgb * (1 - line_alpha) + ink[..., :3] * line_alpha
        total = np.clip(alpha + line_alpha * (1 - alpha), 0, 1)
        picture = np.clip(np.concatenate([rgb, total], axis=2), 0, 1)
        flat = 1 - line_alpha[..., 0]
        relief = np.stack([0.5 - 0.5 * np.clip(right * 1.1, -1, 1) * flat,
                           0.5 + 0.5 * np.clip(down * 1.1, -1, 1) * flat,
                           np.ones_like(right), np.ones_like(right)], axis=2)
        return picture, relief, glow


def save(array, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray((np.clip(array, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").save(path, optimize=True)


def write(drawing, name, seed=1, wear=1.0, glow=False):
    """Saves a drawing in the game folder as <name>.png, <name>_relief.png and, if asked, <name>_glow.png."""
    picture, relief, light = drawing.finish(seed, wear)
    save(picture, GAME / f"{name}.png")
    save(relief, GAME / f"{name}_relief.png")
    if glow:
        save(light, GAME / f"{name}_glow.png")
