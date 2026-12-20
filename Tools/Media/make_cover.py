"""Makes the itch.io cover (Module 51) from the illustration and the display font.

Reads media/cover_source.png and the game's display font, sets the title
"Loop Blast" on the empty left side and writes media/cover.png (630x500)
and media/cover@2x.png (1260x1000).

Usage, from the repository root:
    python Tools/Media/make_cover.py

Needs Pillow. Output is deterministic: the same inputs give the same files
on every run.
"""
import os

from PIL import Image, ImageDraw, ImageFilter, ImageFont

# ------------------------------------------------------------------ files
SOURCE = "media/cover_source.png"
FONT = "Assets/Fonts/LoopBlastDisplay-Regular.ttf"
COVER = "media/cover.png"
COVER_2X = "media/cover@2x.png"

# ------------------------------------------------------------------ sizes
COVER_SIZE = (630, 500)
COVER_2X_SIZE = (1260, 1000)

# ------------------------------------- title, in pixels of the 2x cover
TITLE_LINES = ("Loop", "Blast")
FONT_SIZE = 130
TITLE_LEFT = 38             # left edge of the letters, inside the outline
FIRST_BASELINE = 168        # baseline of "Loop"
LINE_STEP = 115            # from one baseline to the next
TITLE_COLOR = (255, 255, 255)
OUTLINE_COLOR = (22, 18, 74)
OUTLINE_WIDTH = 11
SHADOW_COLOR = (8, 4, 40)
SHADOW_OPACITY = 150        # 0 to 255
SHADOW_OFFSET = (0, 12)
SHADOW_BLUR = 10


def crop_to_ratio(image, size):
    """The largest part of the image with the ratio of size, from its centre."""
    width, height = image.size
    ratio = size[0] / size[1]
    if width / height > ratio:
        crop_width, crop_height = round(height * ratio), height
    else:
        crop_width, crop_height = width, round(width / ratio)
    left = (width - crop_width) // 2
    top = (height - crop_height) // 2
    return image.crop((left, top, left + crop_width, top + crop_height))


def title_mask(font, stroke_width, offset=(0, 0)):
    """The title as a mask of the 2x cover, every line starting at TITLE_LEFT."""
    mask = Image.new("L", COVER_2X_SIZE, 0)
    draw = ImageDraw.Draw(mask)
    for index, line in enumerate(TITLE_LINES):
        bearing = draw.textbbox((0, 0), line, font=font, anchor="ls")[0]
        position = (TITLE_LEFT - bearing + offset[0], FIRST_BASELINE + index * LINE_STEP + offset[1])
        draw.text(position, line, font=font, fill=255, anchor="ls", stroke_width=stroke_width, stroke_fill=255)
    return mask


def make_cover():
    """The finished cover at 2x."""
    with Image.open(SOURCE) as source:
        cover = crop_to_ratio(source.convert("RGB"), COVER_2X_SIZE).resize(COVER_2X_SIZE, Image.Resampling.LANCZOS)
    font = ImageFont.truetype(FONT, FONT_SIZE, layout_engine=ImageFont.Layout.BASIC)
    shadow = title_mask(font, OUTLINE_WIDTH, SHADOW_OFFSET).filter(ImageFilter.GaussianBlur(SHADOW_BLUR))
    cover.paste(SHADOW_COLOR, (0, 0), shadow.point(lambda value: value * SHADOW_OPACITY // 255))
    outline = title_mask(font, OUTLINE_WIDTH)
    cover.paste(OUTLINE_COLOR, (0, 0), outline)
    cover.paste(TITLE_COLOR, (0, 0), title_mask(font, 0))
    return cover, outline.getbbox()


def main():
    cover, title_box = make_cover()
    cover.save(COVER_2X, optimize=True)
    cover.resize(COVER_SIZE, Image.Resampling.LANCZOS).save(COVER, optimize=True)
    print(f"Title with outline, in 2x pixels: {title_box}")
    for path, size in ((COVER, COVER_SIZE), (COVER_2X, COVER_2X_SIZE)):
        print(f"{path}: {size[0]}x{size[1]}, {os.path.getsize(path)} bytes")


if __name__ == "__main__":
    main()
