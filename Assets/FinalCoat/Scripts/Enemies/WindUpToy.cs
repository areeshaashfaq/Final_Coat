using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FinalCoat{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class WindUpToy : MonoBehaviour{
        [Header("Patrol")]
        public float patrolDistance = 2.5f;
        public float patrolSpeed = 1.5f;
        [Header("Chase")]
        public float detectRange = 4.5f;
        public float loseRange = 7f;
        public float maxHeightDifference = 2f;
        public float chaseSpeed = 3.2f;
        public float retargetInterval = 0.25f;
        [Header("After a hit")]
        public float hitPause = 0.25f;
        public float windDownTime = 2f;
        public float windDownMass = 0.4f;
        public float returnSpeed = 2f;
        [Header("Visuals")]
        public Transform body;
        public Transform key;
        public SpriteRenderer bodyRenderer;
        public Color activeColor = new Color(0.36f, 0.4f, 0.55f);
        public Color woundDownColor = new Color(0.7f, 0.7f, 0.7f);
        [Header("Debug")]
        public bool showStateLabel = true;
        public Text stateLabel;
        public Rigidbody2D Body { get; private set; }
        public Vector2 Home { get; private set; }
        public ToyController Target { get; set; }
        public int Facing { get; private set; } = 1;
        public float KeySpinSpeed { get; set; }
        public PatrolState Patrol { get; private set; }
        public ChaseState Chase { get; private set; }
        public HitState Hit { get; private set; }
        public WindDownState WindDown { get; private set; }
        public ReturnState Return { get; private set; }
        public EnemyState Current { get; private set; }
        BoxCollider2D box;
        float normalMass;
        Vector2 spawnPoint;
        Vector3 bodyBaseScale = Vector3.one;
        Vector3 keyBaseScale = Vector3.one;
        float keyTurn;
        public float animKey;
        Animator animator;
        readonly List<RaycastHit2D> rayHits = new List<RaycastHit2D>(4);
        ContactFilter2D solidOnly;
        void Awake(){
            animator = GameSettings.Animate(gameObject, "Anim/Key");
            Body = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            Body.freezeRotation = true;
            normalMass = Body.mass;
            spawnPoint = transform.position;
            Home = spawnPoint;
            solidOnly = new ContactFilter2D { useTriggers = false };
            if (body != null) bodyBaseScale = body.localScale;
            if (key != null) keyBaseScale = key.localScale;
            if (bodyRenderer != null) bodyRenderer.color = activeColor;
            Patrol = new PatrolState(this);
            Chase = new ChaseState(this);
            Hit = new HitState(this);
            WindDown = new WindDownState(this);
            Return = new ReturnState(this);
        }

        void Start() => ChangeState(Patrol);
        void Update(){
            var gm = GameManager.Instance;
            if (gm != null && gm.IsLevelComplete) return;
            Current?.Tick(Time.deltaTime);
            Animate();
        }

        void FixedUpdate(){
            var gm = GameManager.Instance;
            if (gm != null && gm.IsLevelComplete) { Stop(); return; }
            Current?.FixedTick(Time.fixedDeltaTime);
        }

        public void ChangeState(EnemyState next){
            Current?.Exit();
            Current = next;
            Current.Enter();
        }

        public ToyController FindNearestToy(float range){
            var gm = GameManager.Instance;
            if (gm == null) return null;
            ToyController best = null;
            float bestDistance = range;
            foreach (var toy in gm.toys){
                if (toy == null) continue;
                Vector2 d = toy.transform.position - transform.position;
                if (Mathf.Abs(d.y) > maxHeightDifference) continue;
                float distance = d.magnitude;
                if (distance <= bestDistance){
                    best = toy;
                    bestDistance = distance;
                }
            }
            return best;
        }

        public bool Walk(int direction, float speed){
            if (direction != 0) Facing = direction;
            Vector2 v = Body.GetVelocity();
            if (direction == 0 || !HasGroundAhead(direction)){
                v.x = Mathf.MoveTowards(v.x, 0f, 30f * Time.fixedDeltaTime);
                Body.SetVelocity(v);
                return direction == 0;
            }
            v.x = direction * speed;
            Body.SetVelocity(v);
            return true;
        }

        public void Stop(){
            Vector2 v = Body.GetVelocity();
            v.x = 0f;
            Body.SetVelocity(v);
        }

        public bool HasGroundAhead(int direction){
            Bounds b = box.bounds;
            Vector2 origin = new Vector2(direction > 0 ? b.max.x + 0.05f : b.min.x - 0.05f, b.min.y + 0.05f);
            rayHits.Clear();
            int count = Physics2D.Raycast(origin, Vector2.down, solidOnly, rayHits, 0.6f);
            for (int i = 0; i < count; i++)
                if (rayHits[i].collider != box) return true;
            return false;
        }

        public void SetWoundDown(bool woundDown){
            Body.mass = woundDown ? windDownMass : normalMass;
            if (bodyRenderer != null) bodyRenderer.color = woundDown ? woundDownColor : activeColor;
        }

        public void SetHome(Vector2 position) => Home = position;
        public void ResetToHome(){
            transform.position = spawnPoint;
            Body.position = spawnPoint;
            Body.SetVelocity(Vector2.zero);
            Home = spawnPoint;
            ChangeState(Patrol);
        }

        void OnCollisionEnter2D(Collision2D collision) => TryHit(collision.collider);
        void OnCollisionStay2D(Collision2D collision) => TryHit(collision.collider);
        void TryHit(Collider2D other){
            if (!(Current is PatrolState || Current is ChaseState)) return;
            var toy = other.GetComponentInParent<ToyController>();
            if (toy == null || toy.IsInvulnerable) return;
            toy.TakeHit(transform.position);
            Target = toy;
            ChangeState(Hit);
        }

        void Animate(){
            if (key != null && animator != null){
                animator.speed = KeySpinSpeed / 360f;
                key.localScale = new Vector3(keyBaseScale.x * Mathf.Cos(animKey * Mathf.Deg2Rad), keyBaseScale.y, 1f);
            }
            else if (key != null){
                keyTurn += KeySpinSpeed * Time.deltaTime;
                key.localScale = new Vector3(keyBaseScale.x * Mathf.Cos(keyTurn * Mathf.Deg2Rad), keyBaseScale.y, 1f);
            }
            if (body != null){
                float speed = Mathf.Abs(Body.GetVelocity().x);
                float hop = speed > 0.1f ? Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.08f : 0f;
                body.localPosition = new Vector3(0f, hop, 0f);
                body.localScale = new Vector3(bodyBaseScale.x * Facing, bodyBaseScale.y, 1f);
            }
        }

        void LateUpdate(){
            if (stateLabel == null) return;
            bool show = showStateLabel && Current != null;
            var box = stateLabel.transform.parent.gameObject;
            if (box.activeSelf != show) box.SetActive(show);
            if (show && stateLabel.text != Current.Name) stateLabel.text = Current.Name;
        }

        void OnDrawGizmosSelected(){
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, detectRange);
            Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, loseRange);
            Vector3 home = Application.isPlaying ? (Vector3)Home : transform.position;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(home + Vector3.left * patrolDistance, home + Vector3.right * patrolDistance);
        }
    }
}
