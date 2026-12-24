#!/usr/bin/env python3
"""Gives every file and folder under Assets/ that lacks one a minimal .meta. The guid is a hash of the
path, so two agents adding the same file agree. Unity fills in importer settings on first open."""
import hashlib, os, sys
root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets')
added = 0
for folder, dirs, files in os.walk(root):
    dirs[:] = [d for d in dirs if not d.startswith('.') and not d.endswith('~')]
    names = [(d, True) for d in dirs] + [(f, False) for f in files if not f.endswith('.meta') and not f.startswith('.')]
    for name, is_dir in names:
        path = os.path.join(folder, name)
        if os.path.exists(path + '.meta'): continue
        rel = os.path.relpath(path, root).replace(os.sep, '/')
        guid = hashlib.md5(('gemtd:' + rel).encode()).hexdigest()
        text = f'fileFormatVersion: 2\nguid: {guid}\n'
        if is_dir: text += 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
        with open(path + '.meta', 'w') as f: f.write(text)
        added += 1
print(f'{added} .meta files added')
