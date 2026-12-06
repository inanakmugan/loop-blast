"""Add the Turkish letters (I with dot, S and s with cedilla, G and g with breve)
to the Loop Blast fonts as composites of glyphs each font already has.

Usage: python patch_turkish.py <folder with the original TTFs> <output folder>

Inputs:  Fredoka-Bold.ttf (original), LilitaOne-Regular.ttf (original).
Outputs: Fredoka-Bold.ttf with the five letters added;
         LoopBlastDisplay-Regular.ttf, Lilita One with the five letters added,
         renamed because "Lilita" is a Reserved Font Name under the SIL OFL 1.1.
Requires fontTools.
"""
import sys
from fontTools.ttLib import TTFont
from fontTools.ttLib.tables._g_l_y_f import Glyph, GlyphComponent
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.pens.boundsPen import BoundsPen

ADDED = []

def bounds(font, name):
    bp = BoundsPen(font.getGlyphSet()); font.getGlyphSet()[name].draw(bp); return bp.bounds

def add_simple(font, name, draw):
    pen = TTGlyphPen(font.getGlyphSet()); draw(pen)
    g = pen.glyph(); font['glyf'][name] = g
    font['hmtx'][name] = (0, 0)
    order = font.getGlyphOrder()
    if name not in order: order.append(name); font.setGlyphOrder(order)

def add_composite(font, name, base, mark, dy, uni):
    gs = font.getGlyphSet()
    bx0, by0, bx1, by1 = bounds(font, base)
    mx0, my0, mx1, my1 = bounds(font, mark)
    dx = round((bx0 + bx1) / 2 - (mx0 + mx1) / 2)
    g = Glyph(); g.numberOfContours = -1; g.components = []
    for gn, x, y in ((base, 0, 0), (mark, dx, dy)):
        c = GlyphComponent(); c.glyphName = gn; c.x = x; c.y = y; c.flags = 0
        g.components.append(c)
    g.components[0].flags = 0x0200  # USE_MY_METRICS
    font['glyf'][name] = g
    font['hmtx'][name] = font['hmtx'][base]
    ADDED.append(name)
    order = font.getGlyphOrder()
    if name not in order: order.append(name); font.setGlyphOrder(order)
    for t in font['cmap'].tables:
        if t.isUnicode(): t.cmap[uni] = name

def finish(font, path, family=None):
    if family:
        for rec in font['name'].names:
            if rec.nameID in (1, 16): rec.string = family
            elif rec.nameID == 4: rec.string = family + ' Regular'
            elif rec.nameID == 6: rec.string = family.replace(' ', '') + '-Regular'
            elif rec.nameID == 3: rec.string = '1.000;' + family.replace(' ', '') + '-Regular'
    glyf = font['glyf']
    for n in ADDED:
        g = glyf[n]; g.recalcBounds(glyf)
        adv = font['hmtx'][n][0]
        font['hmtx'][n] = (adv, getattr(g, 'xMin', 0))
    font['maxp'].recalc(font)
    font.save(path)

def fredoka(src, dst):
    ADDED.clear(); f = TTFont(src)
    cap = 200  # the font's own lift for marks on capitals (Agrave, Adieresis)
    add_composite(f, 'Idotaccent', 'I', 'uni0307', 150, 0x130)
    add_composite(f, 'Scedilla', 'S', 'uni0327', 0, 0x15E)
    add_composite(f, 'scedilla', 's', 'uni0327', 0, 0x15F)
    add_composite(f, 'Gbreve', 'G', 'uni0306', cap, 0x11E)
    add_composite(f, 'gbreve', 'g', 'uni0306', 0, 0x11F)
    finish(f, dst)

def lilita(src, dst):
    ADDED.clear(); f = TTFont(src); gs = f.getGlyphSet()
    # dot: the tittle of i (its contour above the x-height)
    i = f['glyf']['i']; coords = i.getCoordinates(f['glyf'])[0]; ends = i.endPtsOfContours
    start = 0; tittle = None
    for e in ends:
        pts = coords[start:e + 1]
        if min(p[1] for p in pts) > 520: tittle = (start, e)
        start = e + 1
    s, e = tittle
    pts = list(coords[s:e + 1]); flags = list(i.flags[s:e + 1])
    def draw_dot(pen):
        # replay the contour (quadratic, on/off flags)
        on = [fl & 1 for fl in flags]
        k = on.index(1); P = pts[k:] + pts[:k]; O = on[k:] + on[:k]
        pen.moveTo(P[0]); j = 1; offs = []
        while j <= len(P):
            p = P[j % len(P)]; o = O[j % len(P)]
            if o:
                (pen.qCurveTo(*offs, p) if offs else pen.lineTo(p)); offs = []
            else: offs.append(p)
            j += 1
        pen.closePath()
    add_simple(f, 'dotaccent.tr', draw_dot)
    # breve: a heavy crescent sized like the font's dieresis (154 units tall dots)
    def draw_breve(pen):
        w, top, thick = 300, 700, 78
        x0, x1, base = 0, w, 560
        pen.moveTo((x0, top)); pen.lineTo((x0 + thick, top))
        pen.qCurveTo((x0 + thick + 10, base + thick - 20), (w / 2, base + thick), )
        pen.qCurveTo((x1 - thick - 10, base + thick - 20), (x1 - thick, top))
        pen.lineTo((x1, top))
        pen.qCurveTo((x1, base - 4), (w / 2, base - 4))
        pen.qCurveTo((x0, base - 4), (x0, top))
        pen.closePath()
    add_simple(f, 'breve.tr', draw_breve)
    lift = 704 - 506  # cap height minus x-height
    add_composite(f, 'Idotaccent', 'I', 'dotaccent.tr', lift + 50, 0x130)
    add_composite(f, 'Scedilla', 'S', 'cedilla', 0, 0x15E)
    add_composite(f, 'scedilla', 's', 'cedilla', 0, 0x15F)
    add_composite(f, 'Gbreve', 'G', 'breve.tr', lift + 50, 0x11E)
    add_composite(f, 'gbreve', 'g', 'breve.tr', 0, 0x11F)
    finish(f, dst, 'Loop Blast Display')

if __name__ == '__main__':
    src = sys.argv[1]; out = sys.argv[2]
    fredoka(src + '/Fredoka-Bold.ttf', out + '/Fredoka-Bold.ttf')
    lilita(src + '/LilitaOne-Regular.ttf', out + '/LoopBlastDisplay-Regular.ttf')
