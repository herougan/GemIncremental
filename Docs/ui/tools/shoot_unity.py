#!/usr/bin/env python3
"""Photographs the game's real C# interface. Headless/run.sh UiScreensTest dump <folder> writes its element
trees as HTML; this wraps each in gem.uss (as CSS) and what UI Toolkit's own controls and layout do, and
takes the pictures. It also lists class names used in C# that gem.uss doesn't know.
It leaves each element's
measured rectangle beside the dump, so a second dump and shoot shows what is placed by measuring.
    shoot_unity.py <dump folder> <picture folder> [name filter]"""
import os
import re
import sys
from playwright.sync_api import sync_playwright
import uss2css

here = os.path.dirname(os.path.abspath(__file__))
dump, out = sys.argv[1], sys.argv[2]
only = sys.argv[3] if len(sys.argv) > 3 else ''
SIZES = {'phone': (396, 857, 2), 'landscape': (857, 396, 2), 'desktop': (1422, 800, 1.35)}
uss = open(os.path.join(uss2css.resources, 'UI/gem.uss')).read()
css = '''* { box-sizing: border-box; margin: 0; padding: 0; min-width: 0; min-height: 0; border: 0 solid; }
html, body { height: 100%; overflow: hidden; background: #C98B4B; }
#app div { display: flex; flex-direction: column; flex-shrink: 1; position: relative; }
#app .unity-scroll-view { flex-grow: 1; } #app .unity-scroll-view__content-viewport { flex-grow: 1; flex-shrink: 1; overflow: hidden; }
#app .unity-scroll-view__content-container { flex-shrink: 0; } #app [data-scroll=Horizontal] > .unity-scroll-view__content-viewport { flex-direction: row; }
#app .icon > i, #app .icon > i svg { width: 100%; height: 100%; display: block; } #app svg.paint { position: absolute; inset: 0; width: 100%; height: 100%; overflow: visible; }
#app .slider::before { content: ''; position: absolute; left: 0; right: 0; top: 17px; height: 10px; border-radius: 5px; background: #1D4046; } #app .slider u { position: absolute; top: 8px; width: 28px; height: 28px; margin-left: -14px; border-radius: 14px; background: #FBE6BF; border: 2px solid #9A6431; border-bottom-width: 4px; }
#app .slider u::before { content: ''; position: absolute; right: 24px; top: 7px; width: 600px; height: 10px; background: #3DB56C; } #app .slider { overflow: hidden; border-radius: 5px; }
#app .field-text .typed { display: block; min-height: 40px; padding: 6px 10px; border-radius: 12px; border: 2px solid #9A6431; background: #FFF3D9; }
#app span, #app b { display: inline; }
''' + uss2css.convert(os.path.join(uss2css.resources, 'UI/gem.uss'))
script = open(os.path.join(here, '../prototype/icons.js')).read() + '''
document.querySelectorAll('i[data-image]').forEach(i => { const n = i.dataset.image.split('/').pop(); i.innerHTML = ICONS[n] ? `<svg viewBox="0 0 24 24">${ICONS[n]}</svg>` : ''; if (!ICONS[n]) (window.lost ??= new Set()).add(n); });
document.querySelectorAll('svg.paint').forEach(s => { if (+s.dataset.w) s.setAttribute('viewBox', `0 0 ${s.dataset.w} ${s.dataset.h}`); });
// Text is centred by -unity-text-align even in a box taller than the line.
document.querySelectorAll('#app div > span').forEach(s => { const c = getComputedStyle(s.parentNode); s.parentNode.style.justifyContent ||= c.getPropertyValue('--v'); s.style.width = c.textAlign === 'start' ? '' : '100%'; });
'''
known = set(re.findall(r'\.([A-Za-z_][\w-]*)', re.sub(r'resource\("[^"]*"\)', '', uss)))
unknown, lost = {}, set()
with sync_playwright() as p:
    b = p.chromium.launch()
    for f in sorted(x for x in os.listdir(dump) if x.endswith('.html')):
        name = f[:-5]
        body = open(os.path.join(dump, f)).read()
        for classes in re.findall(r'class="([^"]*)"', body):
            for c in classes.split():
                if c not in known and not c.startswith('unity-') and c != 'paint' and c != 'typed': unknown.setdefault(c, name)
        if only and only not in name: continue
        w, h, k = SIZES[name.split('_')[0]]
        body = body.replace('<div class="app', '<div id="app" class="app', 1)
        page = b.new_page(viewport={'width': w, 'height': h}, device_scale_factor=k)
        page.on('pageerror', lambda e, n=name: print('ERROR', n, e))
        page.set_content(f'<!DOCTYPE html><meta charset="utf-8"><style>{css}</style><body>{body}<script>{script}</script></body>')
        page.evaluate('document.fonts.ready')
        page.wait_for_timeout(120)
        lost |= set(page.evaluate('[...(window.lost || [])]'))
        rects = page.evaluate('''[...document.querySelectorAll('#app, #app div')].map(e => { const r = e.getBoundingClientRect(); return [r.x, r.y, r.width, r.height].map(v => v.toFixed(1)).join(' '); }).join('\\n')''')
        open(os.path.join(dump, name + '.rects'), 'w').write(rects)
        page.screenshot(path=os.path.join(out, f'unity_{name}.jpg'), type='jpeg', quality=84)
        page.close()
    b.close()
print('classes not in gem.uss:', ', '.join(f'{c} ({n})' for c, n in sorted(unknown.items())) or 'none')
print('icons not drawn yet:', ', '.join(sorted(lost)) or 'none')
