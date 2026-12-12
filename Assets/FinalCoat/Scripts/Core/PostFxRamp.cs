using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FinalCoat{
    [RequireComponent(typeof(Volume))]
    public class PostFxRamp : MonoBehaviour{
        [Range(0f, 1f)] public float levelStart;
        [Range(0f, 1f)] public float levelEnd;
        public bool autoRange = true;
        public float startX;
        public float endX = 60f;
        public float blendSpeed = 0.25f;
        [Header("Gentle (start of the game)")]
        public float vignetteGentle = 0.3f;
        public float bloomThresholdGentle = 0.72f;
        public float bloomIntensityGentle = 0.7f;
        [Header("Strong (end of the game)")]
        public float vignetteStrong = 0.45f;
        public float bloomThresholdStrong = 0.6f;
        public float bloomIntensityStrong = 1.1f;
        Bloom bloom;
        Vignette vignette;
        float amount;
        void Start(){
            var profile = GetComponent<Volume>().profile;
            if (profile != null){
                profile.TryGet(out bloom);
                profile.TryGet(out vignette);
            }
            if (autoRange){
                var gm = GameManager.Instance;
                startX = gm != null && gm.startPoint != null ? gm.startPoint.position.x : 0f;
                var exit = FindFirstObjectByType<LevelExit>();
                endX = exit != null ? exit.transform.position.x : startX + 60f;
            }
            amount = levelStart;
            Apply();
        }

        void Update(){
            var gm = GameManager.Instance;
            if (gm == null || gm.toys == null) return;
            float x = 0f;
            int count = 0;
            foreach (var toy in gm.toys){
                if (toy == null) continue;
                x += toy.transform.position.x;
                count++;
            }
            if (count == 0) return;
            float target = Mathf.Lerp(levelStart, levelEnd, Mathf.InverseLerp(startX, endX, x / count));
            if (target > amount) amount = Mathf.MoveTowards(amount, target, Time.deltaTime * blendSpeed);
            Apply();
        }

        void Apply(){
            if (bloom != null) bloom.active = false;
            if (vignette != null){
                vignette.intensity.Override(Mathf.Lerp(vignetteGentle, vignetteStrong, amount));
                vignette.smoothness.Override(Mathf.Lerp(0.45f, 0.5f, amount));
            }
        }
    }
}

