using UnityEngine;
using UnityEngine.UI;

namespace FinalCoat{
    public class ScreenFade : MonoBehaviour{
        public Image image;
        public Color colour = new Color(0.95f, 0.91f, 0.84f);
        public float hold = 0.15f;
        public float duration = 0.6f;
        float startTime = -1f;
        public void Play(){
            if (image == null) return;
            startTime = Time.unscaledTime;
            image.color = colour;
            image.gameObject.SetActive(true);
        }

        void Update(){
            if (startTime < 0f) return;
            float t = (Time.unscaledTime - startTime - hold) / duration;
            var c = colour;
            c.a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            image.color = c;
            if (t < 1f) return;
            startTime = -1f;
            image.gameObject.SetActive(false);
        }
    }
}
