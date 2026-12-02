using UnityEngine;

namespace EndlessHallway.Director
{
    /// <summary>
    /// Serialized configuration driving TensionDirector dread calculation, pacing limits, and cooldown rules.
    /// Avoids hardcoded magic numbers across gameplay systems.
    /// </summary>
    [CreateAssetMenu(fileName = "TensionDirectorConfig", menuName = "The Endless Hallway/Director/Tension Director Config", order = 0)]
    public class TensionDirectorConfig : ScriptableObject
    {
        [Header("Dread Range & Smoothing")]
        [SerializeField, Range(0f, 100f)] private float baselineDread = 8f;
        [SerializeField, Range(1f, 100f)] private float maxDread = 100f;
        [SerializeField, Min(0.1f)] private float dreadRiseRatePerSecond = 6.5f;
        [SerializeField, Min(0.1f)] private float dreadDecayRatePerSecond = 3.5f;

        [Header("Dread Input Weights (Target Contribution 0..100)")]
        [SerializeField, Min(0f)] private float timeSinceScareWeight = 18f;
        [SerializeField] private AnimationCurve timeSinceScareCurve = AnimationCurve.EaseInOut(0f, 0f, 120f, 1f);

        [SerializeField, Min(0f)] private float movementSpeedWeight = 8f;
        [SerializeField] private AnimationCurve movementSpeedCurve = AnimationCurve.Linear(0f, 0f, 6f, 1f);

        [SerializeField, Min(0f)] private float sprintingWeight = 12f;
        [SerializeField, Min(0f)] private float lookingAtObserverWeight = 22f;

        [SerializeField, Min(0f)] private float darknessWeight = 18f;
        [SerializeField] private AnimationCurve darknessCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [SerializeField, Min(0f)] private float loopNumberWeight = 24f;
        [SerializeField] private AnimationCurve loopNumberCurve = AnimationCurve.Linear(1f, 0.05f, 8f, 1f);

        [SerializeField, Min(0f)] private float recentFailuresWeight = 16f;
        [SerializeField] private AnimationCurve recentFailuresCurve = AnimationCurve.Linear(0f, 0f, 3f, 1f);

        [SerializeField, Min(0f)] private float standingStillWeight = 12f;
        [SerializeField] private AnimationCurve standingStillCurve = AnimationCurve.EaseInOut(0f, 0f, 20f, 1f);
        [SerializeField, Min(0.01f)] private float standingStillSpeedThreshold = 0.15f;

        [Header("Scheduler & Horror Pacing Rules")]
        [SerializeField, Min(1f)] private float evaluationIntervalSeconds = 4.0f;
        [SerializeField, Min(1f)] private float minScheduleDelaySeconds = 10.0f;
        [SerializeField, Min(1f)] private float maxScheduleDelaySeconds = 26.0f;
        [SerializeField, Range(0.30f, 0.90f)] private float noEventAnomalyRatio = 0.35f;
        [SerializeField, Min(240f)] private float majorScareMinCooldownSeconds = 240f;
        [SerializeField, Min(1f)] private float falseSafetyRequiredSeconds = 12f;
        [SerializeField, Min(0.1f)] private float defaultSilenceDropSeconds = 2.0f;
        [SerializeField, Range(0.25f, 2.0f)] private float scareIntensityMultiplier = 1.0f;

        [Header("Darkness Sampling (Read-Only Fallback)")]
        [SerializeField, Min(0.1f)] private float referenceBrightLightIntensity = 3.5f;
        [SerializeField, Min(1f)] private float lightSampleRadiusMeters = 12f;

        public float BaselineDread => baselineDread;
        public float MaxDread => maxDread;
        public float DreadRiseRatePerSecond => dreadRiseRatePerSecond;
        public float DreadDecayRatePerSecond => dreadDecayRatePerSecond;

        public float TimeSinceScareWeight => timeSinceScareWeight;
        public AnimationCurve TimeSinceScareCurve => timeSinceScareCurve;
        public float MovementSpeedWeight => movementSpeedWeight;
        public AnimationCurve MovementSpeedCurve => movementSpeedCurve;
        public float SprintingWeight => sprintingWeight;
        public float LookingAtObserverWeight => lookingAtObserverWeight;
        public float DarknessWeight => darknessWeight;
        public AnimationCurve DarknessCurve => darknessCurve;
        public float LoopNumberWeight => loopNumberWeight;
        public AnimationCurve LoopNumberCurve => loopNumberCurve;
        public float RecentFailuresWeight => recentFailuresWeight;
        public AnimationCurve RecentFailuresCurve => recentFailuresCurve;
        public float StandingStillWeight => standingStillWeight;
        public AnimationCurve StandingStillCurve => standingStillCurve;
        public float StandingStillSpeedThreshold => standingStillSpeedThreshold;

        public float EvaluationIntervalSeconds => evaluationIntervalSeconds;
        public float MinScheduleDelaySeconds => minScheduleDelaySeconds;
        public float MaxScheduleDelaySeconds => Mathf.Max(minScheduleDelaySeconds, maxScheduleDelaySeconds);
        public float NoEventAnomalyRatio => Mathf.Clamp(noEventAnomalyRatio, 0.30f, 0.90f);
        public float MajorScareMinCooldownSeconds => Mathf.Max(240f, majorScareMinCooldownSeconds);
        public float FalseSafetyRequiredSeconds => falseSafetyRequiredSeconds;
        public float DefaultSilenceDropSeconds => defaultSilenceDropSeconds;
        public float ScareIntensityMultiplier
        {
            get => scareIntensityMultiplier;
            set => scareIntensityMultiplier = Mathf.Clamp(value, 0.25f, 2.0f);
        }

        public float ReferenceBrightLightIntensity => referenceBrightLightIntensity;
        public float LightSampleRadiusMeters => lightSampleRadiusMeters;
    }
}
