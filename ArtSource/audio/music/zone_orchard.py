"""Orchard Uprising: a swung pizzicato romp in G. Clarinet has the tune, bassoon grumbles back."""
from lib.score import *
from lib.track import Track

VAMP = 'G | C | G | D7'
VERSE = 'G | C | G | D7 | Em7 | A7 | C D7 | G'
BRIDGE = 'Em | B7 | Em7 | A7 | Am7 | D7 | G/B C | D7sus D7'
CORE = 'Gmaj7 | Am7 D7 | Gmaj7 | C D7sus | Em7 | Am7 | Cmaj7 D7 | G'

A = '''D5:.5 B4 G4 B4 D5:1 E5 | E5:.5 D5 C5 E5 G5:1 E5 | D5:.5 B4 G4 B4 D5:1 B4 | A4:1 C5:.5 B4 A4:2
| G4:.5 B4 E5 B4 G4:1 B4 | C#5:.5 E5 G5 E5 C#5:1 A4 | C5:.5 D5 E5 C5 D5 C5 A4 F#4 | G4:1 B4:.5 D5 G4:1 r'''
A2 = '''D5:.5 B4 G4 B4 D5:1 E5 | E5:.5 G5 E5 C5 A4:1 C5 | B4:.5 D5 G5 D5 B4:1 G4 | A4:.5 B4 C5 A4 F#4:2
| G4:.5 B4 E5 B4 G4:1 B4 | C#5:.5 E5 G5 E5 C#5:1 A4 | C5:.5 E5 D5 C5 A4 C5 D5 F#5 | G5:1' D5:.5 B4 G4:1 r'''
B = '''E4:1.5 G4:.5 B4:1 G4 | D#4:1.5 F#4:.5 B4:2 | E4:1 G4:.5 B4 D5:1 B4 | C#5:1 B4:.5 A4 G4:1 E4
| A3:1 C4:.5 E4 G4:1 E4 | F#4:1 E4:.5 D4 C4:1 A3 | B3:1 D4 C4 E4 | D4:1 G3 F#3 A3'''
C = '''G4:1 B4 F#5:1.5 D5:.5 | E5:1 D5 A4:2 | G4:1 B4 F#5:1.5 D5:.5 | C5:1 A4 G4:2
| E4:1 G4 D5:1.5 B4:.5 | C5:1 B4 E4:2 | G4:1 B4 A4 F#4 | G4:3 r:1'''


def build():
    t = Track('zone_orchard', 108, 48, seed=7, room='chamber', warp=triplet_swing(.12), squeeze=2.0)
    ch = t.chords = chart(' | '.join([VAMP, VERSE, VERSE, BRIDGE, CORE, VERSE, VAMP]))
    a, a2, b, c = mel(A, v=78), mel(A2, v=80), mel(B, v=80), mel(C, v=74)
    clarinet = at((16, a), (144, a2))
    fiddle = gated(at((48, a2)), .6)
    t.part('clarinet', 71, clarinet + at((112, c)), 0, pan=-.1, send=.25, swell=(92, 118, 8), late=5, role='tune')
    t.part('pizzicato tune', 45, at((48, a2), (144, a2)), -1, pan=.2, send=.25, role='tune')
    t.part('bassoon', 70, at((80, b)), 0, pan=.15, send=.25, swell=(92, 118, 4), role='tune')
    t.part('bells', 9, at((112, tr(c, 24)), (0, mel("r:3 D6':.5 E6' | G6:1 r:3 | r:3 B5':.5 D6' | C6:1 r:3", v=48)),
                          (176, mel("r:3 D6':.5 E6' | G6:1 r:3 | r:3 B5':.5 D6' | C6:1 r:3", v=48))), -8, pan=.35, send=.35, role='tune', high=(9000, 1))
    offbeat = [(1, .4, 4), (2, .4, -6), (3, .4, 2), (3.5, .4, -8)]
    t.part('pizzicato', 45, comp(ch, offbeat, 55, 76, 3, v=62), -7, pan=-.3, width=.9, send=.25, strum=5)
    t.part('guitar', 24, comp(bars(ch, 4, 44), [(.5, .4, -6), (1, .5, 4), (2.5, .4, -6), (3, .5, 4)], 52, 74, 4, v=54), -10, pan=.4, send=.15, strum=11)
    t.part('accordion', 21, pad(bars(ch, 12, 36), 55, 74, 3, v=48, avoid=at((48, a2), (112, c))), -11, pan=-.35, width=.4, send=.2, swell=(60, 96, 8), high=(3500, 1))
    t.part('bass', 45, bass(ch, [(0, .9, 'R'), (2, .9, '5')], 36, v=84), -5, send=.12, role='bass', shelves=((200, 3, 'lo'),), high=(1600, 1))
    t.part('bass body', 32, bass(ch, [(0, .9, 'R'), (2, .9, '5')], 31, v=70), -8, send=.05, role='bass', high=(900, 1))
    answer = at((16, mel("r:4 | r:4 | r:4 | r:1 D4':.5 E4' F#4' D4' r:1 | r:4 | r:4 | r:4 | r:2 D4':.5 B3' G3:1", v=66)))
    t.part('bassoon answers', 70, answer + shift(answer, 128), -5, pan=.25, send=.25)
    t.part('shaker', 'shaker', every(drum('x.o.x.o. x.o.x.o.', 60, v=60), 4, 40, 16), -20, pan=.4, send=.1, role='perc')
    blocks = drum('..x...x. ..x..ox.', 77, v=52)
    t.part('wood', 'kit', every(blocks, 4, 16, 16) + every(blocks, 4, 8, 112) + every(drum('....x... ....x...', 39, v=36), 4, 8, 144), -19, pan=-.4, send=.25, role='perc')
    t.part('brush', 'brush', every(drum('.... x... .... x..o', 60, v=60), 4, 36, 16), -20, pan=-.1, send=.15, role='perc')
    return t.done()
