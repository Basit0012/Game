using EndlessHallway.Horror;
using EndlessHallway.Settings;
using UnityEngine;

namespace EndlessHallway.Interaction
{
    /// <summary>
    /// The emergency telephone in the lift cabin. Clicking it (or pressing Interact) plays the voice
    /// on the line from the start (every click restarts it), from the handset itself, on the Voice bus.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class LiftTelephone : MonoBehaviour, IClickInteractable
    {
        public const string ClipResourcePath = "Audio/Lift_Telephone_Voice";

        [SerializeField] private AudioClip voiceClip;
        [SerializeField, Range(0f, 1f)] private float volume = 0.9f;
        [SerializeField] private string prompt = "Pick up the telephone";
        [SerializeField] private float ambienceDuckDb = -6f;

        private AudioSource _source;

        public AudioSource Source => _source;
        public AudioClip VoiceClip => voiceClip;
        public bool IsPlaying => _source != null && _source.isPlaying;
        public int TimesAnswered { get; private set; }

        public string PromptText => prompt;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = false;
            _source.spatialBlend = 0.85f;
            _source.rolloffMode = AudioRolloffMode.Linear;
            _source.minDistance = 0.6f;
            _source.maxDistance = 9f;
            _source.dopplerLevel = 0f;
            if (voiceClip == null) voiceClip = Resources.Load<AudioClip>(ClipResourcePath);
        }

        private void Start()
        {
            SettingsManager settings = SettingsManager.Instance;
            if (settings != null && settings.VoiceGroup != null) _source.outputAudioMixerGroup = settings.VoiceGroup;
        }

        /// <summary>Every press plays the call from the beginning.</summary>
        public void Interact()
        {
            if (_source == null || voiceClip == null) return;

            _source.Stop();
            _source.clip = voiceClip;
            _source.volume = volume;
            _source.time = 0f;
            _source.Play();
            TimesAnswered++;

            HorrorAudioController horror = FindFirstObjectByType<HorrorAudioController>();
            if (horror != null) horror.DuckAmbienceBed(ambienceDuckDb, voiceClip.length, 1.2f);
        }
    }
}
