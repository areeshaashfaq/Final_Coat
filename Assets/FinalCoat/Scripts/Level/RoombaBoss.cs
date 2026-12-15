using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FinalCoat{
    // Boss: chases toys, performs bumper dashes in later phases, telegraphs a suction cone,
    // and SUCKS everything in front of it towards its mouth.
    // Getting the ClogBlock into the mouth while it sucks clogs it. Clog it maxHealth times to win.
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class RoombaBoss : MonoBehaviour{
        public enum Phase { Dormant, WakeUp, Chase, DashTelegraph, Dash, Telegraph, Suck, Recover, Stunned, Defeated }

        [Header("Fight")]
        public int maxHealth = 3;
        public float activateX = 62f;
        public float minX = 63.5f;
        public float maxX = 87.5f;
        public int clogBonus = 40;
        public float blockRespawnDelay = 1.4f;

        [Header("Wake & Chase")]
        public float wakeUpTime = 0.85f;
        public float chaseSpeed = 3.4f;
        public float speedUpPerClog = 0.7f;
        public float chaseTime = 4.2f;
        public float chaseTimeDownPerClog = 0.55f;
        public float acceleration = 18f;
        public float hitPause = 0.6f;

        [Header("Bumper Dash (after 1st clog)")]
        public float dashTelegraphTime = 0.55f;
        public float dashTime = 1.45f;
        public float dashSpeed = 10.5f;
        public float dashSpeedUpPerClog = 1.5f;

        [Header("Suck")]
        public float telegraphTime = 1.35f;
        public float suckTime = 5.2f;
        public float suckTimeUpPerClog = 0.7f;
        public float suckRange = 12f;
        public float pullAccel = 105f;
        public float pullFalloff = 0.55f;
        public float pullUpPerClog = 0.16f;
        public float maxPullSpeed = 6.2f;
        public float blockPullScale = 0.95f;
        public float zoneTop = 2.4f;

        [Header("After")]
        public float recoverTime = 1f;
        public float stunTime = 2.8f;

        [Header("References")]
        public ClogBlock block;
        public GameObject exitToReveal;
        public LevelExit exitDoor;
        public Transform visual;
        public SpriteRenderer lamp;
        public SpriteRenderer[] visorEyes;
        public Transform wheelL;
        public Transform wheelR;
        public Transform sweeperBrush;
        public SpriteRenderer[] clogChunks;
        public SpriteRenderer[] streaks;
        public SpriteRenderer suctionCone;
        public GameObject suctionPreview;
        public SpriteRenderer[] previewArrows;

        [Header("UI")]
        public bool showStateLabel = true;
        public Text stateLabel;
        public GameObject bossHudRoot;
        public Image[] healthPips;
        public Text phaseHudText;

        public Phase Current { get; private set; } = Phase.Dormant;
        public int Health { get; private set; }

        Rigidbody2D rb;
        BoxCollider2D box;
        int facing = -1;
        float phaseTime;
        float hitUntil;
        int cycleCount;
        float brushTurn;
        float wheelAngle;
        float ledgeCampTime;
        int patrolDir = -1;
        Vector3 visualBaseScale = Vector3.one;
        Vector3 brushBaseScale = Vector3.one;
        ContactFilter2D solidOnly;
        readonly List<Collider2D> overlaps = new List<Collider2D>(16);
        readonly HashSet<Rigidbody2D> pulled = new HashSet<Rigidbody2D>();

        int Clogs => maxHealth - Health;
        float CurrentChaseTime => Mathf.Max(2.4f, chaseTime - chaseTimeDownPerClog * Clogs);
        float CurrentSuckTime => suckTime + suckTimeUpPerClog * Clogs;
        Vector2 IntakePoint => (Vector2)transform.position + new Vector2(facing * (box.size.x * 0.5f + 0.1f), -box.size.y * 0.5f + 0.45f);

        void Awake(){
            rb = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            rb.freezeRotation = true;
            // The boss should push light props during a chase instead of behaving
            // like a 40 kg immovable wall. Keep fast movement on continuous collision.
            rb.mass = Mathf.Min(rb.mass, 7f);
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            Health = maxHealth;
            solidOnly = new ContactFilter2D { useTriggers = false };
            if (visual != null) visualBaseScale = visual.localScale;
            if (sweeperBrush != null) brushBaseScale = sweeperBrush.localScale;
            if (exitDoor != null) exitDoor.SetBossLocked(true);
            else if (exitToReveal != null) exitToReveal.SetActive(false);
            if (clogChunks != null)
                foreach (var c in clogChunks)
                    if (c != null) c.enabled = false;
            if (streaks != null)
                foreach (var s in streaks)
                    if (s != null) s.enabled = false;
            if (suctionCone != null) suctionCone.enabled = false;
            if (suctionPreview != null) suctionPreview.SetActive(false);
            if (bossHudRoot != null) bossHudRoot.SetActive(false);
            ApplyFacing();
        }

        void Update(){
            var gm = GameManager.Instance;
            if (gm == null || gm.IsLevelComplete || gm.InMenu){
                Animate();
                UpdateUI(gm);
                return;
            }
            phaseTime += Time.deltaTime;
            switch (Current){
                case Phase.Dormant:
                    foreach (var toy in gm.toys){
                        if (toy != null && toy.transform.position.x > activateX){
                            GameEvents.RaiseNotice("A giant ROOMBA powers up!");
                            SetPhase(Phase.WakeUp);
                            break;
                        }
                    }
                    break;
                case Phase.WakeUp:
                    if (phaseTime >= wakeUpTime) SetPhase(Phase.Chase);
                    break;
                case Phase.Chase:
                    if (phaseTime >= CurrentChaseTime){
                        cycleCount++;
                        bool shouldDash = Clogs >= 2 || (Clogs == 1 && (cycleCount % 2 == 1 || ledgeCampTime > 1.3f));
                        SetPhase(shouldDash ? Phase.DashTelegraph : Phase.Telegraph);
                    }
                    else if (Clogs >= 1 && ledgeCampTime > 1.6f){
                        SetPhase(Phase.DashTelegraph);
                    }
                    break;
                case Phase.DashTelegraph:
                    if (phaseTime >= dashTelegraphTime) SetPhase(Phase.Dash);
                    break;
                case Phase.Dash:
                    if (phaseTime >= dashTime) SetPhase(Phase.Telegraph);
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
            UpdateUI(gm);
        }

        void SetPhase(Phase next){
            if (block != null && next != Phase.Suck) block.SetSuctionHighlight(false);
            Current = next;
            phaseTime = 0f;
            ledgeCampTime = 0f;
            switch (next){
                case Phase.WakeUp:
                    FaceNearest();
                    break;
                case Phase.DashTelegraph:
                    FaceNearest();
                    GameEvents.RaiseNotice("Watch out! The Roomba is revving up for a DASH!");
                    break;
                case Phase.Telegraph:
                    FaceNearest();
                    GameEvents.RaiseNotice("Charging SUCTION! Hold (S / Down) or line up the purple block!");
                    break;
                case Phase.Suck:
                    if (block != null) block.SetSuctionHighlight(true);
                    GameEvents.RaiseNotice("SUCKING! Get the purple Clog Block into its mouth!");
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
                case Phase.Dash:
                    DashMove();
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
            float dy = target.transform.position.y - transform.position.y;
            int dir;
            if (dy > 1.6f && Mathf.Abs(dx) < 2.4f){
                ledgeCampTime += Time.fixedDeltaTime;
                if (transform.position.x <= minX + 1f) patrolDir = 1;
                else if (transform.position.x >= maxX - 1f) patrolDir = -1;
                dir = patrolDir;
            }
            else{
                ledgeCampTime = Mathf.Max(0f, ledgeCampTime - Time.fixedDeltaTime);
                dir = Mathf.Abs(dx) < 0.35f ? 0 : (dx > 0f ? 1 : -1);
            }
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

        void DashMove(){
            float x = transform.position.x;
            if (x <= minX && facing < 0){
                facing = 1;
                ApplyFacing();
            }
            else if (x >= maxX && facing > 0){
                facing = -1;
                ApplyFacing();
            }
            float speed = dashSpeed + dashSpeedUpPerClog * Clogs;
            Vector2 v = rb.GetVelocity();
            v.x = Mathf.MoveTowards(v.x, facing * speed, acceleration * 2.4f * Time.fixedDeltaTime);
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
            Physics2D.OverlapBox(IntakePoint, new Vector2(1.8f, 1.8f), 0f, solidOnly, overlaps);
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
            int clogs = Clogs;
            if (clogChunks != null && clogs - 1 >= 0 && clogs - 1 < clogChunks.Length && clogChunks[clogs - 1] != null)
                clogChunks[clogs - 1].enabled = true;
            if (toucher != null) gm.AddPaint(toucher, clogBonus);
            GameEvents.RaiseNotice(toucher != null
                ? $"CLOGGED ({clogs}/{maxHealth})! Player {toucher.playerIndex + 1} gets +{clogBonus} paint"
                : $"CLOGGED ({clogs}/{maxHealth})!");
            if (Health <= 0){
                block.RespawnDelayed(999f);
                SetPhase(Phase.Defeated);
            }
            else{
                block.RespawnDelayed(blockRespawnDelay);
                SetPhase(Phase.Stunned);
            }
        }

        void Defeat(){
            rb.SetVelocity(Vector2.zero);
            if (block != null) block.SetSuctionHighlight(false);
            GameEvents.RaiseNotice("The Roomba is clogged for good! Rejoin and head to the exit!");
            if (exitDoor != null) exitDoor.SetBossLocked(false);
            if (exitToReveal != null && !exitToReveal.activeSelf) exitToReveal.SetActive(true);
        }

        void OnCollisionEnter2D(Collision2D collision) => TryHit(collision.collider);
        void OnCollisionStay2D(Collision2D collision) => TryHit(collision.collider);
        void TryHit(Collider2D other){
            if (Current != Phase.Chase && Current != Phase.Dash && Current != Phase.Telegraph && Current != Phase.Suck) return;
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
            visual.localScale = new Vector3(Mathf.Abs(visualBaseScale.x) * facing, visualBaseScale.y, visualBaseScale.z);
            if (suctionPreview != null){
                Vector3 ps = suctionPreview.transform.localScale;
                ps.x = Mathf.Abs(ps.x) * facing;
                suctionPreview.transform.localScale = ps;
            }
        }

        void Animate(){
            if (visual != null){
                float shake = 0f;
                float rumble = 0f;
                float tilt = 0f;
                if (Current == Phase.WakeUp){
                    shake = Mathf.Sin(Time.time * 40f) * 0.03f;
                    rumble = Mathf.Abs(Mathf.Sin(Time.time * 18f)) * 0.04f;
                }
                else if (Current == Phase.DashTelegraph){
                    shake = -facing * 0.08f + Mathf.Sin(Time.time * 80f) * 0.04f;
                    tilt = facing * 6f;
                }
                else if (Current == Phase.Dash){
                    tilt = -facing * 5f;
                    rumble = Mathf.Abs(Mathf.Sin(Time.time * 30f)) * 0.03f;
                }
                else if (Current == Phase.Telegraph){
                    float ramp = Mathf.Clamp01(phaseTime / Mathf.Max(0.1f, telegraphTime));
                    shake = Mathf.Sin(Time.time * 75f) * (0.03f + 0.05f * ramp);
                }
                else if (Current == Phase.Suck){
                    rumble = Mathf.Sin(Time.time * 42f) * 0.025f;
                }
                else if (Current == Phase.Stunned){
                    shake = Mathf.Sin(Time.time * 50f) * 0.05f;
                    tilt = Mathf.Sin(Time.time * 18f) * 4f;
                }
                else if (Current == Phase.Defeated){
                    tilt = -9f * facing;
                    rumble = -0.08f;
                }
                visual.localPosition = new Vector3(shake, rumble, 0f);
                visual.localRotation = Quaternion.Euler(0f, 0f, tilt);
            }

            float vx = rb != null ? rb.GetVelocity().x : 0f;
            wheelAngle -= vx * 120f * Time.deltaTime;
            if (wheelL != null) wheelL.localRotation = Quaternion.Euler(0f, 0f, wheelAngle);
            if (wheelR != null) wheelR.localRotation = Quaternion.Euler(0f, 0f, wheelAngle);

            if (sweeperBrush != null){
                float spinSpeed = Current == Phase.Suck ? 1500f
                    : Current == Phase.Dash ? 1200f
                    : Current == Phase.Chase ? 720f
                    : Current == Phase.Telegraph ? 900f : 0f;
                brushTurn += spinSpeed * Time.deltaTime;
                sweeperBrush.localScale = new Vector3(brushBaseScale.x * Mathf.Cos(brushTurn * Mathf.Deg2Rad), brushBaseScale.y, brushBaseScale.z);
            }

            Color lampCol = LampColour();
            if (lamp != null) lamp.color = lampCol;
            if (visorEyes != null){
                Color eyeCol = EyeColour();
                foreach (var eye in visorEyes)
                    if (eye != null) eye.color = eyeCol;
            }
            AnimateSuctionPreview();
            AnimateStreaks();
        }

        Color LampColour(){
            switch (Current){
                case Phase.WakeUp: return Color.Lerp(new Color(0.25f, 0.25f, 0.25f), new Color(1f, 0.45f, 0.2f), Mathf.Repeat(Time.time * 10f, 1f));
                case Phase.Chase: return Clogs >= 2 ? new Color(1f, 0.15f, 0.15f) : new Color(1f, 0.3f, 0.2f);
                case Phase.DashTelegraph: return Color.Lerp(new Color(1f, 0.4f, 0.1f), Color.white, Mathf.Repeat(Time.time * 14f, 1f));
                case Phase.Dash: return new Color(1f, 0.2f, 0.1f);
                case Phase.Telegraph: return Color.Lerp(new Color(1f, 0.85f, 0.2f), Color.white, Mathf.Repeat(Time.time * 8f, 1f));
                case Phase.Suck: return new Color(0.3f, 0.85f, 1f);
                case Phase.Recover: return new Color(1f, 0.6f, 0.2f);
                case Phase.Stunned: return Mathf.Repeat(Time.time * 6f, 1f) < 0.5f ? new Color(0.65f, 0.35f, 0.85f) : new Color(1f, 0.6f, 0.2f);
                case Phase.Defeated: return new Color(0.12f, 0.12f, 0.12f);
                default: return new Color(0.3f, 0.3f, 0.3f);
            }
        }

        Color EyeColour(){
            switch (Current){
                case Phase.Dormant: return new Color(0.18f, 0.18f, 0.2f);
                case Phase.WakeUp: return new Color(1f, 0.6f, 0.2f);
                case Phase.Chase: return Clogs >= 2 ? new Color(1f, 0.1f, 0.15f) : new Color(1f, 0.32f, 0.25f);
                case Phase.DashTelegraph:
                case Phase.Dash: return new Color(1f, 0.55f, 0.1f);
                case Phase.Telegraph: return new Color(1f, 0.9f, 0.25f);
                case Phase.Suck: return new Color(0.35f, 0.92f, 1f);
                case Phase.Stunned: return new Color(0.75f, 0.45f, 0.95f);
                case Phase.Defeated: return new Color(0.15f, 0.15f, 0.18f);
                default: return new Color(0.95f, 0.65f, 0.25f);
            }
        }

        void AnimateSuctionPreview(){
            if (suctionPreview == null) return;
            bool show = Current == Phase.Telegraph;
            if (suctionPreview.activeSelf != show) suctionPreview.SetActive(show);
            if (!show || previewArrows == null) return;
            float pulse = 0.45f + 0.45f * Mathf.Sin(Time.time * 14f);
            for (int i = 0; i < previewArrows.Length; i++){
                var sr = previewArrows[i];
                if (sr == null) continue;
                float t = Mathf.Repeat(Time.time * 1.4f + i / (float)previewArrows.Length, 1f);
                float dist = Mathf.Lerp(suckRange * 0.9f, 1.4f, t);
                sr.transform.localPosition = new Vector3(dist, 0.3f, 0f);
                Color c = sr.color;
                c.a = Mathf.Sin(t * Mathf.PI) * pulse;
                sr.color = c;
            }
        }

        void AnimateStreaks(){
            bool on = Current == Phase.Suck;
            if (suctionCone != null){
                suctionCone.enabled = on;
                if (on){
                    Color c = suctionCone.color;
                    c.a = 0.14f + 0.06f * Mathf.Sin(Time.time * 16f);
                    suctionCone.color = c;
                }
            }
            if (streaks == null) return;
            Vector2 intake = IntakePoint;
            float floorY = box.bounds.min.y;
            for (int i = 0; i < streaks.Length; i++){
                var s = streaks[i];
                if (s == null) continue;
                s.enabled = on;
                if (!on) continue;
                float t = Mathf.Repeat(Time.time * 1.35f + i / (float)streaks.Length, 1f);
                float x = Mathf.Lerp(intake.x + facing * suckRange, intake.x, t);
                float startY = floorY + 0.25f + (i % 4) * 0.55f;
                float y = Mathf.Lerp(startY, intake.y, t * 0.6f);
                s.transform.position = new Vector3(x, y, 0f);
                float len = Mathf.Lerp(0.9f, 0.35f, t);
                s.transform.localScale = new Vector3(len, 0.08f, 1f);
                var c = s.color;
                c.a = Mathf.Sin(t * Mathf.PI) * 0.85f;
                s.color = c;
            }
        }

        string PhaseName(){
            switch (Current){
                case Phase.WakeUp: return "Waking up!";
                case Phase.Chase: return Clogs >= 2 ? "Enraged!" : "Chasing";
                case Phase.DashTelegraph: return "Revving up!";
                case Phase.Dash: return "DASHING!";
                case Phase.Telegraph: return "Charging Suction!";
                case Phase.Suck: return "SUCKING!";
                case Phase.Recover: return "Catching breath...";
                case Phase.Stunned: return "Clogged!";
                case Phase.Defeated: return "Defeated!";
                default: return "Sleeping";
            }
        }

        void UpdateUI(GameManager gm){
            bool inMenuOrDone = gm != null && (gm.InMenu || gm.IsPaused || gm.IsLevelComplete);
            bool active = Current != Phase.Dormant;
            if (stateLabel != null){
                bool showWorld = showStateLabel && active && !inMenuOrDone;
                var labelBox = stateLabel.transform.parent != null ? stateLabel.transform.parent.gameObject : stateLabel.gameObject;
                if (labelBox.activeSelf != showWorld) labelBox.SetActive(showWorld);
                if (showWorld) stateLabel.text = PhaseName();
            }
            if (bossHudRoot != null){
                bool showHud = active && !inMenuOrDone && Current != Phase.Defeated;
                if (bossHudRoot.activeSelf != showHud) bossHudRoot.SetActive(showHud);
                if (showHud){
                    if (healthPips != null){
                        for (int i = 0; i < healthPips.Length; i++){
                            if (healthPips[i] == null) continue;
                            healthPips[i].color = i < Health
                                ? new Color(0.9f, 0.3f, 0.3f)
                                : new Color(0.45f, 0.25f, 0.55f, 0.45f);
                        }
                    }
                    if (phaseHudText != null){
                        phaseHudText.text = PhaseName().ToUpper();
                        phaseHudText.color = Current == Phase.Suck ? new Color(0.4f, 0.88f, 1f)
                            : Current == Phase.Telegraph || Current == Phase.DashTelegraph ? new Color(0.95f, 0.82f, 0.25f)
                            : Current == Phase.Stunned ? new Color(0.75f, 0.55f, 0.95f)
                            : new Color(0.95f, 0.91f, 0.84f);
                    }
                }
            }
        }

        void OnDrawGizmosSelected(){
            var b = GetComponent<BoxCollider2D>();
            if (b == null) return;
            float dir = Application.isPlaying ? facing : -1f;
            Vector2 intake = (Vector2)transform.position + new Vector2(dir * (b.size.x * 0.5f + 0.1f), -b.size.y * 0.5f + 0.45f);
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.6f);
            Gizmos.DrawWireCube(new Vector3(intake.x + dir * suckRange * 0.5f, transform.position.y - b.size.y * 0.5f + (zoneTop - 0.5f) * 0.5f, 0f), new Vector3(suckRange, zoneTop + 0.5f, 0f));
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(intake, new Vector3(1.8f, 1.8f, 0f));
            Gizmos.color = Color.red;
            Gizmos.DrawLine(new Vector3(minX, transform.position.y - 1f), new Vector3(minX, transform.position.y + 1f));
            Gizmos.DrawLine(new Vector3(maxX, transform.position.y - 1f), new Vector3(maxX, transform.position.y + 1f));
        }
    }
}
