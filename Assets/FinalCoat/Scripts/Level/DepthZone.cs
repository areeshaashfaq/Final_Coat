using UnityEngine;

namespace FinalCoat{
    public enum DepthLayer { Background, Midground, Foreground }

    [RequireComponent(typeof(Collider2D))]
    public class DepthZone : MonoBehaviour{
        public DepthLayer depth = DepthLayer.Background;
        public int priority = 1;
        public bool clearsCommittedRoute;

        void Reset() => GetComponent<Collider2D>().isTrigger = true;

        void OnTriggerEnter2D(Collider2D other){
            var toy = other.GetComponentInParent<ToyController>();
            if (toy == null) return;
            if (clearsCommittedRoute) toy.SetCommittedRoute(DepthLayer.Midground);
            toy.EnterDepthZone(this);
        }

        void OnTriggerStay2D(Collider2D other){
            var toy = other.GetComponentInParent<ToyController>();
            if (toy == null) return;
            if (clearsCommittedRoute && toy.CommittedRoute != DepthLayer.Midground)
                toy.SetCommittedRoute(DepthLayer.Midground);
            toy.EnterDepthZone(this);
        }

        void OnTriggerExit2D(Collider2D other){
            var toy = other.GetComponentInParent<ToyController>();
            if (toy != null) toy.ExitDepthZone(this);
        }
    }
}
