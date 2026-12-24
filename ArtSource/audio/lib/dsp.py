"""Mixing and measuring. Music is processed as a circle: every filter, reverb and delay wraps from the
end of the loop onto its start, so the seam is as smooth as any other sample."""
import numpy as np
from numba import njit
from scipy import fft as sfft
from scipy import signal
from scipy.ndimage import minimum_filter1d, uniform_filter1d

SR = 44100


def db(x):
    return 20 * np.log10(np.maximum(np.abs(x), 1e-12))


def undb(x):
    return 10 ** (x / 20)


# ---------------------------------------------------------------- circular filters

def curve(n, low=None, high=None, shelves=(), bells=()):
    """Magnitude response for an n-sample circular buffer. low/high are (hz, order) cuts,
    shelves are (hz, gain db, 'lo'|'hi'), bells are (hz, gain db, octaves)."""
    f = sfft.rfftfreq(n, 1 / SR)
    f[0] = 1e-3
    g = np.ones(len(f), np.float32)
    if low: g *= (1 / np.sqrt(1 + (low[0] / f) ** (2 * low[1]))).astype(np.float32)
    if high: g *= (1 / np.sqrt(1 + (f / high[0]) ** (2 * high[1]))).astype(np.float32)
    for hz, gain, side in shelves:
        s = 1 / (1 + (f / hz) ** (2 if side == 'lo' else -2))
        g *= undb(gain * s).astype(np.float32)
    for hz, gain, width in bells:
        g *= undb(gain * np.exp(-0.5 * (np.log2(f / hz) / (width / 2)) ** 2)).astype(np.float32)
    return g


def circular(x, gain):
    return sfft.irfft(sfft.rfft(x, axis=0) * gain[:, None], x.shape[0], axis=0).astype(np.float32)


def convolve_circular(x, ir):
    n = x.shape[0]
    return sfft.irfft(sfft.rfft(x, axis=0) * sfft.rfft(ir, n, axis=0), n, axis=0).astype(np.float32)


# What a warm, clear mix measures like: share of the total per octave, in dB.
TARGET = {63: -9, 125: -4.5, 250: -3.2, 500: -4, 1000: -6.5, 2000: -10.5, 4000: -15.5, 8000: -22}


def octaves(x):
    f, p = signal.welch(x.mean(axis=1), SR, nperseg=8192)
    total = p.sum()
    return {c: float(10 * np.log10(p[(f >= c / 2 ** .5) & (f < c * 2 ** .5)].sum() / total + 1e-9)) for c in TARGET}


def balance(x, amount=0.6, most=5.0):
    """Leans the whole mix part of the way towards TARGET with one broad curve. This stands in for the ear that would
    otherwise notice a dull or boomy mix; `amount` below 1 leaves each piece its own colour."""
    have = octaves(x)
    fix = {c: float(np.clip(amount * (TARGET[c] - have[c]), -most * .8, most)) for c in TARGET}
    f = sfft.rfftfreq(len(x), 1 / SR); f[0] = 1
    gain = np.interp(np.log2(f), np.log2(list(fix)), list(fix.values()))
    return circular(x, undb(gain).astype(np.float32)), fix


# ---------------------------------------------------------------- reverb

ROOMS = {  # seconds to fall 60 dB in the lows, mids and highs; pre-delay ms; brightness cut hz
    'room': (0.7, 0.6, 0.35, 8, 9000),
    'chamber': (1.5, 1.3, 0.7, 14, 8500),
    'hall': (2.6, 2.3, 1.1, 22, 8000),
    'cathedral': (4.6, 4.2, 1.9, 32, 7500),
    'deep': (5.2, 3.8, 1.2, 28, 4200),
    'plate': (1.7, 1.9, 1.3, 6, 11000),
}


def impulse(kind, seed=11):
    lo, mid, hi, pre, cut = ROOMS[kind]
    rng = np.random.default_rng(seed)
    n = int(SR * lo * 1.15)
    t = np.arange(n) / SR
    out = np.zeros((n, 2), np.float64)
    centres = [90, 180, 360, 720, 1440, 2880, 5760, 11520]
    for i, c in enumerate(centres):
        rt = np.interp(np.log2(c), [np.log2(150), np.log2(1000), np.log2(8000)], [lo, mid, hi])
        band = signal.butter(2, [c / np.sqrt(2), min(c * np.sqrt(2), SR * 0.49)], 'band', fs=SR, output='sos')
        noise = signal.sosfilt(band, rng.standard_normal((n, 2)), axis=0)
        noise /= np.sqrt(np.mean(noise ** 2))
        weight = 1.0 if c < cut else 0.4
        out += weight * noise * np.exp(-6.91 * t / rt)[:, None]
    # The tail swells in over the first few ms; a handful of early reflections sit in front of it.
    out *= (1 - np.exp(-t / 0.012))[:, None]
    scale = np.sqrt(np.mean(out[:2000] ** 2))
    for _ in range(14):
        at = int(SR * rng.uniform(0.004, 0.055))
        out[at, rng.integers(0, 2)] += scale * rng.choice([-1, 1]) * rng.uniform(2, 5) * np.exp(-at / SR / 0.04)
    out = np.concatenate([np.zeros((int(SR * pre / 1000), 2)), out])
    sos = signal.butter(1, cut, 'low', fs=SR, output='sos')
    out = signal.sosfilt(sos, out, axis=0)
    fade = int(0.1 * SR)
    out[-fade:] *= np.linspace(1, 0, fade)[:, None] ** 2
    return (out / np.sqrt(np.sum(out ** 2) / 2)).astype(np.float32)


def echo(x, seconds, feedback=0.35, taps=5, cut=3500, pingpong=True):
    """Tempo echo, darker with every repeat, wrapped round the loop."""
    n = x.shape[0]
    out = np.zeros_like(x)
    tone = curve(n, low=(250, 1), high=(cut, 1))
    wet = x
    for i in range(1, taps + 1):
        wet = circular(wet, tone) * feedback
        if pingpong: wet = wet[:, ::-1]
        out += np.roll(wet, int(round(seconds * SR * i)), axis=0)
    return out


def chorus(x, cycles, depth_ms=3.0, base_ms=12.0, mix=0.5):
    """cycles is a whole number over the loop, so the wobble also closes on itself."""
    n = x.shape[0]
    t = np.arange(n)
    out = np.empty_like(x)
    for c in range(2):
        lag = (base_ms + depth_ms * np.sin(2 * np.pi * cycles * t / n + c * np.pi / 2)) * SR / 1000
        at = t - lag
        i = np.floor(at).astype(np.int64)
        f = (at - i).astype(np.float32)
        out[:, c] = x[i % n, c] * (1 - f) + x[(i + 1) % n, c] * f
    return x * (1 - mix * 0.5) + out * mix * 0.7


def place(mono, pan):
    """Equal-power pan, -1 left to 1 right."""
    a = (pan + 1) * np.pi / 4
    return np.stack([mono * np.cos(a), mono * np.sin(a)], axis=1).astype(np.float32) * 1.414


def repan(x, pan, width=1.0):
    """Narrows a stereo recording, then leans it to one side."""
    mid, side = (x[:, 0] + x[:, 1]) / 2, (x[:, 0] - x[:, 1]) / 2 * width
    a = (pan + 1) * np.pi / 4
    return np.stack([(mid + side) * np.cos(a), (mid - side) * np.sin(a)], axis=1).astype(np.float32) * 1.414


# ---------------------------------------------------------------- dynamics

@njit(cache=True)
def _compress(level, thresh, ratio, knee, att, rel):
    out = np.empty(len(level), np.float32)
    env = 0.0
    for i in range(len(level)):
        over = level[i] - thresh
        if over <= -knee / 2: want = 0.0
        elif over >= knee / 2: want = over * (1 - 1 / ratio)
        else: want = (1 - 1 / ratio) * (over + knee / 2) ** 2 / (2 * knee)
        env += (want - env) * (att if want > env else rel)
        out[i] = env
    return out


def compress(x, thresh, ratio=2.0, knee=8.0, attack=0.025, release=0.25, loop=True):
    """Bus compressor. In loop mode it runs twice round and keeps the second lap, so its memory joins up."""
    src = np.concatenate([x, x]) if loop else x
    power = uniform_filter1d(np.mean(src ** 2, axis=1), int(0.01 * SR), mode='wrap')
    level = 10 * np.log10(np.maximum(power, 1e-10)).astype(np.float32)
    cut = _compress(level, thresh, ratio, knee, 1 - np.exp(-1 / (attack * SR)), 1 - np.exp(-1 / (release * SR)))
    if loop: cut = cut[len(x):]
    return (x * undb(-cut)[:, None]).astype(np.float32), cut


def true_peak(x):
    """Highest level between samples, 4x oversampled, in dBTP."""
    x = x[:, None] if x.ndim == 1 else x
    top = 0.0
    for c in range(x.shape[1]):
        for at in range(0, len(x), SR * 20):
            piece = x[max(0, at - 64):at + SR * 20 + 64, c]
            top = max(top, float(np.max(np.abs(signal.resample_poly(piece, 4, 1)))))
    return float(db(top))


def limit(x, ceiling=-1.5, look=0.004):
    """Lookahead limiter on the 4x oversampled peak. Quiet music passes through untouched."""
    peak = np.zeros(len(x), np.float32)
    for c in range(x.shape[1]):
        up = np.abs(signal.resample_poly(x[:, c], 4, 1))[:4 * len(x)].reshape(-1, 4).max(axis=1)
        peak = np.maximum(peak, up)
    want = np.minimum(1, undb(ceiling) / np.maximum(peak, 1e-9))
    if want.min() >= 1: return x
    w = int(look * SR)
    held = minimum_filter1d(want, 2 * w + 1, mode='wrap')
    return (x * uniform_filter1d(held, w, mode='wrap')[:, None]).astype(np.float32)


# ---------------------------------------------------------------- loudness, ITU-R BS.1770-4

def _k_filters():
    def shelf(f0, gain, q):
        k = np.tan(np.pi * f0 / SR); vh = 10 ** (gain / 20); vb = vh ** 0.4996667741545416
        a0 = 1 + k / q + k * k
        return [(vh + vb * k / q + k * k) / a0, 2 * (k * k - vh) / a0, (vh - vb * k / q + k * k) / a0, 1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0]

    def highpass(f0, q):
        k = np.tan(np.pi * f0 / SR); a0 = 1 + k / q + k * k
        return [1, -2, 1, 1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0]
    return np.array([shelf(1681.974450955533, 3.999843853973347, 0.7071752369554196), highpass(38.13547087602444, 0.5003270373238773)])


K = _k_filters()


def blocks(x, seconds=0.4, hop=0.1):
    x = x[:, None] if x.ndim == 1 else x
    y = signal.sosfilt(K, x, axis=0)
    power = np.cumsum(np.concatenate([[0], np.sum(y ** 2, axis=1)]))
    w, h = int(seconds * SR), int(hop * SR)
    if len(x) < w: return np.array([power[-1] / len(x)])
    at = np.arange(0, len(x) - w + 1, h)
    return (power[at + w] - power[at]) / w


def lufs(x):
    p = blocks(x)
    loud = -0.691 + 10 * np.log10(np.maximum(p, 1e-12))
    keep = loud > -70
    if not keep.any(): return -99.0
    gate = -0.691 + 10 * np.log10(np.mean(p[keep])) - 10
    keep &= loud > gate
    return float(-0.691 + 10 * np.log10(np.mean(p[keep])))


def loudness_range(x):
    """Spread between quiet and loud passages in LU (EBU Tech 3342)."""
    p = blocks(x, 3.0, 0.5)
    loud = -0.691 + 10 * np.log10(np.maximum(p, 1e-12))
    keep = loud > -70
    if keep.sum() < 3: return 0.0
    gate = 10 * np.log10(np.mean(p[keep])) - 0.691 - 20
    s = loud[keep & (loud > gate)]
    return float(np.percentile(s, 95) - np.percentile(s, 10))
