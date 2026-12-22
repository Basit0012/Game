using System;
using System.IO;
using EndlessHallway.Anomalies;
using EndlessHallway.Cinematics;
using EndlessHallway.Finale;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EndlessHallway.Progression
{
    /// <summary>
    /// Thin owner of the player's run between sessions. It does not drive gameplay: LoopManager
    /// still runs the loops. GameSession listens for loop starts and the attic unlock, writes a
    /// checkpoint through SaveService, and can rebuild that checkpoint for Continue and
    /// Restart Checkpoint.
    ///
    /// Saves are skipped while the main menu or the opening story is up, so LoopManager's
    /// automatic Loop 1 behind the menu never overwrites a real save before the player chooses.
    /// One instance per scene; it is added automatically to any scene with a LoopManager.
    /// </summary>
    [DefaultExecutionOrder(-15)]
    [DisallowMultipleComponent]
    public sealed class GameSession : MonoBehaviour
    {
        public const string TestSaveFileName = "endless_hallway_save_tests.json";

        [SerializeField] private LoopManager loopManager;
        [SerializeField] private FinaleManager finaleManager;

        private SaveService _saveService;
        private GameSaveData _checkpoint;
        private bool _isRestoring;
        private float _playTimeSeconds;

        /// <summary>Set before the scene loads to redirect saves (tests, multiple profiles).</summary>
        public static string SavePathOverride { get; set; }
        public static GameSession Instance { get; private set; }

        public event Action<GameSaveData> OnCheckpointSaved;
        public event Action<GameSaveData> OnCheckpointRestored;

        public SaveService Saves => _saveService ??= new SaveService(ResolveSavePath());
        public GameSaveData CurrentCheckpoint => _checkpoint;
        public float PlayTimeSeconds => _playTimeSeconds;
        public bool IsRestoring => _isRestoring;

        /// <summary>True when there is a readable save to continue from.</summary>
        public bool HasContinue => Saves.Exists() && Saves.Load() != null;

        public static string ResolveSavePath()
        {
            if (!string.IsNullOrWhiteSpace(SavePathOverride))
            {
                return SavePathOverride;
            }

            // Automated test runs must never touch the player's real checkpoint.
            if (MainMenuController.SuppressAutoMenuForTestRunner)
            {
                return Path.Combine(Application.temporaryCachePath, TestSaveFileName);
            }

            return Path.Combine(Application.persistentDataPath, SaveService.DefaultFileName);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallForFirstScene()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            EnsureForScene();
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureForScene();
        }

        private static void EnsureForScene()
        {
            if (FindFirstObjectByType<GameSession>() != null)
            {
                return;
            }

            LoopManager loop = FindFirstObjectByType<LoopManager>();
            if (loop == null)
            {
                return;
            }

            loop.gameObject.AddComponent<GameSession>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[Save] A second GameSession was found and removed.");
                Destroy(this);
                return;
            }

            Instance = this;
            _saveService = new SaveService(ResolveSavePath());
            BindReferences();
        }

        private void OnEnable()
        {
            BindReferences();
            if (loopManager != null)
            {
                loopManager.OnLoopStarted += HandleLoopStarted;
                loopManager.OnFinalLoopReadyForAttic += HandleAtticReady;
                loopManager.OnNewGameStarted += HandleNewGameStarted;
            }
        }

        private void OnDisable()
        {
            if (loopManager != null)
            {
                loopManager.OnLoopStarted -= HandleLoopStarted;
                loopManager.OnFinalLoopReadyForAttic -= HandleAtticReady;
                loopManager.OnNewGameStarted -= HandleNewGameStarted;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (IsInGameplay() && loopManager != null && !loopManager.IsGameplayPaused)
            {
                _playTimeSeconds += Time.unscaledDeltaTime;
            }
        }

        private void BindReferences()
        {
            if (loopManager == null) loopManager = GetComponent<LoopManager>();
            if (loopManager == null) loopManager = FindFirstObjectByType<LoopManager>();
            if (finaleManager == null) finaleManager = FindFirstObjectByType<FinaleManager>();
        }

        private static bool IsInGameplay()
        {
            return !MainMenuController.IsAnyMenuOpen && !CinematicIntroDirector.IsAnyIntroPlaying
                && !EndlessHallway.Finale.OutroSequence.IsAnyOutroPlaying;
        }

        private void HandleLoopStarted(int loop, AnomalyId anomaly)
        {
            SaveCheckpointIfPlaying();
        }

        private void HandleAtticReady()
        {
            SaveCheckpointIfPlaying();
        }

        /// <summary>A new run forgets the last run's discoveries and play time.</summary>
        private void HandleNewGameStarted()
        {
            if (_checkpoint != null && _checkpoint.storyFlags != null && _checkpoint.storyFlags.Count > 0)
            {
                _checkpoint.storyFlags.Clear();
            }

            _playTimeSeconds = 0f;
            SaveCheckpointIfPlaying();
        }

        private void SaveCheckpointIfPlaying()
        {
            if (_isRestoring || !IsInGameplay() || (loopManager != null && loopManager.IsAutoStartingFirstLoop))
            {
                return;
            }

            SaveCheckpoint();
        }

        /// <summary>Writes the current loop state as the checkpoint, regardless of menu state.</summary>
        public bool SaveCheckpoint()
        {
            if (loopManager == null)
            {
                return false;
            }

            GameSaveData data = _checkpoint ?? new GameSaveData();
            data.ApplySnapshot(loopManager.CaptureProgress());
            data.playTimeSeconds = _playTimeSeconds;

            if (!Saves.Save(data))
            {
                return false;
            }

            _checkpoint = data;
            OnCheckpointSaved?.Invoke(data);
            return true;
        }

        /// <summary>Loads the save from disk and resumes it. Returns false when there is none.</summary>
        public bool Continue()
        {
            GameSaveData data = Saves.Load();
            if (data == null)
            {
                return false;
            }

            Restore(data);
            return true;
        }

        /// <summary>
        /// Puts the player back at the start of the last checkpoint: the loop they were on,
        /// with the scars they had when it began. Falls back to disk, then to a fresh run.
        /// </summary>
        public bool RestartCheckpoint()
        {
            GameSaveData data = _checkpoint ?? Saves.Load();
            if (data == null)
            {
                return false;
            }

            Restore(data);
            return true;
        }

        /// <summary>
        /// Records a story discovery (a notebook page, a clue). With persist, the checkpoint is
        /// written straight away so the discovery survives quitting mid-loop.
        /// </summary>
        public void SetStoryFlag(string flag, bool persist = true)
        {
            if (string.IsNullOrEmpty(flag)) return;
            _checkpoint ??= loopManager != null ? GameSaveData.FromSnapshot(loopManager.CaptureProgress()) : new GameSaveData();
            bool isNew = !_checkpoint.HasFlag(flag);
            _checkpoint.SetFlag(flag);
            if (persist && isNew)
            {
                SaveCheckpoint();
            }
        }

        public System.Collections.Generic.IReadOnlyList<string> StoryFlags =>
            _checkpoint != null && _checkpoint.storyFlags != null
                ? _checkpoint.storyFlags
                : (System.Collections.Generic.IReadOnlyList<string>)Array.Empty<string>();

        public bool HasStoryFlag(string flag)
        {
            return _checkpoint != null && _checkpoint.HasFlag(flag);
        }

        public void DeleteSave()
        {
            Saves.Delete();
            _checkpoint = null;
            _playTimeSeconds = 0f;
        }

        private void Restore(GameSaveData data)
        {
            BindReferences();
            if (loopManager == null)
            {
                Debug.LogWarning("[Save] No LoopManager in the scene; nothing to restore.");
                return;
            }

            _isRestoring = true;
            try
            {
                // A restart from inside the attic must put the finale back to sealed before the
                // loop state can re-open it.
                if (finaleManager != null && finaleManager.CurrentStage != FinaleStage.Locked)
                {
                    finaleManager.ResetRuntimeProgress(false);
                }

                loopManager.SetGameplayPaused(false);
                loopManager.RestoreProgress(data.ToSnapshot());
            }
            finally
            {
                _isRestoring = false;
            }

            _checkpoint = data;
            _playTimeSeconds = data.playTimeSeconds;
            OnCheckpointRestored?.Invoke(data);
        }
    }
}
