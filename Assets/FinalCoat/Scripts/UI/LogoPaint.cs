using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FinalCoat{
    public class LogoPaint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler{
        public Image stroke;
        public RectTransform brush;
        public Image coat;
        public float paintTime = 1.2f;
        public float coatStart = 0.75f;
        public float coatTime = 0.45f;
        public float brushTip = 0.18f;
        public float hoverGrow = 0.04f;
        public float boingStrength = 0.08f;
        public float boingSpeed = 22f;
        public float boingDamping = 5f;
        public int revealEvery = 2;
        Image brushImage;
        Vector3 baseScale = Vector3.one;
        float startTime = -1000f;
        float boingTime = -10f;
        float hover;
        bool hovered;
        int entries;
        void Awake(){
            baseScale = transform.localScale;
            if (brush != null) brushImage = brush.GetComponent<Image>();
            SetFill(stroke, Image.OriginHorizontal.Right);
            SetFill(coat, Image.OriginHorizontal.Left);
        }

        void SetFill(Image img, Image.OriginHorizontal origin){
            if (img == null) return;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)origin;
        }

        public void Dab() => boingTime = Time.unscaledTime;
        public bool Playing => Time.unscaledTime - startTime < paintTime * coatStart + coatTime;
        public void Reveal() => startTime = Time.unscaledTime;

        void Update(){
            float now = Time.unscaledTime;
            float t = now - startTime;
            float width = ((RectTransform)transform).rect.width;
            float paint = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / paintTime));
            float coatFill = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - paintTime * coatStart) / coatTime));
            if (stroke != null) stroke.fillAmount = paint;
            if (coat != null) coat.fillAmount = coatFill;
            hover = Mathf.MoveTowards(hover, hovered ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            float since = now - boingTime;
            float boing = since < 2f ? Mathf.Sin(since * boingSpeed) * Mathf.Exp(-since * boingDamping) * boingStrength : 0f;
            float grow = 1f + Mathf.SmoothStep(0f, 1f, hover) * hoverGrow;
            transform.localScale = new Vector3(baseScale.x * grow * (1f + boing), baseScale.y * grow * (1f - boing), 1f);
            transform.localRotation = Quaternion.Euler(0f, 0f, boing * 6f);
            if (brush == null) return;
            float edge = Mathf.Max(0f, 1f - paint - brushTip);
            brush.anchoredPosition = new Vector2(edge * width, 0f);
            if (brushImage != null){
                var c = brushImage.color;
                c.a = Mathf.Clamp01((t + 0.25f) / 0.25f);
                brushImage.color = c;
            }
        }

        public void OnPointerEnter(PointerEventData eventData){
            hovered = true;
            if (Playing) return;
            if (entries % Mathf.Max(1, revealEvery) == 0) Reveal();
            entries++;
        }

        public void OnPointerExit(PointerEventData eventData) => hovered = false;
    }
}
