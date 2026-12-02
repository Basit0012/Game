using System.Collections.Generic;
using UnityEngine;

namespace EndlessHallway.Observer
{
    /// <summary>
    /// Data-driven configuration ScriptableObject governing Observer state timings,
    /// camera-based observation detection, stalking/chase speeds, teleport rules, and audio cues.
    /// </summary>
    [CreateAssetMenu(fileName = "ObserverConfig_Default", menuName = "The Endless Hallway/Observer/Observer Config", order = 1)]
    public class ObserverConfig : ScriptableObject
    {
        [Header("Loop Gating & Appearance Timings")]
        [SerializeField, Min(1)] private int appearanceMinLoop = 3;
        [SerializeField, Min(1f)] private float watchingDurationSeconds = 12.0f;
        [SerializeField, Min(1f)] private float loweredDurationSeconds = 10.0f;
        [SerializeField, Min(0.5f)] private float watchingSlowTurnIntervalSeconds = 3.5f;
        [SerializeField, Min(0.2f)] private float watchingSlowTurnDurationSeconds = 1.6f;
        [SerializeField, Min(0.1f)] private float vanishDissolveDurationSeconds = 1.15f;
        [SerializeField, Min(0f)] private float minReappearanceCooldownSeconds = 20.0f;
        [SerializeField, Min(0.1f)] private float directorReappearDelaySeconds = 26.0f;

        [Header("Posture & Animation")]
        [SerializeField] private float characterScale = 1.0f;
        [SerializeField, Range(0f, 45f)] private float headTiltAngleDegrees = 18.0f;
        [SerializeField, Range(0f, 65f)] private float loweredHeadPitchDegrees = 42.0f;
        [SerializeField, Min(0.01f)] private float crossfadeSeconds = 0.22f;
        [SerializeField, Min(1f)] private float turnSpeedDegreesPerSecond = 360f;
        [SerializeField] private string dissolveShaderProperty = "_DissolveAmount";

        [Header("Observation & Line-of-Sight Detection")]
        [SerializeField, Range(-15f, 15f)] private float fovMarginDegrees = 2.0f;
        [SerializeField, Range(2f, 45f)] private float directLookHalfAngleDegrees = 14.0f;
        [SerializeField, Range(10f, 75f)] private float peripheralHalfAngleDegrees = 38.0f;
        [SerializeField, Min(1f)] private float maxDetectionDistanceMeters = 45.0f;
        [SerializeField, Min(0f)] private float directLookVanishDelaySeconds = 0.35f;
        [SerializeField, Min(0.5f)] private float approachVanishDistanceMeters = 2.6f;
        [SerializeField] private float playerEyeHeightFallbackMeters = 1.6f;
        [SerializeField] private LayerMask occlusionLayerMask = ~0;
        [SerializeField] private float[] lineOfSightSampleHeights = { 0.45f, 1.05f, 1.55f, 1.78f };

        [Header("Movement & Chase Rules")]
        [SerializeField, Min(0.1f)] private float stalkSpeedMetersPerSecond = 1.4f;
        [SerializeField, Min(0.5f)] private float chaseSpeedMetersPerSecond = 5.6f;
        [SerializeField, Min(0.3f)] private float chaseCatchDistanceMeters = 1.45f;
        [SerializeField, Min(0.5f)] private float chaseLungeTriggerDistanceMeters = 2.4f;
        [SerializeField, Min(1f)] private float chaseTimeoutSeconds = 11.0f;
        [SerializeField, Range(0f, 100f)] private float chaseMinDreadPrecondition = 25.0f;
        [SerializeField, Min(0f)] private float chaseCooldownSeconds = 30.0f;
        [SerializeField, Min(1f)] private float chaseTriggerMaxDistanceMeters = 32.0f;
        [SerializeField] private bool useNavMeshWhenAvailable = true;
        [SerializeField, Min(0.1f)] private float navMeshSampleRadiusMeters = 1.5f;

        [Header("Teleport Validation & Collision Avoidance")]
        [SerializeField, Min(0.15f)] private float bodyRadiusMeters = 0.42f;
        [SerializeField, Min(1.0f)] private float bodyHeightMeters = 1.88f;
        [SerializeField, Min(0.2f)] private float floorSnapDistanceMeters = 1.8f;
        [SerializeField, Min(1.0f)] private float minTeleportDistanceFromPlayerMeters = 4.5f;
        [SerializeField, Min(5.0f)] private float maxTeleportDistanceFromPlayerMeters = 42.0f;
        [SerializeField, Min(0.5f)] private float minDistanceBetweenDistinctTeleportsMeters = 2.5f;
        [SerializeField] private LayerMask obstacleCollisionMask = ~0;
        [SerializeField] private List<ObserverTeleportPattern> defaultTeleportPatterns = new List<ObserverTeleportPattern>
        {
            new ObserverTeleportPattern { PatternId = "Lobby_WestCorner", Position = new Vector3(-5.2f, 0f, -12.5f), ForwardDirection = Vector3.right, PreferredState = ObserverState.Lowered, MinLoop = 1 },
            new ObserverTeleportPattern { PatternId = "Corridor_SouthEnd", Position = new Vector3(0f, 0f, 5f), ForwardDirection = Vector3.back, PreferredState = ObserverState.Watching, MinLoop = 1 },
            new ObserverTeleportPattern { PatternId = "Corridor_Alcove210", Position = new Vector3(1.1f, 0f, 17f), ForwardDirection = Vector3.left, PreferredState = ObserverState.Lowered, MinLoop = 1 },
            new ObserverTeleportPattern { PatternId = "Corridor_MidSegment", Position = new Vector3(-0.9f, 0f, 24f), ForwardDirection = Vector3.back, PreferredState = ObserverState.Watching, MinLoop = 1 },
            new ObserverTeleportPattern { PatternId = "Corridor_Alcove212", Position = new Vector3(-1.1f, 0f, 29f), ForwardDirection = Vector3.right, PreferredState = ObserverState.Lowered, MinLoop = 1 },
            new ObserverTeleportPattern { PatternId = "Corridor_MidTurn", Position = new Vector3(0.8f, 0f, 38f), ForwardDirection = Vector3.back, PreferredState = ObserverState.Stalking, MinLoop = 1 },
            new ObserverTeleportPattern { PatternId = "Corridor_Alcove214", Position = new Vector3(1.1f, 0f, 41f), ForwardDirection = Vector3.left, PreferredState = ObserverState.Watching, MinLoop = 1 },
            new ObserverTeleportPattern { PatternId = "Corridor_Alcove216", Position = new Vector3(-1.1f, 0f, 53f), ForwardDirection = Vector3.right, PreferredState = ObserverState.Lowered, MinLoop = 1 },
            new ObserverTeleportPattern { PatternId = "Corridor_NorthStairApproach", Position = new Vector3(0f, 0f, 59f), ForwardDirection = Vector3.back, PreferredState = ObserverState.Watching, MinLoop = 1 },
            new ObserverTeleportPattern { PatternId = "Lobby_EastWing", Position = new Vector3(2.8f, 0f, -4.5f), ForwardDirection = Vector3.forward, PreferredState = ObserverState.Lowered, MinLoop = 1 }
        };

        [Header("Audio Hook Cadence & Placeholder Clips")]
        [SerializeField, Min(0.15f)] private float footstepIntervalStalkSeconds = 0.72f;
        [SerializeField, Min(0.1f)] private float footstepIntervalChaseSeconds = 0.30f;
        [SerializeField, Min(1f)] private float breathingIntervalSeconds = 4.2f;
        [SerializeField, Min(1f)] private float pageTurnVoiceIntervalSeconds = 6.5f;
        [SerializeField] private AudioClip[] footstepClips;
        [SerializeField] private AudioClip[] pageTurnVoiceClips;
        [SerializeField] private AudioClip[] breathingClips;
        [SerializeField] private AudioClip vanishClip;
        [SerializeField] private AudioClip chaseClip;

        public int AppearanceMinLoop => appearanceMinLoop;
        public float WatchingDurationSeconds => watchingDurationSeconds;
        public float LoweredDurationSeconds => loweredDurationSeconds;
        public float WatchingSlowTurnIntervalSeconds => watchingSlowTurnIntervalSeconds;
        public float WatchingSlowTurnDurationSeconds => watchingSlowTurnDurationSeconds;
        public float VanishDissolveDurationSeconds => vanishDissolveDurationSeconds;
        public float MinReappearanceCooldownSeconds => minReappearanceCooldownSeconds;
        public float DirectorReappearDelaySeconds => directorReappearDelaySeconds;

        public float CharacterScale => characterScale;
        public float HeadTiltAngleDegrees => headTiltAngleDegrees;
        public float LoweredHeadPitchDegrees => loweredHeadPitchDegrees;
        public float CrossfadeSeconds => crossfadeSeconds;
        public float TurnSpeedDegreesPerSecond => turnSpeedDegreesPerSecond;
        public string DissolveShaderProperty => dissolveShaderProperty;

        public float FovMarginDegrees => fovMarginDegrees;
        public float DirectLookHalfAngleDegrees => directLookHalfAngleDegrees;
        public float PeripheralHalfAngleDegrees => peripheralHalfAngleDegrees;
        public float MaxDetectionDistanceMeters => maxDetectionDistanceMeters;
        public float DirectLookVanishDelaySeconds => directLookVanishDelaySeconds;
        public float ApproachVanishDistanceMeters => approachVanishDistanceMeters;
        public float PlayerEyeHeightFallbackMeters => playerEyeHeightFallbackMeters;
        public LayerMask OcclusionLayerMask => occlusionLayerMask;
        public float[] LineOfSightSampleHeights => lineOfSightSampleHeights;

        public float StalkSpeedMetersPerSecond => stalkSpeedMetersPerSecond;
        public float ChaseSpeedMetersPerSecond => chaseSpeedMetersPerSecond;
        public float ChaseCatchDistanceMeters => chaseCatchDistanceMeters;
        public float ChaseLungeTriggerDistanceMeters => chaseLungeTriggerDistanceMeters;
        public float ChaseTimeoutSeconds => chaseTimeoutSeconds;
        public float ChaseMinDreadPrecondition => chaseMinDreadPrecondition;
        public float ChaseCooldownSeconds => chaseCooldownSeconds;
        public float ChaseTriggerMaxDistanceMeters => chaseTriggerMaxDistanceMeters;
        public bool UseNavMeshWhenAvailable => useNavMeshWhenAvailable;
        public float NavMeshSampleRadiusMeters => navMeshSampleRadiusMeters;

        public float BodyRadiusMeters => bodyRadiusMeters;
        public float BodyHeightMeters => bodyHeightMeters;
        public float FloorSnapDistanceMeters => floorSnapDistanceMeters;
        public float MinTeleportDistanceFromPlayerMeters => minTeleportDistanceFromPlayerMeters;
        public float MaxTeleportDistanceFromPlayerMeters => maxTeleportDistanceFromPlayerMeters;
        public float MinDistanceBetweenDistinctTeleportsMeters => minDistanceBetweenDistinctTeleportsMeters;
        public LayerMask ObstacleCollisionMask => obstacleCollisionMask;
        public IReadOnlyList<ObserverTeleportPattern> DefaultTeleportPatterns => defaultTeleportPatterns;

        public float FootstepIntervalStalkSeconds => footstepIntervalStalkSeconds;
        public float FootstepIntervalChaseSeconds => footstepIntervalChaseSeconds;
        public float BreathingIntervalSeconds => breathingIntervalSeconds;
        public float PageTurnVoiceIntervalSeconds => pageTurnVoiceIntervalSeconds;
        public AudioClip[] FootstepClips => footstepClips;
        public AudioClip[] PageTurnVoiceClips => pageTurnVoiceClips;
        public AudioClip[] BreathingClips => breathingClips;
        public AudioClip VanishClip => vanishClip;
        public AudioClip ChaseClip => chaseClip;

        /// <summary>
        /// Assigns placeholder audio clips from Editor setup tools without duplicating audio management logic.
        /// </summary>
        public void AssignPlaceholderAudio(
            AudioClip[] footsteps,
            AudioClip[] pageTurns,
            AudioClip[] breathings,
            AudioClip vanish,
            AudioClip chase)
        {
            footstepClips = footsteps;
            pageTurnVoiceClips = pageTurns;
            breathingClips = breathings;
            vanishClip = vanish;
            chaseClip = chase;
        }
    }
}
