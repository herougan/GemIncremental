#!/usr/bin/env python3
"""Draws the two tiling textures the UI uses: faint wood grain and felt nap. Both are ink with alpha, so
the colour underneath still comes from gem.uss. Seamless, power of two."""
import os
import numpy as np
from PIL import Image

out = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/Resources/UI')
rng = np.random.default_rng(7)


def noise(w, h, fx, fy, n):
    """Sum of whole-period waves, so it tiles."""
    x, y = np.meshgrid(np.arange(w) / w, np.arange(h) / h)
    a = np.zeros((h, w))
    for _ in range(n):
        kx, ky = rng.integers(-fx, fx + 1), rng.integers(-fy, fy + 1)
        a += np.sin(2 * np.pi * (kx * x + ky * y) + rng.uniform(0, 7)) / (1 + abs(kx) / 2 + abs(ky) / 6)
    return a / np.abs(a).max()


def save(name, rgb, alpha):
    img = np.zeros(alpha.shape + (4,), np.uint8)
    img[..., :3] = rgb
    img[..., 3] = np.clip(alpha, 0, 255).astype(np.uint8)
    Image.fromarray(img).save(os.path.join(out, name))


w, h = 512, 256
y = np.arange(h)[:, None] / h
warp = noise(w, h, 2, 3, 14)
rings = np.sin(2 * np.pi * (9 * y + 0.55 * warp))
fine = np.sin(2 * np.pi * (41 * y + 1.6 * warp + 0.3 * noise(w, h, 3, 9, 20)))
lines = np.clip(rings, 0, 1) ** 6 * 17 + np.clip(fine, 0, 1) ** 3 * 7
save('grain.png', (120, 66, 28), lines)
nap = rng.normal(0, 1, (128, 128))
nap = nap + np.roll(nap, 1, 0) + np.roll(nap, 1, 1)
save('felt.png', (0, 0, 0), np.clip(nap, 0, 3) * 13)
