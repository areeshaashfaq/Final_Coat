using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FinalCoat{
    [RequireComponent(typeof(Collider2D))]
    public class LevelExit : MonoBehaviour{
        public SpriteRenderer door;
        public GameObject lockOverlay;
        public bool bossLocked;
        public bool dropLoser;
        public float loserFallTime = 1.6f;
        public Color lockedColor = new Color(0.55f, 0.45f, 0.4f);
        public Color bossLockedColor = new Color(0.55f, 0.18f, 0.2f);
        public Color openColor = new Color(0.45f, 0.8f, 0.5f);
        readonly HashSet<ToyController> inside = new HashSet<ToyController>();
        bool bonusGiven;
        bool finishing;
        float lastHintTime = -10f;

        void Awake(){
            if (lockOverlay != null) lockOverlay.SetActive(bossLocked);
        }

        public void SetBossLocked(bool locked){
            bossLocked = locked;
            if (lockOverlay != null) lockOverlay.SetActive(locked);
            if (!locked) TryGiveBonus();
        }

        void OnTriggerEnter2D(Collider2D other){
            var toy = other.GetComponentInParent<ToyController>();
            var gm = GameManager.Instance;
            if (toy == null || gm == null) return;
            inside.Add(toy);
            if (bossLocked){
                if (Time.time - lastHintTime > 2.5f){
                    lastHintTime = Time.time;
                    GameEvents.RaiseNotice("The exit is locked! Defeat the Roomba boss first");
                }
                return;
            }
            TryGiveBonus(toy, gm);
        }

        void TryGiveBonus(ToyController preferred = null, GameManager gm = null){
            if (bonusGiven || bossLocked) return;
            if (gm == null) gm = GameManager.Instance;
            if (gm == null) return;
            ToyController winner = preferred;
            if (winner == null){
                foreach (var t in inside){
                    if (t != null) { winner = t; break; }
                }
            }
            if (winner == null) return;
            bonusGiven = true;
            gm.AddPaint(winner, gm.firstToExitBonus);
            GameEvents.RaiseNotice($"Player {winner.playerIndex + 1} reached the exit first: +{gm.firstToExitBonus} paint");
        }

        void OnTriggerExit2D(Collider2D other){
            var toy = other.GetComponentInParent<ToyController>();
            if (toy != null) inside.Remove(toy);
        }

        void Update(){
            var gm = GameManager.Instance;
            if (gm == null || gm.IsLevelComplete) return;
            if (door != null) door.color = bossLocked ? bossLockedColor : (gm.IsSolo ? lockedColor : openColor);
            if (bossLocked) return;
            if (inside.Count < gm.toys.Length) return;
            if (gm.IsSolo){
                if (Time.time - lastHintTime > 2.5f){
                    lastHintTime = Time.time;
                    GameEvents.RaiseNotice("The exit only opens for joined toys. Rejoin the strand!");
                }
                return;
            }
            if (finishing) return;
            finishing = true;
            StartCoroutine(Finish(gm));
        }

        IEnumerator Finish(GameManager gm){
            if (dropLoser){
                var winner = gm.MostPaintedToy();
                if (winner != null){
                    // Keep the shot on the winner rather than chasing the loser down.
                    var follow = Object.FindFirstObjectByType<CameraFollow>();
                    if (follow != null){
                        follow.SnapTo(winner.transform.position);
                        follow.Hold(loserFallTime + 2f);
                    }
                    if (gm.strand != null) gm.strand.TrySnap(winner, true);
                    foreach (var toy in gm.toys){
                        if (toy == null || toy == winner) continue;
                        foreach (var c in toy.GetComponentsInChildren<Collider2D>()) c.enabled = false;
                        GameEvents.RaiseNotice($"Player {toy.playerIndex + 1} had less paint and fell off!");
                    }
                    winner.Body.SetVelocity(new Vector2(0f, winner.jumpVelocity * 0.7f));
                    yield return new WaitForSeconds(loserFallTime);
                }
            }
            gm.CompleteLevel();
        }
    }
}
