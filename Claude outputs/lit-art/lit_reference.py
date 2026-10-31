"""
Loop Blast - Module 21 gameplay art: reference renderer for the lit look.

Reference only (not project code). Same model as Gate Rush Module 46 (D80):
a height field per sprite, normals from it, one light from the top left,
ambient + diffuse + Blinn-Phong specular, ambient occlusion, all in LINEAR
space. Each tinted sprite is written as
    shade  = (AMB + DIF * diffuse) * AO * albedoDetail     (grey, tinted at runtime)
    spec   = specular                                        (white, added untinted)
and the runtime shader does:   colour = tint * shade + spec   (linear space).

Two ways to get a height field:
  P (procedural): rounded shapes built from signed distance fields
     (Cube, Hard Pixel, Pipe, Door bar, Door housing).
  I (image):      from a ChatGPT source image: a bevel from the distance to the
     alpha edge plus the image's own luminance as fine detail; the image's
     luminance also gives albedo detail (Bot body, Snake head, Snake nest,
     Snake body scales, Tray).

Run:  python lit_reference.py  ->  lit_scene.png, lit_parts.png
"""
import glob
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage

SRC = '/mnt/user-data/outputs'
P = dict(LIGHT=(-0.45, -0.55, 0.70), AMB=0.60, DIF=0.55, SHINE=30, SPEC_K=0.30,
         AO_R=4, AO_K=0.08, SHADOW_BLUR=3, SHADOW_OFFSET=(2, 3), SHADOW_K=0.45)

def hexrgb(h): h = h.lstrip('#'); return np.array([int(h[i:i+2], 16) for i in (0, 2, 4)], float) / 255
def to_lin(c): return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def to_srgb(c): c = np.clip(c, 0, 1); return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)
def smoothstep(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def rr_sdf(x, y, cx, cy, hw, hh, r):
    qx = np.abs(x - cx) - (hw - r); qy = np.abs(y - cy) - (hh - r)
    return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r
def bevel(d, width, height):
    t = np.clip(-d / width, 0, 1); return np.sqrt(np.clip(1 - (1 - t) ** 2, 0, 1)) * height

L = np.array(P['LIGHT']); L /= np.linalg.norm(L)
HV = L + np.array([0, 0, 1.0]); HV /= np.linalg.norm(HV)

def light(height, alpha, detail=None, spec_k=P['SPEC_K'], shine=P['SHINE']):
    gy, gx = np.gradient(height)
    n = np.dstack([-gx, -gy, np.ones_like(gx)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    dif = np.clip((n * L).sum(2), 0, 1)
    spec = np.clip((n * HV).sum(2), 0, 1) ** shine * spec_k
    blur = ndimage.gaussian_filter(height, P['AO_R'])
    ao = np.clip(1 - (blur - height) * P['AO_K'], 0.4, 1)
    shade = (P['AMB'] + P['DIF'] * dif) * ao
    if detail is not None: shade = shade * detail
    return shade * alpha, spec * alpha, alpha

# ---------- P: procedural parts (size = pixels of one Cell) ----------
def grid(w, h): y, x = np.mgrid[0:h, 0:w].astype(float) + 0.5; return x, y

def cube(s):
    x, y = grid(s, s); d = rr_sdf(x, y, s/2, s/2, s/2 - s*0.02, s/2 - s*0.02, s*0.2)
    return light(bevel(d, s*0.18, s*0.13), np.clip(0.5 - d, 0, 1))

def hard_pixel(w, h, s):
    x, y = grid(w, h); d = rr_sdf(x, y, w/2, h/2, w/2 - s*0.02, h/2 - s*0.02, s*0.2)
    rim = s * 0.2
    di = rr_sdf(x, y, w/2, h/2, w/2 - rim, h/2 - rim, s*0.12)
    hgt = bevel(d, s*0.16, s*0.16) - bevel(di, s*0.06, s*0.06)  # raised rim, recessed face
    for cx in (rim*0.55, w - rim*0.55):
        for cy in (rim*0.55, h - rim*0.55):
            r = np.hypot(x - cx, y - cy); hgt += np.sqrt(np.clip(1 - (r / (s*0.06))**2, 0, 1)) * s*0.05
    return light(hgt, np.clip(0.5 - d, 0, 1))

def pipe(s3):
    x, y = grid(s3, s3); d = rr_sdf(x, y, s3/2, s3/2, s3/2 - 3, s3/2 - 3, s3*0.16)
    r = np.hypot(x - s3/2, y - s3/2)
    hgt = bevel(d, s3*0.08, s3*0.06)
    ring = np.sqrt(np.clip(1 - ((r - s3*0.27) / (s3*0.07))**2, 0, 1)) * s3*0.05
    hole = smoothstep(s3*0.21, s3*0.19, r)
    hgt = hgt + ring - hole * s3*0.08
    shade, spec, a = light(hgt, np.clip(0.5 - d, 0, 1))
    shade = shade * (1 - 0.85 * hole)  # dark inside the hole
    return shade, spec * (1 - hole), a

def door_bar(w, s):
    h = int(s * 0.7); x, y = grid(w, h)
    d = rr_sdf(x, y, w/2, h/2, w/2 - 1, h/2 - 1, h/2 - 1)
    t = np.clip(1 - ((y - h/2) / (h/2))**2, 0, 1); hgt = np.sqrt(t) * h*0.35 * (d < 0)
    groove = smoothstep(h*0.09, h*0.03, np.abs(y - h/2)) * (np.abs(x - w/2) < w/2 - h*0.5)
    hgt = hgt - groove * h*0.06
    return light(hgt, np.clip(0.5 - d, 0, 1))

def door_housing(s):
    x, y = grid(s, s); d = rr_sdf(x, y, s/2, s/2, s/2 - 1, s/2 - 1, s*0.22)
    hgt = bevel(d, s*0.2, s*0.2)
    slot = rr_sdf(x, y, s*0.86, s/2, s*0.12, s*0.36, s*0.1)
    hs = smoothstep(1, -1, slot); hgt = hgt - hs * s*0.12
    r = np.hypot(x - s/2, y - s/2); hgt += np.sqrt(np.clip(1 - (r/(s*0.26))**2, 0, 1)) * s*0.04
    shade, spec, a = light(hgt, np.clip(0.5 - d, 0, 1)); shade = shade * (1 - 0.8 * hs)
    return shade, spec, a

# ---------- I: image-derived parts ----------
def load(name):
    p = glob.glob(f'{SRC}/**/{name}', recursive=True)[0]
    im = Image.open(p).convert('RGBA')
    return im.crop(im.split()[3].point(lambda v: 255 if v > 200 else 0).getbbox())

def from_image(im, size, bevel_px, bevel_h, detail_h, keep_aspect=True, spec_k=P['SPEC_K']):
    w, h = size
    if keep_aspect: h = int(w * im.height / im.width)
    a = np.array(im.resize((w, h), Image.LANCZOS)).astype(float) / 255
    alpha = a[:, :, 3]; lum = a[:, :, :3].mean(2)
    inside = alpha > 0.5
    dist = ndimage.distance_transform_edt(inside)
    hgt = np.sqrt(np.clip(1 - (1 - np.clip(dist / bevel_px, 0, 1))**2, 0, 1)) * bevel_h
    hgt = hgt + ndimage.gaussian_filter(lum, 2.2) * detail_h
    hgt = hgt * inside
    med = np.median(lum[inside]) if inside.any() else 1
    detail = np.clip(ndimage.gaussian_filter(lum, 1.2) / med, 0, 1.0) ** 1.2  # painted creases darker, faces = 1
    return light(hgt, alpha, detail, spec_k=spec_k)

def snake_body(length, s):
    im = load('snake_body.png'); th = int(s * 0.7)
    a = np.array(im.resize((int(im.width * th / im.height), th), Image.LANCZOS)).astype(float) / 255
    reps = int(np.ceil(length / a.shape[1])); a = np.concatenate([a] * reps, 1)[:, :length]
    lum = a[:, :, :3].mean(2); alpha = (a[:, :, 3] > 0.3).astype(float)
    yy = np.arange(th)[:, None] + 0.5
    tube = np.sqrt(np.clip(1 - ((yy - th/2)/(th/2))**2, 0, 1)) * th*0.4 * np.ones((1, length))
    hgt = tube + ndimage.gaussian_filter(lum, 0.8) * th*0.12
    med = np.median(lum[alpha > 0])
    return light(hgt, alpha, np.clip(lum / med, 0, 1) ** 1.2)

# ---------- compositing ----------
class Canvas:
    def __init__(self, w, h, bg):
        self.c = to_lin(hexrgb(bg)) * np.ones((h, w, 3)); self.shadow = np.zeros((h, w))
        self.items = []
    def put(self, part, x, y, tint=None, rot=0):
        shade, spec, a = part
        if rot:
            shade, spec, a = (np.rot90(t, rot) for t in (shade, spec, a))
        self.items.append((shade, spec, a, int(x), int(y), tint))
    def render(self):
        H, W, _ = self.c.shape
        sh = np.zeros((H, W))
        for shade, spec, a, x, y, t in self.items:
            h, w = a.shape; sh[y:y+h, x:x+w] = np.maximum(sh[y:y+h, x:x+w], a)
        sh = ndimage.gaussian_filter(sh, P['SHADOW_BLUR'])
        sh = np.roll(np.roll(sh, P['SHADOW_OFFSET'][1], 0), P['SHADOW_OFFSET'][0], 1)
        out = self.c * (1 - P['SHADOW_K'] * sh)[..., None]
        for shade, spec, a, x, y, t in self.items:
            h, w = a.shape
            alb = to_lin(hexrgb(t)) if t else np.array([1, 1, 1.0])
            col = alb * (shade / np.maximum(a, 1e-4))[..., None] + (spec / np.maximum(a, 1e-4))[..., None]
            reg = out[y:y+h, x:x+w]
            out[y:y+h, x:x+w] = reg * (1 - a[..., None]) + col * a[..., None]
        return Image.fromarray((to_srgb(out) * 255).astype(np.uint8))

if __name__ == '__main__':
    S = 40
    PINK, CYAN, YEL, GRN, BLU = '#E8489E', '#2FC8E0', '#F6BA00', '#18B530', '#2F6BF0'
    cv = Canvas(560, 520, '#3A3E68')
    c = cube(S)
    pal = [PINK, CYAN, YEL]
    for r in range(4):
        for k in range(12):
            if 4 <= k <= 6 and r >= 1: continue
            cv.put(c, 20 + k*S, 20 + r*S, pal[(k//4 + r) % 3])
    cv.put(pipe(3*S), 20 + 4*S, 20 + 1*S, GRN)
    cv.put(hard_pixel(3*S, S, S), 20, 20 + 4*S, BLU)
    cv.put(door_bar(8*S, S), 20 + S, 20 + 5*S + int(S*0.15), YEL)
    cv.put(door_housing(S), 20, 20 + 5*S, YEL)
    cv.put(snake_body(7*S, S), 20 + int(S*1.5), 20 + 6*S + int(S*0.15), GRN)
    cv.put(from_image(load('snake_nest.png'), (S, S), 4, S*0.15, S*0.05, keep_aspect=False), 20 + S, 20 + 6*S, GRN)
    head = load('snake_head.png'); head = head.crop((int(head.width*0.48), 0, head.width, head.height))
    cv.put(from_image(head, (int(S*1.25), int(S*0.99)), 5, S*0.25, S*0.08, keep_aspect=False), 20 + int(S*8.3), 20 + 6*S, GRN)
    tray = load('tray.png'); bot = load('bot_body.png')
    for i, col in enumerate([PINK, CYAN, YEL, GRN]):
        cv.put(from_image(tray, (int(S*1.9), int(S*1.9)), 4, S*0.1, S*0.08, keep_aspect=False, spec_k=0.2), 20 + i*int(S*2.3), 20 + 8*S + 20, None)
        cv.put(from_image(bot, (int(S*1.6), 0), 8, S*0.25, S*0.15, spec_k=0.25), 20 + i*int(S*2.3) + int(S*0.15), 20 + 8*S + 26, col)
    cv.render().save('lit_scene.png')
