#!/usr/bin/env python3
"""Plays one low, one middle and one high note on every instrument the music uses, exactly as the music plays it, and measures how far each
is from true pitch in cents. --learn measures every key first and writes lib/tuning.json, which the renderer uses to correct them. Also catches a sampled instrument that answers in the wrong octave or not at all."""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from build_music import load, names   # noqa: E402
from lib.score import Note   # noqa: E402
from lib.track import PRE, SR, Track   # noqa: E402


TABLE = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'lib', 'tuning.json')
UNPITCHED = {14}   # tubular bells: what we hear as the note isn't among their partials


def learn(used):
    """Measures every key the music plays on every sampled instrument, uncorrected, and writes the table the renderer corrects from."""
    import json
    from lib import track
    track.TUNING.clear()
    table = {}
    for sound, pitches in sorted(used.items()):
        if sound in UNPITCHED: continue
        # Out of order, so the end of one note is never a semitone from the next.
        keys = sorted(range(min(pitches), max(pitches) + 1), key=lambda p: (p % 5, p))
        t = Track('tuning', 60, 3 * len(keys), beats=1.0, seed=1, loop=False)   # a loop's length is nudged, which would drift
        t.part('x', sound, [Note(3 * i, 1.4, p, 80) for i, p in enumerate(keys)], feel=0)
        x = t.sampled(t.parts[0]).mean(axis=1)
        table[sound] = {p: round(cents(x[int((PRE + 3 * i) * SR):int((PRE + 3 * i + 1.5) * SR)], 440 * 2 ** ((p - 69) / 12))[0], 1) for i, p in enumerate(keys)}
        wild = {p: c for p, c in table[sound].items() if abs(c) > 40}   # nothing is that far out: the measurement failed
        for p in wild: del table[sound][p]
        if wild: print(sound, 'not believed:', wild)
        print(sound, f'worst {max(table[sound].values(), key=abs):+.0f} cents')
    with open(TABLE, 'w') as f: json.dump(table, f, indent=0)


def cents(x, hz):
    """Offset from true pitch: the centre of the energy around the note and its first harmonics, so an ensemble counts as its average player."""
    x = x[int(.08 * SR):int(1.1 * SR)]
    n = 2 ** 18
    s = np.abs(np.fft.rfft(x * np.hanning(len(x)), n)); best = []
    for h in (1, 2, 3, 4):
        a, b = int(hz * h * 2 ** (-.8 / 12) * n / SR), int(hz * h * 2 ** (.8 / 12) * n / SR) + 1
        if b >= len(s): break
        k = a + int(np.argmax(s[a:b])); r = max(2, int(k * .02)); e = s[max(1, k - r):k + r + 1] ** 2
        at = float((np.arange(max(1, k - r), k + r + 1) * e).sum() / e.sum())
        best.append((s[k], 1200 * np.log2(at * SR / n / (hz * h))))
    w = np.array([b[0] for b in best]); c = np.array([b[1] for b in best])
    inside = w[0] / (np.max(s[int(40 * n / SR):]) + 1e-12)
    return float((w * c).sum() / w.sum()), inside


if __name__ == '__main__':
    used = {}
    for name in names():
        for p in load(name).parts:
            if p.role in ('perc', 'fx') or not p.notes: continue
            used.setdefault((p.sound, str(p.opts)), [p.opts, []])[1].extend(n.p for n in p.notes)
    if '--learn' in sys.argv:
        every = {}
        for (sound, _), (_, pitches) in used.items():
            if not isinstance(sound, str): every.setdefault(sound, []).extend(pitches)
        learn(every); sys.exit(0)
    bad = 0
    for (sound, _), (opts, pitches) in sorted(used.items(), key=lambda k: str(k[0])):
        row = []
        for p in sorted({min(pitches), int(np.median(pitches)), max(pitches)}):
            t = Track('tuning', 60, 2, seed=1); t.part('x', sound, [Note(0, 1.5, p, 80)], feel=0, opts=opts)
            x = t.synthesised(t.parts[0]) if isinstance(sound, str) else t.sampled(t.parts[0])
            c, strength = cents(x[int(PRE * SR):, :].mean(axis=1), 440 * 2 ** ((p - 69) / 12))
            row.append((p, c, strength)); bad += abs(c) > 14 and sound not in UNPITCHED
        print(f'{str(sound):12}', '  '.join(f'{p}: {c:+5.1f}c{"" if abs(c) <= 14 else " <<<"} ({s:.2f})' for p, c, s in row))
    print(f'{"FAIL" if bad else "PASS"} tuning, {bad} notes more than 14 cents out')
    sys.exit(1 if bad else 0)
