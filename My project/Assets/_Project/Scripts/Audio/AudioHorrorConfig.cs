using UnityEngine;

namespace EndlessHallway.Audio
{
    /// <summary>
    /// Categories of hotel areas providing localized ambient beds.
    /// </summary>
    public enum HotelAudioZoneType
    {
        Lobby = 0,
        Corridor = 1,
        GuestRoom = 2,
        Elevator = 3,
        Attic = 4
    }

    /// <summary>
    /// Categories of psychological horror audio cues.
    /// </summary>
    public enum PsychologicalCueType
    {
        DistantWhisper = 0,
        UnexplainedFootstep = 1,
        EmptyRoomSound = 2,
        ReversedAnomaly = 3
    }

    /// <summary>
    /// Data-driven ScriptableObject configuring all environmental, player, psychological,
    /// Observer, and silence-drop audio parameters and CC0 clip pools for Phase 3.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioHorrorConfig_Default", menuName = "The Endless Hallway/Audio/Audio Horror Config", order = 1)]
    public class AudioHorrorConfig : ScriptableObject
    {
        [Header("Master & Base Volumes")]
        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.85f;
        [SerializeField, Range(0f, 1f)] private float ambienceBaseVolume = 0.22f;
        [SerializeField, Range(0f, 1f)] private float ambienceMaxDreadVolume = 0.48f;
        [SerializeField, Range(0f, 1f)] private float ventilationHumVolume = 0.14f;
        [SerializeField, Range(0f, 1f)] private float roomZoneVolume = 0.18f;
        [SerializeField, Range(0f, 1f)] private float creakVolume = 0.34f;
        [SerializeField, Range(0f, 1f)] private float elevatorSubtleVolume = 0.24f;

        [Header("Player Dread Audio Scaling")]
        [SerializeField, Range(0f, 100f)] private float breathingStartDread = 20f;
        [SerializeField, Range(0f, 1f)] private float breathingMinVolume = 0.08f;
        [SerializeField, Range(0f, 1f)] private float breathingMaxVolume = 0.42f;
        [SerializeField, Min(0.5f)] private float breathingMinIntervalSeconds = 1.6f;
        [SerializeField, Min(1f)] private float breathingMaxIntervalSeconds = 4.2f;

        [SerializeField, Range(0f, 100f)] private float heartbeatSlowDread = 30f;
        [SerializeField, Range(0f, 100f)] private float heartbeatFastDread = 65f;
        [SerializeField, Range(0f, 1f)] private float heartbeatMinVolume = 0.12f;
        [SerializeField, Range(0f, 1f)] private float heartbeatMaxVolume = 0.52f;
        [SerializeField, Min(0.3f)] private float heartbeatMinIntervalSeconds = 0.65f;
        [SerializeField, Min(0.6f)] private float heartbeatMaxIntervalSeconds = 1.55f;

        [SerializeField, Range(0f, 100f)] private float behindBreathingMinDread = 45f;
        [SerializeField, Range(0f, 1f)] private float behindBreathingVolume = 0.38f;
        [SerializeField, Min(1f)] private float behindBreathingCooldownSeconds = 18f;
        [SerializeField, Min(0.4f)] private float behindBreathingDistanceMeters = 1.35f;

        [Header("Psychological, Creak & Elevator Cadence")]
        [SerializeField, Range(0f, 1f)] private float psychologicalCueVolume = 0.40f;
        [SerializeField, Range(0f, 1f)] private float stingerVolume = 0.65f;
        [SerializeField, Range(0f, 1f)] private float observerAudioVolume = 0.55f;
        [SerializeField, Min(2f)] private float creakMinIntervalSeconds = 11f;
        [SerializeField, Min(4f)] private float creakMaxIntervalSeconds = 22f;
        [SerializeField, Min(2f)] private float psychologicalCueMinIntervalSeconds = 14f;
        [SerializeField, Min(4f)] private float psychologicalCueMaxIntervalSeconds = 26f;
        [SerializeField, Min(2f)] private float elevatorSubtleIntervalSeconds = 16f;
        [SerializeField, Min(0.01f)] private float silenceFadeSeconds = 0.08f;
        [SerializeField] private float reversedAnomalyPitch = -0.82f;
        [SerializeField] private Vector2 distortedPitchRange = new Vector2(0.68f, 0.88f);

        [Header("3D Spatial Attenuation")]
        [SerializeField, Range(0f, 1f)] private float positionalSpatialBlend = 1.0f;
        [SerializeField, Min(0.5f)] private float spatialMinDistance = 1.6f;
        [SerializeField, Min(2f)] private float spatialMaxDistance = 26f;
        [SerializeField] private AudioRolloffMode spatialRolloffMode = AudioRolloffMode.Logarithmic;

        [Header("1. Environmental Ambience Clips")]
        [SerializeField] private AudioClip[] hotelAmbienceLoops;
        [SerializeField] private AudioClip[] ventilationHumLoops;
        [SerializeField] private AudioClip[] creakAndGroanClips;
        [SerializeField] private AudioClip[] lobbyZoneLoops;
        [SerializeField] private AudioClip[] corridorZoneLoops;
        [SerializeField] private AudioClip[] roomZoneLoops;
        [SerializeField] private AudioClip[] atticZoneLoops;
        [SerializeField] private AudioClip[] elevatorSubtleClips;

        [Header("2. Player Audio Clips")]
        [SerializeField] private AudioClip[] playerBreathingSlowClips;
        [SerializeField] private AudioClip[] playerBreathingPanickedClips;
        [SerializeField] private AudioClip[] behindPlayerBreathingClips;
        [SerializeField] private AudioClip[] heartbeatSlowClips;
        [SerializeField] private AudioClip[] heartbeatFastClips;

        [Header("3. Psychological & Stinger Clips")]
        [SerializeField] private AudioClip[] whisperClips;
        [SerializeField] private AudioClip[] unexplainedFootstepClips;
        [SerializeField] private AudioClip[] emptyRoomSoundClips;
        [SerializeField] private AudioClip[] anomalyDistortedClips;
        [SerializeField] private AudioClip[] audioStingerClips;
        [SerializeField] private AudioClip[] blackoutStingerClips;
        [SerializeField] private AudioClip[] foldHallwayClips;

        [Header("4. Observer Positional Audio Clips")]
        [SerializeField] private AudioClip[] observerFootstepClips;
        [SerializeField] private AudioClip[] observerClothClips;
        [SerializeField] private AudioClip[] observerPageTurnClips;
        [SerializeField] private AudioClip[] observerWatchClips;
        [SerializeField] private AudioClip[] observerStalkClips;
        [SerializeField] private AudioClip[] observerChaseClips;
        [SerializeField] private AudioClip[] observerVanishClips;

        public float MasterVolume => masterVolume;
        public float AmbienceBaseVolume => ambienceBaseVolume;
        public float AmbienceMaxDreadVolume => ambienceMaxDreadVolume;
        public float VentilationHumVolume => ventilationHumVolume;
        public float RoomZoneVolume => roomZoneVolume;
        public float CreakVolume => creakVolume;
        public float ElevatorSubtleVolume => elevatorSubtleVolume;

        public float BreathingStartDread => breathingStartDread;
        public float BreathingMinVolume => breathingMinVolume;
        public float BreathingMaxVolume => breathingMaxVolume;
        public float BreathingMinIntervalSeconds => breathingMinIntervalSeconds;
        public float BreathingMaxIntervalSeconds => breathingMaxIntervalSeconds;

        public float HeartbeatSlowDread => heartbeatSlowDread;
        public float HeartbeatFastDread => heartbeatFastDread;
        public float HeartbeatMinVolume => heartbeatMinVolume;
        public float HeartbeatMaxVolume => heartbeatMaxVolume;
        public float HeartbeatMinIntervalSeconds => heartbeatMinIntervalSeconds;
        public float HeartbeatMaxIntervalSeconds => heartbeatMaxIntervalSeconds;

        public float BehindBreathingMinDread => behindBreathingMinDread;
        public float BehindBreathingVolume => behindBreathingVolume;
        public float BehindBreathingCooldownSeconds => behindBreathingCooldownSeconds;
        public float BehindBreathingDistanceMeters => behindBreathingDistanceMeters;

        public float PsychologicalCueVolume => psychologicalCueVolume;
        public float StingerVolume => stingerVolume;
        public float ObserverAudioVolume => observerAudioVolume;
        public float CreakMinIntervalSeconds => creakMinIntervalSeconds;
        public float CreakMaxIntervalSeconds => creakMaxIntervalSeconds;
        public float PsychologicalCueMinIntervalSeconds => psychologicalCueMinIntervalSeconds;
        public float PsychologicalCueMaxIntervalSeconds => psychologicalCueMaxIntervalSeconds;
        public float ElevatorSubtleIntervalSeconds => elevatorSubtleIntervalSeconds;
        public float SilenceFadeSeconds => silenceFadeSeconds;
        public float ReversedAnomalyPitch => reversedAnomalyPitch;
        public Vector2 DistortedPitchRange => distortedPitchRange;

        public float PositionalSpatialBlend => positionalSpatialBlend;
        public float SpatialMinDistance => spatialMinDistance;
        public float SpatialMaxDistance => spatialMaxDistance;
        public AudioRolloffMode SpatialRolloffMode => spatialRolloffMode;

        public AudioClip[] HotelAmbienceLoops => hotelAmbienceLoops;
        public AudioClip[] VentilationHumLoops => ventilationHumLoops;
        public AudioClip[] CreakAndGroanClips => creakAndGroanClips;
        public AudioClip[] LobbyZoneLoops => lobbyZoneLoops;
        public AudioClip[] CorridorZoneLoops => corridorZoneLoops;
        public AudioClip[] RoomZoneLoops => roomZoneLoops;
        public AudioClip[] AtticZoneLoops => atticZoneLoops;
        public AudioClip[] ElevatorSubtleClips => elevatorSubtleClips;

        public AudioClip[] PlayerBreathingSlowClips => playerBreathingSlowClips;
        public AudioClip[] PlayerBreathingPanickedClips => playerBreathingPanickedClips;
        public AudioClip[] BehindPlayerBreathingClips => behindPlayerBreathingClips;
        public AudioClip[] HeartbeatSlowClips => heartbeatSlowClips;
        public AudioClip[] HeartbeatFastClips => heartbeatFastClips;

        public AudioClip[] WhisperClips => whisperClips;
        public AudioClip[] UnexplainedFootstepClips => unexplainedFootstepClips;
        public AudioClip[] EmptyRoomSoundClips => emptyRoomSoundClips;
        public AudioClip[] AnomalyDistortedClips => anomalyDistortedClips;
        public AudioClip[] AudioStingerClips => audioStingerClips;
        public AudioClip[] BlackoutStingerClips => blackoutStingerClips;
        public AudioClip[] FoldHallwayClips => foldHallwayClips;

        public AudioClip[] ObserverFootstepClips => observerFootstepClips;
        public AudioClip[] ObserverClothClips => observerClothClips;
        public AudioClip[] ObserverPageTurnClips => observerPageTurnClips;
        public AudioClip[] ObserverWatchClips => observerWatchClips;
        public AudioClip[] ObserverStalkClips => observerStalkClips;
        public AudioClip[] ObserverChaseClips => observerChaseClips;
        public AudioClip[] ObserverVanishClips => observerVanishClips;

        public AudioClip[] GetZoneClips(HotelAudioZoneType zone)
        {
            return zone switch
            {
                HotelAudioZoneType.Lobby => lobbyZoneLoops,
                HotelAudioZoneType.Corridor => corridorZoneLoops,
                HotelAudioZoneType.GuestRoom => roomZoneLoops,
                HotelAudioZoneType.Attic => atticZoneLoops,
                HotelAudioZoneType.Elevator => ventilationHumLoops,
                _ => corridorZoneLoops
            };
        }

        public void AssignAllClipPools(
            AudioClip[] hotelAmbience,
            AudioClip[] ventHum,
            AudioClip[] creaks,
            AudioClip[] lobbyZone,
            AudioClip[] corridorZone,
            AudioClip[] roomZone,
            AudioClip[] atticZone,
            AudioClip[] elevatorSubtle,
            AudioClip[] breathingSlow,
            AudioClip[] breathingFast,
            AudioClip[] behindBreathing,
            AudioClip[] hbSlow,
            AudioClip[] hbFast,
            AudioClip[] whispers,
            AudioClip[] unexplainedSteps,
            AudioClip[] emptyRooms,
            AudioClip[] anomalyDistorted,
            AudioClip[] stingers,
            AudioClip[] blackoutStingers,
            AudioClip[] foldHallway,
            AudioClip[] obsFootsteps,
            AudioClip[] obsCloth,
            AudioClip[] obsPageTurns,
            AudioClip[] obsWatch,
            AudioClip[] obsStalk,
            AudioClip[] obsChase,
            AudioClip[] obsVanish)
        {
            hotelAmbienceLoops = hotelAmbience;
            ventilationHumLoops = ventHum;
            creakAndGroanClips = creaks;
            lobbyZoneLoops = lobbyZone;
            corridorZoneLoops = corridorZone;
            roomZoneLoops = roomZone;
            atticZoneLoops = atticZone;
            elevatorSubtleClips = elevatorSubtle;

            playerBreathingSlowClips = breathingSlow;
            playerBreathingPanickedClips = breathingFast;
            behindPlayerBreathingClips = behindBreathing;
            heartbeatSlowClips = hbSlow;
            heartbeatFastClips = hbFast;

            whisperClips = whispers;
            unexplainedFootstepClips = unexplainedSteps;
            emptyRoomSoundClips = emptyRooms;
            anomalyDistortedClips = anomalyDistorted;
            audioStingerClips = stingers;
            blackoutStingerClips = blackoutStingers;
            foldHallwayClips = foldHallway;

            observerFootstepClips = obsFootsteps;
            observerClothClips = obsCloth;
            observerPageTurnClips = obsPageTurns;
            observerWatchClips = obsWatch;
            observerStalkClips = obsStalk;
            observerChaseClips = obsChase;
            observerVanishClips = obsVanish;
        }
    }
}
