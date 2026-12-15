using UnityEngine;
using System.Collections.Generic;

namespace FinalCoat{
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour{
        public SpriteRenderer flag;
        public Color inactiveColor = new Color(0.6f, 0.6f, 0.6f);
        public Color activeColor = new Color(0.3f, 0.8f, 0.4f);
        public bool restrictToRoute;
        public DepthLayer requiredRoute = DepthLayer.Background;
        public bool playerSpecific;
        bool reached;
        readonly HashSet<ToyController> reachedToys = new HashSet<ToyController>();
        void Awake(){
            if (flag != null) flag.color = inactiveColor;
        }

        void OnTriggerEnter2D(Collider2D other){
            var toy = other.GetComponentInParent<ToyController>();
            if (toy == null || (restrictToRoute && toy.CommittedRoute != requiredRoute)) return;
            if (playerSpecific){
                if (!reachedToys.Add(toy)) return;
            }
            else if (reached) return;
            if (GameManager.Instance == null) return;
            reached = true;
            if (playerSpecific) GameManager.Instance.SetCheckpoint(toy, transform.position, requiredRoute);
            else GameManager.Instance.SetCheckpoint(transform.position);
            if (flag != null) flag.color = activeColor;
        }
    }
}
