#!/usr/bin/env python3
"""Measures the finished files, since a machine can't listen: python3 check_audio.py [--music] [--sfx] [--plots DIR] [names ...]
Loudness, true peak, clipping, silence, the loop seam, length and size for music; length, level, clicks, dullness and variety for effects."""
import argparse
import glob
import os
import sys

import numpy as np
import soundfile as sf
from scipy import signal

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from lib import dsp   # noqa: E402
from lib.dsp import SR   # noqa: E402

ROOT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Audio')
STINGS = {'victory', 'defeat', 'zone_unlock'}
WANT = ['menu', 'boss', *STINGS] + ['zone_' + z for z in 'forest orchard desert hive ocean marble ice haunted security techno false_beings hell'.split()]


def longest_quiet(x, floor=-50):
    """Longest stretch, in seconds, where a 50 ms window stays under `floor` dB."""
    m = np.mean(x, axis=1) if x.ndim == 2 else x
    w = int(.05 * SR); k = len(m) // w
    level = 10 * np.log10(np.mean(m[:k * w].reshape(k, w) ** 2, axis=1) + 1e-12)
    best = run = 0
    for q in level < floor: run = run + 1 if q else 0; best = max(best, run)
    return best * .05


def flux(x):
    """How much the spectrum changes from one 12 ms step to the next."""
    m = x.mean(axis=1)
    _, _, s = signal.stft(m, SR, nperseg=1024, noverlap=512, boundary=None, padded=False)
    a = np.log1p(200 * np.abs(s))
    return np.sqrt(np.mean(np.diff(a, axis=1) ** 2, axis=0))


def seam(x):
    """Joins the end to the start and asks whether the joint stands out from the rest of the piece.
    Returns (step at the joint against the usual biggest step, the spectral change there against the biggest anywhere in the piece, how many dB the music masks any click there by)."""
    n = len(x); half = 2 * SR
    joint = np.concatenate([x[-half:], x[:half]])
    step = np.max(np.abs(joint[half] - joint[half - 1])) / (np.percentile(np.abs(np.diff(x, axis=0)), 99.9) + 1e-9)
    everywhere = flux(x)
    f = flux(joint); at = half // 512
    here = np.max(f[at - 2:at + 2])
    # A step of height s spreads s^2 / (2 pi^2) * (1/2000 - 1/10000) of energy between 2 and 10 kHz. Set that against what the
    # music itself puts there in the 5 ms an ear lumps together: 10 dB under is masked, and so is
    # anything 10 dB under -66 dBFS, which is as good as silence beside music at -18.
    height = np.abs(np.diff(joint, 2, axis=0)).max(axis=1)[half - 3:half + 2].max()
    top = signal.sosfiltfilt(signal.butter(4, [2000, 10000], 'band', fs=SR, output='sos'), joint, axis=0)
    around = np.concatenate([top[half - 2200:half - 130], top[half + 130:half + 2200]])
    click = height ** 2 / (2 * np.pi ** 2) * (1 / 2000 - 1 / 10000)
    return step, float(here / everywhere.max()), float(10 * np.log10(max(np.mean(around ** 2), 10 ** -6.6) * .005 / (click + 1e-20)))


def bands(x):
    m = x.mean(axis=1) if x.ndim == 2 else x
    f, p = signal.welch(m, SR, nperseg=8192)
    tot = p.sum()
    return [float(10 * np.log10(p[(f >= a) & (f < b)].sum() / tot + 1e-9)) for a, b in ((20, 120), (120, 500), (500, 2000), (2000, 6000), (6000, 16000))]


def music(names, plots):
    bad, total = [], 0
    print(f'{"track":18} {"sec":>6} {"LUFS":>6} {"peak":>6} {"LRA":>4} {"quiet":>5} {"width":>5} {"seam step/flux/masking":>24} {"kbps":>5}   low  lomid mid  himid high (dB of total)')
    for name in names or sorted(WANT):
        path = os.path.join(ROOT, 'Music', name + '.ogg')
        if not os.path.exists(path): bad.append(f'{name}: missing'); continue
        x, sr = sf.read(path, dtype='float32')
        size = os.path.getsize(path); total += size
        sec, loud, peak = len(x) / sr, dsp.lufs(x), dsp.true_peak(x)
        quiet = longest_quiet(x); lra = dsp.loudness_range(x)
        side = np.sqrt(np.mean((x[:, 0] - x[:, 1]) ** 2) / np.mean((x[:, 0] + x[:, 1]) ** 2))
        corr = np.corrcoef(x[:, 0], x[:, 1])[0, 1]
        st, fx, cr = seam(x) if name not in STINGS else (0, 0, 99)
        b = bands(x)
        print(f'{name:18} {sec:6.1f} {loud:6.1f} {peak:6.1f} {lra:4.1f} {quiet:5.2f} {side:5.2f} {st:10.2f} {fx:6.2f} {cr:6.1f} {size * 8 / sec / 1000:5.0f}   ' + ' '.join(f'{v:5.0f}' for v in b))
        def need(ok, what): ok or bad.append(f'{name}: {what}')
        need(sr == SR and x.shape[1] == 2, 'should be 44.1 kHz stereo')
        need(peak < -1, f'true peak {peak:.1f}')
        need(np.abs(x).max() < .99, 'clipped')
        need(abs(x.mean()) < 1e-3, 'offset from zero')
        need(corr > 0, f'left and right cancel in mono ({corr:.2f})')
        if name in STINGS:
            need(4 <= sec <= 12, f'{sec:.1f} s long'); need(-19 < loud < -14, f'loudness {loud:.1f}'); need(np.abs(x[-50:]).max() < .003, 'cut off at the end')
        else:
            need(90 <= sec <= 150, f'{sec:.1f} s long'); need(abs(loud + (16.5 if name == 'boss' else 18)) < .6, f'loudness {loud:.1f}')
            need(quiet < 1.0, f'{quiet:.1f} s of silence'); need(st < 2, f'jump at the loop point, {st:.1f}'); need(fx < 1, f'loop point stands out in the spectrum ({fx:.2f})'); need(cr > 10, f'click at the loop point only {cr:.0f} dB under the music')
            need(lra < 12, f'too wide a loudness range, {lra:.1f}'); need(b[4] > -50, 'no air on top'); need(b[4] < -12, 'harsh on top'); need(b[0] < -1.5, 'boomy')
        if plots: picture(name, x, plots)
    print(f'music {total / 1e6:.1f} MB')
    if not names and total > 30e6: bad.append(f'music is {total / 1e6:.0f} MB')
    return bad


def picture(name, x, folder):
    import matplotlib
    matplotlib.use('Agg')
    import matplotlib.pyplot as plt
    m = x.mean(axis=1); sec = len(m) / SR
    fig, ax = plt.subplots(3, 1, figsize=(18, 10), gridspec_kw=dict(height_ratios=(5, 1.4, 1.6)))
    f, t, s = signal.stft(m, SR, nperseg=4096, noverlap=4096 - max(512, len(m) // 1800))
    ax[0].pcolormesh(t, f[4:], 20 * np.log10(np.abs(s[4:]) + 1e-6), vmin=-95, vmax=-25, cmap='magma', shading='auto')
    ax[0].set_yscale('log'); ax[0].set_ylim(40, 16000); ax[0].set_title(f'{name}: spectrum'); ax[0].set_xlim(0, sec)
    p = dsp.blocks(x, .4, .1); ax[1].plot(np.arange(len(p)) * .1 + .2, -0.691 + 10 * np.log10(p + 1e-12)); ax[1].set_xlim(0, sec); ax[1].set_ylim(-40, -8); ax[1].grid(alpha=.3); ax[1].set_ylabel('LUFS, 400 ms')
    j = np.concatenate([m[-int(.05 * SR):], m[:int(.05 * SR)]]); ax[2].plot((np.arange(len(j)) - len(j) // 2) / SR * 1000, j, lw=.8); ax[2].axvline(0, color='r', lw=.5); ax[2].set_ylabel('loop joint, ms'); ax[2].grid(alpha=.3)
    fig.tight_layout(); os.makedirs(folder, exist_ok=True); fig.savefig(os.path.join(folder, name + '.png'), dpi=60); plt.close(fig)


OFTEN = ('shot_', 'hit_', 'death_')


def sfx(names, plots):
    from build_sfx import SOUNDS, TAKES
    bad, rows, total = [], [], 0
    for name, (_, takes) in SOUNDS.items():
        if names and not any(name.startswith(n) for n in names): continue
        got = []
        for file in ([f'{name}_{k + 1}' for k in range(takes)] if takes > 1 else [name]):
            path = os.path.join(ROOT, 'Sfx', file + '.wav')
            if not os.path.exists(path): bad.append(f'{file}: missing'); continue
            x, sr = sf.read(path); total += os.path.getsize(path); info = sf.info(path)
            f, p = signal.welch(np.concatenate([x, np.zeros(2048)]), sr, nperseg=2048)
            centre = float((f * p).sum() / p.sum()); sec = len(x) / sr
            peak = dsp.true_peak(x); loud = -0.691 + 10 * np.log10(dsp.blocks(np.concatenate([x, np.zeros(max(0, int(.4 * SR) - len(x)))])).max())
            first = np.flatnonzero(np.abs(x) > .02)[0] / sr
            got.append(x); rows.append((file, x, sec, centre, loud))
            def need(ok, what): ok or bad.append(f'{file}: {what}')
            need(sr == SR and x.ndim == 1 and info.subtype == 'PCM_16', 'should be 16-bit mono 44.1 kHz')
            need(-4 < peak < -2.5, f'peak {peak:.1f}'); need(abs(x.mean()) < .01, 'offset from zero')
            need(abs(x[0]) < .01 and abs(x[-1]) < .01, 'starts or ends on a step'); need(first < .03 or name in ('fuse_big', 'fuse_grand', 'open', 'close', 'boss_arrive', 'shot_dark', 'gem_store', 'daily_gem', 'rock_remove', 'fuse_small', 'freeze_on', 'freeze_off'), f'{first * 1000:.0f} ms before it is heard')
            if name.startswith(OFTEN):
                need(sec <= (.45 if name.startswith('death_') else .28), f'{sec:.2f} s is long for something this frequent')
                need(centre < 3600, f'too bright, centred on {centre:.0f} Hz')
            elif name in ('tap', 'toggle', 'buy'): need(sec < .35, f'{sec:.2f} s')
            else: need(sec < 4, f'{sec:.2f} s')
        if name.startswith(OFTEN) and len(got) != TAKES: bad.append(f'{name}: {len(got)} takes')
        for a in range(len(got)):
            for b in range(a):
                k = min(len(got[a]), len(got[b]))
                same = abs(np.corrcoef(got[a][:k], got[b][:k])[0, 1])
                if same > .97: bad.append(f'{name}: takes {b + 1} and {a + 1} sound the same ({same:.2f})')
    print(f'{len(rows)} effects, {total / 1e6:.1f} MB')
    for group in ('shot_', 'hit_', 'death_'):
        g = [r for r in rows if r[0].startswith(group)]
        if g: print(f'  {group:7} {min(r[2] for r in g):.2f}-{max(r[2] for r in g):.2f} s, centred {min(r[3] for r in g):.0f}-{max(r[3] for r in g):.0f} Hz, loudest moment {min(r[4] for r in g):.0f} to {max(r[4] for r in g):.0f} LUFS')
    if plots: sheets(rows, plots)
    return bad


def sheets(rows, folder):
    import matplotlib
    matplotlib.use('Agg')
    import matplotlib.pyplot as plt
    os.makedirs(folder, exist_ok=True)
    rows = [r for r in rows if not r[0].endswith(('_2', '_3'))]
    for page in range(0, len(rows), 40):
        fig, axes = plt.subplots(5, 8, figsize=(22, 13))
        for ax, (name, x, sec, centre, loud) in zip(axes.flat, rows[page:page + 40]):
            pad = np.concatenate([np.zeros(300), x, np.zeros(1200)])
            f, t, s = signal.stft(pad, SR, nperseg=512, noverlap=448)
            ax.pcolormesh(t * 1000, f[1:], 20 * np.log10(np.abs(s[1:]) + 1e-6), vmin=-90, vmax=-15, cmap='magma', shading='auto'); ax.set_yscale('log'); ax.set_ylim(60, 16000)
            ax.set_title(f'{name}  {centre:.0f} Hz {loud:.0f}', fontsize=9); ax.tick_params(labelsize=6)
        for ax in axes.flat[len(rows[page:page + 40]):]: ax.axis('off')
        fig.tight_layout(); fig.savefig(os.path.join(folder, f'sfx_{page // 40 + 1}.png'), dpi=62); plt.close(fig)


if __name__ == '__main__':
    p = argparse.ArgumentParser(); p.add_argument('names', nargs='*'); p.add_argument('--music', action='store_true'); p.add_argument('--sfx', action='store_true'); p.add_argument('--plots')
    a = p.parse_args(); both = a.music == a.sfx
    faults = (music(a.names, a.plots) if a.music or both else []) + (sfx(a.names, a.plots) if a.sfx or both else [])
    for f in faults: print('   !', f)
    print(f'{"FAIL" if faults else "PASS"} audio check, {len(faults)} faults')
    sys.exit(1 if faults else 0)
