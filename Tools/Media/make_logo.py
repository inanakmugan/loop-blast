"""Makes the title picture of the web page's loading screen (Module 53).

Draws "Loop Blast" in two centred lines on a transparent background, larger than
on the cover so it stays sharp on a phone, and writes it cropped to
Assets/WebGLTemplates/LoopBlast/TemplateData/logo.png. The font, the outline and
the shadow are the cover's (taken from make_cover.py); the letter colours are
the title's own: one per letter, like the cubes of the game, with a darker lower
edge and a lighter top.

Usage, from the repository root:
    python Tools/Media/make_logo.py

Needs Pillow. Output is deterministic: the same inputs give the same file on
every run.
"""
import os
import sys

# No __pycache__ folder beside the scripts from the import below.
sys.dont_write_bytecode = True

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

import make_cover as cover

# ------------------------------------------------------------------ files
LOGO = "Assets/WebGLTemplates/LoopBlast/TemplateData/logo.png"

# ------------------------------------------------------------------ sizes
# The widest line with its outline. The soft shadow around it makes the picture about 800 wide, which is sharp at the
# most the page shows it, 400 CSS pixels at a pixel ratio of 2.
TITLE_WIDTH = 690
EDGE_HEIGHT = 5.8           # the lower edge of each letter, on the 2x cover's scale; 13 pixels here
CAPITAL_TOP = 0.78          # top of the capital letters above the baseline, as a share of the font size
GRADIENT_LENGTH = 2 / 3     # how far down the capital letters the light top reaches, as a share of their height
COLOR_SPREAD = 2            # pixels a letter's colour reaches past its shape, so the smoothed edge gets full colour

# ------------------------------------------------------------------ letter colours
CYAN = (77, 212, 244)
ORANGE = (255, 146, 43)
PINK = (247, 104, 184)
YELLOW = (255, 212, 59)
GREEN = (98, 214, 92)

# One colour per letter of cover.TITLE_LINES.
LETTER_COLORS = (
    (CYAN, ORANGE, PINK, YELLOW),
    (PINK, YELLOW, GREEN, CYAN, ORANGE),
)
EDGE_TINT = (60, 20, 90)    # mixed into a letter's colour for its lower edge
EDGE_TINT_AMOUNT = 0.38
LIGHT_TINT = (255, 255, 255)  # mixed into a letter's colour at the top of the capital letters
LIGHT_TINT_AMOUNT = 0.38


def load_font(size):
    return ImageFont.truetype(cover.FONT, size, layout_engine=ImageFont.Layout.BASIC)


def outline_box(font, line, stroke_width):
    """The box of one line with its outline, its baseline starting at (0, 0)."""
    draw = ImageDraw.Draw(Image.new("L", (1, 1), 0))
    return draw.textbbox((0, 0), line, font=font, anchor="ls", stroke_width=stroke_width)


def logo_scale():
    """How much larger than on the 2x cover the title is drawn."""
    font = load_font(cover.FONT_SIZE)
    boxes = [outline_box(font, line, cover.OUTLINE_WIDTH) for line in cover.TITLE_LINES]
    return TITLE_WIDTH / max(box[2] - box[0] for box in boxes)


def line_left(size, font, line):
    """Where a line starts, so that its letters are centred on the picture."""
    left, _, right, _ = outline_box(font, line, 0)
    return round((size[0] - left - right) / 2)


def title_mask(size, font, stroke_width, line_step, first_baseline, offset=(0, 0)):
    """The title as a mask, every line centred on the picture by its letters."""
    mask = Image.new("L", size, 0)
    draw = ImageDraw.Draw(mask)
    for index, line in enumerate(cover.TITLE_LINES):
        position = (line_left(size, font, line) + offset[0], first_baseline + index * line_step + offset[1])
        draw.text(position, line, font=font, fill=255, anchor="ls", stroke_width=stroke_width, stroke_fill=255)
    return mask


def letter_mask(size, font, line, index, baseline):
    """Where one letter's colour goes: the letter at its place in the line, a little wider than its shape."""
    mask = Image.new("L", size, 0)
    position = (line_left(size, font, line) + round(font.getlength(line[:index])), baseline)
    ImageDraw.Draw(mask).text(position, line[index], font=font, fill=255, anchor="ls", stroke_width=COLOR_SPREAD, stroke_fill=255)
    return mask


def mix(color, tint, amount):
    """The colour with this share of the tint in it."""
    return tuple(round(value + (other - value) * amount) for value, other in zip(color, tint))


def face_picture(size, color, top, length):
    """The colour of a letter's face: light down to the top of the capitals, then evenly to the plain colour."""
    picture = Image.new("RGB", size, color)
    draw = ImageDraw.Draw(picture)
    for y in range(top + length):
        amount = LIGHT_TINT_AMOUNT * min(1, 1 - (y - top) / length)
        draw.line((0, y, size[0], y), fill=mix(color, LIGHT_TINT, amount))
    return picture


def letter_layers(size, font, line_step, first_baseline):
    """The colours of the lower edges and of the faces, as two pictures the shape of the letters is cut from."""
    edges = Image.new("RGB", size)
    faces = Image.new("RGB", size)
    capital_height = CAPITAL_TOP * font.size
    for line_index, (line, colors) in enumerate(zip(cover.TITLE_LINES, LETTER_COLORS)):
        baseline = first_baseline + line_index * line_step
        for index, color in enumerate(colors):
            mask = letter_mask(size, font, line, index, baseline)
            edges.paste(mix(color, EDGE_TINT, EDGE_TINT_AMOUNT), (0, 0), mask)
            faces.paste(face_picture(size, color, baseline - round(capital_height), round(capital_height * GRADIENT_LENGTH)), (0, 0), mask)
    return edges, faces


def check_letter_colors():
    """Stops the script when the colours do not match the title's letters."""
    letters = [len(line) for line in cover.TITLE_LINES]
    colors = [len(line) for line in LETTER_COLORS]
    if letters != colors:
        sys.exit(f"LETTER_COLORS needs one colour per letter of {cover.TITLE_LINES}: the lines have {letters} letters but {colors} colours.")


def layer(color, mask):
    """One flat colour, as opaque as the mask."""
    return cut(Image.new("RGB", mask.size, color), mask)


def cut(colors, mask):
    """A picture of colours, as opaque as the mask."""
    picture = colors.convert("RGBA")
    picture.putalpha(mask)
    return picture


def make_logo():
    check_letter_colors()
    scale = logo_scale()
    font = load_font(round(cover.FONT_SIZE * scale))
    outline_width = round(cover.OUTLINE_WIDTH * scale)
    line_step = round(cover.LINE_STEP * scale)
    blur = cover.SHADOW_BLUR * scale
    shadow_offset = tuple(round(value * scale) for value in cover.SHADOW_OFFSET)

    # Room for the outline, the shadow and its blur on every side; the crop below takes the rest away.
    room = outline_width + max(abs(value) for value in shadow_offset) + round(blur * 4)
    first_baseline = room + round(cover.FONT_SIZE * scale)
    size = (TITLE_WIDTH + 2 * room, first_baseline + line_step * (len(cover.TITLE_LINES) - 1) + round(cover.FONT_SIZE * scale) + room)

    shadow = title_mask(size, font, outline_width, line_step, first_baseline, shadow_offset)
    shadow = shadow.filter(ImageFilter.GaussianBlur(blur)).point(lambda value: value * cover.SHADOW_OPACITY // 255)
    outline = title_mask(size, font, outline_width, line_step, first_baseline)
    # The font stroker leaves a small hole inside the "a" at this width; the narrower outlines fill it.
    for width in range(1, outline_width):
        outline = ImageChops.lighter(outline, title_mask(size, font, width, line_step, first_baseline))
    letters = title_mask(size, font, 0, line_step, first_baseline)
    # The face is the part of the letters still covered when they move up, so the edge shows under each stroke.
    raised = title_mask(size, font, 0, line_step, first_baseline, (0, -round(EDGE_HEIGHT * scale)))
    face = ImageChops.darker(letters, raised)
    edge_colors, face_colors = letter_layers(size, font, line_step, first_baseline)

    logo = layer(cover.SHADOW_COLOR, shadow)
    logo.alpha_composite(layer(cover.OUTLINE_COLOR, outline))
    logo.alpha_composite(cut(edge_colors, letters))
    logo.alpha_composite(cut(face_colors, face))

    # Cropped to what shows, by the same amount left and right, so the title stays centred on the picture.
    box = ImageChops.lighter(outline, shadow).getbbox()
    side = min(box[0], size[0] - box[2])
    return logo.crop((side, box[1], size[0] - side, box[3]))


def main():
    logo = make_logo()
    logo.save(LOGO, optimize=True)
    print(f"{LOGO}: {logo.width}x{logo.height}, {os.path.getsize(LOGO)} bytes")


if __name__ == "__main__":
    main()
