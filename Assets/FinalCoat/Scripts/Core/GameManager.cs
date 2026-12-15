using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FinalCoat{
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour{
        public static GameManager Instance { get; private set; }
        [Header("Scene references")]
        public ToyController[] toys;
        public PaintStrand strand;
        public Transform startPoint;
        [Header("Paint rules (starting values, tune after playtests)")]
        public int hitLossJoined = 20;
        public int hitLossSolo = 40;
        public int fallLossJoined = 10;
        public int fallLossSolo = 30;
        public int firstToExitBonus = 25;
        public int[] stageThresholds = { 0, 40, 100, 180 };
        int[] scores;
        Vector2 checkpoint;
        readonly Dictionary<ToyController, Vector2> playerCheckpoints = new Dictionary<ToyController, Vector2>();
        readonly Dictionary<ToyController, DepthLayer> playerCheckpointRoutes = new Dictionary<ToyController, DepthLayer>();
        float lastTeamFallTime = -10f;
        public bool IsPaused { get; private set; }
        public bool IsLevelComplete { get; private set; }
        public bool InMenu { get; set; }
        public bool InTransition { get; set; }
        public ScreenFade dropFade;
        [Header("Falling in from the window")]
        public float windowDropHeight = 14f;
        public bool InputLocked => IsPaused || IsLevelComplete || InMenu || InTransition;
        public bool IsSolo => strand == null || strand.IsSnapped;
        public int StageCount => stageThresholds.Length;
        void Awake(){
            if (Instance != null && Instance != this){
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (!GameSettings.FromWindow) PostFxRamp.SetCinematic(0f, true);
            GameEvents.ClearAll();
            Time.timeScale = 1f;
            scores = new int[toys.Length];
            checkpoint = startPoint != null ? (Vector2)startPoint.position : Vector2.zero;
        }

        void Start(){
            for (int i = 0; i < toys.Length; i++)
                GameEvents.RaiseScoreChanged(i, 0);
            if (GameSettings.DropInNextScene){
                GameSettings.DropInNextScene = false;
                bool fromWindow = GameSettings.FromWindow;
                GameSettings.FromWindow = false;
                DropToys(fromWindow ? windowDropHeight : 9f);
                if (fromWindow && dropFade != null){
                    dropFade.colour = Color.black;
                    dropFade.hold = 0.1f;
                    dropFade.duration = 0.9f;
                }
                if (dropFade != null) dropFade.Play();
                if (fromWindow) StartCoroutine(WindowArrival());
            }
        }

        System.Collections.IEnumerator WindowArrival(){
            InTransition = true;
            PostFxRamp.SetCinematic(1f, true);
            var follow = FindFirstObjectByType<CameraFollow>();
            if (follow != null) follow.FocusFall();
            yield return null;
            float waited = 0f;
            while (follow != null && follow.IsFalling && waited < 4f){
                waited += Time.deltaTime;
                yield return null;
            }
            PostFxRamp.SetCinematic(0f, false);
            while (follow != null && follow.IsFocusing && waited < 6f){
                waited += Time.deltaTime;
                yield return null;
            }
            InTransition = false;
        }

        public void DropToys(float height){
            var follow = FindFirstObjectByType<CameraFollow>();
            if (follow != null){
                Vector2 center = Vector2.zero;
                int count = 0;
                foreach (var toy in toys){
                    if (toy == null) continue;
                    center += (Vector2)toy.transform.position;
                    count++;
                }
                if (count > 0) follow.SnapTo(center / count);
                follow.Hold(1.2f);
            }
            foreach (var toy in toys){
                if (toy == null) continue;
                toy.transform.position += Vector3.up * height;
                if (toy.Body != null){
                    toy.Body.position = toy.transform.position;
                    toy.Body.SetVelocity(Vector2.zero);
                }
            }
        }

        void OnDestroy(){
            if (Instance == this) Instance = null;
        }

        void Update(){
            if (InMenu || InTransition) return;
            if (PauseMenu.Current != null){
                if (ToyInput.RestartPressed && IsLevelComplete) Restart();
                return;
            }
            if (ToyInput.PausePressed && !IsLevelComplete) SetPaused(!IsPaused);
            if (ToyInput.RestartPressed && (IsPaused || IsLevelComplete)) Restart();
        }

        public void SetPaused(bool paused){
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
        }

        public void Restart(){
            Time.timeScale = 1f;
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }

        public int GetScore(int player) => scores[player];
        public int GetStage(int player){
            int stage = 0;
            for (int i = 0; i < stageThresholds.Length; i++)
                if (scores[player] >= stageThresholds[i]) stage = i;
            return stage;
        }

        public void AddPaint(ToyController toy, int amount){
            if (amount <= 0 || IsLevelComplete) return;
            scores[toy.playerIndex] += amount;
            GameEvents.RaiseScoreChanged(toy.playerIndex, scores[toy.playerIndex]);
        }

        public int RemovePaint(ToyController toy, int amount){
            int lost = Mathf.Min(amount, scores[toy.playerIndex]);
            if (lost <= 0) return 0;
            scores[toy.playerIndex] -= lost;
            GameEvents.RaiseScoreChanged(toy.playerIndex, scores[toy.playerIndex]);
            return lost;
        }

        public int LeaderIndex(){
            int best = -1, bestScore = -1;
            bool tie = false;
            for (int i = 0; i < scores.Length; i++){
                if (scores[i] > bestScore) { best = i; bestScore = scores[i]; tie = false; }
                else if (scores[i] == bestScore) tie = true;
            }
            return tie ? -1 : best;
        }

        public ToyController MostPaintedToy(){
            int leader = LeaderIndex();
            return leader >= 0 ? toys[leader] : null;
        }

        public void OnToyHit(ToyController toy){
            int lost = RemovePaint(toy, IsSolo ? hitLossSolo : hitLossJoined);
            GameEvents.RaiseNotice(lost > 0
                ? $"Player {toy.playerIndex + 1} got hit and lost {lost} paint"
                : $"Player {toy.playerIndex + 1} got hit");
        }

        public void OnToyFell(ToyController toy){
            if (IsLevelComplete) return;
            if (IsSolo){
                int lost = RemovePaint(toy, fallLossSolo);
                Respawn(toy);
                GameEvents.RaiseNotice($"Player {toy.playerIndex + 1} fell while solo and lost {lost} paint");
                return;
            }
            if (Time.time - lastTeamFallTime < 0.5f) return;
            lastTeamFallTime = Time.time;
            foreach (var t in toys) RemovePaint(t, fallLossJoined);
            foreach (var t in toys) Respawn(t);
            GameEvents.RaiseNotice($"The team fell! Everyone loses {fallLossJoined} paint");
        }

        public void Respawn(ToyController toy){
            Vector2 offset = new Vector2(toy.playerIndex * 1.2f - 0.6f, 0.5f);
            Vector2 spawn = playerCheckpoints.TryGetValue(toy, out var personalCheckpoint) ? personalCheckpoint : checkpoint;
            toy.Teleport(spawn + offset);
            if (playerCheckpointRoutes.TryGetValue(toy, out var route)) toy.SetCommittedRoute(route);
        }

        public void SetCheckpoint(Vector2 position){
            if ((position - checkpoint).sqrMagnitude < 0.01f) return;
            checkpoint = position;
            playerCheckpoints.Clear();
            playerCheckpointRoutes.Clear();
            GameEvents.RaiseNotice("Checkpoint reached");
        }

        public void SetCheckpoint(ToyController toy, Vector2 position, DepthLayer route){
            if (toy == null) return;
            if (playerCheckpoints.TryGetValue(toy, out var previous) && (position - previous).sqrMagnitude < 0.01f) return;
            playerCheckpoints[toy] = position;
            playerCheckpointRoutes[toy] = route;
            GameEvents.RaiseNotice($"Player {toy.playerIndex + 1} reached a checkpoint");
        }

        public void CompleteLevel(){
            if (IsLevelComplete) return;
            IsLevelComplete = true;
            GameEvents.RaiseLevelCompleted();
        }
    }
}
