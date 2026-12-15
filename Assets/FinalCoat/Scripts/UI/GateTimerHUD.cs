using UnityEngine;
using UnityEngine.UI;

namespace FinalCoat{
    public class GateTimerHUD : MonoBehaviour{
        public PuzzleGate gate;
        public GameObject panel;
        public Image[] pips;
        public Text label;
        public RectTransform timerFill;
        public Image timerFillImage;
        public Color offColor = new Color(0.75f, 0.28f, 0.28f);
        public Color waitColor = new Color(0.95f, 0.72f, 0.2f);
        public Color readyColor = new Color(0.35f, 0.88f, 0.45f);
        public Color urgentColor = new Color(0.95f, 0.3f, 0.25f);
        public float showNearDistance = 17f;

        void Update(){
            if (gate == null || panel == null) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.InMenu || gm.IsPaused || gm.IsLevelComplete){
                if (panel.activeSelf) panel.SetActive(false);
                return;
            }
            bool anyNearBeforeGate = false;
            if (gm.toys != null){
                float gx = gate.transform.position.x;
                foreach (var toy in gm.toys){
                    if (toy == null) continue;
                    float x = toy.transform.position.x;
                    if (x >= gx - showNearDistance && x <= gx + 1f){
                        anyNearBeforeGate = true;
                        break;
                    }
                }
            }
            bool show = gate.IsOpen || gate.HeldCount > 0 || anyNearBeforeGate;
            if (panel.activeSelf != show) panel.SetActive(show);
            if (!show) return;

            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.time * 8f);
            float remaining = gate.LatchRemaining;
            float norm = gate.latchSeconds > 0.01f ? Mathf.Clamp01(remaining / gate.latchSeconds) : (gate.IsOpen ? 1f : 0f);
            bool urgent = gate.IsOpen && !gate.BothHeld && gate.latchSeconds > 0f && remaining <= 2.5f;

            if (pips != null){
                for (int i = 0; i < pips.Length; i++){
                    var pip = pips[i];
                    if (pip == null) continue;
                    bool pressed = gate.linkedPlates != null && i < gate.linkedPlates.Length && gate.linkedPlates[i] != null && gate.linkedPlates[i].IsPressed;
                    if (gate.IsOpen) pip.color = urgent && Mathf.Repeat(Time.time * 6f, 1f) < 0.5f ? urgentColor : readyColor;
                    else if (pressed) pip.color = readyColor;
                    else if (gate.HeldCount > 0) pip.color = Color.Lerp(offColor, waitColor, pulse);
                    else pip.color = offColor;
                }
            }

            if (timerFill != null){
                float fill = gate.IsOpen ? norm : 0f;
                timerFill.anchorMax = new Vector2(fill, 1f);
            }
            if (timerFillImage != null){
                timerFillImage.color = !gate.IsOpen ? waitColor
                    : urgent ? Color.Lerp(urgentColor, Color.white, Mathf.Repeat(Time.time * 6f, 1f))
                    : norm < 0.5f ? waitColor : readyColor;
            }

            if (label != null){
                if (gate.IsOpen){
                    if (gate.latchSeconds > 0f){
                        label.text = gate.BothHeld
                            ? $"BOTH PRESSED! GATE OPEN — {gate.latchSeconds:0}s TIMER ARMED (RUN!)"
                            : $"GATE OPEN — CLOSING IN {remaining:0.0}s!";
                        label.color = urgent ? urgentColor : readyColor;
                    }
                    else{
                        label.text = "GATE OPEN!";
                        label.color = readyColor;
                    }
                }
                else if (gate.HeldCount > 0){
                    label.text = $"{gate.HeldCount}/{gate.platesRequired} PRESSED — PRESS BOTH AT ONCE TO START {gate.latchSeconds:0}s TIMER!";
                    label.color = waitColor;
                }
                else{
                    label.text = gate.latchSeconds > 0f
                        ? $"GATE LOCKED — PRESS BOTH BUTTONS AT ONCE ({gate.latchSeconds:0}s TIMER)"
                        : "GATE LOCKED — PRESS BOTH BUTTONS AT ONCE";
                    label.color = new Color(0.95f, 0.91f, 0.84f);
                }
            }
        }
    }
}
