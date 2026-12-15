using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FinalCoat{
    public class PressurePlate : MonoBehaviour{
        public PuzzleGate[] gates;
        public Transform button;
        public SpriteRenderer buttonRenderer;
        public Text hintLabel;
        public Vector2 detectSize = new Vector2(1.4f, 0.3f);
        [Header("Route Access")]
        public bool restrictToRoute;
        public DepthLayer requiredRoute = DepthLayer.Background;
        public float pressDepth = 0.06f;
        public Color idleColor = new Color(0.9f, 0.75f, 0.3f);
        public Color pressedColor = new Color(0.4f, 0.8f, 0.45f);
        public bool IsPressed { get; private set; }
        readonly List<Collider2D> results = new List<Collider2D>(8);
        ContactFilter2D solidOnly;
        float buttonRestY;
        void Awake(){
            solidOnly = new ContactFilter2D { useTriggers = false };
            if (button != null) buttonRestY = button.localPosition.y;
            ApplyVisual();
        }

        void Update(){
            if (hintLabel == null || gates == null || gates.Length == 0 || gates[0] == null) return;
            var gate = gates[0];
            if (gate.platesRequired <= 1) return;
            if (gate.IsOpen){
                if (gate.BothHeld){
                    hintLabel.text = gate.latchSeconds > 0f ? $"GO! ({gate.latchSeconds:0}s)" : "OPEN! GO!";
                    hintLabel.color = pressedColor;
                }
                else{
                    hintLabel.text = $"RUN! {gate.LatchRemaining:0.0}s";
                    hintLabel.color = gate.LatchRemaining <= 2.5f ? new Color(0.95f, 0.3f, 0.25f) : pressedColor;
                }
            }
            else if (IsPressed){
                hintLabel.text = $"HOLDING ({gate.HeldCount}/{gate.platesRequired})";
                hintLabel.color = pressedColor;
            }
            else if (gate.HeldCount > 0){
                hintLabel.text = "STEP HERE!\n(BOTH AT ONCE)";
                hintLabel.color = Color.Lerp(idleColor, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 8f));
            }
            else{
                hintLabel.text = gate.latchSeconds > 0f
                    ? $"HOLD BOTH ({gate.latchSeconds:0}s TIMER)"
                    : "HOLD BOTH AT ONCE";
                hintLabel.color = new Color(0.95f, 0.91f, 0.84f);
            }
        }

        void FixedUpdate(){
            Vector2 center = (Vector2)transform.position + new Vector2(0f, detectSize.y * 0.5f);
            results.Clear();
            Physics2D.OverlapBox(center, detectSize, 0f, solidOnly, results);
            bool pressed = false;
            foreach (var c in results){
                var body = c.attachedRigidbody;
                if (body == null || body.bodyType != RigidbodyType2D.Dynamic) continue;
                if (restrictToRoute){
                    var toy = c.GetComponentInParent<ToyController>();
                    if (toy == null || toy.CommittedRoute != requiredRoute) continue;
                }
                pressed = true;
                break;
            }
            if (pressed == IsPressed) return;
            IsPressed = pressed;
            if (gates != null)
                foreach (var g in gates)
                    if (g != null) g.SetHeld(this, pressed);
            ApplyVisual();
        }

        void OnDisable(){
            if (!IsPressed || gates == null) return;
            IsPressed = false;
            foreach (var g in gates)
                if (g != null) g.SetHeld(this, false);
        }

        void ApplyVisual(){
            if (button != null){
                Vector3 p = button.localPosition;
                p.y = buttonRestY - (IsPressed ? pressDepth : 0f);
                button.localPosition = p;
            }
            if (buttonRenderer != null) buttonRenderer.color = IsPressed ? pressedColor : idleColor;
        }

        void OnDrawGizmosSelected(){
            Gizmos.color = new Color(0.4f, 0.8f, 0.45f, 0.6f);
            Gizmos.DrawWireCube(transform.position + new Vector3(0f, detectSize.y * 0.5f, 0f), detectSize);
            if (gates == null) return;
            Gizmos.color = Color.red;
            foreach (var g in gates)
                if (g != null) Gizmos.DrawLine(transform.position, g.transform.position);
        }
    }
}
