using UnityEngine;
using UnityEngine.InputSystem;

namespace FinalCoat{
    public class PromptIcons : ScriptableObject{
        public string[] keyNames;
        public Sprite[] keySprites;
        public Sprite[] padSprites;
        public Sprite stick;
        public Sprite escape;
        public Sprite f1;
        public Sprite start;
        static PromptIcons cached;
        public static PromptIcons Instance{
            get{
                if (cached == null) cached = Resources.Load<PromptIcons>("PromptIcons");
                return cached;
            }
        }

        public Sprite ForKey(Key key){
            if (keyNames == null) return null;
            string name = key.ToString();
            for (int i = 0; i < keyNames.Length && i < keySprites.Length; i++)
                if (keyNames[i] == name) return keySprites[i];
            return null;
        }

        public Sprite ForPad(PadButton button){
            int i = (int)button;
            return padSprites != null && i < padSprites.Length ? padSprites[i] : null;
        }
    }
}
