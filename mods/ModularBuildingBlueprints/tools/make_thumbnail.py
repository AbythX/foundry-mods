"""Draws thumbnail.png for the mod list. Usage: python tools/make_thumbnail.py (needs Pillow and Windows fonts)"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

SIZE = 512
SCALE = 3  # Draw larger, then shrink for smooth edges.
W, H, DEPTH = 17 * SCALE, 9 * SCALE, 19 * SCALE  # Half width and half height of a block's top face, and its height.
BACKGROUND, GRID_LINE = (18, 44, 84), (34, 68, 118)
STEEL, ORANGE, GHOST = (150, 158, 170), (255, 140, 30), (120, 205, 255)

image = Image.new("RGB", (SIZE * SCALE, SIZE * SCALE), BACKGROUND)
draw = ImageDraw.Draw(image, "RGBA")
for i in range(0, SIZE * SCALE, 32 * SCALE):
    draw.line([(i, 0), (i, SIZE * SCALE)], fill=GRID_LINE, width=SCALE)
    draw.line([(0, i), (SIZE * SCALE, i)], fill=GRID_LINE, width=SCALE)


def shade(color, factor):
    return tuple(int(c * factor) for c in color)


def block(origin, x, y, z, color, ghost=False):
    cx = origin[0] * SCALE + (x - y) * W
    cy = origin[1] * SCALE + (x + y) * H - z * DEPTH
    top = [(cx, cy - H), (cx + W, cy), (cx, cy + H), (cx - W, cy)]
    left = [(cx - W, cy), (cx, cy + H), (cx, cy + H + DEPTH), (cx - W, cy + DEPTH)]
    right = [(cx + W, cy), (cx, cy + H), (cx, cy + H + DEPTH), (cx + W, cy + DEPTH)]
    for points, factor in ((left, 0.75), (right, 0.55), (top, 1.0)):
        fill = (*shade(color, factor), 70) if ghost else shade(color, factor)
        draw.polygon(points, fill=fill, outline=color if ghost else shade(color, 0.35), width=SCALE)


def base(origin, ghost):
    for total in range(9):
        for x in range(5):
            y = total - x
            if 0 <= y < 5:
                block(origin, x, y, 0, GHOST if ghost else STEEL, ghost)


def building(origin, ghost):
    base(origin, ghost)
    for z in range(1, 6):
        for x, y in ((1, 1), (2, 1), (1, 2), (3, 1), (2, 2), (1, 3), (3, 2), (2, 3), (3, 3)):
            if z < 4 or (x, y) == (2, 2):
                block(origin, x, y, z, GHOST if ghost else ORANGE, ghost)


# The finished building, a base with a tower of modules, and its copy.
building((140, 235), ghost=False)
building((372, 235), ghost=True)
draw.line([(236 * SCALE, 205 * SCALE), (268 * SCALE, 205 * SCALE)], fill=(255, 255, 255), width=7 * SCALE)
draw.polygon([(264 * SCALE, 190 * SCALE), (288 * SCALE, 205 * SCALE), (264 * SCALE, 220 * SCALE)], fill=(255, 255, 255))

image = image.resize((SIZE, SIZE), Image.LANCZOS)
draw = ImageDraw.Draw(image)
font = ImageFont.truetype("ariblk.ttf", 40)
for text, y, color in (("MODULAR BUILDING", 402, ORANGE), ("BLUEPRINTS", 456, (255, 255, 255))):
    draw.text((SIZE // 2, y), text, font=font, fill=color, anchor="mm", stroke_width=5, stroke_fill=(10, 22, 44))
image.save(Path(__file__).resolve().parent.parent / "thumbnail.png", optimize=True)
