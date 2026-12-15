using UnityEngine;

namespace FinalCoat{
    public enum BlobKind { Small, Large, SoloPot }
    [RequireComponent(typeof(Rigidbody2D))]
    public class PaintBlob : MonoBehaviour{
        public BlobKind kind = BlobKind.Small;
        public int value = 10;
        public Transform visual;
        public CircleCollider2D pickupTrigger;
        bool collected;
        Vector3 baseVisualPos;
        float bobOffset;
        float lastHintTime = -10f;
        public float animBob;
        public float animTilt;
        public float animScale = 1f;
        public ParticleSystem grabSplash;
        public ParticleSystem sparkle;
        Animator animator;
        Vector3 baseVisualScale = Vector3.one;
        static Material softMaterial;
        void Awake(){
            animator = GameSettings.Animate(gameObject, kind == BlobKind.SoloPot ? "Anim/Pot" : "Anim/Paint");
            if (animator != null) animator.Play(0, 0, Random.value);
            GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            if (visual != null){
                baseVisualPos = visual.localPosition;
                baseVisualScale = visual.localScale;
            }
            bobOffset = Random.value * 10f;
            if (softMaterial == null) softMaterial = Resources.Load<Material>("ParticleSoft");
            if (sparkle == null){
                var child = transform.Find("Sparkle");
                sparkle = child != null ? child.GetComponent<ParticleSystem>() : BuildSparkle(transform, softMaterial);
            }
            if (grabSplash == null){
                var child = transform.Find("Grab Splash");
                grabSplash = child != null ? child.GetComponent<ParticleSystem>() : BuildGrabSplash(transform, softMaterial);
            }
        }

        void Update(){
            if (visual == null) return;
            if (animator != null){
                visual.localPosition = baseVisualPos + Vector3.up * animBob;
                visual.localRotation = Quaternion.Euler(0f, 0f, animTilt);
                visual.localScale = baseVisualScale * animScale;
            }
            else visual.localPosition = baseVisualPos + Vector3.up * Mathf.Sin(Time.time * 2.5f + bobOffset) * 0.08f;
        }

        void Splash(ToyController toy){
            Color colour = toy.paintColor;
            if (sparkle != null) sparkle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (grabSplash == null) grabSplash = BuildGrabSplash(transform, softMaterial);
            grabSplash.transform.SetParent(null, true);
            var main = grabSplash.main;
            main.startColor = colour;
            grabSplash.Emit(kind == BlobKind.SoloPot ? 50 : 22);
            Destroy(grabSplash.gameObject, 2f);
            grabSplash = null;
            var dripChild = toy.transform.Find("Drip Trail");
            var drip = dripChild != null ? dripChild.GetComponent<ParticleSystem>() : BuildDrip(toy.transform, softMaterial);
            var dripMain = drip.main;
            dripMain.startColor = colour;
            drip.Play();
        }

        void Hide() => gameObject.SetActive(false);
        public static ParticleSystem BuildGrabSplash(Transform parent, Material material){
            var ps = MakeSystem(parent, "Grab Splash", material, 15);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            main.gravityModifier = 1.4f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.15f;
            FadeOut(ps, 0.6f);
            return ps;
        }

        public static ParticleSystem BuildSparkle(Transform parent, Material material){
            var ps = MakeSystem(parent, "Sparkle", material, 15);
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.48f);
            main.startColor = new Color(1f, 0.97f, 0.85f, 1f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = ps.emission;
            emission.rateOverTime = 3.5f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.45f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0f)));
            ps.Play();
            return ps;
        }

        public static ParticleSystem BuildDrip(Transform parent, Material material){
            var ps = MakeSystem(parent, "Drip Trail", material, 12);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.3f);
            main.gravityModifier = 1.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 14f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;
            shape.position = new Vector3(0f, -0.2f, 0f);
            FadeOut(ps, 0.7f);
            return ps;
        }

        static ParticleSystem MakeSystem(Transform parent, string name, Material material, int order){
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.maxParticles = 120;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.sortingOrder = order;
            return ps;
        }

        static void FadeOut(ParticleSystem ps, float hold){
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[]{ new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[]{ new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, hold), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
        }

        void OnTriggerEnter2D(Collider2D other) => TryCollect(other);
        void OnTriggerStay2D(Collider2D other) => TryCollect(other);
        void TryCollect(Collider2D other){
            if (collected) return;
            var toy = other.GetComponentInParent<ToyController>();
            if (toy == null) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.IsLevelComplete) return;
            if (kind == BlobKind.SoloPot && !gm.IsSolo){
                if (Time.time - lastHintTime > 2.5f){
                    lastHintTime = Time.time;
                    GameEvents.RaiseNotice("Solo paint pot: snap the strand to grab it");
                }
                return;
            }
            collected = true;
            gm.AddPaint(toy, value);
            if (pickupTrigger != null) pickupTrigger.enabled = false;
            Splash(toy);
            if (animator != null && animator.runtimeAnimatorController != null){
                animator.SetTrigger("Pop");
                Invoke(nameof(Hide), 0.28f);
            }
            else gameObject.SetActive(false);
        }
    }
}
