"""The Last Fire: a slow march in F minor over embers. By now the motif has earned horns, strings and a choir."""
from lib.score import *
from lib.synth import ember, hum, scatter, wind
from lib.track import Track

CHORDS = '''Fm | Fm | Fm | Fm
| Fm | Db/F | Bbm6 | C7 | Fm | Ab/Eb | Dbmaj7 | C7sus C7
| Dbmaj7 | Eb | Cm7 | Fm | Dbmaj7 | Eb | Gbmaj7 | C7
| Fm9 | Dbmaj7 | Dbmaj9 | C7sus | Fm9 | Bbm9 | Dbmaj9 | C7sus C7
| Fm | Db/F | Bbm6 | C7 | Fm | Ab/Eb | Dbmaj7 | C7sus C7'''

A = '''F3:1.5 G3:.5 Ab3:1 C4 | Db4:2 C4:1 Ab3 | Bb3:1.5 C4:.5 Db4:1 F4 | E4:2 C4
| Ab3:1 C4 F4:1.5 G4:.5 | Eb4:2 C4:1 Ab3 | F4:1.5 Eb4:.5 Db4:1 Ab3 | G3:2 Bb3:1 G3'''
B = '''Ab4:2 F4:1 C5 | Bb4:2 G4 | G4:1 Bb4 Eb5:2 | C5:2 Ab4 | F4:1 Ab4 C5:1.5 Eb5:.5 | Eb5:1 Bb4 G4:2 | Bb4:1 Db5 F5:2 | E5:2 C5'''
MOTIF = '''F3:1 Ab3 Eb4:1.5 C4:.5 | Db4:1 C4 G3:2 | F3:1 Ab3 Eb4:1.5 C4:.5 | Bb3:1 G3 F3:2
| F3:1 Ab3 Eb4:1.5 C4:.5 | Db4:1 C4 G3:2 | F3:1 Ab3 Eb4:1.5 C4:.5 | Bb3:1 G3 G3:2'''


def lava(n, rng):
    return hum(n, rng, 43.65, (0, 1, 3), 10, 1.2, wobble=.25) + .5 * wind(n, rng, 60, 220, (5, 7, 11), .4)


def build():
    t = Track('zone_hell', 76, 36, seed=41, room='cathedral', wet=.85, squeeze=2.0)
    ch = t.chords = chart(CHORDS)
    a, b, m = mel(A, v=78), mel(B, v=74), mel(MOTIF, v=78)
    cello = at((16, a), (112, a))
    horns = at((80, m), (112, tr(a, 0)))
    choir = at((48, b))
    t.part('cello', 42, cello, 0, pan=.12, send=.3, swell=(86, 120, 8), feel=12, role='tune', high=(3600, 1))
    t.part('horns', 60, horns, 0, pan=-.12, send=.42, swell=(82, 116, 8), feel=12, late=8, role='tune', high=(3200, 1))
    t.part('choir', 52, choir + at((96, cut(shift(tr(m, 12), -16), 0, 16))), 0, width=1, send=.5, swell=(80, 116, 8), feel=18, role='tune', high=(4500, 1))
    t.part('high strings', 48, at((48, b), (80, tr(m, 24))), -4, pan=-.15, width=1, send=.45, swell=(70, 112, 8), feel=14, role='tune', high=(5000, 1))
    grind = arp(bars(ch, 0, 20) + bars(ch, 28, 36), [0, 1, 0, 2, 0, 1, 0, 3], .5, 41, 60, v=54, gate=.55)
    t.part('low strings', 48, grind, -8, pan=.25, width=.9, send=.25, feel=9, high=(2200, 1))
    t.part('organ', 19, pad(ch, 48, 65, 3, v=50, avoid=cello + horns + choir), -11, width=.7, send=.4, high=(1800, 1))
    t.part('pad', 'warm_pad', pad(ch, 46, 67, 4, v=56, avoid=cello + horns), -7, send=.35, low=(110, 1), high=(1500, 1))
    t.part('harp', 46, arp(bars(ch, 12, 28), [0, 1, 2, 3, 4, 5, 4, 3], .5, 53, 80, v=48, ring=1), -9, pan=.38, send=.4)
    t.part('contrabass', 43, bass(ch, [(0, 1.9, 'R'), (2, 1.9, 'R')], 29, v=70), -8, role='bass', send=.15, high=(900, 1), feel=10)
    t.part('sub', 'sub', bass(ch, [(0, 3.6, 'R')], 29, v=64), -9, role='bass', send=.03)
    march = drum('x..... o.x... ....', 57, v=70) + drum('.... .... .... o.o.', 60, v=56)
    t.part('great drum', 'deep_drum', every(march, 4, 34, 8), -8, send=.35, feel=8, role='perc')
    t.part('timpani', 47, at((44, mel('C3:.5? C3? C3 C3 F3:2', v=52)), (76, mel('C3:.5? C3? C3 C3 F3:2', v=56)), (108, mel('C3:.5? C3? C3 C3 F3:2', v=56))), -10, send=.4, role='perc')
    t.bed('embers', lambda n, r: scatter(n, r, 150, ember, .9), -30, send=.25)
    t.bed('lava', lava, -24, send=.1, high=(420, 1))
    return t.done()
