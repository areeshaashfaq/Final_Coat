using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FinalCoat{
    // A solid gate that is open while enough linked PressurePlates are pressed.
    // platesRequired > 1 means several plates must be pressed at once.
    // latchSeconds keeps it open for a moment after the plates are released.
    [RequireComponent(typeof(BoxCollider2D))]
    public class PuzzleGate : MonoBehaviour{
        public SpriteRenderer sprite;
        public BoxCollider2D solid;
        public Color closedColor = new Color(0.85f, 0.35f, 0.35f);
        public Color openColor = new Color(0.45f, 0.85f, 0.5f, 0.25f);
        public int platesRequired = 1;
        public float latchSeconds;
        public string closedHint = "The gate is shut. Stand on a pressure plate to open it";
        // Held open while one toy is through and the other is not, so nobody gets shut out.
        // It closes again the moment both are inside.
        public bool stayOpenOnceCrossed = true;
        [Header("Indicators (optional)")]
        public PressurePlate[] linkedPlates;
        public SpriteRenderer[] plateLights;
        public LineRenderer[] wireLines;
        public Text statusLabel;
        public GameObject timerBarRoot;
        public Transform timerBarFill;
        public SpriteRenderer timerBarRenderer;
        public Color idleWireColor = new Color(0.55f, 0.25f, 0.25f, 0.85f);
        public Color waitColor = new Color(0.95f, 0.72f, 0.2f);
        public Color readyColor = new Color(0.35f, 0.88f, 0.45f);
        public Color urgentColor = new Color(0.95f, 0.3f, 0.25f);
        public bool IsOpen { get; private set; }
        public int HeldCount => holders.Count;
        public bool BothHeld => holders.Count >= platesRequired;
        public float LatchRemaining => IsOpen ? Mathf.Max(0f, latchUntil - Time.time) : 0f;
        public bool IsPlateHeld(PressurePlate plate) => plate != null && holders.Contains(plate);
        readonly HashSet<PressurePlate> holders = new HashSet<PressurePlate>();
        readonly List<Collider2D> blockedOverlaps = new List<Collider2D>(8);
        ContactFilter2D blockedFilter;
        float lastHintTime = -10f;
        float latchUntil;
        void Awake(){
            blockedFilter = new ContactFilter2D { useTriggers = Physics2D.queriesHitTriggers };
            if (solid == null) solid = GetComponent<BoxCollider2D>();
            if (sprite == null) sprite = GetComponent<SpriteRenderer>();
            Apply(false);
            UpdateIndicators();
        }

        public void SetHeld(PressurePlate plate, bool held){
            bool changed = held ? holders.Add(plate) : holders.Remove(plate);
            if (!changed) return;
            if (held && platesRequired > 1 && holders.Count < platesRequired)
                GameEvents.RaiseNotice($"{holders.Count} of {platesRequired} plates pressed! Press BOTH at the same time!");
            else if (held && platesRequired > 1 && holders.Count >= platesRequired && latchSeconds > 0f)
                GameEvents.RaiseNotice($"Both plates pressed! Gate open — {latchSeconds:0}s timer starts when you run!");
        }

        void Update(){
            SyncHeldPlates();
            bool want = holders.Count >= platesRequired;
            if (want) latchUntil = Time.time + latchSeconds;
            else if (IsOpen && Time.time < latchUntil) want = true;
            if (!want && IsOpen && Blocked()) want = true;
            if (stayOpenOnceCrossed){
                var gm = GameManager.Instance;
                int inside = 0, total = 0;
                if (gm != null && gm.toys != null){
                    foreach (var toy in gm.toys){
                        if (toy == null) continue;
                        total++;
                        if (toy.transform.position.x > transform.position.x + 1.2f) inside++;
                    }
                }
                if (total > 0){
                    if (inside > 0 && inside < total) want = true;
                    else if (inside == total) want = false;
                }
            }
            if (want != IsOpen) Apply(want);
            UpdateIndicators();
        }

        void SyncHeldPlates(){
            if (linkedPlates == null || linkedPlates.Length == 0) return;
            holders.Clear();
            foreach (var plate in linkedPlates)
                if (plate != null && plate.IsPressed) holders.Add(plate);
        }

        void Apply(bool open){
            IsOpen = open;
            if (solid != null) solid.enabled = !open;
            if (sprite != null) sprite.color = open ? openColor : closedColor;
        }

        void UpdateIndicators(){
            bool multi = platesRequired > 1;
            float remaining = LatchRemaining;
            float norm = latchSeconds > 0.01f ? Mathf.Clamp01(remaining / latchSeconds) : (IsOpen ? 1f : 0f);
            bool urgent = IsOpen && !BothHeld && latchSeconds > 0f && remaining <= 2.5f;
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 8f);

            if (plateLights != null){
                for (int i = 0; i < plateLights.Length; i++){
                    var light = plateLights[i];
                    if (light == null) continue;
                    bool pressed = linkedPlates != null && i < linkedPlates.Length && linkedPlates[i] != null && linkedPlates[i].IsPressed;
                    if (IsOpen && BothHeld) light.color = readyColor;
                    else if (IsOpen && !BothHeld) light.color = urgent && Mathf.Repeat(Time.time * 6f, 1f) < 0.5f ? urgentColor : readyColor;
                    else if (pressed) light.color = readyColor;
                    else if (HeldCount > 0) light.color = Color.Lerp(urgentColor, waitColor, pulse);
                    else light.color = urgentColor * 0.7f + new Color(0f, 0f, 0f, 0.3f);
                }
            }

            if (wireLines != null){
                for (int i = 0; i < wireLines.Length; i++){
                    var line = wireLines[i];
                    if (line == null) continue;
                    bool pressed = linkedPlates != null && i < linkedPlates.Length && linkedPlates[i] != null && linkedPlates[i].IsPressed;
                    Color c = (pressed || IsOpen) ? readyColor : (HeldCount > 0 ? Color.Lerp(idleWireColor, waitColor, 0.5f * pulse) : idleWireColor);
                    line.startColor = c;
                    line.endColor = c;
                }
            }

            if (timerBarRoot != null && latchSeconds > 0f){
                bool showBar = IsOpen || (multi && HeldCount > 0);
                if (timerBarRoot.activeSelf != showBar) timerBarRoot.SetActive(showBar);
                if (showBar && timerBarFill != null){
                    float fill = IsOpen ? norm : 0f;
                    timerBarFill.localScale = new Vector3(Mathf.Max(0.001f, fill), 1f, 1f);
                }
                if (showBar && timerBarRenderer != null){
                    timerBarRenderer.color = !IsOpen ? waitColor
                        : urgent ? Color.Lerp(urgentColor, Color.white, Mathf.Repeat(Time.time * 6f, 1f))
                        : norm < 0.5f ? waitColor : readyColor;
                }
            }

            if (statusLabel != null){
                if (IsOpen){
                    if (latchSeconds > 0f){
                        statusLabel.text = BothHeld
                            ? $"OPEN! GO! ({latchSeconds:0}s TIMER)"
                            : $"OPEN! {remaining:0.0}s";
                        statusLabel.color = urgent ? urgentColor : readyColor;
                    }
                    else{
                        statusLabel.text = "OPEN!";
                        statusLabel.color = readyColor;
                    }
                }
                else if (multi){
                    if (HeldCount > 0){
                        statusLabel.text = $"{HeldCount}/{platesRequired} — HOLD BOTH\nAT SAME TIME!";
                        statusLabel.color = waitColor;
                    }
                    else{
                        statusLabel.text = latchSeconds > 0f
                            ? $"PRESS BOTH AT ONCE\n({latchSeconds:0}s TIMER)"
                            : "PRESS BOTH AT ONCE";
                        statusLabel.color = new Color(0.95f, 0.91f, 0.84f);
                    }
                }
            }
        }

        bool Blocked(){
            Vector2 size = Vector2.Scale(solid.size, transform.lossyScale) * 0.9f;
            Vector2 center = transform.TransformPoint(solid.offset);
            blockedOverlaps.Clear();
            Physics2D.OverlapBox(center, size, 0f, blockedFilter, blockedOverlaps);
            foreach (var c in blockedOverlaps){
                if (c.isTrigger) continue;
                var body = c.attachedRigidbody;
                if (body != null && body.bodyType == RigidbodyType2D.Dynamic) return true;
            }
            return false;
        }

        void OnCollisionEnter2D(Collision2D collision){
            if (IsOpen || collision.collider.GetComponentInParent<ToyController>() == null) return;
            if (Time.time - lastHintTime < 4f) return;
            lastHintTime = Time.time;
            GameEvents.RaiseNotice(closedHint);
        }
    }
}
