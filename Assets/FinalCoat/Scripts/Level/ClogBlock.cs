using UnityEngine;

namespace FinalCoat{
    // The block that has to be sucked into the roomba to clog it.
    // Remembers which toy touched it last so that toy can get the paint bonus.
    [RequireComponent(typeof(Rigidbody2D))]
    public class ClogBlock : MonoBehaviour{
        public SpriteRenderer glowRing;
        public ToyController LastToucher { get; private set; }
        Respawnable respawn;
        Rigidbody2D rb;
        Collider2D[] colliders;
        SpriteRenderer[] renderers;
        bool hiddenForRespawn;
        float respawnAt;
        float popTimer;
        bool suctionHighlight;
        Vector3 baseScale;

        void Awake(){
            respawn = GetComponent<Respawnable>();
            rb = GetComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            colliders = GetComponentsInChildren<Collider2D>(true);
            var mat = new PhysicsMaterial2D("ClogBlock (slide)") { friction = 0.12f, bounciness = 0.1f };
            foreach (var c in colliders)
                if (c != null && !c.isTrigger) c.sharedMaterial = mat;
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
            baseScale = transform.localScale;
            if (glowRing != null) glowRing.enabled = false;
        }

        void Update(){
            if (hiddenForRespawn){
                if (Time.time >= respawnAt){
                    hiddenForRespawn = false;
                    SetActiveState(true);
                    if (respawn != null) respawn.ResetToStart();
                    popTimer = 0.35f;
                }
                return;
            }
            if (popTimer > 0f){
                popTimer = Mathf.Max(0f, popTimer - Time.deltaTime);
                float k = 1f - popTimer / 0.35f;
                float s = k < 0.6f ? Mathf.Lerp(0.25f, 1.16f, k / 0.6f) : Mathf.Lerp(1.16f, 1f, (k - 0.6f) / 0.4f);
                transform.localScale = baseScale * s;
            }
            else if (transform.localScale != baseScale){
                transform.localScale = baseScale;
            }
            if (glowRing != null){
                glowRing.enabled = suctionHighlight;
                if (suctionHighlight){
                    Color c = glowRing.color;
                    c.a = 0.45f + 0.4f * Mathf.Sin(Time.time * 10f);
                    glowRing.color = c;
                }
            }
        }

        void OnCollisionEnter2D(Collision2D collision) => Track(collision.collider);
        void OnCollisionStay2D(Collision2D collision) => Track(collision.collider);
        void Track(Collider2D other){
            var toy = other.GetComponentInParent<ToyController>();
            if (toy != null) LastToucher = toy;
        }

        public void SetSuctionHighlight(bool active) => suctionHighlight = active;

        public void ResetBlock(){
            LastToucher = null;
            suctionHighlight = false;
            hiddenForRespawn = false;
            SetActiveState(true);
            if (respawn != null) respawn.ResetToStart();
        }

        public void RespawnDelayed(float delay){
            LastToucher = null;
            suctionHighlight = false;
            if (delay <= 0f){
                ResetBlock();
                return;
            }
            hiddenForRespawn = true;
            respawnAt = Time.time + delay;
            SetActiveState(false);
        }

        void SetActiveState(bool active){
            if (rb != null){
                rb.simulated = active;
                if (!active){
                    rb.SetVelocity(Vector2.zero);
                    rb.angularVelocity = 0f;
                }
            }
            if (colliders != null)
                foreach (var c in colliders)
                    if (c != null) c.enabled = active;
            if (renderers != null)
                foreach (var r in renderers)
                    if (r != null) r.enabled = active && r != glowRing;
        }
    }
}
