"""Loop Blast toy kit generator (docs/ART-STYLE.md section 3, D77, D78).

Draws the flat "toy" UI parts into a folder (by default the owner's
Pictures/Loop Blast UI Kit) and writes toy_kit_manifest.txt next to them
with each part's size and slice border. Loop Blast > Art > Import UI Kit
then imports them.

Usage:
    python toy_kit.py --out "C:/Users/inan/Pictures/Loop Blast UI Kit"

Needs Pillow and numpy. Output is deterministic: the same script gives
the same bytes on every run.
"""
import argparse
import os

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

# ---------------------------------------------------------------- palette
NAVY = (22, 28, 58)
YELLOW = ((255, 214, 70), (250, 170, 36))
ORANGE = ((255, 190, 60), (246, 140, 30))
BLUE = ((56, 132, 236), (36, 96, 206))
SETTINGS = ((70, 82, 120), (48, 56, 92))
RED = ((255, 86, 96), (220, 40, 60))
PURPLE = ((140, 116, 255), (110, 84, 236))
PLATE = ((40, 48, 92), (30, 36, 74))
PILL_FACE = ((18, 40, 96), (14, 30, 76))
NODE = {
    "current": YELLOW,
    "won": ((70, 176, 252), (30, 112, 214)),
    "locked": ((118, 124, 158), (92, 98, 132)),
    "hard": ((255, 92, 104), (226, 48, 70)),
    "veryhard": ((232, 100, 255), (184, 52, 222)),
}
# Level (Module 44)
LEVEL_BG = (46, 44, 122)
DISC_RIM = (54, 52, 138)
DISC_FACE = (64, 62, 156)
BADGE_NAVY = ((44, 42, 112), (36, 34, 96))
PLATE_TIER = {
    "purple": ((120, 96, 255), (88, 64, 226)),
    "red": ((255, 92, 104), (226, 48, 70)),
    "magenta": ((232, 100, 255), (184, 52, 222)),
}
BADGE_GREEN = ((120, 226, 120), (60, 180, 80))
# Dialogs (Module 45)
PANEL = {
    "blue": ((86, 176, 255), (48, 128, 236)),
    "red": ((255, 110, 120), (228, 60, 80)),
    "magenta": ((226, 110, 255), (182, 60, 222)),
}
BUTTON = {
    "blue": ((86, 206, 255), (40, 150, 236)),
    "red": ((255, 92, 104), (226, 48, 70)),
    "grey": ((150, 154, 180), (118, 122, 150)),
}
CARD_CREAM = ((255, 248, 232), (244, 230, 204))
# Pages (Module 46)
CARD_YELLOW = ((255, 226, 112), (252, 200, 64))
AVATAR = ((255, 255, 255), (226, 230, 240))
TRACK = ((60, 56, 110), (50, 46, 96))
FILL_WHITE = ((255, 255, 255), (226, 230, 240))
KNOB = ((255, 255, 255), (220, 224, 240))
SLOT_FACE = ((20, 20, 58), (30, 30, 74))
SLOT_INNER_EDGE = (10, 10, 30)
BG_TOP = (40, 206, 236)
BG_BOTTOM = (34, 110, 226)
TABBAR = ((20, 24, 54), (14, 16, 40))
PATH_GOLD = (255, 214, 90)
PATH_CREAM = (255, 244, 214)
PATH_CENTRE = (255, 250, 235)

# ----------------------------------------------------------------- recipe
PAD = 28            # room around a shadowed part for the soft shadow
OUTLINE = 6
SHADOW_BLUR = 10
SHADOW_OFFSET = 8
SHADOW_ALPHA = 70
SPLIT = 0.58        # two-tone edge, fraction of the face height
LOWER_BLEND = 0.5   # the lower tone is drawn this far toward the upper tone (softer contrast)
LIP_DARK = 0.62
SUPERSAMPLE = 4


def rr_mask(w, h, r):
    s = SUPERSAMPLE
    m = Image.new("L", (w * s, h * s), 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, w * s - 1, h * s - 1], radius=r * s, fill=255)
    return m.resize((w, h), Image.LANCZOS)


def flat(w, h, r, colour):
    im = Image.new("RGBA", (w, h), colour + (255,))
    im.putalpha(rr_mask(w, h, r))
    return im


def vgrad(w, h, top, bottom):
    t = np.linspace(0, 1, h)[:, None, None]
    a = np.array(top, float)
    b = np.array(bottom, float)
    arr = (a * (1 - t) + b * t).repeat(w, 1)
    arr = np.dstack([arr, np.full((h, w), 255)])
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def toy(w, h, r, top, bottom, lip=10, ow=OUTLINE, gloss=True, shadow=True):
    """One toy shape on its own transparent canvas. Returns (image, pad)."""
    pad = PAD if shadow else ow + 2
    cw, ch = w + 2 * pad, h + lip + 2 * pad
    c = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    x, y = pad, pad
    if shadow:
        m = Image.new("L", (cw, ch), 0)
        m.paste(rr_mask(w, h + lip, r), (x, y + SHADOW_OFFSET))
        m = m.filter(ImageFilter.GaussianBlur(SHADOW_BLUR))
        s = Image.new("RGBA", (cw, ch), (0, 0, 20, 0))
        s.putalpha(m.point(lambda v: v * SHADOW_ALPHA // 255))
        c.alpha_composite(s)
    c.alpha_composite(flat(w + 2 * ow, h + lip + 2 * ow, r + ow, NAVY), (x - ow, y - ow))
    bottom = tuple(int(b + (t - b) * LOWER_BLEND) for t, b in zip(top, bottom))
    lip_colour = tuple(int(v * LIP_DARK) for v in bottom)
    c.alpha_composite(flat(w, h + lip, r, lip_colour), (x, y))
    face = flat(w, h, r, top)
    low = flat(w, h, r, bottom)
    band = Image.new("L", (w, h), 0)
    ImageDraw.Draw(band).rectangle([0, int(h * SPLIT), w, h], fill=255)
    low.putalpha(ImageChops.multiply(low.getchannel("A"), band))
    face.alpha_composite(low)
    c.alpha_composite(face, (x, y))
    if gloss:
        gw = max(8, int(min(w, h) * 0.16))
        gh = max(6, int(gw * 0.55))
        g = Image.new("RGBA", (gw * 4, gh * 4), (0, 0, 0, 0))
        ImageDraw.Draw(g).ellipse([0, 0, gw * 4 - 1, gh * 4 - 1], fill=(255, 255, 255, 235))
        g = g.resize((gw, gh), Image.LANCZOS).rotate(18, expand=True, resample=Image.BICUBIC)
        c.alpha_composite(g, (x + int(r * 0.45), y + int(h * 0.08)))
    return c, pad


# ------------------------------------------------------------------ parts
def h_border(pad, ow, r):
    """Horizontal-only slice: left, bottom, right, top (Unity order)."""
    side = pad + ow + r
    return (side, 0, side, 0)


def part_pill_navy():
    w, h, ow = 220, 84, 4
    pad = ow + 2
    c = Image.new("RGBA", (w + 2 * pad, h + 2 * pad), (0, 0, 0, 0))
    c.alpha_composite(flat(w + 2 * ow, h + 2 * ow, (h + 2 * ow) // 2, NAVY), (pad - ow, pad - ow))
    face = vgrad(w, h, *PILL_FACE)
    face.putalpha(rr_mask(w, h, h // 2))
    c.alpha_composite(face, (pad, pad))
    return c, h_border(pad, ow, h // 2)


def part_plate_navy():
    r, ow = 16, 4
    c, pad = toy(124, 46, r, *PLATE, lip=4, ow=ow, gloss=False, shadow=False)
    return c, h_border(pad, ow, r)


def part_button_yellow():
    r = 46
    c, pad = toy(500, 128, r, *YELLOW, lip=14)
    return c, h_border(pad, OUTLINE, r)


def part_tab_selected():
    r = 30
    c, pad = toy(250, 150, r, *PURPLE, lip=10)
    return c, h_border(pad, OUTLINE, r)


def part_simple(w, h, r, colours, **kw):
    c, _ = toy(w, h, r, *colours, **kw)
    return c, (0, 0, 0, 0)


def part_tabbar():
    w, h, edge = 8, 126, 6
    c = vgrad(w, h, *TABBAR)
    ImageDraw.Draw(c).rectangle([0, 0, w - 1, edge - 1], fill=NAVY + (255,))
    return c, (0, 0, 0, 0)


def part_path(colour):
    """Vertical strip: width across x, length along y, as path.png."""
    width, length = 54, 64
    s = SUPERSAMPLE
    c = Image.new("RGBA", (width * s, length * s), (0, 0, 0, 0))
    d = ImageDraw.Draw(c)
    d.rectangle([0, 0, width * s - 1, length * s - 1], fill=NAVY + (255,))
    inner = 38
    x0 = (width - inner) // 2
    d.rectangle([x0 * s, 0, (x0 + inner) * s - 1, length * s - 1], fill=colour + (255,))
    centre = 12
    cx0 = (width - centre) // 2 - 5   # light line sits off-centre, toward the upper edge
    d.rectangle([cx0 * s, 0, (cx0 + centre) * s - 1, length * s - 1], fill=PATH_CENTRE + (255,))
    return c.resize((width, length), Image.LANCZOS), (0, 0, 0, 0)


def part_glow():
    """Radial glow that reaches exactly zero before the image edge, so no box shows."""
    size, peak, inner, outer = 256, 200, 0.30, 0.96
    half = (size - 1) / 2.0
    yy, xx = np.mgrid[0:size, 0:size]
    r = np.hypot(xx - half, yy - half) / half
    t = np.clip((r - inner) / (outer - inner), 0.0, 1.0)
    fall = 1.0 - t * t * (3.0 - 2.0 * t)
    alpha = np.round(peak * fall).astype(np.uint8)
    im = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    im.putalpha(Image.fromarray(alpha, "L"))
    return im, (0, 0, 0, 0)


def part_menu_bg(repo):
    w, h = 1080, 1920
    c = vgrad(w, h, BG_TOP, BG_BOTTOM)
    bot = Image.open(os.path.join(repo, "Assets", "Art", "Sprites", "bot_silhouette.png")).convert("RGBA")
    bot = bot.crop(bot.getbbox())
    bot.thumbnail((110, 110), Image.LANCZOS)
    a = np.array(bot)
    a[..., :3] = 255
    a[..., 3] = (a[..., 3] * 0.10).astype(np.uint8)
    bot = Image.fromarray(a)
    rng = np.random.default_rng(4)
    for j in range(9):
        for i in range(4):
            x = i * 290 + (j % 2) * 145 + int(rng.integers(-20, 20))
            y = j * 230 + int(rng.integers(-20, 20))
            if (i + j) % 2 == 0:
                im = bot.rotate(int(rng.integers(-20, 20)), expand=True, resample=Image.BICUBIC)
            else:
                im = Image.new("RGBA", (120, 120), (0, 0, 0, 0))
                ImageDraw.Draw(im).rounded_rectangle([10, 10, 110, 110], radius=22, outline=(255, 255, 255, 26), width=9)
                im = im.rotate(int(rng.integers(-25, 25)), expand=True, resample=Image.BICUBIC)
            c.alpha_composite(im, (x, y))
    return c.convert("RGB"), (0, 0, 0, 0)


def part_pause():
    w, h, r = 112, 104, 32
    c, pad = toy(w, h, r, *YELLOW)
    bar_w, bar_h, gap = 16, 44, 16
    d = ImageDraw.Draw(c)
    cx, cy = pad + w // 2, pad + h // 2
    for k in (-1, 1):
        x = cx + k * (gap // 2 + bar_w // 2)
        d.rounded_rectangle([x - bar_w // 2, cy - bar_h // 2, x + bar_w // 2 - 1, cy + bar_h // 2 - 1], radius=bar_w // 2, fill=(255, 255, 255, 255))
    return c, (0, 0, 0, 0)


def part_title_plate(colours):
    r = 30
    c, pad = toy(360, 88, r, *colours)
    return c, h_border(pad, OUTLINE, r)


def part_slot():
    """Recessed well: a rim in the level background colour, a dark face, a darker inner top edge."""
    face, rim, edge, r = 150, 6, 6, 30
    size = face + 2 * rim
    c = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    c.alpha_composite(flat(size, size, r + rim, LEVEL_BG), (0, 0))
    well = vgrad(face, face, *SLOT_FACE)
    well.putalpha(rr_mask(face, face, r))
    c.alpha_composite(well, (rim, rim))
    top = Image.new("RGBA", (face, face), SLOT_INNER_EDGE + (255,))
    band = Image.new("L", (face, face), 0)
    ImageDraw.Draw(band).rectangle([0, 0, face, edge - 1], fill=255)
    top.putalpha(ImageChops.multiply(rr_mask(face, face, r), band))
    c.alpha_composite(top, (rim, rim))
    return c, (0, 0, 0, 0)


def part_disc():
    """Booster disc: a flat indigo disc with a thin darker rim and a soft shadow, no outline or lip."""
    face, rim, pad, blur, off, alpha = 144, 4, 14, 5, 4, 110
    size = face + 2 * pad
    c = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    m = Image.new("L", (size * SUPERSAMPLE, size * SUPERSAMPLE), 0)
    s4 = SUPERSAMPLE
    ImageDraw.Draw(m).ellipse([pad * s4, (pad + off) * s4, (pad + face) * s4 - 1, (pad + face + off) * s4 - 1], fill=255)
    m = m.resize((size, size), Image.LANCZOS).filter(ImageFilter.GaussianBlur(blur))
    sh = Image.new("RGBA", (size, size), (0, 0, 20, 0))
    sh.putalpha(m.point(lambda v: v * alpha // 255))
    c.alpha_composite(sh)
    disc = Image.new("RGBA", (face * s4, face * s4), (0, 0, 0, 0))
    d = ImageDraw.Draw(disc)
    d.ellipse([0, 0, face * s4 - 1, face * s4 - 1], fill=DISC_RIM + (255,))
    d.ellipse([rim * s4, rim * s4, (face - rim) * s4 - 1, (face - rim) * s4 - 1], fill=DISC_FACE + (255,))
    c.alpha_composite(disc.resize((face, face), Image.LANCZOS), (pad, pad))
    return c, (0, 0, 0, 0)


def part_badge_count(colours):
    r, ow = 20, 5
    c, pad = toy(56, 46, r, *colours, lip=5, ow=ow, gloss=False, shadow=False)
    return c, h_border(pad, ow, r)


def panel_shape(w, h, r, top, bottom, lip, ow, low_band, shadow=True, gloss=True):
    """A sliceable toy panel: the upper tone fills the face and the lower tone is only a band at the bottom, inside the
    bottom border, so the panel can stretch both ways without moving the tone edge. Returns (image, border)."""
    pad = PAD if shadow else ow + 2
    cw, ch = w + 2 * pad, h + lip + 2 * pad
    c = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
    x, y = pad, pad
    if shadow:
        m = Image.new("L", (cw, ch), 0)
        m.paste(rr_mask(w, h + lip, r), (x, y + SHADOW_OFFSET))
        m = m.filter(ImageFilter.GaussianBlur(SHADOW_BLUR))
        sh = Image.new("RGBA", (cw, ch), (0, 0, 20, 0))
        sh.putalpha(m.point(lambda v: v * SHADOW_ALPHA // 255))
        c.alpha_composite(sh)
    bottom = tuple(int(b + (t - b) * LOWER_BLEND) for t, b in zip(top, bottom))
    c.alpha_composite(flat(w + 2 * ow, h + lip + 2 * ow, r + ow, NAVY), (x - ow, y - ow))
    c.alpha_composite(flat(w, h + lip, r, tuple(int(v * LIP_DARK) for v in bottom)), (x, y))
    face = flat(w, h, r, top)
    low = flat(w, h, r, bottom)
    band = Image.new("L", (w, h), 0)
    ImageDraw.Draw(band).rectangle([0, h - low_band, w, h], fill=255)
    low.putalpha(ImageChops.multiply(low.getchannel("A"), band))
    face.alpha_composite(low)
    c.alpha_composite(face, (x, y))
    if gloss:
        gw, gh = 26, 14
        g = Image.new("RGBA", (gw * 4, gh * 4), (0, 0, 0, 0))
        ImageDraw.Draw(g).ellipse([0, 0, gw * 4 - 1, gh * 4 - 1], fill=(255, 255, 255, 235))
        g = g.resize((gw, gh), Image.LANCZOS).rotate(18, expand=True, resample=Image.BICUBIC)
        c.alpha_composite(g, (x + int(r * 0.45), y + 10))
    side = pad + ow + r
    return c, (side, pad + ow + lip + max(r, low_band), side, side)


def part_panel(colours):
    return panel_shape(440, 400, 52, *colours, lip=14, ow=OUTLINE, low_band=24)


def part_card(colours=CARD_CREAM):
    return panel_shape(300, 200, 32, *colours, lip=6, ow=5, low_band=14, shadow=False, gloss=False)


def part_avatar_disc():
    """White toy disc, tinted per player; the initial is drawn on it in Unity."""
    c, _ = toy(84, 84, 42, *AVATAR, lip=5, ow=5, gloss=True, shadow=False)
    return c, (0, 0, 0, 0)


def part_button(colours):
    r = 46
    c, pad = toy(500, 128, r, *colours, lip=14)
    return c, h_border(pad, OUTLINE, r)


def part_close():
    w, h, r = 88, 84, 42
    c, pad = toy(w, h, r, *RED, lip=8)
    s4 = SUPERSAMPLE
    bar_len, bar_w = 44, 13
    x = Image.new("RGBA", (64 * s4, 64 * s4), (0, 0, 0, 0))
    d = ImageDraw.Draw(x)
    cx = cy = 32 * s4
    d.rounded_rectangle([cx - bar_len * s4 // 2, cy - bar_w * s4 // 2, cx + bar_len * s4 // 2, cy + bar_w * s4 // 2], radius=bar_w * s4 // 2, fill=(255, 255, 255, 255))
    x1 = x.rotate(45, resample=Image.BICUBIC)
    x2 = x.rotate(-45, resample=Image.BICUBIC)
    x1.alpha_composite(x2)
    x1 = x1.resize((64, 64), Image.LANCZOS)
    c.alpha_composite(x1, (pad + w // 2 - 32, pad + h // 2 - 32 - 2))
    return c, (0, 0, 0, 0)


def part_track():
    r, ow = 17, 4
    c, pad = toy(300, 34, r, *TRACK, lip=0, ow=ow, gloss=False, shadow=False)
    return c, h_border(pad, ow, r)


def part_fill():
    r = 13
    c, pad = toy(300, 26, r, *FILL_WHITE, lip=0, ow=0, gloss=False, shadow=False)
    return c, h_border(pad, 0, r)


def part_knob():
    c, _ = toy(56, 56, 28, *KNOB, lip=4, ow=5, gloss=False, shadow=False)
    return c, (0, 0, 0, 0)


def parts(repo):
    yield "toy_menu_bg", part_menu_bg(repo)
    yield "toy_pill_navy", part_pill_navy()
    yield "toy_button_square_orange", part_simple(72, 72, 18, ORANGE, lip=6, ow=5)
    # Module 48: no gloss dot, it read as part of the gear
    yield "toy_button_round_navy", part_simple(100, 100, 50, SETTINGS, gloss=False)
    yield "toy_button_round_blue", part_simple(148, 148, 74, BLUE)
    yield "toy_plate_navy", part_plate_navy()
    yield "toy_badge_red", part_simple(48, 48, 24, RED, lip=4, ow=4, gloss=False, shadow=False)
    yield "toy_button_yellow", part_button_yellow()
    yield "toy_path_gold", part_path(PATH_GOLD)
    yield "toy_path_cream", part_path(PATH_CREAM)
    yield "toy_tabbar", part_tabbar()
    yield "toy_tab_selected", part_tab_selected()
    yield "toy_glow", part_glow()
    for state, colours in NODE.items():
        yield "toy_node_" + state, part_simple(200, 188, 48, colours, lip=12)
    # Level screen (Module 44)
    yield "toy_button_pause", part_pause()
    for name, colours in PLATE_TIER.items():
        yield "toy_plate_" + name, part_title_plate(colours)
    yield "toy_slot", part_slot()
    yield "toy_disc", part_disc()
    yield "toy_badge_count_navy", part_badge_count(BADGE_NAVY)
    yield "toy_badge_count_green", part_badge_count(BADGE_GREEN)
    # Dialogs (Module 45)
    for name, colours in PANEL.items():
        yield "toy_panel_" + name, part_panel(colours)
    yield "toy_card_cream", part_card()
    for name, colours in BUTTON.items():
        yield "toy_button_" + name, part_button(colours)
    yield "toy_button_close", part_close()
    yield "toy_track", part_track()
    yield "toy_fill", part_fill()
    yield "toy_knob", part_knob()
    # Pages (Module 46)
    yield "toy_card_yellow", part_card(CARD_YELLOW)
    yield "toy_avatar_disc", part_avatar_disc()


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True, help="folder to write the PNGs into")
    ap.add_argument("--repo", default=os.path.normpath(os.path.join(here, "..", "..")))
    args = ap.parse_args()
    os.makedirs(args.out, exist_ok=True)
    lines = ["# name width height border_left border_bottom border_right border_top"]
    for name, (im, border) in parts(args.repo):
        im.save(os.path.join(args.out, name + ".png"), optimize=True)
        lines.append("%s %d %d %d %d %d %d" % ((name, im.width, im.height) + tuple(border)))
    with open(os.path.join(args.out, "toy_kit_manifest.txt"), "w", newline="\r\n") as f:
        f.write("\n".join(lines) + "\n")
    print("\n".join(lines))


if __name__ == "__main__":
    main()
