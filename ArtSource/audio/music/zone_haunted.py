"""The Haunted Attic: a celesta waltz in C minor that has been playing up there for a while. Floorboards join in."""
import numpy as np

from lib.score import *
from lib.synth import creak, scatter, wind
from lib.track import Track

INTRO = 'Cm | G7/B | Cm | G7'
VERSE = 'Cm | Cm | Fm6 | G7 | Cm | Ab | Dm7b5 | G7 | Cm | Cm/Bb | Abmaj7 | Db | G7/D | G7 | Cm | Cm'
BRIDGE = 'Ab | Eb/G | Fm | Cm | Db | Ab/C | Dm7b5 | G7 | Fm | Fm7/Eb | Dm7b5 | G7 | Cm | Ab | Dm7b5 | G7'
CORE = 'CmM7 | CmM7 | Fm6 | G7 | CmM7 | Cm | Dm7b5 | Cm'

A = '''G5:1 Eb5 C5 | D5:.5 Eb5 G4:2 | Ab4:1 C5 F5 | D5:2 B4:1 | G5:1 Eb5 C5 | Eb5:.5 C5 Ab4:2 | Ab4:1 D5 F5 | G5:2 r:1
| G5:1 Eb5 C5 | D5:.5 Eb5 G5:2 | C6:1 G5 Eb5 | F5:1 Db5 Ab4 | B4:1 D5 F5 | Eb5:.5 D5 B4:1 G4 | C5:2 G4:1 | C5:2 r:1'''
B = '''C5:2 Eb5:1 | Bb4:2 G4:1 | Ab4:2 C5:1 | G4:3 | F4:1 Ab4 Db5 | C5:2 Ab4:1 | F4:1 Ab4 D5 | B4:3
| C5:2 F5:1 | Eb5:1 C5 Ab4 | D5:2 F5:1 | G5:1 D5 B4 | C5:1 Eb5 G5 | Ab5:2 Eb5:1 | F5:1 D5 Ab4 | G4:3'''
MOTIF = 'C5:1 Eb5 B5 | G5:3 | Ab5:1 G5 D5 | D5:3 | C5:1 Eb5 B5 | G5:3 | F5:1 D5 C5 | C5:3'
GHOST = '''r:3 | r:1 C5:2 | Ab4:3 | B4:3 | r:3 | C5:3 | D5:2 C5:1 | B4:3 | r:3 | Eb5:3 | C5:3 | Db5:2 F5:1 | D5:3 | B4:3 | Eb5:3 | C5:3'''


def clock(n, rng):
    """Tick, tock, once a beat, a hair late so that no tick sits on the loop point itself."""
    from lib.synth import tick
    out = np.zeros((n, 2), np.float32)
    beats = 192
    for i in range(beats):
        x = tick(1900 if i % 2 else 2500, 0, 1, rng) * (1 if i % 3 == 0 else .55)
        at_ = (int(round(i * n / beats)) + 900 + np.arange(len(x))) % n
        out[at_, 0] += x * .5; out[at_, 1] += x * .85
    return out


def build():
    t = Track('zone_haunted', 96, 64, beats=3.0, seed=23, room='chamber', wet=1.1)
    ch = t.chords = chart(' | '.join([INTRO, VERSE, BRIDGE, CORE, VERSE, INTRO]), 3)
    a, b, m, g = (mel(x, 3, v=74) for x in (A, B, MOTIF, GHOST))
    celesta = at((12, a), (44 * 3, a))
    clarinet = at((60, b))
    t.part('celesta', 8, celesta + at((0, mel('r:3 | r:2 B5:1 | r:3 | r:1 G5 B4', 3, v=52)), (180, mel('r:3 | r:2 B5:1 | r:3 | r:1 G5 B4', 3, v=48))), 0, pan=.1, send=.4, feel=11, role='tune', high=(8500, 1))
    t.part('clarinet', 71, clarinet, 0, pan=-.12, send=.35, swell=(84, 116, 12), late=10, role='tune', high=(4500, 1))
    t.part('music box', 10, at((108, tr(m, 12))), -3, pan=.2, send=.5, role='tune')
    t.part('ghost', 'whistle', at((108, m), (44 * 3, loud(g, -14))), -8, pan=-.35, send=.8, late=20, role='tune', high=(3500, 1))
    t.part('pizzicato', 45, comp(ch, [(1, .4, 0), (2, .4, -6)], 55, 74, 3, v=58, beats=3), -8, pan=-.28, send=.3, strum=6)
    t.part('bass', 45, bass(ch, [(0, .9, 'R')], 36, v=82, beats=3), -6, role='bass', send=.18, high=(1500, 1), shelves=((180, 3, 'lo'),))
    t.part('contrabass', 43, bass(bars(ch, 4, 60, 3), [(0, 2.7, 'R')], 29, v=54, beats=3), -10, role='bass', send=.2, high=(900, 1))
    t.part('strings', 49, pad(bars(ch, 20, 60, 3), 53, 74, 3, v=46, avoid=celesta + clarinet + at((108, m))), -10, width=.9, send=.5, swell=(56, 104, 24), high=(3600, 1), feel=16)
    t.part('organ', 20, pad(bars(ch, 36, 60, 3), 48, 67, 3, v=40, avoid=celesta + at((108, m))), -14, pan=.3, width=.4, send=.45, high=(2200, 1), chorus=(.7, 2.5, .5))
    t.bed('clock', clock, -33, send=.35)
    t.bed('floorboards', lambda n, r: scatter(n, r, 8, creak, .9), -33, send=.8, high=(2600, 1))
    t.bed('draught', lambda n, r: wind(n, r, 260, 620, (3, 5, 7)), -32, send=.4)
    return t.done()
