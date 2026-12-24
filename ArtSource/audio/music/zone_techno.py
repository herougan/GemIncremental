"""Mad Laboratory: soft neon arpeggios in A minor over a cushioned pulse. The machines stop to listen when the motif comes."""
import numpy as np

from lib.score import *
from lib.synth import hum
from lib.track import Track

LOOP = 'Am9 | Am9 | Fmaj9 | Fmaj9 | Cmaj9 | G6 | Dm9 | Em7'
BRIDGE = 'Fmaj9 | G6 | Am9 | Em7 | Fmaj9 | G6 | Dm9 | E7sus'
CORE = 'Am9 | Fmaj9 | Fmaj9 | E7sus | Am9 | Fmaj9 | Dm9 | E7sus'

A = '''E5:1.5 C5:.5 B4:1 G4 | A4:3 r:1 | C5:1.5 A4:.5 G4:1 E4 | F4:1 A4:3 | E5:1.5 D5:.5 B4:1 G4 | D5:1 B4:3 | F5:1.5 E5:.5 C5:1 A4 | B4:1 D5 G4:2'''
A2 = '''E5:1.5 C5:.5 B4:1 C5 | A4:2 r:1 E4:.5 G4 | C5:1.5 A4:.5 G4:1 A4 | F4:1 C5:3 | E5:1.5 D5:.5 B4:1 D5 | G4:1 B4:3 | F5:1 E5 D5 C5 | B4:1 G4 E4:2'''
B = '''A4:1 C5 E5 G5 | B4:1 D5 E5:2 | C5:1 E5 B5 G5 | E5:1 D5 B4:2 | A5:1.5 G5:.5 E5:1 C5 | D5:1 E5 B4:2 | F5:1 E5 D5 A4 | B4:1 D5 E5:2'''
MOTIF = '''A4:1 C5 G5:1.5 E5:.5 | F5:1 E5 B4:2 | A4:1 C5 G5:1.5 E5:.5 | D5:1 B4 A4:2
| A4:1 C5 G5:1.5 E5:.5 | F5:1 E5 B4:2 | A4:1 C5 F5:1.5 E5:.5 | D5:1 E5 B4:2'''


def coils(n, rng):
    """Mains hum from a transformer, breathing twice round the loop."""
    t = np.arange(n) / n
    return hum(n, rng, 110.0, (0, 1, 2), 8, 1.3, wobble=.1) * (.4 + .3 * (1 - np.cos(2 * np.pi * 2 * t)))[:, None]


def build():
    t = Track('zone_techno', 116, 56, seed=31, room='plate', wet=.8, squeeze=2.0)
    ch = t.chords = chart(' | '.join([LOOP, LOOP, LOOP, BRIDGE, CORE, LOOP, LOOP]))
    a, a2, b, m = mel(A, v=74), mel(A2, v=74), mel(B, v=74), mel(MOTIF, v=70)
    lead = at((32, a), (64, a2), (160, a), (192, a2))
    keys = at((96, b))
    t.part('lead', 'whistle', lead, -2, pan=.05, send=.4, echo=(.75, .4, .5), role='tune', high=(4200, 1))
    t.part('lead body', 5, lead + keys, 0, pan=-.08, send=.3, role='tune', chorus=(.5, 3, .5), high=(5500, 1))
    t.part('bells', 'fm_bell', at((128, tr(m, 12))), -1, pan=.12, send=.45, echo=(.75, .4, .5), role='tune', opts=dict(ratio=3.5, index=1.1, decay=1.6))
    busy = bars(ch, 0, 32) + bars(ch, 40, 56)
    run = [0, 2, 4, 2, 5, 4, 2, 4, 0, 3, 5, 3, 6, 5, 3, 1]
    t.part('arpeggio', 'synth_pluck', arp(busy, run, .25, 57, 84, v=56, accent=10), -6, pan=-.35, send=.25, feel=3, echo=(.75, .35, .4), opts=dict(bright=1500, decay=.16))
    t.part('arpeggio high', 'synth_pluck', arp(bars(ch, 16, 32) + bars(ch, 48, 56), [4, None, 2, None, None, 3, None, 1], .25, 69, 91, v=46), -13, pan=.45, send=.35, feel=3, echo=(.75, .45, .6), opts=dict(bright=1800, decay=.12))
    t.part('still arpeggio', 'synth_pluck', arp(bars(ch, 32, 40), [0, 1, 2, 3, 4, 3, 2, 1], .5, 57, 81, v=44), -11, pan=-.3, send=.4, feel=4, echo=(.75, .45, .6), opts=dict(bright=700, decay=.3))
    t.part('pad', 'warm_pad', pad(ch, 50, 72, 4, v=58, avoid=lead + keys), -6, send=.35, low=(140, 1), high=(2600, 1), duck=(1, 3.5))
    t.part('choir pad', 54, pad(bars(ch, 24, 40), 60, 79, 3, v=44, avoid=keys + at((128, m))), -13, width=.9, send=.5, high=(3200, 1), swell=(60, 100, 16))
    t.part('bass', 'synth_bass', bass(busy, [(0, .45, 'R'), (.75, .2, 'R'), (1.5, .45, 'R'), (2.5, .45, '8'), (3.25, .2, 'R'), (3.5, .45, '5')], 33, v=74), -5, role='bass', send=.04, feel=3, duck=(1, 3), high=(1600, 1), opts=dict(bright=420))
    t.part('still bass', 'sub', bass(bars(ch, 32, 40), [(0, 3.7, 'R')], 33, v=66), -8, role='bass', send=.05)
    beats = lambda bar, n: (bar * 4, n)
    kick = [Note(b * 4 + k, .25, 48, 70 + (6 if k == 0 else 0)) for b in list(range(4, 32)) + list(range(40, 56)) for k in range(4)]
    t.part('kick', 'soft_kick', kick, -9, send=.02, feel=0, role='perc')
    grooves = [b * 4 for b in list(range(8, 32)) + list(range(40, 56))]
    t.part('hat', 'hat', [n for g in grooves for n in shift(drum('..x...x...x...xo', 60, v=60), g)], -20, pan=.3, send=.1, feel=3, role='perc')
    t.part('shaker', 'shaker', [n for g in grooves for n in shift(drum('x.oxx.oxx.oxx.ox', 60, v=46), g)], -23, pan=-.35, send=.1, feel=4, role='perc')
    t.part('clap', 'brush', [n for g in grooves for n in shift(drum('....x.......x...', 60, v=60), g)], -17, pan=.05, send=.3, feel=4, role='perc')
    t.bed('coils', coils, -34, send=.2, low=(90, 1), high=(1200, 1))
    return t.done()
