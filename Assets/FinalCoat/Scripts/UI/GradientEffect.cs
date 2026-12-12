using UnityEngine;
using UnityEngine.UI;

namespace FinalCoat{
    public class GradientEffect : BaseMeshEffect{
        public Color left = Color.white;
        public Color right = Color.white;
        public override void ModifyMesh(VertexHelper vh){
            if (!IsActive() || vh.currentVertCount == 0) return;
            var rect = ((RectTransform)transform).rect;
            var v = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++){
                vh.PopulateUIVertex(ref v, i);
                float t = Mathf.InverseLerp(rect.xMin, rect.xMax, v.position.x);
                v.color = (Color)v.color * Color.Lerp(left, right, t);
                vh.SetUIVertex(v, i);
            }
        }

        public void Set(Color a, Color b){
            if (a == left && b == right) return;
            left = a;
            right = b;
            if (graphic != null) graphic.SetVerticesDirty();
        }
    }
}
