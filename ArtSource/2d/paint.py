"""Turns a render into an illustration: painted sky, air between the planes, light shafts, colour grading, then brushwork.

Pictures are float32 RGB arrays. Skies, haze and light work in linear light; everything from `grade` on in display values.
Positions are fractions of the square picture from its top left corner. Faces stay crisp: the brush follows the
masks that stage.py renders (people, heroes, and what has to stay sharp).
"""
import math

import cv2
import numba as nb
import numpy as np

HOT = np.array([.2126, .7152, .0722], np.float32)


def lin(c):
    if isinstance(c, str): c = c.lstrip('#'); c = [int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    c = np.asarray(c, np.float32); return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4).astype(np.float32)


def disp(x): x = np.maximum(x, 0); return np.where(x <= .0031308, x * 12.92, 1.055 * np.power(np.maximum(x, 1e-8), 1 / 2.4) - .055).astype(np.float32)


def blur(a, s):
    """Wide blurs are done small."""
    if s <= 0: return a
    k = 1 if s < 6 else 4 if s < 40 else 8; h, w = a.shape[:2]
    if k == 1: return cv2.GaussianBlur(a, (0, 0), s)
    return cv2.resize(cv2.GaussianBlur(cv2.resize(a, (w // k, h // k), interpolation=cv2.INTER_AREA), (0, 0), s / k), (w, h), interpolation=cv2.INTER_CUBIC)


ROOM = 1.  # share of the square that the scene as composed takes up (see scenes.py); painting coordinates are the scene's


def grid(n):
    y, x = np.mgrid[0:n, 0:n].astype(np.float32); return ((x + .5) / n - .5) / ROOM + .5, ((y + .5) / n - .5) / ROOM + .5


def spot(p): return (.5 + (p[0] - .5) * ROOM, .5 + (p[1] - .5) * ROOM)


def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def noise(n, cells, seed, octaves=5, gain=.5, stretch=(1, 1)):
    """Soft cloud noise around 0, about -1 to 1."""
    r, out, amp, tot = np.random.default_rng(seed), np.zeros((n, n), np.float32), 1., 0
    for k in range(octaves):
        cx, cy = max(2, int(cells * stretch[0] * 2 ** k)) + 3, max(2, int(cells * stretch[1] * 2 ** k)) + 3
        if max(cx, cy) > n: break
        g = r.standard_normal((cy, cx)).astype(np.float32); big = cv2.resize(g, (int(n * cx / (cx - 3)) + 1, int(n * cy / (cy - 3)) + 1), interpolation=cv2.INTER_CUBIC); oy, ox = (big.shape[0] - n) // 2, (big.shape[1] - n) // 2
        out += amp * big[oy:oy + n, ox:ox + n]; tot += amp * amp; amp *= gain
    return out / (math.sqrt(tot) * 1.6)


def warp(a, dx, dy):
    """Pushes a picture about by dx, dy (in fractions): what makes noise look like brushed cloud."""
    n = a.shape[0]; y, x = np.mgrid[0:n, 0:n].astype(np.float32); return cv2.remap(a, x + dx * n, y + dy * n, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT)


# ------------------------------------------------------------ skies

def gradient(n, stops):
    """stops: [(height from the top, colour)]."""
    y = ((np.arange(n, dtype=np.float32) + .5) / n - .5) / ROOM + .5; c = np.stack([lin(s[1]) for s in stops]); p = [s[0] for s in stops]
    return np.repeat(np.stack([np.interp(y, p, c[:, i]) for i in range(3)], 1)[:, None], n, 1).astype(np.float32)


def clouds(sky, seed, col, dark=None, cells=3, cover=.0, soft=.5, stretch=(1, 2.4), top=0, bottom=1, strength=1., light=(-.02, -.03)):
    """Piles of cloud, lit from `light`."""
    n = sky.shape[0]; w1, w2 = noise(n, cells, seed + 1, 3), noise(n, cells, seed + 2, 3); a = warp(noise(n, cells, seed, 6, .55, stretch), w1 * .05, w2 * .03)
    y = grid(n)[1]; m = smooth(-soft - cover, soft - cover, a) * smooth(top - .08, top + .08, y) * (1 - smooth(bottom - .12, bottom + .05, y)) * strength
    side = np.clip((a - warp(a, np.float32(light[0]), np.float32(light[1]))) * 2.2 + .5, 0, 1)[..., None]
    c = lin(col) * side + lin(dark or col) * (1 - side); return sky * (1 - m[..., None]) + c * m[..., None]


def glow(pic, at, r, col, k=1., aspect=1.):
    x, y = grid(pic.shape[0]); d = np.sqrt(((x - at[0]) * aspect) ** 2 + (y - at[1]) ** 2) / r; return pic + lin(col) * (k * np.exp(-d * d * 1.8))[..., None]


def disc(pic, at, r, col, edge=.004, k=1.):
    x, y = grid(pic.shape[0]); d = np.sqrt((x - at[0]) ** 2 + (y - at[1]) ** 2); m = (1 - smooth(r - edge, r + edge, d))[..., None] * k; return pic * (1 - m) + lin(col) * m


def stars(pic, seed, count=500, bottom=.6, col='#ffffff', k=1.):
    r, n, a = np.random.default_rng(seed), pic.shape[0], np.zeros(pic.shape[:2], np.float32)
    for x, y, b in zip(r.random(count), r.random(count) * bottom, r.random(count) ** 4): cv2.circle(a, (int(x * n * 16), int(y * n * 16)), int((.6 + 2. * b) * n / 1920 * 16), float(.25 + b), -1, cv2.LINE_AA, 4)
    return pic + lin(col) * (np.clip(a + blur(a, n / 500) * 1.5, 0, 2) * k)[..., None]


def ridge(pic, y, col, seed, rough=.05, cells=4, soft=.002, spikes=0, foot=None):
    """A far skyline: hills, dunes, roofs of a forest."""
    n = pic.shape[0]; h = noise(n, cells, seed, 5, .5)[n // 2] * rough
    if spikes:
        r = np.random.default_rng(seed)
        for _ in range(int(140 * max(1, cells / 6))):
            x, w, t = r.random() * n, n * r.uniform(.006, .016), r.uniform(.3, 1) * spikes; k = np.clip(1 - np.abs(np.arange(n) - x) / w, 0, 1); h = np.minimum(h, -t * k + h * (k > 0) * .3) if t else h
    x, yy = grid(n); m = smooth(-soft, soft, yy - (y + h)[None, :])[..., None]; c = lin(col)
    if foot is not None: k = smooth(0, .22, yy - y)[..., None]; c = c * (1 - k) + lin(foot) * k
    return pic * (1 - m) + c * m


def shafts(n, at, seed, spread=(-60, 60), count=9, width=.5, length=1.2, soft=.6, lean=0):
    """Beams from one point, 0 to 1. Angles are from straight down, to the right positive."""
    x, y = grid(n); dx, dy = x - at[0], y - at[1]; ang = np.degrees(np.arctan2(dx, dy)) - lean; r, out = np.random.default_rng(seed), np.zeros((n, n), np.float32)
    for _ in range(count):
        c, w = r.uniform(*spread), (spread[1] - spread[0]) / count * width * r.uniform(.4, 1.5); out += np.exp(-(((ang - c) / w) ** 2) * 1.5) * r.uniform(.35, 1)
    d = np.sqrt(dx * dx + dy * dy); return np.clip(out, 0, 1.4) * np.clip(1 - d / length, 0, 1) ** soft * smooth(0, .1, d + .05)


# ------------------------------------------------------------ air and light

def compose(r, n, sky, haze=None, start=.1, reach=.5, thick=1., power=1.3, low=0., low_col=None):
    """Lays the set over the sky with air between. start and reach are fractions of the stage's far distance.
    low > 0 adds ground mist that gathers with distance. Without a haze colour the sky itself is what shows through."""
    up = lambda a: cv2.resize(a, (n, n), interpolation=cv2.INTER_CUBIC) if a.shape[0] != n else a
    rgb, a, far, who = np.maximum(up(r['rgb']), 0), np.clip(up(r['a']), 0, 1), np.clip(up(r['far']), 0, 1), np.clip(up(r['who']), 0, 1)
    air = blur(sky, n / 18); hz = air if haze is None else np.broadcast_to(lin(haze), sky.shape)
    k = thick * (1 - np.exp(-np.power(np.clip((far - start) / reach, 0, None), power)))
    if low: x, y = grid(n); k = 1 - (1 - k) * (1 - low * smooth(start, start + reach, far) * smooth(.35, .75, y + noise(n, 3, 11, 4, .5, (1, 3)) * .08))
    k = np.clip(k, 0, 1)[..., None] * (a[..., None] > 0); body = rgb / np.maximum(a, 1e-3)[..., None]; body = body * (1 - k) + hz * k
    return body * a[..., None] + sky * (1 - a[..., None]), a, far, who


def beam(pic, m, col, k=.5, behind=None): m = m if behind is None else m * behind; return pic + lin(col) * (m * k)[..., None]


def bloom(pic, over=.8, k=.5, r=.02):
    n = pic.shape[0]; hot = np.maximum(pic - over, 0); hot = np.minimum(hot, 3.); return pic + (blur(hot, n * r) * .6 + blur(hot, n * r * 3.5) * .5) * k


def rim(pic, who, way, col, k=.6, width=.004, channels=(0, 1)):
    """Light drawn along the edges that face `way` (x right, y down), as an illustrator would to lift a figure off its ground."""
    n = pic.shape[0]; m = np.clip(sum(who[..., c] for c in channels), 0, 1); m = blur(m, n * .0008); d = np.float32(np.array(way) / np.hypot(*way) * width * ROOM * .66)
    out = np.clip(m - warp(m, np.float32(d[0]), np.float32(d[1])), 0, 1) * m; out = blur(out, n * .0009); return pic + (lin(col) * .75 + pic * .8 * lin(col)) * (out * k)[..., None]


def specks(pic, seed, count, col, size=(.0008, .003), box=(0, 0, 1, 1), k=1., soft=.0007, far=None, streak=None, avoid=None):
    """Dust, embers, bubbles or snow painted on top. streak: (dx, dy) draws each as a short dash."""
    r, n, cols = np.random.default_rng(seed), pic.shape[0], [col] if isinstance(col, str) else col
    for ci, c in enumerate(cols):
        a = np.zeros((n, n), np.float32)
        for _ in range(count // len(cols)):
            x, y, s, b = r.uniform(box[0], box[2]), r.uniform(box[1], box[3]), (size[0] + (size[1] - size[0]) * r.random() ** 2.5) * .8, r.uniform(.35, 1)
            if avoid is not None and avoid[min(n - 1, int(y * n)), min(n - 1, int(x * n))] > .3: continue
            p = (int(x * n * 16), int(y * n * 16))
            if streak: t = r.uniform(.5, 1.5); cv2.line(a, p, (int((x + streak[0] * t) * n * 16), int((y + streak[1] * t) * n * 16)), float(b), max(1, int(s * n)), cv2.LINE_AA, 4)
            else: cv2.circle(a, p, max(8, int(s * n * 16)), float(b), -1, cv2.LINE_AA, 4)
        a = blur(a, soft * n) if soft else a; a = a + blur(a, n * .004) * .8; pic = pic * (1 - np.clip(a * k, 0, 1)[..., None] * .5) + lin(c) * (a * k)[..., None]
    return pic


def bolt(pic, a, b, seed, col, k=1., rough=.16, width=.0022, forks=3):
    """A crackle of electricity from a to b."""
    r, n = np.random.default_rng(seed), pic.shape[0]; m = np.zeros((n, n), np.float32)
    a, b = spot(a), spot(b)

    def run(p, q, w, depth):
        pts = [np.array(p, float), np.array(q, float)]; s = np.hypot(*(pts[1] - pts[0])) * rough
        for _ in range(5): pts = [x for i in range(len(pts) - 1) for x in (pts[i], (pts[i] + pts[i + 1]) / 2 + r.normal(0, s, 2))] + [pts[-1]]; s *= .52
        cv2.polylines(m, [np.int32(np.array(pts) * n * 16)], False, 1., max(1, int(w * n)), cv2.LINE_AA, 4)
        if depth:
            for _ in range(forks): i = r.integers(4, len(pts) - 6); d = (pts[-1] - pts[0]) * r.uniform(.15, .35); t = r.normal(0, .7); d = np.array([d[0] * math.cos(t) - d[1] * math.sin(t), d[0] * math.sin(t) + d[1] * math.cos(t)]); run(pts[i], pts[i] + d, w * .5, 0)
    run(a, b, width, 1); return pic + (np.array([1, 1, 1], np.float32) * (m * 1.6)[..., None] + lin(col) * (blur(m, n * .004) * 1.6 + blur(m, n * .016) * 1.8)[..., None]) * k


def trail(pic, a, b, col, k=1., width=.004, bend=.0, hot='#ffffff'):
    """A shot in flight: bright at b, fading back to a."""
    n = pic.shape[0]; m = np.zeros((n, n), np.float32); a, b = np.array(spot(a), float), np.array(spot(b), float); nrm = np.array([-(b - a)[1], (b - a)[0]]); K = 40
    P0 = lambda t: a + (b - a) * t + nrm * bend * 4 * t * (1 - t)
    for i in range(K):
        t0, t1 = i / K, (i + 1) / K; cv2.line(m, tuple(np.int32(P0(t0) * n * 16).tolist()), tuple(np.int32(P0(t1) * n * 16).tolist()), float(t1 ** 1.6), max(1, int(width * n * (.25 + .75 * t1))), cv2.LINE_AA, 4)
    pic = pic + lin(col) * (m * 1.2 + blur(m, n * .006) * 1.5)[..., None] * k; return pic + lin(hot) * (np.power(m, 4) * .9)[..., None] * k


def unfinished(c, a, far, who, at, seed):
    """The Last Zone But One was never finished, and neither is its picture: the paint gives out towards the edges and
    leaves the pencil drawing on bare paper. Display values in and out."""
    n = c.shape[0]; x, y = grid(n); g = cv2.GaussianBlur(c @ HOT, (0, 0), n / 1600); e = np.zeros((n, n), np.float32)
    for s in (1.2, 2.6): s = s * n / 1920; q = cv2.GaussianBlur(g, (0, 0), s) - cv2.GaussianBlur(g, (0, 0), s * 1.7); e += np.clip(-q * 26 - .10, 0, 1)
    grain = .6 + .4 * noise(n, 260, seed, 2, .7); r = np.random.default_rng(seed); lines = np.zeros((n, n), np.float32); p = lambda u, v: tuple(int(c * n * 16) for c in spot((u, v)))
    for k in range(18): t = r.uniform(0, 2 * math.pi); cv2.line(lines, p(at[0] - math.cos(t) * 1.4, at[1] - math.sin(t) * 1.4), p(at[0] + math.cos(t) * 1.4, at[1] + math.sin(t) * 1.4), .35, 1, cv2.LINE_AA, 4)
    for k in range(5): cv2.ellipse(lines, tuple(int(c * n) for c in spot(at)), (int(n * ROOM * (.21 + .012 * k + r.uniform(0, .006))), int(n * ROOM * (.25 + .01 * k))), r.uniform(-14, 14), r.uniform(0, 90), r.uniform(290, 420), .45, max(1, n // 1100), cv2.LINE_AA)
    for yy in np.linspace(.08, .92, 9): cv2.line(lines, p(-.2, yy + r.uniform(-.004, .004)), p(1.2, yy + r.uniform(-.004, .004)), .18, 1, cv2.LINE_AA, 4)
    hatch = (np.sin((x * .8 + y) * n / 5.2) > .35) * smooth(.62, .3, g) * .35; pencil = np.clip(e * .9 + lines + hatch * (a > .5), 0, 1) * grain
    paper = np.array([.985, .945, .905], np.float32) * (1 + noise(n, 180, seed + 3, 3, .7) * .018)[..., None]; sheet = paper * (1 - pencil[..., None] * .72) + np.array([.42, .2, .3], np.float32) * pencil[..., None] * .72
    d = np.sqrt(((x - .5) / .40) ** 2 + ((y - .53) / .42) ** 2) + noise(n, 5, seed + 5, 4, .6, (1, 2.2)) * .16; m = smooth(.86, 1.12, d); keep = np.clip(blur(np.clip(who[..., 0] + who[..., 1], 0, 1), n * .004) * 1.2, 0, 1) * (1 - smooth(1.15, 1.5, d)); m = np.clip(m - keep * .75, 0, 1)[..., None]
    c = c * (1 - (lines * grain * .30 * (1 - np.clip(who[..., 0], 0, 1)) * smooth(.2, .3, far))[..., None]); return (c * (1 - m) + sheet * m).astype(np.float32)


# ------------------------------------------------------------ colour

def grade(pic, exposure=1., contrast=1.1, pivot=.36, sat=1.1, shadows=None, lights=None, split=.12, shoulder=.72):
    """To display values, with a soft shoulder, then a tint for the darks and one for the lights."""
    c = disp(pic * exposure); hi = c > shoulder; c = np.where(hi, shoulder + (1 - shoulder) * (1 - np.exp(-(c - shoulder) / (1 - shoulder))), c)
    l = (c @ HOT)[..., None]; c = l + (c - l) * sat; c = pivot * np.power(np.maximum(c, 0) / pivot, contrast) if contrast != 1 else c; l = np.clip(c @ HOT, 0, 1)[..., None]
    if shadows: c = c + (np.array(disp(lin(shadows))) - l) * split * (1 - smooth(0, .55, l))
    if lights: c = c + (np.array(disp(lin(lights))) - l) * split * .8 * smooth(.45, 1, l) * (1 - l * .4)
    return np.clip(c, 0, 1).astype(np.float32)


def vignette(pic, at=(.5, .5), r=(.62, .62), k=.45, col='#0a0714'):
    x, y = grid(pic.shape[0]); x, y = spot((x, y)); at = (at[0], at[1] + (1 - ROOM) * .3); d = np.sqrt(((x - at[0]) / r[0]) ** 2 + ((y - at[1]) / r[1]) ** 2); m = (smooth(.55, 1.35, d) * k)[..., None]; return pic * (1 - m) + pic * disp(lin(col)) * 1.4 * m


# ------------------------------------------------------------ brushwork

def flow(pic, s):
    """Which way strokes run: along edges, and in a slow swirl where there are none."""
    g = pic @ HOT; gx, gy = cv2.Sobel(g, cv2.CV_32F, 1, 0, ksize=3), cv2.Sobel(g, cv2.CV_32F, 0, 1, ksize=3); n = g.shape[0]
    a, b, c = blur(gx * gx, s), blur(gx * gy, s), blur(gy * gy, s); sw = noise(n, 2.5, 77, 2) * 1.2 + .25; w = 2e-4
    ex, ey = np.cos(sw * 2), np.sin(sw * 2); J1, J2 = (c - a) + ex * w, -2 * b + ey * w; th = .5 * np.arctan2(J2, J1); k = np.sqrt((a - c) ** 2 + 4 * b * b) / (a + c + w)
    return th.astype(np.float32), np.clip(k, 0, 1).astype(np.float32)


@nb.njit(parallel=True, fastmath=True, cache=True)
def kuwahara(p, th, an, rad, q=6.):
    """An anisotropic Kuwahara filter: flattens colour into dabs that follow the form and keeps edges sharp. rad is per pixel."""
    h, w = p.shape[:2]; out = np.empty_like(p); cs = np.array([math.cos(i * math.pi / 4) for i in range(8)], np.float32); sn = np.array([math.sin(i * math.pi / 4) for i in range(8)], np.float32)
    for y in nb.prange(h):
        m, s, tw = np.zeros((8, 3), np.float32), np.zeros((8, 3), np.float32), np.zeros(8, np.float32)
        for x in range(w):
            r = rad[y, x]
            if r < 1:
                for c in range(3): out[y, x, c] = p[y, x, c]
                continue
            m[:] = 0; s[:] = 0; tw[:] = 0; k = 1 + an[y, x] * .9; ra, rb = r * k, r / k; ct, st = math.cos(th[y, x]), math.sin(th[y, x])
            R = int(ra) + 1; ex = int(math.sqrt((ra * ct) ** 2 + (rb * st) ** 2)) + 1; ey = int(math.sqrt((ra * st) ** 2 + (rb * ct) ** 2)) + 1
            for j in range(-ey, ey + 1):
                yy = min(max(y + j, 0), h - 1)
                for i in range(-ex, ex + 1):
                    u, v = (i * ct + j * st) / ra, (-i * st + j * ct) / rb; d2 = u * u + v * v
                    if d2 > 1: continue
                    xx = min(max(x + i, 0), w - 1); g = math.exp(-2. * d2); c0, c1, c2 = p[yy, xx, 0], p[yy, xx, 1], p[yy, xx, 2]
                    for a in range(8):
                        f = u * cs[a] + v * sn[a]; e = -u * sn[a] + v * cs[a]; f = f + .12 - 1.1 * e * e
                        if f <= 0: continue
                        W = f * f * g; tw[a] += W; m[a, 0] += W * c0; m[a, 1] += W * c1; m[a, 2] += W * c2; s[a, 0] += W * c0 * c0; s[a, 1] += W * c1 * c1; s[a, 2] += W * c2 * c2
            o0 = o1 = o2 = tot = 0.
            for a in range(8):
                if tw[a] <= 0: continue
                k0, k1, k2 = m[a, 0] / tw[a], m[a, 1] / tw[a], m[a, 2] / tw[a]; var = abs(s[a, 0] / tw[a] - k0 * k0) + abs(s[a, 1] / tw[a] - k1 * k1) + abs(s[a, 2] / tw[a] - k2 * k2)
                W = 1. / (1. + (255. * math.sqrt(var)) ** q * 1e-3) + 1e-6; tot += W; o0 += W * k0; o1 += W * k1; o2 += W * k2
            out[y, x, 0], out[y, x, 1], out[y, x, 2] = o0 / tot, o1 / tot, o2 / tot
    return out


def bristles(seed=3, k=10, L=128, W=32):
    """A handful of brush marks: streaks along the stroke, ragged ends. Second channel is the paint's height."""
    r, out = np.random.default_rng(seed), np.zeros((k, W, L, 2), np.float32); v = np.linspace(-1, 1, W)[:, None]; u = np.linspace(-1, 1, L)[None]
    for i in range(k):
        hair = cv2.GaussianBlur(r.standard_normal((W, 1)).astype(np.float32), (1, 5), .9) * 1.6; run = cv2.GaussianBlur(r.standard_normal((W, L)).astype(np.float32), (61, 3), 0, None, 0) * 3.
        ends = np.clip((1 - np.abs(u + hair * .13)) * 5, 0, 1); side = np.clip((1 - np.abs(v) ** 2.2) * 2.6 + hair * .35 * np.abs(v), 0, 1); dry = np.clip(1.15 + run * .5 + hair * .3 - (u + 1) * .28, 0, 1)
        out[i, ..., 0] = ends * side * dry; out[i, ..., 1] = hair + run * .5
    return out


@nb.njit(fastmath=True, cache=True)
def lay(can, ref, rel, S, marks, sig):
    """Lays strokes in order. Each keeps to pixels whose own colour is close to its paint, so forms stay clean."""
    h, w = can.shape[:2]; mh, mw = marks.shape[1], marks.shape[2]
    for i in range(S.shape[0]):
        x, y, th, L, W, a0, c0, c1, c2 = S[i, 0], S[i, 1], S[i, 2], S[i, 3], S[i, 4], S[i, 5], S[i, 6], S[i, 7], S[i, 8]; b = int(S[i, 9]); bend = S[i, 10]
        ct, st = math.cos(th), math.sin(th); ex = int(abs(ct) * L + abs(st) * W + abs(bend) * L) + 1; ey = int(abs(st) * L + abs(ct) * W + abs(bend) * L) + 1
        for yy in range(max(0, int(y) - ey), min(h, int(y) + ey + 1)):
            for xx in range(max(0, int(x) - ex), min(w, int(x) + ex + 1)):
                dx, dy = xx - x, yy - y; u = (dx * ct + dy * st) / L
                if u <= -1 or u >= 1: continue
                v = (-dx * st + dy * ct - bend * L * (u * u - .33)) / W
                if v <= -1 or v >= 1: continue
                bu, bv = int((u + 1) * .5 * mw), int((v + 1) * .5 * mh); a = marks[b, bv, bu, 0] * a0
                if a <= .01: continue
                d = (ref[yy, xx, 0] - c0) ** 2 + (ref[yy, xx, 1] - c1) ** 2 + (ref[yy, xx, 2] - c2) ** 2; a *= math.exp(-d * sig)
                if a <= .01: continue
                can[yy, xx, 0] += (c0 - can[yy, xx, 0]) * a; can[yy, xx, 1] += (c1 - can[yy, xx, 1]) * a; can[yy, xx, 2] += (c2 - can[yy, xx, 2]) * a; rel[yy, xx] += (marks[b, bv, bu, 1] - rel[yy, xx]) * a


def brush(pic, who, seed=1, size=1., bold=1., detail=None):
    """The whole brush pass. detail: 0 to 1 map of where to work finer (besides faces)."""
    n = pic.shape[0]; u = n / 1920 * size; people, keep = np.clip(who[..., 0] + who[..., 1], 0, 1), np.clip(who[..., 2], 0, 1)
    face = np.clip(blur(np.clip(keep * 1.5, 0, 1), 26 * u) * 3.2, 0, 1); eye = np.clip(blur(keep, 3 * u) * 2.5, 0, 1); fine = np.clip(np.maximum(blur(people, 3 * u) * .62, face * .9), 0, 1)
    if detail is not None: fine = np.maximum(fine, detail)
    th, an = flow(cv2.GaussianBlur(pic, (0, 0), 1.5 * u), 5 * u); rad = (7.5 * (1 - fine) + 2.2 * fine) * u * bold; rad = np.where(eye > .35, 0, rad).astype(np.float32); flat = kuwahara(pic, th, an, rad)
    r, marks = np.random.default_rng(seed), bristles(); can, rel = flat.copy(), np.zeros((n, n), np.float32)
    for L, W, cover, a, lo, hi in ((78, 17, 1.6, .62, 0, .25), (44, 10, 2.0, .6, 0, .6), (24, 5.2, 2.2, .55, .0, .85), (12, 2.8, 1.7, .5, .3, 1.01)):
        L, W = L * u, W * u; m = int(n * n / (4 * L * W) * cover); x, y = r.random(m) * n, r.random(m) * n; ix, iy = x.astype(int).clip(0, n - 1), y.astype(int).clip(0, n - 1); f = fine[iy, ix]; ok = (f >= lo) & (f <= hi) & (eye[iy, ix] < .3); x, y, ix, iy = x[ok], y[ok], ix[ok], iy[ok]; m = len(x)
        c = flat[iy, ix]; j = r.standard_normal((m, 1)) * .022 * bold; c = np.clip(c * (1 + j * 1.2) + j * .4 + r.standard_normal((m, 3)) * .008 * bold, 0, 1); k = r.uniform(.7, 1.25, m)
        S = np.column_stack([x, y, th[iy, ix] + r.normal(0, .13, m), L * k, W * r.uniform(.7, 1.3, m), a * r.uniform(.6, 1.1, m), c, r.integers(0, len(marks), m), r.normal(0, .07, m)]).astype(np.float32); lay(can, flat, rel, S, marks, 55.)
    # paint has thickness: light it a little from the upper left
    e = cv2.GaussianBlur(rel, (0, 0), .8 * u); dx, dy = cv2.Sobel(e, cv2.CV_32F, 1, 0, ksize=3), cv2.Sobel(e, cv2.CV_32F, 0, 1, ksize=3); can = can * (1 + np.clip((dx + dy) * .013 * bold, -.045, .045) * (1 - fine * .75))[..., None]
    k = (eye * .9)[..., None]; can = can * (1 - k) + pic * k; soft = cv2.GaussianBlur(can, (0, 0), 1.6 * u); return np.clip(can + (can - soft) * (.35 + .35 * fine[..., None]), 0, 1).astype(np.float32)
