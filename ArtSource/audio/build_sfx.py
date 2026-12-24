#!/usr/bin/env python3
"""Makes every sound effect from scratch: python3 build_sfx.py [name prefix ...]. 16-bit mono, 44.1 kHz, trimmed, peaks at -3 dB.
How loud each one plays in the game is set in AudioDirector's table, not here.

Two families. Everything about gems is glass: struck, rubbed, poured. Everything about enemies is soft: felt, clay, air.
Sounds heard hundreds of times a minute (shots, hits, deaths) are short, dull on top and come in three takes."""
import os
import sys

import numpy as np
from scipy import signal
from scipy.signal import fftconvolve

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from lib import dsp                                      # noqa: E402
from lib.synth import SR, TAU, lowpass, noise, tidy   # noqa: E402

OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Audio', 'Sfx')
TABLE = os.path.join(HERE, '..', '..', 'Assets', 'Scripts', 'Game', 'Audio', 'SfxLoudness.cs')
TAKES = 3
SOUNDS = {}

# The Core motif, D major: 1 3 7 5, then 6 5 2. The bigger the moment, the more of it is heard.
D5, FS5, CS6, A5, B5, E5 = 587.33, 739.99, 1108.73, 880.0, 987.77, 659.26


def sound(name, takes=1):
    def keep(make):
        SOUNDS[name] = (make, takes)
        return make
    return keep


# ---------------------------------------------------------------- building blocks

def span(sec): return np.arange(int(SR * sec)) / SR


def lay(*items, length=None):
    """(start seconds, samples, gain) laid on one strip."""
    end = max(int(t * SR) + len(x) for t, x, _ in items)
    out = np.zeros(max(end, int((length or 0) * SR)))
    for t, x, g in items: out[int(t * SR):int(t * SR) + len(x)] += x * g
    return out


def glide(f0, f1, sec, curve=1.0, wob=0.0, rate=0.0):
    """Sine whose pitch moves from f0 to f1."""
    t = span(sec); k = (t / sec) ** curve
    f = f0 * (f1 / f0) ** k * 2 ** (wob * np.sin(TAU * rate * t) / 12)
    return np.sin(TAU * np.cumsum(f) / SR)


def fade(x, attack, fall, hold=0.0):
    """Smooth rise, then a decay that has dropped 60 dB `fall` seconds after hold."""
    t = np.arange(len(x)) / SR
    a = .5 - .5 * np.cos(np.pi * np.clip(t / max(attack, 1e-4), 0, 1))
    return x * a * np.exp(-6.9 * np.maximum(0, t - hold - attack) / fall)


def clink(f, sec, rng, bright=1.0, soft=.0015):
    """Struck crystal. Partials of a glass rim, each slightly doubled so it shimmers."""
    t = span(sec); out = np.zeros(len(t))
    for r, a, life in ((1, 1, 1), (2.32, .5 * bright, .55), (4.25, .28 * bright, .32), (6.63, .14 * bright, .2), (9.38, .06 * bright, .12)):
        if f * r > 13000: continue
        for d in (-.0011, .0013):
            out += a * .5 * np.sin(TAU * f * r * (1 + d * rng.uniform(.6, 1.4)) * t + rng.uniform(0, 1)) * np.exp(-6.9 * t / (sec * life))
    return out * np.clip(t / soft, 0, 1)


def bell(f, sec, rng, bright=1.0):
    """Rounder than clink and in tune with itself: for notes that make a melody."""
    t = span(sec); out = np.zeros(len(t))
    for r, a, life in ((1, 1, 1), (2, .3, .6), (2.76, .18 * bright, .3), (4.07, .10 * bright, .25), (5.4, .07 * bright, .14)):
        if f * r > 13000: continue
        for d in (-.0007, .0009): out += a * .5 * np.sin(TAU * f * r * (1 + d) * t + rng.uniform(0, .6)) * np.exp(-6.9 * t / (sec * life))
    return out * np.clip(t / .002, 0, 1)


def whoosh(sec, f0, f1, rng, q=1.2, peak=.4):
    """Air rushing past: noise through a moving band, loudest at `peak` of the way."""
    n = int(SR * sec); k = np.arange(n) / n
    f = f0 * (f1 / f0) ** k
    x = rng.standard_normal(n)
    x = lowpass(x, f * 1.3, q) - lowpass(x, f / 1.6, .7)
    a = np.where(k < peak, np.sin(np.pi / 2 * k / peak), np.cos(np.pi / 2 * (k - peak) / (1 - peak))) ** 2
    x *= a
    return x / (np.max(np.abs(x)) + 1e-9)


def puff(sec, lo, hi, rng, attack=.004):
    return fade(noise(int(SR * sec), rng, lo, hi, 1), attack, sec) * .35


def thud(f, sec, rng, drop=1.8, knock=.12):
    t = span(sec)
    x = np.sin(TAU * np.cumsum(f * (1 + (drop - 1) * np.exp(-t / .02))) / SR) * np.exp(-6.9 * t / sec)
    return _pad(x * np.clip(t / .003, 0, 1), knock * 3 * puff(min(sec, .05), 200, 2200, rng, .001))


def _pad(x, y):
    out = x.copy(); out[:min(len(x), len(y))] += y[:len(x)]
    return out


def stone(f, sec, rng):
    """Two rocks knocked together."""
    t = span(sec); out = np.zeros(len(t))
    for r, a, life in ((1, 1, 1), (1.47, .7, .7), (2.09, .5, .5), (2.9, .3, .35), (4.3, .15, .2)):
        out += a * np.sin(TAU * f * r * rng.uniform(.97, 1.03) * t + rng.uniform(0, 1)) * np.exp(-6.9 * t / (sec * life))
    return _pad(out * np.clip(t / .001, 0, 1), puff(min(.04, sec), 600, 4000, rng, .0008) * 1.4)


def wood(f, sec, rng):
    t = span(sec); out = np.zeros(len(t))
    for r, a, life in ((1, 1, 1), (2.57, .4, .4), (4.9, .15, .2)): out += a * np.sin(TAU * f * r * t) * np.exp(-6.9 * t / (sec * life))
    return _pad(out * np.clip(t / .0015, 0, 1), puff(min(.02, sec), 800, 4000, rng, .001) * .5)


def metal(f, sec, rng, dull=3000):
    t = span(sec); out = np.zeros(len(t))
    for r, a, life in ((1, .8, 1), (1.83, .7, .8), (2.71, .6, .55), (3.9, .4, .4), (5.3, .25, .3)):
        out += a * np.sin(TAU * f * r * rng.uniform(.99, 1.01) * t + rng.uniform(0, 3)) * np.exp(-6.9 * t / (sec * life))
    return lowpass(out * np.clip(t / .0015, 0, 1), dull)


def bloop(f0, f1, sec):
    return glide(f0, f1, sec, 1.4) * np.sin(np.pi * np.clip(np.arange(int(SR * sec)) / (SR * sec), 0, 1)) ** .8


def voice(f0, f1, sec, formants, breath=.08, rng=None, wob=0, rate=0):
    """A small creature: a buzzing pitch through two or three mouth resonances."""
    t = span(sec); k = t / sec
    f = f0 * (f1 / f0) ** k * 2 ** (wob * np.sin(TAU * rate * t) / 12)
    ph = np.cumsum(f) / SR
    src = sum(np.sin(TAU * h * ph) / h for h in range(1, 14)) + breath * rng.standard_normal(len(t))
    out = np.zeros(len(t))
    for hz, q, a in formants:
        b, c = signal.iirpeak(hz, q, fs=SR); out += a * signal.lfilter(b, c, src)
    return out * np.sin(np.pi * k) ** .6


_ROOM = {}


def verb(x, wet, sec=1.0, kind='plate'):
    """Puts a sound in a space; for the rare, larger moments only."""
    if kind not in _ROOM: _ROOM[kind] = dsp.impulse(kind, 5)[:, 0]
    tail = fftconvolve(np.concatenate([x, np.zeros(int(SR * sec))]), _ROOM[kind])[:len(x) + int(SR * sec)]
    out = np.concatenate([x, np.zeros(int(SR * sec))]) + wet * tail * np.sqrt(np.mean(x ** 2)) / (np.sqrt(np.mean(tail[:len(x)] ** 2)) + 1e-9)
    k = int(SR * sec * .7)
    out[-k:] *= np.linspace(1, 0, k) ** 1.5
    return out


def dull(x, hz): return lowpass(x, hz, .7)


def tune(freqs, step, sec, rng, bright=1.0, gains=None, make=bell):
    return lay(*[(i * step, make(f, sec, rng, bright), (gains[i] if gains else 1)) for i, f in enumerate(freqs)])


def shine(sec, rng, count=14, lo=2200, hi=6500, rise=True):
    """A spray of tiny glass grains."""
    items = []
    for i in range(count):
        k = i / count
        f = lo * (hi / lo) ** ((k if rise else 1 - k) * .8 + rng.uniform(0, .2))
        items.append((k * sec * .8 + rng.uniform(0, .02), clink(f, rng.uniform(.12, .3), rng, .5), rng.uniform(.2, .6) * (1 - .4 * k)))
    return lay(*items)


# ---------------------------------------------------------------- shots, one per element

@sound('shot_fire', TAKES)
def _(r, k): return lay((0, whoosh(.17, 900, 300, r, 1, .2), .8), (0, fade(glide(210 + 14 * k, 105, .15), .006, .13), .7))


@sound('shot_ice', TAKES)
def _(r, k): return dull(lay((0, clink(1480 * (1, 1.06, .945)[k], .16, r, .6, .003), 1), (0, puff(.09, 1800, 5200, r, .006), .35)), 6000)


@sound('shot_nature', TAKES)
def _(r, k): return dull(lay((0, wood(430 * (1, 1.12, .9)[k], .11, r), 1), (.006, puff(.1, 1200, 4200, r, .02), .5)), 5000)


@sound('shot_electric', TAKES)
def _(r, k):
    t = span(.11); f = 520 * (1, 1.1, .92)[k]
    x = np.sin(TAU * f * t * (1 + .4 * np.exp(-t / .02)) + 2.6 * np.exp(-t / .03) * np.sin(TAU * f * 1.51 * t))
    return dull(lay((0, fade(x, .002, .10), 1), (0, puff(.03, 1500, 5000, r, .001), .5)), 4200)


@sound('shot_dark', TAKES)
def _(r, k):
    f = 240 - 16 * k   # the overtones are what a phone speaker plays
    return lay(*[(0, fade(glide(f * h, 92 * h, .2, .7), .035, .16 - .015 * h), a) for h, a in ((1, .8), (2, .5), (3, .4), (5, .15))], (0, whoosh(.17, 400, 1300, r, 1, .5), .35))


@sound('shot_light', TAKES)
def _(r, k): return lay((0, bell(1174.66 * (1, 1.122, .8909)[k], .24, r, .5), 1), (0, puff(.05, 2500, 6000, r, .008), .15))


@sound('shot_earth', TAKES)
def _(r, k): return dull(lay((0, stone(190 * (1, 1.13, .88)[k], .12, r), 1), (0, thud(95, .12, r), .6)), 3200)


@sound('shot_metal', TAKES)
def _(r, k): return lay((0, metal(560 * (1, 1.09, .93)[k], .13, r, 3400), 1), (0, thud(150, .07, r), .5))


@sound('shot_water', TAKES)
def _(r, k): return lay((0, bloop(330 + 40 * k, 760 + 60 * k, .1), 1), (.02, puff(.11, 700, 3000, r, .02), .35))


@sound('shot_poison', TAKES)
def _(r, k): return lay((0, bloop(280 + 30 * k, 430, .07), .9), (.055, bloop(360, 620 - 40 * k, .06), .7), (0, puff(.13, 1500, 4500, r, .03), .22))


@sound('shot_gold', TAKES)
def _(r, k):
    f = 1567.98 * (1, 1.06, .945)[k]
    return dull(lay((0, clink(f, .12, r, .5, .002), .8), (.035, clink(f * 1.335, .16, r, .5, .002), .7)), 6500)


@sound('shot_none', TAKES)
def _(r, k): return dull(lay((0, clink(980 * (1, 1.08, .93)[k], .12, r, .4, .003), 1)), 5000)


# ---------------------------------------------------------------- hits: the same materials, quieter and shorter still

@sound('hit_fire', TAKES)
def _(r, k): return lay((0, puff(.1, 250, 1700, r, .003), 1), (0, thud(150 + 12 * k, .08, r, 1.5, .05), .5))


@sound('hit_ice', TAKES)
def _(r, k): return dull(lay(*[(i * .012, clink(1900 * r.uniform(.8, 1.4), .07, r, .5, .002), .7 - .15 * i) for i in range(3)]), 5500)


@sound('hit_nature', TAKES)
def _(r, k): return dull(lay((0, puff(.09, 700, 3200, r, .002), .9), (0, wood(300 + 30 * k, .06, r), .5)), 4000)


@sound('hit_electric', TAKES)
def _(r, k): return dull(lay(*[(t, puff(.018, 1200, 4500, r, .001), g) for t, g in ((0, 1), (.017 + .004 * k, .7), (.041 - .003 * k, .5))], (0, fade(glide(700, 330, .06), .002, .06), .3)), 4200)


@sound('hit_dark', TAKES)
def _(r, k): return lay(*[(0, fade(glide((170 + 12 * k) * h, 70 * h, .13), .004, .12), a) for h, a in ((1, .7), (2, .5), (3, .45), (4.2, .2))], (0, puff(.08, 300, 1500, r, .006), .6))


@sound('hit_light', TAKES)
def _(r, k): return dull(lay((0, bell(1760 * (1, 1.122, .8909)[k], .1, r, .3), .9), (0, puff(.03, 2000, 5000, r, .002), .2)), 5500)


@sound('hit_earth', TAKES)
def _(r, k): return dull(lay((0, thud(88 + 9 * k, .12, r, 1.6), 1), (.004, stone(330, .06, r), 1.0)), 3000)


@sound('hit_metal', TAKES)
def _(r, k): return lay((0, metal(840 * (1, 1.1, .9)[k], .08, r, 3600), 1), (0, puff(.02, 900, 3500, r, .001), .3))


@sound('hit_water', TAKES)
def _(r, k): return lay((0, puff(.12, 500, 2600, r, .004), 1), (.015, bloop(520 + 50 * k, 300, .05), .4))


@sound('hit_poison', TAKES)
def _(r, k): return lay((0, bloop(500 + 40 * k, 240, .07), .8), (0, puff(.1, 1200, 3600, r, .012), .5))


@sound('hit_gold', TAKES)
def _(r, k): return dull(lay((0, clink(2093 * (1, 1.05, .95)[k], .09, r, .4, .002), .8), (0, thud(200, .04, r), .3)), 6000)


@sound('hit_none', TAKES)
def _(r, k): return lay((0, puff(.06, 300, 2200, r, .002), 1), (0, thud(170 + 15 * k, .06, r), .5))


@sound('crit', TAKES)
def _(r, k): return dull(lay((0, clink(1318.5 * (1, 1.06, .945)[k], .22, r, .8, .001), .8), (0, thud(130, .12, r), .9), (.01, clink(1975 * (1, 1.06, .945)[k], .18, r, .5), .4)), 7000)


# ---------------------------------------------------------------- deaths, one per body family

@sound('death_blob', TAKES)
def _(r, k): return lay((0, bloop(420 - 30 * k, 130, .13), 1), (.08, bloop(260, 520 + 60 * k, .06), .6), (.0, puff(.12, 400, 1800, r, .01), .4), (.15, bloop(330, 620, .045), .35))


@sound('death_biped', TAKES)
def _(r, k): return lay((0, voice(300 - 22 * k, 150, .16, ((520, 5, 1), (1150, 8, .5)), .1, r), .8), (.07, thud(105, .16, r, 1.6), .8), (.07, puff(.16, 250, 1600, r, .01), .6))


@sound('death_quadruped', TAKES)
def _(r, k): return lay((0, voice(430 - 35 * k, 210, .14, ((640, 5, 1), (1350, 8, .5)), .12, r), .8), (.09, thud(88, .15, r, 1.5), .7), (.08, puff(.15, 200, 1300, r, .01), .6))


@sound('death_insect', TAKES)
def _(r, k):
    t = span(.2); buzz = signal.sawtooth(TAU * np.cumsum(190 * (.45 + .55 * np.exp(-t / .09)) * (1 + .1 * k)) / SR)
    return dull(lay((0, fade(buzz, .01, .2), .35), *[(d, puff(.014, 900, 3800, r, .0008), g) for d, g in ((.02, 1), (.045, .8), (.062, .6), (.1, .5))]), 3600)


@sound('death_flyer', TAKES)
def _(r, k):
    n = int(SR * .26); t = np.arange(n) / SR
    flap = noise(n, r, 350, 2200, 1) * (.5 + .5 * np.sin(TAU * (26 - 40 * t) * t)) ** 2 * np.exp(-t / .11)
    return lay((0, flap, .3), (0, fade(glide(900 - 70 * k, 420, .2, 1, .5, 18), .015, .22), .35))


@sound('death_serpent', TAKES)
def _(r, k): return dull(lay((0, whoosh(.3, 3200, 900, r, 1, .2), .7), (.03, voice(170 - 10 * k, 85, .22, ((380, 4, 1), (900, 6, .4)), .2, r), .7)), 4200)


@sound('death_plant', TAKES)
def _(r, k): return dull(lay((0, wood(620 - 50 * k, .07, r), .9), (.02, puff(.2, 900, 3400, r, .03), .7), (.055, wood(410, .07, r), .5), (.11, puff(.12, 700, 2600, r, .02), .4)), 4200)


@sound('death_floater', TAKES)
def _(r, k): return lay((0, thud(260, .05, r, 1.8), .8), (.01, bloop(640 - 40 * k, 190, .22) * (1 + .4 * np.sin(TAU * 23 * span(.22))), .6), (0, puff(.13, 500, 2400, r, .004), .4))


@sound('death_robot', TAKES)
def _(r, k):
    t = span(.26); f = np.floor(620 * .22 ** (t / .26) / 38) * 38 * (1, 1.08, .92)[k] + 40
    return lay((0, dull(fade(np.sign(np.sin(TAU * np.cumsum(f) / SR)), .004, .3), 1500), .5), (.05, metal(500, .12, r, 2600), .5), (.13, metal(690, .09, r, 2600), .3))


@sound('death_golem', TAKES)
def _(r, k): return dull(lay((0, thud(78, .2, r, 1.7), 1), *[(d + r.uniform(0, .012), stone(r.uniform(170, 420), .09, r), g) for d, g in ((.0, .8), (.05, .6), (.09, .5), (.15, .35), (.2, .22))]), 2800)


@sound('death_mollusc', TAKES)
def _(r, k): return dull(lay((0, stone(560 - 40 * k, .06, r), .7), (.03, bloop(360, 140, .13), .8), (.03, puff(.12, 400, 2000, r, .02), .4)), 3600)


@sound('death_ghost', TAKES)
def _(r, k): return lay((0, fade(glide(520 - 30 * k, 250, .36, 1, .4, 6), .05, .38), .7), (0, whoosh(.36, 1300, 500, r, 1.5, .3), .5))


@sound('death_vehicle', TAKES)
def _(r, k): return lay((0, thud(72, .24, r, 2), 1), (0, metal(240 * (1, 1.08, .93)[k], .2, r, 2000), .8), (.07, metal(410, .12, r, 2200), .4), (.05, puff(.2, 200, 1200, r, .02), .5))


@sound('death_fish', TAKES)
def _(r, k): return lay(*[(d, puff(.06, 500, 2600, r, .004), g) for d, g in ((0, 1), (.07 - .005 * k, .7), (.12, .5))], (.02, bloop(380 + 30 * k, 800, .08), .5), (.11, bloop(420, 260, .06), .35))


# ---------------------------------------------------------------- the run

@sound('boss_arrive')
def _(r, k):
    """Two great steps and a horn. Most of the horn sits above 200 Hz, or a phone would play nothing at all."""
    low = lay((0, thud(52, 1.1, r, 2.2, .3), 1), (.55, thud(47, 1.2, r, 2.2, .3), 1))
    t = span(1.5)
    horn = sum(np.sin(TAU * f * t + 1.1 * np.sin(TAU * f * t)) * a for f, a in ((73.42, .5), (146.83, .7), (220, .8), (293.66, .7), (349.23, .55), (440, .25)))
    horn = dull(fade(horn, .22, 1.6, .5), 1500)
    return verb(lay((0, low, .9), (.1, horn, .42), (0, whoosh(.55, 200, 1500, r, 1, .9), .15)), .35, 1.0, 'hall')


@sound('boss_death')
def _(r, k):
    fall = [(.06 * i + r.uniform(0, .03), stone(r.uniform(130, 380), .16, r), .7 - .05 * i) for i in range(9)]
    return verb(lay((0, thud(58, .9, r, 2.4), 1.1), *fall, (.35, shine(.8, r, 16, 1500, 4800), .35), (.3, bell(D5, 1.4, r), .35), (.42, bell(A5, 1.3, r), .3)), .3, .9, 'hall')


@sound('core_hit', TAKES)
def _(r, k): return lay((0, clink(392 * (1, 1.06, .945)[k], .5, r, .5, .002), .9), (0, thud(82, .3, r, 1.9), 1), (.012, clink(415 * (1, 1.06, .945)[k], .4, r, .4), .45))


@sound('core_break')
def _(r, k):
    shards = [(.05 + .9 * (i / 26) ** 1.5 + r.uniform(0, .02), clink(r.uniform(900, 4200), r.uniform(.15, .5), r, .7), r.uniform(.15, .5) * (1 - i / 34)) for i in range(26)]
    fallen = [(.25 + .16 * i, bell(f, 1.2, r, .5), .34) for i, f in enumerate((A5, FS5 * .9439, D5, D5 * .75))]
    return verb(lay((0, thud(60, .8, r, 2.4), 1.1), (0, clink(330, .9, r, 1, .001), .8), *shards, *fallen), .35, 1.1, 'hall')


@sound('wave_start')
def _(r, k): return verb(lay((0, thud(98, .3, r, 1.5), .8), (.13, thud(98, .3, r, 1.5), .5), (.0, whoosh(.45, 300, 1200, r, 1, .7), .2), (.16, bell(D5 / 2, .7, r, .4), .5)), .2, .4)


@sound('round_clear')
def _(r, k): return verb(tune((D5, FS5, A5), .085, .8, r, .7), .22, .5)


@sound('stage_clear')
def _(r, k): return verb(lay((0, tune((D5, FS5, CS6, A5, D5 * 2), .11, 1.1, r, .8, (.8, .8, .9, .8, 1)), 1), (.44, bell(FS5 * 2, 1.2, r), .5), (.44, shine(.6, r, 12), .22), (.44, bell(D5 / 2, 1.2, r, .4), .5)), .28, .8)


# ---------------------------------------------------------------- enemies up to something: heard under the fight, so soft and quick to read

@sound('signal_warn')
def _(r, k): return dull(lay((0, fade(glide(330, 495, .16), .02, .2), .8), (.17, fade(glide(330, 495, .16), .02, .22), 1), (.17, whoosh(.2, 400, 1400, r, 1, .8), .2)), 2800)


@sound('signal_summon')
def _(r, k): return lay(*[(.07 * i, bloop(220 * 1.22 ** i, 330 * 1.22 ** i, .1), .8 - .1 * i) for i in range(4)], (0, whoosh(.4, 300, 1100, r, 1, .7), .25))


@sound('signal_shield')
def _(r, k): return lay((0, metal(392, .4, r, 2800), .7), (.01, clink(784, .4, r, .4, .004), .5), (0, whoosh(.2, 700, 2000, r, 1.5, .4), .2))


@sound('signal_heal')
def _(r, k): return dull(lay((0, bell(392, .5, r, .3), .7), (.09, bell(493.9, .5, r, .3), .7), (.18, bell(587.3, .6, r, .3), .7), (0, puff(.4, 900, 3000, r, .15), .25)), 3500)


@sound('signal_rage')
def _(r, k): return dull(lay((0, voice(150, 95, .42, ((420, 4, 1), (980, 6, .6)), .25, r, .8, 21), 1), (0, thud(80, .3, r, 1.8), .6)), 2600)


@sound('signal_disable')
def _(r, k): return lay((0, fade(glide(620, 180, .3, .8, .6, 26), .01, .32), .7), (0, puff(.16, 900, 3400, r, .01), .4), (.02, clink(740, .18, r, .4), .35))


@sound('signal_vanish')
def _(r, k): return lay((0, whoosh(.36, 1800, 350, r, 1.4, .2), .8), (.0, fade(glide(520, 210, .3), .03, .3), .35))


# ---------------------------------------------------------------- handling gems and rocks

@sound('gem_pickup', TAKES)
def _(r, k): return lay((0, clink(1396.9 * (1, 1.06, .945)[k], .2, r, .7), .8), (.0, whoosh(.12, 900, 2400, r, 1, .5), .15))


@sound('gem_place', TAKES)
def _(r, k):
    f = 1046.5 * (1, 1.06, .945)[k]
    return lay((0, stone(300, .07, r), .55), (0, thud(140, .11, r, 1.5), .8), (.012, clink(f, .42, r, .8), .6), (.016, clink(f * 1.5, .3, r, .4), .22))


@sound('gem_store')
def _(r, k): return lay((0, whoosh(.14, 2000, 700, r, 1, .4), .2), (.07, clink(880, .22, r, .5), .7), (.08, dull(wood(240, .1, r), 1800), .7), (.115, clink(1174.7, .16, r, .4), .35))


@sound('gem_swap')
def _(r, k): return lay((0, clink(1174.7, .22, r, .6), .7), (.075, clink(1568, .24, r, .6), .7), (0, whoosh(.2, 900, 1900, r, 1, .5), .18), (.08, thud(150, .08, r, 1.5), .4))


@sound('gem_scrap')
def _(r, k): return lay((0, clink(1100, .12, r, .9, .001), .8), (.01, stone(420, .08, r), .6), (.03, shine(.38, r, 15, 1700, 4600, False), .6), (.05, puff(.35, 1500, 5000, r, .05), .22))


@sound('refuse')
def _(r, k): return dull(lay((0, wood(392, .1, r), 1), (.095, wood(311, .14, r), .9), (0, wood(196, .1, r), .5), (.095, wood(155, .13, r), .45)), 2600)


@sound('level_up')
def _(r, k): return verb(lay((0, bell(A5, .5, r, .7), .8), (.07, bell(D5 * 2, .7, r, .8), .9), (.05, shine(.25, r, 6, 3000, 6000), .16)), .15, .35)


@sound('rock_place', TAKES)
def _(r, k): return dull(lay((0, thud(76 + 6 * k, .24, r, 1.8), 1), (.004, stone(170 + 14 * k, .13, r), .8), (.03, puff(.16, 250, 1500, r, .02), .5), (.09, stone(330, .05, r), .25)), 3000)


@sound('rock_remove')
def _(r, k): return dull(lay((0, whoosh(.16, 260, 900, r, 1, .6), .4), (.02, stone(260, .08, r), .5), (.075, stone(340, .07, r), .45), (.13, stone(220, .1, r), .35), (.05, puff(.22, 300, 1600, r, .05), .4)), 3200)


@sound('freeze_on')
def _(r, k):
    crackle = [(.05 + .28 * r.uniform(0, 1), clink(r.uniform(2200, 5200), .08, r, .5), r.uniform(.08, .25)) for _ in range(14)]
    return verb(lay((0, whoosh(.4, 1800, 500, r, 1.4, .25), .3), (0, bell(A5 * 2, .9, r, .6), .5), (.06, bell(E5 * 2, .9, r, .6), .5), (.12, bell(B5, 1.1, r, .5), .55), *crackle), .3, .6)


@sound('freeze_off')
def _(r, k): return verb(lay((0, whoosh(.32, 500, 2000, r, 1.2, .6), .3), (0, bell(B5, .6, r, .5), .5), (.06, bell(E5 * 2, .6, r, .6), .5), (.12, bell(A5 * 2, .8, r, .6), .5)), .2, .4)


@sound('speed_slow')
def _(r, k): return lay((0, bell(A5, .28, r, .4), .8), (0, whoosh(.16, 1500, 700, r, 1, .4), .2))


@sound('speed_mid')
def _(r, k): return lay((0, bell(A5, .2, r, .4), .7), (.055, bell(D5 * 2, .3, r, .4), .8), (0, whoosh(.18, 700, 1800, r, 1, .6), .2))


@sound('speed_fast')
def _(r, k): return lay((0, bell(A5, .16, r, .4), .6), (.045, bell(D5 * 2, .16, r, .4), .7), (.09, bell(FS5 * 2, .3, r, .4), .8), (0, whoosh(.2, 800, 2600, r, 1, .7), .22))


# ---------------------------------------------------------------- fusing and finding

@sound('fuse_small')
def _(r, k):
    return verb(lay((0, whoosh(.24, 500, 2200, r, 1.3, .9), .3), (0, clink(A5, .25, r, .5), .4), (.09, clink(CS6, .25, r, .5), .4), (.22, bell(D5 * 2, .9, r), .9), (.225, clink(FS5 * 2, .7, r, .6), .4), (.22, thud(120, .16, r), .5)), .2, .5)


@sound('fuse_big')
def _(r, k):
    spin = lay(*[(.34 * (1 - (1 - i / 9) ** 1.6), clink(A5 * 2 ** (i / 9), .16, r, .5), .22 + .02 * i) for i in range(9)])
    hit = lay((0, thud(88, .4, r, 2), .9), *[(.012 * i, bell(f, 1.4, r, .9), .5) for i, f in enumerate((D5, FS5, A5, CS6, D5 * 2))], (.02, shine(.6, r, 14), .3))
    return verb(lay((0, whoosh(.42, 300, 2600, r, 1.3, .92), .35), (0, spin, 1), (.4, hit, 1)), .28, .9)


@sound('fuse_grand')
def _(r, k):
    spin = lay(*[(.75 * (1 - (1 - i / 18) ** 1.7), clink(D5 * 2 ** (i / 12), .2, r, .5), .14 + .015 * i) for i in range(18)])
    hum = fade(sum(np.sin(TAU * f * span(1.0)) for f in (73.4, 110, 146.8)), .75, .2) * .25
    chord = lay((0, thud(58, .9, r, 2.4), 1), *[(.01 * i, bell(f, 2.2, r, 1), .42) for i, f in enumerate((D5 / 2, A5 / 2, D5, FS5, A5, CS6, E5 * 2))])
    motif = tune((D5 * 2, FS5 * 2, CS6 * 2, A5 * 2), .15, 1.2, r, .6, (.32, .32, .4, .32))
    return verb(lay((0, whoosh(.86, 200, 3000, r, 1.3, .95), .35), (0, spin, 1), (0, hum, 1), (.84, chord, 1), (1.12, motif, 1), (.86, shine(1.0, r, 22), .3)), .32, 1.4, 'hall')


@sound('discover')
def _(r, k): return verb(lay((0, tune((D5, FS5, CS6, A5), .13, 1.2, r, .8, (.7, .7, .9, .7)), 1), (.52, bell(B5, 1.0, r), .7), (.65, bell(E5 * 2, 1.4, r), .8), (.6, shine(.7, r, 14), .25), (0, whoosh(.5, 400, 2400, r, 1, .8), .12)), .3, 1.0)


@sound('daily_gem')
def _(r, k):
    roll = lay(*[(.05 * i, clink(1200 * 2 ** (i / 14) * r.uniform(.98, 1.02), .1, r, .4), .2) for i in range(10)])
    return verb(lay((0, roll, 1), (.52, bell(D5 * 2, 1.4, r), .8), (.535, bell(FS5 * 2, 1.3, r), .6), (.55, bell(A5 * 2, 1.2, r), .5), (.52, thud(110, .2, r), .5), (.56, shine(.7, r, 16), .32)), .3, .9)


# ---------------------------------------------------------------- shops, forges and rewards

@sound('buy', TAKES)
def _(r, k):
    f = 1318.5 * (1, 1.06, .945)[k]
    return lay((0, clink(f, .16, r, .5), .6), (.05, clink(f * 1.335, .24, r, .6), .7), (0, dull(wood(330, .06, r), 2500), .5))


@sound('coins')
def _(r, k): return lay(*[(.045 * i + r.uniform(0, .015), clink(r.uniform(1700, 3100), .16, r, .5), .6 - .05 * i) for i in range(8)])


@sound('claim')
def _(r, k): return verb(lay((0, tune((A5, D5 * 2, E5 * 2, FS5 * 2), .06, .6, r, .7), .8), (.16, shine(.35, r, 9), .22), (0, dull(wood(300, .07, r), 2400), .5)), .2, .5)


@sound('prism')
def _(r, k):
    sweep = lay(*[(.028 * i, clink(f, .5, r, .5), .32) for i, f in enumerate((D5 * 2, E5 * 2, FS5 * 2, A5 * 2, B5 * 2, D5 * 4))])
    return verb(lay((0, sweep, 1), (.17, bell(D5 * 4, .9, r, .4), .4), (0, whoosh(.3, 2000, 5200, r, 2, .6), .12)), .32, .8)


@sound('rune_craft')
def _(r, k):
    ring = lambda t, g: ((t, metal(700, .2, r, 4500), g), (t, thud(120, .1, r), g * .8), (t, puff(.05, 1800, 5000, r, .001), g * .4))
    return verb(lay(*ring(0, .7), *ring(.17, .85), *ring(.34, 1), (.36, whoosh(.5, 2600, 700, r, 1, .1), .22)), .16, .4)


def _rarity(notes, step, sec, glow, wet, room):
    def make(r, k):
        items = [(i * step, bell(f, sec, r, .8), .75) for i, f in enumerate(notes)]
        if glow: items.append((step * (len(notes) - 1), shine(.4 + .15 * glow, r, 6 * glow), .12 + .05 * glow))
        if glow > 2: items.append((step * (len(notes) - 1), thud(80, .4, r, 2), .6))
        return verb(lay(*items), wet, room)
    return make


sound('rune_common')(_rarity((A5,), .08, .5, 0, .12, .3))
sound('rune_uncommon')(_rarity((A5, D5 * 2), .08, .6, 0, .15, .35))
sound('rune_rare')(_rarity((A5, D5 * 2, FS5 * 2), .08, .8, 1, .2, .5))
sound('rune_epic')(_rarity((D5, A5, D5 * 2, FS5 * 2, A5 * 2), .075, 1.0, 2, .26, .7))
sound('rune_legendary')(_rarity((D5, FS5, CS6, A5, D5 * 2, FS5 * 2, CS6 * 2, D5 * 4), .085, 1.4, 4, .34, 1.2))


@sound('research_done')
def _(r, k): return verb(lay((0, tune((E5 * 2, B5, E5 * 2, A5 * 2), .1, .7, r, .5, (.6, .6, .6, .8)), 1), (0, dull(whoosh(.35, 700, 1800, r, 2, .5), 3000), .12)), .24, .6)


@sound('goal_done')
def _(r, k): return verb(lay((0, bell(FS5 * 2, .5, r, .5), .7), (.1, bell(A5 * 2, .8, r, .5), .8)), .2, .4)


# ---------------------------------------------------------------- interface: short, dry and out of the way

@sound('tap', TAKES)
def _(r, k): return dull(lay((0, clink(1050 * (1, 1.05, .95)[k], .06, r, .4), .7), (0, wood(520, .035, r), .7)), 5000)


@sound('toggle')
def _(r, k): return dull(lay((0, wood(480, .04, r), .8), (.035, clink(1250, .08, r, .4), .6)), 5000)


@sound('open')
def _(r, k): return lay((0, whoosh(.17, 500, 1700, r, 1, .6), .4), (.06, clink(784, .2, r, .4), .45), (.095, clink(1174.7, .22, r, .4), .4))


@sound('close')
def _(r, k): return lay((0, whoosh(.15, 1600, 500, r, 1, .4), .4), (0, clink(1174.7, .13, r, .4), .4), (.04, clink(784, .18, r, .4), .45))


@sound('error')
def _(r, k): return dull(lay((0, bell(311.1, .16, r, .5), .9), (.1, bell(293.7, .26, r, .5), .9)), 2600)


# ---------------------------------------------------------------- finish and write

def finish(x):
    """Removes rumble and leading silence, cuts the tail where it's inaudible, softens both ends, peaks at -3 dB."""
    x = signal.sosfilt(signal.butter(2, 35, 'high', fs=SR, output='sos'), np.concatenate([x, np.zeros(int(.02 * SR))]))
    x = x / np.max(np.abs(x))
    loud = np.flatnonzero(np.abs(x) > .0025)
    x = x[max(0, loud[0] - 20):loud[-1] + int(.004 * SR)].copy()
    x[:20] *= np.linspace(0, 1, 20)
    x = tidy(x, min(12, len(x) / SR * 200))
    up = np.max(np.abs(signal.resample_poly(x, 4, 1)))
    return x / up * dsp.undb(-3)


def files(prefixes=()):
    """Yields (file name, samples) for every take."""
    for name, (make, takes) in SOUNDS.items():
        if prefixes and not any(name.startswith(p) for p in prefixes): continue
        for k in range(takes):
            seed = int.from_bytes(name.encode(), 'little') % (2 ** 31) + 101 * k
            yield (f'{name}_{k + 1}' if takes > 1 else name), finish(make(np.random.default_rng(seed), k))


def write_table(measured):
    """The game's gains are targets minus these measurements (SfxRules.cs), so remaking a sound never upsets the mix."""
    rows = ''.join(f'\t\t\t["{n}"] = ({l:.1f}f, {t}),\n' for n, (l, t) in sorted(measured.items()))
    with open(TABLE, 'w') as f:
        f.write(f"""using System.Collections.Generic;

namespace GemTD
{{
\t/// <summary>How loud each sound file is (LUFS, its loudest 0.4 s, averaged over its takes) and how many takes it has. Written by ArtSource/audio/build_sfx.py; don't edit.</summary>
\tpublic static class SfxLoudness
\t{{
\t\tstatic readonly Dictionary<string, (float Lufs, int Takes)> table = new()
\t\t{{
{rows}\t\t}};

\t\tpublic static IEnumerable<string> Names => table.Keys;
\t\tpublic static float Of(string name) => table.TryGetValue(name, out (float Lufs, int Takes) row) ? row.Lufs : -20;
\t\t/// <summary>0 for a sound that isn't in the table.</summary>
\t\tpublic static int TakesOf(string name) => table.TryGetValue(name, out (float Lufs, int Takes) row) ? row.Takes : 0;
\t}}
}}
""")


if __name__ == '__main__':
    import soundfile as sf
    os.makedirs(OUT, exist_ok=True)
    count = size = 0
    heard = {}
    for name, x in files(sys.argv[1:]):
        padded = np.concatenate([x, np.zeros(max(0, int(.4 * SR) - len(x)) + 1)])
        base = name[:-2] if name[:-2] in SOUNDS and SOUNDS[name[:-2]][1] > 1 else name
        heard.setdefault(base, []).append(dsp.blocks(padded).max())
        path = os.path.join(OUT, name + '.wav')
        sf.write(path, x, SR, subtype='PCM_16'); count += 1; size += os.path.getsize(path)
    if len(heard) == len(SOUNDS): write_table({n: (-0.691 + 10 * np.log10(np.mean(p)), len(p)) for n, p in heard.items()})
    print(f'{count} files, {size / 1e6:.1f} MB')
