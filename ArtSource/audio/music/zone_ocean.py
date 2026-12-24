"""Atlantic Deep: slow electric piano in E flat Lydian, vibraphone and a far-off voice, whales under everything."""
from lib.score import *
from lib.synth import bubble, scatter, surf
from lib.track import Track

CHORDS = '''Ebmaj9 | F/Eb | Ebmaj9 | F/Eb
| Ebmaj9 | F/Eb | Ebmaj9 | F/Eb | Cm9 | Bb/D | Abmaj9 | Bb9sus
| Abmaj9 | Gm7 | Fm9 | Bb9 | Gbmaj9 | Abmaj9 | Ebmaj9 | Bb9sus
| Ebmaj9 | Abmaj9 | Cm9 | Bb9sus
| Ebmaj9 | F/Eb | Ebmaj9 | F/Eb | Cm9 | Bb/D | Abmaj9 | Bb9sus'''

A = '''r:1 G4 Bb4 D5 | C5:3 A4:1 | r:1 G4 Bb4 F5 | D5:1 C5:3
| Eb5:2 D5:1 Bb4 | F4:1 Bb4 D5:2 | C5:2 Bb4:1 G4 | Ab4:1 C5 F4:2'''
A2 = '''r:1 G4 Bb4 D5 | F5:2 C5:1 A4 | r:1 G4 D5 F5 | G5:1 F5:1.5 C5:.5 A4:1
| Eb5:2 G5:1 Eb5 | D5:1.5 C5:.5 Bb4:2 | C5:1 Eb5 G5:1.5 Eb5:.5 | F5:1 C5 Bb4:2'''
B = '''C5:1.5 Eb5:.5 G5:2 | F5:1 D5 Bb4:2 | Ab4:1 C5 Eb5 G5 | F5:2 D5:2
| Db5:2 F5:1 Ab5 | G5:1.5 F5:.5 Eb5:2 | D5:1 Bb4 G4:2 | Ab4:1 F4 C5:2'''
MOTIF = 'Eb5:1 G5 D6:1.5 Bb5:.5 | C6:1 Bb5 F5:2 | Eb5:1 G5 D6:1.5 Bb5:.5 | Ab5:1 F5 Eb5:2'


def build():
    t = Track('zone_ocean', 66, 32, seed=13, room='deep', wet=1.0, squeeze=1.7, clear=.8)
    ch = t.chords = chart(CHORDS)
    a, a2, b, m = mel(A, v=70), mel(A2, v=72), mel(B, v=70), mel(MOTIF, v=60)
    vibes = at((16, a), (96, a2))
    voice = at((48, b))
    t.part('vibes', 11, vibes, 0, pan=.12, send=.5, feel=14, role='tune', high=(9000, 1))
    t.part('voice', 53, voice, -1, pan=-.1, send=.6, swell=(74, 112, 8), feel=16, late=15, role='tune', high=(5500, 1))
    t.part('glass', 'glass', at((80, m)), -3, pan=.1, send=.7, role='tune', opts=dict(decay=3.4, bright=1.1))
    t.part('ghost voice', 53, at((96, shift(tr([n for n in a2 if n.d >= 1.5], 0), 0))), -11, pan=-.35, send=.8, swell=(60, 100, 8), role='harmony', high=(3000, 1))
    waves = arp(ch, [0, 2, 4, 3, 5, 4, 3, 2], .5, 51, 79, v=48, ring=1.2, accent=6)
    t.part('electric piano', 4, waves, -6, pan=-.2, send=.4, feel=12, chorus=(.45, 3.5, .5), high=(8000, 1))
    t.part('harp', 46, arp(bars(ch, 12, 24), [0, 1, 2, 3, 4, 5, 6, 7, 6, 5, 4, 3, 2, 3, 2, 1], .25, 51, 87, v=42, ring=1), -11, pan=.42, send=.5, feel=10)
    t.part('pad', 'warm_pad', pad(ch, 48, 70, 4, v=58, avoid=vibes + voice), -6, send=.5, low=(110, 1), high=(3200, 1), opts=dict(attack=1.6, release=2.4, dark=1.5, top=3600))
    t.part('hollow', 'hollow_pad', pad(bars(ch, 12, 32), 60, 80, 2, v=46, avoid=vibes + voice), -13, pan=.2, send=.7, high=(2600, 1))
    t.part('bass', 35, bass(bars(ch, 4, 32), [(0, 2.4, 'R'), (3, .9, '5')], 32, v=70), -6, role='bass', send=.12, high=(1100, 1), feel=12)
    t.part('sub', 'sub', bass(ch, [(0, 3.6, 'R')], 27 + 5, v=60), -10, role='bass', send=.05)
    t.part('whale', 'moan', at((8, mel('Bb3:3 r:1', v=50)), (44, mel('F3:3 r:1', v=44)), (76, mel('Bb3:3 r:1', v=46)), (92, mel('Eb3:3 r:1', v=50))), -17, pan=-.45, send=1.4, role='fx', high=(1500, 1))
    t.part('bell', 'fm_bell', at((16, mel('Bb4:4', v=34)), (48, mel('Eb5:4', v=32)), (80, mel('Bb4:4', v=34)), (96, mel('Bb4:4', v=32))), -19, pan=.35, send=1.0, role='harmony', high=(3500, 1), opts=dict(ratio=2.76, index=.8, decay=3.0))
    t.bed('surf', surf, -29, send=.1, high=(7000, 1))
    t.bed('bubbles', lambda n, r: scatter(n, r, 9, bubble), -34, send=.6)
    return t.done()
