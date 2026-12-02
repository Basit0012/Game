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
        FoldHallway = 7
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
    }
}
