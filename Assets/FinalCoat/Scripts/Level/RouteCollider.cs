using System.Collections.Generic;
using UnityEngine;

namespace FinalCoat{
    // Marks platform/obstacle colliders as belonging strictly to the Background or Foreground split route
    // so committed players stay separated on their chosen path.
    public class RouteCollider : MonoBehaviour{
        public static readonly List<RouteCollider> All = new List<RouteCollider>();
        public DepthLayer route = DepthLayer.Background;
        public Collider2D[] colliders;

        void Awake(){
            if (colliders == null || colliders.Length == 0)
                colliders = GetComponentsInChildren<Collider2D>(true);
        }

        void OnEnable(){
            if (!All.Contains(this)) All.Add(this);
        }

        void OnDisable() => All.Remove(this);
    }
}
