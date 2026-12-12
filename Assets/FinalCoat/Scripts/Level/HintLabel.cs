using UnityEngine;
using UnityEngine.UI;

namespace FinalCoat{
    public class HintLabel : MonoBehaviour{
        public string text = "JUMP TOGETHER!";
        public Text label;
        public bool pulse;
        Vector3 baseScale;
        void Start(){
            if (label != null) label.text = text;
            baseScale = transform.localScale;
        }

        void Update(){
            if (!pulse) return;
            float s = 1f + Mathf.Sin(Time.time * 5f) * 0.07f;
            transform.localScale = baseScale * s;
        }
    }
}
