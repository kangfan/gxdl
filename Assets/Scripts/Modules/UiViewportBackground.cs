using UnityEngine;

namespace Gxdl.Modules
{
    /// <summary>只调整页内背景/遮罩尺寸；资源及生命周期仍属于所在 prefab。</summary>
    [RequireComponent(typeof(RectTransform))]
    [DefaultExecutionOrder(100)]
    public sealed class UiViewportBackground : MonoBehaviour
    {
        readonly Vector3[] corners = new Vector3[4];
        RectTransform rect;

        void LateUpdate()
        {
            if (rect == null) rect = (RectTransform)transform;
            var parent = rect.parent as RectTransform;
            var canvas = GetComponentInParent<Canvas>();
            if (parent == null || canvas == null) return;

            var viewport = (RectTransform)canvas.rootCanvas.transform;
            viewport.GetWorldCorners(corners);
            var min = parent.InverseTransformPoint(corners[0]);
            var max = parent.InverseTransformPoint(corners[2]);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(max.x - min.x, max.y - min.y);
            rect.anchoredPosition = new Vector2((min.x + max.x) * 0.5f, (min.y + max.y) * 0.5f) - parent.rect.center;
        }
    }
}
