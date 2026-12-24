#!/usr/bin/env python3
"""Screenshots of the prototype. shoot.py [folder] [name filter]"""
import os
import sys
from playwright.sync_api import sync_playwright

here = os.path.dirname(os.path.abspath(__file__))
page_url = 'file://' + os.path.abspath(os.path.join(here, '../prototype/index.html'))
out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(here, '../screens')
only = sys.argv[2] if len(sys.argv) > 2 else ''
PHONE, LAND, DESK = (390, 844, 2), (844, 390, 2), (1422, 800, 1.35)  # the game shows a 1080p screen at 1.35x
SHOTS = {
    'phone_first_minute': (PHONE, 'day=1'), 'phone_hud': (PHONE, ''), 'phone_frozen_drag': (PHONE, 'frozen=1&drag=4,12'), 'phone_refused': (PHONE, 'frozen=1&drag=6,13'), 'phone_rocks': (PHONE, 'frozen=1&rock=1'),
    'phone_gem': (PHONE, 'tab=gem'), 'phone_gems': (PHONE, 'tab=gems'), 'phone_fuse': (PHONE, 'tab=fuse'), 'phone_fuse_away': (PHONE, 'tab=fuse&seg=One away'), 'phone_fuse_tree': (PHONE, 'tab=fuse&seg=All recipes'),
    'phone_forges': (PHONE, 'tab=forges'), 'phone_foundry': (PHONE, 'tab=forge&id=foundry'), 'phone_architect': (PHONE, 'tab=forge&id=architect'), 'phone_cutter': (PHONE, 'tab=forge&id=gem_cutter'), 'phone_runeforge': (PHONE, 'tab=forge&id=runeforge'), 'phone_research': (PHONE, 'tab=forge&id=research'),
    'phone_goals': (PHONE, 'tab=goals'), 'phone_menu': (PHONE, 'tab=menu'), 'phone_travel': (PHONE, 'tab=travel'), 'phone_collection': (PHONE, 'tab=collection'), 'phone_bestiary': (PHONE, 'tab=bestiary'), 'phone_settings': (PHONE, 'tab=settings'),
    'phone_offline': (PHONE, 'card=offline'), 'phone_daily': (PHONE, 'card=daily'), 'phone_pick': (PHONE, 'card=pick'), 'phone_zone': (PHONE, 'card=zone'), 'phone_defeat': (PHONE, 'card=lost'), 'phone_wipe': (PHONE, 'tab=settings&card=wipe'),
    'landscape_hud': (LAND, ''), 'landscape_gem': (LAND, 'tab=gem'), 'landscape_pick': (LAND, 'card=pick'),
    'desktop_hud': (DESK, ''), 'desktop_gem': (DESK, 'tab=gem'), 'desktop_foundry': (DESK, 'tab=forge&id=foundry'), 'desktop_fuse': (DESK, 'tab=fuse'), 'desktop_daily': (DESK, 'card=daily'),
}
with sync_playwright() as p:
    b = p.chromium.launch()
    for name, ((w, h, k), state) in SHOTS.items():
        if only and only not in name: continue
        pg = b.new_page(viewport={'width': w, 'height': h}, device_scale_factor=k)
        pg.on('pageerror', lambda e, n=name: print('ERROR', n, e))
        pg.goto(page_url + '#' + state)
        pg.evaluate('document.fonts.ready')
        pg.wait_for_timeout(300)
        pg.screenshot(path=os.path.join(out, name + '.jpg'), type='jpeg', quality=84)
        pg.close()
    b.close()
