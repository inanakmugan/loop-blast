"""
Loop Blast - Module 21: reference for the plain Slot pad (lilac frame).
Replaces the hazard-stripe pad (slot_metal.py, slot_worn.py). Reference only.
Uses light(), grid(), rr_sdf() and bevel() from lit_reference.py. Run from this folder:
    python slot_clean.py  ->  slot_clean_big.png (256 px)

Recipe (s = side in pixels):
- Outer rounded square: inset 1 px, corner radius 0.2 s.
- Frame band 0.12 s. di = rounded square inset 0.12 s, corner radius 0.1 s.
- Height = bevel(d, 0.07 s, 0.07 s) - bevel(di, 0.07 s, 0.06 s).
- Four rivets on the frame, centred 0.06 s (half the band) in from each corner along
  both axes, radius 0.032 s, dome height 0.02 s, only where di >= 0.
- Light: light(h, coverage, spec_k=0.35, shine=40).
- Colours (no grain, no weathering): frame #8E94CF, floor #C4C9DC;
  t = clip((di + 1.5) / 3, 0, 1), colour = floor * (1 - t) + frame * t.
- Colour = albedo * shade + spec, linear; written sRGB with coverage as alpha.
"""
import numpy as np
from PIL import Image
import lit_reference as R
from lit_reference import grid, rr_sdf, bevel, light

def clean_slot(s, frame='#8E94CF', floor='#C4C9DC'):
    x, y = grid(s, s)
    d = rr_sdf(x, y, s/2, s/2, s/2 - 1, s/2 - 1, s*0.2); band = s*0.12
    di = rr_sdf(x, y, s/2, s/2, s/2 - band, s/2 - band, s*0.1)
    h = bevel(d, s*0.07, s*0.07) - bevel(di, s*0.07, s*0.06)
    for cx in (band*0.5, s - band*0.5):
        for cy in (band*0.5, s - band*0.5):
            r = np.hypot(x - cx, y - cy)
            h = h + np.sqrt(np.clip(1 - (r/(s*0.032))**2, 0, 1)) * s*0.02 * (di >= 0)
    sh, sp, a = light(h, np.clip(0.5 - d, 0, 1), spec_k=0.35, shine=40)
    t = np.clip((di + 1.5)/3, 0, 1)[..., None]
    col = R.to_lin(R.hexrgb(floor))*(1 - t) + R.to_lin(R.hexrgb(frame))*t
    col = col*(sh/np.maximum(a, 1e-4))[..., None] + (sp/np.maximum(a, 1e-4))[..., None]
    return Image.fromarray((np.dstack([R.to_srgb(col), a])*255).astype(np.uint8), 'RGBA')

if __name__ == '__main__':
    clean_slot(256).save('slot_clean_big.png')
