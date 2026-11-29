# -*- coding: utf-8 -*-
"""关闭 Unity「生成完成」模态框（user32 找窗 + 投递 Enter / BM_CLICK）。"""
import ctypes
import time

user32 = ctypes.windll.user32
WM_KEYDOWN, WM_KEYUP, BM_CLICK = 0x100, 0x101, 0xF5

dlg = user32.FindWindowW(None, '生成完成')
print('dialog hwnd:', dlg)
if dlg:
    user32.PostMessageW(dlg, WM_KEYDOWN, 0xD, 0)
    time.sleep(0.12)
    user32.PostMessageW(dlg, WM_KEYUP, 0xD, 0)
    time.sleep(0.4)
    still = user32.FindWindowW(None, '生成完成')
    print('after enter still open:', bool(still))
    if still:
        btn = user32.FindWindowExW(dlg, None, 'Button', '确定')
        print('ok button:', btn)
        if btn:
            user32.PostMessageW(btn, BM_CLICK, 0, 0)
            time.sleep(0.4)
        print('after click still open:', bool(user32.FindWindowW(None, '生成完成')))
else:
    print('no dialog found')
