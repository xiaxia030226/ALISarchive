using UnityEngine;
using UnityEngine.UI;

namespace DemoCollection
{
    // Rounded plates and square portraits share the same silhouette without a stencil mask.
    internal sealed class ListPlate : RawImage
    {
        public float radius = 9;
        public float slant;
        public float shade;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            const int segments = 6;
            for (int corner = 0; corner < 4; corner++)
            {
                float cx = corner == 0 || corner == 3 ? box.xMin + radius : box.xMax - radius;
                float cy = corner < 2 ? box.yMax - radius : box.yMin + radius;
                for (int i = 0; i <= segments; i++)
                {
                    float angle = (2 - corner - (float)i / segments) * Mathf.PI / 2;
                    float x = cx + radius * Mathf.Cos(angle);
                    float y = cy + radius * Mathf.Sin(angle);
                    Vector2 uv = Rect.PointToNormalized(box, new Vector2(x, y));
                    Color tint = Color.Lerp(color, new Color(.18f, .32f, .48f, color.a), shade * (1 - uv.y));
                    mesh.AddVert(new Vector3(x + (uv.y - .5f) * slant, y), tint, Rect.NormalizedToPoint(uvRect, uv));
                }
            }
            for (int i = 2; i < mesh.currentVertCount; i++) mesh.AddTriangle(0, i - 1, i);
        }
    }
}
