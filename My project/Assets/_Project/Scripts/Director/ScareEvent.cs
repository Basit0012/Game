using UnityEngine;

namespace EndlessHallway.Director
{
    /// <summary>
    /// Supported psychological horror scare and pacing event categories.
    /// </summary>
    public enum ScareEventType
    {
        AudioStinger = 0,
        LightFlicker = 1,
        ObserverAppearance = 2,
        PropMove = 3,
        FalseSafety = 4,
        FullChase = 5,
        Blackout = 6,
        FoldHallway = 7,
        EnvironmentalHaunting = 8,
        ObserverWatch = 9,
        MemoryManifestation = 10,
        ElevatorEvent = 11,
        SignatureScare = 12
    }

    /// <summary>
    /// Priority class of a horror event. Higher values win when two events compete;
    /// only one Major or StoryCritical event may run at a time.
    /// </summary>
    public enum HorrorCategory
    {
        Ambient = 0,
        Psychological = 1,
        Environmental = 2,
        Major = 3,
        StoryCritical = 4
    }

    /// <summary>
    /// Where in Marrow Point an event is allowed to happen.
    /// </summary>
    [System.Flags]
    public enum HorrorLocation
    {
        None = 0,
        Lobby = 1,
        Corridor = 2,
        Room = 4,
        Elevator = 8,
        Any = Lobby | Corridor | Room | Elevator
    }

    /// <summary>
    /// Built-in precondition gates evaluated before an event can be scheduled or executed.
    /// </summary>
    public enum ScarePrecondition
    {
        None = 0,
        RequiresCorridorLocation = 1,
        RequiresMinimumDarkness = 2,
        RequiresPriorMinorScare = 3,
        RequiresLoopFailureHistory = 4,
        RequiresFalseSafetyActive = 5,
        RequiresObserverReady = 6
    }

    /// <summary>
    /// Data-driven ScriptableObject configuring a single scare or pacing event evaluated by TensionDirector.
    /// </summary>
    [CreateAssetMenu(fileName = "SCARE_NewEvent", menuName = "The Endless Hallway/Director/Scare Event", order = 1)]
    public class ScareEvent : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string eventId = "NewScareEvent";
        [SerializeField] private ScareEventType eventType = ScareEventType.AudioStinger;

        [Header("Progression & Dread Gates")]
        [SerializeField, Min(1)] private int minLoop = 1;
        [SerializeField, Min(1)] private int maxLoop = 8;
        [SerializeField, Range(0f, 100f)] private float minDread = 10f;

        [Header("Pacing & Weighting")]
        [SerializeField, Min(0f)] private float cooldownSeconds = 30f;
        [SerializeField, Min(0f)] private float weight = 1f;
        [SerializeField, Min(0)] private int maxOccurrences = 0;

        [Header("Preconditions & Pacing Modifiers")]
        [SerializeField] private ScarePrecondition requiredPrecondition = ScarePrecondition.None;
        [SerializeField, Range(0f, 1f)] private float requiredMinDarkness = 0.5f;
        [SerializeField] private bool requiresSilenceDrop = false;
        [SerializeField] private bool isMajorScare = false;
        [SerializeField, Min(0f)] private float silenceLeadSeconds = 2.0f;
        [SerializeField, Min(0f)] private float eventDurationSeconds = 5.0f;

        [Header("Horror Layer")]
        [Tooltip("Priority class. Events marked as major scares are treated as Major even if this says less.")]
        [SerializeField] private HorrorCategory category = HorrorCategory.Ambient;
        [SerializeField] private HorrorLocation allowedLocations = HorrorLocation.Any;
        [Tooltip("Every flag here must be set in the save (GameSession story flags).")]
        [SerializeField] private string[] requiredStoryFlags = new string[0];
        [Tooltip("No flag here may be set in the save.")]
        [SerializeField] private string[] blockedStoryFlags = new string[0];
        [Tooltip("Plays at most once per playthrough; remembered across Continue, cleared by New Game.")]
        [SerializeField] private bool oncePerRun = false;
        [Tooltip("A chapter signature scare. Implies once per run.")]
        [SerializeField] private bool isSignature = false;
        [Tooltip("Sounds the handler plays in sync with the visual (first entry is the main one).")]
        [SerializeField] private EndlessHallway.Horror.AudioEventDefinition[] audioEvents = new EndlessHallway.Horror.AudioEventDefinition[0];

        public string EventId => string.IsNullOrWhiteSpace(eventId) ? name : eventId;
        public ScareEventType EventType => eventType;
        public int MinLoop => minLoop;
        public int MaxLoop => maxLoop;
        public float MinDread => minDread;
        public float CooldownSeconds => cooldownSeconds;
        public float Weight => weight;
        public ScarePrecondition RequiredPrecondition => requiredPrecondition;
        public float RequiredMinDarkness => requiredMinDarkness;
        public int MaxOccurrences => maxOccurrences;
        public bool RequiresSilenceDrop => requiresSilenceDrop || isMajorScare;
        public bool IsMajorScare => isMajorScare;
        public float SilenceLeadSeconds => silenceLeadSeconds;
        public float EventDurationSeconds => eventDurationSeconds;
        public HorrorCategory Category => isMajorScare && category < HorrorCategory.Major ? HorrorCategory.Major : category;
        public HorrorLocation AllowedLocations => allowedLocations;
        public string[] RequiredStoryFlags => requiredStoryFlags ?? System.Array.Empty<string>();
        public string[] BlockedStoryFlags => blockedStoryFlags ?? System.Array.Empty<string>();
        public bool IsSignature => isSignature;
        public bool OncePerRun => oncePerRun || isSignature;
        public EndlessHallway.Horror.AudioEventDefinition[] AudioEvents => audioEvents ?? System.Array.Empty<EndlessHallway.Horror.AudioEventDefinition>();
        public EndlessHallway.Horror.AudioEventDefinition PrimaryAudio => audioEvents != null && audioEvents.Length > 0 ? audioEvents[0] : null;

        /// <summary>
        /// Programmatic initializer intended for Editor setup tools and unit tests.
        /// </summary>
        public void Configure(
            string id,
            ScareEventType type,
            int minLoopValue,
            int maxLoopValue,
            float minDreadValue,
            float cooldownValue,
            float weightValue,
            ScarePrecondition precondition = ScarePrecondition.None,
            float minDarkness = 0.5f,
            int maxOccurrenceCount = 0,
            bool silenceDrop = false,
            bool majorScare = false,
            float silenceLead = 2.0f,
            float duration = 5.0f)
        {
            eventId = id;
            eventType = type;
            minLoop = Mathf.Max(1, minLoopValue);
            maxLoop = Mathf.Max(minLoop, maxLoopValue);
            minDread = Mathf.Clamp(minDreadValue, 0f, 100f);
            cooldownSeconds = Mathf.Max(0f, cooldownValue);
            weight = Mathf.Max(0f, weightValue);
            requiredPrecondition = precondition;
            requiredMinDarkness = Mathf.Clamp01(minDarkness);
            maxOccurrences = Mathf.Max(0, maxOccurrenceCount);
            requiresSilenceDrop = silenceDrop || majorScare;
            isMajorScare = majorScare;
            silenceLeadSeconds = Mathf.Max(0f, silenceLead);
            eventDurationSeconds = Mathf.Max(0f, duration);
        }

        /// <summary>
        /// Programmatic initializer for the horror-layer fields (setup tools and tests).
        /// </summary>
        public void ConfigureHorror(
            HorrorCategory horrorCategory,
            HorrorLocation locations = HorrorLocation.Any,
            bool once = false,
            bool signature = false,
            string[] requiredFlags = null,
            string[] blockedFlags = null,
            EndlessHallway.Horror.AudioEventDefinition[] audio = null)
        {
            category = horrorCategory;
            allowedLocations = locations;
            oncePerRun = once;
            isSignature = signature;
            requiredStoryFlags = requiredFlags ?? new string[0];
            blockedStoryFlags = blockedFlags ?? new string[0];
            audioEvents = audio ?? new EndlessHallway.Horror.AudioEventDefinition[0];
        }
    }
}
