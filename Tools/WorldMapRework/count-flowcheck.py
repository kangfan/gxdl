# -*- coding: utf-8 -*-
import io

lines = io.open('G:/demos/gxdl/Logs/qa/flow-check.txt', encoding='utf-8', errors='replace').read().splitlines()
starts = [i for i, l in enumerate(lines) if '自动验证启动' in l]
seg = lines[starts[-1]:]
p = sum(1 for l in seg if l.startswith('PASS'))
f = sum(1 for l in seg if l.startswith('FAIL'))
res = [l for l in seg if l.startswith('RESULT')]
print('last run: PASS', p, 'FAIL', f, res)
