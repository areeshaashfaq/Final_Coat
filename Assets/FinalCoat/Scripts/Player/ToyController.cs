using System.Collections.Generic;
using UnityEngine;

namespace FinalCoat{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class ToyController : MonoBehaviour{
        [Header("Identity")]
        public int playerIndex;
        public ControlScheme controls;
        public Color paintColor = Color.red;
        public bool useSavedColour = true;
        public Transform visual;
        [Header("Running")]
        public float moveSpeed = 7f;
        public float groundAcceleration = 70f;
        public float groundDeceleration = 80f;
        public float airAcceleration = 30f;
        [Header("Jumping")]
        public float jumpVelocity = 12.5f;
        public float fallGravityMultiplier = 1.6f;
        [Header("Strand button")]
        public float tapMaxDuration = 0.3f;
        public float snapHoldDuration = 1f;
        [Header("Hold on")]
        public float holdMass = 8f;
        [Header("Getting hit")]
        public float invulnerableTime = 1.2f;
        public float knockbackSpeed = 7f;
        [Header("Depth layers")]
        public float backgroundScale = 0.82f;
        public float foregroundScale = 1.18f;
        public Color backgroundTint = new Color(0.62f, 0.58f, 0.72f, 1f);
        public int backgroundOrderOffset = -16;
        public int foregroundOrderOffset = 20;
        public float depthBlendSpeed = 10f;
        public Rigidbody2D Body { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsHolding { get; private set; }
        public int Facing { get; private set; } = 1;
        public bool IsInvulnerable => Time.time < invulnerableUntil;
        public float SnapCharge => tugDown && !snapTriggered ? Mathf.Clamp01((Time.time - tugPressTime) / snapHoldDuration) : 0f;
        public DepthLayer CurrentDepth { get; private set; } = DepthLayer.Midground;
        public DepthLayer CommittedRoute { get; private set; } = DepthLayer.Midground;
        public Color DepthTint { get; private set; } = Color.white;
        public int DepthSortingOffset { get; private set; }
        BoxCollider2D box;
        float normalMass;
        float baseGravity;
        float moveInput;
        bool holdInput;
        bool jumpPressed;
        bool tugDown;
        bool snapTriggered;
        float tugPressTime;
        float invulnerableUntil;
        Vector3 visualBaseScale = Vector3.one;
        float squash;
        public float animStretch;
        Animator animator;
        SpriteRenderer[] visualRenderers;
        int[] baseSortingOrders;
        Color[] baseRendererColors;
        SpriteRenderer paintBodyRenderer;
        float currentDepthScale = 1f;
        readonly List<DepthZone> activeDepthZones = new List<DepthZone>(4);
        readonly List<Collider2D> overlapResults = new List<Collider2D>(8);
        ContactFilter2D solidOnly;
        void Awake(){
            animator = GameSettings.Animate(gameObject, "Anim/Toy");
            var toyPaint = GetComponent<ToyPaint>();
            if (toyPaint != null) paintBodyRenderer = toyPaint.body;
            if (visual != null){
                visualBaseScale = visual.localScale;
                visualRenderers = visual.GetComponentsInChildren<SpriteRenderer>();
                baseSortingOrders = new int[visualRenderers.Length];
                baseRendererColors = new Color[visualRenderers.Length];
                for (int i = 0; i < visualRenderers.Length; i++){
                    baseSortingOrders[i] = visualRenderers[i].sortingOrder;
                    baseRendererColors[i] = visualRenderers[i].color;
                }
            }
            if (useSavedColour) UseSavedColour();
            Body = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            Body.freezeRotation = true;
            Body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            normalMass = Body.mass;
            baseGravity = Body.gravityScale;
            box.sharedMaterial = new PhysicsMaterial2D("Toy (no friction)") { friction = 0f, bounciness = 0f };
            solidOnly = new ContactFilter2D { useTriggers = false };
        }

        public void UseSavedColour(){
            paintColor = GameSettings.GetColour(playerIndex);
            if (visual == null) return;
            var dot = visual.Find("Player Dot");
            if (dot != null && dot.TryGetComponent(out SpriteRenderer dotRenderer)){
                dotRenderer.color = paintColor;
                if (visualRenderers != null && baseRendererColors != null){
                    for (int i = 0; i < visualRenderers.Length; i++){
                        if (visualRenderers[i] == dotRenderer) baseRendererColors[i] = paintColor;
                    }
                }
            }
        }

        void Update(){
            var gm = GameManager.Instance;
            bool locked = gm != null && gm.InputLocked;
            moveInput = locked ? 0f : ToyInput.Horizontal(controls);
            holdInput = !locked && ToyInput.Held(controls, GameKey.Hold);
            if (moveInput != 0f) Facing = moveInput > 0f ? 1 : -1;
            if (!locked){
                if (ToyInput.Pressed(controls, GameKey.Jump)) jumpPressed = true;
                HandleStrandButton();
            }
            AnimateVisual();
        }

        void HandleStrandButton(){
            var strand = GameManager.Instance != null ? GameManager.Instance.strand : null;
            if (strand == null) return;
            if (ToyInput.Pressed(controls, GameKey.Tug)){
                tugDown = true;
                snapTriggered = false;
                tugPressTime = Time.time;
            }
            if (tugDown && !snapTriggered && !strand.IsSnapped && Time.time - tugPressTime >= snapHoldDuration){
                snapTriggered = true;
                strand.TrySnap(this);
            }
            if (tugDown && ToyInput.Released(controls, GameKey.Tug)){
                tugDown = false;
                bool wasTap = !snapTriggered && Time.time - tugPressTime <= tapMaxDuration;
                if (wasTap){
                    if (strand.IsSnapped) strand.TryRejoin(this);
                    else strand.Tug(this);
                }
            }
        }

        void FixedUpdate(){
            CheckGround();
            float dt = Time.fixedDeltaTime;
            Vector2 v = Body.GetVelocity();
            IsHolding = holdInput && IsGrounded;
            Body.mass = IsHolding ? holdMass : normalMass;
            Body.constraints = IsHolding
                ? RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation
                : RigidbodyConstraints2D.FreezeRotation;
            if (IsHolding){
                v.x = 0f;
            }
            else{
                float target = moveInput * moveSpeed;
                bool hasInput = Mathf.Abs(moveInput) > 0.01f;
                if (hasInput){
                    bool canSteer = IsGrounded
                        || Mathf.Sign(target) != Mathf.Sign(v.x)
                        || Mathf.Abs(v.x) < moveSpeed;
                    if (canSteer)
                        v.x = Mathf.MoveTowards(v.x, target, (IsGrounded ? groundAcceleration : airAcceleration) * dt);
                }
                else if (IsGrounded){
                    v.x = Mathf.MoveTowards(v.x, 0f, groundDeceleration * dt);
                }
            }
            if (jumpPressed && IsGrounded && !IsHolding){
                v.y = jumpVelocity;
                squash = 0.25f;
                Play("Jump");
                GameSettings.PlayJump();
            }
            jumpPressed = false;
            Body.gravityScale = v.y < 0f ? baseGravity * fallGravityMultiplier : baseGravity;
            Body.SetVelocity(v);
        }

        void CheckGround(){
            bool wasGrounded = IsGrounded;
            Bounds b = box.bounds;
            Vector2 center = new Vector2(b.center.x, b.min.y - 0.04f);
            Vector2 size = new Vector2(b.size.x * 0.85f, 0.08f);
            overlapResults.Clear();
            Physics2D.OverlapBox(center, size, 0f, solidOnly, overlapResults);
            IsGrounded = false;
            foreach (var c in overlapResults){
                if (c != box && !c.transform.IsChildOf(transform)){
                    IsGrounded = true;
                    break;
                }
            }
            if (IsGrounded && !wasGrounded && Body.GetVelocity().y <= 0.1f){
                squash = -0.22f;
                Play("Land");
            }
        }

        public void TakeHit(Vector2 fromPosition){
            var gm = GameManager.Instance;
            if (IsInvulnerable || gm == null || gm.IsLevelComplete) return;
            invulnerableUntil = Time.time + invulnerableTime;
            Vector2 away = (Vector2)transform.position - fromPosition;
            away.x = Mathf.Abs(away.x) < 0.01f ? Facing * -1f : away.x;
            away.y = Mathf.Max(away.y, 0.6f);
            Body.SetVelocity(away.normalized * knockbackSpeed);
            squash = -0.3f;
            Play("Hit");
            gm.OnToyHit(this);
        }

        public void Teleport(Vector2 position){
            transform.position = position;
            Body.position = position;
            Body.SetVelocity(Vector2.zero);
            invulnerableUntil = Time.time + invulnerableTime;
            activeDepthZones.Clear();
            SetCommittedRoute(DepthLayer.Midground);
            OneWayBarrier.UnlockAllFor(this);
        }

        public void SetCommittedRoute(DepthLayer route){
            // Once a player has crossed the split, only the merge/respawn may clear
            // their choice. Crossing the other entrance can never switch routes.
            if (CommittedRoute != DepthLayer.Midground && route != DepthLayer.Midground && route != CommittedRoute)
                return;
            CommittedRoute = route;
            if (box != null){
                for (int i = 0; i < RouteCollider.All.Count; i++){
                    var rc = RouteCollider.All[i];
                    if (rc == null || rc.colliders == null) continue;
                    bool ignore = route != DepthLayer.Midground && rc.route != route;
                    foreach (var c in rc.colliders)
                        if (c != null) Physics2D.IgnoreCollision(box, c, ignore);
                }
            }
            RefreshDepth();
        }

        public void EnterDepthZone(DepthZone zone){
            if (zone == null || activeDepthZones.Contains(zone)) return;
            activeDepthZones.Add(zone);
            RefreshDepth();
        }

        public void ExitDepthZone(DepthZone zone){
            if (zone == null) return;
            if (activeDepthZones.Remove(zone)) RefreshDepth();
        }

        void RefreshDepth(){
            DepthLayer next = CommittedRoute;
            if (next == DepthLayer.Midground){
                int bestPriority = int.MinValue;
                for (int i = activeDepthZones.Count - 1; i >= 0; i--){
                    var z = activeDepthZones[i];
                    if (z == null || !z.isActiveAndEnabled){
                        activeDepthZones.RemoveAt(i);
                        continue;
                    }
                    if (z.priority >= bestPriority){
                        bestPriority = z.priority;
                        next = z.depth;
                    }
                }
            }
            if (next == CurrentDepth) return;
            CurrentDepth = next;
            DepthSortingOffset = next == DepthLayer.Background ? backgroundOrderOffset
                : next == DepthLayer.Foreground ? foregroundOrderOffset : 0;
            if (visualRenderers != null && baseSortingOrders != null){
                for (int i = 0; i < visualRenderers.Length; i++){
                    if (visualRenderers[i] != null)
                        visualRenderers[i].sortingOrder = baseSortingOrders[i] + DepthSortingOffset;
                }
            }
        }

        void Play(string trigger){
            if (animator != null && animator.runtimeAnimatorController != null) animator.SetTrigger(trigger);
        }

        void AnimateVisual(){
            if (visual == null) return;
            float targetScale = CurrentDepth == DepthLayer.Background ? backgroundScale
                : CurrentDepth == DepthLayer.Foreground ? foregroundScale : 1f;
            Color targetTint = CurrentDepth == DepthLayer.Background ? backgroundTint : Color.white;
            currentDepthScale = Mathf.Lerp(currentDepthScale, targetScale, Time.deltaTime * depthBlendSpeed);
            DepthTint = Color.Lerp(DepthTint, targetTint, Time.deltaTime * depthBlendSpeed);
            squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 1.5f);
            float s = IsHolding ? -0.15f : animator != null ? animStretch : squash;
            bool running = IsGrounded && Mathf.Abs(moveInput) > 0.01f;
            float wobble = running ? Mathf.Sin(Time.time * 18f) * 0.05f : Mathf.Sin(Time.time * 3f) * 0.02f;
            visual.localScale = new Vector3(visualBaseScale.x * currentDepthScale * (1f - s) * Facing, visualBaseScale.y * currentDepthScale * (1f + s + wobble), 1f);
            visual.localRotation = Quaternion.Euler(0f, 0f, IsGrounded ? 0f : -moveInput * 8f);
            if (visualRenderers != null){
                bool show = !IsInvulnerable || Mathf.Repeat(Time.time, 0.34f) < 0.26f;
                for (int i = 0; i < visualRenderers.Length; i++){
                    var r = visualRenderers[i];
                    if (r == null) continue;
                    r.enabled = show;
                    if (r != paintBodyRenderer && baseRendererColors != null)
                        r.color = baseRendererColors[i] * DepthTint;
                }
            }
        }

        void OnDrawGizmosSelected(){
            var b = GetComponent<BoxCollider2D>();
            if (b == null) return;
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(new Vector3(b.bounds.center.x, b.bounds.min.y - 0.04f), new Vector3(b.bounds.size.x * 0.85f, 0.08f));
        }
    }
}
