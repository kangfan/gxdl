using UnityEngine;
using UnityEngine.UI;

namespace Gxdl.Modules
{
    /// <summary>A soft bridge between terrain islands, clipped and scrolled with the map.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ChapterRouteImage : MaskableGraphic
    {
        public Vector2 From;
        public Vector2 To;

        public void SetEndpoints(Vector2 from, Vector2 to)
        {
            From = from;
            To = to;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var bend = From.x < 360f ? -150f : 150f;
            var a = new Vector2(Mathf.Clamp(From.x + bend, 36f, 684f), From.y + 100f);
            var b = new Vector2(Mathf.Clamp(To.x - bend, 36f, 684f), To.y - 90f);
            Vector2 Point(float t)
            {
                var u = 1f - t;
                var p = u*u*u*From + 3f*u*u*t*a + 3f*u*t*t*b + t*t*t*To;
                return new Vector2(p.x, -p.y);
            }
            for (var layer = 0; layer < 3; layer++)
            {
                var width = layer == 0 ? 9f : layer == 1 ? 4f : 1.5f;
                var tint = color;
                tint.a *= layer == 0 ? .08f : layer == 1 ? .17f : .55f;
                for (var i = 0; i < 48; i++)
                {
                    var p = Point(i / 48f);
                    var q = Point((i + 1) / 48f);
                    var delta = (q - p).normalized;
                    var normal = new Vector2(-delta.y, delta.x) * width * .5f;
                    var start = mesh.currentVertCount;
                    mesh.AddVert(p - normal, tint, Vector2.zero);
                    mesh.AddVert(p + normal, tint, Vector2.zero);
                    mesh.AddVert(q + normal, tint, Vector2.zero);
                    mesh.AddVert(q - normal, tint, Vector2.zero);
                    mesh.AddTriangle(start, start + 1, start + 2);
                    mesh.AddTriangle(start, start + 2, start + 3);
                }
            }
        }
    }
}
