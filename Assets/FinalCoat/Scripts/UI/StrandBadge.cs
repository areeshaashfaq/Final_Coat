using UnityEngine;
using UnityEngine.UI;

namespace FinalCoat{
    public class StrandBadge : MonoBehaviour{
        public RectTransform leftHalf;
        public RectTransform rightHalf;
        public GradientEffect leftGradient;
        public GradientEffect rightGradient;
        public RectTransform knot;
        public Image knotImage;
        public Text label;
        public string joinedText = "JOINED!";
        public string snappedText = "SNAPPED!";
        public float splitDistance = 50f;
        public float splitAngle = 8f;
        bool snapped;
        float amount;
        float shake;
        Vector2 leftBase;
        Vector2 rightBase;
        void Awake(){
            leftBase = leftHalf.anchoredPosition;
            rightBase = rightHalf.anchoredPosition;
            if (label != null) label.text = joinedText;
        }

        void OnEnable() => GameEvents.StrandChanged += OnStrandChanged;
        void OnDisable() => GameEvents.StrandChanged -= OnStrandChanged;
        void OnStrandChanged(bool value){
            snapped = value;
            shake = 1f;
            if (label != null) label.text = value ? snappedText : joinedText;
        }

        void Update(){
            Color a = Color.white;
            Color b = Color.white;
            var gm = GameManager.Instance;
            if (gm != null && gm.toys != null && gm.toys.Length >= 2 && gm.toys[0] != null && gm.toys[1] != null){
                a = Shade(gm.toys[0].paintColor);
                b = Shade(gm.toys[1].paintColor);
            }
            Color mid = Color.Lerp(a, b, 0.5f);
            amount = Mathf.MoveTowards(amount, snapped ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            float e = amount * amount * (3f - 2f * amount);
            shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 2.5f);
            float wobble = Mathf.Sin(Time.unscaledTime * 40f) * shake * 4f;
            leftHalf.anchoredPosition = leftBase + new Vector2(-splitDistance * e + wobble, 0f);
            rightHalf.anchoredPosition = rightBase + new Vector2(splitDistance * e - wobble, 0f);
            leftHalf.localEulerAngles = new Vector3(0f, 0f, splitAngle * e);
            rightHalf.localEulerAngles = new Vector3(0f, 0f, -splitAngle * e);
            leftGradient.Set(a, Color.Lerp(mid, a, e));
            rightGradient.Set(Color.Lerp(mid, b, e), b);
            if (knot != null) knot.localScale = Vector3.one * (1f - e) * (1f + Mathf.Sin(Time.unscaledTime * 3f) * 0.06f);
            if (knotImage != null) knotImage.color = mid;
        }

        static Color Shade(Color c) => new Color(c.r * 0.82f, c.g * 0.82f, c.b * 0.82f, 1f);
    }
}
