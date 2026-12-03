using UnityEngine;
using UnityEngine.UI;

namespace FinalCoat{
    public class HintLabel : MonoBehaviour{
        public string text = "JUMP TOGETHER!";
        public Text label;
        void Start(){
            if (label != null) label.text = text;
        }
    }
}
