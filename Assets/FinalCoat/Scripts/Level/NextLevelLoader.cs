using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FinalCoat{
    public class NextLevelLoader : MonoBehaviour{
        public string nextSceneName = "Level2";
        public float delay = 4f;
        public bool dropIntoNextLevel;
        public Text countdownText;
        float loadAt = -1f;
        int shownSecs = -1;
        void OnEnable() => GameEvents.LevelCompleted += OnLevelCompleted;
        void OnDisable() => GameEvents.LevelCompleted -= OnLevelCompleted;
        void OnLevelCompleted(){
            if (string.IsNullOrEmpty(nextSceneName)) return;
            loadAt = Time.unscaledTime + delay;
            if (countdownText != null) countdownText.gameObject.SetActive(true);
        }

        void Update(){
            if (loadAt < 0f) return;
            int secs = Mathf.CeilToInt(loadAt - Time.unscaledTime);
            if (countdownText != null && secs != shownSecs){
                shownSecs = secs;
                countdownText.text = $"Next level in {secs}...";
            }
            if (Time.unscaledTime < loadAt) return;
            loadAt = -1f;
            Time.timeScale = 1f;
            if (dropIntoNextLevel) GameSettings.DropInNextScene = true;
            SceneManager.LoadScene(nextSceneName);
        }
    }
}
