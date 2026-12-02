using UnityEngine;

namespace EndlessHallway.Lighting
{
    /// <summary>
    /// Data-driven configuration for hotel zone atmospheres, flicker profiles, localized darkness,
    /// blackout pacing, Dread tier multipliers, and Observer visual lighting reactions.
    /// </summary>
    [CreateAssetMenu(fileName = "LightingHorrorConfig", menuName = "Endless Hallway/Lighting/Lighting Horror Config")]
    public class LightingHorrorConfig : ScriptableObject
    {
        [Header("Dread Thresholds (0 to 100)")]
        [SerializeField, Range(0f, 100f)] private float subtleDreadMin = 20f;
        [SerializeField, Range(0f, 100f)] private float elevatedDreadMin = 40f;
        [SerializeField, Range(0f, 100f)] private float highDreadMin = 65f;
        [SerializeField, Range(0f, 100f)] private float criticalDreadMin = 85f;
        [SerializeField, Min(0.1f)] private float dreadBlendSpeed = 2.0f;

        [Header("Dread Lighting Multipliers (Calm / Subtle / Elevated / High / Critical)")]
        [SerializeField, Range(0.1f, 1.25f)] private float calmIntensityScale = 1.0f;
        [SerializeField, Range(0.1f, 1.25f)] private float subtleIntensityScale = 0.94f;
        [SerializeField, Range(0.1f, 1.25f)] private float elevatedIntensityScale = 0.84f;
        [SerializeField, Range(0.1f, 1.25f)] private float highIntensityScale = 0.72f;
        [SerializeField, Range(0.1f, 1.25f)] private float criticalIntensityScale = 0.62f;

        [Header("Dread Color Temperature & Ambient Shifts")]
        [SerializeField] private Color warmBaselineTint = new Color(1.0f, 0.96f, 0.89f);
        [SerializeField] private Color sicklyDreadTint = new Color(0.84f, 0.90f, 0.86f);
        [SerializeField] private Color loweredColdTint = new Color(0.76f, 0.86f, 0.96f);
        [SerializeField] private float calmAmbientScale = 1.0f;
        [SerializeField] private float criticalAmbientScale = 0.58f;
        [SerializeField] private float calmFogDensity = 0.026f;
        [SerializeField] private float highDreadFogDensity = 0.044f;

        [Header("Zone Atmosphere Multipliers")]
        [SerializeField, Range(0.2f, 1.5f)] private float lobbyBaselineScale = 1.0f;
        [SerializeField, Range(0.2f, 1.5f)] private float elevatorLobbyBaselineScale = 0.95f;
        [SerializeField, Range(0.2f, 1.5f)] private float corridorBaselineScale = 0.92f;
        [SerializeField, Range(0.2f, 1.5f)] private float roomsBaselineScale = 0.90f;
        [SerializeField, Range(0.2f, 1.5f)] private float stairwellBaselineScale = 0.88f;
        [SerializeField, Range(0.2f, 1.5f)] private float atticBaselineScale = 0.84f;

        [Header("Flicker Cooldowns & Limits")]
        [SerializeField, Min(0.5f)] private float minGlobalFlickerCooldownSeconds = 6.0f;
        [SerializeField, Min(0.5f)] private float perLightFlickerCooldownSeconds = 10.0f;
        [SerializeField, Min(0.5f)] private float ambientInstabilityMinInterval = 9.0f;
        [SerializeField, Min(1.0f)] private float ambientInstabilityMaxInterval = 18.0f;
        [SerializeField, Range(0f, 100f)] private float ambientInstabilityMinDread = 32f;

        [Header("Flicker Profile Parameters")]
        [SerializeField, Min(0.2f)] private float subtleInstabilityDuration = 2.2f;
        [SerializeField, Range(0.5f, 1f)] private float subtleInstabilityMinLevel = 0.78f;
        [SerializeField, Min(0.2f)] private float shortIrregularDuration = 1.6f;
        [SerializeField, Range(0.05f, 0.6f)] private float shortIrregularMinLevel = 0.14f;
        [SerializeField, Min(0.5f)] private float gradualDimmingDuration = 4.5f;
        [SerializeField, Range(0.05f, 0.6f)] private float gradualDimmingMinLevel = 0.22f;
        [SerializeField, Min(0.5f)] private float suddenBlackoutHoldDuration = 3.2f;
        [SerializeField, Min(0.5f)] private float slowRecoveryDuration = 3.6f;
        [SerializeField, Min(0.02f)] private float flickerStepMinSeconds = 0.045f;
        [SerializeField, Min(0.05f)] private float flickerStepMaxSeconds = 0.16f;

        [Header("Localized Darkness & Blackout Settings")]
        [SerializeField, Min(1f)] private float localizedDarknessDefaultRadius = 9.5f;
        [SerializeField, Min(0.5f)] private float localizedDarknessDefaultDuration = 5.5f;
        [SerializeField, Range(0f, 0.4f)] private float localizedDarknessIntensityFloor = 0.08f;
        [SerializeField, Min(1f)] private float blackoutCooldownSeconds = 18.0f;
        [SerializeField, Min(0.5f)] private float blackoutDefaultDuration = 4.5f;
        [SerializeField, Min(0.5f)] private float blackoutRecoverySeconds = 3.2f;
        [SerializeField, Range(0f, 0.3f)] private float blackoutPlayerFillScale = 0.14f;
        [SerializeField, Range(-5f, 0f)] private float blackoutPostExposureDrop = -2.65f;
        [SerializeField, Range(0f, 0.25f)] private float blackoutFogDensity = 0.078f;

        [Header("Observer Visual Integration")]
        [SerializeField, Min(2f)] private float observerLightDimRadius = 11.0f;
        [SerializeField, Range(0.1f, 1f)] private float watchingCorridorDimMultiplier = 0.72f;
        [SerializeField, Range(0.1f, 1f)] private float loweredCorridorDimMultiplier = 0.56f;
        [SerializeField, Range(0.05f, 1f)] private float vanishPulseDropMultiplier = 0.20f;
        [SerializeField, Min(0.1f)] private float vanishPulseDurationSeconds = 0.65f;
        [SerializeField, Min(0.5f)] private float observerChaseFlickerInterval = 1.4f;
        [SerializeField, Range(0f, 1f)] private float observerVanishCooldownSeconds = 1.2f;

        [Header("Fluorescent Emissive Response")]
        [SerializeField] private Color fluorescentBaselineEmission = new Color(1.10f, 0.96f, 0.62f, 1.0f);
        [SerializeField, Range(0f, 0.4f)] private float fluorescentBlackoutEmissionScale = 0.02f;

        public float SubtleDreadMin => subtleDreadMin;
        public float ElevatedDreadMin => elevatedDreadMin;
        public float HighDreadMin => highDreadMin;
        public float CriticalDreadMin => criticalDreadMin;
        public float DreadBlendSpeed => dreadBlendSpeed;

        public float CalmIntensityScale => calmIntensityScale;
        public float SubtleIntensityScale => subtleIntensityScale;
        public float ElevatedIntensityScale => elevatedIntensityScale;
        public float HighIntensityScale => highIntensityScale;
        public float CriticalIntensityScale => criticalIntensityScale;

        public Color WarmBaselineTint => warmBaselineTint;
        public Color SicklyDreadTint => sicklyDreadTint;
        public Color LoweredColdTint => loweredColdTint;
        public float CalmAmbientScale => calmAmbientScale;
        public float CriticalAmbientScale => criticalAmbientScale;
        public float CalmFogDensity => calmFogDensity;
        public float HighDreadFogDensity => highDreadFogDensity;

        public float LobbyBaselineScale => lobbyBaselineScale;
        public float ElevatorLobbyBaselineScale => elevatorLobbyBaselineScale;
        public float CorridorBaselineScale => corridorBaselineScale;
        public float RoomsBaselineScale => roomsBaselineScale;
        public float StairwellBaselineScale => stairwellBaselineScale;
        public float AtticBaselineScale => atticBaselineScale;

        public float MinGlobalFlickerCooldownSeconds => minGlobalFlickerCooldownSeconds;
        public float PerLightFlickerCooldownSeconds => perLightFlickerCooldownSeconds;
        public float AmbientInstabilityMinInterval => ambientInstabilityMinInterval;
        public float AmbientInstabilityMaxInterval => ambientInstabilityMaxInterval;
        public float AmbientInstabilityMinDread => ambientInstabilityMinDread;

        public float SubtleInstabilityDuration => subtleInstabilityDuration;
        public float SubtleInstabilityMinLevel => subtleInstabilityMinLevel;
        public float ShortIrregularDuration => shortIrregularDuration;
        public float ShortIrregularMinLevel => shortIrregularMinLevel;
        public float GradualDimmingDuration => gradualDimmingDuration;
        public float GradualDimmingMinLevel => gradualDimmingMinLevel;
        public float SuddenBlackoutHoldDuration => suddenBlackoutHoldDuration;
        public float SlowRecoveryDuration => slowRecoveryDuration;
        public float FlickerStepMinSeconds => flickerStepMinSeconds;
        public float FlickerStepMaxSeconds => flickerStepMaxSeconds;

        public float LocalizedDarknessDefaultRadius => localizedDarknessDefaultRadius;
        public float LocalizedDarknessDefaultDuration => localizedDarknessDefaultDuration;
        public float LocalizedDarknessIntensityFloor => localizedDarknessIntensityFloor;
        public float BlackoutCooldownSeconds => blackoutCooldownSeconds;
        public float BlackoutDefaultDuration => blackoutDefaultDuration;
        public float BlackoutRecoverySeconds => blackoutRecoverySeconds;
        public float BlackoutPlayerFillScale => blackoutPlayerFillScale;
        public float BlackoutPostExposureDrop => blackoutPostExposureDrop;
        public float BlackoutFogDensity => blackoutFogDensity;

        public float ObserverLightDimRadius => observerLightDimRadius;
        public float WatchingCorridorDimMultiplier => watchingCorridorDimMultiplier;
        public float LoweredCorridorDimMultiplier => loweredCorridorDimMultiplier;
        public float VanishPulseDropMultiplier => vanishPulseDropMultiplier;
        public float VanishPulseDurationSeconds => vanishPulseDurationSeconds;
        public float ObserverChaseFlickerInterval => observerChaseFlickerInterval;
        public float ObserverVanishCooldownSeconds => observerVanishCooldownSeconds;

        public Color FluorescentBaselineEmission => fluorescentBaselineEmission;
        public float FluorescentBlackoutEmissionScale => fluorescentBlackoutEmissionScale;

        public DreadTier EvaluateDreadTier(float normalizedDread)
        {
            if (normalizedDread >= criticalDreadMin) return DreadTier.Critical;
            if (normalizedDread >= highDreadMin) return DreadTier.High;
            if (normalizedDread >= elevatedDreadMin) return DreadTier.Elevated;
            if (normalizedDread >= subtleDreadMin) return DreadTier.Subtle;
            return DreadTier.Calm;
        }

        public float GetIntensityScaleForTier(DreadTier tier)
        {
            return tier switch
            {
                DreadTier.Subtle => subtleIntensityScale,
                DreadTier.Elevated => elevatedIntensityScale,
                DreadTier.High => highIntensityScale,
                DreadTier.Critical => criticalIntensityScale,
                _ => calmIntensityScale
            };
        }

        public float GetZoneBaselineScale(HotelLightingZone zone)
        {
            return zone switch
            {
                HotelLightingZone.Lobby => lobbyBaselineScale,
                HotelLightingZone.ElevatorLobby => elevatorLobbyBaselineScale,
                HotelLightingZone.Corridor => corridorBaselineScale,
                HotelLightingZone.Rooms => roomsBaselineScale,
                HotelLightingZone.Stairwell => stairwellBaselineScale,
                HotelLightingZone.Attic => atticBaselineScale,
                _ => 1.0f
            };
        }
    }
}
