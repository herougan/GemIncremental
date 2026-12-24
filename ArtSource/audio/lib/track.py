"""A piece of music: its parts, how each one is played, and the mix down to one seamless loop."""
import hashlib
import json
import os
import shutil
import struct
import subprocess
import tempfile
from dataclasses import dataclass, field

import numpy as np
import soundfile as sf
from scipy.fft import next_fast_len
from scipy.signal import fftconvolve

from . import dsp, score, synth
from .dsp import SR

SOUNDFONT = os.environ.get('SOUNDFONT', '/usr/share/sounds/sf2/FluidR3_GM.sf2')
# How far each sampled key is from true pitch, in cents, measured by check_tuning.py --learn.
_table = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'tuning.json')
TUNING = json.load(open(_table)) if os.path.exists(_table) else {}
PRE, TAIL = 0.5, 7.0     # seconds rendered before the first beat and after the last, then folded into the loop


@dataclass
class Part:
    name: str
    sound: object                 # GM program number, 'kit' (GM drums), ('kit', program), or the name of a voice in synth.py
    notes: list
    level: float = -6             # loudness relative to the lead line, in LU
    pan: float = 0.0
    width: float = 0.6            # how much of the sampled stereo is kept
    send: float = 0.25            # into the reverb
    low: tuple = None             # (hz, order) cut below
    high: tuple = None            # (hz, order) cut above
    shelves: tuple = ()
    bells: tuple = ()
    echo: tuple = None            # (beats, feedback, mix)
    chorus: tuple = None          # (cycles a second, depth ms, mix)
    swell: tuple = None           # (from, to, beats): expression rising and falling over a phrase
    feel: float = 7               # timing scatter, ms
    late: float = 0               # sits behind the beat, ms
    strum: float = 0              # ms between the notes of a chord, low to high
    duck: tuple = None            # (beats, depth db): breathes with the kick
    role: str = 'harmony'         # tune, harmony, bass, perc or fx: what the checks expect of it
    opts: dict = field(default_factory=dict)


class Track:
    def __init__(self, name, bpm, bars, beats=4.0, seed=1, lufs=-18.0, room='hall', wet=1.0, warp=None, loop=True, tail=None, squeeze=1.8, clear=0.6):
        self.name, self.bpm, self.bars, self.beats = name, bpm, bars, beats
        self.seed, self.lufs, self.room, self.wet, self.warp, self.loop, self.squeeze, self.clear = seed, lufs, room, wet, warp, loop, squeeze, clear
        self.tail = tail if tail is not None else (0 if loop else 3.0)
        self.parts, self.beds, self.chords = [], [], []
        self.key_note = ''

    @property
    def total(self): return self.bars * self.beats

    @property
    def samples(self):
        """A loop is nudged to a length that transforms quickly; the tempo gives way by less than one per cent."""
        n = int(round((self.total * 60 / self.bpm + self.tail) * SR))
        return next_fast_len(n, real=True) if self.loop else n

    @property
    def spb(self): return self.samples / SR / self.total if self.loop else 60 / self.bpm

    def part(self, name, sound, notes, level=-6, **kw):
        self.parts.append(Part(name, sound, sorted(notes, key=lambda n: (n.t, n.p)), level, **kw))

    def bed(self, name, make, level=-20, send=0.1, low=None, high=None):
        """make(samples, rng) returns stereo sound that already joins up end to start."""
        self.beds.append((name, make, level, send, low, high))

    def done(self):
        """Call last: accompaniment steps out of the way of the tune, then of the bass, then of parts added earlier."""
        order = {'tune': 0, 'bass': 1, 'harmony': 2}
        score.settle([p.notes for p in sorted((p for p in self.parts if p.role in order), key=lambda p: order[p.role])], self.chords, 3.0 if self.beats == 12 else 1.0)
        return self

    # ------------------------------------------------------------ performance

    def rng(self, name):
        return np.random.default_rng(int(hashlib.md5(f'{self.name}/{name}/{self.seed}'.encode()).hexdigest()[:8], 16))

    def perform(self, part):
        """Notes as (seconds, seconds held, pitch, velocity), with a player's unevenness."""
        rng = self.rng(part.name)
        out, at, rank = [], None, 0
        for n in part.notes:
            rank = rank + 1 if at is not None and abs(n.t - at) < 1e-6 else 0
            at = n.t
            start = self.warp(n.t) if self.warp else n.t
            end = self.warp(n.t + n.d) if self.warp else n.t + n.d
            jitter = np.clip(rng.normal(0, part.feel), -2.2 * part.feel, 2.2 * part.feel) + part.late + rank * part.strum
            beat = n.t % self.beats
            stress = 3 if beat < 1e-6 else (0 if abs(beat - round(beat)) < 1e-6 else -3)
            v = np.clip(n.v + stress + rng.normal(0, 4), 6, 126)
            out.append([start * self.spb + jitter / 1000, max(.03, (end - start) * n.gate * self.spb), n.p, float(v)])
        out.sort()
        # A repeated note must let go before it is struck again.
        last = {}
        for e in out:
            prev = last.get(e[2])
            if prev and prev[0] + prev[1] > e[0] - .012: prev[1] = max(.02, e[0] - .012 - prev[0])
            last[e[2]] = e
        return out

    def fold(self, x):
        """Lays a render that starts PRE seconds early and rings on past the end over the loop."""
        n = self.samples
        out = np.zeros((n, 2), np.float32)
        pre = int(PRE * SR)
        if self.loop:
            at = -pre
            for i in range(0, len(x), n):
                piece = x[i:i + n]
                k = (at + i) % n
                first = min(len(piece), n - k)
                out[k:k + first] += piece[:first]
                out[:len(piece) - first] += piece[first:]
        else:
            body = x[pre:pre + n]
            out[:len(body)] += body
        return out

    def sampled(self, part):
        kit = part.sound == 'kit' or isinstance(part.sound, tuple)
        ch = 9 if kit else 0
        program = part.sound[1] if isinstance(part.sound, tuple) else 0 if kit else part.sound
        end = self.total * self.spb + self.tail
        events = [(0, 0, bytes([0xB0 | ch, 7, 110])), (0, 0, bytes([0xB0 | ch, 10, 64])), (0, 1, bytes([0xC0 | ch, program]))]
        off = {} if kit else TUNING.get(str(program), {})
        fix = {p: -off[str(p)] for p in sorted({n.p for n in part.notes}) if abs(off.get(str(p), 0)) > 3}
        if fix:
            # MIDI tuning standard: retune single keys of tuning 0, then select it with RPN 3.
            for p, c in fix.items():
                key, part14 = divmod(int(round((p + c / 100) * 16384)), 16384)
                body = bytes([0x7F, 0x7F, 0x08, 0x02, 0, 1, p, key, part14 >> 7, part14 & 127, 0xF7])
                events.append((0, 0, b'\xF0' + _var(len(body)) + body))
            events += [(0, 2, bytes([0xB0 | ch, cc, v])) for cc, v in ((101, 0), (100, 4), (6, 0), (101, 0), (100, 3), (6, 0), (101, 127), (100, 127))]
        if part.swell:
            lo, hi, span = part.swell
            for t in np.arange(-PRE, end + 2, .06):
                w = .5 - .5 * np.cos(2 * np.pi * (t / self.spb) / span)
                events.append((t + PRE, 1, bytes([0xB0 | ch, 11, int(lo + (hi - lo) * w)])))
        for t, d, p, v in self.perform(part):
            t = max(t, -PRE + .01)
            events.append((t + PRE, 3, bytes([0x90 | ch, p, int(v)])))
            events.append((t + PRE + d, 2, bytes([0x80 | ch, p, 0])))
        events.sort(key=lambda e: (e[0], e[1]))
        stop = PRE + end + (TAIL if self.loop else 1)
        track, now = b'\x00\xff\x51\x03' + (1000000).to_bytes(3, 'big'), 0
        for t, _, msg in events:
            tick = int(round(t * 10000)); track += _var(max(0, tick - now)) + msg; now = max(now, tick)
        track += _var(max(0, int(stop * 10000) - now)) + b'\xff\x2f\x00'
        data = b'MThd' + struct.pack('>IHHH', 6, 0, 1, 10000) + b'MTrk' + struct.pack('>I', len(track)) + track
        with tempfile.TemporaryDirectory() as tmp:
            mid, wav = os.path.join(tmp, 'a.mid'), os.path.join(tmp, 'a.wav')
            with open(mid, 'wb') as f: f.write(data)
            subprocess.run(['fluidsynth', '-ni', '-q', '-R', '0', '-C', '0', '-g', '0.8', '-r', str(SR), '-o', 'synth.dynamic-sample-loading=1',
                            '-o', 'synth.polyphony=512', '-T', 'wav', '-O', 'float', '-F', wav, SOUNDFONT, mid], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
            x, sr = sf.read(wav, dtype='float32')
        assert sr == SR
        return x[:int(stop * SR)]

    def synthesised(self, part):
        voice = synth.VOICES[part.sound]
        rng = self.rng(part.name + '/voice')
        stop = PRE + self.total * self.spb + self.tail + TAIL
        out = np.zeros((int(stop * SR), 2), np.float32)
        made = {}
        for i, (t, d, p, v) in enumerate(self.perform(part)):
            key = (p, round(d, 2), int(v / 10), i % 3)
            if key not in made:
                x = voice(440 * 2 ** ((p - 69) / 12), key[1], (key[2] * 10 + 5) / 127, rng, **part.opts).astype(np.float32)
                made[key] = x if x.ndim == 2 else np.stack([x, x], axis=1)
            x = made[key]
            a = max(0, int((t + PRE) * SR))
            x = x[:len(out) - a]
            out[a:a + len(x)] += x
        return out

    # ------------------------------------------------------------ mix

    def render(self, stems=None, log=print):
        n = self.samples
        dry = np.zeros((n, 2), np.float32)
        wet = np.zeros((n, 2), np.float32)
        report = {}
        for part in self.parts:
            if not part.notes: continue
            raw = self.synthesised(part) if isinstance(part.sound, str) and part.sound != 'kit' else self.sampled(part)
            x = self.fold(raw)
            if part.low or part.high or part.shelves or part.bells:
                x = dsp.circular(x, dsp.curve(n, part.low, part.high, part.shelves, part.bells))
            if part.chorus: x = dsp.chorus(x, max(1, round(part.chorus[0] * n / SR)), part.chorus[1], mix=part.chorus[2])
            if part.duck: x = x * self.pump(*part.duck)
            x = dsp.repan(x, part.pan, part.width)
            if part.echo: x = x + dsp.echo(x, part.echo[0] * self.spb, part.echo[1]) * part.echo[2]
            had = dsp.lufs(x)
            x *= dsp.undb(part.level - had)
            report[part.name] = part.level
            if stems is not None: stems[part.name] = x
            dry += x; wet += x * part.send
        for name, make, level, send, lo, hi in self.beds:
            x = make(n, self.rng(name)).astype(np.float32)
            if lo or hi: x = dsp.circular(x, dsp.curve(n, lo, hi))
            x *= dsp.undb(level - dsp.lufs(x))
            if stems is not None: stems[name] = x
            dry += x; wet += x * send
        ir = dsp.impulse(self.room)
        hall = dsp.convolve_circular(wet, ir) if self.loop else fftconvolve(wet, ir, axes=0)[:n].astype(np.float32)
        hall = dsp.circular(hall, dsp.curve(n, low=(160, 1), high=(9000, 1)))
        mix = dry + hall * self.wet
        # Master: clear the rumble, even out the tone, glue, level, catch peaks.
        mix = dsp.circular(mix, dsp.curve(n, low=(32, 2), high=(15500, 2)))
        mix, tone = dsp.balance(mix, self.clear)
        mix *= dsp.undb(-18 - dsp.lufs(mix))
        mix, cut = dsp.compress(mix, thresh=-21, ratio=self.squeeze, loop=self.loop)
        if not self.loop: mix[-int(.4 * SR):] *= np.linspace(1, 0, int(.4 * SR))[:, None] ** 2
        mix *= dsp.undb(self.lufs - dsp.lufs(mix))
        mix = dsp.limit(mix, -1.6)
        if log: log(f'{self.name}: {n / SR:.1f} s, {dsp.lufs(mix):.1f} LUFS, squeeze {cut.mean():.1f} avg {cut.max():.1f} max dB, tone ' + ' '.join(f'{v:+.1f}' for v in tone.values()))
        return mix

    def pump(self, period, depth):
        """Gain that dips on every kick and recovers before the next."""
        t = np.arange(self.samples) / SR / self.spb % period
        dip = np.exp(-t / .22) * np.clip(t / .02, 0, 1) + np.clip(1 - t / .02, 0, 1) * np.exp(-period / .22)
        return dsp.undb(-depth * dip).astype(np.float32)[:, None]


def _var(n):
    out = bytes([n & 127]); n >>= 7
    while n: out = bytes([n & 127 | 128]) + out; n >>= 7
    return out


def _encode(path, x, quality):
    p = subprocess.Popen(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-y', '-f', 'f32le', '-ar', str(SR), '-ac', '2', '-i', '-', '-c:a', 'libvorbis',
                          '-q:a', str(quality), '-map_metadata', '-1', '-fflags', '+bitexact', '-flags:a', '+bitexact', '-serial_offset', '1', path], stdin=subprocess.PIPE)
    p.communicate(np.asarray(x, np.float32).tobytes())
    if p.returncode: raise RuntimeError('ffmpeg failed on ' + path)


def write_ogg(path, x, quality=4.5, loop=True):
    """Ogg Vorbis through ffmpeg; the same input always gives the same bytes. The codec's rounding differs at the two ends of the
    file, which leaves a tiny step where a loop joins, so a few near-identical qualities are tried and the smoothest joint kept. check_audio.py measures what's left against the music round it."""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    if not loop: return _encode(path, x, quality)
    best = None
    trial = os.path.join(tempfile.gettempdir(), f'{os.getpid()}_{os.path.basename(path)}')
    for i in range(10):
        _encode(trial, x, quality + .02 * i)
        with sf.SoundFile(trial) as f:
            head = f.read(8, dtype='float32'); f.seek(len(x) - 8); tail = f.read(8, dtype='float32')
        kink = float(np.max(np.abs(np.diff(np.concatenate([tail, head]), 2, axis=0))[4:10]))
        if best is None or kink < best: best = kink; shutil.copyfile(trial, path)
        if best < .0019: break
    os.remove(trial)
