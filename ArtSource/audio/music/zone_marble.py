"""Marble and Gold: a stately three in F for harpsichord, recorder and strings. The choir carries the motif down the hall."""
from lib.score import *
from lib.track import Track

FIRST = 'F | Bb/F | C7/E | F | Dm | G7/B | C7sus | C7 | F | Bb/F | A7/E | Dm | Bb | Gm7 | C7 | F'
SECOND = 'Dm | Gm | C7 | F | Bb | Em7b5 | A7 | Dm | Bb | C/Bb | Am7 | Dm | Gm7 | Bbm6 | F/C | C7'
CORE = 'Fmaj7 | Dm7 | Bbmaj9 | C7sus | Fmaj7 | Am7 | Gm7 | F'
LAST = FIRST[:-1] + 'F'

A = '''C5:1 F5 A5 | Bb5:1.5 A5:.5 F5:1 | G5:1 E5 C5 | A5:1.5 G5:.5 F5:1 | D5:1 F5 A5 | B5:1.5 A5:.5 G5:1 | C6:1 G5 F5 | E5:2 r:1
| C5:1 F5 A5 | Bb5:1.5 A5:.5 F5:1 | G5:1 E5 C#5 | D5:1.5 E5:.5 F5:1 | D5:1 F5 Bb5 | A5:1.5 G5:.5 D5:1 | E5:1 G5 Bb5 | A5:2 F5:1'''
A2 = '''C5:.5 D5 F5 G5 A5:1 | Bb5:1 A5:.5 G5 F5:1 | G5:.5 F5 E5 D5 C5:1 | A5:1 G5:.5 A5 F5:1 | D5:.5 E5 F5 G5 A5:1 | B5:1 A5:.5 B5 G5:1 | C6:1 G5 F5 | E5:2 C5:1
| C5:.5 D5 F5 G5 A5:1 | Bb5:1 A5:.5 G5 F5:1 | G5:.5 F5 E5 D5 C#5:1 | D5:1 E5:.5 D5 F5:1 | D5:1 F5 Bb5 | A5:1 G5:.5 A5 D5:1 | E5:1 G5 Bb5 | A5:1 G5:.5 E5 F5:1'''
B = '''D5:1.5 E5:.5 F5:1 | G5:1 D5 Bb4 | C5:1.5 D5:.5 E5:1 | F5:1 C5 A4 | Bb4:1.5 C5:.5 D5:1 | E5:1 Bb4 G4 | A4:1.5 B4:.5 C#5:1 | D5:3
| D5:1 F5 Bb5 | C6:1.5 Bb5:.5 G5:1 | A5:1 E5 C5 | F5:2 D5:1 | Bb4:1 D5 G5 | G5:1 F5 Db5 | C5:1 F5 A5 | G5:1.5 F5:.5 E5:1'''
MOTIF = 'F4:1 A4 E5 | C5:3 | D5:1 C5 G4 | G4:3 | F4:1 A4 E5 | C5:3 | Bb4:1 G4 F4 | F4:3'


def build():
    t = Track('zone_marble', 90, 56, beats=3.0, seed=17, room='cathedral', wet=.9)
    ch = t.chords = chart(' | '.join([FIRST, SECOND, CORE, LAST]), 3)
    a, a2, b, m = (mel(x, 3, v=76) for x in (A, A2, B, MOTIF))
    A3 = 40 * 3
    keys = at((0, a), (A3, a2))
    recorder = at((48, b), (A3, a))
    t.part('harpsichord', 6, keys, -1, pan=-.12, send=.28, feel=8, role='tune', high=(8500, 1), low=(200, 1))
    t.part('recorder', 74, recorder, -1, pan=.12, send=.4, swell=(86, 116, 6), late=8, role='tune', high=(6500, 1))
    t.part('choir', 52, at((96, m), (96, tr(m, -12))), 0, width=.9, send=.55, swell=(84, 118, 12), feel=16, role='tune', high=(5000, 1))
    t.part('glass', 'glass', at((96, tr(m, 24))), -10, pan=.25, send=.7, role='tune')
    # Broken chords, the way a left hand would fill the bar.
    t.part('harpsichord left', 6, arp(ch, [0, 2, 1, 2, 3, 2], .5, 48, 67, v=52), -9, pan=-.22, send=.25, feel=6, high=(6500, 1))
    tune = recorder + keys + at((96, m))
    t.part('strings', 48, pad(bars(ch, 16, 56, 3), 55, 77, 4, v=56, avoid=tune), -6, width=1, send=.42, swell=(70, 110, 12), feel=14, high=(6000, 1))
    t.part('choir hum', 53, pad(bars(ch, 40, 56, 3), 53, 72, 4, v=50, avoid=tune), -10, width=.9, send=.6, swell=(66, 104, 12), high=(3500, 1))
    walk = bass(bars(ch, 0, 40, 3) + bars(ch, 40, 56, 3), [(0, 1, 'R'), (1, 1, '3'), (2, 1, '>')], 36, v=70, beats=3)
    t.part('cello', 42, walk, -5, pan=.2, send=.28, role='bass', swell=(88, 112, 6), high=(3200, 1))
    t.part('contrabass', 43, bass(ch, [(0, 2.6, 'R')], 29, v=64, beats=3), -9, pan=.1, send=.2, role='bass', high=(1200, 1))
    t.part('triangle', 'kit', [Note(b * 3, 1, 81, 40) for b in list(range(0, 56, 4))], -23, pan=.45, send=.6, role='perc')
    t.part('harp', 46, arp(bars(ch, 32, 40, 3), [0, 1, 2, 3, 4, 5], .5, 53, 84, v=50, ring=1.5), -8, pan=-.35, send=.5)
    return t.done()
