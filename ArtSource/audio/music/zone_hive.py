"""The Hive: everything goes in sixes. A bassoon walks through the comb while kalimba and marimba knit cells around it. G Dorian, 12/8."""
import numpy as np

from lib.score import *
from lib.synth import hum
from lib.track import Track

VERSE = 'Gm7 | Gm7 | Cm7 | Gm7 | Ebmaj7 | F | Dm7 | Gm7'
BRIDGE = 'Cm9 | F7 | Bbmaj7 | Ebmaj7 | Cm7 | D7 | Gm9 | D7sus'
CORE = 'Gm7 | C69 | Ebmaj7 | D7sus | Gm7 | Am7 | Ebmaj7 | F Gm'

A = '''G3:3 Bb3:2 C4:1 D4:3 Bb3 | C4:2 Bb3:1 A3:3 G3:6 | C4:3 Eb4:2 F4:1 G4:3 Eb4 | F4:2 Eb4:1 C4:3 D4:6
| G4:3 F4:2 Eb4:1 D4:3 Bb3 | C4:3 A3 F4 C4 | D4:3 F4:2 E4:1 D4:3 A3 | Bb3:2 A3:1 F3:3 G3:6'''
B = '''Eb4:3 G4 Bb4:6 | A4:3 G4:2 F4:1 C4:6 | D4:3 F4 A4:6 | G4:3 F4:2 Eb4:1 Bb3:6
| C4:3 Eb4 G4 Bb4 | A4:3 F#4 D4:6 | G4:3 A4:2 Bb4:1 A4:3 D4 | G4:3 A4 D4:6'''
C = '''G4:3 Bb4 F5:4 D5:2 | E5:3 D5 A4:6 | G4:3 Bb4 F5:4 D5:2 | C5:3 A4 G4:6
| G4:3 Bb4 F5:4 D5:2 | E5:3 D5 A4:6 | G4:3 Bb4 D5:4 F5:2 | C5:3 A4 G4:6'''


def swarm(n, rng):
    """A buzz on G that swells and fades four times round, never loud enough to be a note of its own."""
    swell = .35 + .65 * (.5 - .5 * np.cos(2 * np.pi * 4 * np.arange(n) / n))
    return hum(n, rng, 98.0, (0, 2, 5), 12, 1.1, wobble=.35) * swell[:, None]


def build():
    t = Track('zone_hive', 288, 44, beats=12.0, seed=11, room='chamber', squeeze=2.0)
    ch = t.chords = chart(' | '.join(['Gm7 | Gm7 | Gm7 | Gm7', VERSE, VERSE, BRIDGE, CORE, VERSE]), 12)
    a, b, c = (mel(x, 12, v=78) for x in (A, B, C))
    bassoon = at((48, a), (432, a))
    clarinet = at((144, tr(a, 12)), (240, b))
    comb = at((336, c))
    t.part('bassoon', 70, bassoon, 0, pan=-.1, send=.25, swell=(90, 120, 24), role='tune', feel=9)
    t.part('clarinet', 71, clarinet + at((336, tr(c, 0))), -1, pan=.15, send=.3, swell=(84, 116, 24), role='tune', feel=9)
    t.part('glass', 'glass', comb, -5, pan=-.25, send=.45, role='tune')
    t.part('kalimba', 108, arp(ch, [0, 2, 4, 3, 1, 2], 1, 55, 79, v=58, accent=12), -6, pan=.4, send=.22, feel=5)
    t.part('marimba', 12, arp(bars(ch, 2, 44, 12), [0, None, 1, None, 2, None, 3, None, 2, None, 1, None], 1, 46, 67, v=56), -8, pan=-.42, send=.22, feel=5)
    t.part('cello', 42, comp(bars(ch, 12, 44, 12), [(0, 5.5, 4), (6, 5.5, 0)], 43, 60, 2, v=56, beats=12, avoid=bassoon), -9, pan=.25, send=.3, swell=(70, 104, 24), high=(2600, 1))
    t.part('tremolo', 44, pad(bars(ch, 20, 36, 12), 58, 77, 3, v=46, avoid=clarinet + comb), -12, width=.9, send=.4, swell=(56, 100, 48), high=(4200, 1))
    t.part('pad', 'warm_pad', pad(ch, 48, 67, 3, v=54, avoid=bassoon), -10, send=.3, low=(130, 1), high=(1700, 1))
    t.part('bass', 43, gated(bass(ch, [(0, 3, 'R'), (3, 2, '5'), (6, 3, 'R'), (9, 2, '>')], 31, v=74, beats=12), .5), -8, role='bass', send=.1, high=(1500, 1))
    t.part('pizzicato bass', 45, bass(ch, [(0, 3, 'R'), (3, 2, '5'), (6, 3, 'R'), (9, 2, '>')], 31, v=82, beats=12), -7, role='bass', send=.12, high=(2200, 1))
    t.part('shaker', 'shaker', every(drum('x.ox.ox.ox.o', 60, step=1, v=58), 12, 36, 48), -21, pan=-.35, send=.12, role='perc')
    t.part('skin', 'kit', every(drum('x..o..x..o.x', 64, step=1, v=44), 12, 24, 144), -17, pan=.2, send=.22, role='perc', high=(4000, 1))
    t.bed('swarm', swarm, -30, send=.2, low=(180, 1), high=(1400, 1))
    return t.done()
