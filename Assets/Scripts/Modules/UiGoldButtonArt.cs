using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.Modules
{
    // Keep the ornate end caps at the same aspect as the button height; only the middle stretches.
    [ExecuteAlways, RequireComponent(typeof(Image))]
    public sealed class UiGoldButtonArt : MonoBehaviour
    {
        void OnEnable() => Fit();
        void OnRectTransformDimensionsChange() => Fit();

        void Fit()
        {
            var image = GetComponent<Image>();
            if (image && image.sprite && image.rectTransform.rect.height > 0f)
                image.pixelsPerUnitMultiplier = image.sprite.rect.height / image.rectTransform.rect.height;
        }
    }
}
