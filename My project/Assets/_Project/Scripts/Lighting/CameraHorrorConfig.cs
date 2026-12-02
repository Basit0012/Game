using UnityEngine;

namespace EndlessHallway.Lighting
{
    /// <summary>
    /// Data-driven configuration for CameraHorrorController subtle physiological motion,
    /// dread scaling, small event impacts, and safe URP post-processing bounds.
    /// </summary>
    [CreateAssetMenu(fileName = "CameraHorrorConfig", menuName = "Endless Hallway/Lighting/Camera Horror Config")]
    public class CameraHorrorConfig : ScriptableObject
    {
        [Header("Physiological Breathing Motion (Camera Child Local Transform Only)")]
        [SerializeField, Min(0.05f)] private float baseBreathingFrequencyHz = 0.24f;
        [SerializeField, Min(0.05f)] private float highDreadBreathingFrequencyHz = 0.56f;
        [SerializeField, Range(0f, 0.02f)] private float baseBreathingVerticalMeters = 0.0045f;
        [SerializeField, Range(0f, 0.03f)] private float highDreadBreathingVerticalMeters = 0.011f;
        [SerializeField, Range(0f, 0.8f)] private float baseBreathingPitchDegrees = 0.16f;
        [SerializeField, Range(0f, 1.5f)] private float highDreadBreathingPitchDegrees = 0.42f;

        [Header("Walk & Sprint Subtle Instability")]
        [SerializeField, Range(0f, 1.5f)] private float walkRollAmplitudeDegrees = 0.22f;
        [SerializeField, Range(0f, 2.0f)] private float sprintRollAmplitudeDegrees = 0.52f;
        [SerializeField, Min(1f)] private float walkRollFrequencyHz = 1.65f;
        [SerializeField, Min(1f)] private float sprintRollFrequencyHz = 2.45f;

        [Header("High Dread Subtle Instability (Above Dread 50)")]
        [SerializeField, Range(0f, 100f)] private float dreadInstabilityThreshold = 50f;
        [SerializeField, Range(0f, 0.015f)] private float maxMicroJitterPositionMeters = 0.004f;
        [SerializeField, Range(0f, 1.5f)] private float maxMicroJitterRotationDegrees = 0.36f;

        [Header("Event Camera Impacts")]
        [SerializeField, Range(-6f, 0f)] private float maxImpactFovDelta = -2.2f;
        [SerializeField, Range(0f, 3f)] private float maxImpactTiltDegrees = 1.45f;
        [SerializeField, Range(0f, 0.03f)] private float maxImpactOffsetMeters = 0.014f;
        [SerializeField, Min(0.5f)] private float impactRecoverySpeed = 4.5f;

        [Header("Safe FOV Bounds")]
        [SerializeField, Range(-6f, 0f)] private float maxSustainedDreadFovCompression = -2.8f;
        [SerializeField, Min(0.5f)] private float fovRecoverySpeed = 3.2f;

        [Header("URP Post-Processing Bounds")]
        [SerializeField, Range(0f, 0.6f)] private float baselineVignetteIntensity = 0.26f;
        [SerializeField, Range(0f, 0.65f)] private float maxDreadVignetteIntensity = 0.46f;
        [SerializeField, Range(0f, 0.6f)] private float baselineFilmGrainIntensity = 0.20f;
        [SerializeField, Range(0f, 0.75f)] private float maxDreadFilmGrainIntensity = 0.44f;
        [SerializeField, Range(0f, 0.35f)] private float baselineChromaticAberration = 0.025f;
        [SerializeField, Range(0f, 0.45f)] private float maxDreadChromaticAberration = 0.19f;
        [SerializeField, Range(-2f, 2f)] private float baselinePostExposure = 0.28f;
        [SerializeField, Range(-1f, 0f)] private float maxDreadExposureDrop = -0.32f;
        [SerializeField, Range(-50f, 10f)] private float baselineSaturation = -14f;
        [SerializeField, Range(-60f, 0f)] private float maxDreadSaturation = -32f;
        [SerializeField, Range(-0.25f, 0f)] private float maxDreadLensDistortion = -0.075f;
        [SerializeField, Min(0.5f)] private float postProcessBlendSpeed = 2.5f;

        public float BaseBreathingFrequencyHz => baseBreathingFrequencyHz;
        public float HighDreadBreathingFrequencyHz => highDreadBreathingFrequencyHz;
        public float BaseBreathingVerticalMeters => baseBreathingVerticalMeters;
        public float HighDreadBreathingVerticalMeters => highDreadBreathingVerticalMeters;
        public float BaseBreathingPitchDegrees => baseBreathingPitchDegrees;
        public float HighDreadBreathingPitchDegrees => highDreadBreathingPitchDegrees;

        public float WalkRollAmplitudeDegrees => walkRollAmplitudeDegrees;
        public float SprintRollAmplitudeDegrees => sprintRollAmplitudeDegrees;
        public float WalkRollFrequencyHz => walkRollFrequencyHz;
        public float SprintRollFrequencyHz => sprintRollFrequencyHz;

        public float DreadInstabilityThreshold => dreadInstabilityThreshold;
        public float MaxMicroJitterPositionMeters => maxMicroJitterPositionMeters;
        public float MaxMicroJitterRotationDegrees => maxMicroJitterRotationDegrees;

        public float MaxImpactFovDelta => maxImpactFovDelta;
        public float MaxImpactTiltDegrees => maxImpactTiltDegrees;
        public float MaxImpactOffsetMeters => maxImpactOffsetMeters;
        public float ImpactRecoverySpeed => impactRecoverySpeed;

        public float MaxSustainedDreadFovCompression => maxSustainedDreadFovCompression;
        public float FovRecoverySpeed => fovRecoverySpeed;

        public float BaselineVignetteIntensity => baselineVignetteIntensity;
        public float MaxDreadVignetteIntensity => maxDreadVignetteIntensity;
        public float BaselineFilmGrainIntensity => baselineFilmGrainIntensity;
        public float MaxDreadFilmGrainIntensity => maxDreadFilmGrainIntensity;
        public float BaselineChromaticAberration => baselineChromaticAberration;
        public float MaxDreadChromaticAberration => maxDreadChromaticAberration;
        public float BaselinePostExposure => baselinePostExposure;
        public float MaxDreadExposureDrop => maxDreadExposureDrop;
        public float BaselineSaturation => baselineSaturation;
        public float MaxDreadSaturation => maxDreadSaturation;
        public float MaxDreadLensDistortion => maxDreadLensDistortion;
        public float PostProcessBlendSpeed => postProcessBlendSpeed;
    }
}
