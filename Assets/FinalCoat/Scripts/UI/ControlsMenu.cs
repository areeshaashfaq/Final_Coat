using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FinalCoat{
    public class ControlsMenu : MonoBehaviour{
        public GameObject panel;
        public Button[] cells;
        public KeyPrompt[] prompts;
        public Text status;
        public Button resetButton;
        public Button backButton;
        public bool pausesGame;
        public string idleText = "Click a box, then press the new key or controller button. Esc cancels.";
        GameObject returnPanel;
        Selectable returnFirst;
        int listening = -1;
        float listenStart;
        public bool IsOpen => panel != null && panel.activeSelf;
        public bool JustClosed => Time.frameCount == closedFrame;
        int closedFrame = -1;
        void Awake(){
            for (int i = 0; i < cells.Length; i++){
                int index = i;
                cells[i].onClick.AddListener(() => Listen(index));
            }
            if (resetButton != null) resetButton.onClick.AddListener(ResetAll);
            if (backButton != null) backButton.onClick.AddListener(Close);
        }

        public void Open(GameObject from, Selectable fromFirst){
            returnPanel = from;
            returnFirst = fromFirst;
            if (from != null) from.SetActive(false);
            panel.SetActive(true);
            listening = -1;
            if (status != null) status.text = idleText;
            Select(cells.Length > 0 ? cells[0].gameObject : null);
        }

        public void Close(){
            listening = -1;
            closedFrame = Time.frameCount;
            panel.SetActive(false);
            if (returnPanel != null) returnPanel.SetActive(true);
            Select(returnFirst != null ? returnFirst.gameObject : null);
        }

        public void Hide(){
            listening = -1;
            if (panel != null) panel.SetActive(false);
        }

        void ResetAll(){
            ToyInput.ResetBindings();
            if (status != null) status.text = "Controls reset to default.";
        }

        void Listen(int index){
            var prompt = prompts[index];
            listening = index;
            listenStart = Time.unscaledTime;
            string who = "Player " + (prompt.player + 1);
            string what = ToyInput.ActionName(prompt.key).ToUpper();
            if (status != null) status.text = prompt.pad ? $"{who}: press a controller button for {what}" : $"{who}: press a key for {what}";
            Select(null);
        }

        void Update(){
            if (!IsOpen) return;
            var gm = GameManager.Instance;
            if (pausesGame && gm != null && !gm.IsPaused){
                Hide();
                return;
            }
            if (listening < 0){
                if (ToyInput.BackPressed) Close();
                return;
            }
            if (Time.unscaledTime - listenStart < 0.2f) return;
            var prompt = prompts[listening];
            if (ToyInput.CancelPressed){
                Done("Cancelled.");
                return;
            }
            if (prompt.pad){
                if (ToyInput.TryReadPad(prompt.player, out var button)){
                    ToyInput.SetPad(prompt.player, prompt.key, button);
                    Done("Saved!");
                }
            }
            else if (ToyInput.TryReadKey(out var key)){
                ToyInput.SetKey(prompt.player, prompt.key, key);
                Done("Saved!");
            }
        }

        void Done(string message){
            int index = listening;
            listening = -1;
            if (status != null) status.text = message;
            Select(cells[index].gameObject);
        }

        static void Select(GameObject go){
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(go);
        }
    }
}
