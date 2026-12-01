using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.Modules
{
    // The next terrain segment fades over the previous segment in their shared scroll coordinates.
    public sealed class ChapterTerrainImage : RawImage
    {
        public float TopFade;
        public float BottomFade;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            for (var i = 0; i < 32; i++)
            {
                var a = i / 32f;
                var b = (i + 1) / 32f;
                var lower = color;
                var upper = color;
                if (TopFade > 0f)
                {
                    lower.a *= Mathf.Clamp01((1f - a) * rect.height / TopFade);
                    upper.a *= Mathf.Clamp01((1f - b) * rect.height / TopFade);
                }
                if (BottomFade > 0f)
                {
                    lower.a *= Mathf.Clamp01(a * rect.height / BottomFade);
                    upper.a *= Mathf.Clamp01(b * rect.height / BottomFade);
                }
                var start = mesh.currentVertCount;
                var va = uvRect.y + a * uvRect.height;
                var vb = uvRect.y + b * uvRect.height;
                mesh.AddVert(new Vector3(rect.xMin, Mathf.Lerp(rect.yMin, rect.yMax, a)), lower, new Vector2(uvRect.x, va));
                mesh.AddVert(new Vector3(rect.xMax, Mathf.Lerp(rect.yMin, rect.yMax, a)), lower, new Vector2(uvRect.x + uvRect.width, va));
                mesh.AddVert(new Vector3(rect.xMax, Mathf.Lerp(rect.yMin, rect.yMax, b)), upper, new Vector2(uvRect.x + uvRect.width, vb));
                mesh.AddVert(new Vector3(rect.xMin, Mathf.Lerp(rect.yMin, rect.yMax, b)), upper, new Vector2(uvRect.x, vb));
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start, start + 2, start + 3);
            }
        }
    }
}
