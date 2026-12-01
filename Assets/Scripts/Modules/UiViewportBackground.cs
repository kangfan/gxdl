using UnityEngine;

namespace Gxdl.Modules
{
    /// <summary>只调整页内背景/遮罩尺寸；资源及生命周期仍属于所在 prefab。</summary>
    [RequireComponent(typeof(RectTransform))]
    [DefaultExecutionOrder(100)]
    public sealed class UiViewportBackground : MonoBehaviour
    {
        [SerializeField] float coverAspect;
        [SerializeField] float bottomGradientTop = -1f;
        readonly Vector3[] corners = new Vector3[4];
        RectTransform rect;

        public void ConfigureCoverAspect(float widthToHeight) => coverAspect = widthToHeight;

        public void ConfigureBottomGradient(float distanceFromTop) => bottomGradientTop = distanceFromTop;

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
            if (bottomGradientTop >= 0f)
            {
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1f);
                rect.sizeDelta = new Vector2(max.x - min.x, Mathf.Max(0f, parent.rect.yMax - bottomGradientTop - min.y));
                rect.anchoredPosition = new Vector2((min.x + max.x) * .5f - parent.rect.center.x, -bottomGradientTop);
                return;
            }
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            var size = (Vector2)(max - min);
            if (coverAspect > 0f)
            {
                var height = Mathf.Max(size.y, size.x / coverAspect);
                size = new Vector2(height * coverAspect, height);
            }
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2((min.x + max.x) * 0.5f, (min.y + max.y) * 0.5f) - parent.rect.center;
        }
    }
}
