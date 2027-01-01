"""Makes the interface's picture of each solid from the art that the game draws it with.

Run it after changing that art: python art/make_material_icons.py
"""

from pathlib import Path

from PIL import Image

UI = Path(__file__).resolve().parents[1] / "game" / "ui" / "materials"
WORLD = UI.parents[1] / "world"
SIZE = 128

# Layout of the hull sheet, as in art/blender/structure.py: quarters of 64 pixels in cells of 96.
CELL, MARGIN, QUARTER, VARIANTS = 96, 16, 64, 4
FREE_STANDING, FLAT_LAMP, PLAIN = 10, 12, 1


def ground(name):
    """A cut of the surface, enlarged a little so that its pattern still reads at this size."""
    return Image.open(WORLD / "textures" / f"{name}.png").convert("RGBA").crop((0, 0, 150, 150)).resize((SIZE, SIZE), Image.LANCZOS)


def block(has_lamp):
    """A single tile of structure with nothing around it."""
    sheet = Image.open(WORLD / "hull" / "pieces.png").convert("RGBA")
    glow = Image.open(WORLD / "hull" / "pieces_glow.png").convert("RGBA")
    icon = Image.new("RGBA", (SIZE, SIZE))

    def add(source, column, corner, variant):
        x, y = column * CELL + MARGIN, (corner * VARIANTS + variant) * CELL + MARGIN
        piece = source.crop((x, y, x + QUARTER, y + QUARTER))
        icon.alpha_composite(piece, (corner % 2 * QUARTER, corner // 2 * QUARTER))

    for corner in range(4):
        add(sheet, FREE_STANDING, corner, PLAIN)
    if has_lamp:
        for corner in (2, 3):
            add(sheet, FLAT_LAMP, corner, 0)
            add(glow, FLAT_LAMP, corner, 0)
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
