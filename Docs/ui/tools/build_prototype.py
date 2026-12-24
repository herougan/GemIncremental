#!/usr/bin/env python3
"""Packs the prototype into one self-contained prototype/index.html: gem.uss as CSS, fonts, pictures, content tables, scripts."""
import json
import os
import uss2css

here = os.path.dirname(os.path.abspath(__file__))
src, content = os.path.join(here, '../prototype'), os.path.join(here, '../../content')
read = lambda *p: open(os.path.join(*p)).read()
enemies = json.loads(read(content, 'enemies.json'))
tables = f"const GEMS={read(content, 'gems.json')};const ENEMIES={json.dumps(enemies['enemies'])};const ZONES={json.dumps(enemies['zones'])};"
script = tables + ''.join(read(src, f) for f in ('icons.js', 'data.js', 'app.js', 'field.js', 'start.js'))
page = f'''<!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover">
<title>Gem Incremental TD interface</title><style>{read(src, 'shell.css')}{uss2css.convert(os.path.join(uss2css.resources, 'UI/gem.uss'))}</style></head>
<body><div id="app"></div><script>{script}</script></body></html>'''
open(os.path.join(src, 'index.html'), 'w').write(page)
print('prototype/index.html', len(page) // 1024, 'KB')
