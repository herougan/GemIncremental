"""Three short pieces that play once over the ducked music."""
from dataclasses import replace

from lib.score import *
from lib.track import Track


def victory():
    """The motif answered at last: up, over and home. D major."""
    t = Track('victory', 116, 3, seed=47, lufs=-15.5, room='hall', loop=False, tail=2.6)
    ch = t.chords = chart('Dmaj9 | Gmaj9 A9sus | D69')
    m = mel("D5:.5 F#5 C#6:.75 A5:.25 B5:.5 A5 E5:1 | D5:.5 F#5 C#6:.75 E6:.25 F#6:.5 E6 B5:1 | D6:3 r:1", v=84)
    t.part('glass', 'glass', m, -1, pan=.1, send=.45, role='tune')
    t.part('bells', 9, m, -8, pan=-.2, send=.4, role='tune')
    t.part('horns', 60, mel('D4:2 E4 | F#4:2 G4:1 A4 | F#4:3 r:1', v=80), -4, pan=-.2, send=.4, role='tune', swell=(96, 122, 8))
    t.part('strings', 48, pad(ch, 55, 79, 5, v=74), -5, width=1, send=.4)
    t.part('harp', 46, arp(ch, list(range(9)), .25, 50, 88, v=58, ring=1), -6, pan=.35, send=.4)
    t.part('bass', 'sub', bass(ch, [(0, 3, 'R')], 33, v=74), -7, role='bass')
    t.part('timpani', 47, mel('D3:1 r:3 | r:2 A2:.5 A2 A2 A2 | D3:1 r:3', v=62), -9, send=.4, role='perc')
    return t.done()


def defeat():
    """Not a punishment: the player keeps everything. It sinks, then turns its face up again."""
    t = Track('defeat', 76, 2, seed=53, lufs=-17, room='hall', loop=False, tail=3.2)
    ch = t.chords = chart('Dm9 Bbmaj9 | Gm9 Dadd9')
    m = mel('D5:.5 F5 C5:.5 A4 F4:1.5 E4:.5 | D4:.5 Bb3 A3:1 D4:2', v=68)
    t.part('piano', 0, m, 0, pan=-.05, send=.45, feel=10, role='tune', shelves=((2500, -3, 'hi'),))
    t.part('cello', 42, mel('D3:2 F3 | G3:1 Bb3 A3:2', v=70), -4, pan=.2, send=.4, swell=(80, 116, 8), role='harmony', high=(3000, 1))
    t.part('strings', 49, pad(ch, 53, 72, 4, v=60, avoid=m), -6, width=1, send=.5, high=(4000, 1))
    t.part('glass', 'glass', mel('r:4 | r:2 F#5:.5 A5:1.5', v=48), -9, pan=.3, send=.7, role='harmony')
    t.part('bass', 'sub', bass(ch, [(0, 2, 'R'), (2, 2, 'R')], 33, v=66), -8, role='bass')
    return t.done()


def zone_unlock():
    """A door opening: the choir gives out the motif, the harmony steps sideways, and it lands somewhere brighter."""
    t = Track('zone_unlock', 96, 3, seed=59, lufs=-16, room='cathedral', loop=False, squeeze=1.3, tail=3.0, wet=.9)
    ch = t.chords = chart('Dmaj9 | Gmaj9 C69 | Dmaj9')
    m = mel("D5:.5 F#5 C#6 A5 D6 C#6 F#6 E6 | D6:.5 B5 A5 D6 E6:1 G6 | F#6:3 r:1", v=70)
    core = mel('D4:1 F#4 C#5:1.5 A4:.5 | B4:1 A4 E4 G4 | A4:3 r:1', v=74)
    m = [replace(n, v=46 + 44 * n.t / 12) for n in m]   # opens from nearly nothing
    t.part('glass', 'glass', m, -1, pan=.12, send=.6, role='tune')
    t.part('celesta', 8, m, -7, pan=-.2, send=.5, role='tune')
    t.part('choir', 52, core, -3, width=1, send=.55, swell=(38, 124, 24), role='tune', high=(5000, 1))
    t.part('strings', 49, pad(ch, 55, 81, 5, v=66, avoid=core), -5, width=1, send=.5, swell=(30, 124, 24))
    t.part('harp', 46, [replace(n, v=n.v - 22 + 40 * n.t / 12) for n in arp(ch, list(range(16)), .125, 52, 96, v=50, ring=1.5)], -6, pan=.3, send=.45)
    t.part('bass', 'sub', [replace(n, v=40 + 40 * n.t / 12) for n in bass(ch, [(0, 2, 'R'), (2, 2, 'R')], 33, v=70)], -9, role='bass')
    t.part('timpani', 47, [Note(6 + i / 4, .25, 45, 24 + 6 * i) for i in range(8)] + [Note(8, 2, 50, 84)], -9, send=.4, role='perc', high=(2000, 1))
    return t.done()
