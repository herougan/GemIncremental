"""Writing music as text: melodies, chord charts, accompaniment patterns and the checks on them.

Melody text:  "D4:1 F#4 C#5:1.5 A4:.5 | r:1 B4+D5:3"   note:beats, length carries over, r is a rest,
+ stacks notes, | checks the bar adds up (a fragment without one may be any length). Suffixes: ' short, ! accent, _ held into the next note, ? soft.
Chord text:   "Dmaj9 | G69 A9sus | Bm9 | %"            chords share a bar evenly, % repeats the last bar.
"""
import re
from dataclasses import dataclass, replace
from itertools import combinations

NAMES = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}


@dataclass
class Note:
    t: float
    d: float
    p: int
    v: float = 80
    gate: float = 0.95


def pc(name):
    n = NAMES[name[0]]
    for c in name[1:]: n += {'#': 1, 'b': -1}[c]
    return n % 12


def pitch(name):
    m = re.fullmatch(r'([A-G][#b]*)(-?\d)', name)
    if not m: raise ValueError(f'bad note {name!r}')
    n = NAMES[m[1][0]] + sum({'#': 1, 'b': -1}[c] for c in m[1][1:])
    return n + 12 * (int(m[2]) + 1)


def mel(text, beats=4.0, v=80, start=0.0):
    """Parses melody text into notes."""
    out, t, dur, bar_start, bar = [], start, 1.0, start, 1
    for tok in text.split():
        if tok == '|':
            if abs(t - bar_start - beats) > 1e-6: raise ValueError(f'bar {bar} has {t - bar_start} beats, not {beats}: {text[:60]}')
            bar_start, bar = t, bar + 1
            continue
        m = re.fullmatch(r"([^:'!_?]+)([:'!_?\d./]*)", tok)
        body, rest = m[1], m[2]
        lm = re.search(r':(\d*\.?\d+)(?:/(\d+))?', rest)
        if lm: dur = float(lm[1]) / (float(lm[2]) if lm[2] else 1)
        vel = v + (14 if '!' in rest else 0) - (16 if '?' in rest else 0)
        gate = 0.45 if "'" in rest else 1.04 if '_' in rest else 0.95
        if body != 'r':
            for name in body.split('+'): out.append(Note(t, dur, pitch(name), vel, gate))
        t += dur
    if '|' in text and abs(t - bar_start - beats) > 1e-6 and abs(t - bar_start) > 1e-6: raise ValueError(f'last bar has {t - bar_start} beats: {text[-60:]}')
    return out


def length(notes):
    return max((n.t + n.d for n in notes), default=0)


def shift(notes, beats): return [replace(n, t=n.t + beats) for n in notes]


def tr(notes, semis): return [replace(n, p=n.p + semis) for n in notes]


def loud(notes, by): return [replace(n, v=max(8, min(127, n.v + by))) for n in notes]


def gated(notes, g): return [replace(n, gate=g) for n in notes]


def cut(notes, a, b):
    """Notes that start in beats [a, b)."""
    return [n for n in notes if a - 1e-6 <= n.t < b - 1e-6]


def at(*pairs):
    """at((bar_beat, notes), ...): lays phrases on the timeline."""
    return [n for t, notes in pairs for n in shift(notes, t)]


# ---------------------------------------------------------------- chords

QUALITY = {
    '': (0, 4, 7), 'm': (0, 3, 7), '7': (0, 4, 7, 10), 'maj7': (0, 4, 7, 11), 'm7': (0, 3, 7, 10), 'mM7': (0, 3, 7, 11),
    '9': (0, 4, 7, 10, 2), 'maj9': (0, 4, 7, 11, 2), 'm9': (0, 3, 7, 10, 2), 'm11': (0, 3, 7, 10, 5), '13': (0, 4, 10, 9),
    '6': (0, 4, 7, 9), 'm6': (0, 3, 7, 9), '69': (0, 4, 7, 9, 2), 'add9': (0, 4, 7, 2), 'madd9': (0, 3, 7, 2),
    'sus4': (0, 5, 7), 'sus2': (0, 2, 7), '7sus': (0, 5, 7, 10), '9sus': (0, 5, 7, 10, 2), '5': (0, 7),
    'dim': (0, 3, 6), 'dim7': (0, 3, 6, 9), 'm7b5': (0, 3, 6, 10), 'aug': (0, 4, 8), '7b9': (0, 4, 7, 10, 1), 'maj7#11': (0, 4, 7, 11, 6),
    'mb6': (0, 3, 7, 8), 'add#11': (0, 4, 7, 6),
}
# Notes a tune may rest on above each kind of chord, beyond the chord itself.
COLOUR = {
    'maj': (2, 9, 11, 6), 'min': (2, 5, 10, 9), 'dom': (2, 9, 5), 'dim': (2, 5, 9), 'aug': (2, 6, 10), 'sus': (2, 4, 9, 10, 3), 'five': (2, 3, 4, 5, 8, 9, 10),
}


@dataclass
class Chord:
    t: float
    d: float
    root: int
    q: str
    bass: int

    @property
    def pcs(self): return [(self.root + i) % 12 for i in QUALITY[self.q]]

    @property
    def family(self):
        q, iv = self.q, QUALITY[self.q]
        if q == '5': return 'five'
        if 'sus' in q: return 'sus'
        if 'dim' in q or 'b5' in q: return 'dim'
        if q == 'aug': return 'aug'
        if 3 in iv: return 'min'
        return 'dom' if 10 in iv else 'maj'

    @property
    def allowed(self):
        fifth = {(self.root + 7) % 12} if self.family not in ('dim', 'aug') else set()
        return set(self.pcs) | {(self.root + i) % 12 for i in COLOUR[self.family]} | {self.bass} | fifth


def parse_chord(name):
    m = re.fullmatch(r'([A-G][#b]?)([^/]*)(?:/([A-G][#b]?))?', name)
    if not m or m[2] not in QUALITY: raise ValueError(f'bad chord {name!r}')
    root = pc(m[1])
    return root, m[2], pc(m[3]) if m[3] else root


def chart(text, beats=4.0):
    out, t, last = [], 0.0, None
    for bar in text.split('|'):
        names = bar.split()
        if not names: continue
        if names == ['%']: names = last
        last = names
        for name in names:
            out.append(Chord(t, beats / len(names), *parse_chord(name)))
            t += beats / len(names)
    return out


def chord_at(chords, t):
    for c in chords:
        if c.t - 1e-6 <= t < c.t + c.d - 1e-6: return c
    return chords[-1]


def bars(chords, a, b, beats=4.0):
    return [c for c in chords if a * beats - 1e-6 <= c.t < b * beats - 1e-6]


# ---------------------------------------------------------------- accompaniment

def voice_led(chords, lo, hi, n=4, gap=3, avoid=()):
    """One voicing per chord in [lo, hi]: the third and seventh when there's room, moving each hand as little as possible,
    and keeping a semitone clear of the long notes in `avoid` (the tune)."""
    out, last = [], None
    for c in chords:
        pcs = c.pcs
        pool = [p for p in range(lo, hi + 1) if p % 12 in pcs]
        core = {pcs[1]} | ({pcs[3]} if len(pcs) > 3 else set()) if len(pcs) > 2 else set(pcs)
        size = min(n, len(pool))
        best, score = None, 1e9
        rub = {}
        for m in avoid:
            both = min(m.t + m.d, c.t + c.d) - max(m.t, c.t)
            if both >= 0.75:
                for off in (-13, -1, 1, 13): rub[m.p + off] = rub.get(m.p + off, 0) + 15 * both
        for combo in combinations(pool, size):
            steps = [b - a for a, b in zip(combo, combo[1:])]
            if any(s < (gap if a < 60 else min(gap, 2)) or s < 2 for s, a in zip(steps, combo)): continue
            have = {p % 12 for p in combo}
            s = 6 * len(core - have) + 2.5 * (size - len(have)) + sum(max(0, x - 7) for x in steps) + sum(rub.get(p, 0) for p in combo)
            s += 12 * sum(b - a == 13 for a, b in combinations(combo, 2))
            if last: s += sum(min(abs(p - q) for q in last) for p in combo) + sum(min(abs(p - q) for p in combo) for q in last)
            else: s += abs(sum(combo) / size - (lo + hi) / 2)
            if s < score: best, score = combo, s
        if best is None: best = tuple(pool[:1])
        out.append(best); last = best
    return out


def pad(chords, lo, hi, n=4, v=64, gap=3, merge=True, gate=1.0, avoid=()):
    """Held chords. A note shared with the next chord is held through rather than struck again."""
    out, held = [], {}
    for c, voicing in zip(chords, voice_led(chords, lo, hi, n, gap, avoid)):
        now = {}
        for p in voicing:
            prev = held.get(p)
            if merge and prev and abs(prev.t + prev.d - c.t) < 1e-6 and prev.d < 16:
                prev.d += c.d; now[p] = prev
            else:
                note = Note(c.t, c.d, p, v, gate); out.append(note); now[p] = note
        held = now
    return out


def tones(c, lo, hi): return [p for p in range(lo, hi + 1) if p % 12 in c.pcs]


def arp(chords, pattern, step, lo, hi, v=66, gate=0.9, accent=8, ring=0):
    """pattern: indexes into the chord's tones upward from lo; None rests; restarts with each chord.
    ring holds each note that many extra beats, like a harp left to sound."""
    out = []
    for c in chords:
        pool = tones(c, lo, hi)
        k, t = 0, c.t
        while t < c.t + c.d - 1e-6:
            i = pattern[k % len(pattern)]
            if i is not None:
                d = min(step + ring, c.t + c.d - t) if ring else step
                out.append(Note(t, d, pool[min(i, len(pool) - 1)] if i >= 0 else pool[i], v + (accent if k % len(pattern) == 0 else 0), gate))
            k += 1; t += step
    return out


def comp(chords, hits, lo, hi, n=3, v=62, gap=3, beats=4.0, avoid=()):
    """hits: (beat, length, loudness offset) within each bar, played on the voicing of the chord sounding then."""
    voicings = voice_led(chords, lo, hi, n, gap, avoid)
    out = []
    end = chords[-1].t + chords[-1].d
    bar = chords[0].t
    while bar < end - 1e-6:
        for b, d, dv in hits:
            t = bar + b
            if t >= end - 1e-6: continue
            i = next((k for k, c in enumerate(chords) if c.t - 1e-6 <= t < c.t + c.d - 1e-6), None)
            if i is None: continue   # a gap: this part rests here
            for p in voicings[i]: out.append(Note(t, min(d, chords[i].t + chords[i].d - t), p, v + dv, 0.95))
        bar += beats
    return out


def low(p_class, lo):
    return lo + (p_class - lo) % 12


def bass(chords, pattern, lo=33, v=78, beats=4.0, gate=0.92):
    """pattern: (beat, length, step) per bar. Steps: R root (the slash bass), 5, 8, 3, 7, or > to lead into the next chord by step."""
    out = []
    end = chords[-1].t + chords[-1].d
    bar = chords[0].t
    while bar < end - 1e-6:
        for b, d, what in pattern:
            t = bar + b
            if t >= end - 1e-6: continue
            i = next((k for k, c in enumerate(chords) if c.t - 1e-6 <= t < c.t + c.d - 1e-6), None)
            if i is None: continue   # a gap: this part rests here
            c = chords[i]
            root = low(c.bass, lo)
            iv = QUALITY[c.q]
            if what == 'R': p = root
            elif what == '8': p = root + 12
            elif what == '5': p = low((c.root + (7 if 7 in iv else iv[min(2, len(iv) - 1)])) % 12, root)
            elif what == '3': p = low((c.root + iv[1]) % 12, root)
            elif what == '7': p = low((c.root + (iv[3] if len(iv) > 3 else 0)) % 12, root)
            else:
                nxt = chords[(i + 1) % len(chords)]
                goal = low(nxt.bass, lo)
                near = [p for p in range(goal - 2, goal + 3) if p != goal and p >= lo and p % 12 in c.allowed]
                p = min(near, key=lambda q: (abs(q - root), q)) if near else root
            out.append(Note(t, d, p, v + (6 if b == 0 else 0), gate))
        bar += beats
    return out


def drum(text, p, step=0.25, v=78, start=0.0):
    """x hit, X accent, o soft, . rest, spaces ignored."""
    out = []
    for i, ch in enumerate(text.replace(' ', '').replace('|', '')):
        if ch != '.': out.append(Note(start + i * step, step, p, v + {'x': 0, 'X': 18, 'o': -22}[ch], 0.9))
    return out


def every(notes, period, times, start=0.0):
    return [n for i in range(times) for n in shift(notes, start + i * period)]


def triplet_swing(amount):
    """Delays the off-beat eighth by amount beats, and squeezes what follows."""
    def warp(t):
        whole = int(t // 1); f = t - whole
        return whole + (f * (0.5 + amount) / 0.5 if f < 0.5 else 0.5 + amount + (f - 0.5) * (0.5 - amount) / 0.5)
    return warp


# ---------------------------------------------------------------- checks

RANGES = {  # comfortable written range of each GM sound, as MIDI notes
    0: (28, 103), 4: (33, 96), 5: (33, 96), 6: (36, 89), 7: (36, 89), 8: (60, 108), 9: (72, 108), 10: (60, 103), 11: (53, 89), 12: (43, 96), 13: (60, 105), 14: (57, 84),
    15: (48, 91), 16: (36, 96), 19: (24, 96), 20: (36, 89), 21: (48, 91), 22: (57, 91), 24: (40, 84), 25: (40, 86), 26: (40, 86), 28: (40, 81), 32: (28, 60), 33: (28, 60), 35: (28, 62),
    38: (24, 64), 39: (24, 64), 40: (55, 98), 41: (48, 86), 42: (36, 77), 43: (24, 57), 44: (36, 91), 45: (31, 91), 46: (28, 103), 47: (36, 60), 48: (28, 96), 49: (28, 96),
    52: (43, 84), 53: (43, 84), 54: (43, 84), 56: (52, 84), 57: (36, 70), 58: (26, 55), 59: (52, 84), 60: (36, 77), 61: (36, 82), 66: (44, 76), 68: (58, 91), 69: (52, 81), 70: (34, 74), 71: (50, 91),
    72: (74, 105), 73: (59, 96), 74: (65, 98), 75: (57, 91), 77: (55, 86), 79: (60, 91), 104: (48, 84), 105: (48, 84), 107: (48, 84), 108: (48, 90), 110: (55, 93), 114: (52, 88), 116: (24, 72), 117: (24, 84),
}


def tune_faults(notes, chords, beat=1.0):
    """Notes a listener would hear as wrong: a beat or longer, or on a strong beat, outside the chord and its colours."""
    bad = []
    for n in notes:
        c = chord_at(chords, n.t)
        strong = n.d >= beat or (abs(n.t - round(n.t)) < 1e-6 and n.d >= 0.75 * beat)
        if strong and n.p % 12 not in c.allowed: bad.append((round(n.t, 2), n.p, c.root, c.q))
    return bad


def settle(parts, chords, hold=1.0):
    """Clears semitone rubs of `hold` beats or more: the later part in the list gives way, stepping to the nearest chord note
    that is free, or leaving the note out. parts: lists of notes, most important first; edited in place."""
    done = []
    for notes in parts:
        near = {}
        for n in done:
            for b in range(int(n.t), int(n.t + n.d) + 1): near.setdefault(b, []).append(n)
        keep = []
        for n in notes:
            def rubs(p):
                seen = {id(m): m for b in range(int(n.t), int(n.t + n.d) + 1) for m in near.get(b, ())}
                return any(abs(m.p - p) in (1, 13) and min(m.t + m.d * min(m.gate, 1), n.t + n.d * min(n.gate, 1)) - max(m.t, n.t) >= hold - 1e-6 for m in seen.values())
            if rubs(n.p):
                c = chord_at(chords, n.t)
                here = {m.p for m in notes if m is not n and m.t < n.t + n.d and n.t < m.t + m.d}
                free = [p for off in range(1, 8) for p in (n.p + off, n.p - off) if p % 12 in c.pcs and p not in here and not rubs(p)]
                if not free: continue
                n = replace(n, p=free[0])
            keep.append(n)
        notes[:] = keep
        done += keep


def clashes(parts, total, step=0.25, hold=1.0):
    """Semitones and minor ninths sounding between two parts for `hold` beats or more. Sevenths (11) are fine.
    parts: {name: notes}. Returns [(beat, length, name, pitch, name, pitch)]."""
    found = []
    items = sorted(((n.t, n.t + n.d * min(n.gate, 1), n.p, name) for name, ns in parts.items() for n in ns))
    for i, (a0, a1, p, na) in enumerate(items):
        for b0, b1, q, nb in items[i + 1:]:
            if b0 >= a1: break
            gap = abs(p - q)
            if gap in (1, 13) and na != nb:
                span = min(a1, b1) - max(a0, b0)
                if span >= hold - 1e-6: found.append((round(max(a0, b0), 2), round(span, 2), na, p, nb, q))
    return found
