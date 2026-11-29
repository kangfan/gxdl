点击特效 — Unity 2022.3.59f1

快速体验：打开 Demo/ClickEffectDemo.unity，运行后点击屏幕。

接入：将 Prefabs/ClickEffect.prefab 拖入场景作为独立根 Canvas，
在 Screen Click Effect 组件上指定 Effect Camera；留空使用 Canvas 相机或 Camera.main。
相机的 Culling Mask 需要包含 UI 层（5）。默认鼠标左键/触摸开始时播放，0.52 秒自动隐藏。

本效果包含普通粒子，使用 Screen Space - Camera；Overlay UI 会盖在相机效果上方。
URP 项目请使用已有 UI 相机并自行配置相机堆叠。Canvas 默认排序 55，参考高度 750。

仅使用新 Input System 的项目：关闭 Auto Play Input，
在现有输入回调中调用 PortableClickEffect.ScreenClickEffect.Play(Vector2 screenPosition)。
使用 asmdef 的业务程序集需添加 PortableClickEffect 引用。

已在独立 Unity 2022.3.59f1 Built-in 工程验证导入、编译、重播、暂停时播放、
自动隐藏，以及正交/透视相机下的粒子屏幕尺寸。
未在目标项目的 URP 相机堆叠、移动设备和其他 Unity 版本上运行。

包含原项目美术素材，使用范围沿用原项目授权。
