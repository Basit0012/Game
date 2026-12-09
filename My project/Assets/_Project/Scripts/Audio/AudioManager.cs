using System;
using System.Collections.Generic;
using EndlessHallway.Director;
using EndlessHallway.Observer;
using EndlessHallway.Player;
using UnityEngine;

namespace EndlessHallway.Audio
{
    /// <summary>
    /// Centralized psychological horror audio manager extending existing TensionDirector,
    /// ObserverAI, and Player systems with dread-scaled ambience, silence drops,
    /// room-specific soundscapes, positional psychological cues, and 3D Observer audio.
    /// </summary>
    public class AudioManager : MonoBehaviour, IAudioDirectorBridge, IObserverAudioBridge
    {
        private const int PositionalPoolSize = 6;

        [Header("Configuration")]
        [SerializeField] private AudioHorrorConfig config;

        [Header("Scene Systems & Audio Anchors")]
        [SerializeField] private TensionDirector tensionDirector;
        [SerializeField] private ObserverAI observerAI;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Transform elevatorTransform;
        [SerializeField] private AudioSource existingHotelAmbienceSource;
        [SerializeField] private List<RoomAmbienceZone> roomZones = new List<RoomAmbienceZone>();
        [SerializeField] private bool autoBindOnStart = true;
        [SerializeField] private bool autoRunInUpdate = true;

        // Dedicated runtime audio sources
        private AudioSource _hotelAmbienceSource;
        private AudioSource _ventilationHumSource;
        private AudioSource _roomZoneSource;
        private AudioSource _elevatorAmbientSource;
        private AudioSource _playerBreathingSource;
        private AudioSource _heartbeatSource;
        private AudioSource _behindPlayerSource;
        private AudioSource _observerPositionalSource;
        private AudioSource _stingerSource;
        private readonly List<AudioSource> _positionalOneShotPool = new List<AudioSource>(PositionalPoolSize);
        private int _nextPoolIndex;

        // Optional external context bridges
        private ILoopContextProvider _loopProvider;
        private IAnomalyDirectorBridge _anomalyBridge;
        private IGameDirectorBridge _gameBridge;
        private ILightingDirectorBridge _lightingBridge;

        // Runtime simulation state
        private float _silenceRemainingSeconds;
        private float _silenceMultiplier = 1f;
        private float _creakTimer;
        private float _psychologicalCueTimer;
        private float _elevatorSubtleTimer;
        private float _breathingTimer;
        private float _heartbeatTimer;
        private float _behindBreathingCooldown;
        private HotelAudioZoneType _activeZoneType = HotelAudioZoneType.Lobby;
        private string _activeZoneName = "Lobby";
        private string _lastPlayedCueName = "None";
        private string _lastTriggeredStingerId = "None";
        private string _lastObserverAudioCue = "None";
        private bool _hasDreadOverride;
        private float _dreadOverrideValue;
        private bool _isSubscribedToObserver;
        private ObserverAI _subscribedObserver;

        public AudioHorrorConfig Config => config;
        public bool IsSilent => _silenceRemainingSeconds > 0f;
        public float RemainingSilenceSeconds => Mathf.Max(0f, _silenceRemainingSeconds);
        public float SilenceMultiplier => _silenceMultiplier;
        public float CurrentAmbienceVolume => _hotelAmbienceSource != null ? _hotelAmbienceSource.volume : 0f;
        public float CurrentBreathingVolume => _playerBreathingSource != null ? _playerBreathingSource.volume : 0f;
        public HotelAudioZoneType ActiveZoneType => _activeZoneType;
        public string ActiveZoneName => _activeZoneName;
        public string LastPlayedCueName => _lastPlayedCueName;
        public string LastTriggeredStingerId => _lastTriggeredStingerId;
        public string LastObserverAudioCue => _lastObserverAudioCue;
        public Vector3 LastBehindPlayerAudioPosition => _behindPlayerSource != null ? _behindPlayerSource.transform.position : Vector3.zero;
        public Vector3 LastObserverAudioPosition => _observerPositionalSource != null ? _observerPositionalSource.transform.position : Vector3.zero;

        public event Action<float> OnSilenceDropped;
        public event Action OnSilenceEnded;
        public event Action<ScareEvent> OnStingerPlayed;
        public event Action<PsychologicalCueType, Vector3> OnPsychologicalCuePlayed;
        public event Action<string, Vector3> OnObserverAudioTriggered;
        public event Action<HotelAudioZoneType, string> OnRoomZoneChanged;

        private void Awake()
        {
            EnsureConfigAndSources();
            ResetTimers();
        }

        private void Start()
        {
            if (autoBindOnStart)
            {
                BindSceneIntegrations();
            }
            StartContinuousBeds();
        }

        private void OnDestroy()
        {
            if (_subscribedObserver != null && _isSubscribedToObserver)
            {
                _subscribedObserver.OnStateChanged -= HandleObserverStateChanged;
                _subscribedObserver = null;
                _isSubscribedToObserver = false;
            }
        }

        private void Update()
        {
            if (!autoRunInUpdate)
            {
                return;
            }

            if (_gameBridge != null && _gameBridge.IsGameplayPaused)
            {
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            StepAudio(dt);
        }

        /// <summary>
        /// Programmatic initializer for Editor setup tools and deterministic PlayMode tests.
        /// </summary>
        public void Initialize(
            AudioHorrorConfig audioConfig,
            TensionDirector director = null,
            ObserverAI observer = null,
            Transform playerTr = null,
            Transform elevatorTr = null,
            bool autoTick = true)
        {
            if (audioConfig != null) config = audioConfig;
            if (director != null) tensionDirector = director;
            if (observer != null) observerAI = observer;
            if (playerTr != null) playerTransform = playerTr;
            if (elevatorTr != null) elevatorTransform = elevatorTr;
            autoRunInUpdate = autoTick;

            EnsureConfigAndSources();
            BindObserverEvents();
            ResetTimers();
            StartContinuousBeds();
        }

        /// <summary>
        /// Routes the looping hotel beds to the Ambience bus and every cue this manager plays to
        /// Effects, so the settings sliders split them correctly. Called by SettingsManager.
        /// </summary>
        public void AssignMixerGroups(UnityEngine.Audio.AudioMixerGroup ambience, UnityEngine.Audio.AudioMixerGroup effects)
        {
            SetGroup(_hotelAmbienceSource, ambience);
            SetGroup(_ventilationHumSource, ambience);
            SetGroup(_roomZoneSource, ambience);
            SetGroup(_elevatorAmbientSource, ambience);
            SetGroup(_playerBreathingSource, effects);
            SetGroup(_heartbeatSource, effects);
            SetGroup(_behindPlayerSource, effects);
            SetGroup(_observerPositionalSource, effects);
            SetGroup(_stingerSource, effects);
            for (int i = 0; i < _positionalOneShotPool.Count; i++)
            {
                SetGroup(_positionalOneShotPool[i], effects);
            }
        }

        private static void SetGroup(AudioSource source, UnityEngine.Audio.AudioMixerGroup group)
        {
            if (source != null && group != null && source.outputAudioMixerGroup != group)
            {
                source.outputAudioMixerGroup = group;
            }
        }

        public void SetRoomZones(IEnumerable<RoomAmbienceZone> zones)
        {
            roomZones.Clear();
            if (zones != null)
            {
                foreach (RoomAmbienceZone z in zones)
                {
                    if (z != null) roomZones.Add(z);
                }
            }
        }

        public void SetManualDreadOverride(float? dreadValue0To100)
        {
            _hasDreadOverride = dreadValue0To100.HasValue;
            if (dreadValue0To100.HasValue)
            {
                _dreadOverrideValue = Mathf.Clamp(dreadValue0To100.Value, 0f, 100f);
            }
        }

        /// <summary>
        /// Drops ambient, room, breathing, and scheduled cues cleanly to silence for the specified duration.
        /// </summary>
        public void DropToSilence(float seconds)
        {
            if (seconds <= 0f)
            {
                return;
            }

            _silenceRemainingSeconds = Mathf.Max(_silenceRemainingSeconds, seconds);
            _silenceMultiplier = 0f;
            ApplyVolumeLevels(0f);

            if (_playerBreathingSource != null) _playerBreathingSource.Stop();
            if (_heartbeatSource != null) _heartbeatSource.Stop();
            if (_behindPlayerSource != null) _behindPlayerSource.Stop();

            Debug.Log($"[Audio] DropToSilence duration={seconds:F1}s");
            OnSilenceDropped?.Invoke(seconds);
        }

        /// <summary>
        /// Advances silence state, dread-based ambience and heartbeat scaling, room zone checks,
        /// and timed psychological / creak / elevator cues by deltaSeconds.
        /// </summary>
        public void StepAudio(float deltaSeconds)
        {
            if (deltaSeconds <= 0f || config == null)
            {
                return;
            }

            UpdateSilenceState(deltaSeconds);

            float dread = GetEffectiveDread();
            float dread01 = Mathf.Clamp01(dread / 100f);

            UpdateRoomZone();
            ApplyVolumeLevels(dread01);

            if (IsSilent)
            {
                return;
            }

            UpdatePlayerDreadAudio(dread, dread01, deltaSeconds);
            UpdateEnvironmentalCues(deltaSeconds);
            UpdatePsychologicalCues(dread, deltaSeconds);
            SyncObserverPosition();
        }

        #region IAudioDirectorBridge Implementation

        public void PlayScareAudio(ScareEvent scareEvent)
        {
            if (scareEvent == null || config == null)
            {
                return;
            }

            if (IsSilent)
            {
                Debug.Log($"[Audio] Stinger={scareEvent.EventId} deferred reason=SilenceActive");
                return;
            }

            AudioClip clip = PickStingerClipForEvent(scareEvent.EventType);
            _lastTriggeredStingerId = scareEvent.EventId;

            if (clip != null && _stingerSource != null)
            {
                float vol = config.StingerVolume * config.MasterVolume * GetScareIntensityMultiplier();
                _stingerSource.pitch = UnityEngine.Random.Range(0.95f, 1.04f);
                _stingerSource.PlayOneShot(clip, Mathf.Clamp01(vol));
            }

            Debug.Log($"[Audio] Stinger={scareEvent.EventId} clip={(clip != null ? clip.name : "None")}");
            OnStingerPlayed?.Invoke(scareEvent);
        }

        public void TriggerSilenceDrop(float durationSeconds)
        {
            DropToSilence(durationSeconds);
        }

        #endregion

        #region IObserverAudioBridge Implementation

        public void PlayObserverFootstep(Vector3 worldPosition, bool isRunning)
        {
            if (IsSilent || config == null) return;

            AudioClip step = PickRandomClip(config.ObserverFootstepClips);
            AudioClip cloth = PickRandomClip(config.ObserverClothClips);
            float baseVol = config.ObserverAudioVolume * config.MasterVolume;

            PlayAtObserverPosition(step, worldPosition, baseVol * (isRunning ? 0.78f : 0.42f), UnityEngine.Random.Range(0.92f, 1.06f));
            if (cloth != null)
            {
                PlayAtObserverPosition(cloth, worldPosition, baseVol * 0.28f, UnityEngine.Random.Range(0.95f, 1.05f));
            }
            RecordObserverAudio(isRunning ? "ObserverChaseStep" : "ObserverStalkStep", worldPosition);
        }

        public void PlayObserverPageTurnVoice(Vector3 worldPosition)
        {
            if (IsSilent || config == null) return;

            AudioClip clip = PickRandomClip(config.ObserverPageTurnClips);
            float vol = config.ObserverAudioVolume * config.MasterVolume * 0.65f;
            PlayAtObserverPosition(clip, worldPosition, vol, UnityEngine.Random.Range(0.86f, 0.98f));
            RecordObserverAudio("PageTurnVoice", worldPosition);
        }

        public void PlayObserverBreathing(Vector3 worldPosition, float intensity01)
        {
            if (IsSilent || config == null) return;

            AudioClip clip = PickRandomClip(config.ObserverStalkClips);
            if (clip == null) clip = PickRandomClip(config.BehindPlayerBreathingClips);
            float vol = config.ObserverAudioVolume * config.MasterVolume * Mathf.Clamp01(intensity01) * 0.55f;
            PlayAtObserverPosition(clip, worldPosition, vol, 0.92f);
            RecordObserverAudio("ObserverBreathing", worldPosition);
        }

        public void PlayObserverVanish(Vector3 worldPosition)
        {
            if (config == null) return;

            AudioClip clip = PickRandomClip(config.ObserverVanishClips);
            float vol = config.ObserverAudioVolume * config.MasterVolume * 0.75f;
            PlayAtObserverPosition(clip, worldPosition, vol, 0.88f);
            RecordObserverAudio("ObserverVanish", worldPosition);
        }

        public void PlayObserverChase(Vector3 worldPosition)
        {
            if (config == null) return;

            AudioClip clip = PickRandomClip(config.ObserverChaseClips);
            float vol = config.ObserverAudioVolume * config.MasterVolume * 0.90f;
            PlayAtObserverPosition(clip, worldPosition, vol, 1.04f);
            RecordObserverAudio("ObserverChase", worldPosition);
        }

        #endregion

        /// <summary>
        /// Plays a positional psychological horror sound (whisper, footsteps, empty room sound, or reversed anomaly).
        /// Returns true if triggered cleanly outside silence.
        /// </summary>
        public bool PlayPsychologicalCue(PsychologicalCueType cueType, Vector3 worldPosition)
        {
            if (config == null || IsSilent)
            {
                return false;
            }

            AudioClip clip;
            bool reversed = false;
            float pitch = UnityEngine.Random.Range(0.92f, 1.06f);
            float vol = config.PsychologicalCueVolume * config.MasterVolume;

            switch (cueType)
            {
                case PsychologicalCueType.DistantWhisper:
                    clip = PickRandomClip(config.WhisperClips);
                    pitch = UnityEngine.Random.Range(0.85f, 1.0f);
                    break;

                case PsychologicalCueType.UnexplainedFootstep:
                    clip = PickRandomClip(config.UnexplainedFootstepClips);
                    break;

                case PsychologicalCueType.EmptyRoomSound:
                    clip = PickRandomClip(config.EmptyRoomSoundClips);
                    vol *= 0.85f;
                    break;

                case PsychologicalCueType.ReversedAnomaly:
                    clip = PickRandomClip(config.AnomalyDistortedClips);
                    reversed = true;
                    pitch = config.ReversedAnomalyPitch;
                    break;

                default:
                    clip = null;
                    break;
            }

            PlayPositionalClip(clip, worldPosition, vol, pitch, reversed);
            _lastPlayedCueName = clip != null ? clip.name : cueType.ToString();
            OnPsychologicalCuePlayed?.Invoke(cueType, worldPosition);
            Debug.Log($"[Audio] Cue={cueType} pos={worldPosition} clip={(clip != null ? clip.name : "None")}");
            return true;
        }

        /// <summary>
        /// Triggers localized positional breathing right behind the player camera when dread/tension permits.
        /// </summary>
        public bool TriggerBehindPlayerBreathing()
        {
            if (config == null || IsSilent || _behindPlayerSource == null)
            {
                return false;
            }

            Vector3 behindPos = ComputeBehindPlayerPosition();
            _behindPlayerSource.transform.position = behindPos;

            AudioClip clip = PickRandomClip(config.BehindPlayerBreathingClips);
            if (clip != null)
            {
                float vol = config.BehindBreathingVolume * config.MasterVolume;
                _behindPlayerSource.pitch = UnityEngine.Random.Range(0.88f, 0.96f);
                _behindPlayerSource.PlayOneShot(clip, vol);
            }

            _lastPlayedCueName = "BehindPlayerBreathing";
            Debug.Log($"[Audio] BehindPlayerBreathing at {behindPos}");
            return true;
        }

        /// <summary>
        /// Safely plays a 3D spatial AudioClip at worldPosition, handling null clips and negative reverse pitch cleanly.
        /// </summary>
        public void PlayPositionalClip(AudioClip clip, Vector3 worldPosition, float volume, float pitch = 1f, bool reversed = false)
        {
            if (clip == null || _positionalOneShotPool.Count == 0)
            {
                return;
            }

            AudioSource src = _positionalOneShotPool[_nextPoolIndex];
            _nextPoolIndex = (_nextPoolIndex + 1) % _positionalOneShotPool.Count;
            if (src == null) return;

            src.Stop();
            src.transform.position = worldPosition;
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume);

            if (reversed && pitch < 0f && clip.samples > 1)
            {
                src.pitch = pitch;
                src.timeSamples = Mathf.Max(0, clip.samples - 1);
                src.Play();
            }
            else
            {
                if (reversed && config != null)
                {
                    pitch = UnityEngine.Random.Range(config.DistortedPitchRange.x, config.DistortedPitchRange.y);
                }
                src.pitch = Mathf.Clamp(pitch, -2f, 2f);
                src.PlayOneShot(clip, Mathf.Clamp01(volume));
            }
        }

        private void HandleObserverStateChanged(ObserverState previousState, ObserverState newState)
        {
            if (config == null || observerAI == null)
            {
                return;
            }

            // ObserverAI dispatches Lowered/Stalking/Chase/Vanish directly through IObserverAudioBridge;
            // only the Watching state uses the state-changed hook so no cue fires twice.
            if (newState == ObserverState.Watching)
            {
                Vector3 pos = observerAI.transform.position;
                AudioClip watchClip = PickRandomClip(config.ObserverWatchClips);
                PlayAtObserverPosition(watchClip, pos, config.ObserverAudioVolume * config.MasterVolume * 0.65f, 0.95f);
                RecordObserverAudio("ObserverState_Watching", pos);
            }
        }

        private void UpdateSilenceState(float dt)
        {
            if (_silenceRemainingSeconds > 0f)
            {
                _silenceRemainingSeconds -= dt;
                if (_silenceRemainingSeconds <= 0f)
                {
                    _silenceRemainingSeconds = 0f;
                    OnSilenceEnded?.Invoke();
                    Debug.Log("[Audio] Silence ended");
                }
                else
                {
                    _silenceMultiplier = 0f;
                    return;
                }
            }

            float fadeRate = 1f / Mathf.Max(0.02f, config.SilenceFadeSeconds);
            _silenceMultiplier = Mathf.MoveTowards(_silenceMultiplier, 1f, fadeRate * dt);
        }

        private void ApplyVolumeLevels(float dread01)
        {
            if (config == null) return;

            float master = config.MasterVolume * _silenceMultiplier;

            if (_hotelAmbienceSource != null)
            {
                _hotelAmbienceSource.volume = Mathf.Lerp(config.AmbienceBaseVolume, config.AmbienceMaxDreadVolume, dread01) * master;
            }
            if (_ventilationHumSource != null)
            {
                _ventilationHumSource.volume = config.VentilationHumVolume * Mathf.Lerp(0.85f, 1.35f, dread01) * master;
            }
            if (_roomZoneSource != null)
            {
                float zoneScale = FindActiveZoneVolumeScale();
                _roomZoneSource.volume = config.RoomZoneVolume * zoneScale * master;
            }
            if (_elevatorAmbientSource != null)
            {
                _elevatorAmbientSource.volume = config.ElevatorSubtleVolume * master;
            }
            if (_playerBreathingSource != null)
            {
                float breathScale = dread01 > 0.05f ? Mathf.Lerp(config.BreathingMinVolume, config.BreathingMaxVolume, dread01) : 0f;
                _playerBreathingSource.volume = breathScale * master;
            }
            if (_heartbeatSource != null)
            {
                float hbScale = Mathf.Lerp(config.HeartbeatMinVolume, config.HeartbeatMaxVolume, dread01);
                _heartbeatSource.volume = hbScale * master;
            }
        }

        private void UpdateRoomZone()
        {
            if (playerTransform == null)
            {
                return;
            }

            Vector3 p = playerTransform.position;
            HotelAudioZoneType detected = HotelAudioZoneType.Lobby;
            string detectedName = "Lobby";

            bool matchedExplicitZone = false;
            for (int i = 0; i < roomZones.Count; i++)
            {
                RoomAmbienceZone z = roomZones[i];
                if (z != null && z.ContainsWorldPosition(p))
                {
                    detected = z.ZoneType;
                    detectedName = z.ZoneName;
                    matchedExplicitZone = true;
                    break;
                }
            }

            if (!matchedExplicitZone)
            {
                if (p.y >= 3.2f || p.z >= 68f)
                {
                    detected = HotelAudioZoneType.Attic;
                    detectedName = "Attic";
                }
                else if (Mathf.Abs(p.x) > 2.35f && p.z >= 10f && p.z <= 60f)
                {
                    detected = HotelAudioZoneType.GuestRoom;
                    detectedName = "GuestRoom";
                }
                else if (p.z >= 2f && p.z < 68f)
                {
                    detected = HotelAudioZoneType.Corridor;
                    detectedName = "Corridor";
                }
                else if (p.x <= -3.5f && p.z >= -3.5f && p.z <= 1.5f)
                {
                    detected = HotelAudioZoneType.Elevator;
                    detectedName = "ElevatorLobby";
                }
            }

            if (detected != _activeZoneType || detectedName != _activeZoneName)
            {
                _activeZoneType = detected;
                _activeZoneName = detectedName;
                SwapRoomZoneLoop(detected);
                OnRoomZoneChanged?.Invoke(detected, detectedName);
                Debug.Log($"[Audio] Zone={detectedName} ({detected})");
            }
        }

        private void UpdatePlayerDreadAudio(float dread, float dread01, float dt)
        {
            if (dread >= config.BreathingStartDread)
            {
                _breathingTimer -= dt;
                if (_breathingTimer <= 0f)
                {
                    _breathingTimer = Mathf.Lerp(config.BreathingMaxIntervalSeconds, config.BreathingMinIntervalSeconds, dread01);
                    AudioClip[] pool = dread >= config.HeartbeatFastDread
                        ? config.PlayerBreathingPanickedClips
                        : config.PlayerBreathingSlowClips;
                    AudioClip clip = PickRandomClip(pool);
                    if (clip != null && _playerBreathingSource != null)
                    {
                        float vol = Mathf.Lerp(config.BreathingMinVolume, config.BreathingMaxVolume, dread01) * config.MasterVolume;
                        _playerBreathingSource.pitch = Mathf.Lerp(0.95f, 1.12f, dread01);
                        _playerBreathingSource.PlayOneShot(clip, vol);
                    }
                }
            }

            bool chaseActive = observerAI != null && observerAI.IsChaseActive;
            if (dread >= config.HeartbeatSlowDread || chaseActive)
            {
                _heartbeatTimer -= dt;
                if (_heartbeatTimer <= 0f)
                {
                    float effectiveDread01 = chaseActive ? 1f : dread01;
                    _heartbeatTimer = Mathf.Lerp(config.HeartbeatMaxIntervalSeconds, config.HeartbeatMinIntervalSeconds, effectiveDread01);
                    AudioClip[] hbPool = (dread >= config.HeartbeatFastDread || chaseActive)
                        ? config.HeartbeatFastClips
                        : config.HeartbeatSlowClips;
                    AudioClip hbClip = PickRandomClip(hbPool);
                    if (hbClip != null && _heartbeatSource != null)
                    {
                        float vol = Mathf.Lerp(config.HeartbeatMinVolume, config.HeartbeatMaxVolume, effectiveDread01) * config.MasterVolume;
                        _heartbeatSource.pitch = Mathf.Lerp(0.96f, 1.15f, effectiveDread01);
                        _heartbeatSource.PlayOneShot(hbClip, vol);
                    }
                }
            }

            _behindBreathingCooldown -= dt;
            if (dread >= config.BehindBreathingMinDread && _behindBreathingCooldown <= 0f)
            {
                _behindBreathingCooldown = config.BehindBreathingCooldownSeconds;
                TriggerBehindPlayerBreathing();
            }
        }

        private void UpdateEnvironmentalCues(float dt)
        {
            _creakTimer -= dt;
            if (_creakTimer <= 0f)
            {
                _creakTimer = UnityEngine.Random.Range(config.CreakMinIntervalSeconds, config.CreakMaxIntervalSeconds);
                Vector3 creakPos = ComputeOffsetPositionAroundPlayer(UnityEngine.Random.Range(4f, 11f), true);
                AudioClip creak = PickRandomClip(config.CreakAndGroanClips);
                PlayPositionalClip(creak, creakPos, config.CreakVolume * config.MasterVolume, UnityEngine.Random.Range(0.84f, 1.04f));
            }

            _elevatorSubtleTimer -= dt;
            if (_elevatorSubtleTimer <= 0f)
            {
                _elevatorSubtleTimer = config.ElevatorSubtleIntervalSeconds;
                if (_elevatorAmbientSource != null)
                {
                    AudioClip elevClip = PickRandomClip(config.ElevatorSubtleClips);
                    if (elevClip != null)
                    {
                        _elevatorAmbientSource.PlayOneShot(elevClip, config.ElevatorSubtleVolume * config.MasterVolume * 0.6f);
                    }
                }
            }
        }

        private void UpdatePsychologicalCues(float dread, float dt)
        {
            _psychologicalCueTimer -= dt;
            if (_psychologicalCueTimer > 0f)
            {
                return;
            }

            float paceFactor = Mathf.Lerp(1.0f, 0.55f, Mathf.Clamp01(dread / 100f));
            _psychologicalCueTimer = UnityEngine.Random.Range(config.PsychologicalCueMinIntervalSeconds, config.PsychologicalCueMaxIntervalSeconds) * paceFactor;

            PsychologicalCueType pick;
            float roll = UnityEngine.Random.value;
            if (dread >= 55f && roll < 0.25f)
            {
                pick = PsychologicalCueType.ReversedAnomaly;
            }
            else if (roll < 0.55f)
            {
                pick = PsychologicalCueType.DistantWhisper;
            }
            else if (roll < 0.80f)
            {
                pick = PsychologicalCueType.UnexplainedFootstep;
            }
            else
            {
                pick = PsychologicalCueType.EmptyRoomSound;
            }

            Vector3 cuePos = pick == PsychologicalCueType.EmptyRoomSound
                ? PickEmptyHotelRoomPosition()
                : ComputeOffsetPositionAroundPlayer(UnityEngine.Random.Range(5f, 14f), false);

            PlayPsychologicalCue(pick, cuePos);
        }

        private void StartContinuousBeds()
        {
            if (config == null) return;

            if (_hotelAmbienceSource != null)
            {
                if (_hotelAmbienceSource.clip == null)
                {
                    _hotelAmbienceSource.clip = PickRandomClip(config.HotelAmbienceLoops);
                }
                _hotelAmbienceSource.loop = true;
                if (_hotelAmbienceSource.clip != null && !_hotelAmbienceSource.isPlaying)
                {
                    _hotelAmbienceSource.Play();
                }
            }

            // The game-wide ventilation drone (engine/computer hum) looped under everything and
            // wore on players, so it no longer plays. The channel stays for routing; the elevator
            // zone still uses those loops locally.
            if (_ventilationHumSource != null && _ventilationHumSource.isPlaying)
            {
                _ventilationHumSource.Stop();
            }

            SwapRoomZoneLoop(_activeZoneType);
        }

        private void SwapRoomZoneLoop(HotelAudioZoneType zone)
        {
            if (_roomZoneSource == null || config == null) return;
            AudioClip clip = PickRandomClip(config.GetZoneClips(zone));
            if (clip == _roomZoneSource.clip && _roomZoneSource.isPlaying) return;

            _roomZoneSource.Stop();
            _roomZoneSource.clip = clip;
            _roomZoneSource.loop = true;
            if (clip != null)
            {
                _roomZoneSource.Play();
            }
        }

        private void PlayAtObserverPosition(AudioClip clip, Vector3 worldPos, float volume, float pitch)
        {
            if (clip == null || _observerPositionalSource == null)
            {
                return;
            }
            _observerPositionalSource.transform.position = worldPos;
            _observerPositionalSource.pitch = pitch;
            _observerPositionalSource.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        private void RecordObserverAudio(string cueName, Vector3 worldPos)
        {
            _lastObserverAudioCue = cueName;
            OnObserverAudioTriggered?.Invoke(cueName, worldPos);
            Debug.Log($"[Audio] ObserverCue={cueName} pos={worldPos}");
        }

        private void SyncObserverPosition()
        {
            if (_observerPositionalSource != null && observerAI != null)
            {
                _observerPositionalSource.transform.position = observerAI.transform.position + Vector3.up * 1.4f;
            }
        }

        private AudioClip PickStingerClipForEvent(ScareEventType eventType)
        {
            return eventType switch
            {
                ScareEventType.Blackout => PickRandomClip(config.BlackoutStingerClips) ?? PickRandomClip(config.AudioStingerClips),
                ScareEventType.FoldHallway => PickRandomClip(config.FoldHallwayClips) ?? PickRandomClip(config.AnomalyDistortedClips),
                ScareEventType.FullChase => PickRandomClip(config.ObserverChaseClips) ?? PickRandomClip(config.AudioStingerClips),
                ScareEventType.ObserverAppearance => PickRandomClip(config.ObserverWatchClips) ?? PickRandomClip(config.AudioStingerClips),
                _ => PickRandomClip(config.AudioStingerClips)
            };
        }

        private float GetEffectiveDread()
        {
            if (_hasDreadOverride)
            {
                return _dreadOverrideValue;
            }
            return tensionDirector != null ? tensionDirector.CurrentDread : 10f;
        }

        private float GetScareIntensityMultiplier()
        {
            return _gameBridge != null ? Mathf.Clamp(_gameBridge.ScareIntensityMultiplier, 0.25f, 2f) : 1f;
        }

        private float FindActiveZoneVolumeScale()
        {
            if (playerTransform != null)
            {
                for (int i = 0; i < roomZones.Count; i++)
                {
                    if (roomZones[i] != null && roomZones[i].ContainsWorldPosition(playerTransform.position))
                    {
                        return roomZones[i].VolumeScale;
                    }
                }
            }
            return 1f;
        }

        private Vector3 ComputeBehindPlayerPosition()
        {
            if (playerTransform == null)
            {
                return Vector3.back * (config != null ? config.BehindBreathingDistanceMeters : 1.35f);
            }
            float dist = config != null ? config.BehindBreathingDistanceMeters : 1.35f;
            return playerTransform.position - playerTransform.forward * dist + Vector3.up * 1.55f;
        }

        private Vector3 ComputeOffsetPositionAroundPlayer(float distance, bool includeVerticalCreak)
        {
            Vector3 center = playerTransform != null ? playerTransform.position : transform.position;
            float angleRad = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float yOffset = includeVerticalCreak ? UnityEngine.Random.Range(1.8f, 3.1f) : 1.4f;
            return center + new Vector3(Mathf.Cos(angleRad) * distance, yOffset, Mathf.Sin(angleRad) * distance);
        }

        private static Vector3 PickEmptyHotelRoomPosition()
        {
            Vector3[] roomCenters =
            {
                new Vector3(5.3f, 1.4f, 17f),
                new Vector3(-5.3f, 1.4f, 29f),
                new Vector3(5.3f, 1.4f, 41f),
                new Vector3(-5.3f, 1.4f, 53f)
            };
            return roomCenters[UnityEngine.Random.Range(0, roomCenters.Length)];
        }

        private static AudioClip PickRandomClip(AudioClip[] pool)
        {
            if (pool == null || pool.Length == 0)
            {
                return null;
            }
            int idx = UnityEngine.Random.Range(0, pool.Length);
            if (pool[idx] != null) return pool[idx];

            for (int i = 0; i < pool.Length; i++)
            {
                if (pool[i] != null) return pool[i];
            }
            return null;
        }

        private void ResetTimers()
        {
            if (config == null) return;
            _creakTimer = config.CreakMinIntervalSeconds;
            _psychologicalCueTimer = config.PsychologicalCueMinIntervalSeconds;
            _elevatorSubtleTimer = config.ElevatorSubtleIntervalSeconds * 0.5f;
            _breathingTimer = 1.5f;
            _heartbeatTimer = 1.0f;
            _behindBreathingCooldown = 5.0f;
        }

        private void EnsureConfigAndSources()
        {
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<AudioHorrorConfig>();
            }
            if (playerController == null) playerController = FindAnyObjectByType<FirstPersonController>();
            if (playerTransform == null && playerController != null) playerTransform = playerController.transform;
            if (tensionDirector == null) tensionDirector = FindAnyObjectByType<TensionDirector>();
            if (observerAI == null) observerAI = FindAnyObjectByType<ObserverAI>();

            if (existingHotelAmbienceSource == null)
            {
                GameObject ambGo = GameObject.Find("HotelAmbienceAudio");
                if (ambGo != null) existingHotelAmbienceSource = ambGo.GetComponent<AudioSource>();
            }

            _hotelAmbienceSource = existingHotelAmbienceSource != null
                ? existingHotelAmbienceSource
                : GetOrCreateChildSource("HotelAmbienceChannel", 0f);
            _ventilationHumSource = GetOrCreateChildSource("VentilationHumChannel", 0f);
            _roomZoneSource = GetOrCreateChildSource("RoomZoneAmbienceChannel", 0f);
            _playerBreathingSource = GetOrCreateChildSource("PlayerBreathingChannel", 0f);
            _heartbeatSource = GetOrCreateChildSource("PlayerHeartbeatChannel", 0f);
            _stingerSource = GetOrCreateChildSource("DirectorStingerChannel", 0f);

            float spatial = config.PositionalSpatialBlend;
            _behindPlayerSource = GetOrCreateChildSource("BehindPlayerAudioChannel", spatial);
            _observerPositionalSource = GetOrCreateChildSource("ObserverPositionalAudioChannel", spatial);
            _elevatorAmbientSource = GetOrCreateChildSource("ElevatorPositionalAudioChannel", spatial);

            if (elevatorTransform != null)
            {
                _elevatorAmbientSource.transform.position = elevatorTransform.position + Vector3.up * 1.4f;
            }
            else
            {
                _elevatorAmbientSource.transform.position = new Vector3(-5.8f, 1.4f, -1.0f);
            }

            if (_positionalOneShotPool.Count == 0)
            {
                for (int i = 0; i < PositionalPoolSize; i++)
                {
                    _positionalOneShotPool.Add(GetOrCreateChildSource($"PositionalCue_{i:00}", spatial));
                }
            }
        }

        private AudioSource GetOrCreateChildSource(string childName, float spatialBlend)
        {
            Transform child = transform.Find(childName);
            GameObject go = child != null ? child.gameObject : new GameObject(childName);
            go.transform.SetParent(transform, false);

            AudioSource src = go.GetComponent<AudioSource>();
            if (src == null) src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = spatialBlend;
            src.minDistance = config != null ? config.SpatialMinDistance : 1.6f;
            src.maxDistance = config != null ? config.SpatialMaxDistance : 26f;
            src.rolloffMode = config != null ? config.SpatialRolloffMode : AudioRolloffMode.Logarithmic;
            return src;
        }

        private void BindSceneIntegrations()
        {
            MonoBehaviour[] all = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                MonoBehaviour b = all[i];
                if (b == null) continue;
                if (_loopProvider == null && b is ILoopContextProvider lp) _loopProvider = lp;
                if (_anomalyBridge == null && b is IAnomalyDirectorBridge ab) _anomalyBridge = ab;
                if (_gameBridge == null && b is IGameDirectorBridge gb) _gameBridge = gb;
                if (_lightingBridge == null && b is ILightingDirectorBridge lb) _lightingBridge = lb;
            }

            if (tensionDirector != null)
            {
                tensionDirector.SetIntegrations(_loopProvider, this, _anomalyBridge, _gameBridge, observerAI, _lightingBridge);
            }

            if (observerAI != null)
            {
                observerAI.SetIntegrations(_loopProvider, this, null, _anomalyBridge, tensionDirector);
                BindObserverEvents();
            }
        }

        private void BindObserverEvents()
        {
            if (_isSubscribedToObserver && _subscribedObserver != observerAI)
            {
                if (_subscribedObserver != null)
                {
                    _subscribedObserver.OnStateChanged -= HandleObserverStateChanged;
                }
                _subscribedObserver = null;
                _isSubscribedToObserver = false;
            }

            if (observerAI != null && !_isSubscribedToObserver)
            {
                observerAI.OnStateChanged += HandleObserverStateChanged;
                _subscribedObserver = observerAI;
                _isSubscribedToObserver = true;
            }
        }
    }
}
