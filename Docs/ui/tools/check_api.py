#!/usr/bin/env python3
"""Checks that every public type and member of Headless/Stubs/UIElements.cs exists in Unity's own source, so
that code which compiles against the stand-in compiles against Unity. By name, not by signature.
    check_api.py <folder of Unity's C# reference source>"""
import os
import re
import sys

root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../..')
ref = sys.argv[1]
unity = ''
for folder in ('Modules/UIElements/Core', 'Runtime/Export', 'Modules/IMGUI', 'Modules/InputLegacy', 'Modules/UIElementsNative'):
    for path, _, files in os.walk(os.path.join(ref, folder)):
        for f in files:
            if f.endswith('.cs'): unity += open(os.path.join(path, f), encoding='utf-8', errors='replace').read()
words = set(re.findall(r'\w+', re.sub(r'//[^\n]*', '', unity)))
public = set(re.findall(r'public[\w\s<>\[\],.?()]*?\b(\w+)\s*(?:<[\w, ]+>)?\s*(?:[({;=]|=>|\n|:|where)', unity)) | set(re.findall(r'\benum\s+(\w+)', unity)) | words & set(re.findall(r'^\s*(\w+)\s*(?:=[^;]*)?,?\s*$', unity, re.M))
stub = open(os.path.join(root, 'Headless/Stubs/UIElements.cs')).read()
stub = stub[stub.index('namespace UnityEngine'):stub.index('namespace Headless')]
own = set(re.findall(r'(?:class|struct|enum|interface|delegate \w+)\s+(\w+)', stub))
members = set(re.findall(r'public (?:static |virtual |override |abstract |readonly |const |event |sealed |partial |implicit |explicit )*[\w<>\[\],.?() ]+?\s(\w+)\s*(?:<\w+>)?\s*(?:[({;=,])', stub))
internal = {'operator', 'Set', 'Capture', 'Focused', 'Now', 'Items', 'Call', 'Due', 'Period', 'Delay', 'Attach', 'Tick', 'E', 'InlineStyle', 'Resolved', 'Scheduler', 'ScheduledItem', 'StyleSheetSet', 'Panel'}
missing = sorted(n for n in (own | members) - internal if n not in public and n not in words)
doubtful = sorted(n for n in (own | members) - internal if n not in public and n in words)
print('not in Unity:', ', '.join(missing) or 'nothing')
print('there, but not plainly public:', ', '.join(doubtful) or 'nothing')
sys.exit(len(missing))
