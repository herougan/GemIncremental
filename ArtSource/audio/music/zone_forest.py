"""Mystic Forest: ocarina and flute over a rocking kalimba, D Dorian. Halfway in, the ruins open up and the motif rings out."""
from lib.score import *
from lib.synth import bird, scatter, wind
from lib.track import Track

CHORDS = '''Dm7 | G/D | Dm7 | G/D
| Dm7 | G | Dm7 | C | Fmaj7 | G | Am7 | Dm9
| Dm7 | G | Dm7 | C | Fmaj7 | G | Am7 | Dm9
| Bbmaj7 | C | Am7 | Dm9 | Bbmaj7 | C | G/B | A7sus
| Dm9 | G69 | Bbmaj7 | A7sus
| Dm7 | G | Dm7 | C | Fmaj7 | G | Am7 | Dm9'''

A = '''A4:1.5 D5:.5 C5:1 A4 | B4:1.5 A4:.5 G4:2 | F4:1 A4 D5:1.5 E5:.5 | E5:1 D5:.5 C5 G4:2
| A4:1.5 C5:.5 E5:1 C5 | D5:1.5 C5:.5 B4:2 | C5:1 B4:.5 A4 G4:1 E4 | F4:1 E4 D4:2'''
A3 = '''A4:1.5 D5:.5 C5:1 A4 | B4:1.5 A4:.5 G4:1 D5 | F5:1 E5:.5 D5 C5:1 A4 | G4:1 C5:.5 D5 E5:2
| A4:1.5 C5:.5 E5:1 F5 | D5:1.5 C5:.5 B4:2 | C5:1 E5:.5 D5 C5:1 A4 | A4:1 E4 D4:2'''
B = '''D5:2 F5:1 D5 | E5:1.5 D5:.5 C5:2 | C5:1 E5 G5:1.5 E5:.5 | F5:1 E5 D5:2
| D5:1 F5 A5:1.5 F5:.5 | G5:1 E5 C5:2 | D5:1 B4 G4 B4 | A4:1 D5 E5:2'''
MOTIF = 'D5:1 F5 C6:1.5 A5:.5 | B5:1 A5 E5:2 | D5:1 F5 C6:1.5 A5:.5 | G5:1 E5 D5:2'
UNDER = '''F4:2 E4:1 D4 | D4:2 B3 | A3:2 D4 | E4:3 D4:1 | C4:2 E4 | G4:2 D4 | E4:2 C4 | A3:4'''


def build():
    t = Track('zone_forest', 84, 40, seed=5, room='hall')
    ch = t.chords = chart(CHORDS)
    a, a3, b, m = mel(A, v=78), mel(A3, v=80), mel(B, v=78), mel(MOTIF, v=66)
    ocarina = at((16, a), (128, a3))
    flute = at((48, a), (80, b))
    t.part('ocarina', 79, ocarina, -1, pan=-.12, send=.4, swell=(88, 118, 8), late=6, role='tune', high=(6000, 1))
    t.part('flute', 73, flute, 0, pan=.12, send=.4, swell=(84, 118, 8), late=8, role='tune', high=(6500, 1))
    t.part('vibes', 11, at((112, m)), -2, pan=.2, send=.55, feel=10, role='tune')
    t.part('glass', 'glass', at((112, m), (0, mel('r:2 A5:2 | r:3 D5:1 | r:2 C6:1 A5 | r:4', v=48))), -5, pan=-.25, send=.6, role='tune')
    quiet = bars(ch, 0, 28) + bars(ch, 32, 40)
    t.part('kalimba', 108, arp(quiet, [0, 2, 4, 1, 3, 2, 4, 3], .5, 57, 81, v=60, accent=10), -7, pan=.38, send=.3, feel=6)
    t.part('marimba', 12, arp(bars(ch, 12, 28) + bars(ch, 32, 40), [0, None, 2, None, None, 1, None, 2], .5, 45, 64, v=58), -9, pan=-.38, send=.25)
    t.part('guitar', 24, arp(bars(ch, 4, 28) + bars(ch, 28, 40), [0, 1, 2, 3, 2, 1, 3, 2], .5, 48, 71, v=50, ring=1), -8, pan=-.28, send=.22, feel=9)
    t.part('strings', 49, pad(bars(ch, 12, 40), 53, 76, 4, v=54, avoid=flute + ocarina + at((112, m))), -8, width=.9, send=.45, swell=(66, 108, 16), high=(5000, 1), feel=14)
    t.part('horn', 60, at((48, mel(UNDER, v=54))), -8, pan=.3, send=.5, swell=(76, 108, 8), feel=12, high=(3000, 1))
    t.part('pad', 'warm_pad', pad(ch, 50, 69, 3, v=55, avoid=flute + ocarina), -10, send=.4, low=(140, 1), high=(2600, 1))
    t.part('bass', 32, bass(ch, [(0, 1.5, 'R'), (1.5, 1, '5'), (3, 1, 'R')], 33, v=74), -6, send=.08, role='bass', high=(1800, 1))
    groove = bars(ch, 4, 28)
    t.part('shaker', 'shaker', every(drum('o.x. o.x. o.x. o.xo', 60, v=62), 4, 24, 16) + every(drum('o.x. o.x. o.x. o.xo', 60, v=62), 4, 8, 128), -19, pan=.3, send=.15, role='perc')
    hands = drum('x..o..x. ..x...o.', 64, v=60) + drum('....x... x...x..o', 61, v=46)
    t.part('hands', 'kit', every(hands, 4, 16, 48) + every(hands, 4, 8, 128), -15, pan=-.2, send=.25, role='perc', high=(5000, 1))
    t.bed('birds', lambda n, r: scatter(n, r, 13, bird), -33, send=.7)
    t.bed('breeze', lambda n, r: wind(n, r, 300, 1400), -34)
    return t.done()
