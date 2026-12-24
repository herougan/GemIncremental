#!/usr/bin/env python3
"""Compiles every pass of Assets/Resources/Shaders/*.shader to SPIR-V, outside Unity: with each keyword on its own and
all together, or with --all in every combination (several minutes).

  check_shaders.py <folder with com.unity.render-pipelines.core and .universal> [--all] [--keep DIR] [--only NAME]

Needs glslangValidator and spirv-val (apt: glslang-tools spirv-tools). It reads the real URP includes, so it catches
wrong function names, types and missing includes. It doesn't stand in for Unity's own compilers (HLSLcc, Metal), and
it can't tell whether the SRP Batcher accepts a shader beyond the UnityPerMaterial check below."""
import argparse, itertools, os, re, subprocess, sys, tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
SHADERS = os.path.normpath(os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Shaders'))
# The one include that isn't in the graphics repository: URP's per-project config package, with its default values.
CONFIG = '''#ifndef SHADERCONFIG_CS_HLSL
#define SHADERCONFIG_CS_HLSL
#define MAX_VISIBLE_LIGHT_COUNT_LOW_END_MOBILE (16)
#define MAX_VISIBLE_LIGHT_COUNT_MOBILE (32)
#define MAX_VISIBLE_LIGHT_COUNT_DESKTOP (256)
#define USE_DYNAMIC_BRANCH_FOG_KEYWORD (0)
#endif
'''
FOG = ['', 'FOG_LINEAR', 'FOG_EXP', 'FOG_EXP2']


def drop_half_overloads(text):
    """A half3 overload beside a float3 one is a redefinition to glslang: keep the first of each."""
    seen = set()

    def once(match):
        types = re.sub(r'half|real|min16float', 'float', match.group(3))
        types = tuple(re.sub(r'\s+\w+\s*(=.*)?$', '', p.strip()) for p in types.split(','))
        if (match.group(2), types) in seen or 'StructuredBuffer' in types[0]: return ''  # and it resolves buffer overloads to themselves
        seen.add((match.group(2), types))
        return match.group(0)

    # Function definitions at the left margin, which is how the packages write them.
    return re.sub(r'^((?:half|float|real)\dx?\d?|half|float|real|bool|uint|int|void) (\w+)\(([^()]*)\)\s*\n\{\n.*?^\}', once, text, flags=re.S | re.M)


def copy_includes(source, target):
    """glslang trips over an included file with no newline at its end, so it gets copies that have one. To it min16float
    is just float, so the macros that write both overloads lose theirs."""
    for folder, _, files in os.walk(source):
        for name in files:
            if not name.endswith('.hlsl'): continue
            out = os.path.join(target, os.path.relpath(folder, source), name)
            os.makedirs(os.path.dirname(out), exist_ok=True)
            with open(os.path.join(folder, name), encoding='utf-8-sig') as f: text = f.read() + '\n'
            # `defined` coming out of a macro is allowed in HLSL and not in glslang.
            text = text.replace('#define HALF_IS_FLOAT (!defined(UNITY_DEVICE_SUPPORTS_NATIVE_16BIT))', '#define HALF_IS_FLOAT 1')
            if name == 'Macros.hlsl':
                half = r'(?:min16float\d?|void *FunctionName\(inout min16float\d?) [^\n]*'
                text = re.sub(r'\n *' + half + r'\\(?=\n)', '', text)      # a line inside the macro
                text = re.sub(r' *\\\n *' + half + r'(?=\n)', '', text)    # its last line
            with open(out, 'w') as g: g.write(drop_half_overloads(text))


def passes(text):
    """(pass name, shared code, pass code) for each HLSLPROGRAM."""
    shared = '\n'.join(re.findall(r'HLSLINCLUDE(.*?)ENDHLSL', text, re.S))
    for block in re.finditer(r'Pass\s*\{(.*?)ENDHLSL', text, re.S):
        body = block.group(1)
        yield re.search(r'Name\s+"(\w+)"', body).group(1), shared, body[body.index('HLSLPROGRAM') + 11:]


def keyword_sets(code, every):
    """All combinations, or just: none, each keyword on its own, and the last of every group together."""
    groups = []
    for kind, words in re.findall(r'#pragma\s+(multi_compile\w*|shader_feature\w*)\s+(.*)', code):
        groups.append(['' if w == '_' else w for w in words.split('//')[0].split()])
    if 'ShaderLibrary/Fog.hlsl' in code: groups.append(FOG)
    if every: return [[k for k in combo if k] for combo in itertools.product(*groups)]
    return [[]] + [[k] for group in groups for k in group if k] + ([[group[-1] for group in groups]] if len(groups) > 1 else [])


def source(shared, code, keywords, api):
    fog = 'ShaderLibrary/Fog.hlsl' in code
    head = [f'#define SHADER_API_{api} 1', '#define SHADER_API_MOBILE 1', '#define UNITY_VERSION 60000506', '#define SHADER_TARGET 35',
            '#define PREFER_HALF 0']  # to glslang min16float is float, so the include's separate overloads would clash
    head += [f'#define {k} 1' for k in keywords]
    if fog:
        for f in FOG[1:]:
            head.append(f'#define {f}_KEYWORD_DECLARED 1')
            if f not in keywords: head.append(f'#define {f} 0')
    code = re.sub(r'#include_with_pragmas.*Fog\.hlsl"', '', code).replace('#include_with_pragmas', '#include')
    return '\n'.join(head) + '\n' + re.sub(r'#pragma.*', '', shared + code)


def main():
    args = argparse.ArgumentParser()
    args.add_argument('packages')
    args.add_argument('--keep'); args.add_argument('--only'); args.add_argument('--all', action='store_true')
    args = args.parse_args()
    work = args.keep or tempfile.mkdtemp()
    root = os.path.join(work, 'include', 'Packages')
    os.makedirs(os.path.join(root, 'com.unity.render-pipelines.universal-config', 'Runtime'), exist_ok=True)
    for name in ('core', 'universal'):
        copy_includes(os.path.join(args.packages, f'com.unity.render-pipelines.{name}'), os.path.join(root, f'com.unity.render-pipelines.{name}'))
    with open(os.path.join(root, 'com.unity.render-pipelines.universal-config', 'Runtime', 'ShaderConfig.cs.hlsl'), 'w') as f: f.write(CONFIG)

    bad = 0
    for file in sorted(os.listdir(SHADERS)):
        if not file.endswith('.shader') or (args.only and args.only not in file): continue
        text = open(os.path.join(SHADERS, file)).read()
        if text.count('{') != text.count('}'): print(f'FAIL {file}: braces do not match'); bad += 1
        declared = set(re.findall(r'^\s*(?:\[[^\]]*\]\s*)*(_\w+)\s*\("', text, re.M))
        block = re.search(r'CBUFFER_START\(UnityPerMaterial\)(.*?)CBUFFER_END', text, re.S)
        inside = set(re.findall(r'(_\w+)\s*;', block.group(1))) if block else set()
        states = {p for p in declared if re.search(r'\[' + p + r'\]', text)}
        if declared - inside - states or inside - declared:
            print(f'FAIL {file}: properties and UnityPerMaterial differ: {declared ^ inside}'); bad += 1
        for name, shared, code in passes(text):
            count, errors = 0, {}
            for api in ('VULKAN', 'GLES3'):
                for keywords in keyword_sets(code, args.all):
                    path = os.path.join(work, f'{file[:-7]}.{name}.{api}.{"+".join(keywords) or "plain"}.hlsl')
                    with open(path, 'w') as f: f.write(source(shared, code, keywords, api))
                    for stage, kind in (('vertex', 'vert'), ('fragment', 'frag')):
                        entry = re.search(rf'#pragma\s+{stage}\s+(\w+)', code).group(1)
                        spv = path[:-5] + f'.{kind}.spv'
                        run = subprocess.run(['glslangValidator', '-D', '-V', '--target-env', 'vulkan1.1', '-S', kind, '-e', entry, '--auto-map-bindings', '--auto-map-locations',
                                              f'-DSHADER_STAGE_{stage.upper()}=1', f'-I{os.path.join(work, "include")}', f'-I{SHADERS}', path, '-o', spv], capture_output=True, text=True)
                        if run.returncode == 0: run = subprocess.run(['spirv-val', '--target-env', 'vulkan1.1', spv], capture_output=True, text=True)
                        if run.returncode: errors[(api, kind, ' '.join(keywords))] = run.stdout + run.stderr
                    count += 1
            print(f'{"FAIL" if errors else "PASS"} {file} {name}: {count} variants')
            for key, log in list(errors.items())[:1]: print('  ', key, '\n     '.join(dict.fromkeys(l.replace(work, '') for l in log.splitlines() if re.search('error|invalid|must|:', l, re.I))))
            bad += bool(errors)
    return bad


sys.exit(main())
