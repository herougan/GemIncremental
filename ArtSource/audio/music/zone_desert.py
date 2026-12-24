"""Sunken Desert: a reed flute over a drone in E Phrygian dominant, answered by oud and dulcimer. Heat shimmers on bowed glass."""
from lib.score import *
from lib.synth import wind
from lib.track import Track

CHORDS = '''E5 | E5 | E5 | E5
| E | E | Fmaj7 | E | Am | Dm | Fmaj7 | E
| E | E | Fmaj7 | E | Am | Dm | Fmaj7 | E
| Am | G | Fmaj7 | E | Am | Dm | Fmaj7 | E7
| E7 | Fmaj7#11 | E7 | Dm E
| E | E | Fmaj7 | E'''

A = '''B4:1.5 C5:.5 B4 A4 G#4:1 | A4:.5 G#4 F4 G#4 E4:2 | F4:1 A4 C5:1.5 B4:.5 | G#4:.5 A4 B4:1 G#4:2
| C5:1.5 D5:.5 E5:1 C5 | D5:.5 C5 A4:1 F4:2 | F4:1 A4:.5 B4 C5:1 A4 | G#4:.5 A4 F4 G#4 E4:2'''
A2 = '''B4:1.5 C5:.5 D5 C5 B4:1 | B4:.5 A4 G#4 F4 G#4:2 | F4:1 A4 C5:1 E5 | D5:.5 C5 B4:1 G#4:2
| E5:1.5 F5:.5 E5 D5 C5:1 | D5:.5 E5 F5:1 D5:2 | C5:1 A4:.5 B4 C5:1 A4 | G#4:.5 A4 F4 G#4 E4:2'''
B = '''A4:.5 B4 C5 D5 E5:2 | D5:.5 C5 B4 A4 B4:2 | C5:.5 B4 A4 G4 A4:2 | B4:.5 A4 G#4 F4 E4:2
| E5:1 F5:.5 E5 D5 C5 A4:1 | F5:1 E5:.5 D5 A4:2 | C5:1 A4:.5 C5 F5:1 E5 | D5:.5 C5 B4 C5 B4:2'''
MOTIF = 'E5:1 G#5 D6:1.5 B5:.5 | C6:1 B5 F5:2 | E5:1 G#5 D6:1.5 B5:.5 | A5:1 F5 E5:2'


def build():
    t = Track('zone_desert', 80, 36, seed=9, room='hall')
    ch = t.chords = chart(CHORDS)
    a, a2, b, m = mel(A, v=80), mel(A2, v=80), mel(B, v=76), mel(MOTIF, v=68)
    ney = at((16, a), (48, a2), (128, cut(a, 0, 16)))
    oud = at((80, b), (48, tr(a2, -12)))
    t.part('ney', 77, ney, 0, pan=.08, send=.42, swell=(82, 120, 8), late=10, role='tune', high=(5500, 1))
    t.part('oud', 'pluck', oud, -2, pan=-.2, send=.25, feel=9, role='tune', opts=dict(damp=.5, life=1.6, soft=2600), low=(110, 1))
    t.part('dulcimer', 15, at((112, m), (80, tr(b, 0))), -5, pan=.3, send=.4, role='tune', high=(7500, 1))
    t.part('shimmer', 'bowed_glass', at((112, m), (0, mel('r:2 B5:2 | r:4 | r:1 C6:1 B5:2 | r:4', v=50))), -7, pan=-.3, send=.7, role='tune')
    drone = [Note(b * 4, 4, p, 58, 1.0) for b in range(36) for p in (40, 47)]
    t.part('drone', 49, drone, -10, width=.8, send=.3, swell=(70, 104, 16), role='bass', high=(1400, 1))
    t.part('tanpura', 'pluck', every([Note(0, 3, 47, 60), Note(1, 3, 52, 54), Note(2, 2, 52, 50), Note(3, 1, 40, 62)], 4, 36), -11.5, pan=.35, send=.35, feel=14, role='bass',
           opts=dict(damp=.42, life=3.4, soft=2000))
    t.part('strings', 49, pad(bars(ch, 4, 36), 55, 74, 3, v=52, avoid=ney + oud), -9, pan=.2, width=.9, send=.45, swell=(60, 104, 16), high=(4200, 1), feel=14)
    t.part('dulcimer ripple', 15, arp(bars(ch, 12, 32), [0, 1, 2, 3, 2, 1, 2, 3], .5, 52, 76, v=44, ring=.5), -13, pan=.45, send=.35, feel=9)
    t.part('bass', 'sub', bass(bars(ch, 4, 36), [(0, 1.5, 'R'), (2.5, 1, 'R')], 28, v=74), -8, role='bass', send=.05)
    # Low = open stroke, high = edge: dum tek . tek dum . tek .
    beat = drum('x... .... x... ....', 57, v=78) + drum('..x. ..x. .... x.oo', 67, v=60)
    t.part('goblet drum', 'hand_drum', every(beat, 4, 28, 16), -10, pan=-.12, send=.22, role='perc')
    t.part('frame', 'kit', every(drum('....x...|..o.x...', 54, v=40), 4, 20, 48), -20, pan=.4, send=.35, role='perc')
    t.bed('dunes', lambda n, r: wind(n, r, 350, 1100, (4, 7, 11)), -29, send=.2)
    return t.done()
