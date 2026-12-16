using UnityEngine;

namespace FinalCoat{
    [RequireComponent(typeof(LineRenderer))]
    public class PaintStrand : MonoBehaviour{
        public ToyController toyA;
        public ToyController toyB;
        [Header("Length")]
        public float maxLength = 4.5f;
        [Header("Tug")]
        public float tugImpulse = 8f;
        public float tugLift = 0.35f;
        public float tugCooldown = 0.6f;
        [Header("Snap and rejoin")]
        public float rejoinDistance = 1.4f;
        public float rejoinLockout = 5f;
        [Header("Look")]
        public float thickWidth = 0.22f;
        public float thinWidth = 0.05f;
        public float sag = 0.9f;
        public int segments = 20;
        public ParticleSystem splash;
        public int snapCount = 80;
        public int rejoinCount = 36;
        public bool IsSnapped { get; private set; }
        public float Stretch01 { get; private set; }
        DistanceJoint2D joint;
        LineRenderer line;
        Material ownedMaterial;
        Gradient gradient;
        readonly GradientColorKey[] colorKeys = new GradientColorKey[2];
        GradientAlphaKey[] alphaKeys;
        float nextTugTime;
        float noSnapUntil;
        void Awake(){
            line = GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = segments + 1;
            line.numCapVertices = 4;
            line.numCornerVertices = 2;
            line.widthCurve = AnimationCurve.Constant(0f, 1f, 1f);
            line.sortingOrder = 5;
            ownedMaterial = CreateUnlitMaterial();
            if (splash == null){
                var child = transform.Find("Strand Splash");
                if (child != null) splash = child.GetComponent<ParticleSystem>();
                if (splash == null) splash = BuildSplash(transform, Resources.Load<Material>("ParticleSoft"));
            }
            line.sharedMaterial = ownedMaterial;
            gradient = new Gradient();
            alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) };
            joint = toyA.gameObject.AddComponent<DistanceJoint2D>();
            joint.connectedBody = toyB.GetComponent<Rigidbody2D>();
            joint.autoConfigureConnectedAnchor = false;
            joint.anchor = Vector2.zero;
            joint.connectedAnchor = Vector2.zero;
            joint.autoConfigureDistance = false;
            joint.distance = maxLength;
            joint.maxDistanceOnly = true;
            joint.enableCollision = true;
        }

        void OnDestroy(){
            if (ownedMaterial != null) Destroy(ownedMaterial);
        }

        static Material CreateUnlitMaterial(){
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            return new Material(shader) { name = "Paint Strand (runtime)" };
        }

        public ToyController Other(ToyController toy) => toy == toyA ? toyB : toyA;
        public float Distance => Vector2.Distance(toyA.transform.position, toyB.transform.position);
        void LateUpdate(){
            if (IsSnapped) return;
            line.sortingOrder = 5 + Mathf.RoundToInt((toyA.DepthSortingOffset + toyB.DepthSortingOffset) * 0.5f);
            Vector2 a = toyA.transform.position;
            Vector2 b = toyB.transform.position;
            Stretch01 = Mathf.Clamp01(Vector2.Distance(a, b) / maxLength);
            float slack = 1f - Stretch01;
            Vector2 control = (a + b) * 0.5f + Vector2.down * sag * slack;
            for (int i = 0; i <= segments; i++){
                float t = i / (float)segments;
                Vector2 p = QuadraticBezier(a, control, b, t);
                line.SetPosition(i, new Vector3(p.x, p.y, 0f));
            }
            line.widthMultiplier = Mathf.Lerp(thickWidth, thinWidth, Stretch01 * Stretch01);
            float flash = Stretch01 > 0.95f ? Mathf.Sin(Time.time * 30f) * 0.5f + 0.5f : 0f;
            colorKeys[0] = new GradientColorKey(Color.Lerp(toyA.paintColor, Color.white, flash), 0f);
            colorKeys[1] = new GradientColorKey(Color.Lerp(toyB.paintColor, Color.white, flash), 1f);
            gradient.SetKeys(colorKeys, alphaKeys);
            line.colorGradient = gradient;
        }

        static Vector2 QuadraticBezier(Vector2 p0, Vector2 c, Vector2 p1, float t){
            float u = 1f - t;
            return u * u * p0 + 2f * u * t * c + t * t * p1;
        }

        public void Tug(ToyController from){
            if (IsSnapped || Time.time < nextTugTime) return;
            nextTugTime = Time.time + tugCooldown;
            var other = Other(from);
            Vector2 dir = (Vector2)from.transform.position - (Vector2)other.transform.position;
            if (dir.sqrMagnitude < 0.001f) return;
            dir = dir.normalized;
            dir.y += tugLift;
            other.Body.AddForce(dir.normalized * tugImpulse, ForceMode2D.Impulse);
        }

        void Splash(int count){
            var gm = GameManager.Instance;
            if (splash == null || gm == null || gm.toys == null || gm.toys.Length < 2 || gm.toys[0] == null || gm.toys[1] == null) return;
            var a = gm.toys[0];
            var b = gm.toys[1];
            var p = new ParticleSystem.EmitParams{ position = (a.transform.position + b.transform.position) * 0.5f, applyShapeToPosition = true };
            p.startColor = a.paintColor;
            splash.Emit(p, count / 2);
            p.startColor = b.paintColor;
            splash.Emit(p, count - count / 2);
        }

        public static ParticleSystem BuildSplash(Transform parent, Material material){
            var go = new GameObject("Strand Splash");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            main.gravityModifier = 1.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.3f;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[]{ new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[]{ new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.35f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.sortingOrder = 20;
            return ps;
        }

        public bool TrySnap(ToyController by, bool force = false){
            if (IsSnapped) return false;
            if (!force && Time.time < noSnapUntil){
                GameEvents.RaiseNotice($"The strand is still drying. Wait {Mathf.CeilToInt(noSnapUntil - Time.time)}s");
                return false;
            }
            IsSnapped = true;
            joint.enabled = false;
            line.enabled = false;
            GameEvents.RaiseStrandChanged(true);
            Splash(snapCount);
            GameEvents.RaiseNotice($"Player {by.playerIndex + 1} snapped the strand! Everyone is solo");
            return true;
        }

        public bool TryRejoin(ToyController by){
            if (!IsSnapped) return false;
            if (Distance > rejoinDistance){
                GameEvents.RaiseNotice("Touch your partner to rejoin the strand");
                return false;
            }
            IsSnapped = false;
            joint.enabled = true;
            line.enabled = true;
            noSnapUntil = Time.time + rejoinLockout;
            GameEvents.RaiseStrandChanged(false);
            Splash(rejoinCount);
            GameEvents.RaiseNotice("Rejoined!");
            return true;
        }
    }
}
