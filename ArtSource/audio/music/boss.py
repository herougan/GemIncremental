"""Boss: the same gem, under siege. C minor, strings that never sit down, the motif in low brass."""
from lib.score import *
from lib.track import Track

INTRO = 'Cm | Cm | Cm | G7'
FIRST = 'Cm | Cm | Ab | Bb | Cm | Fm | Ab | G7'
SECOND = 'Fm | Bb | Eb | Ab | Dm7b5 | G7 | Cm | C7 | Fm | Bb7 | Eb | Ab | Fm6 | G7 | Cm | G7'
CORE = 'Cm9 | Fm9 | Abmaj9 | G7sus | Cm9 | Fm9 | Abmaj9 | G7'
DRIVE = 'Cm | Db | Cm | Bb | Cm | Ab | Fm | G7'

A = '''C4:1.5 D4:.5 Eb4:1 G4 | F4:.5 Eb4 D4:1 C4:2 | Eb4:1.5 F4:.5 Ab4:1 C5 | Bb4:2 F4 | G4:1.5 Ab4:.5 G4:1 Eb4 | F4:1 Ab4 C5:2 | Eb5:1 C5 Ab4 Eb4 | D4:1 G4 B4:2'''
B = '''C5:1 Ab4:.5 C5 F5:2 | D5:1 Bb4:.5 D5 F5:2 | G5:1 Eb5:.5 G5 Bb5:2 | Ab5:1 G5:.5 F5 Eb5:2 | F5:1 D5:.5 F5 Ab5:2 | G5:1 F5:.5 D5 B4:2 | C5:1 Eb5 G5:2 | E5:2 C5
| F5:1 C5:.5 F5 Ab5:2 | F5:1 D5 Bb4:2 | Eb5:1 Bb4:.5 Eb5 G5:2 | C6:1 Bb5:.5 Ab5 Eb5:2 | D5:1 F5 Ab5:2 | G5:1 F5 D5 B4 | C5:3 r:1 | D5:2 B4'''
MOTIF = 'C4:1 Eb4 Bb4:1.5 G4:.5 | Ab4:1 G4 D4:2 | C4:1 Eb4 Bb4:1.5 G4:.5 | F4:1 D4 C4:2 | C4:1 Eb4 Bb4:1.5 G4:.5 | Ab4:1 G4 D4:2 | C4:1 Eb4 Ab4:1.5 G4:.5 | F4:1 D4 B3:2'
RISE = '''r:2 G4:.5 Ab4 G4 F4 | r:2 Ab4:.5 Bb4 Ab4 F4 | r:2 G4:.5 Ab4 Bb4 C5 | r:2 D5:.5 C5 Bb4 F4
| r:2 Eb4:.5 G4 C5 Eb5 | r:2 Eb5:.5 C5 Ab4 Eb4 | r:2 F4:.5 Ab4 C5 F5 | G5:1 F5 D5 B4'''


def build():
    t = Track('boss', 132, 52, seed=43, lufs=-16.5, room='hall', wet=.8, squeeze=2.2)
    ch = t.chords = chart(' | '.join([INTRO, FIRST, FIRST, SECOND, CORE, DRIVE]))
    a, b, m, rise = mel(A, v=84), mel(B, v=80), mel(MOTIF, v=86), mel(RISE, v=76)
    horns = at((16, a), (48, a))
    violins = at((48, tr(a, 12)), (80, b), (176, rise))
    t.part('horns', 60, horns, 0, pan=-.15, send=.32, swell=(92, 120, 8), role='tune', high=(4500, 1))
    t.part('violins', 48, violins, 0, pan=-.1, width=1, send=.35, swell=(86, 118, 8), feel=11, role='tune', high=(7000, 1))
    t.part('trombones', 57, at((144, tr(m, -12)), (144, m)), 0, pan=.15, send=.32, swell=(88, 118, 8), role='tune', high=(3600, 1))
    t.part('choir', 52, at((144, m)) + pad(bars(ch, 12, 36), 55, 74, 4, v=56, avoid=violins + horns), -6, width=1, send=.5, swell=(76, 116, 8), feel=16, high=(4500, 1))
    drive = arp(ch, [0, 0, 2, 0, 1, 0, 2, 3], .5, 48, 67, v=66, gate=.5, accent=14)
    t.part('driving strings', 48, drive, -4, pan=.22, width=.9, send=.18, feel=6, high=(4200, 1))
    t.part('pizzicato', 45, arp(bars(ch, 12, 52), [4, 3, 2, 1], .5, 55, 79, v=56), -9, pan=.4, send=.2, feel=5)
    t.part('strings', 49, pad(bars(ch, 20, 44), 55, 77, 4, v=52, avoid=violins + at((144, m))), -9, width=1, send=.4, high=(4000, 1), swell=(70, 108, 8))
    t.part('bass', 43, gated(bass(ch, [(0, .9, 'R'), (1, .5, 'R'), (1.5, .5, 'R'), (2, .9, 'R'), (3, .9, '5')], 28, v=80), .7), -6, role='bass', send=.1, high=(1500, 1), feel=6)
    t.part('sub', 'sub', bass(ch, [(0, 1.8, 'R'), (2, 1.8, 'R')], 30, v=66), -9, role='bass', send=.02)
    beat = drum('X..x..x. X..x..xo', 57, v=66) + drum('....x...|....x.oo', 64, v=52)
    t.part('great drums', 'deep_drum', every(beat, 4, 4, 0) + every(beat, 4, 40, 16) + every(beat, 4, 8, 176), -7, send=.28, feel=6, role='perc')
    t.part('timpani', 47, at((14, mel('G2:.5 G2 G2 G2', v=60)), (78, mel('C3:.5 C3 G2 G2', v=60)), (142, mel('G2:.5 G2 G2 G2', v=62)), (206, mel('G2:.5 G2', v=62))), -9, send=.35, role='perc')
    t.part('shaker', 'shaker', every(drum('x.oxx.oxx.oxx.ox', 60, v=54), 4, 48, 16), -21, pan=.35, send=.1, feel=4, role='perc')
    return t.done()
