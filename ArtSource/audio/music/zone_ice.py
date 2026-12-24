"""Frozen Reach: music box and bowed glass in A, wide open spaces between the notes, strings like an aurora."""
from lib.score import *
from lib.synth import wind
from lib.track import Track

CHORDS = '''Aadd9 | Aadd9 | F#m9 | F#m9
| Aadd9 | E/G# | F#m9 | Dmaj9 | Aadd9 | C#m7 | Dmaj9 | E
| F#m9 | C#m7 | Dmaj9 | A/C# | Bm9 | C#m7 | Dmaj9 B7/D# | E9sus
| Amaj9 | Dmaj9 | F#m9 | E9sus
| Aadd9 | E/G# | F#m9 | Dmaj9 | Aadd9 | C#m7 | Dmaj9 | E'''

A = '''E5:1.5 B5:.5 A5:2 | G#5:1.5 F#5:.5 E5:2 | C#5:1.5 G#5:.5 F#5:2 | E5:1.5 C#5:.5 A4:2
| C#5:1 E5 B5:2 | G#5:1 E5 B4:2 | C#5:1 F#5 A5:1.5 F#5:.5 | B4:1 E5 G#5:2'''
A2 = '''E5:1.5 B5:.5 A5:1 E5 | G#5:1.5 F#5:.5 E5:1 B4 | C#5:1.5 G#5:.5 A5:2 | F#5:1 E5 C#5:2
| E5:1 A5 B5:2 | G#5:1 B5 E5:2 | F#5:1 A5 C#6:1.5 A5:.5 | G#5:1 F#5 E5:2'''
B = '''A5:2 G#5:1 F#5 | G#5:2 E5 | F#5:2 E5:1 C#5 | E5:2 C#5
| D5:1 F#5 C#6:1.5 A5:.5 | B5:1 G#5 E5:2 | F#5:1 A5 F#5 D#5 | E5:1 F#5 B4:2'''
MOTIF = 'A4:1 C#5 G#5:1.5 E5:.5 | F#5:1 E5 B4:2 | A4:1 C#5 G#5:1.5 E5:.5 | D5:1 B4 A4:2'


def build():
    t = Track('zone_ice', 70, 32, seed=19, room='cathedral', wet=1.0, squeeze=1.6)
    ch = t.chords = chart(CHORDS)
    a, a2, b, m = mel(A, v=66), mel(A2, v=68), mel(B, v=68), mel(MOTIF, v=66)
    box = at((16, a), (96, a2))
    violin = at((48, b))
    glass = at((80, tr(m, 12)), (0, mel('r:2 E6:1 B5 | r:4 | r:2 C#6:1 G#5 | r:4', v=46)))
    t.part('music box', 10, box, 0, pan=.1, send=.45, feel=10, role='tune', high=(8500, 1))
    t.part('violin', 49, violin, -1, pan=-.12, send=.5, swell=(78, 114, 8), late=14, feel=14, role='tune', high=(5200, 1))
    t.part('glass', 'glass', glass, -2, pan=.15, send=.6, role='tune', opts=dict(decay=3.2))
    t.part('bowed glass', 'bowed_glass', at((80, m), (96, [n for n in a2 if n.d >= 1.5])), -6, pan=-.3, send=.6, role='tune')
    t.part('piano', 0, arp(bars(ch, 4, 32), [0, 2, 3, 4, None, 3, None, 2], .5, 49, 76, v=44, ring=1.5), -7, pan=-.2, send=.45, feel=12, shelves=((2200, -4, 'hi'),))
    t.part('celesta', 8, arp(bars(ch, 12, 20) + bars(ch, 24, 32), [None, None, None, 3, None, 2, None, 4], .5, 73, 93, v=38), -14, pan=.42, send=.6, high=(8000, 1))
    tune = box + violin + at((80, m))
    t.part('strings', 49, pad(bars(ch, 4, 32), 57, 80, 4, v=52, avoid=tune), -7, pan=.1, width=1, send=.5, swell=(60, 106, 16), feel=16, high=(5200, 1))
    t.part('aurora', 'warm_pad', pad(ch, 52, 76, 4, v=54, avoid=tune), -7, send=.5, low=(150, 1), high=(3600, 1), opts=dict(attack=2.0, release=2.6, dark=1.5, top=3400))
    t.part('cello', 42, bass(bars(ch, 12, 32), [(0, 3.8, 'R')], 38, v=54), -9, pan=.2, send=.4, role='bass', swell=(66, 104, 16), high=(2200, 1))
    t.part('bass', 'sub', bass(ch, [(0, 3.4, 'R')], 30, v=66), -10, role='bass', send=.05)
    t.bed('snowfall', lambda n, r: wind(n, r, 700, 3200, (3, 5, 8)), -35, send=.4)
    return t.done()
