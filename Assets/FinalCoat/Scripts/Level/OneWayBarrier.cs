using System.Collections.Generic;
using UnityEngine;

namespace FinalCoat{
    // Lets each toy pass through in allowDirection, then locks behind that individual toy
    // so they cannot turn back once they commit to a split path.
    [RequireComponent(typeof(BoxCollider2D))]
    public class OneWayBarrier : MonoBehaviour{
        public static readonly List<OneWayBarrier> All = new List<OneWayBarrier>();
        public Vector2 allowDirection = Vector2.right;
        public DepthLayer commitRoute = DepthLayer.Midground;
        public bool allowReturnForCommittedRoute;
        public float lockOffset = 0.55f;
        public SpriteRenderer visual;
        public Color openColor = new Color(0.95f, 0.78f, 0.28f, 0.22f);
        public Color lockedColor = new Color(0.9f, 0.3f, 0.28f, 0.65f);

        BoxCollider2D solidCol;
        readonly HashSet<ToyController> lockedToys = new HashSet<ToyController>();

        void Awake(){
            solidCol = GetComponent<BoxCollider2D>();
            solidCol.isTrigger = false;
            if (visual == null) visual = GetComponent<SpriteRenderer>();
            UpdateVisual();
        }

        void OnEnable(){
            if (!All.Contains(this)) All.Add(this);
        }

        void OnDisable() => All.Remove(this);

        public static void UnlockAllFor(ToyController toy){
            if (toy == null) return;
            for (int i = 0; i < All.Count; i++){
                if (All[i] != null) All[i].UnlockFor(toy);
            }
        }

        public void UnlockFor(ToyController toy){
            if (toy == null || solidCol == null) return;
            lockedToys.Remove(toy);
            var toyCol = toy.GetComponent<Collider2D>();
            if (toyCol != null) Physics2D.IgnoreCollision(solidCol, toyCol, true);
            UpdateVisual();
        }

        void FixedUpdate(){
            var gm = GameManager.Instance;
            if (gm == null || gm.toys == null || solidCol == null) return;
            Vector2 dir = allowDirection.sqrMagnitude > 0.001f ? allowDirection.normalized : Vector2.right;
            Vector2 origin = transform.position;
            foreach (var toy in gm.toys){
                if (toy == null) continue;
                var toyCol = toy.GetComponent<Collider2D>();
                if (toyCol == null) continue;
                if (allowReturnForCommittedRoute && toy.CommittedRoute == commitRoute){
                    bool wasLocked = lockedToys.Remove(toy);
                    Physics2D.IgnoreCollision(solidCol, toyCol, true);
                    if (wasLocked) UpdateVisual();
                    continue;
                }
                if (lockedToys.Contains(toy)){
                    Physics2D.IgnoreCollision(solidCol, toyCol, false);
                    continue;
                }
                float d = Vector2.Dot((Vector2)toy.transform.position - origin, dir);
                if (d > lockOffset){
                    lockedToys.Add(toy);
                    Physics2D.IgnoreCollision(solidCol, toyCol, false);
                    if (commitRoute != DepthLayer.Midground) toy.SetCommittedRoute(commitRoute);
                    UpdateVisual();
                }
                else{
                    Physics2D.IgnoreCollision(solidCol, toyCol, true);
                }
            }
        }

        void UpdateVisual(){
            if (visual != null) visual.color = lockedToys.Count > 0 ? lockedColor : openColor;
        }
    }
}
