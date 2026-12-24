"""Security Zone: creeping past searchlights in B minor. Walking bass, muted guitar, vibraphone, one patient alarm far away."""
from lib.score import *
from lib.track import Track

INTRO = 'Bm9 | Bm9 | Gmaj7 | F#7'
VERSE = 'Bm9 | Bm9 | Gmaj7 | F#7 | Bm9 | Em9 | C#m7b5 | F#7'
BRIDGE = 'Em9 | A9 | Dmaj9 | Gmaj7 | C#m7b5 | F#7 | Bm9 | Bm9'
CORE = 'Bm9 | Gmaj7 | Gmaj9 | F#7sus | Bm9 | Gmaj7 | Em9 | F#7'

A = '''r:1 F#4:.5 B4 D5:1 C#5 | r:.5 D5 C#5 B4 F#4:2 | r:1 G4:.5 B4 D5:1 F#5 | E5:1 C#5:.5 A#4 F#4:2
| r:1 F#4:.5 B4 D5:1 F#5 | G5:1 F#5:.5 E5 B4:2 | r:1 C#5:.5 E5 G5:1 E5 | F#5:1 E5:.5 C#5 A#4:2'''
A2 = '''r:1 F#4:.5 B4 D5:1.5 C#5:.5 | B4:1 A4:.5 F#4 D4:2 | r:1 G4:.5 B4 D5:1 F#5 | E5:.5 C#5 A#4 C#5 F#4:2
| r:1 F#4:.5 B4 D5:1 F#5 | G5:1 F#5:.5 E5 D5:1 B4 | r:.5 B4 C#5 E5 G5:1 E5 | F#5:1 C#5:.5 A#4 F#4:2'''
B = '''G4:1 B4 D5:1.5 F#5:.5 | E5:1 C#5 B4:2 | F#4:1 A4 C#5:1.5 E5:.5 | D5:1 B4 F#4:2
| E4:1 G4 B4:1.5 C#5:.5 | C#5:1 A#4 F#4:2 | D5:2 C#5:1 B4 | F#4:3 r:1'''
MOTIF = '''B4:1 D5 A5:1.5 F#5:.5 | G5:1 F#5 C#5:2 | B4:1 D5 A5:1.5 F#5:.5 | E5:1 C#5 B4:2
| B4:1 D5 A5:1.5 F#5:.5 | G5:1 F#5 C#5:2 | B4:1 D5 G5:1.5 F#5:.5 | E5:1 C#5 A#4:2'''


def build():
    t = Track('zone_security', 100, 48, seed=29, room='chamber', wet=1.0, warp=triplet_swing(.07), squeeze=2.0)
    ch = t.chords = chart(' | '.join([INTRO, VERSE, VERSE, BRIDGE, CORE, VERSE, INTRO]))
    a, a2, b, m = mel(A, v=74), mel(A2, v=74), mel(B, v=74), mel(MOTIF, v=68)
    trumpet = at((48, a2), (144, a))
    vibes = at((16, a), (80, b))
    t.part('vibes', 11, vibes + at((112, m)), 0, pan=.15, send=.35, feel=10, role='tune', high=(7000, 1))
    t.part('muted trumpet', 59, trumpet, -1, pan=-.12, send=.35, swell=(80, 112, 8), late=14, role='tune', high=(4200, 1))
    t.part('low motif', 57, at((112, tr(m, -24))), -6, pan=-.3, send=.35, swell=(70, 104, 8), role='tune', high=(1800, 1))
    t.part('guitar', 28, arp(bars(ch, 0, 48), [0, None, 1, 0, None, 2, None, 1], .5, 47, 66, v=58, gate=.4), -8, pan=.38, send=.2, feel=5, high=(4500, 1))
    t.part('electric piano', 4, comp(bars(ch, 4, 44), [(0, 1.4, 0), (2.5, .5, -10)], 52, 70, 4, v=46, avoid=vibes + trumpet + at((112, m))), -9, pan=-.35, send=.3, strum=7, chorus=(.6, 3, .4))
    walk = bass(bars(ch, 4, 44), [(0, 1, 'R'), (1, .5, '5'), (1.5, .5, '8'), (2, 1, '7'), (3, 1, '>')], 30, v=78)
    plain = bass(bars(ch, 0, 4) + bars(ch, 44, 48), [(0, 1.4, 'R'), (1.5, .4, 'R'), (3, .9, '5')], 30, v=74)
    t.part('bass', 32, walk + plain, -4, role='bass', send=.08, feel=6, high=(2000, 1))
    t.part('low strings', 49, pad(bars(ch, 12, 44), 47, 66, 3, v=48, avoid=vibes + trumpet), -10, width=.9, send=.4, swell=(56, 100, 16), high=(2800, 1), feel=14)
    # The alarm: two soft notes across the bar line, always the same, always distant.
    call = [Note(b * 4 + o, .5, p, 44) for b in range(2, 48, 4) for o, p in ((0, 78), (1, 73), (2, 78), (3, 73))]
    t.part('alarm', 'fm_bell', call, -19, pan=.5, send=1.2, role='harmony', high=(2200, 1), opts=dict(ratio=1.0, index=.6, decay=.7))
    t.part('hat', 'hat', every(drum('o.x. o.x. o.x. o.xo', 60, v=58), 4, 40, 16), -22, pan=.25, send=.1, role='perc')
    t.part('brush', 'brush', every(drum('.... x..o .... x...', 60, v=62), 4, 40, 16), -17, pan=-.08, send=.18, role='perc')
    t.part('kick', 'soft_kick', every(drum('x... ...o x... ....', 48, v=62), 4, 40, 16), -13, send=.03, role='perc')
    t.part('rim', 'kit', every(drum('.... .... ..x. ....', 37, v=36), 8, 20, 16), -23, pan=-.35, send=.4, role='perc')
    return t.done()
