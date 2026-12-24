#!/usr/bin/env python3
"""Checks that every 2D picture the game asks for is there and right: names, sizes, transparency, file weight.
Exits with 1 if anything is wrong."""
import hashlib
import json
import os
import re
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
RES, GAME = os.path.join(ROOT, 'Assets', 'Resources'), os.path.join(ROOT, 'Assets', 'Scripts', 'Game')
COLOURED = {'gold', 'dust', 'prism'}
bad, good = [], 0


def say(ok, text):
    global good
    if ok: good += 1
    else: bad.append(text)


def read(*p): return open(os.path.join(*p), encoding='utf-8').read()


def strings(call, text):
    """The string arguments of every `call(...)`, one list per call."""
    for m in re.finditer(rf'\b{call}\(', text):
        depth, i, out = 1, m.end(), []
        while depth and i < len(text):
            if text[i] == '"':
                j = i + 1
                while text[j] != '"': j += 2 if text[j] == '\\' else 1
                out.append(text[i + 1:j]); i = j
            depth += (text[i] == '(') - (text[i] == ')'); i += 1
        yield out


def wanted():
    """Icon name -> who asks for it."""
    names = {l.split(' - ')[0].strip(): 'Docs/ui/icons.txt' for l in read(ROOT, 'Docs', 'ui', 'icons.txt').splitlines() if l.strip()}
    quest, journey, award = (read(GAME, 'Meta', f) for f in ('QuestTable.cs', 'JourneyTable.cs', 'AchievementTable.cs'))
    for call, at, text, who in (('Fight', 2, quest, 'quests'), ('Build', 2, quest, 'quests'), ('Wild', 2, quest, 'quests'), ('Step', 3, journey, 'journey'), ('Family', 3, award, 'achievements'), ('One', 4, award, 'achievements')):
        for s in strings(call, text):
            if len(s) > at and re.fullmatch('[a-z_]+', s[at]): names.setdefault(s[at], who)
    for m in re.finditer(r'\(ForgeId\.\w+, "(\w+)"', award): names.setdefault(m[1], 'achievements')
    # an upgrade uses its own id, unless the interface already finds it something by a word in the id (Parts.cs, UiNodes)
    hints = re.findall(r'\("(\w+)", "\w+"\)', read(GAME, 'UI', 'Parts.cs').split('Hints =')[1])
    for folder in (os.path.join(GAME, 'Forges'), os.path.join(ROOT, 'Assets', 'Scripts', 'Player')):
        for f in os.listdir(folder):
            if f.endswith('.cs'):
                for id in re.findall(r'\bId = "([a-z_]+)", Name = "', read(folder, f)):
                    if not any(h in id for h in hints): names.setdefault(id, 'forge upgrades')
    return names


names, seen = wanted(), {}
for n, who in sorted(names.items()):
    p = os.path.join(RES, 'Icons', 'UI', n + '.png'); say(os.path.exists(p), f'icon {n} is missing ({who})')
    if not os.path.exists(p): continue
    im = Image.open(p); a = np.asarray(im); say(im.size == (128, 128) and im.mode == 'RGBA', f'icon {n}: {im.size} {im.mode}, want 128 x 128 RGBA')
    if im.mode != 'RGBA': continue
    al = a[..., 3]; say(max(al[0, 0], al[0, -1], al[-1, 0], al[-1, -1]) == 0, f'icon {n}: corners are not clear'); say(.05 < (al > 100).mean() < .8, f'icon {n}: covers {(al > 100).mean():.0%}'); say(max(al[0].max(), al[-1].max(), al[:, 0].max(), al[:, -1].max()) < 40, f'icon {n}: runs off the edge')
    if n not in COLOURED: say((a[..., :3] == 255).all(), f'icon {n}: not pure white, so tinting will dirty it')
    h = hashlib.md5(a.tobytes()).hexdigest(); say(h not in seen, f'icon {n} is the same picture as {seen.get(h)}'); seen[h] = n
    say(os.path.exists(p + '.meta'), f'icon {n} has no .meta')

zones = [z['id'] for z in json.loads(read(ROOT, 'Docs', 'content', 'enemies.json'))['zones']]
for n in ['title', 'defeat', 'victory', 'daily', 'offline'] + ['zone_' + z for z in zones]:
    for tail, size in (('', (1920, 1080)), ('_p', (1080, 1920))):
        p = os.path.join(RES, 'Splash', n + tail + '.jpg'); say(os.path.exists(p), f'splash {n + tail} is missing')
        if not os.path.exists(p): continue
        im = Image.open(p); kb = os.path.getsize(p) // 1024; say(im.size == size and im.mode == 'RGB', f'splash {n + tail}: {im.size} {im.mode}, want {size}'); say(120 <= kb <= 460, f'splash {n + tail}: {kb} KB'); say(os.path.exists(p + '.meta'), f'splash {n + tail} has no .meta')


def picture(rel, size, clear):
    p = os.path.join(ROOT, 'Assets', rel); say(os.path.exists(p), f'{rel} is missing')
    if not os.path.exists(p): return
    im = Image.open(p); say(size is None or im.size == size, f'{rel}: {im.size}, want {size}'); has = im.mode == 'RGBA' and np.asarray(im)[..., 3].min() == 0; say(has == clear, f'{rel}: should {"" if clear else "not "}have clear parts'); say(max(im.size) <= 2048, f'{rel}: wider than 2048'); say(os.path.exists(p + '.meta'), f'{rel} has no .meta')


picture('Resources/Splash/app_icon.png', (1024, 1024), False); picture('AppIcon/icon_foreground.png', (1024, 1024), True); picture('AppIcon/icon_background.png', (1024, 1024), False); picture('AppIcon/icon_monochrome.png', (1024, 1024), True)
picture('Resources/Logo/logo_wide.png', None, True); picture('Resources/Logo/logo_stacked.png', None, True)
for b in bad: print('FAIL', b)
print(f'{"FAIL" if bad else "PASS"}: {good} checks passed, {len(bad)} failed; {len(names)} icons, {len(zones) + 5} splash pictures in two shapes'); sys.exit(1 if bad else 0)
