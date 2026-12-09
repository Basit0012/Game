using UnityEngine;

namespace EndlessHallway.Horror
{
    /// <summary>Mixer destination for a horror sound. Names match groups in EndlessHallwayMixer.</summary>
    public enum HorrorMixerRoute
    {
        Effects = 0,
        Horror = 1,
        Ambience = 2,
        AmbienceBed = 3,
        Voice = 4
    }

    /// <summary>
    /// One playable horror sound: clip variations plus how to play them (2D/3D, distances, volume,
    /// pitch, cooldown). HorrorAudioController plays these from a pooled set of sources.
    /// </summary>
    [CreateAssetMenu(fileName = "AUD_NewEvent", menuName = "The Endless Hallway/Horror/Audio Event", order = 10)]
    public sealed class AudioEventDefinition : ScriptableObject
    {
        [SerializeField] private string eventId = "";
        [SerializeField] private AudioClip[] clips = new AudioClip[0];
        [SerializeField] private HorrorMixerRoute route = HorrorMixerRoute.Horror;

        [Header("Space")]
        [Tooltip("0 = 2D (head-locked), 1 = fully 3D.")]
        [SerializeField, Range(0f, 1f)] private float spatialBlend = 1f;
        [SerializeField, Min(0.01f)] private float minDistance = 1.5f;
        [SerializeField, Min(0.1f)] private float maxDistance = 25f;
        [SerializeField] private AudioRolloffMode rolloff = AudioRolloffMode.Logarithmic;
        [SerializeField, Range(0f, 5f)] private float dopplerLevel = 0f;
        [SerializeField, Range(0f, 360f)] private float spread = 0f;

        [Header("Level")]
        [SerializeField] private Vector2 volumeRange = new Vector2(0.8f, 1f);
        [SerializeField] private Vector2 pitchRange = new Vector2(0.97f, 1.03f);
        [SerializeField] private bool loop = false;
        [SerializeField, Min(0f)] private float fadeInSeconds = 0f;

        [Header("Pacing")]
        [SerializeField, Min(0f)] private float cooldownSeconds = 0f;
        [Tooltip("Lower plays over higher when the pool is full (Unity AudioSource priority).")]
        [SerializeField, Range(0, 256)] private int priority = 64;

        public string EventId => string.IsNullOrWhiteSpace(eventId) ? name : eventId;
        public AudioClip[] Clips => clips ?? new AudioClip[0];
        public HorrorMixerRoute Route => route;
        public float SpatialBlend => spatialBlend;
        public bool Is3D => spatialBlend > 0.5f;
        public float MinDistance => minDistance;
        public float MaxDistance => Mathf.Max(minDistance + 0.1f, maxDistance);
        public AudioRolloffMode Rolloff => rolloff;
        public float DopplerLevel => dopplerLevel;
        public float Spread => spread;
        public Vector2 VolumeRange => volumeRange;
        public Vector2 PitchRange => pitchRange;
        public bool Loop => loop;
        public float FadeInSeconds => fadeInSeconds;
        public float CooldownSeconds => cooldownSeconds;
        public int Priority => priority;
        public bool HasClips
        {
            get
            {
                if (clips == null) return false;
                for (int i = 0; i < clips.Length; i++) if (clips[i] != null) return true;
                return false;
            }
        }

        /// <summary>Picks a clip, avoiding <paramref name="avoid"/> when there is a choice.</summary>
        public AudioClip PickClip(float random01, AudioClip avoid = null)
        {
            if (clips == null || clips.Length == 0) return null;
            int count = 0;
            for (int i = 0; i < clips.Length; i++) if (clips[i] != null && (clips[i] != avoid || clips.Length == 1)) count++;
            if (count == 0) return avoid;
            int pick = Mathf.Min(count - 1, Mathf.FloorToInt(Mathf.Clamp01(random01) * count));
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] == null || (clips[i] == avoid && clips.Length > 1)) continue;
                if (pick-- == 0) return clips[i];
            }
            return null;
        }

        /// <summary>Programmatic setup for editor tools and tests.</summary>
        public void Configure(
            string id,
            AudioClip[] clipSet,
            HorrorMixerRoute mixerRoute,
            float spatial,
            float minDist = 1.5f,
            float maxDist = 25f,
            float volumeMin = 0.8f,
            float volumeMax = 1f,
            float pitchMin = 0.97f,
            float pitchMax = 1.03f,
            bool looping = false,
            float cooldown = 0f,
            float fadeIn = 0f,
            AudioRolloffMode rolloffMode = AudioRolloffMode.Logarithmic)
        {
            eventId = id;
            clips = clipSet ?? new AudioClip[0];
            route = mixerRoute;
            spatialBlend = Mathf.Clamp01(spatial);
            minDistance = Mathf.Max(0.01f, minDist);
            maxDistance = Mathf.Max(minDistance + 0.1f, maxDist);
            volumeRange = new Vector2(Mathf.Clamp01(volumeMin), Mathf.Clamp01(Mathf.Max(volumeMin, volumeMax)));
            pitchRange = new Vector2(pitchMin, Mathf.Max(pitchMin, pitchMax));
            loop = looping;
            cooldownSeconds = Mathf.Max(0f, cooldown);
            fadeInSeconds = Mathf.Max(0f, fadeIn);
            rolloff = rolloffMode;
        }
    }
}
