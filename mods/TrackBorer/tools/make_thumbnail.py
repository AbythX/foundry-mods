"""Draws thumbnail.png for the mod list. Usage: python tools/make_thumbnail.py (needs Pillow and Windows fonts)"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

SIZE = 512
SCALE = 3  # Draw larger, then shrink for smooth edges.
BACKGROUND, GRID_LINE = (18, 44, 84), (34, 68, 118)
STEEL, DARK, ORANGE, ROCK, WHITE = (150, 158, 170), (60, 66, 78), (255, 140, 30), (92, 82, 76), (255, 255, 255)

image = Image.new("RGB", (SIZE * SCALE, SIZE * SCALE), BACKGROUND)
draw = ImageDraw.Draw(image)


def box(x0, y0, x1, y1, color):
    draw.rectangle([x0 * SCALE, y0 * SCALE, x1 * SCALE, y1 * SCALE], fill=color)


def polygon(points, color):
    draw.polygon([(x * SCALE, y * SCALE) for x, y in points], fill=color)


for i in range(0, SIZE, 32):
    box(i, 0, i + 0.7, SIZE, GRID_LINE)
    box(0, i, SIZE, i + 0.7, GRID_LINE)

# The rock with the start of the tunnel, and the track up to the drill.
box(330, 60, 512, 370, ROCK)
box(330, 150, 420, 312, BACKGROUND)
for x in range(8, 410, 28):
    box(x, 312, x + 16, 322, DARK)
box(0, 302, 420, 312, STEEL)

# Wagon, engine and drill.
box(20, 205, 150, 285, STEEL)
box(150, 262, 170, 272, DARK)
box(170, 170, 340, 285, ORANGE)
box(280, 188, 325, 222, BACKGROUND)
for x in (45, 125, 200, 300):
    draw.ellipse([(x - 17) * SCALE, 270 * SCALE, (x + 17) * SCALE, 304 * SCALE], fill=DARK)
box(340, 178, 356, 282, DARK)
polygon([(356, 165), (356, 295), (432, 230)], STEEL)
for x in (368, 388, 408):
    half = 65 * (432 - x) / 76
    polygon([(x, 230 - half), (x + 7, 230 - half + 6), (x - 5, 230 + half), (x - 12, 230 + half)], DARK)

image = image.resize((SIZE, SIZE), Image.LANCZOS)
draw = ImageDraw.Draw(image)
for text, y, size, color in (("TRACK BORER", 415, 52, ORANGE), ("DIG AND LAY TRACK", 470, 32, WHITE)):
    font = ImageFont.truetype("ariblk.ttf", size)
    draw.text((SIZE // 2, y), text, font=font, fill=color, anchor="mm", stroke_width=5, stroke_fill=(10, 22, 44))
image.save(Path(__file__).resolve().parent.parent / "thumbnail.png")
