using System.Collections.Generic;
using EndlessHallway.Anomalies;
using EndlessHallway.Cinematics;
using EndlessHallway.Director;
using EndlessHallway.Finale;
using EndlessHallway.Interaction;
using EndlessHallway.Player;
using EndlessHallway.Progression;
using EndlessHallway.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EndlessHallway.Horror
{
    /// <summary>
    /// Connects the horror layer to the existing TensionDirector:
    /// - picks the chapter profile for the current loop (and the attic);
    /// - registers the story-critical guard so no random scare lands during chapter cards,
    ///   the notebook, menus, pause, the loop-decision cooldown, the finale, an elevator ride
    ///   or the staircase zone;
    /// - keeps scare history in step with New Game and Continue;
    /// - tells events where the player is (lobby, corridor, room, elevator).
    /// Installed automatically on the TensionDirector's object.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HorrorDirectorRuntime : MonoBehaviour
    {
        public const string ProfilesResourcePath = "Horror/Chapters";

        /// <summary>No haunting or scare is placed past this z: the stairs and decision zone stay clean.</summary>
        public const float StairZoneStartZ = 61.8f;
        public const float CorridorHalfWidth = 2.3f;

        public static HorrorDirectorRuntime Instance { get; private set; }

        [SerializeField] private TensionDirector director;
        [SerializeField] private List<ChapterHorrorProfile> profiles = new List<ChapterHorrorProfile>();

        private LoopManager _loop;
        private FinaleManager _finale;
        private GameSession _session;
        private PauseMenuController _pause;
        private InteractableElevator[] _elevators = new InteractableElevator[0];
        private ElevatorMotionEffects[] _elevatorEffects = new ElevatorMotionEffects[0];
        private Transform _player;
        private int _activeChapter;
        private float _bindRetryTimer;

        public TensionDirector Director => director;
        public int ActiveChapter => _activeChapter;
        public ChapterHorrorProfile ActiveProfile => director != null ? director.ActiveChapterProfile : null;
        public IReadOnlyList<ChapterHorrorProfile> Profiles => profiles;
        public Transform PlayerTransform => _player;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallForFirstScene()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            EnsureForScene();
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => EnsureForScene();

        /// <summary>Adds the runtime next to the scene's TensionDirector if it has none.</summary>
        public static HorrorDirectorRuntime EnsureForScene()
        {
            HorrorDirectorRuntime existing = FindFirstObjectByType<HorrorDirectorRuntime>();
            if (existing != null) return existing;
            TensionDirector td = FindFirstObjectByType<TensionDirector>();
            if (td == null) return null;
            return td.gameObject.AddComponent<HorrorDirectorRuntime>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            if (director == null) director = GetComponent<TensionDirector>();
            if (director == null) director = FindFirstObjectByType<TensionDirector>();
            if (profiles.Count == 0) LoadProfilesFromResources();
        }

        private void OnEnable()
        {
            if (director != null)
            {
                director.AddEligibilityGate(GetBlockReason);
                director.RegisterEventHandler(ScareEventType.AudioStinger, PresentAudioStinger);
            }
            Bind();
        }

        private void Start()
        {
            Bind();
            ApplyChapter(ResolveChapter());
        }

        private void OnDisable()
        {
            if (director != null)
            {
                director.RemoveEligibilityGate(GetBlockReason);
                director.UnregisterEventHandler(ScareEventType.AudioStinger, PresentAudioStinger);
            }
            Unbind();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            _bindRetryTimer -= Time.unscaledDeltaTime;
            if (_bindRetryTimer <= 0f)
            {
                _bindRetryTimer = 2f;
                if (_loop == null || _player == null || _session == null) Bind();
            }

            int chapter = ResolveChapter();
            if (chapter != _activeChapter) ApplyChapter(chapter);
        }

        // ------------------------------------------------------------------ chapters

        public void LoadProfilesFromResources()
        {
            profiles.Clear();
            ChapterHorrorProfile[] loaded = Resources.LoadAll<ChapterHorrorProfile>(ProfilesResourcePath);
            profiles.AddRange(loaded);
            profiles.Sort((a, b) => a.Chapter.CompareTo(b.Chapter));
        }

        /// <summary>Replaces the profile list (tests and setup tools).</summary>
        public void SetProfiles(IEnumerable<ChapterHorrorProfile> list)
        {
            profiles.Clear();
            if (list != null) profiles.AddRange(list);
            _activeChapter = 0;
            ApplyChapter(ResolveChapter());
        }

        public ChapterHorrorProfile GetProfile(int chapter)
        {
            for (int i = 0; i < profiles.Count; i++)
            {
                if (profiles[i] != null && profiles[i].Chapter == chapter) return profiles[i];
            }
            return null;
        }

        /// <summary>Loop number 1-8, or 9 once the attic has been unlocked by the finale.</summary>
        public int ResolveChapter()
        {
            if (_finale != null && _finale.CurrentStage >= FinaleStage.AtticUnlocked) return ChapterHorrorProfile.AtticChapter;
            int loop = _loop != null ? _loop.CurrentLoop : 1;
            return Mathf.Clamp(loop, 1, 8);
        }

        public void ApplyChapter(int chapter)
        {
            _activeChapter = chapter;
            if (director != null) director.SetChapterProfile(GetProfile(chapter));
        }

        // ------------------------------------------------------------------ guard

        /// <summary>
        /// Story-critical guard. Returns why <paramref name="evt"/> may not run right now, or null.
        /// StoryCritical events bypass the pacing checks but still respect menus and pause.
        /// </summary>
        public string GetBlockReason(ScareEvent evt)
        {
            if (evt == null) return "Null";
            if (MainMenuController.IsAnyMenuOpen) return "Guard_MenuOpen";
            if (SettingsMenuView.IsAnyOpen) return "Guard_SettingsOpen";
            if (NotebookView.IsAnyOpen) return "Guard_NotebookOpen";
            if (_pause != null && _pause.IsPaused) return "Guard_Paused";
            if (_session != null && _session.IsRestoring) return "Guard_Restoring";

            if (evt.Category == HorrorCategory.StoryCritical) return null;

            if (StoryHud.Instance != null && StoryHud.Instance.IsCardShowing) return "Guard_ChapterCard";
            if (_loop != null && _loop.IsDecisionCoolingDown) return "Guard_DecisionCooldown";
            if (_finale != null && _finale.CurrentStage >= FinaleStage.StaircaseClimb) return "Guard_FinaleActive";
            if (IsElevatorRiding() && evt.EventType != ScareEventType.ElevatorEvent) return "Guard_ElevatorRide";

            if (_player != null && _player.position.z > StairZoneStartZ && evt.Category >= HorrorCategory.Environmental)
            {
                return "Guard_StairZone";
            }

            if (evt.AllowedLocations != HorrorLocation.Any)
            {
                HorrorLocation here = CurrentLocation;
                if ((evt.AllowedLocations & here) == 0) return "Guard_WrongLocation";
            }
            return null;
        }

        public bool IsElevatorRiding()
        {
            for (int i = 0; i < _elevators.Length; i++)
            {
                if (_elevators[i] != null && _elevators[i].State == ElevatorState.Riding) return true;
            }
            return false;
        }

        public HorrorLocation CurrentLocation => _player != null ? Classify(_player.position) : HorrorLocation.None;

        /// <summary>Which area a world position is in, using the corridor bounds LoopManager uses.</summary>
        public HorrorLocation Classify(Vector3 position)
        {
            for (int i = 0; i < _elevatorEffects.Length; i++)
            {
                if (_elevatorEffects[i] != null && _elevatorEffects[i].IsPlayerInCabin && _player != null
                    && (position - _player.position).sqrMagnitude < 0.01f)
                {
                    return HorrorLocation.Elevator;
                }
            }
            float minZ = _loop != null ? _loop.CorridorMinZ : 2f;
            if (position.z < minZ) return HorrorLocation.Lobby;
            return Mathf.Abs(position.x) <= CorridorHalfWidth ? HorrorLocation.Corridor : HorrorLocation.Room;
        }

        // ------------------------------------------------------------------ presenters

        /// <summary>
        /// Plays a horror-layer stinger. Events without an AudioEventDefinition are declined so the
        /// original AudioManager bridge still handles them.
        /// </summary>
        public bool PresentAudioStinger(ScareEvent evt)
        {
            AudioEventDefinition def = evt != null ? evt.PrimaryAudio : null;
            if (def == null) return false;
            HorrorAudioController audio = HorrorAudioController.Ensure();
            if (audio == null) return false;

            int handle = def.Is3D && _player != null
                ? audio.PlayAt(def, PickOffscreenPoint(7f, 14f))
                : audio.Play2D(def);
            return handle != 0;
        }

        /// <summary>
        /// A point behind or beside the player (never ahead, never in the stair zone), at ear height.
        /// </summary>
        public Vector3 PickOffscreenPoint(float minDistance, float maxDistance)
        {
            if (_player == null) return Vector3.zero;
            Vector3 back = -_player.forward;
            back.y = 0f;
            if (back.sqrMagnitude < 0.01f) back = Vector3.back;
            back.Normalize();
            float angle = UnityEngine.Random.Range(-75f, 75f);
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * back;
            Vector3 p = _player.position + dir * UnityEngine.Random.Range(minDistance, maxDistance) + Vector3.up * 1.4f;
            p.z = Mathf.Min(p.z, StairZoneStartZ - 1f);
            return p;
        }

        // ------------------------------------------------------------------ binding

        private void Bind()
        {
            if (_loop == null)
            {
                _loop = FindFirstObjectByType<LoopManager>();
                if (_loop != null) _loop.OnNewGameStarted += HandleNewGame;
            }
            if (_session == null)
            {
                _session = GameSession.Instance != null ? GameSession.Instance : FindFirstObjectByType<GameSession>();
                if (_session != null) _session.OnCheckpointRestored += HandleRestored;
            }
            if (_finale == null) _finale = FindFirstObjectByType<FinaleManager>();
            if (_pause == null) _pause = FindFirstObjectByType<PauseMenuController>();
            if (_elevators.Length == 0) _elevators = FindObjectsByType<InteractableElevator>(FindObjectsSortMode.None);
            if (_elevatorEffects.Length == 0) _elevatorEffects = FindObjectsByType<ElevatorMotionEffects>(FindObjectsSortMode.None);
            if (_player == null)
            {
                FirstPersonController fpc = FindFirstObjectByType<FirstPersonController>();
                if (fpc != null) _player = fpc.transform;
            }
        }

        private void Unbind()
        {
            if (_loop != null) _loop.OnNewGameStarted -= HandleNewGame;
            if (_session != null) _session.OnCheckpointRestored -= HandleRestored;
            _loop = null;
            _session = null;
        }

        private void HandleNewGame()
        {
            ScareHistory.ClearRuntime();
            ApplyChapter(ResolveChapter());
        }

        private void HandleRestored(GameSaveData data)
        {
            ScareHistory.SyncFromSave();
            ApplyChapter(ResolveChapter());
        }
    }
}
