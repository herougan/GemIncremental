"""False Beings: five slow beats to a bar and phrases that stop before they are finished. The motif breaks off again and again,
and only near the end is it allowed its last note."""
from lib.score import *
from lib.synth import wind
from lib.track import Track

CHORDS = '''Cmaj9 | Abmaj7 | Emaj7 | Cmaj9 | Am9 | Abmaj7
| Cmaj9 | Abmaj7 | Emaj7 | Cmaj9 | Am9 | Abmaj7
| Fm9 | Dbmaj7 | Amaj7 | F#m9 | Dmaj7 | G9sus
| Cmaj9 | Fmaj9 | Cmaj9 | Abmaj7 | Am9 | G9sus'''

A = 'C5:1 E5 B5:2 G5:1 | r:5 | E5:1 G#5 D#6:2 B5:1 | r:2 B4:1 E5 D5 | A4:1 C5 G5:2 E5:1 | Eb5:1 C5 r:3'
A2 = 'C5:1 E5 B5:2 G5:1 | Ab5:1 G5 r:3 | E5:1 G#5 D#6:2 B5:1 | r:2 E5:1 D5 B4 | A4:1 C5 G5:2 E5:1 | r:1 C5 Eb5 r:2'
B = 'F3:2 Ab3:1 C4:2 | C4:1 Ab3 F3:3 | E3:2 G#3:1 C#4:2 | A3:1 C#4 G#3:3 | F#3:2 A3:1 C#4:2 | D4:1 C4 A3:3'
END = 'C5:1 E5 B5:2 G5:1 | A5:1 G5 D5:3 | C5:1 E5 B5:2 G5:1 | Ab5:1 G5 Eb5:3 | A4:1 C5 G5:2 E5:1 | D5:1 C5 A4:3'


def build():
    t = Track('zone_false_beings', 63, 24, beats=5.0, seed=37, room='deep', wet=1.0, squeeze=1.6)
    ch = t.chords = chart(CHORDS, 5)
    a, a2, b, end = (mel(x, 5, v=62) for x in (A, A2, B, END))
    piano = at((0, a), (30, a2), (90, end))
    cello = at((60, b))
    # The chorus is deep enough to put the old piano slightly out with itself.
    t.part('worn piano', 0, piano, 0, pan=-.08, send=.55, feel=18, role='tune', chorus=(.31, 5.5, .8), shelves=((1800, -5, 'hi'),))
    t.part('music box', 10, at((30, [n for n in a2 if n.t < 5 or 10 <= n.t < 15]), (90, end)), -7, pan=.3, send=.7, feel=22, late=40, role='tune', chorus=(.23, 5, .7), high=(5000, 1))
    t.part('cello', 42, cello, 0, pan=.12, send=.45, swell=(74, 116, 10), feel=16, late=15, role='tune', high=(2600, 1))
    t.part('unfinished choir', 53, pad(bars(ch, 6, 24, 5), 53, 74, 3, v=48, avoid=piano + cello, merge=False, gate=.8), -8, width=.7, send=.7, swell=(50, 108, 5), feel=30, high=(2800, 1))
    t.part('hollow', 'hollow_pad', pad(ch, 52, 72, 3, v=54, avoid=piano, merge=False, gate=.72), -11, send=.5, low=(120, 1), high=(2000, 1))
    t.part('pad', 'warm_pad', pad(ch, 50, 69, 4, v=54, avoid=piano), -9, send=.45, low=(120, 1), high=(2400, 1), opts=dict(attack=1.5, release=2.2))
    t.part('bowed glass', 'bowed_glass', at((0, mel('r:5 | Eb6:3 r:2 | r:5 | r:5 | r:5 | G5:4 r:1', 5, v=46)), (60, mel('C6:4 r:1 | r:5 | E6:4 r:1 | r:5 | D6:3 r:2 | r:5', 5, v=46))), -10, pan=-.4, send=.9, role='harmony')
    t.part('steps', 45, arp(bars(ch, 12, 18, 5), [0, None, 1, None, 2, None, None, 1, None, None], .5, 48, 65, v=54), -10, pan=-.3, send=.5)
    t.part('bass', 'sub', bass(ch, [(0, 4.2, 'R')], 31, v=66, beats=5), -7, role='bass', send=.08, feel=16)
    pulse = [Note(b * 5 + o, .3, 40, v) for b in range(24) for o, v in ((0, 56), (.42, 38))]
    t.part('heartbeat', 'deep_drum', pulse, -17, role='perc', send=.2, feel=10, high=(400, 1))
    t.bed('breath', lambda n, r: wind(n, r, 380, 1300, (12, 24, 5), .05), -30, send=.4)
    return t.done()
