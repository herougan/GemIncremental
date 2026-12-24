#!/usr/bin/env python3
"""The contact sheets in Docs/art: thumbnails by tier and by element, and a mock board at phone size from the game's camera."""
import os
import numpy as np
from PIL import Image, ImageDraw
from sheet import INFO, ROOT, EL, expand, sheet
SRC, OUT = f'{ROOT}/Assets/Resources/Icons/Gems', f'{ROOT}/Docs/art'


def board(path, cell=60, cols=20, zoom=2):
    """Every model as the game shows it, 60 pixels to a tile: tiers in order, trophies after tier 4."""
    import build, gameview
    ids = sorted(INFO, key=lambda i: (INFO[i]['tier'], INFO[i]['source'] == 'trophy')); rows = -(-len(ids) // cols); im = Image.new('RGB', (cols * cell, rows * cell), '#3d4250')
    for n, i in enumerate(ids):
        b, m, z = build.assemble(i); q = gameview.draw([(b, np.zeros(3)), (m, np.array([0, 0, z]))], cell, 24, 56, ss=3, extent=1.15)
        x, y = n % cols * cell, n // cols * cell; im.paste(('#86a46c', '#b49a70', '#6c7f98', '#8d7a9c')[(n // cols) % 4], (x, y, x + cell, y + cell)); im.paste(q, (x, y), q)
    im.resize((im.width * zoom, im.height * zoom), Image.LANCZOS).save(path, quality=88); print(path)


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    sheet(expand(['tier:1', 'tier:2']), SRC, f'{OUT}/gems_t1_t2.jpg', 5, 210, title='Tiers 1 and 2'); sheet(expand(['tier:3']), SRC, f'{OUT}/gems_t3.jpg', 5, 210, title='Tier 3')
    sheet(expand(['tier:4']), SRC, f'{OUT}/gems_t4.jpg', 5, 210, title='Tier 4'); sheet(expand(['trophy']), SRC, f'{OUT}/gems_trophies.jpg', 4, 250, title='Zone trophies')
    sheet(expand(['tier:5']), SRC, f'{OUT}/gems_t5.jpg', 5, 230, title='Tier 5'); sheet(expand(['tier:6', 'tier:7']), SRC, f'{OUT}/gems_t6_t7.jpg', 5, 256, title='Tiers 6 and 7')
    sheet([i for e in EL for i in expand([f'el:{e}'])], SRC, f'{OUT}/gems_by_element.jpg', 13, 110, small=False, title='By element'); board(f'{OUT}/gems_board.jpg')
