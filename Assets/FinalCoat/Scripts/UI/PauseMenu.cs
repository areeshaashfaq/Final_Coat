using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FinalCoat{
    [DefaultExecutionOrder(-50)]
    public class PauseMenu : MonoBehaviour{
        public static PauseMenu Current { get; private set; }
        public GameObject panel;
        public Button openButton;
        public Button resumeButton;
        public Button restartButton;
        public Button settingsButton;
        public Button controlsButton;
        public Button menuButton;
        public Button quitButton;
        public SettingsMenu settings;
        public SettingsMenu sound;
        public ControlsMenu controls;
        public string menuScene = "MainMenu";
        bool SettingsOpen => settings != null && settings.panel != null && settings.panel.activeSelf;
        bool ControlsOpen => controls != null && controls.IsOpen;
        void Awake(){
            Current = this;
            if (openButton != null) openButton.onClick.AddListener(Open);
            if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
            if (restartButton != null) restartButton.onClick.AddListener(RestartLevel);
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
            if (controlsButton != null) controlsButton.onClick.AddListener(OpenControls);
            if (menuButton != null) menuButton.onClick.AddListener(ToMenu);
            if (quitButton != null) quitButton.onClick.AddListener(Quit);
            if (panel != null) panel.SetActive(false);
        }

        void OnDestroy(){
            if (Current == this) Current = null;
        }

        static bool CanPause(GameManager gm) => gm != null && !gm.InMenu && !gm.InTransition && !gm.IsLevelComplete;
        void Update(){
            var gm = GameManager.Instance;
            if (gm == null) return;
            bool pause = ToyInput.PausePressed;
            bool back = ToyInput.BackPressed;
            if (!gm.IsPaused){
                if (panel.activeSelf) panel.SetActive(false);
                if (pause && CanPause(gm)) Open();
                return;
            }
            if (ControlsOpen || (controls != null && controls.JustClosed)) return;
            if (SettingsOpen){
                if (back) ShowCard();
                else if (pause) Resume();
                return;
            }
            if (!panel.activeSelf) ShowCard();
            else if (pause || back) Resume();
        }

        public void Open(){
            var gm = GameManager.Instance;
            if (!CanPause(gm)) return;
            if (!gm.IsPaused) gm.SetPaused(true);
            ShowCard();
        }

        public void ShowCard(){
            if (controls != null) controls.Hide();
            if (settings != null && settings.panel != null) settings.panel.SetActive(false);
            if (sound != null) sound.Refresh();
            panel.SetActive(true);
            Select(resumeButton);
        }

        public void Resume(){
            if (controls != null) controls.Hide();
            if (settings != null && settings.panel != null) settings.panel.SetActive(false);
            panel.SetActive(false);
            var gm = GameManager.Instance;
            if (gm != null && gm.IsPaused) gm.SetPaused(false);
            Select(null);
        }

        void RestartLevel(){
            var gm = GameManager.Instance;
            if (gm == null) return;
            GameSettings.DropInNextScene = false;
            GameSettings.FromWindow = false;
            if (SceneManager.GetActiveScene().name == menuScene) GameSettings.SkipMenu = true;
            gm.Restart();
        }

        void OpenSettings(){
            if (settings == null) return;
            panel.SetActive(false);
            settings.Open();
        }

        void OpenControls(){
            if (controls != null) controls.Open(panel, controlsButton);
        }

        void ToMenu(){
            Time.timeScale = 1f;
            GameSettings.DropInNextScene = false;
            GameSettings.FromWindow = false;
            SceneManager.LoadScene(menuScene);
        }

        void Quit(){
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        static void Select(Selectable s){
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(s != null ? s.gameObject : null);
        }
    }
}
