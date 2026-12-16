using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FinalCoat{
    public class SettingsMenu : MonoBehaviour{
        public const string MasterKey = "MasterVolume";
        public const string MusicKey = "MusicVolume";
        public const string SfxKey = "SfxVolume";
        public const string FullscreenKey = "Fullscreen";
        public const string HelpKey = "ShowHelp";
        public static float Music => PlayerPrefs.GetFloat(MusicKey, 0.8f);
        public static float Sfx => PlayerPrefs.GetFloat(SfxKey, 0.8f);
        public GameObject panel;
        public Slider masterSlider;
        public Slider musicSlider;
        public Slider sfxSlider;
        public Toggle fullscreenToggle;
        public Toggle helpToggle;
        public PrototypeHUD hud;
        public Button openButton;
        public Button closeButton;
        public Button controlsButton;
        public ControlsMenu controls;
        public PauseMenu pauseMenu;
        public bool pausesGame;
        bool loading;
        public Selectable First => masterSlider;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ApplySaved(){
            AudioListener.volume = PlayerPrefs.GetFloat(MasterKey, 1f);
            // The saved window mode has to be re-applied on launch or the toggle only
            // lasts until the game is closed.
            if (PlayerPrefs.HasKey(FullscreenKey)) ApplyFullscreen(PlayerPrefs.GetInt(FullscreenKey) == 1);
        }

        public static void ApplyFullscreen(bool on){
            Screen.fullScreenMode = on ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            Screen.fullScreen = on;
        }
        void Awake(){
            if (masterSlider != null) masterSlider.onValueChanged.AddListener(v => Save(MasterKey, v));
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(v => Save(MusicKey, v));
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(v => Save(SfxKey, v));
            if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
            if (helpToggle != null) helpToggle.onValueChanged.AddListener(SetHelp);
            if (openButton != null) openButton.onClick.AddListener(Open);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (controlsButton != null) controlsButton.onClick.AddListener(OpenControls);
            Load();
        }

        public void Refresh() => Load();
        void Load(){
            loading = true;
            if (masterSlider != null) masterSlider.value = PlayerPrefs.GetFloat(MasterKey, 1f);
            if (musicSlider != null) musicSlider.value = Music;
            if (sfxSlider != null) sfxSlider.value = Sfx;
            if (fullscreenToggle != null) fullscreenToggle.isOn = PlayerPrefs.HasKey(FullscreenKey) ? PlayerPrefs.GetInt(FullscreenKey) == 1 : Screen.fullScreen;
            if (helpToggle != null) helpToggle.isOn = hud != null ? hud.showControls : PlayerPrefs.GetInt(HelpKey, 0) == 1;
            loading = false;
        }

        void Save(string key, float value){
            if (loading) return;
            PlayerPrefs.SetFloat(key, value);
            if (key == MasterKey) AudioListener.volume = value;
        }

        void SetFullscreen(bool on){
            if (loading) return;
            ApplyFullscreen(on);
            PlayerPrefs.SetInt(FullscreenKey, on ? 1 : 0);
            PlayerPrefs.Save();
        }

        void SetHelp(bool on){
            if (loading) return;
            PlayerPrefs.SetInt(HelpKey, on ? 1 : 0);
            if (hud != null) hud.showControls = on;
        }

        public void Open(){
            Load();
            if (panel == null) return;
            panel.SetActive(true);
            var gm = GameManager.Instance;
            if (pausesGame && gm != null && !gm.IsPaused) gm.SetPaused(true);
            if (EventSystem.current != null && First != null) EventSystem.current.SetSelectedGameObject(First.gameObject);
        }

        void OpenControls(){
            if (controls != null) controls.Open(panel, controlsButton);
        }

        public void Close(){
            if (controls != null) controls.Hide();
            if (pauseMenu != null){
                pauseMenu.ShowCard();
                return;
            }
            if (panel != null) panel.SetActive(false);
            var gm = GameManager.Instance;
            if (pausesGame && gm != null && gm.IsPaused) gm.SetPaused(false);
        }

        void Update(){
            if (!pausesGame || panel == null || !panel.activeSelf) return;
            var gm = GameManager.Instance;
            if (gm != null && !gm.IsPaused) panel.SetActive(false);
        }
    }
}
