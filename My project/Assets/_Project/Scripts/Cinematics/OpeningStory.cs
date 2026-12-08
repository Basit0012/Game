using System;
using UnityEngine;

namespace EndlessHallway.Cinematics
{
    /// <summary>
    /// Data for the story prologue shown when a New Game starts.
    /// Every page is one beat of narration on a dark screen, with an optional sound cue.
    /// Edit the asset at Assets/_Project/Resources/Story/OpeningStory.asset to change the story.
    /// </summary>
    [CreateAssetMenu(menuName = "The Endless Hallway/Opening Story", fileName = "OpeningStory")]
    public sealed class OpeningStory : ScriptableObject
    {
        public const string ResourcePath = "Story/OpeningStory";

        public enum Voice
        {
            Narrator = 0,
            Wife = 1,
            Caption = 2
        }

        [Serializable]
        public sealed class Page
        {
            [Tooltip("Optional small heading above the text, e.g. a place or a date.")]
            public string chapter;
            [TextArea(2, 6)] public string text;
            public Voice voice = Voice.Narrator;
            [Min(1f)] public float holdSeconds = 6f;

            [Header("Sound")]
            public AudioClip cue;
            [Range(0f, 1f)] public float cueVolume = 0.6f;
            [Range(0.3f, 1.5f)] public float cuePitch = 1f;
            [Tooltip("Start the looping lori (lullaby) when this page appears.")]
            public bool startLullaby;
            [Tooltip("Cut the lori with a tape-stop effect when this page appears.")]
            public bool stopLullaby;
        }

        [Header("Title Card")]
        public string title = "THE ENDLESS HALLWAY";
        public AudioClip titleCue;
        [Range(0f, 1f)] public float titleCueVolume = 0.55f;
        [Range(0.3f, 1.5f)] public float titleCuePitch = 0.8f;
        [Tooltip("The last sound before gameplay: a single knock.")]
        public AudioClip finalCue;
        [Range(0f, 1f)] public float finalCueVolume = 0.8f;

        [Header("Background Audio")]
        public AudioClip ambienceBed;
        [Range(0f, 1f)] public float ambienceVolume = 0.32f;
        public AudioClip lullaby;
        [Range(0f, 1f)] public float lullabyVolume = 0.45f;

        [Header("Pages")]
        public Page[] pages = Array.Empty<Page>();

        public static OpeningStory LoadDefault()
        {
            return Resources.Load<OpeningStory>(ResourcePath);
        }
    }
}
