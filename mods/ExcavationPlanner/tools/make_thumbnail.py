"""Draws thumbnail.png for the mod list. Usage: python tools/make_thumbnail.py (needs Pillow and Windows fonts)"""
import random
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

SIZE = 512
SCALE = 3  # Draw larger, then shrink for smooth edges.
W, H = 21 * SCALE, 11 * SCALE  # Half width and half height of a block's top face.
DEPTH = 23 * SCALE
GRID = 9
ORIGIN = (SIZE * SCALE // 2, 128 * SCALE)

random.seed(7)
image = Image.new("RGB", (SIZE * SCALE, SIZE * SCALE))
draw = ImageDraw.Draw(image)
for y in range(SIZE * SCALE):
    t = y / (SIZE * SCALE)
    draw.line([(0, y), (SIZE * SCALE, y)], fill=(int(24 + 16 * t), int(32 + 18 * t), int(44 + 20 * t)))


def shade(color, factor):
    return tuple(max(0, min(255, int(c * factor))) for c in color)


def block(x, y, z, color):
    cx = ORIGIN[0] + (x - y) * W
    cy = ORIGIN[1] + (x + y) * H - z * DEPTH
    color = shade(color, random.uniform(0.93, 1.07))
    line = shade(color, 0.45)
    top = [(cx, cy - H), (cx + W, cy), (cx, cy + H), (cx - W, cy)]
    left = [(cx - W, cy), (cx, cy + H), (cx, cy + H + DEPTH), (cx - W, cy + DEPTH)]
    right = [(cx + W, cy), (cx, cy + H), (cx, cy + H + DEPTH), (cx + W, cy + DEPTH)]
    for points, factor in ((left, 0.75), (right, 0.55), (top, 1.0)):
        draw.polygon(points, fill=shade(color, factor), outline=line, width=SCALE)


GRASS, DIRT, STONE = (112, 158, 82), (142, 102, 70), (122, 126, 134)
ORE = (255, 140, 30)
ore = {(x, y): 1 for x in range(3, 8) for y in range(3, 8) if (x, y) not in ((3, 3), (3, 7), (7, 3), (7, 7))}
ore.update({(x, y): 2 for x in range(4, 7) for y in range(4, 6)})

for total in range(2 * GRID - 1):
    for x in range(GRID):
        y = total - x
        if not 0 <= y < GRID:
            continue
        # The two front sides are left open so that the bottom of the pit is visible.
        height = {0: 4, 1: 2}.get(min(x, y), 0)
        for z in range(height + 1):
            block(x, y, z, GRASS if z == 4 else DIRT if z >= 2 else STONE)
        for z in range(1, ore.get((x, y), 0) + 1):
            block(x, y, z, ORE)

image = image.resize((SIZE, SIZE), Image.LANCZOS)
draw = ImageDraw.Draw(image)
font = ImageFont.truetype("ariblk.ttf", 50)
for text, y, color in (("EXCAVATION", 400, (255, 255, 255)), ("PLANNER", 454, ORE)):
    draw.text((SIZE // 2, y), text, font=font, fill=color, anchor="mm", stroke_width=5, stroke_fill=(16, 20, 28))
image.save(Path(__file__).resolve().parent.parent / "thumbnail.png", optimize=True)
