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
        public static float CinematicBoost;
        static float cinematicTarget;
        public static void SetCinematic(float value, bool instant){
            cinematicTarget = value;
            if (instant) CinematicBoost = value;
        }
        Bloom bloom;
        Vignette vignette;
        Color baseColour = Color.black;
        float amount;
        void Start(){
            var profile = GetComponent<Volume>().profile;
            if (profile != null){
                profile.TryGet(out bloom);
                profile.TryGet(out vignette);
                if (vignette != null) baseColour = vignette.color.value;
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
            CinematicBoost = Mathf.MoveTowards(CinematicBoost, cinematicTarget, Time.unscaledDeltaTime * 1.6f);
            var gm = GameManager.Instance;
            if (gm == null || gm.toys == null){
                Apply();
                return;
            }
            float x = 0f;
            int count = 0;
            foreach (var toy in gm.toys){
                if (toy == null) continue;
                x += toy.transform.position.x;
                count++;
            }
            if (count == 0){
                Apply();
                return;
            }
            float target = Mathf.Lerp(levelStart, levelEnd, Mathf.InverseLerp(startX, endX, x / count));
            if (target > amount) amount = Mathf.MoveTowards(amount, target, Time.deltaTime * blendSpeed);
            Apply();
        }

        void Apply(){
            if (bloom != null) bloom.active = false;
            if (vignette != null){
                vignette.intensity.Override(Mathf.Lerp(vignetteGentle, vignetteStrong, amount) + Mathf.SmoothStep(0f, 1f, CinematicBoost) * 0.3f);
                vignette.smoothness.Override(Mathf.Lerp(0.45f, 0.5f, amount) + Mathf.SmoothStep(0f, 1f, CinematicBoost) * 0.25f);
                vignette.color.Override(Color.Lerp(baseColour, Color.black, CinematicBoost));
            }
        }
    }
}

