using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    // A clipped octagon. Tint comes from Selectable, so hover and gamepad focus share the same state.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class YuzuPlate : MaskableGraphic
    {
        public float cut = 10;
        public Color top = Color.white;
        public Color bottom = Color.white;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            float d = Mathf.Min(cut, Mathf.Min(r.width, r.height) / 2);
            void Vertex(float x, float y)
            {
                float t = Mathf.InverseLerp(r.yMin, r.yMax, y);
                vh.AddVert(new Vector3(x, y), color * Color.Lerp(bottom, top, t), Vector2.zero);
            }
            Vertex(r.xMin+d,r.yMin);
            Vertex(r.xMax-d,r.yMin);
            Vertex(r.xMax,r.yMin+d);
            Vertex(r.xMax,r.yMax-d);
            Vertex(r.xMax-d,r.yMax);
            Vertex(r.xMin+d,r.yMax);
            Vertex(r.xMin,r.yMax-d);
            Vertex(r.xMin,r.yMin+d);
            for (int i = 1; i < 7; i++) vh.AddTriangle(0,i+1,i);
        }
    }
}
