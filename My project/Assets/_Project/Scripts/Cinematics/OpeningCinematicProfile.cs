using System;
using EndlessHallway.Lighting;
using UnityEngine;

namespace EndlessHallway.Cinematics
{
    /// <summary>
    /// Data for the directed opening cinematic: camera shots, timed cues (voiceover, sound,
    /// lights, Observer glimpses) and the looping sound layers under them.
    /// Lives at Resources/Story/OpeningCinematic.asset. Rebuild the default with
    /// Tools > The Endless Hallway > Rebuild Opening Cinematic.
    /// </summary>
    [CreateAssetMenu(menuName = "The Endless Hallway/Opening Cinematic", fileName = "OpeningCinematic")]
    public sealed class OpeningCinematicProfile : ScriptableObject
    {
        public const string ResourcePath = "Story/OpeningCinematic";

        public enum CueKind
        {
            /// <summary>One narrator line on the Voice group. Ducks the other layers while it plays.</summary>
            Voice = 0,
            /// <summary>A one-shot sound, head-locked.</summary>
            Sound2D = 1,
            /// <summary>A one-shot sound at <see cref="Cue.position"/>.</summary>
            Sound3D = 2,
            /// <summary>Start (or retarget) a named looping layer.</summary>
            LayerIn = 3,
            /// <summary>Fade a named looping layer out.</summary>
            LayerOut = 4,
            /// <summary>Flicker every light in <see cref="Cue.zone"/>.</summary>
            Flicker = 5,
            /// <summary>Lightning: flash the exterior key light.</summary>
            Lightning = 6,
            /// <summary>Show the Observer at <see cref="Cue.position"/>, facing <see cref="Cue.lookAt"/>.</summary>
            ObserverAppear = 7,
            /// <summary>The Observer breaks and is gone.</summary>
            ObserverVanish = 8,
            /// <summary>Show the title card for <see cref="Cue.duration"/> seconds.</summary>
            Title = 9,
            /// <summary>Darken the lights around <see cref="Cue.position"/> for <see cref="Cue.duration"/>.</summary>
            LocalDarkness = 10
        }

        [Serializable]
        public sealed class Cue
        {
            [Min(0f)] public float time;
            public CueKind kind;
            public AudioClip clip;
            [Tooltip("Layer name for LayerIn / LayerOut.")]
            public string layer;
            public Vector3 position;
            public Vector3 lookAt;
            [Range(0f, 1f)] public float volume = 1f;
            [Range(0.3f, 2f)] public float pitch = 1f;
            [Tooltip("Fade seconds for layers, effect length for lights, hold for the title.")]
            [Min(0f)] public float duration = 1f;
            [Tooltip("Layers: 3D at position instead of head-locked.")]
            public bool spatial;
            [Tooltip("Layers: muffled through a low-pass filter (heard from indoors).")]
            public bool muffled;
            public HotelLightingZone zone = HotelLightingZone.Lobby;
            public FlickerProfile flicker = FlickerProfile.SubtleInstability;
        }

        [Serializable]
        public sealed class Shot
        {
            public string name;
            [Min(0.5f)] public float duration = 6f;
            public Vector3 startPosition;
            public Vector3 startLookAt;
            public Vector3 endPosition;
            public Vector3 endLookAt;
            [Range(10f, 90f)] public float startFov = 50f;
            [Range(10f, 90f)] public float endFov = 46f;
            [Tooltip("The shot ends exactly on the player's camera at the lobby start (the hand-off).")]
            public bool endOnPlayerCamera;
            [Tooltip("Keep the screen fully black for the whole shot (title cards).")]
            public bool holdBlack;
            [Tooltip("Show the Marrow Point exterior stage for this shot.")]
            public bool exterior;
            [Tooltip("Show the rain curtain around the camera.")]
            public bool rain;
            [Tooltip("Fog density for this shot; negative keeps the gameplay fog.")]
            public float fogDensity = -1f;
            [Min(0f)] public float fadeInSeconds = 0.6f;
            [Min(0f)] public float fadeOutSeconds = 0.6f;
            [Tooltip("Slow hand-held drift, in degrees.")]
            [Range(0f, 2f)] public float drift = 0.35f;
            public Cue[] cues = Array.Empty<Cue>();
        }

        [Header("Shots")]
        public Shot[] shots = Array.Empty<Shot>();

        [Header("Presentation")]
        public string title = "THE ENDLESS HALLWAY";
        [Range(0f, 0.2f)] public float letterbox = 0.11f;
        [Min(0f)] public float openingBlackSeconds = 0.8f;
        [Tooltip("How long the intro's own sound layers take to fade after the hand-off.")]
        [Min(0f)] public float handoffAudioFadeSeconds = 4f;

        [Header("Mix")]
        [Tooltip("How far the music and beds drop while the narrator speaks.")]
        [Range(0f, 24f)] public float voiceDuckDb = 8f;
        [Range(0f, 1f)] public float voiceVolume = 1f;

        [Header("Rain")]
        public Material rainMaterial;

        public static OpeningCinematicProfile LoadDefault()
        {
            return Resources.Load<OpeningCinematicProfile>(ResourcePath);
        }

        public float TotalSeconds
        {
            get
            {
                float t = openingBlackSeconds;
                if (shots == null) return t;
                for (int i = 0; i < shots.Length; i++)
                {
                    if (shots[i] != null) t += shots[i].duration;
                }

                return t;
            }
        }

        /// <summary>Every voice clip the cinematic plays, in order.</summary>
        public System.Collections.Generic.List<AudioClip> VoiceClips()
        {
            var list = new System.Collections.Generic.List<AudioClip>();
            if (shots == null) return list;
            foreach (Shot shot in shots)
            {
                if (shot?.cues == null) continue;
                foreach (Cue cue in shot.cues)
                {
                    if (cue != null && cue.kind == CueKind.Voice) list.Add(cue.clip);
                }
            }

            return list;
        }
    }
}
