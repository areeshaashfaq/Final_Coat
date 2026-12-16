using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace FinalCoat{
    public class TutorialGuide : MonoBehaviour{
        public float fadeSpeed = 4f;
        // How long a hint stays on screen before it fades itself out. 0 keeps it up.
        public float holdSeconds = 4f;
        public CanvasGroup group;
        public Text title;
        public Text label;
        public GameObject keyRow;
        public KeyPrompt[] keyPrompts;
        public TutorialPointer pointer;
        public bool onlyCritical;
        public string titleHighlight = "#F2E8D6";
        public string bodyHighlight = "#E6B03E";
        TutorialSign[] signs;
        int current = -1;
        int showing = -1;
        float alpha;
        int labelled = -1;
        float popTime = -10f;
        int timedFrom = -2;
        float shownAt;
        Vector3 baseScale = Vector3.one;
        void Start(){
            signs = FindObjectsByType<TutorialSign>(FindObjectsSortMode.None).Where(s => !onlyCritical || s.critical).OrderBy(s => s.transform.position.x).ToArray();
            if (group != null) baseScale = group.transform.localScale;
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
            if (current != timedFrom){
                timedFrom = current;
                shownAt = Time.unscaledTime;
            }
            bool expired = holdSeconds > 0f && Time.unscaledTime - shownAt > holdSeconds;
            bool hidden = current < 0 || expired || gm.InMenu || gm.IsPaused || gm.IsLevelComplete || gm.InTransition;
            if (showing != current || hidden){
                alpha = Mathf.MoveTowards(alpha, 0f, Time.unscaledDeltaTime * fadeSpeed);
                if (alpha <= 0f && !hidden) showing = current;
            }
            else alpha = Mathf.MoveTowards(alpha, 1f, Time.unscaledDeltaTime * fadeSpeed);
            if (group != null){
                group.alpha = alpha;
                float t = Time.unscaledTime - popTime;
                float pop = t < 0.6f ? Mathf.Sin(t * 18f) * Mathf.Exp(-t * 6f) * 0.12f : 0f;
                group.transform.localScale = baseScale * (1f + pop);
            }
            if (showing >= 0 && showing != labelled) Show(signs[showing]);
            if (pointer != null) pointer.target = !hidden && showing >= 0 && showing == current ? signs[showing].pointAt : null;
        }

        void Show(TutorialSign sign){
            labelled = showing;
            popTime = Time.unscaledTime;
            Split(sign.text ?? "", out string head, out string body);
            if (title != null) title.text = Colour(head, titleHighlight);
            if (label != null){
                label.text = Colour(body, bodyHighlight);
                label.gameObject.SetActive(body.Length > 0);
            }
            if (keyRow != null) keyRow.SetActive(sign.showKeys);
            if (keyPrompts == null || !sign.showKeys) return;
            foreach (var prompt in keyPrompts){
                if (prompt == null) continue;
                prompt.key = sign.action;
                prompt.Refresh();
            }
        }

        static void Split(string text, out string head, out string body){
            text = text.Trim();
            int line = text.IndexOf('\n');
            if (line > 0){
                head = text.Substring(0, line).Trim();
                body = text.Substring(line + 1).Trim();
                return;
            }
            int cut = -1;
            for (int i = 0; i < text.Length - 1; i++){
                if ((text[i] == '.' || text[i] == '!') && text[i + 1] == ' '){
                    cut = i;
                    break;
                }
            }
            if (cut > 0){
                head = text.Substring(0, cut + 1).Trim();
                body = text.Substring(cut + 1).Trim();
            }
            else{
                head = text;
                body = "";
            }
        }

        static string Colour(string text, string colour){
            if (string.IsNullOrEmpty(text)) return text;
            return text.Replace("<b>", "<color=" + colour + ">").Replace("</b>", "</color>");
        }
    }
}
