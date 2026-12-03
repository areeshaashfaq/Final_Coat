using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace FinalCoat{
    public class TutorialGuide : MonoBehaviour{
        public float fadeSpeed = 4f;
        public CanvasGroup group;
        public Text label;
        TutorialSign[] signs;
        int current = -1;
        int showing = -1;
        float alpha;
        int labelled = -1;
        void Start(){
            signs = FindObjectsByType<TutorialSign>(FindObjectsSortMode.None).OrderBy(s => s.transform.position.x).ToArray();
        }

        void Update(){
            var gm = GameManager.Instance;
            if (gm == null || gm.toys == null || signs == null) return;
            float lead = float.MinValue;
            foreach (var toy in gm.toys)
                if (toy != null) lead = Mathf.Max(lead, toy.transform.position.x);
            for (int i = signs.Length - 1; i >= 0; i--){
                if (signs[i].transform.position.x <= lead){
                    if (i > current) current = i;
                    break;
                }
            }
            bool hidden = gm.InMenu || gm.IsPaused || gm.IsLevelComplete;
            if (showing != current || hidden){
                alpha = Mathf.MoveTowards(alpha, 0f, Time.unscaledDeltaTime * fadeSpeed);
                if (alpha <= 0f && !hidden) showing = current;
            }
            else alpha = Mathf.MoveTowards(alpha, 1f, Time.unscaledDeltaTime * fadeSpeed);
            if (group != null) group.alpha = alpha;
            if (label != null && showing >= 0 && showing != labelled){
                labelled = showing;
                label.text = signs[showing].text;
            }
        }
    }
}
