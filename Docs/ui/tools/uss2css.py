"""Turns the game's USS into CSS a browser understands, so the prototype and the dumped C# interface can be
looked at with the very stylesheet Unity will use. Fonts and pictures are inlined."""
import base64
import os
import re

here = os.path.dirname(os.path.abspath(__file__))
resources = os.path.join(here, '../../../Assets/Resources')
FONTS = {'MPlusRounded1c-Medium': 'body', 'MPlusRounded1c-ExtraBold': 'strong', 'Caprasimo-Regular': 'display'}
VERTICAL = {'upper': 'flex-start', 'middle': 'center', 'lower': 'flex-end'}
HORIZONTAL = {'left': 'flex-start', 'center': 'center', 'right': 'flex-end'}


def data(path):
    folder, leaf = os.path.split(os.path.join(resources, path))
    name = next(f for f in os.listdir(folder) if os.path.splitext(f)[0] == leaf and not f.endswith('.meta'))
    kind = {'ttf': 'font/ttf', 'png': 'image/png', 'jpg': 'image/jpeg'}[name.rsplit('.', 1)[1]]
    return f'data:{kind};base64,' + base64.b64encode(open(os.path.join(folder, name), 'rb').read()).decode()


def declaration(m):
    name, value = m.group(1), m.group(2).strip()
    if name == '-unity-font-definition': return f'font-family: {FONTS[os.path.basename(value[10:-2])]};'
    if name == '-unity-text-align':
        v, h = value.split('-')
        return f'text-align: {h}; --v: {VERTICAL[v]}; --h: {HORIZONTAL[h]};'
    if name == '-unity-text-outline-width': return f'-webkit-text-stroke-width: {value}; paint-order: stroke fill;'
    if name == '-unity-text-outline-color': return f'-webkit-text-stroke-color: {value};'
    if name == '-unity-background-scale-mode': return f'background-size: {"cover" if value == "scale-and-crop" else "contain"}; background-repeat: no-repeat; background-position: center;'
    if name == '-unity-background-image-tint-color': return f'color: {value};'
    if name.startswith('-unity'): return ''
    if name == 'background-image' and value.startswith('resource'): return f'background-image: url({data(value[10:-2])});'
    if name in ('white-space',) and value == 'normal': return 'white-space: normal !important;'
    return f'{name}: {value};'


def convert(path):
    text = re.sub(r'/\*.*?\*/', '', open(path).read(), flags=re.S)
    text = re.sub(r'([\w-]+)\s*:\s*([^;{}]+);', declaration, text)
    # The shell's "#app div" would outrank single classes, so every rule goes under #app too.
    text = re.sub(r'(^|\})([^{}]+)\{', lambda m: m.group(1) + ','.join(scope(s.strip()) for s in m.group(2).split(',')) + '{', text)
    fonts = ''.join(f'@font-face{{font-family:{f};src:url({data("UI/Fonts/" + n)})}}' for n, f in FONTS.items())
    return fonts + text


def scope(s):
    if s == ':root': return s
    if s == '.app': return '#app.app'
    if re.match(r'\.(tall|wide|desk|short|calm|snug)\b', s): return '#app' + s
    return f'#app {s}, body > {s}' if s in ('.drag', '.why') else '#app ' + s
