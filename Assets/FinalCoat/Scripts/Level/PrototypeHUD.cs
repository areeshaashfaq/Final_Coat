using UnityEngine;
using UnityEngine.UI;

namespace FinalCoat{
    public class PrototypeHUD : MonoBehaviour{
        public bool showControls;
        public float controlsOnStart;
        public float noticeDuration = 3f;
        public string completeTitle = "LEVEL COMPLETE";
        public string completeMessage = "";
        public bool showWinner;
        public string joinedText = "Joined by the paint strand";
        public string snappedText = "STRAND SNAPPED: everyone is solo (bigger rewards, bigger losses)";
        public Color joinedColour = new Color(0f, 0f, 0f, 0.55f);
        public Color snappedColour = new Color(0.75f, 0.25f, 0.3f, 0.85f);
        [Header("Canvas")]
        public GameObject root;
        public Text[] scoreTitles;
        public Text[] stageTexts;
        public RectTransform[] paintFills;
        public Image[] paintFillImages;
        public RectTransform[] snapCharges;
        public Image[] badges;
        public Image strandBanner;
        public Text strandText;
        public GameObject noticeBox;
        public Text noticeText;
        public GameObject controlsBox;
        public GameObject controlsTag;
        public GameObject overlay;
        public Text overlayTitle;
        public Text overlayBody;
        float noticeUntil;
        int[] lastScore = { -1, -1, -1, -1 };
        int[] lastStage = { -1, -1, -1, -1 };
        int overlayState = -1;
        bool peek;
        void Awake(){
            showControls = PlayerPrefs.GetInt(SettingsMenu.HelpKey, 0) == 1;
        }

        void OnEnable(){
            GameEvents.Notice += OnNotice;
            GameEvents.StrandChanged += OnStrandChanged;
            if (root != null) root.SetActive(true);
        }

        void OnDisable(){
            GameEvents.Notice -= OnNotice;
            GameEvents.StrandChanged -= OnStrandChanged;
            if (root != null) root.SetActive(false);
        }

        void OnNotice(string message){
            if (noticeText != null) noticeText.text = message;
            noticeUntil = Time.unscaledTime + noticeDuration;
        }

        void OnStrandChanged(bool snapped){
            if (strandText != null) strandText.text = snapped ? snappedText : joinedText;
            if (strandBanner != null) strandBanner.color = snapped ? snappedColour : joinedColour;
        }

        void Update(){
            var gm = GameManager.Instance;
            bool onStart = Time.timeSinceLevelLoad < controlsOnStart;
            if (ToyInput.HelpPressed) peek = !(peek || onStart);
            if (ToyInput.HelpPressed && onStart) controlsOnStart = 0f;
            bool paused = gm != null && gm.IsPaused;
            bool show = showControls || peek || onStart || paused;
            if (controlsBox != null && controlsBox.activeSelf != show) controlsBox.SetActive(show);
            if (controlsTag != null && controlsTag.activeSelf == show) controlsTag.SetActive(!show);
            bool noticeOn = Time.unscaledTime < noticeUntil;
            if (noticeBox != null && noticeBox.activeSelf != noticeOn) noticeBox.SetActive(noticeOn);
            if (gm == null || gm.toys == null) return;
            for (int i = 0; i < gm.toys.Length && i < scoreTitles.Length; i++) UpdatePanel(gm, i);
            UpdateOverlay(gm);
        }

        void UpdatePanel(GameManager gm, int i){
            var toy = gm.toys[i];
            if (toy == null) return;
            int score = gm.GetScore(i);
            int stage = gm.GetStage(i);
            var thresholds = gm.stageThresholds;
            if (score != lastScore[i] || stage != lastStage[i]){
                lastScore[i] = score;
                lastStage[i] = stage;
                scoreTitles[i].text = score.ToString();
                stageTexts[i].text = $"Stage {stage + 1}/{thresholds.Length}";
                float progress = 1f;
                if (stage < thresholds.Length - 1) progress = Mathf.InverseLerp(thresholds[stage], thresholds[stage + 1], score);
                if (paintFillImages[i].type == Image.Type.Filled) paintFillImages[i].fillAmount = progress;
                else paintFills[i].anchorMax = new Vector2(progress, 1f);
            }
            paintFillImages[i].color = Shade(toy.paintColor, 0.82f);
            if (badges != null && i < badges.Length && badges[i] != null) badges[i].color = Shade(toy.paintColor, 0.7f);
            float charge = toy.SnapCharge > 0.05f ? toy.SnapCharge : 0f;
            snapCharges[i].anchorMax = new Vector2(charge, 1f);
        }

        void UpdateOverlay(GameManager gm){
            int state = gm.IsPaused ? 1 : gm.IsLevelComplete ? 2 : 0;
            if (state == overlayState) return;
            overlayState = state;
            if (overlay != null) overlay.SetActive(state != 0);
            if (state == 1){
                overlayTitle.text = "";
                overlayBody.text = "";
            }
            else if (state == 2){
                int champ = gm.LeaderIndex();
                overlayTitle.text = showWinner && champ >= 0 ? $"PLAYER {champ + 1} WINS!" : completeTitle;
                overlayBody.text = string.IsNullOrEmpty(completeMessage) ? Result(gm) + "\nPress R to play again" : completeMessage;
            }
        }

        static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);
        string Result(GameManager gm){
            int leader = gm.LeaderIndex();
            if (leader < 0) return "It's a tie! Nobody gets the final coat... yet";
            return $"Player {leader + 1} is the most painted toy with {gm.GetScore(leader)} paint!";
        }
    }
}
