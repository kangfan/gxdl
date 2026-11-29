# -*- coding: utf-8 -*-
# Verify extended odd-chapter slices: sizes, ribbon (dark) bbox, plaque offset.
# Reuse verify-fix-batch.py logic: ribbon = lum<110 & alpha>150 ; plaque = lum>195.
import numpy as np
from PIL import Image
import os, hashlib

d = 'G:/demos/gxdl/ResourceCache/worldmap-fix-20261126/processed/extended'
for n in [1, 3, 5, 7, 9]:
    p = os.path.join(d, 'ch-%d.png' % n)
    im = Image.open(p).convert('RGBA')
    a = np.array(im)
    alpha = a[..., 3]
    lum = (0.299 * a[..., 0] + 0.587 * a[..., 1] + 0.114 * a[..., 2])
    ys, xs = np.where((lum < 110) & (alpha > 150))
    rib = (xs.min(), ys.min(), xs.max(), ys.max()) if len(xs) else None
    # plaque: bright region center-right
    ys2, xs2 = np.where((lum > 195) & (alpha > 150))
    plq = (xs2.min(), ys2.min()) if len(xs2) else None
    h = hashlib.sha256(open(p, 'rb').read()).hexdigest()[:12]
    print('ch-%d size=%dx%d ribbon-bbox=%s plaque-topleft=%s sha=%s' % (n, im.width, im.height, rib, plq, h))
