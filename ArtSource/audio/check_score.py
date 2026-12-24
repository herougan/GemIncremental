#!/usr/bin/env python3
"""Checks the written music before a note is rendered: python3 check_score.py [track ...] [--plots DIR]
Ranges, tune notes against the chords, semitone clashes between parts, how busy it is, and whether the Core motif is there."""
import argparse
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from build_music import load, names
from lib.score import RANGES, clashes, tune_faults

SYNTH_RANGE = {'sub': (26, 60), 'synth_bass': (26, 60)}


def motif(notes):
    """Counts the Core motif: up a third, up a fifth or so, down a third, step up, step down, down a fourth or so.
    Major, minor and the odd scales all match, at any speed."""
    line, last = [], None
    for n in sorted(notes, key=lambda n: (n.t, -n.p)):   # the top line of the part
        if last is None or n.t > last + 1e-6: line.append(n.p); last = n.t
    want = [(3, 4), (6, 8), (-4, -3), (1, 2), (-2, -1), (-7, -4)]
    steps = [b - a for a, b in zip(line, line[1:])]
    full = sum(all(lo <= s <= hi for s, (lo, hi) in zip(steps[i:i + 6], want)) for i in range(len(steps) - 5))
    head = sum(all(lo <= s <= hi for s, (lo, hi) in zip(steps[i:i + 3], want)) for i in range(len(steps) - 2))
    return full, head


def check(t):
    faults = []
    beat = 3.0 if t.beats == 12 else 1.0
    full = head = 0
    for p in t.parts:
        if not p.notes: faults.append(f'{p.name}: no notes'); continue
        if p.role in ('perc', 'fx'): continue
        lo, hi = RANGES.get(p.sound, SYNTH_RANGE.get(p.sound, (36, 100)))
        out = [n.p for n in p.notes if not lo <= n.p <= hi]
        if out: faults.append(f'{p.name}: {len(out)} notes outside {lo}..{hi} ({min(out)}..{max(out)})')
        over = [n for n in p.notes if n.t < -1e-6 or n.t + n.d > t.total + t.tail / t.spb + 1e-6]
        if over: faults.append(f'{p.name}: {len(over)} notes run past the end')
        if p.role == 'tune':
            bad = tune_faults(p.notes, t.chords, beat)
            for b in bad[:6]: faults.append(f'{p.name}: beat {b[0]} (bar {int(b[0] // t.beats) + 1}) note {b[1]} against {b[2]}{b[3]}')
            f, h = motif(p.notes); full += f; head += h
    pitched = {p.name: p.notes for p in t.parts if p.role in ('tune', 'harmony', 'bass')}
    rub = clashes(pitched, t.total, hold=1.0 * beat)
    long = sum(c[1] for c in rub)
    for c in rub[:8]: faults.append(f'clash {c[1]} beats at {c[0]} (bar {int(c[0] // t.beats) + 1}): {c[2]} {c[3]} / {c[4]} {c[5]}')
    covered = sum(c.d for c in t.chords)
    if t.chords and abs(covered - t.total) > 1e-6: faults.append(f'chords cover {covered} of {t.total} beats')
    if not full and t.name not in ('defeat',): faults.append('no complete Core motif')
    count = sum(len(p.notes) for p in t.parts)
    tune = sum(len(p.notes) for p in t.parts if p.role == 'tune')
    secs = t.samples / 44100
    print(f'{t.name:18} {secs:6.1f} s  {t.bpm:>4} bpm  {t.bars:3} bars  {len(t.parts):2} parts  {count / secs:5.1f} notes/s  tune {tune / secs:4.2f}/s  motif {full} full {head} heads  rubs {long:g} beats')
    for f in faults: print('   !', f)
    return faults


def roll(t, path):
    import matplotlib
    matplotlib.use('Agg')
    import matplotlib.pyplot as plt
    from matplotlib.collections import PatchCollection
    from matplotlib.patches import Rectangle
    fig, ax = plt.subplots(figsize=(22, 8))
    pitched = [p for p in t.parts if p.role not in ('perc', 'fx')]
    cmap = plt.get_cmap('tab10')
    for i, p in enumerate(pitched):
        tune = p.role == 'tune'
        boxes = [Rectangle((n.t / t.beats + 1, n.p - .4), max(.05, n.d / t.beats * .95), .8) for n in p.notes]
        ax.add_collection(PatchCollection(boxes, color=cmap(i % 10), alpha=.95 if tune else .35, linewidth=0))
        ax.plot([], [], color=cmap(i % 10), lw=6, alpha=.95 if tune else .35, label=p.name + (' (tune)' if tune else ''))
    ax.set_xlim(1, t.bars + 1); ax.set_ylim(28, 96); ax.set_xticks(range(1, t.bars + 1, 4)); ax.set_yticks(range(36, 97, 12)); ax.set_yticklabels([f'C{k}' for k in range(2, 8)])
    ax.grid(alpha=.3); ax.legend(loc='upper left', ncol=6, fontsize=8); ax.set_title(f'{t.name}: score by bar')
    fig.tight_layout(); fig.savefig(path, dpi=70); plt.close(fig)


if __name__ == '__main__':
    a = argparse.ArgumentParser(); a.add_argument('tracks', nargs='*'); a.add_argument('--plots'); a = a.parse_args()
    bad = 0
    for name in a.tracks or names():
        t = load(name)
        bad += len(check(t))
        if a.plots: os.makedirs(a.plots, exist_ok=True); roll(t, os.path.join(a.plots, name + '_score.png'))
    print(f'{"FAIL" if bad else "PASS"} score check, {bad} faults')
    sys.exit(1 if bad else 0)
