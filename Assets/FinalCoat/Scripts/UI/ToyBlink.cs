using UnityEngine;

namespace FinalCoat{
    public class ToyBlink : MonoBehaviour{
        public RectTransform[] eyes;
        public Vector2 gapRange = new Vector2(1.5f, 4.5f);
        public float blinkTime = 0.16f;
        Vector3[] baseScales;
        float nextBlink;
        float blinkStart = -10f;
        void Awake(){
            baseScales = new Vector3[eyes.Length];
            for (int i = 0; i < eyes.Length; i++) baseScales[i] = eyes[i].localScale;
            nextBlink = Time.unscaledTime + Random.Range(gapRange.x, gapRange.y);
        }

        void Update(){
            float now = Time.unscaledTime;
            if (now >= nextBlink){
                blinkStart = now;
                nextBlink = now + Random.Range(gapRange.x, gapRange.y);
            }
            float since = now - blinkStart;
            float shut = since < blinkTime ? Mathf.Sin(since / blinkTime * Mathf.PI) : 0f;
            for (int i = 0; i < eyes.Length; i++)
                eyes[i].localScale = new Vector3(baseScales[i].x, baseScales[i].y * (1f - 0.9f * shut), 1f);
        }
    }
}
