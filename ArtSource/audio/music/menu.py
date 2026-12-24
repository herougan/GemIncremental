"""Title screen. The Core motif in full, the way every other track half remembers it: D major, unhurried."""
from lib.score import *
from lib.track import Track

CHORDS = '''Dmaj9 | Gmaj9 | Dmaj9 | A9sus
| Dmaj9 | Gmaj9 | Bm9 | A9sus | Em9 | A13 | F#m7 Bm7 | Em9 A9sus
| Dmaj9 | Gmaj9 | Bm9 | A9sus | Em9 | A13 | Gmaj9 A9sus | D69
| Gmaj9 | A/G | F#m7 | Bm9 | Em9 | Gm6 | D/A Bm7 | Em9 A9sus
| Dmaj9 | Gmaj9 | Bm9 | A9sus | Em9 | A13 | Gmaj9 A9sus | Bm9 A9sus'''

A = '''D4:1 F#4 C#5:1.5 A4:.5 | B4:1 A4 E4:2 | D4:1 F#4 C#5:1.5 A4:.5 | G4:1 E4 D4:2
| E4:1 G4 D5:1.5 B4:.5 | C#5:1 B4 F#4:2 | A4:1 C#5 B4:1.5 F#4:.5 | G4:1.5 F#4:.5 E4:2'''
A2 = '''D4:1 F#4 C#5:1.5 A4:.5 | B4:1 A4 E4:1.5 F#4:.5 | D4:1 F#4 C#5:1.5 D5:.5 | E5:1 D5 B4:2
| E4:1 G4 D5:1.5 E5:.5 | C#5:1 B4 A4 F#4 | G4:1 B4 D5 E5 | F#5:3 r:1'''
B = '''B4:2 D5:1 F#5 | E5:3 C#5:1 | A4:1 C#5 E5:1.5 D5:.5 | C#5:1 B4:3
| G4:1 B4 D5 F#5 | E5:1.5 D5:.5 Bb4:2 | A4:1 D5 F#5:1.5 D5:.5 | E5:1 D5 B4:2'''
END = '''D5:1 F#5 C#6:1.5 A5:.5 | B5:1 A5 E5:2 | D5:1 F#5 C#6:1.5 A5:.5 | G5:1 E5 D5:2
| E5:1 G5 D6:1.5 B5:.5 | C#6:1 B5 F#5:2 | G5:1 B5 D6 B5:1 | F#5:2 E5:2'''


def build():
    t = Track('menu', 72, 36, seed=3, room='hall')
    t.key_note = 'D'
    ch = t.chords = chart(CHORDS)
    a, a2, b, end = mel(A, v=74), mel(A2, v=78), mel(B, v=76), mel(END, v=70)
    piano = at((16, a), (48, a2), (112, tr(end, -12)))
    glass = at((0, mel('D5:1 F#5 C#6:2 | B5:1 A5 E5:2 | r:4 | r:2 G5?:1 E5?', v=62)), (112, end), (52, mel('r:2 B5?:1 E6?:1', v=50)), (68, mel('r:2 E6?:1 D6?', v=50)))
    flute = at((80, b))
    tune = piano + glass + flute
    t.part('piano', 0, piano, 0, pan=-.08, send=.28, feel=11, shelves=((3000, -2, 'hi'),), role='tune')
    t.part('glass', 'glass', glass, -3, pan=.18, send=.5, feel=10, high=(9000, 1), role='tune')
    t.part('flute', 73, flute, -1, pan=.12, send=.4, swell=(84, 120, 8), late=8, role='tune', high=(7000, 1))
    left = arp(bars(ch, 4, 12), [0, 2, 3, 4, 3, 2, 4, 2], .5, 45, 72, v=46, ring=1) + arp(bars(ch, 20, 28), [0, 2, 3, 5, 4, 3, 5, 3], .5, 45, 74, v=48, ring=1)
    t.part('piano left', 0, left, -9, pan=-.15, send=.25, feel=10, shelves=((2500, -3, 'hi'),))
    harp = arp(bars(ch, 12, 20) + bars(ch, 28, 36), [0, 1, 2, 3, 4, 5, 6, 5, 4, 3, 2, 3, 4, 3, 2, 1], .25, 50, 86, v=52, ring=1.5)
    t.part('harp', 46, harp, -8, pan=.35, send=.35, feel=9)
    t.part('pad', 'warm_pad', pad(ch, 50, 72, 4, v=60, avoid=tune), -7, send=.35, high=(3200, 1), low=(130, 1))
    strings = pad(bars(ch, 12, 36), 55, 79, 4, v=58, avoid=tune)
    t.part('strings', 49, strings, -7, pan=-.2, width=.9, send=.4, swell=(70, 112, 16), feel=14, high=(6000, 1))
    cello = at((48, mel('F#3:3 E3:1 | D3:3 E3:1 | F#3:2 D3 | E3:4 | G3:3 F#3:1 | E3:2 C#3 | B2:2 E3 | D3:4', v=66)),
               (112, mel('F#3:3 E3:1 | D3:3 E3:1 | F#3:2 D3 | E3:4 | G3:3 F#3:1 | E3:2 C#3 | B2:2 E3 | F#3:2 E3', v=68)))
    t.part('cello', 42, cello, -6, pan=.22, send=.35, swell=(80, 116, 8), feel=12, high=(3500, 1))
    t.part('bass', 'sub', bass(bars(ch, 4, 36), [(0, 2.5, 'R'), (3, 1, '5')], 33, v=72), -7, send=.05, role='bass')
    return t.done()
