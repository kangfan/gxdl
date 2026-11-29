# -*- coding: utf-8 -*-
"""specs §0.2：编辑器 QA 工具 750x1334 → 720x1280（长屏 750x1624 → 720x1600）。"""
import io

BASE = 'G:/demos/gxdl/Assets/Editor/'


def edit(name, subs, optional=False):
    p = BASE + name
    s = io.open(p, encoding='utf-8').read()
    for a, b in subs:
        if a not in s:
            print('MISS', name, repr(a[:60]))
            continue
        s = s.replace(a, b)
    io.open(p, 'w', encoding='utf-8').write(s)
    print('done', name)


edit('GuxuActionLibraryCheck.cs', [
 ('scaler.referenceResolution=new Vector2(750,1334);', 'scaler.referenceResolution=new Vector2(720,1280);'),
 ('var image=Rect("Approved Landscape",0,0,750,1334)', 'var image=Rect("Approved Landscape",0,0,720,1280)'),
 ('var target=new RenderTexture(750,1334,24);target.Create();captureCamera.targetTexture=target;pixels=new Texture2D(750,1334,TextureFormat.RGB24,false);}',
  'var target=new RenderTexture(720,1280,24);target.Create();captureCamera.targetTexture=target;pixels=new Texture2D(720,1280,TextureFormat.RGB24,false);}'),
 ('pixels.ReadPixels(new Rect(0,0,750,1334),0,0);', 'pixels.ReadPixels(new Rect(0,0,720,1280),0,0);'),
 ('width=750,height=1334,', 'width=720,height=1280,'),
])

edit('GuxuItemIconCheck.cs', [
 ('scaler.referenceResolution=new Vector2(750,1334);', 'scaler.referenceResolution=new Vector2(720,1280);'),
 ('SetSize(750,1334)', 'SetSize(720,1280)'),
])

edit('GuxuIterationCheck.cs', [
 ('SetSize(750,1334)', 'SetSize(720,1280)'),
 ('scaler.referenceResolution=new Vector2(750,1334);', 'scaler.referenceResolution=new Vector2(720,1280);'),
])

edit('GuxuAttackComboCheck.cs', [
 ('var rt=new RenderTexture(750,1334,24);camera.targetTexture=rt;', 'var rt=new RenderTexture(720,1280,24);camera.targetTexture=rt;'),
 ('var pixels=new Texture2D(750,1334,TextureFormat.RGB24,false);', 'var pixels=new Texture2D(720,1280,TextureFormat.RGB24,false);'),
 ('pixels.ReadPixels(new Rect(0,0,750,1334),0,0);', 'pixels.ReadPixels(new Rect(0,0,720,1280),0,0);'),
])

edit('GuxuReskinReworkShot.cs', [
 ('PlayModeWindow.SetCustomRenderingResolution(750u, 1624u, "Assets/TempReworkLong.renderTexture");',
  'PlayModeWindow.SetCustomRenderingResolution(720u, 1600u, "Assets/TempReworkLong.renderTexture");'),
 ('W("INFO 长屏渲染分辨率 750x1624 已设置");', 'W("INFO 长屏渲染分辨率 720x1600 已设置");'),
])
print('qa tools ok')
