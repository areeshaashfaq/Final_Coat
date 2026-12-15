using UnityEngine;

namespace FinalCoat{
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour{
        public float smoothTime = 0.25f;
        public Vector2 offset = new Vector2(0f, 1.5f);
        public float minSize = 5.5f;
        public float maxSize = 9f;
        public float sizePerUnitApart = 0.35f;
        public bool useLeftLimit;
        public float leftLimit;
        public float fallZoomSize = 4f;
        public float releaseTime = 1.5f;
        public float landPause = 0.25f;
        public bool clampToWallpaper = true;
        public string wallpaperPrefix = "Wallpaper Art";
        Camera cam;
        bool hasArea;
        Bounds area;
        Vector3 moveVelocity;
        float zoomVelocity;
        bool snapped;
        float holdUntil;
        bool focusFall;
        float focusStart;
        float landedAt = -1f;
        float releaseStart = -1f;
        float releaseFromSize;
        Vector3 releaseFromPos;
        void Awake(){
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            FindArea();
        }

        [Header("Roomy zone")]
        public bool useZone;
        public float zoneMinX;
        public float zoneMaxX;
        public float zoneFade = 5f;
        public Vector2 zoneOffset;
        public float zoneExtraSize;
        float ZoneWeight(float x){
            if (!useZone || x <= zoneMinX || x >= zoneMaxX) return 0f;
            float k = Mathf.Min(Mathf.InverseLerp(zoneMinX, zoneMinX + zoneFade, x), Mathf.InverseLerp(zoneMaxX, zoneMaxX - zoneFade, x));
            return Mathf.SmoothStep(0f, 1f, k);
        }

        void FindArea(){
            foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)){
                if (!sr.gameObject.name.StartsWith(wallpaperPrefix)) continue;
                if (!hasArea) area = sr.bounds;
                else area.Encapsulate(sr.bounds);
                hasArea = true;
            }
        }

        Vector3 Fit(Vector3 p, float size){
            p.x = ClampX(p.x, size);
            if (!clampToWallpaper || !hasArea) return p;
            float halfW = size * cam.aspect;
            if (area.size.x >= halfW * 2f) p.x = Mathf.Clamp(p.x, area.min.x + halfW, area.max.x - halfW);
            if (area.size.y >= size * 2f) p.y = Mathf.Min(p.y, area.max.y - size);
            return p;
        }

        float FitSize(float size){
            if (!clampToWallpaper || !hasArea || cam == null) return size;
            return Mathf.Min(size, area.size.x / (2f * cam.aspect));
        }

        public void SnapTo(Vector2 center){
            snapped = true;
            moveVelocity = Vector3.zero;
            transform.position = new Vector3(center.x + offset.x, center.y + offset.y, transform.position.z);
            if (cam != null && hasArea) transform.position = Fit(transform.position, cam.orthographicSize);
        }

        public float ClampX(float x, float size){
            if (!useLeftLimit) return x;
            if (cam == null) cam = GetComponent<Camera>();
            return Mathf.Max(x, leftLimit + size * cam.aspect);
        }

        public bool IsFocusing => focusFall || releaseStart >= 0f;
        public bool IsFalling => focusFall;
        public void Hold(float seconds) => holdUntil = Time.unscaledTime + seconds;
        public void FocusFall(){
            focusFall = true;
            snapped = true;
            focusStart = Time.time;
            landedAt = -1f;
            releaseStart = -1f;
            holdUntil = 0f;
            if (cam == null) cam = GetComponent<Camera>();
            cam.orthographicSize = FitSize(fallZoomSize);
            moveVelocity = Vector3.zero;
            zoomVelocity = 0f;
            var gm = GameManager.Instance;
            if (gm == null || gm.toys == null) return;
            Vector2 mid = Vector2.zero;
            int count = 0;
            foreach (var toy in gm.toys){
                if (toy == null) continue;
                mid += (Vector2)toy.transform.position;
                count++;
            }
            if (count > 0) transform.position = new Vector3(mid.x / count, mid.y / count, transform.position.z);
        }

        static float Ease(float t){
            t = Mathf.Clamp01(t);
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        void LateUpdate(){
            var gm = GameManager.Instance;
            if (Time.unscaledTime < holdUntil){
                if (gm != null && !gm.InMenu) transform.position = Fit(transform.position, cam.orthographicSize);
                return;
            }
            if (gm == null || gm.toys == null || gm.toys.Length == 0) return;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            foreach (var toy in gm.toys){
                if (toy == null) continue;
                min = Vector2.Min(min, toy.transform.position);
                max = Vector2.Max(max, toy.transform.position);
            }
            Vector2 center = (min + max) * 0.5f + offset;
            float spread = Mathf.Max(max.x - min.x, (max.y - min.y) * cam.aspect);
            float rawSize = Mathf.Clamp(minSize + spread * sizePerUnitApart, minSize, maxSize);
            float w = ZoneWeight(center.x);
            center += zoneOffset * w;
            rawSize += zoneExtraSize * w;
            float targetSize = FitSize(rawSize);
            if (focusFall){
                Vector2 mid = (min + max) * 0.5f;
                bool grounded = Time.time - focusStart > 0.2f && AllGrounded(gm);
                if (grounded && landedAt < 0f) landedAt = Time.unscaledTime;
                bool timedOut = Time.time - focusStart > 4f;
                if ((landedAt >= 0f && Time.unscaledTime - landedAt >= landPause) || timedOut){
                    focusFall = false;
                    releaseStart = Time.unscaledTime;
                    releaseFromSize = cam.orthographicSize;
                    releaseFromPos = transform.position;
                }
                else{
                    float size = FitSize(fallZoomSize);
                    cam.orthographicSize = size;
                    Vector3 follow = new Vector3(mid.x, mid.y, transform.position.z);
                    transform.position = Vector3.SmoothDamp(transform.position, follow, ref moveVelocity, 0.06f);
                    return;
                }
            }
            if (releaseStart >= 0f){
                float k = Ease((Time.unscaledTime - releaseStart) / releaseTime);
                float size = Mathf.Lerp(releaseFromSize, targetSize, k);
                cam.orthographicSize = size;
                Vector3 goal = Fit(new Vector3(center.x, center.y, transform.position.z), size);
                transform.position = Vector3.Lerp(releaseFromPos, goal, k);
                if (k >= 1f){
                    releaseStart = -1f;
                    moveVelocity = Vector3.zero;
                    zoomVelocity = 0f;
                }
                return;
            }
            Vector3 target = Fit(new Vector3(center.x, center.y, transform.position.z), cam.orthographicSize);
            if (!snapped){
                snapped = true;
                transform.position = target;
            }
            transform.position = Vector3.SmoothDamp(transform.position, target, ref moveVelocity, smoothTime);
            cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, targetSize, ref zoomVelocity, smoothTime);
            transform.position = Fit(transform.position, cam.orthographicSize);
        }

        static bool AllGrounded(GameManager gm){
            foreach (var toy in gm.toys)
                if (toy != null && !toy.IsGrounded) return false;
            return true;
        }
    }
}
