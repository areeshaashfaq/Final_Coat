using System.Collections.Generic;
using UnityEngine;

namespace FinalCoat{
    // Boss: chases a toy, charges up, then SUCKS everything in front of it towards its mouth.
    // Getting the ClogBlock into the mouth while it sucks clogs it. Clog it maxHealth times to win.
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class RoombaBoss : MonoBehaviour{
        public enum Phase { Dormant, Chase, Telegraph, Suck, Recover, Stunned, Defeated }
        [Header("Fight")]
        public int maxHealth = 3;
        public float activateX = 62f;
        public float minX = 63.5f;
        public float maxX = 87.5f;
        public int clogBonus = 40;
        [Header("Chase")]
        public float chaseSpeed = 3.2f;
        public float speedUpPerClog = 0.6f;
        public float chaseTime = 6f;
        public float acceleration = 18f;
        public float hitPause = 0.6f;
        [Header("Suck")]
        public float telegraphTime = 1.3f;
        public float suckTime = 5f;
        public float suckTimeUpPerClog = 0.8f;
        public float suckRange = 12f;
        public float pullAccel = 100f;
        public float pullFalloff = 0.6f;
        public float pullUpPerClog = 0.15f;
        public float maxPullSpeed = 6f;
        public float blockPullScale = 0.9f;
        public float zoneTop = 2.4f;
        [Header("After")]
        public float recoverTime = 1.2f;
        public float stunTime = 3.5f;
        [Header("References")]
        public ClogBlock block;
        public GameObject exitToReveal;
        public Transform visual;
        public SpriteRenderer lamp;
        public SpriteRenderer[] streaks;
        [Header("Debug")]
        public bool showStateLabel = true;
        public Phase Current { get; private set; } = Phase.Dormant;
        public int Health { get; private set; }
        Rigidbody2D rb;
        BoxCollider2D box;
        int facing = -1;
        float phaseTime;
        float hitUntil;
        ContactFilter2D solidOnly;
        readonly List<Collider2D> overlaps = new List<Collider2D>(16);
        readonly HashSet<Rigidbody2D> pulled = new HashSet<Rigidbody2D>();
        GUIStyle labelStyle;
        int Clogs => maxHealth - Health;
        float CurrentSuckTime => suckTime + suckTimeUpPerClog * Clogs;
        Vector2 IntakePoint => (Vector2)transform.position + new Vector2(facing * (box.size.x * 0.5f + 0.1f), -box.size.y * 0.5f + 0.45f);
        void Awake(){
            rb = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            rb.freezeRotation = true;
            Health = maxHealth;
            solidOnly = new ContactFilter2D { useTriggers = false };
            // The roomba passes through the block so it can never shove it into a corner.
            if (block != null)
                foreach (var c in block.GetComponents<Collider2D>())
                    Physics2D.IgnoreCollision(box, c);
            if (exitToReveal != null) exitToReveal.SetActive(false);
            if (streaks != null)
                foreach (var s in streaks)
                    if (s != null) s.enabled = false;
            ApplyFacing();
        }

        void Update(){
            var gm = GameManager.Instance;
            if (gm == null || gm.IsLevelComplete || gm.InMenu){
                Animate();
                return;
            }
            phaseTime += Time.deltaTime;
            switch (Current){
                case Phase.Dormant:
                    foreach (var toy in gm.toys){
                        if (toy != null && toy.transform.position.x > activateX){
                            GameEvents.RaiseNotice("A giant ROOMBA wakes up!");
                            SetPhase(Phase.Chase);
                            break;
                        }
                    }
                    break;
                case Phase.Chase:
                    if (phaseTime >= chaseTime) SetPhase(Phase.Telegraph);
                    break;
                case Phase.Telegraph:
                    if (phaseTime >= telegraphTime) SetPhase(Phase.Suck);
                    break;
                case Phase.Suck:
                    if (phaseTime >= CurrentSuckTime) SetPhase(Phase.Recover);
                    break;
                case Phase.Recover:
                    if (phaseTime >= recoverTime) SetPhase(Phase.Chase);
                    break;
                case Phase.Stunned:
                    if (phaseTime >= stunTime) SetPhase(Phase.Chase);
                    break;
            }
            Animate();
        }

        void SetPhase(Phase next){
            Current = next;
            phaseTime = 0f;
            switch (next){
                case Phase.Telegraph:
                    FaceNearest();
                    GameEvents.RaiseNotice("The roomba is charging up to SUCK! Hold on (S / Down) or get the block ready");
                    break;
                case Phase.Suck:
                    GameEvents.RaiseNotice("SUCKING! Push the purple block into its mouth");
                    break;
                case Phase.Recover:
                    GameEvents.RaiseNotice("It ran out of breath...");
                    break;
                case Phase.Defeated:
                    Defeat();
                    break;
            }
        }

        void FixedUpdate(){
            var gm = GameManager.Instance;
            if (gm == null || gm.IsLevelComplete || gm.InMenu){
                Brake(30f);
                return;
            }
            switch (Current){
                case Phase.Chase:
                    Chase();
                    break;
                case Phase.Suck:
                    Brake(acceleration);
                    ApplyPull();
                    CheckClog(gm);
                    break;
                default:
                    Brake(acceleration * 2f);
                    break;
            }
        }

        void Brake(float rate){
            Vector2 v = rb.GetVelocity();
            v.x = Mathf.MoveTowards(v.x, 0f, rate * Time.fixedDeltaTime);
            rb.SetVelocity(v);
        }

        void Chase(){
            if (Time.time < hitUntil){
                Brake(acceleration * 3f);
                return;
            }
            var target = NearestToy();
            if (target == null){
                Brake(acceleration);
                return;
            }
            float dx = target.transform.position.x - transform.position.x;
            int dir = Mathf.Abs(dx) < 0.3f ? 0 : (dx > 0f ? 1 : -1);
            if (dir != 0 && dir != facing){
                facing = dir;
                ApplyFacing();
            }
            float x = transform.position.x;
            if ((x <= minX && dir < 0) || (x >= maxX && dir > 0)) dir = 0;
            float speed = chaseSpeed + speedUpPerClog * Clogs;
            Vector2 v = rb.GetVelocity();
            v.x = Mathf.MoveTowards(v.x, dir * speed, acceleration * Time.fixedDeltaTime);
            rb.SetVelocity(v);
        }

        void ApplyPull(){
            Vector2 intake = IntakePoint;
            Bounds b = box.bounds;
            float x1 = intake.x + facing * suckRange;
            float bottom = b.min.y - 0.5f;
            float top = b.min.y + zoneTop;
            Vector2 center = new Vector2((intake.x + x1) * 0.5f, (bottom + top) * 0.5f);
            Vector2 size = new Vector2(suckRange, top - bottom);
            overlaps.Clear();
            pulled.Clear();
            Physics2D.OverlapBox(center, size, 0f, solidOnly, overlaps);
            float baseStrength = pullAccel * (1f + pullUpPerClog * Clogs);
            foreach (var c in overlaps){
                var body = c.attachedRigidbody;
                if (body == null || body == rb || body.bodyType != RigidbodyType2D.Dynamic) continue;
                bool isBlock = block != null && body.gameObject == block.gameObject;
                bool isToy = body.GetComponent<ToyController>() != null;
                if (!isBlock && !isToy) continue;
                if (!pulled.Add(body)) continue;
                float dist = Mathf.Abs(body.position.x - intake.x);
                float strength = baseStrength * Mathf.Lerp(1f, 1f - pullFalloff, Mathf.Clamp01(dist / suckRange));
                if (isBlock) strength *= blockPullScale;
                float dir = body.position.x < intake.x ? 1f : -1f;
                Vector2 v = body.GetVelocity();
                v.x += dir * strength * Time.fixedDeltaTime;
                if (dir * v.x > maxPullSpeed) v.x = dir * maxPullSpeed;
                body.SetVelocity(v);
            }
        }

        void CheckClog(GameManager gm){
            if (block == null) return;
            overlaps.Clear();
            Physics2D.OverlapBox(IntakePoint, new Vector2(1.6f, 1.6f), 0f, solidOnly, overlaps);
            foreach (var c in overlaps){
                var body = c.attachedRigidbody;
                if (body != null && body.gameObject == block.gameObject){
                    Clog(gm);
                    return;
                }
            }
        }

        void Clog(GameManager gm){
            var toucher = block.LastToucher;
            Health--;
            if (toucher != null) gm.AddPaint(toucher, clogBonus);
            GameEvents.RaiseNotice(toucher != null
                ? $"CLOGGED! Player {toucher.playerIndex + 1} gets +{clogBonus} paint"
                : "CLOGGED!");
            block.ResetBlock();
            SetPhase(Health <= 0 ? Phase.Defeated : Phase.Stunned);
        }

        void Defeat(){
            rb.SetVelocity(Vector2.zero);
            GameEvents.RaiseNotice("The roomba is clogged for good! The exit is open");
            if (exitToReveal != null) exitToReveal.SetActive(true);
        }

        void OnCollisionEnter2D(Collision2D collision) => TryHit(collision.collider);
        void OnCollisionStay2D(Collision2D collision) => TryHit(collision.collider);
        void TryHit(Collider2D other){
            if (Current != Phase.Chase && Current != Phase.Telegraph && Current != Phase.Suck) return;
            var toy = other.GetComponentInParent<ToyController>();
            if (toy == null || toy.IsInvulnerable) return;
            toy.TakeHit(transform.position);
            if (Current == Phase.Chase) hitUntil = Time.time + hitPause;
        }

        ToyController NearestToy(){
            var gm = GameManager.Instance;
            if (gm == null) return null;
            ToyController best = null;
            float bestDistance = float.MaxValue;
            foreach (var toy in gm.toys){
                if (toy == null) continue;
                float d = Mathf.Abs(toy.transform.position.x - transform.position.x);
                if (d < bestDistance){
                    bestDistance = d;
                    best = toy;
                }
            }
            return best;
        }

        void FaceNearest(){
            var toy = NearestToy();
            if (toy == null) return;
            facing = toy.transform.position.x >= transform.position.x ? 1 : -1;
            ApplyFacing();
        }

        void ApplyFacing(){
            if (visual == null) return;
            Vector3 s = visual.localScale;
            s.x = Mathf.Abs(s.x) * facing;
            visual.localScale = s;
        }

        void Animate(){
            if (visual != null){
                float shake = 0f;
                if (Current == Phase.Telegraph) shake = Mathf.Sin(Time.time * 70f) * 0.06f;
                else if (Current == Phase.Stunned) shake = Mathf.Sin(Time.time * 45f) * 0.04f;
                float rumble = Current == Phase.Suck ? Mathf.Sin(Time.time * 40f) * 0.02f : 0f;
                visual.localPosition = new Vector3(shake, rumble, 0f);
            }
            if (lamp != null) lamp.color = LampColour();
            AnimateStreaks();
        }

        Color LampColour(){
            switch (Current){
                case Phase.Chase: return new Color(1f, 0.25f, 0.2f);
                case Phase.Telegraph: return Color.Lerp(new Color(1f, 0.85f, 0.2f), Color.white, Mathf.Repeat(Time.time * 8f, 1f));
                case Phase.Suck: return new Color(0.3f, 0.8f, 1f);
                case Phase.Recover: return new Color(1f, 0.6f, 0.2f);
                case Phase.Stunned: return Mathf.Repeat(Time.time * 6f, 1f) < 0.5f ? new Color(0.5f, 0.5f, 0.5f) : new Color(1f, 0.6f, 0.2f);
                case Phase.Defeated: return new Color(0.12f, 0.12f, 0.12f);
                default: return new Color(0.4f, 0.4f, 0.4f);
            }
        }

        void AnimateStreaks(){
            if (streaks == null) return;
            bool on = Current == Phase.Suck;
            Vector2 intake = IntakePoint;
            float floorY = box.bounds.min.y;
            for (int i = 0; i < streaks.Length; i++){
                var s = streaks[i];
                if (s == null) continue;
                s.enabled = on;
                if (!on) continue;
                float t = Mathf.Repeat(Time.time * 1.2f + i / (float)streaks.Length, 1f);
                float x = Mathf.Lerp(intake.x + facing * suckRange, intake.x, t);
                float y = floorY + 0.25f + (i % 4) * 0.55f;
                s.transform.position = new Vector3(x, y, 0f);
                s.transform.localScale = new Vector3(0.7f, 0.07f, 1f);
                var c = s.color;
                c.a = Mathf.Sin(t * Mathf.PI) * 0.8f;
                s.color = c;
            }
        }

        string PhaseName(){
            switch (Current){
                case Phase.Chase: return "Chasing";
                case Phase.Telegraph: return "Charging!";
                case Phase.Suck: return "SUCKING!";
                case Phase.Recover: return "Catching its breath";
                case Phase.Stunned: return "Clogged!";
                case Phase.Defeated: return "Defeated";
                default: return "Sleeping";
            }
        }

        void OnGUI(){
            if (Current == Phase.Dormant) return;
            if (labelStyle == null){
                labelStyle = new GUIStyle(GUI.skin.label){ alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 14 };
                labelStyle.normal.textColor = Color.white;
            }
            float w = 320f, h = 30f;
            var bar = new Rect(Screen.width * 0.5f - w * 0.5f, 96f, w, h);
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(bar.x + 6f, bar.y, 110f, h), "ROOMBA", labelStyle);
            for (int i = 0; i < maxHealth; i++){
                GUI.color = i < Health ? new Color(0.9f, 0.3f, 0.3f) : new Color(0.35f, 0.35f, 0.35f);
                GUI.DrawTexture(new Rect(bar.x + 110f + i * 52f, bar.y + 7f, 46f, 16f), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
            if (!showStateLabel) return;
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * 1.4f);
            if (screen.z < 0f) return;
            Vector2 size = labelStyle.CalcSize(new GUIContent(PhaseName()));
            var box2 = new Rect(screen.x - size.x * 0.5f - 8f, Screen.height - screen.y - 12f, size.x + 16f, 24f);
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(box2, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(box2, PhaseName(), labelStyle);
        }

        void OnDrawGizmosSelected(){
            var b = GetComponent<BoxCollider2D>();
            if (b == null) return;
            float dir = Application.isPlaying ? facing : -1f;
            Vector2 intake = (Vector2)transform.position + new Vector2(dir * (b.size.x * 0.5f + 0.1f), -b.size.y * 0.5f + 0.45f);
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.6f);
            Gizmos.DrawWireCube(new Vector3(intake.x + dir * suckRange * 0.5f, transform.position.y - b.size.y * 0.5f + (zoneTop - 0.5f) * 0.5f, 0f), new Vector3(suckRange, zoneTop + 0.5f, 0f));
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(intake, new Vector3(1.6f, 1.6f, 0f));
            Gizmos.color = Color.red;
            Gizmos.DrawLine(new Vector3(minX, transform.position.y - 1f), new Vector3(minX, transform.position.y + 1f));
            Gizmos.DrawLine(new Vector3(maxX, transform.position.y - 1f), new Vector3(maxX, transform.position.y + 1f));
        }
    }
}
