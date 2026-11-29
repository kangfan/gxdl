# -*- coding: utf-8 -*-
"""只读校验：WorldMapView.prefab 内新静态文案与关键 RectTransform。"""
import io, re, sys

YML = 'G:/demos/gxdl/Assets/Resources/UI/WorldMapView.prefab'
yml = io.open(YML, encoding='utf-8').read()

expect = ['◇ 资源秘境', '◇ 通天古墟', '挑战古墟，问鼎仙途', '古墟']
for t in expect:
    print('TEXT', t, 'count=', yml.count('m_Text: ' + t))

# 找 Chapter N 下各文本节点的 y（RectTransform anchoredPosition）
objs = yml.split('--- ')
comp_name = {}
for o in objs:
    if o.startswith('!u!1 '):
        fid = re.search(r'&(\d+)', o).group(1)
        nm = re.search(r'm_Name: (.+)', o).group(1)
        comp_name[fid] = nm
for o in objs:
    if o.startswith('!u!224 '):
        fid = re.search(r'&(\d+)', o).group(1)
        go = re.search(r'm_GameObject: \{fileID: (\d+)\}', o).group(1)
        nm = comp_name.get(go, '?')
        if nm.startswith('Chapter '):
            ch = nm.split()[1]
            sib = o.split('m_Children:')[1] if 'm_Children:' in o else ''
            ids = re.findall(r'fileID: (\d+)', sib)
            kids = []
            for cid in ids:
                kids.append(comp_name.get(cid, '?'))
            print('CARD', ch, kids)
