using UnityEngine;

namespace FinalCoat{
    public static class GameSettings{
        public const int PlayerCount = 2;
        public static bool DropInNextScene;
        public static bool FromWindow;
        public static bool SkipMenu;

        // ---- Audio ----------------------------------------------------------
        // One looping music source that survives scene loads, plus a shared 2D
        // source for one-shots like the jump. Both follow the Settings sliders.
        static AudioSource music;
        static AudioSource sfx;
        static AudioClip jumpClip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartAudio(){
            if (music != null) return;
            var go = new GameObject("Final Coat Audio");
            Object.DontDestroyOnLoad(go);
            music = go.AddComponent<AudioSource>();
            music.clip = Resources.Load<AudioClip>("Audio/music");
            music.loop = true;
            music.playOnAwake = false;
            music.spatialBlend = 0f;
            music.volume = SettingsMenu.Music;
            if (music.clip != null) music.Play();
            sfx = go.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;
            jumpClip = Resources.Load<AudioClip>("Audio/jump");
            go.AddComponent<AudioVolumeWatcher>();
        }

        public static void PlayJump(){
            if (sfx == null || jumpClip == null) return;
            sfx.pitch = Random.Range(0.94f, 1.06f);
            sfx.PlayOneShot(jumpClip, SettingsMenu.Sfx);
        }

        // Keeps the music in step with the Music slider while the game runs.
        class AudioVolumeWatcher : MonoBehaviour{
            void Update(){
                if (music != null) music.volume = SettingsMenu.Music;
            }
        }
        public static Animator Animate(GameObject go, string controller){
            var animator = go.GetComponent<Animator>();
            if (animator != null) return animator;
            var ctrl = Resources.Load<RuntimeAnimatorController>(controller);
            if (ctrl == null) return null;
            animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = ctrl;
            return animator;
        }
        const string ColourKey = "FinalCoat.Colour.P";
        public static readonly string[] ColourNames = { "Red", "Blue", "Yellow", "Green", "Purple", "Orange", "Pink", "Teal" };
        public static readonly Color[] Colours = {
            new Color(0.93f, 0.3f, 0.3f),
            new Color(0.25f, 0.5f, 0.95f),
            new Color(0.98f, 0.78f, 0.15f),
            new Color(0.3f, 0.75f, 0.35f),
            new Color(0.62f, 0.35f, 0.85f),
            new Color(0.98f, 0.55f, 0.2f),
            new Color(0.95f, 0.5f, 0.75f),
            new Color(0.2f, 0.72f, 0.72f)
        };
        public static int GetColourIndex(int player){
            int value = PlayerPrefs.GetInt(ColourKey + player, player);
            return Mathf.Clamp(value, 0, Colours.Length - 1);
        }

        public static Color GetColour(int player) => Colours[GetColourIndex(player)];
        public static string GetColourName(int player) => ColourNames[GetColourIndex(player)];
        public static void CycleColour(int player, int step){
            int next = GetColourIndex(player);
            for (int i = 0; i < Colours.Length; i++){
                next = (next + step + Colours.Length) % Colours.Length;
                if (!TakenByOther(player, next)) break;
            }
            PlayerPrefs.SetInt(ColourKey + player, next);
            PlayerPrefs.Save();
        }

        static bool TakenByOther(int player, int index){
            for (int other = 0; other < PlayerCount; other++)
                if (other != player && GetColourIndex(other) == index) return true;
            return false;
        }
    }
}
