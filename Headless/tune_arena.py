#!/usr/bin/env python3
"""Measures what every ground, enemy and charm is worth in the Arena and writes ArenaWeightTable.cs. A minute or two on four cores.
Run it after changing how gems or enemies fight:  python3 Headless/tune_arena.py [grounds] [enemies] [charms]   (all three if none is named)"""
import os, re, subprocess, sys
here = os.path.dirname(os.path.abspath(__file__))
table = os.path.join(here, '../Assets/Scripts/Game/Arena/ArenaWeightTable.cs')
kinds = ['grounds', 'enemies', 'charms']
rows = {k: {} for k in kinds}
if os.path.exists(table):
    for kind, name, value in re.findall(r'(\w+)\["(\w+)"\] = ([\d.]+)', open(table).read()): rows[kind][name] = value

def write():
    text = '''namespace GemTD
{
	// Written by Headless/tune_arena.py. Don't edit by hand: the next run would take it back.
	public static partial class ArenaWeights
	{
		static partial void Fill()
		{
'''
    for kind in kinds:
        items = [f'{kind}["{n}"] = {v};' for n, v in rows[kind].items()]
        for i in range(0, len(items), 6): text += '\t\t\t' + ' '.join(items[i:i + 6]) + '\n'
    open(table, 'w').write(text + '\t\t}\n\t}\n}\n')

parts = os.cpu_count() or 1
for kind in [k for k in kinds if k in sys.argv[1:] or len(sys.argv) == 1]:
    write()
    # Built once, with the rows so far in it.
    subprocess.run([os.path.join(here, 'run.sh'), 'ArenaBalanceTest', 'nothing'], check=True, stdout=subprocess.DEVNULL)
    runs = [subprocess.Popen(['dotnet', os.path.join(here, 'out/ArenaBalanceTest/Runner.dll'), 'tune', kind, str(i), str(parts)], stdout=subprocess.PIPE, text=True) for i in range(parts)]
    for run in runs:
        for line in run.communicate()[0].splitlines():
            if line.startswith(kind + ' '): rows[kind][line.split()[1]] = line.split()[2]
        assert run.returncode == 0
    rows[kind] = dict(sorted(rows[kind].items()))
    write()
    print(kind, len(rows[kind]))
