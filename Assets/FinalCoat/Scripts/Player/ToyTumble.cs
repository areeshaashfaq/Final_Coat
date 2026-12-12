using UnityEngine;

namespace FinalCoat{
    [RequireComponent(typeof(ToyController))]
    public class ToyTumble : MonoBehaviour{
        public float spinSpeed = 540f;
        public float settleSpeed = 1440f;
        public bool stopOnLand = true;
        public float minAirTime = 0.2f;
        ToyController toy;
        float angle;
        float direction;
        float startTime;
        bool landed;
        void Awake(){
            toy = GetComponent<ToyController>();
            direction = toy.playerIndex % 2 == 0 ? -1f : 1f;
            angle = toy.visual != null ? toy.visual.localEulerAngles.z : 0f;
            startTime = Time.time;
        }

        void LateUpdate(){
            if (toy.visual == null) return;
            if (stopOnLand && !landed && toy.IsGrounded && Time.time - startTime > minAirTime) landed = true;
            if (landed){
                angle = Mathf.MoveTowardsAngle(angle, 0f, settleSpeed * Time.deltaTime);
                if (Mathf.Abs(Mathf.DeltaAngle(angle, 0f)) < 0.5f){
                    toy.visual.localRotation = Quaternion.identity;
                    Destroy(this);
                    return;
                }
            }
            else angle += spinSpeed * direction * Time.deltaTime;
            toy.visual.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
