#!/usr/bin/env python3
"""Refuses anything in the UI's USS that Unity 6000.5 doesn't support: unknown properties, keywords, units,
pseudo-classes or selectors, undefined variables, missing resources. Exits with the number of problems."""
import os
import re
import sys

root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../..')
resources = os.path.join(root, 'Assets/Resources')

LENGTH = 'width height min-width min-height max-width max-height left right top bottom flex-basis ' \
         'margin margin-left margin-right margin-top margin-bottom padding padding-left padding-right padding-top padding-bottom ' \
         'border-width border-left-width border-right-width border-top-width border-bottom-width ' \
         'border-radius border-top-left-radius border-top-right-radius border-bottom-left-radius border-bottom-right-radius ' \
         'font-size letter-spacing word-spacing -unity-paragraph-spacing -unity-text-outline-width translate background-size'.split()
COLOR = 'color background-color border-color border-left-color border-right-color border-top-color border-bottom-color ' \
        '-unity-background-image-tint-color -unity-text-outline-color'.split()
NUMBER = 'flex-grow flex-shrink opacity scale'.split()
FREE = 'transition-property transition-duration transition-delay text-shadow -unity-text-outline rotate transform-origin'.split()
RESOURCE = 'background-image -unity-font -unity-font-definition'.split()
align = 'flex-start flex-end center stretch auto'.split()
KEYWORDS = {
    'align-items': align, 'align-self': align, 'align-content': align,
    'justify-content': 'flex-start flex-end center space-between space-around space-evenly'.split(),
    'flex-direction': 'row column row-reverse column-reverse'.split(),
    'flex-wrap': 'nowrap wrap wrap-reverse'.split(),
    'position': ['relative', 'absolute'], 'display': ['flex', 'none'], 'visibility': ['visible', 'hidden'],
    'overflow': ['visible', 'hidden'], '-unity-text-generator': ['standard', 'advanced'], 'white-space': ['normal', 'nowrap', 'pre', 'pre-wrap'],
    'text-overflow': ['clip', 'ellipsis'], 'background-repeat': ['repeat', 'no-repeat', 'repeat-x', 'repeat-y'],
    '-unity-font-style': 'normal italic bold bold-and-italic'.split(),
    '-unity-background-scale-mode': 'stretch-to-fill scale-and-crop scale-to-fit'.split(),
    '-unity-text-align': [f'{v}-{h}' for v in ('upper', 'middle', 'lower') for h in ('left', 'center', 'right')],
    'transition-timing-function': 'linear ease ease-in ease-out ease-in-out ease-out-back ease-out-cubic'.split(),
}
PSEUDO = 'hover active focus disabled enabled checked root'.split()
ANIMATABLE = set('translate opacity scale rotate left top width height flex-grow background-color all'.split())


def parse(path):
    text = re.sub(r'/\*.*?\*/', lambda m: '\n' * m.group().count('\n'), open(path).read(), flags=re.S)
    for m in re.finditer(r'([^{}]+)\{([^{}]*)\}', text):
        line = text[:m.start(1)].count('\n') + 1 + m.group(1)[:len(m.group(1)) - len(m.group(1).lstrip())].count('\n')
        selectors = [' '.join(s.split()) for s in m.group(1).split(',')]
        body = [tuple(x.strip() for x in d.split(':', 1)) for d in m.group(2).split(';') if d.strip()]
        yield line, selectors, body


def check(path):
    problems = []
    rules = list(parse(path))
    known = {n for _, _, body in rules for n, *_ in body if n.startswith('--')}
    for line, selectors, body in rules:
        def bad(message): problems.append(f'{os.path.basename(path)}:{line} {selectors[0]}: {message}')
        for s in selectors:
            if re.search(r'[\[\]~+]|::', s): bad(f'selector "{s}" is not USS')
            for p in re.findall(r':([\w-]+)', s):
                if p not in PSEUDO: bad(f'pseudo-class :{p}')
        for d in body:
            if len(d) != 2: bad(f'cannot read "{d[0]}"'); continue
            name, value = d
            for v in re.findall(r'var\((--[\w-]+)\)', value):
                if v not in known: bad(f'undefined {v}')
            if name.startswith('--'): continue
            bare = value.startswith('var(')
            if 'calc(' in value or 'gradient' in value or '!important' in value: bad(f'{name}: {value}')
            elif name in LENGTH:
                for part in value.split():
                    if not bare and not re.fullmatch(r'0|-?\d*\.?\d+(px|%)|auto|none', part): bad(f'{name}: {value}')
            elif name in COLOR:
                if not bare and not re.fullmatch(r'#[0-9A-Fa-f]{6}|rgba?\([\d., ]+\)', value): bad(f'{name}: {value}')
            elif name in NUMBER:
                if not re.fullmatch(r'\d*\.?\d+', value): bad(f'{name}: {value}')
            elif name in RESOURCE:
                m = re.fullmatch(r'resource\("([^"]+)"\)|none', value)
                if not m: bad(f'{name}: {value}')
                elif m.group(1):
                    folder, leaf = os.path.split(os.path.join(resources, m.group(1)))
                    if not any(os.path.splitext(f)[0] == leaf for f in os.listdir(folder)): bad(f'no resource {m.group(1)}')
            elif name in KEYWORDS:
                if value not in KEYWORDS[name]: bad(f'{name}: {value}')
            elif name in FREE:
                if name == 'transition-property' and not set(re.split(r',\s*', value)) <= ANIMATABLE: bad(f'{name}: {value}')
            else: bad(f'property {name}')
    return problems, rules


if __name__ == '__main__':
    found = []
    folder = os.path.join(resources, 'UI')
    for f in sorted(os.listdir(folder)):
        if f.endswith('.uss'): found += check(os.path.join(folder, f))[0]
    print('\n'.join(found) or 'USS is clean')
    sys.exit(min(len(found), 100))
