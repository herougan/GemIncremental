"""Our own instruments, for the sounds a General MIDI set doesn't have. Each voice takes
(hz, seconds held, loudness 0..1, rng) and returns mono or stereo samples, release included."""
import numpy as np
from numba import njit
from scipy import signal

SR = 44100
TAU = 2 * np.pi


def env(n, attack, release, held, curve=1.0):
    """Rise, hold, then fall away over release seconds after held seconds."""
    t = np.arange(n) / SR
    up = np.clip(t / max(attack, 1e-4), 0, 1)
    up = 0.5 - 0.5 * np.cos(np.pi * up)
    down = np.exp(-np.maximum(0, t - held) / max(release / 4.6, 1e-4))
    return up * down ** curve


def tidy(x, ms=8):
    """Fades the last few ms so nothing ends on a step."""
    k = min(len(x), int(SR * ms / 1000))
    x[-k:] = (x[-k:].T * np.linspace(1, 0, k)).T
    return x


def glass(hz, held, v, rng, decay=2.6, bright=1.0):
    """Struck crystal: a pure tone with quickly fading inharmonic partials, and a tiny beat between two halves of the glass."""
    n = int(SR * min(decay * 1.5 * (440 / hz) ** 0.25 + 0.2, 6))
    t = np.arange(n) / SR
    base = decay * (440 / hz) ** 0.35
    out = np.zeros((n, 2))
    for ratio, amp, life in ((1, 1, 1), (2.001, .22, .7), (2.76, .20 * bright, .34), (4.02, .08 * bright, .3), (5.40, .10 * bright * v, .16), (8.93, .05 * bright * v, .08)):
        f = hz * ratio
        if f > 15000: continue
        a = amp * np.exp(-4.6 * t / (base * life))
        for c, off in enumerate((-.35, .35)):
            out[:, c] += a * np.sin(TAU * (f + off * min(ratio, 2)) * t + rng.uniform(0, .5))
    out *= (np.clip(t / .003, 0, 1) * v)[:, None]
    return tidy(out, 60)


def bowed_glass(hz, held, v, rng):
    """A wet finger round a rim: slow swell, almost no overtones, slight shiver."""
    n = int(SR * (held + 1.8))
    t = np.arange(n) / SR
    out = np.zeros((n, 2))
    shiver = 1 + .10 * np.sin(TAU * (4.1 + rng.uniform(-.4, .4)) * t + rng.uniform(0, 6))
    for ratio, amp in ((1, 1), (2.0, .16), (3.01, .05), (4.24, .03)):
        for c in range(2):
            out[:, c] += amp * np.sin(TAU * hz * ratio * t + rng.uniform(0, TAU) + .15 * np.sin(TAU * .23 * t + c))
    return tidy(out * (shiver * env(n, .45, 1.6, held) * v)[:, None], 40)


def warm_pad(hz, held, v, rng, attack=1.1, release=1.8, dark=1.7, top=2600):
    """Three slightly mistuned voices built from soft harmonics, spread left to right."""
    n = int(SR * (held + release))
    t = np.arange(n) / SR
    out = np.zeros((n, 2))
    for cents, pan in ((-6, .15), (0, .5), (6.5, .85)):
        f = hz * 2 ** (cents / 1200)
        drift = .6 * np.sin(TAU * rng.uniform(.08, .2) * t + rng.uniform(0, 6))
        tone = np.zeros(n)
        for h in range(1, 14):
            if f * h > top * 2: break
            tone += h ** -dark / (1 + (f * h / top) ** 4) * np.sin(h * (TAU * f * t + drift) + rng.uniform(0, TAU))
        out[:, 0] += tone * np.sqrt(1 - pan); out[:, 1] += tone * np.sqrt(pan)
    breathe = 1 + .08 * np.sin(TAU * rng.uniform(.1, .22) * t + rng.uniform(0, 6))
    return tidy(out * (env(n, attack, release, held) * breathe * v)[:, None], 40)


def hollow_pad(hz, held, v, rng):
    """Odd harmonics only, slowly swaying in pitch: something nearly a voice."""
    n = int(SR * (held + 2.2))
    t = np.arange(n) / SR
    out = np.zeros((n, 2))
    for c in range(2):
        sway = TAU * hz * t + 1.4 * np.sin(TAU * .17 * t + c * 1.3 + rng.uniform(0, 1))
        for h, a in ((1, 1), (3, .22), (5, .07), (7, .025)): out[:, c] += a * np.sin(h * sway)
    return tidy(out * (env(n, 1.0, 2.0, held) * v)[:, None], 40)


def sub(hz, held, v, rng):
    """Round bass: a sine with just enough second and third harmonic to be heard on a phone."""
    n = int(SR * (held + .18))
    t = np.arange(n) / SR
    x = np.sin(TAU * hz * t) + .38 * np.sin(TAU * 2 * hz * t + .3) + .16 * np.sin(TAU * 3 * hz * t + .9) + .05 * np.sin(TAU * 4 * hz * t)
    return tidy(np.tanh(1.2 * x) * env(n, .012, .16, held) * (.75 + .25 * np.exp(-t / .25)) * v)


@njit(cache=True)
def _string(noise, period, damp, stretch, n):
    size = len(noise)
    buf = noise.copy()
    out = np.empty(n)
    last, i = 0.0, 0
    frac = period - size
    prev = 0.0
    for k in range(n):
        s = buf[i]
        out[k] = s
        low = damp * s + (1 - damp) * last
        last = s
        y = (1 - frac) * low + frac * prev   # part-sample tuning
        prev = low
        buf[i] = y * stretch
        i += 1
        if i == size: i = 0
    return out


def pluck(hz, held, v, rng, damp=.55, life=3.0, soft=3200):
    """Plucked string (Karplus-Strong), softened with the loudness."""
    n = int(SR * min(max(held + .4, life * .8), 4))
    period = SR / hz - (1 - damp)
    size = int(period)
    noise = rng.uniform(-1, 1, size)
    sos = signal.butter(1, min(soft * (.4 + v), 15000), 'low', fs=SR, output='sos')
    noise = signal.sosfilt(sos, np.concatenate([noise, noise]))[size:]
    noise -= noise.mean()
    x = _string(noise, period, damp, 10 ** (-3 * size / SR / life), n)
    x = x / (np.max(np.abs(x)) + 1e-9)
    t = np.arange(n) / SR
    return tidy(x * np.exp(-np.maximum(0, t - held) / .25) * v, 30)


def fm_bell(hz, held, v, rng, ratio=3.5, index=1.6, decay=1.8):
    n = int(SR * (decay * 1.3 + .1))
    t = np.arange(n) / SR
    out = np.zeros((n, 2))
    for c in range(2):
        m = index * v * np.exp(-t / (decay * .22)) * np.sin(TAU * hz * ratio * t + c * .4)
        out[:, c] = np.sin(TAU * (hz + c * .5) * t + m)
    return tidy(out * (np.clip(t / .002, 0, 1) * np.exp(-4.6 * t / decay) * v)[:, None], 40)


@njit(cache=True)
def _svf(x, cutoff, q, sr):
    """State-variable low-pass with a cutoff per sample."""
    out = np.empty(len(x))
    lo = bp = 0.0
    r = 1 / q
    for i in range(len(x)):
        g = np.tan(np.pi * min(cutoff[i], sr * .45) / sr)
        h = 1 / (1 + r * g + g * g)
        hp = (x[i] - (r + g) * bp - lo) * h
        v1 = g * hp + bp
        bp = g * hp + v1
        v2 = g * v1 + lo
        lo = g * v1 + v2
        out[i] = v2
    return out


def lowpass(x, cutoff, q=.8):
    cutoff = np.broadcast_to(np.asarray(cutoff, float), x.shape[:1]).copy()
    return _svf(x.astype(float), cutoff, q, SR)


def saw(hz, n, phase=0.0, top=12000):
    """Band-limited sawtooth."""
    t = np.arange(n) / SR
    out = np.zeros(n)
    for h in range(1, max(2, min(60, int(top / hz)))): out += np.sin(TAU * h * hz * t + phase * h) / h
    return out * 2 / np.pi


def synth_pluck(hz, held, v, rng, bright=2400, decay=.22, q=1.1):
    """Soft filtered saw, for arpeggios."""
    n = int(SR * (held + .5))
    t = np.arange(n) / SR
    x = saw(hz, n, rng.uniform(0, 6), 9000) + .5 * saw(hz * 1.004, n, rng.uniform(0, 6), 9000)
    x = lowpass(x, 220 + hz + bright * v * np.exp(-t / decay), q)
    return tidy(x * np.clip(t / .004, 0, 1) * np.exp(-t / (decay * 2.6)) * np.exp(-np.maximum(0, t - held) / .08) * v, 30)


def synth_bass(hz, held, v, rng, bright=500):
    n = int(SR * (held + .15))
    t = np.arange(n) / SR
    x = .6 * saw(hz, n, 0, 3000) + .8 * np.sin(TAU * hz * t)
    x = lowpass(x, 90 + hz * 1.6 + bright * v * np.exp(-t / .12), .9)
    return tidy(np.tanh(x) * env(n, .006, .12, held) * v)


def whistle(hz, held, v, rng):
    """A theremin-like sine that slides in from just below and shivers."""
    n = int(SR * (held + .5))
    t = np.arange(n) / SR
    bend = -.6 * np.exp(-t / .07) + .18 * np.clip((t - .25) / .5, 0, 1) * np.sin(TAU * 5.2 * t)
    ph = TAU * np.cumsum(hz * 2 ** (bend / 12)) / SR
    return tidy((np.sin(ph) + .12 * np.sin(2 * ph) + .05 * np.sin(3 * ph)) * env(n, .09, .4, held) * v)


def moan(hz, held, v, rng):
    """A distant whale: a slow glide up and over with a hollow formant."""
    n = int(SR * (held + 1.2))
    t = np.arange(n) / SR
    glide = 5 * np.sin(np.pi * np.clip(t / (held + .6), 0, 1)) ** 2 - 2 * t / (held + 1)
    ph = TAU * np.cumsum(hz * 2 ** (glide / 12)) / SR
    x = np.sin(ph) + .35 * np.sin(2 * ph + .5 * np.sin(ph)) + .12 * np.sin(3 * ph)
    return tidy(x * env(n, .7, 1.1, held) * v, 60)


# ---------------------------------------------------------------- percussion; hz sets the tuning

def noise(n, rng, lo=None, hi=None, order=2):
    x = rng.standard_normal(n + 2000)
    if lo and hi: sos = signal.butter(order, [lo, hi], 'band', fs=SR, output='sos')
    elif lo: sos = signal.butter(order, lo, 'high', fs=SR, output='sos')
    elif hi: sos = signal.butter(order, hi, 'low', fs=SR, output='sos')
    else: return x[2000:]
    x = signal.sosfilt(sos, x)[2000:]
    return x / (np.sqrt(np.mean(x ** 2)) + 1e-9)


def soft_kick(hz, held, v, rng):
    n = int(SR * .38)
    t = np.arange(n) / SR
    ph = TAU * np.cumsum(47 + 90 * np.exp(-t / .022)) / SR
    return tidy((np.sin(ph) * np.exp(-t / .11) + .05 * noise(n, rng, hi=2500) * np.exp(-t / .006)) * np.clip(t / .002, 0, 1) * v, 20)


def deep_drum(hz, held, v, rng):
    """A big skin struck with a soft beater."""
    n = int(SR * 1.3)
    t = np.arange(n) / SR
    f = 62 * 2 ** ((hz_to_step(hz) - 60) / 12)
    x = np.zeros(n)
    for r, a, life in ((1, 1, .42), (1.59, .45, .2), (2.14, .3, .14), (2.65, .18, .1), (3.6, .1, .06)):
        x += a * np.sin(TAU * np.cumsum(f * r * (1 + .25 * np.exp(-t / .03))) / SR) * np.exp(-t / life)
    x += .16 * noise(n, rng, 120, 1400) * np.exp(-t / .02)
    return tidy(x * np.clip(t / .003, 0, 1) * v, 60)


def shaker(hz, held, v, rng):
    n = int(SR * .13)
    t = np.arange(n) / SR
    x = noise(n, rng, 4500, 10500)
    return tidy(x * np.sin(np.pi * np.clip(t / .05, 0, 1)) ** 1.5 * np.exp(-t / .03) * v * .5 + x * .1 * np.exp(-t / .02) * v, 10)


def hat(hz, held, v, rng):
    n = int(SR * .07)
    t = np.arange(n) / SR
    return tidy(noise(n, rng, 6500, 13000) * np.exp(-t / .014) * v * .4, 8)


def brush(hz, held, v, rng):
    n = int(SR * .22)
    t = np.arange(n) / SR
    return tidy(noise(n, rng, 900, 6500, 1) * np.clip(t / .012, 0, 1) * np.exp(-t / .055) * v * .5, 20)


def tick(hz, held, v, rng):
    """A clock escapement."""
    n = int(SR * .06)
    t = np.arange(n) / SR
    f = hz
    x = np.sin(TAU * f * t) * np.exp(-t / .006) + .6 * np.sin(TAU * f * 2.71 * t) * np.exp(-t / .003) + .2 * noise(n, rng, 2500) * np.exp(-t / .0015)
    return tidy(x * v, 5)


def hand_drum(hz, held, v, rng):
    """Goblet drum: low notes ring open, high ones slap."""
    step = hz_to_step(hz)
    n = int(SR * .5)
    t = np.arange(n) / SR
    if step < 62:
        x = np.sin(TAU * np.cumsum(92 * (1 + .35 * np.exp(-t / .018))) / SR) * np.exp(-t / .13) + .1 * noise(n, rng, 200, 1500) * np.exp(-t / .012)
    else:
        x = .5 * np.sin(TAU * 410 * t) * np.exp(-t / .03) + .35 * np.sin(TAU * 655 * t) * np.exp(-t / .022) + .22 * noise(n, rng, 1500, 7000) * np.exp(-t / .012)
    return tidy(x * np.clip(t / .0015, 0, 1) * v, 20)


def hz_to_step(hz):
    return int(round(69 + 12 * np.log2(hz / 440)))


# ---------------------------------------------------------------- weather and small noises, laid along a whole loop

def _circle_noise(n, rng, lo, hi, order=1):
    """Noise that joins up end to start, shaped in frequency."""
    f = np.fft.rfftfreq(n, 1 / SR); f[0] = 1e-3
    mag = 1 / np.sqrt(1 + (lo / f) ** (4 * order)) / np.sqrt(1 + (f / hi) ** (4 * order))
    x = np.fft.irfft(mag * np.exp(1j * rng.uniform(0, TAU, len(f))), n)
    return x / np.sqrt(np.mean(x ** 2))


def _sway(n, rng, cycles, lo=.2, hi=1.0):
    """A slow, uneven swell that repeats exactly once per loop."""
    t = np.arange(n) / n
    x = sum(np.sin(TAU * c * t + rng.uniform(0, TAU)) / (i + 1) ** .5 for i, c in enumerate(cycles))
    x = (x - x.min()) / (x.max() - x.min())
    return lo + (hi - lo) * x


def wind(n, rng, lo=250, hi=900, cycles=(5, 8, 13), floor=.15):
    return np.stack([_circle_noise(n, rng, lo, hi) * _sway(n, rng, cycles, floor) for _ in range(2)], axis=1)


def surf(n, rng):
    return wind(n, rng, 180, 700, (7, 11, 17), .25) + .25 * wind(n, rng, 1500, 4000, (7, 11, 17), .05)


def scatter(n, rng, count, make, pan=.8):
    """Sprinkles `count` little sounds round the loop, never two close together."""
    out = np.zeros((n, 2), np.float32)
    slots = (np.arange(count) + rng.uniform(.15, .85, count)) / count
    for s in slots:
        x = make(rng)
        i = (int(s * n) + np.arange(len(x))) % n
        p = (rng.uniform(-pan, pan) + 1) * np.pi / 4
        out[i, 0] += x * np.cos(p); out[i, 1] += x * np.sin(p)
    return out


def bird(rng):
    """Two or three soft chirps."""
    out = []
    f = rng.uniform(2300, 3600)
    for _ in range(rng.integers(2, 5)):
        n = int(SR * rng.uniform(.05, .11)); t = np.arange(n) / n
        sweep = f * (1 + rng.uniform(-.18, .25) * np.sin(np.pi * t))
        out += [np.sin(TAU * np.cumsum(sweep) / SR) * np.sin(np.pi * t) ** 1.5, np.zeros(int(SR * rng.uniform(.03, .1)))]
    return np.concatenate(out) * rng.uniform(.4, 1)


def drip(rng):
    n = int(SR * .25); t = np.arange(n) / SR
    f = rng.uniform(700, 1500)
    return tidy(np.sin(TAU * np.cumsum(f * (1 + .6 * np.exp(-t / .03) * -1 + .8 * t)) / SR) * np.exp(-t / .045) * np.clip(t / .003, 0, 1))


def bubble(rng):
    out = np.zeros(int(SR * .9))
    for _ in range(rng.integers(3, 8)):
        n = int(SR * rng.uniform(.03, .08)); t = np.arange(n) / SR
        b = np.sin(TAU * np.cumsum(rng.uniform(350, 900) * (1 + 6 * t)) / SR) * np.sin(np.pi * np.arange(n) / n) ** 2
        i = rng.integers(0, len(out) - n)
        out[i:i + n] += b * rng.uniform(.3, 1)
    return out


def creak(rng):
    """An old floorboard: stick-slip clicks speeding up and down, ringing two wooden resonances."""
    n = int(SR * rng.uniform(.6, 1.2)); t = np.arange(n) / n
    rate = rng.uniform(26, 50) * (1 + .8 * np.sin(np.pi * t * rng.uniform(.8, 1.3)) + .25 * np.sin(TAU * 3 * t))
    ph = np.cumsum(rate) / SR
    clicks = (np.diff(np.floor(ph), prepend=0) > 0) * rng.uniform(.5, 1, n)
    out = np.zeros(n)
    for f, q in ((rng.uniform(380, 520), 14), (rng.uniform(850, 1200), 18), (rng.uniform(1700, 2100), 12)):
        b, a = signal.iirpeak(f, q, fs=SR)
        out += signal.lfilter(b, a, clicks)
    out *= np.sin(np.pi * t) ** .7
    return tidy(out / (np.max(np.abs(out)) + 1e-9), 40)


def ember(rng):
    """One pop from a fire."""
    n = int(SR * .05); t = np.arange(n) / SR
    x = noise(n, rng, 700, 5000, 1) * np.exp(-t / rng.uniform(.002, .008))
    return x / np.max(np.abs(x)) * rng.uniform(.2, 1)


def hum(n, rng, hz, beats=(0, 1, 3), harmonics=9, dark=1.5, wobble=0):
    """A steady drone whose every partial fits the loop a whole number of times."""
    t = np.arange(n) / n
    base = round(hz * n / SR)
    out = np.zeros((n, 2))
    for c in range(2):
        for b in beats:
            for h in range(1, harmonics + 1):
                ph = TAU * ((base + b * (1 + c)) * h) * t + rng.uniform(0, TAU)
                if wobble: ph = ph + wobble * h * np.sin(TAU * 6 * t + c)
                out[:, c] += h ** -dark * np.sin(ph)
    return out / np.sqrt(np.mean(out ** 2))


VOICES = {f.__name__: f for f in (glass, bowed_glass, warm_pad, hollow_pad, sub, pluck, fm_bell, synth_pluck, synth_bass, whistle, moan,
                                  soft_kick, deep_drum, shaker, hat, brush, tick, hand_drum)}
