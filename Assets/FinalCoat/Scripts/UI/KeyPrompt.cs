using UnityEngine;
using UnityEngine.UI;

namespace FinalCoat{
    public class KeyPrompt : MonoBehaviour{
        public int player;
        public GameKey key;
        public bool pad;
        public Image icon;
        public Text fallback;
        public Color keyColour = new Color(0.03f, 0.09f, 0.2f);
        void OnEnable(){
            ToyInput.BindingsChanged += Refresh;
            Refresh();
        }

        void OnDisable() => ToyInput.BindingsChanged -= Refresh;
        public void Refresh(){
            var icons = PromptIcons.Instance;
            Sprite sprite = null;
            string label;
            if (pad){
                if (key == GameKey.Left || key == GameKey.Right){
                    sprite = icons != null ? icons.stick : null;
                    label = "Stick";
                }
                else{
                    var button = ToyInput.GetPad(player, key);
                    sprite = icons != null ? icons.ForPad(button) : null;
                    label = ToyInput.PadName(button);
                }
            }
            else{
                var k = ToyInput.GetKey(player, key);
                sprite = icons != null ? icons.ForKey(k) : null;
                label = ToyInput.KeyName(k);
            }
            if (icon != null){
                icon.sprite = sprite;
                icon.enabled = sprite != null;
                icon.color = pad && key != GameKey.Left && key != GameKey.Right ? Color.white : keyColour;
            }
            if (fallback != null){
                fallback.text = label;
                fallback.gameObject.SetActive(sprite == null);
            }
        }
    }
}
