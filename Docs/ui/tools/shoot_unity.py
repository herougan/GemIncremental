#!/usr/bin/env python3
"""Photographs the game's real C# interface. Headless/run.sh UiScreensTest dump <folder> writes its element
trees as HTML; this wraps each in gem.uss (as CSS) and what UI Toolkit's own controls and layout do, and
takes the pictures. It also lists class names used in C# that gem.uss doesn't know.
It leaves each element's
measured rectangle beside the dump, so a second dump and shoot shows what is placed by measuring.
A name.png beside the dump is put behind the interface, where the board would be.
CLEAR=1 leaves the board see-through and saves .png, for laying the interface over a moving picture.
    shoot_unity.py <dump folder> <picture folder> [name,name...] [width height scale]
The computer is the one to look at first; the others are the same interface folded smaller."""
import base64
import json
import os
import re
import subprocess
import sys
import tempfile
import uss2css

here = os.path.dirname(os.path.abspath(__file__))
dump, out = sys.argv[1], sys.argv[2]
only = [n for n in sys.argv[3].split(',') if n] if len(sys.argv) > 3 else []
clear = os.environ.get('CLEAR') == '1'
shape = (int(sys.argv[4]), int(sys.argv[5]), float(sys.argv[6])) if len(sys.argv) > 6 else None
SHARP = {'phone': 2, 'landscape': 2}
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
#app .photo { position: absolute; inset: 0; width: 100%; height: 100%; object-fit: contain; }
''' + uss2css.convert(os.path.join(uss2css.resources, 'UI/gem.uss'))
script = "const COLOURED = ['crystal', 'mile', 'spark', 'starlight'];\n" + open(os.path.join(here, '../prototype/icons.js')).read() + '''
document.querySelectorAll('i[data-image]').forEach(i => { const path = i.dataset.image, n = path.split('/').pop();
  if (!path.startsWith('Icons/UI/')) i.outerHTML = `<img class="photo" style="object-fit:${getComputedStyle(i.parentNode).backgroundSize === 'cover' ? 'cover' : 'contain'}" src="${PICTURES[path]}">`;
  else if (ICONS[n]) i.innerHTML = `<svg viewBox="0 0 24 24">${ICONS[n]}</svg>`;
  else if (PICTURES[path] && COLOURED.includes(n)) i.innerHTML = `<img src="${PICTURES[path]}" style="width:100%;height:100%;display:block">`;
  else if (PICTURES[path]) i.innerHTML = `<b style="display:block;width:100%;height:100%;background:currentColor;-webkit-mask:url(${PICTURES[path]}) center/contain no-repeat"></b>`;
  else (window.lost ??= new Set()).add(n); });
document.querySelectorAll('svg.paint').forEach(s => { if (+s.dataset.w) s.setAttribute('viewBox', `0 0 ${s.dataset.w} ${s.dataset.h}`); });
// Text is centred by -unity-text-align even in a box taller than the line.
document.querySelectorAll('#app div > span').forEach(s => { const c = getComputedStyle(s.parentNode); s.parentNode.style.justifyContent ||= c.getPropertyValue('--v'); s.style.width = c.textAlign === 'start' ? '' : '100%'; });
'''


def pictures(body):
    """The game's own pictures that this screen shows."""
    found = {}
    for path in set(re.findall(r'data-image="([^"]+)"', body)):
        if any(os.path.exists(os.path.join(uss2css.resources, path + end)) for end in ('.png', '.jpg')): found[path] = uss2css.data(path)
    return json.dumps(found)


known = set(re.findall(r'\.([A-Za-z_][\w-]*)', re.sub(r'resource\("[^"]*"\)', '', uss)))
unknown, lost = {}, set()
work, jobs = tempfile.mkdtemp(), []
for f in sorted(x for x in os.listdir(dump) if x.endswith('.html')):
    name = f[:-5]
    body = open(os.path.join(dump, f)).read()
    for classes in re.findall(r'class="([^"]*)"', body):
        for c in classes.split():
            if c not in known and not c.startswith('unity-') and c not in ('paint', 'typed'): unknown.setdefault(c, name)
    if only and name not in only: continue
    sized = os.path.join(dump, name + '.size') # as the game itself chose to lay it out
    w, h = [round(float(v)) for v in open(sized).read().split()] if os.path.exists(sized) else (1600, 900)
    w, h, k = shape or (w, h, SHARP.get(name.split('_')[0], 1.2))
    behind = os.path.abspath(os.path.join(dump, name + '.png'))
    back = f'<style>body {{ background: url("file://{behind}") center/cover !important; }}</style>' if os.path.exists(behind) else ''
    body = body.replace('<div class="app', '<div id="app" class="app', 1)
    page = os.path.join(work, f)
    open(page, 'w').write(f'<!DOCTYPE html><meta charset="utf-8"><style>{css}</style>{back}{'<style>html, body, #app.app { background: none !important; }</style>' if clear else ''}<body>{body}<script>const PICTURES = {pictures(body)};\n{script}</script></body>')
    jobs.append(dict(name=name, clear=clear, page=page, w=w, h=h, k=k, rects=os.path.abspath(os.path.join(dump, name + '.rects')), to=os.path.abspath(os.path.join(out, f'unity_{name}.jpg'))))
SHOOT = '''
const { chromium } = require('playwright'), fs = require('fs');
const jobs = JSON.parse(fs.readFileSync(0)), lost = new Set();
(async () => {
  const browser = await chromium.launch();
  await Promise.all([0, 1, 2].map(async () => {
    for (let job; (job = jobs.shift());) {
      const page = await browser.newPage({ viewport: { width: job.w, height: job.h }, deviceScaleFactor: job.k });
      page.on('pageerror', e => console.log('ERROR', job.name, e.message));
      await page.goto('file://' + job.page);
      await page.evaluate(() => document.fonts.ready.then(() => 1));
      await page.waitForTimeout(120);
      for (const n of await page.evaluate(() => [...(window.lost || [])])) lost.add(n);
      fs.writeFileSync(job.rects, await page.evaluate(() => [...document.querySelectorAll('#app, #app div')].map(e => { const r = e.getBoundingClientRect(); return [r.x, r.y, r.width, r.height].map(v => v.toFixed(1)).join(' '); }).join('\\n')));
      await page.screenshot(job.clear ? { path: job.to.replace('.jpg', '.png'), omitBackground: true } : { path: job.to, type: 'jpeg', quality: 84 });
      await page.close();
    }
  }));
  await browser.close();
  console.log('icons not drawn yet:', [...lost].sort().join(', ') || 'none');
})();
'''
subprocess.run(['node', '-e', SHOOT], input=json.dumps(jobs), text=True, check=True)
print('classes not in gem.uss:', ', '.join(f'{c} ({n})' for c, n in sorted(unknown.items())) or 'none')
