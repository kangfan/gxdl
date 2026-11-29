# -*- coding: utf-8 -*-
import io, glob
pat = '请选择登录方式'
for p in glob.glob(r'G:/demos/gxdl/Assets/Scripts/**/*.cs', recursive=True):
    txt = io.open(p, encoding='utf-8', errors='replace').read()
    if pat in txt:
        for i, line in enumerate(txt.splitlines(), 1):
            if pat in line:
                print(p, i, line.strip()[:160])
