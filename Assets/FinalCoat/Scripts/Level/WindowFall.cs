using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FinalCoat{
    [RequireComponent(typeof(Collider2D))]
    public class WindowFall : MonoBehaviour{
        public string nextSceneName = "Level3";
        public float fallTime = 0.35f;
        public float cutTime = 0.2f;
        public float blackTime = 0.1f;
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
                StartFall(gm);
                return;
            }
            float t = Time.unscaledTime - startTime;
            float alpha = Mathf.Clamp01((t - fallTime) / cutTime);
            if (fadeImage != null) fadeImage.color = new Color(0f, 0f, 0f, alpha);
            if (loaded || t < fallTime + cutTime + blackTime) return;
            loaded = true;
            if (Application.CanStreamedLevelBeLoaded(nextSceneName)){
                Time.timeScale = 1f;
                GameSettings.DropInNextScene = true;
                GameSettings.FromWindow = true;
                SceneManager.LoadScene(nextSceneName);
            }
            else Debug.LogWarning("Final Coat: scene '" + nextSceneName + "' is not in the build yet.");
        }

        void StartFall(GameManager gm){
            startTime = Time.unscaledTime;
            foreach (var zone in FindObjectsByType<KillZone>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                zone.gameObject.SetActive(false);
            var follow = FindFirstObjectByType<CameraFollow>();
            if (follow != null) follow.Hold(5f);
            if (titleLabel != null) titleLabel.gameObject.SetActive(false);
            if (fadeImage != null){
                fadeImage.color = new Color(0f, 0f, 0f, 0f);
                fadeImage.gameObject.SetActive(true);
            }
            if (gm == null) return;
            gm.InTransition = true;
        }
    }
}
