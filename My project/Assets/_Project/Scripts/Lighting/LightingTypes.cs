using System;
using UnityEngine;

namespace EndlessHallway.Lighting
{
    /// <summary>
    /// Logical hotel areas used for zone-specific baseline lighting, localized darkness, and flicker targeting.
    /// </summary>
    public enum HotelLightingZone
    {
        Unknown = 0,
        Lobby = 1,
        ElevatorLobby = 2,
        Corridor = 3,
        Rooms = 4,
        Stairwell = 5,
        Attic = 6,
        Player = 7
    }

    /// <summary>
    /// Five distinct non-repeating electrical instability and failure behaviors for hotel light sources.
    /// </summary>
    public enum FlickerProfile
    {
        SubtleInstability = 0,
        ShortIrregular = 1,
        GradualDimming = 2,
        SuddenBlackout = 3,
        SlowRecovery = 4
    }

    /// <summary>
    /// Normalized TensionDirector dread bands controlling hotel lighting atmosphere and camera unease.
    /// </summary>
    public enum DreadTier
    {
        Calm = 0,       // 0 - 20
        Subtle = 1,     // 20 - 40
        Elevated = 2,   // 40 - 65
        High = 3,       // 65 - 85
        Critical = 4    // 85 - 100
    }

    /// <summary>
    /// Runtime descriptor passed into LightingController or queued from custom events/tests.
    /// </summary>
    [Serializable]
    public struct LightingEvent
    {
        public string EventName;
        public FlickerProfile Profile;
        public HotelLightingZone TargetZone;
        public Vector3 WorldPosition;
        public float RadiusMeters;
        public float DurationSeconds;
        public float TargetIntensityMultiplier;
        public bool IsBlackout;
        public bool AffectPlayerFillLight;

        public static LightingEvent CreateFlicker(
            FlickerProfile profile,
            HotelLightingZone zone,
            Vector3 worldPos,
            float radius,
            float duration,
            float intensityMultiplier = 0.25f)
        {
            return new LightingEvent
            {
                EventName = $"Flicker_{profile}",
                Profile = profile,
                TargetZone = zone,
                WorldPosition = worldPos,
                RadiusMeters = radius,
                DurationSeconds = duration,
                TargetIntensityMultiplier = Mathf.Clamp01(intensityMultiplier),
                IsBlackout = profile == FlickerProfile.SuddenBlackout,
                AffectPlayerFillLight = false
            };
        }

        public static LightingEvent CreateBlackout(float duration, bool affectPlayerFillLight = true)
        {
            return new LightingEvent
            {
                EventName = "Blackout",
                Profile = FlickerProfile.SuddenBlackout,
                TargetZone = HotelLightingZone.Unknown,
                WorldPosition = Vector3.zero,
                RadiusMeters = 0f,
                DurationSeconds = duration,
                TargetIntensityMultiplier = 0f,
                IsBlackout = true,
                AffectPlayerFillLight = affectPlayerFillLight
            };
        }
    }
}
