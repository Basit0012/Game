using System.Collections.Generic;
using System.IO;
using EndlessHallway.Cinematics;
using EndlessHallway.Lighting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Cue = EndlessHallway.Cinematics.OpeningCinematicProfile.Cue;
using CueKind = EndlessHallway.Cinematics.OpeningCinematicProfile.CueKind;
using Shot = EndlessHallway.Cinematics.OpeningCinematicProfile.Shot;

namespace EndlessHallway.EditorTools
{
    /// <summary>
    /// Authors Resources/Story/OpeningCinematic.asset: the shot list of the opening cinematic,
    /// timed to the real length of each Gemini voiceover line, plus the rain material.
    /// Rerun after regenerating the voiceover so shots stretch to fit the new lines.
    /// </summary>
    public static class OpeningCinematicBuilder
    {
        public const string AssetPath = "Assets/_Project/Resources/Story/OpeningCinematic.asset";
        public const string VoiceRoot = "Assets/Audio/Intro/Voiceover/";
        const string H = "Assets/HorrorAssets/Audio/";
        const string Lullaby = "Assets/_Project/Art/DownloadedAssets/08_Audio/Ambience/OGA_Ghostly_Humming/ghostly_humming.ogg";
        const string MaterialPath = "Assets/_Project/Art/Cinematics/Opening/Materials/MAT_Intro_Rain.mat";
        const string RainTexturePath = "Assets/_Project/Art/Cinematics/Opening/Materials/TEX_Intro_RainStreak.png";

        // Lobby start eye point, for aiming the hand-off shot.
        static readonly Vector3 PlayerEye = new Vector3(0f, 1.67f, -11.5f);

        [MenuItem("Endless Hallway/Cinematics/Rebuild Opening Cinematic")]
        public static void Rebuild()
        {
            OpeningCinematicProfile profile = AssetDatabase.LoadAssetAtPath<OpeningCinematicProfile>(AssetPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<OpeningCinematicProfile>();
                AssetDatabase.CreateAsset(profile, AssetPath);
            }

            profile.title = "THE ENDLESS HALLWAY";
            profile.letterbox = 0.11f;
            profile.openingBlackSeconds = 0.5f;
            profile.handoffAudioFadeSeconds = 4f;
            profile.voiceDuckDb = 8f;
            profile.voiceVolume = 1f;
            profile.rainMaterial = EnsureRainMaterial();
            profile.shots = BuildShots().ToArray();
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            WireDirector(profile);
            Debug.Log($"[Intro] Opening cinematic rebuilt: {profile.shots.Length} shots, {profile.TotalSeconds:F1} s, {profile.VoiceClips().FindAll(c => c != null).Count} voice lines.");
        }

        static List<Shot> BuildShots()
        {
            var shots = new List<Shot>();

            // 1. Marrow Point in the rain. Starts on the main menu's view of the facade and pushes in.
            {
                AudioClip vo = Voice("VO_01_Rain", 7.5f, out float len);
                float voAt = 2.4f;
                var s = NewShot("Exterior: Marrow Point in the rain", Mathf.Max(12f, voAt + len + 2.2f),
                    new Vector3(3.6f, 2.2f, -166.8f), new Vector3(-0.6f, 5.0f, -147.4f),
                    new Vector3(2.0f, 1.9f, -161.0f), new Vector3(-0.4f, 4.6f, -150.5f), 46f, 40f);
                s.exterior = true; s.rain = true; s.fogDensity = 0.014f; s.fadeInSeconds = 1.4f; s.fadeOutSeconds = 0f; s.drift = 0.3f;
                s.cues = new[]
                {
                    LayerIn(0f, "Rain", Clip(H + "Ambient/Rain_CalmNight_Loop_01.wav"), 0.55f, 1.6f),
                    LayerIn(0f, "Wind", Clip(H + "Transitions/Transition_DeepWindHum_01.wav"), 0.22f, 3f),
                    Sound2D(0.6f, Clip(H + "Ambient/Thunder_Distant_01.wav"), 0.40f),
                    VoiceCue(voAt, vo),
                    new Cue { time = s.duration - 2.6f, kind = CueKind.Lightning },
                    Sound2D(s.duration - 2.0f, Clip(H + "Ambient/Thunder_Single_Mid_01.wav"), 0.42f),
                };
                shots.Add(s);
            }

            // 2. The marquee, then up the wet facade to the one lit window. No words: rain only.
            {
                var s = NewShot("Exterior: the lit window", 7f,
                    new Vector3(0.6f, 1.55f, -158.2f), new Vector3(-0.6f, 3.1f, -151f),
                    new Vector3(0.2f, 1.45f, -157.0f), new Vector3(-5.8f, 11.6f, -150.4f), 44f, 34f);
                s.exterior = true; s.rain = true; s.fogDensity = 0.014f; s.fadeInSeconds = 0f; s.fadeOutSeconds = 1.3f; s.drift = 0.25f;
                s.cues = new[]
                {
                    Sound2D(5.3f, Clip(H + "Doors/Door_Wood_SlowScaryOpen_01.wav"), 0.30f),
                };
                shots.Add(s);
            }

            // 3. Inside: the eleven pins on the lobby board.
            {
                AudioClip vo = Voice("VO_02_Pins", 9.4f, out float len);
                float voAt = 1.5f;
                var s = NewShot("Lobby: eleven pins", voAt + len + 1.6f,
                    new Vector3(-3.35f, 1.65f, -0.7f), new Vector3(-4.0f, 1.75f, 1.9f),
                    new Vector3(-3.9f, 1.74f, 0.65f), new Vector3(-4.15f, 1.76f, 1.9f), 50f, 36f);
                s.fadeInSeconds = 1.3f; s.fadeOutSeconds = 0.7f;
                s.cues = new[]
                {
                    LayerIn(0f, "Rain", Clip(H + "Ambient/Rain_CalmNight_Loop_01.wav"), 0.20f, 1.2f, muffled: true),
                    LayerOut(0f, "Wind", 2.5f),
                    LayerIn(0.2f, "RoomTone", Clip(H + "Ambient/RoomTone_Dark_Loop_01.wav"), 0.32f, 2f),
                    LayerIn(0.6f, "Music", Clip(H + "Music/Music_HauntedSlowOrchestra_01.wav"), 0.26f, 5f),
                    VoiceCue(voAt, vo),
                    Flicker(3.2f, HotelLightingZone.ElevatorLobby, FlickerProfile.SubtleInstability, 2.2f),
                    Sound3D(voAt + len * 0.55f, Clip(H + "Building/Floor_Wood_Creak_01.wav"), new Vector3(1.8f, 0.2f, -3.5f), 0.45f),
                };
                shots.Add(s);
            }

            // 4. The grandfather clock.
            {
                AudioClip vo = Voice("VO_03_Clocks", 7.4f, out float len);
                float voAt = 0.9f;
                var s = NewShot("Lobby: the clocks", voAt + len + 1.3f,
                    new Vector3(-3.7f, 1.35f, -12.3f), new Vector3(-5.75f, 1.55f, -13.4f),
                    new Vector3(-4.3f, 1.5f, -12.85f), new Vector3(-5.75f, 1.75f, -13.4f), 48f, 38f);
                s.fadeInSeconds = 0.6f; s.fadeOutSeconds = 0.6f;
                s.cues = new[]
                {
                    LayerIn(0f, "Clock", Clip(H + "Building/Clock_Pendulum_Old_Loop_01.wav"), 0.75f, 0.8f, spatial: true, position: new Vector3(-5.6f, 1.5f, -13.4f)),
                    VoiceCue(voAt, vo),
                    LayerOut(s.duration - 0.6f, "Clock", 2.2f),
                };
                shots.Add(s);
            }

            // 5. The reception telephone, close.
            {
                AudioClip vo = Voice("VO_04_Return", 10.6f, out float len);
                float voAt = 1.0f;
                var s = NewShot("Lobby: the reception telephone", voAt + len + 1.5f,
                    new Vector3(2.9f, 1.3f, -10.7f), new Vector3(4.1f, 0.88f, -9.3f),
                    new Vector3(3.55f, 1.06f, -9.95f), new Vector3(4.12f, 0.86f, -9.3f), 40f, 30f);
                s.fadeInSeconds = 0.6f; s.fadeOutSeconds = 0.8f;
                s.cues = new[]
                {
                    VoiceCue(voAt, vo),
                    Sound3D(voAt + len * 0.6f, Clip(H + "Building/Electric_Static_Crackle_01.wav"), new Vector3(4.1f, 0.9f, -9.3f), 0.22f),
                    Flicker(voAt + len * 0.62f, HotelLightingZone.Lobby, FlickerProfile.SubtleInstability, 1.6f),
                };
                shots.Add(s);
            }

            // 6. Down the corridor: humming somewhere in the walls, then the rules of the hallway.
            {
                AudioClip vo5 = Voice("VO_05_Humming", 6.0f, out float len5);
                AudioClip vo6 = Voice("VO_06_Hallway", 8.4f, out float len6);
                float at5 = 1.3f;
                float at6 = at5 + len5 + 1.0f;
                var s = NewShot("Corridor: humming in the walls", at6 + len6 + 1.4f,
                    new Vector3(0.25f, 1.6f, -1.6f), new Vector3(0f, 1.5f, 30f),
                    new Vector3(0.0f, 1.58f, 3.6f), new Vector3(0f, 1.5f, 30f), 52f, 44f);
                s.fadeInSeconds = 0.8f; s.fadeOutSeconds = 0.7f; s.drift = 0.4f;
                s.cues = new[]
                {
                    LayerOut(0f, "Music", 3.5f),
                    LayerIn(0.8f, "Lullaby", Clip(Lullaby), 0.20f, 3f, spatial: true, position: new Vector3(-2.4f, 1.5f, 13f)),
                    VoiceCue(at5, vo5),
                    Flicker(at5 + len5 * 0.5f, HotelLightingZone.Corridor, FlickerProfile.SubtleInstability, 2.6f),
                    Sound3D(at5 + len5 * 0.5f, Clip(H + "Building/Electric_Buzz_Glitch_01.wav"), new Vector3(-1.9f, 2.3f, 8f), 0.30f),
                    VoiceCue(at6, vo6),
                    LayerOut(at6 + len6 - 1f, "Lullaby", 2.5f),
                };
                shots.Add(s);
            }

            // 7. The two ways out of the lobby: back down the corridor, or on in the elevator.
            {
                AudioClip vo = Voice("VO_07_Rule", 7.5f, out float len);
                float voAt = 0.8f;
                var s = NewShot("Lobby: go back, or go on", voAt + len + 1.4f,
                    new Vector3(1.2f, 1.6f, -4.6f), new Vector3(0f, 1.5f, 2.5f),
                    new Vector3(0.6f, 1.6f, -4.1f), new Vector3(-6f, 1.4f, -1f), 50f, 44f);
                s.fadeInSeconds = 0.6f; s.fadeOutSeconds = 0.5f; s.drift = 0.25f;
                s.cues = new[]
                {
                    VoiceCue(voAt, vo),
                };
                shots.Add(s);
            }

            // 8. The Observer: far down the corridor, never close, gone when the lights come back.
            {
                AudioClip vo = Voice("VO_08_Follower", 9.5f, out float len);
                float voAt = 0.9f;
                float vanishAt = voAt + len - 0.9f;
                var obs = new Vector3(0.9f, 0f, 24.5f);
                var s = NewShot("Corridor: something that walks like you", vanishAt + 2.6f,
                    new Vector3(0.35f, 1.55f, 5.0f), new Vector3(0.5f, 1.4f, 24f),
                    new Vector3(0.2f, 1.55f, 7.2f), new Vector3(0.7f, 1.35f, 24f), 40f, 31f);
                s.fadeInSeconds = 0.7f; s.fadeOutSeconds = 1.0f; s.drift = 0.45f;
                s.cues = new[]
                {
                    LayerIn(0f, "Drone", Clip(H + "Supernatural/Drone_Terror_Loop_01.wav"), 0.20f, 2.5f),
                    new Cue { time = 1.2f, kind = CueKind.ObserverAppear, position = obs, lookAt = new Vector3(0.2f, 0f, 5f) },
                    VoiceCue(voAt, vo),
                    Sound3D(3.0f, Clip(H + "Observer/Observer_Breath_Heavy_01.wav"), obs + Vector3.up * 1.6f, 0.35f),
                    Flicker(vanishAt - 1.3f, HotelLightingZone.Corridor, FlickerProfile.ShortIrregular, 1.4f),
                    new Cue { time = vanishAt - 0.25f, kind = CueKind.LocalDarkness, position = obs + Vector3.up * 1.5f, duration = 1.1f },
                    Sound2D(vanishAt - 0.2f, Clip(H + "Observer/Observer_MetallicSweep_01.wav"), 0.22f),
                    new Cue { time = vanishAt, kind = CueKind.ObserverVanish },
                    LayerOut(vanishAt + 0.4f, "Drone", 2.2f),
                };
                shots.Add(s);
            }

            // 9. Title on black. A single soft knock.
            {
                var s = NewShot("Title", 5f,
                    new Vector3(1.1f, 2.15f, -14.6f), PlayerEye + new Vector3(0f, 0f, 8f),
                    new Vector3(1.1f, 2.15f, -14.6f), PlayerEye + new Vector3(0f, 0f, 8f), 54f, 54f);
                s.fadeInSeconds = 0f; s.fadeOutSeconds = 0f; s.drift = 0f; s.holdBlack = true;
                s.cues = new[]
                {
                    new Cue { time = 0.3f, kind = CueKind.Title, duration = 4.4f },
                    Sound2D(0.5f, Clip(H + "Building/Wall_Knock_SubBass_01.wav"), 0.30f),
                };
                shots.Add(s);
            }

            // 10. Hand-off: over Daniel's shoulder, settling into his own eyes at the lobby start.
            {
                AudioClip vo = Voice("VO_09_Welcome", 2.8f, out float len);
                float duration = 10f;
                float voAt = duration - len - 2.2f;
                var s = NewShot("Hand-off: the lobby start", duration,
                    new Vector3(1.1f, 2.15f, -14.6f), PlayerEye + new Vector3(0f, 0f, 8f),
                    Vector3.zero, Vector3.zero, 54f, 62f);
                s.endOnPlayerCamera = true;
                s.fadeInSeconds = 1.6f; s.fadeOutSeconds = 0f; s.drift = 0.25f;
                s.cues = new[]
                {
                    LayerIn(0f, "Rain", Clip(H + "Ambient/Rain_CalmNight_Loop_01.wav"), 0.14f, 2f, muffled: true),
                    LayerIn(0f, "RoomTone", Clip(H + "Ambient/RoomTone_Dark_Loop_01.wav"), 0.26f, 2f),
                    Sound3D(2.2f, Clip(H + "Building/Floor_Wood_Creak_01.wav"), new Vector3(0.4f, 0.1f, -13.2f), 0.22f),
                    VoiceCue(voAt, vo),
                };
                shots.Add(s);
            }

            return shots;
        }

        // ---------- helpers ----------

        static Shot NewShot(string name, float duration, Vector3 startPos, Vector3 startLook, Vector3 endPos, Vector3 endLook, float startFov, float endFov)
        {
            return new Shot
            {
                name = name,
                duration = duration,
                startPosition = startPos,
                startLookAt = startLook,
                endPosition = endPos,
                endLookAt = endLook,
                startFov = startFov,
                endFov = endFov,
            };
        }

        static AudioClip Voice(string id, float estimate, out float length)
        {
            AudioClip clip = Clip(VoiceRoot + id + ".wav", warnIfMissing: true);
            length = clip != null ? clip.length : estimate;
            return clip;
        }

        static AudioClip Clip(string path, bool warnIfMissing = true)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null && warnIfMissing) Debug.LogWarning("[Intro] Missing clip: " + path);
            return clip;
        }

        static Cue VoiceCue(float time, AudioClip clip) => new Cue { time = time, kind = CueKind.Voice, clip = clip, volume = 1f };

        static Cue Sound2D(float time, AudioClip clip, float volume) => new Cue { time = time, kind = CueKind.Sound2D, clip = clip, volume = volume };

        static Cue Sound3D(float time, AudioClip clip, Vector3 position, float volume) => new Cue { time = time, kind = CueKind.Sound3D, clip = clip, position = position, volume = volume };

        static Cue LayerIn(float time, string layer, AudioClip clip, float volume, float fade, bool spatial = false, bool muffled = false, Vector3 position = default)
        {
            return new Cue { time = time, kind = CueKind.LayerIn, layer = layer, clip = clip, volume = volume, duration = fade, spatial = spatial, muffled = muffled, position = position };
        }

        static Cue LayerOut(float time, string layer, float fade) => new Cue { time = time, kind = CueKind.LayerOut, layer = layer, duration = fade };

        static Cue Flicker(float time, HotelLightingZone zone, FlickerProfile profile, float duration)
        {
            return new Cue { time = time, kind = CueKind.Flicker, zone = zone, flicker = profile, duration = duration };
        }

        static Material EnsureRainMaterial()
        {
            if (!File.Exists(RainTexturePath))
            {
                // A soft vertical streak: bright core, fading edges and ends.
                const int w = 8, h = 64;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                for (int y = 0; y < h; y++)
                {
                    float v = Mathf.Sin(Mathf.PI * y / (h - 1f));
                    for (int x = 0; x < w; x++)
                    {
                        float u = 1f - Mathf.Abs((x + 0.5f) / w * 2f - 1f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(u * u * v)));
                    }
                }

                File.WriteAllBytes(RainTexturePath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(RainTexturePath);
                var ti = (TextureImporter)AssetImporter.GetAtPath(RainTexturePath);
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                mat = new Material(shader) { name = "MAT_Intro_Rain" };
                AssetDatabase.CreateAsset(mat, MaterialPath);
            }

            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(RainTexturePath));
            mat.SetColor("_BaseColor", new Color(0.75f, 0.80f, 0.88f, 0.55f));
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void WireDirector(OpeningCinematicProfile profile)
        {
            CinematicIntroDirector director = Object.FindFirstObjectByType<CinematicIntroDirector>(FindObjectsInactive.Include);
            if (director == null) return;
            var so = new SerializedObject(director);
            SerializedProperty p = so.FindProperty("profile");
            if (p != null && p.objectReferenceValue != profile)
            {
                p.objectReferenceValue = profile;
                so.ApplyModifiedProperties();
                EditorSceneManager.MarkSceneDirty(director.gameObject.scene);
            }
        }
    }
}
