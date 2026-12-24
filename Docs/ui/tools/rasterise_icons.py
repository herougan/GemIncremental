#!/usr/bin/env python3
"""Draws the prototype's icons as white-on-clear PNGs (currencies in colour) into a folder: a stopgap or a
starting point for the art agent. rasterise_icons.py <folder> [size]"""
import os
import sys
from playwright.sync_api import sync_playwright

here = os.path.dirname(os.path.abspath(__file__))
out, size = sys.argv[1], int(sys.argv[2]) if len(sys.argv) > 2 else 128
os.makedirs(out, exist_ok=True)
with sync_playwright() as p:
    b = p.chromium.launch()
    page = b.new_page(viewport={'width': size, 'height': size})
    page.set_content(f'<body style="margin:0;color:#fff"><div id="i" style="width:{size}px;height:{size}px"></div>')
    page.add_script_tag(content=open(os.path.join(here, '../prototype/icons.js')).read() + ';window.ICONS=ICONS')
    for name in page.evaluate('Object.keys(ICONS)'):
        page.evaluate('n => { document.getElementById("i").innerHTML = `<svg viewBox="0 0 24 24" width="100%" height="100%">${ICONS[n]}</svg>` }', name)
        page.screenshot(path=os.path.join(out, name + '.png'), omit_background=True)
    b.close()
