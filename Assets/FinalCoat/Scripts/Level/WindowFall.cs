using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FinalCoat{
    [RequireComponent(typeof(Collider2D))]
    public class WindowFall : MonoBehaviour{
        public string nextSceneName = "Level3";
        public string titleText = "Level 3";
        public float fadeTime = 1f;
        public float holdTime = 1f;
        public Image fadeImage;
        public Text titleLabel;
        readonly HashSet<ToyController> inside = new HashSet<ToyController>();
        float startTime = -1f;
        bool loaded;
        void Reset() => GetComponent<Collider2D>().isTrigger = true;
        void OnTriggerEnter2D(Collider2D other){
            var toy = other.GetComponentInParent<ToyController>();
            if (toy != null) inside.Add(toy);
        }

        void OnTriggerExit2D(Collider2D other){
            var toy = other.GetComponentInParent<ToyController>();
            if (toy != null) inside.Remove(toy);
        }

        void Update(){
            if (startTime < 0f){
                var gm = GameManager.Instance;
                int needed = gm != null ? gm.toys.Length : 2;
                if (inside.Count < needed) return;
                startTime = Time.unscaledTime;
                foreach (var zone in FindObjectsByType<KillZone>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    zone.gameObject.SetActive(false);
                if (fadeImage != null){
                    fadeImage.color = new Color(0f, 0f, 0f, 0f);
                    fadeImage.gameObject.SetActive(true);
                }
                if (titleLabel != null) titleLabel.text = titleText;
                return;
            }
            float alpha = Mathf.Clamp01((Time.unscaledTime - startTime) / fadeTime);
            if (fadeImage != null) fadeImage.color = new Color(0f, 0f, 0f, alpha);
            if (titleLabel != null && alpha >= 1f && !titleLabel.gameObject.activeSelf) titleLabel.gameObject.SetActive(true);
            if (loaded || Time.unscaledTime - startTime < fadeTime + holdTime) return;
            loaded = true;
            if (Application.CanStreamedLevelBeLoaded(nextSceneName)){
                Time.timeScale = 1f;
                SceneManager.LoadScene(nextSceneName);
            }
            else Debug.LogWarning("Final Coat: scene '" + nextSceneName + "' is not in the build yet.");
        }
    }
}
