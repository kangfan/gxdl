# -*- coding: utf-8 -*-
import io
import re

meta = io.open('G:/demos/gxdl/Assets/Resources/Game/Guxu/Expansion/UI/dungeon-portal-forge.png.meta', encoding='utf-8').read()
g = re.search(r'guid: (\w+)', meta).group(1)
prefab = io.open('G:/demos/gxdl/Assets/Resources/UI/DungeonsView.prefab', encoding='utf-8').read()
print('portal guid', g, 'refs in prefab:', prefab.count(g))
txt = io.open('G:/demos/gxdl/Logs/qa/generate.txt', encoding='utf-8', errors='replace').read()
print('rebuild null/异常:', txt.count('-> null'), txt.count('异常'))
print(txt.splitlines()[-3:])
