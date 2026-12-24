#!/usr/bin/env python3
"""Renders the music: python3 build_music.py [track ...]. Everything in music/ if none is named.
--stems DIR also writes each part on its own; --wav DIR keeps the uncompressed mix for the checks."""
import argparse
import importlib
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Audio', 'Music')


def names():
    return sorted(f[:-3] for f in os.listdir(os.path.join(HERE, 'music')) if f.endswith('.py') and not f.startswith('_'))


def load(name):
    return importlib.import_module('music.' + name).build()


if __name__ == '__main__':
    import numpy as np
    import soundfile as sf
    from lib.track import SR, write_ogg
    p = argparse.ArgumentParser()
    p.add_argument('tracks', nargs='*'); p.add_argument('--stems'); p.add_argument('--wav'); p.add_argument('--quality', type=float, default=4.5)
    a = p.parse_args()
    for name in a.tracks or names():
        track = load(name)
        stems = {} if a.stems else None
        mix = track.render(stems)
        write_ogg(os.path.join(OUT, name + '.ogg'), mix, a.quality, track.loop)
        if a.wav: os.makedirs(a.wav, exist_ok=True); sf.write(os.path.join(a.wav, name + '.wav'), mix, SR, subtype='FLOAT')
        if stems:
            os.makedirs(os.path.join(a.stems, name), exist_ok=True)
            for k, x in stems.items(): sf.write(os.path.join(a.stems, name, k.replace(' ', '_') + '.wav'), x * .06, SR, subtype='PCM_16')
