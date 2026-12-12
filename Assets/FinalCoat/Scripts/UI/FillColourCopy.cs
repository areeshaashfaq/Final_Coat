using UnityEngine;
using UnityEngine.UI;

namespace FinalCoat{
    [RequireComponent(typeof(Image))]
    public class FillColourCopy : MonoBehaviour{
        public Image source;
        Image self;
        void Awake() => self = GetComponent<Image>();
        void LateUpdate(){
            if (source != null && self != null) self.color = source.color;
        }
    }
}
