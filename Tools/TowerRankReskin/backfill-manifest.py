import json, io
p = 'ResourceCache/tower-rank-20261126/manifest.json'
m = json.load(open(p, encoding='utf-8'))
mapping = {
 'processed/sliced/floor-cleared.png': 'imported 2026-11-26 -> Assets/Resources/Game/Guxu/Expansion/UI/tower-floor-cleared.png',
 'processed/sliced/floor-current.png': 'imported 2026-11-26 -> Assets/Resources/Game/Guxu/Expansion/UI/tower-floor-current.png',
 'processed/sliced/floor-locked.png': 'imported 2026-11-26 -> Assets/Resources/Game/Guxu/Expansion/UI/tower-floor-locked.png',
 'processed/sliced/panel-side-list.png': 'imported 2026-11-26 -> Assets/Resources/Game/Guxu/Expansion/UI/tower-panel-side-list.png',
 'processed/sliced/panel-detail-wide.png': 'imported 2026-11-26 -> Assets/Resources/Game/Guxu/Expansion/UI/tower-panel-detail-wide.png (nine-slice L170/R170/T40/B40, adjusted from art spec 80/40 after on-screen verification: 80 border clipped the scroll curls)',
}
n = 0
for e in m.get('entries', []):
    out = e.get('output')
    if out in mapping:
        e['integration'] = mapping[out]
        n += 1
with io.open(p, 'w', encoding='utf-8') as f:
    json.dump(m, f, ensure_ascii=False, indent=1)
print('updated', n)
