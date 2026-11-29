# -*- coding: utf-8 -*-
from PIL import Image

im = Image.open('G:/demos/gxdl/Art/寻虚/效果图.png')
im.crop((0, 280, 900, 700)).save('G:/demos/gxdl/Logs/qa/tmp-effect-header-zoom.png')
print('ok')
