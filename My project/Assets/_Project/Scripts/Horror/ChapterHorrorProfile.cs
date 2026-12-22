using System.Collections.Generic;
using EndlessHallway.Director;
using UnityEngine;

namespace EndlessHallway.Horror
{
    /// <summary>How hard a chapter leans on horror. Ordered from quietest to loudest.</summary>
    public enum ChapterIntensity
    {
        Low = 0,
        LowMedium = 1,
        Medium = 2,
        MediumHigh = 3,
        High = 4,
        VeryHigh = 5,
        Extreme = 6,
        EmotionalClimax = 7
    }

    /// <summary>
    /// Horror settings for one chapter (loops 1-8; loop 9 stands for the attic).
    /// The TensionDirector adds these events to its own list while the chapter is active,
    /// scales cooldowns, and refuses categories the chapter does not allow.
    /// </summary>
    [CreateAssetMenu(fileName = "HORROR_Chapter", menuName = "The Endless Hallway/Horror/Chapter Horror Profile", order = 11)]
    public sealed class ChapterHorrorProfile : ScriptableObject
    {
        public const int AtticChapter = 9;

        [SerializeField, Range(1, AtticChapter)] private int chapter = 1;
        [SerializeField] private ChapterIntensity intensity = ChapterIntensity.Low;
        [TextArea(2, 4)]
        [SerializeField] private string designNote = "";

        [Header("Allowed categories")]
        [SerializeField] private bool allowAmbient = true;
        [SerializeField] private bool allowPsychological = true;
        [SerializeField] private bool allowEnvironmental = true;
        [SerializeField] private bool allowMajor = false;

        [Header("Events")]
        [SerializeField] private List<ScareEvent> events = new List<ScareEvent>();
        [SerializeField] private ScareEvent signatureScare;

        [Header("Tuning")]
        [Tooltip("Multiplies every event cooldown while this chapter is active (lower = busier).")]
        [SerializeField, Range(0.25f, 4f)] private float cooldownScale = 1f;
        [Tooltip("0 = Observer barely shows, 1 = watches often and from closer.")]
        [SerializeField, Range(0f, 1f)] private float observerActivity = 0.2f;
        [Tooltip("0 = Imogen's memories are faint and far, 1 = close and clear.")]
        [SerializeField, Range(0f, 1f)] private float memoryIntensity = 0.2f;
        [Tooltip("Chance (0-1) that an elevator ride in this chapter gets an elevator event.")]
        [SerializeField, Range(0f, 1f)] private float elevatorEventChance = 0.2f;

        public int Chapter => chapter;
        public ChapterIntensity Intensity => intensity;
        public string DesignNote => designNote;
        public IReadOnlyList<ScareEvent> Events => events;
        public ScareEvent SignatureScare => signatureScare;
        public float CooldownScale => cooldownScale;
        public float ObserverActivity => observerActivity;
        public float MemoryIntensity => memoryIntensity;
        public float ElevatorEventChance => elevatorEventChance;

        /// <summary>StoryCritical events are never blocked by a chapter profile.</summary>
        public bool AllowsCategory(HorrorCategory category)
        {
            switch (category)
            {
                case HorrorCategory.Ambient: return allowAmbient;
                case HorrorCategory.Psychological: return allowPsychological;
                case HorrorCategory.Environmental: return allowEnvironmental;
                case HorrorCategory.Major: return allowMajor;
                default: return true;
            }
        }

        /// <summary>The chapter's events plus its signature scare, without duplicates or nulls.</summary>
        public IEnumerable<ScareEvent> AllEvents()
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i] != null) yield return events[i];
            }
            if (signatureScare != null && !events.Contains(signatureScare)) yield return signatureScare;
        }

        public void Configure(
            int chapterNumber,
            ChapterIntensity chapterIntensity,
            bool ambient,
            bool psychological,
            bool environmental,
            bool major,
            IEnumerable<ScareEvent> eventList,
            ScareEvent signature,
            float cooldownMultiplier,
            float observer,
            float memory,
            float elevatorChance,
            string note = "")
        {
            chapter = Mathf.Clamp(chapterNumber, 1, AtticChapter);
            intensity = chapterIntensity;
            allowAmbient = ambient;
            allowPsychological = psychological;
            allowEnvironmental = environmental;
            allowMajor = major;
            events = eventList != null ? new List<ScareEvent>(eventList) : new List<ScareEvent>();
            signatureScare = signature;
            cooldownScale = Mathf.Clamp(cooldownMultiplier, 0.25f, 4f);
            observerActivity = Mathf.Clamp01(observer);
            memoryIntensity = Mathf.Clamp01(memory);
            elevatorEventChance = Mathf.Clamp01(elevatorChance);
            designNote = note ?? "";
        }
    }
}
