"""Makes the interface's picture of each solid from the art that the game draws it with.

Run it after changing that art: python art/make_material_icons.py
"""

from pathlib import Path

from PIL import Image

UI = Path(__file__).resolve().parents[1] / "game" / "ui" / "materials"
WORLD = UI.parents[1] / "world"
SIZE = 128

# Layout of the hull sheet, as in art/drawing/structure.py: quarters of 64 pixels in cells of 96.
CELL, MARGIN, QUARTER, VARIANTS = 96, 16, 64, 8
FREE_STANDING, PLAIN = 10, 3

# Layout of the trim sheet: cells of 160 around a quarter, with the lamps in the second row.
TRIM_CELL, TRIM_REACH = 160, 48


def ground(name):
    """A cut of the surface, enlarged a little so that its pattern still reads at this size."""
    return Image.open(WORLD / "textures" / f"{name}.png").convert("RGBA").crop((0, 0, 150, 150)).resize((SIZE, SIZE), Image.LANCZOS)


def block(has_lamp):
    """A single tile of structure with nothing around it."""
    sheet = Image.open(WORLD / "hull" / "pieces.png").convert("RGBA")
    icon = Image.new("RGBA", (SIZE, SIZE))
    for corner in range(4):
        x, y = FREE_STANDING * CELL + MARGIN, (corner * VARIANTS + PLAIN) * CELL + MARGIN
        piece = sheet.crop((x, y, x + QUARTER, y + QUARTER))
        icon.alpha_composite(piece, (corner % 2 * QUARTER, corner // 2 * QUARTER))

    for name in ("trim", "trim_glow") if has_lamp else ():
        trim = Image.open(WORLD / "hull" / f"{name}.png").convert("RGBA")
        for corner in (2, 3):
            x, y = corner * TRIM_CELL + TRIM_REACH, TRIM_CELL + TRIM_REACH
            icon.alpha_composite(trim.crop((x, y, x + QUARTER, y + QUARTER)), (corner % 2 * QUARTER, QUARTER))
    return icon


def main():
    UI.mkdir(parents=True, exist_ok=True)
    icons = {name: ground(name) for name in ("basalt", "dirt", "sand")}
    icons["steel"] = block(has_lamp=False)
    icons["lamp"] = block(has_lamp=True)
    for name, icon in icons.items():
        icon.save(UI / f"{name}.png", optimize=True)


if __name__ == "__main__":
    main()
