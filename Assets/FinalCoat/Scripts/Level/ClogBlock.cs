using UnityEngine;

namespace FinalCoat{
    // The block that has to be sucked into the roomba to clog it.
    // Remembers which toy touched it last so that toy can get the paint bonus.
    [RequireComponent(typeof(Rigidbody2D))]
    public class ClogBlock : MonoBehaviour{
        public ToyController LastToucher { get; private set; }
        Respawnable respawn;
        void Awake() => respawn = GetComponent<Respawnable>();
        void OnCollisionEnter2D(Collision2D collision) => Track(collision.collider);
        void OnCollisionStay2D(Collision2D collision) => Track(collision.collider);
        void Track(Collider2D other){
            var toy = other.GetComponentInParent<ToyController>();
            if (toy != null) LastToucher = toy;
        }

        public void ResetBlock(){
            LastToucher = null;
            if (respawn != null) respawn.ResetToStart();
        }
    }
}
