"""A small drawing kit over skia for the icon family. Everything is drawn on a 24 x 24 grid, y down.

Icons that the UI tints are pure white with the drawing in the alpha channel, so a shape is one of three things:
solid, half (a second tone, which stays legible on light wood and on dark felt), or a gap. Corners are rounded by the
same small amount everywhere; that and the even gaps are what make a hundred drawings look like one set.
"""
import math
import numpy as np
import skia

GRID, SS = 24, 32            # grid units, and working pixels per unit
SOFT = .45                   # corner rounding, in grid units
GAP = 1.35                   # the space kept between two solid shapes
TONE = .5                    # alpha of the second tone


def path(d):
    p = d if isinstance(d, skia.Path) else skia.Path()
    if isinstance(d, str):
        p = skia.ParsePath.FromSVGString(d) if hasattr(skia, 'ParsePath') and hasattr(skia.ParsePath, 'FromSVGString') else parse(d)
    return p


def parse(d):
    """SVG path data to a skia path (all commands but A's rarer corners, which skia handles itself)."""
    import re
    tok = re.findall(r'[A-Za-z]|-?(?:\d*\.\d+|\d+\.?)(?:e-?\d+)?', d)
    p, i, cx, cy, sx, sy, cmd, last = skia.Path(), 0, 0., 0., 0., 0., '', None
    n = dict(M=2, L=2, H=1, V=1, C=6, S=4, Q=4, T=2, A=7, Z=0)
    while i < len(tok):
        if tok[i].isalpha(): cmd = tok[i]; i += 1
        C, rel = cmd.upper(), cmd.islower()
        a = [float(t) for t in tok[i:i + n[C]]]; i += n[C]
        ox, oy = (cx, cy) if rel else (0, 0)
        if C == 'M': cx, cy = a[0] + ox, a[1] + oy; sx, sy = cx, cy; p.moveTo(cx, cy); cmd = 'l' if rel else 'L'
        elif C == 'L': cx, cy = a[0] + ox, a[1] + oy; p.lineTo(cx, cy)
        elif C == 'H': cx = a[0] + ox; p.lineTo(cx, cy)
        elif C == 'V': cy = a[0] + oy; p.lineTo(cx, cy)
        elif C in 'CS':
            if C == 'S': r = (2 * cx - last[0], 2 * cy - last[1]) if last else (cx, cy); q = [r[0], r[1]] + [a[k] + (ox, oy)[k % 2] for k in range(4)]
            else: q = [a[k] + (ox, oy)[k % 2] for k in range(6)]
            p.cubicTo(*q); last = (q[2], q[3]); cx, cy = q[4], q[5]; continue
        elif C in 'QT':
            if C == 'T': r = (2 * cx - last[0], 2 * cy - last[1]) if last else (cx, cy); q = [r[0], r[1], a[0] + ox, a[1] + oy]
            else: q = [a[k] + (ox, oy)[k % 2] for k in range(4)]
            p.quadTo(*q); last = (q[0], q[1]); cx, cy = q[2], q[3]; continue
        elif C == 'A':
            cx, cy = a[5] + ox, a[6] + oy
            p.arcTo(a[0], a[1], a[2], skia.Path.ArcSize.kLarge_ArcSize if a[3] else skia.Path.ArcSize.kSmall_ArcSize,
                    skia.PathDirection.kCW if a[4] else skia.PathDirection.kCCW, cx, cy)
        elif C == 'Z': p.close(); cx, cy = sx, sy
        last = None
    return p


# ------------------------------------------------------------ shapes

def poly(pts, close=True):
    p = skia.Path(); p.moveTo(*pts[0])
    for q in pts[1:]: p.lineTo(*q)
    if close: p.close()
    return p


def disc(x, y, r, ry=None):
    p = skia.Path(); ry = r if ry is None else ry
    p.addOval(skia.Rect(x - r, y - ry, x + r, y + ry)); return p


def box(x, y, w, h, r=0):
    p = skia.Path(); p.addRoundRect(skia.Rect(x, y, x + w, y + h), r, r); return p


def ngon(n, x, y, r, turn=0, ry=None):
    ry = r if ry is None else ry
    return poly([(x + r * math.sin(math.radians(turn + 360 * i / n)), y - ry * math.cos(math.radians(turn + 360 * i / n))) for i in range(n)])


def star(n, x, y, r, r2, turn=0):
    return poly([(x + (r if i % 2 == 0 else r2) * math.sin(math.radians(turn + 180 * i / n)), y - (r if i % 2 == 0 else r2) * math.cos(math.radians(turn + 180 * i / n))) for i in range(2 * n)])


def spark(x, y, r, waist=.3, ry=None):
    """A four-pointed twinkle with curved sides."""
    ry = r if ry is None else ry
    k, ky = r * waist * .5, ry * waist * .5
    p = skia.Path(); p.moveTo(x, y - ry)
    for a, b, c in ((k, -ky, (r, 0)), (k, ky, (0, ry)), (-k, ky, (-r, 0)), (-k, -ky, (0, -ry))): p.quadTo(x + a, y + b, x + c[0], y + c[1])
    p.close(); return p


def arc(x, y, r, a0, sweep, ry=None):
    """Degrees, 0 is up, clockwise."""
    p = skia.Path(); ry = r if ry is None else ry
    p.addArc(skia.Rect(x - r, y - ry, x + r, y + ry), a0 - 90, sweep); return p


def tip(x, y, r, a, size, wide=1.0):
    """An arrowhead sitting on a circle at angle a (0 up), pointing clockwise."""
    t = math.radians(a); cx, cy = x + r * math.sin(t), y - r * math.cos(t); fx, fy = math.cos(t), math.sin(t); nx, ny = fy, -fx
    return poly([(cx + fx * size, cy + fy * size), (cx + nx * size * wide - fx * size * .35, cy + ny * size * wide - fy * size * .35),
                 (cx - nx * size * wide - fx * size * .35, cy - ny * size * wide - fy * size * .35)])


def move(p, dx=0, dy=0, s=1, turn=0, about=(12, 12), sx=None):
    p = path(p); m = skia.Matrix()
    m.postTranslate(-about[0], -about[1]); m.postScale(s if sx is None else sx, s); m.postRotate(turn); m.postTranslate(about[0] + dx, about[1] + dy)
    q = skia.Path(); p.transform(m, q); return q


def join(*ps):
    out = path(ps[0])
    for p in ps[1:]: out = skia.Op(out, path(p), skia.PathOp.kUnion_PathOp)
    return out


def minus(a, *bs):
    out = path(a)
    for b in bs: out = skia.Op(out, path(b), skia.PathOp.kDifference_PathOp)
    return out


def both(a, b): return skia.Op(path(a), path(b), skia.PathOp.kIntersect_PathOp)


# ------------------------------------------------------------ the pen

class Pen:
    def __init__(self, px=GRID * SS):
        self.s = skia.Surface.MakeRasterN32Premul(px, px); self.c = self.s.getCanvas()
        self.c.clear(skia.ColorTRANSPARENT); self.c.scale(px / GRID, px / GRID); self.px = px

    def _paint(self, a=1., col='#ffffff', clear=False):
        c = skia.Color4f(*[int(col[i:i + 2], 16) / 255 for i in (1, 3, 5)], a)
        p = skia.Paint(c, None); p.setAntiAlias(True)
        if clear: p.setBlendMode(skia.BlendMode.kClear)
        return p

    def _shape(self, d, paint, grow):
        """Fills d; grow > 0 puffs it out with round corners."""
        d = path(d)
        if grow <= 0: self.c.drawPath(d, paint); return
        paint.setStyle(skia.Paint.kStrokeAndFill_Style); paint.setStrokeWidth(grow * 2)
        paint.setStrokeJoin(skia.Paint.kRound_Join); paint.setStrokeCap(skia.Paint.kRound_Cap); self.c.drawPath(d, paint)

    def _put(self, d, a, col, grow):
        """Replaces what is there rather than adding to it, so tones never pile up."""
        if a < 1: self._shape(d, self._paint(clear=True), grow)
        self._shape(d, self._paint(a, col), grow); return self

    def fill(self, d, soft=SOFT, a=1., col='#ffffff'): return self._put(d, a, col, soft)
    def half(self, d, soft=SOFT, a=TONE, col='#ffffff'): return self._put(d, a, col, soft)
    def cut(self, d, soft=0.): self._shape(d, self._paint(clear=True), soft); return self

    def over(self, d, gap=GAP, soft=SOFT, a=1., col='#ffffff'):
        """A solid shape in front of the others, with clear space round it."""
        self._shape(d, self._paint(clear=True), soft + gap); return self._put(d, a, col, soft)

    def _line(self, d, w, paint, cap='round'):
        paint.setStyle(skia.Paint.kStroke_Style); paint.setStrokeWidth(w); paint.setStrokeJoin(skia.Paint.kRound_Join)
        paint.setStrokeCap(skia.Paint.kRound_Cap if cap == 'round' else skia.Paint.kButt_Cap); self.c.drawPath(path(d), paint)

    def line(self, d, w=2.4, a=1., col='#ffffff', cap='round'):
        if a < 1: self._line(d, w, self._paint(clear=True), cap)
        self._line(d, w, self._paint(a, col), cap); return self

    def cutline(self, d, w=1.35, cap='round'): self._line(d, w, self._paint(clear=True), cap); return self

    def overline(self, d, w=2.4, gap=GAP, a=1.): self.cutline(d, w + gap * 2); return self.line(d, w, a)

    def clip(self, d): self.c.save(); self.c.clipPath(path(d), True); return self
    def unclip(self): self.c.restore(); return self

    def shade(self, d, stops, p0, p1):
        """A linear gradient, for the few icons with colours of their own."""
        p = skia.Paint(AntiAlias=True)
        cols = [skia.Color(*[int(c[i:i + 2], 16) for i in (1, 3, 5)]) for c in stops]
        p.setShader(skia.GradientShader.MakeLinear([skia.Point(*p0), skia.Point(*p1)], cols)); self.c.drawPath(path(d), p); return self

    def rgba(self):
        a = self.s.makeImageSnapshot().toarray(colorType=skia.kRGBA_8888_ColorType, alphaType=skia.kUnpremul_AlphaType)
        return np.array(a)
