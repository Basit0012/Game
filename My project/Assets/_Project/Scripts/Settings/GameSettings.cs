using System;
using UnityEngine;

namespace EndlessHallway.Settings
{
    /// <summary>
    /// Player preferences, stored separately from the run checkpoint so a New Game never resets
    /// them. Volumes are linear 0..1. Display values of -1 / 0 mean "leave the current mode".
    /// </summary>
    [Serializable]
    public sealed class GameSettings
    {
        public const float MinSensitivity = 0.25f;
        public const float MaxSensitivity = 3f;

        public int version = 1;

        public float masterVolume = 0.9f;
        public float ambienceVolume = 0.85f;
        public float effectsVolume = 0.9f;
        public float voiceVolume = 1f;

        /// <summary>Multiplier on the controller's authored look speed.</summary>
        public float mouseSensitivity = 1f;
        public bool invertY;
        public bool headBob = true;

        /// <summary>UnityEngine.FullScreenMode as int, or -1 to keep the current mode.</summary>
        public int fullScreenMode = -1;
        public int resolutionWidth;
        public int resolutionHeight;

        public bool subtitles = true;

        public GameSettings Clone()
        {
            return (GameSettings)MemberwiseClone();
        }

        public void Sanitize()
        {
            masterVolume = Clamp01(masterVolume);
            ambienceVolume = Clamp01(ambienceVolume);
            effectsVolume = Clamp01(effectsVolume);
            voiceVolume = Clamp01(voiceVolume);
            mouseSensitivity = float.IsNaN(mouseSensitivity) ? 1f : Mathf.Clamp(mouseSensitivity, MinSensitivity, MaxSensitivity);
            if (fullScreenMode < -1 || fullScreenMode > (int)FullScreenMode.Windowed) fullScreenMode = -1;
            if (resolutionWidth < 0 || resolutionHeight < 0) resolutionWidth = resolutionHeight = 0;
        }

        private static float Clamp01(float value)
        {
            return float.IsNaN(value) ? 1f : Mathf.Clamp01(value);
        }
    }
}
