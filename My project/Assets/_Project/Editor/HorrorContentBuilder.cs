using System.Collections.Generic;
using System.IO;
using EndlessHallway.Director;
using EndlessHallway.Horror;
using UnityEditor;
using UnityEngine;

namespace EndlessHallway.EditorTools
{
    /// <summary>
    /// Builds (or refreshes in place) the horror layer's data assets:
    /// - AudioEventDefinitions for the Mixkit library and the existing lori humming;
    /// - the horror-layer ScareEvents;
    /// - one ChapterHorrorProfile per chapter (loops 1-8 and the attic) under Resources.
    /// Re-running keeps asset GUIDs, so scene and test references stay valid.
    /// </summary>
    public static class HorrorContentBuilder
    {
        public const string AudioRoot = "Assets/HorrorAssets/Audio";
        public const string AudioEventsFolder = "Assets/HorrorAssets/Events/Audio";
        public const string ScareEventsFolder = "Assets/HorrorAssets/Events/Scares";
        public const string ProfilesFolder = "Assets/HorrorAssets/Resources/Horror/Chapters";
        public const string LoriHumPath = "Assets/_Project/Art/DownloadedAssets/08_Audio/Ambience/OGA_Ghostly_Humming/ghostly_humming.ogg";

        private static Dictionary<string, AudioClip> _clipsByName;
        private static readonly Dictionary<string, AudioEventDefinition> Audio = new Dictionary<string, AudioEventDefinition>();
        private static readonly Dictionary<string, ScareEvent> Scares = new Dictionary<string, ScareEvent>();

        [MenuItem("Endless Hallway/Horror/Build Horror Content")]
        public static void BuildAll()
        {
            EnsureFolder(AudioEventsFolder);
            EnsureFolder(ScareEventsFolder);
            EnsureFolder(ProfilesFolder);
            IndexClips();
            Audio.Clear();
            Scares.Clear();

            BuildAudioEvents();
            BuildScareEvents();
            BuildProfiles();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[HorrorContent] {Audio.Count} audio events, {Scares.Count} scare events, 9 chapter profiles ready.");
        }

        public static AudioEventDefinition GetAudio(string id) => Audio.TryGetValue(id, out AudioEventDefinition a) ? a : null;

        // ------------------------------------------------------------------ audio

        private static void BuildAudioEvents()
        {
            const HorrorMixerRoute H = HorrorMixerRoute.Horror;
            const HorrorMixerRoute A = HorrorMixerRoute.Ambience;
            const HorrorMixerRoute Bed = HorrorMixerRoute.AmbienceBed;

            // Doors and building (3D)
            A3("AUD_DoorCreakOpen", H, 1.5f, 22f, 0.75f, 0.95f, "Door_Wood_CreakOpen_01", "Door_Wood_SlowScaryOpen_01", "Door_Wood_WindCreak_01");
            A3("AUD_DoorCreakClose", H, 1.5f, 22f, 0.75f, 0.95f, "Door_Wood_CreakClose_01", "Door_Wood_CreakOpenClose_01");
            A3("AUD_DoorSlam", H, 2f, 35f, 0.9f, 1f, "Door_Wood_Slam_01", "Door_Wood_HardShut_01");
            A3("AUD_DoorLock", H, 1f, 14f, 0.7f, 0.9f, "Door_Lock_OldMechanism_01", "Door_Lock_KeyTurn_01");
            A3("AUD_DoorKnock", H, 1.5f, 28f, 0.7f, 0.95f, "Door_Knock_ThickWood_01");
            A3("AUD_FloorCreak", H, 1f, 18f, 0.6f, 0.85f, "Floor_Wood_Creak_01");
            A3("AUD_BuildingGroan", H, 3f, 40f, 0.55f, 0.75f, "Building_Wood_Groan_01");
            A3("AUD_FurnitureScrape", H, 1f, 16f, 0.65f, 0.85f, "Furniture_Wood_Scrape_01", "Furniture_Chair_Squeak_01");
            A3("AUD_WallKnock", H, 1.5f, 24f, 0.7f, 0.95f, "Wall_Wood_HardKnock_01", "Wall_Knock_SubBass_01");
            A3("AUD_ElectricBuzz", H, 1f, 12f, 0.5f, 0.7f, "Electric_Buzz_Glitch_01", "Electric_Glitch_Small_01", "Electric_Static_Crackle_01", "Electric_Buzz_02");
            Def("AUD_ElectricHumLoop", H, 1f, 0.8f, 8f, 0.25f, 0.35f, true, 0f, 1f, "Electric_LowHum_Loop_01");
            Def("AUD_ClockPendulumLoop", A, 1f, 0.8f, 9f, 0.35f, 0.45f, true, 0f, 0.5f, "Clock_Pendulum_Old_Loop_01");
            A3("AUD_ClockStrike", A, 3f, 45f, 0.55f, 0.7f, "Clock_Old_HourStrike_01");
            A3("AUD_DistantFootsteps", H, 2f, 30f, 0.45f, 0.65f, "Footsteps_Distant_Tunnel_Loop_01");
            A3("AUD_Whisper", HorrorMixerRoute.Voice, 0.8f, 9f, 0.45f, 0.6f, "Whisper_Voices_Murmur_01");
            A3("AUD_RadioBleed", H, 1f, 14f, 0.45f, 0.65f, "Radio_TerrorFrequency_01", "Radio_CreepyTransmission_01", "Radio_CreepyFrequency_01", "Radio_StaticCrackle_01");
            A3("AUD_GhostlyPass", H, 1f, 14f, 0.6f, 0.8f, "Whoosh_GhostlyPass_01");

            // Beds and weather (2D)
            Def("AUD_RainBed", Bed, 0f, 1f, 30f, 0.35f, 0.45f, true, 0f, 4f, "Rain_CalmNight_Loop_01", "Rain_Light_Loop_01");
            Def("AUD_Thunder", A, 0f, 1f, 30f, 0.45f, 0.7f, false, 0f, 0f, "Thunder_Single_Mid_01", "Thunder_Distant_01", "Thunder_DeepRumble_01");
            Def("AUD_WindInterior", Bed, 0.35f, 2f, 30f, 0.3f, 0.45f, true, 0f, 3f, "Wind_ColdInterior_Loop_01", "Wind_HowlInterior_01");
            Def("AUD_RoomToneBed", Bed, 0f, 1f, 30f, 0.35f, 0.4f, true, 0f, 4f, "RoomTone_Dark_Loop_01");
            Def("AUD_HorrorBed", Bed, 0f, 1f, 30f, 0.3f, 0.38f, true, 0f, 5f, "Ambience_Horror_Bed_01");
            Def("AUD_DroneBed", Bed, 0f, 1f, 30f, 0.3f, 0.4f, true, 0f, 4f, "Drone_Terror_Loop_01");
            Def("AUD_HauntedOrchestra", A, 0f, 1f, 30f, 0.35f, 0.45f, false, 0f, 3f, "Music_HauntedSlowOrchestra_01");

            // Observer identity (3D, close)
            A3("AUD_ObserverBreath", HorrorMixerRoute.Voice, 0.6f, 8f, 0.5f, 0.7f, "Observer_Breath_Heavy_01");
            A3("AUD_ObserverResonance", H, 1.5f, 20f, 0.6f, 0.8f, "Observer_MetallicResonance_01", "Observer_MetallicSweep_01");

            // Imogen's memories
            A3("AUD_LobbyPhoneRing", H, 1.5f, 30f, 0.75f, 0.9f, "Phone_Old_Ring_01", "Phone_Vintage_Ring_01");
            AudioClip hum = AssetDatabase.LoadAssetAtPath<AudioClip>(LoriHumPath);
            MakeAudio("AUD_LoriHum", hum != null ? new[] { hum } : new AudioClip[0], HorrorMixerRoute.Voice, 1f, 2f, 24f, 0.35f, 0.5f, false, 0f, 1.5f);
            Def("AUD_MemoryEnter", H, 0f, 1f, 30f, 0.5f, 0.65f, false, 0f, 0.6f, "Transition_DeepWindHum_01", "Transition_SuspenseSwell_01");
            Def("AUD_TransitionSweep", H, 0f, 1f, 30f, 0.6f, 0.8f, false, 0f, 0f, "Transition_TerrorSweep_01", "Transition_Terror_01", "Transition_TunnelReverb_01");

            // Jumpscares: one distinct sound per signature scare (2D, never reused across chapters)
            Def("AUD_Jumpscare_01", H, 0f, 1f, 30f, 0.95f, 1f, false, 0f, 0f, "Jumpscare_HorrorImpact_01");
            Def("AUD_Jumpscare_02", H, 0f, 1f, 30f, 0.95f, 1f, false, 0f, 0f, "Jumpscare_HardHitDrum_02");
            Def("AUD_Jumpscare_03", H, 0f, 1f, 30f, 0.9f, 1f, false, 0f, 0f, "Jumpscare_Swish_03");
            Def("AUD_Jumpscare_04", H, 0f, 1f, 30f, 0.9f, 1f, false, 0f, 0f, "Jumpscare_GlassHit_04");
            Def("AUD_Jumpscare_05", H, 0f, 1f, 30f, 0.95f, 1f, false, 0f, 0f, "Jumpscare_SuspenseImpact_05");
            Def("AUD_Jumpscare_06", H, 0f, 1f, 30f, 0.9f, 1f, false, 0f, 0f, "Jumpscare_HeartbeatImpact_06");

            // Elevator (3D, from the shaft)
            A3("AUD_ElevatorKnock", H, 1f, 10f, 0.75f, 0.95f, "Elevator_Metal_HardKnock_01", "Wall_Wood_HardKnock_01");
            A3("AUD_ElevatorResonance", H, 1f, 14f, 0.6f, 0.8f, "Elevator_Metal_ResonantImpact_01");
        }

        private static void A3(string id, HorrorMixerRoute route, float min, float max, float vMin, float vMax, params string[] clipNames)
        {
            Def(id, route, 1f, min, max, vMin, vMax, false, 0f, 0f, clipNames);
        }

        private static void Def(string id, HorrorMixerRoute route, float spatial, float min, float max, float vMin, float vMax,
            bool loop, float cooldown, float fadeIn, params string[] clipNames)
        {
            var clips = new List<AudioClip>();
            foreach (string n in clipNames)
            {
                if (_clipsByName.TryGetValue(n, out AudioClip c)) clips.Add(c);
                else Debug.LogWarning($"[HorrorContent] {id}: clip '{n}' not found under {AudioRoot}.");
            }
            MakeAudio(id, clips.ToArray(), route, spatial, min, max, vMin, vMax, loop, cooldown, fadeIn);
        }

        private static void MakeAudio(string id, AudioClip[] clips, HorrorMixerRoute route, float spatial, float min, float max,
            float vMin, float vMax, bool loop, float cooldown, float fadeIn)
        {
            AudioEventDefinition def = LoadOrCreate<AudioEventDefinition>(AudioEventsFolder + "/" + id + ".asset");
            def.Configure(id, clips, route, spatial, min, max, vMin, vMax, 0.96f, 1.04f, loop, cooldown, fadeIn);
            EditorUtility.SetDirty(def);
            Audio[id] = def;
        }

        private static void IndexClips()
        {
            _clipsByName = new Dictionary<string, AudioClip>();
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) _clipsByName[Path.GetFileNameWithoutExtension(path)] = clip;
            }
        }

        // ------------------------------------------------------------------ scares

        private static void BuildScareEvents()
        {
            // Ambient / psychological sounds: transient by nature, never touch anomaly objects.
            Stinger("SCARE_H_FloorCreak", 1, 8, 5f, 45f, 1.2f, HorrorCategory.Ambient, "AUD_FloorCreak");
            Stinger("SCARE_H_BuildingGroan", 1, 9, 5f, 75f, 0.8f, HorrorCategory.Ambient, "AUD_BuildingGroan");
            Stinger("SCARE_H_ElectricBuzz", 1, 8, 10f, 80f, 0.8f, HorrorCategory.Ambient, "AUD_ElectricBuzz");
            Stinger("SCARE_H_DistantThunder", 1, 8, 0f, 110f, 0.7f, HorrorCategory.Ambient, "AUD_Thunder");
            Stinger("SCARE_H_DistantKnock", 2, 8, 15f, 90f, 1f, HorrorCategory.Psychological, "AUD_DoorKnock", "AUD_WallKnock");
            Stinger("SCARE_H_DistantFootsteps", 3, 8, 25f, 120f, 0.9f, HorrorCategory.Psychological, "AUD_DistantFootsteps");
            Stinger("SCARE_H_Whisper", 4, 8, 35f, 150f, 0.6f, HorrorCategory.Psychological, "AUD_Whisper");
            Stinger("SCARE_H_RadioBleed", 5, 8, 40f, 160f, 0.6f, HorrorCategory.Psychological, "AUD_RadioBleed");
        }

        private static ScareEvent Stinger(string id, int minLoop, int maxLoop, float minDread, float cooldown, float weight,
            HorrorCategory category, params string[] audioIds)
        {
            ScareEvent evt = LoadOrCreate<ScareEvent>(ScareEventsFolder + "/" + id + ".asset");
            evt.Configure(id, ScareEventType.AudioStinger, minLoop, maxLoop, minDread, cooldown, weight, duration: 3f);
            var audio = new List<AudioEventDefinition>();
            foreach (string a in audioIds) if (Audio.TryGetValue(a, out AudioEventDefinition d)) audio.Add(d);
            evt.ConfigureHorror(category, HorrorLocation.Any, false, false, null, null, audio.ToArray());
            EditorUtility.SetDirty(evt);
            Scares[id] = evt;
            return evt;
        }

        // ------------------------------------------------------------------ profiles

        private static void BuildProfiles()
        {
            var ambient = new List<ScareEvent>(Scares.Values);
            Profile(1, ChapterIntensity.Low, true, true, false, false, ambient, 1.4f, 0.10f, 0.15f, 0.15f,
                "Arrival. Almost nothing happens: building noises, the odd creak. Teach the player the corridor is safe-looking.");
            Profile(2, ChapterIntensity.LowMedium, true, true, true, false, ambient, 1.2f, 0.20f, 0.25f, 0.25f,
                "Unease. Knocks and a distant door; the first sign something else is in the building.");
            Profile(3, ChapterIntensity.Medium, true, true, true, true, ambient, 1.0f, 0.35f, 0.35f, 0.35f,
                "First contact. The Observer is seen properly; elevator signature scare.");
            Profile(4, ChapterIntensity.MediumHigh, true, true, true, true, ambient, 0.9f, 0.45f, 0.50f, 0.40f,
                "Imogen is close. Something of hers moves; whispers begin.");
            Profile(5, ChapterIntensity.High, true, true, true, true, ambient, 0.8f, 0.55f, 0.60f, 0.45f,
                "The phone rings three times. Blackout signature scare.");
            Profile(6, ChapterIntensity.VeryHigh, true, true, true, true, ambient, 0.7f, 0.65f, 0.70f, 0.50f,
                "4B's wet walls bleed into the corridor; the Observer gets closer each time.");
            Profile(7, ChapterIntensity.Extreme, true, true, true, true, ambient, 0.6f, 0.80f, 0.80f, 0.55f,
                "Everything at once, but never cheap: the loudest chapter before the climax.");
            Profile(8, ChapterIntensity.EmotionalClimax, true, true, true, false, ambient, 1.1f, 0.50f, 1.00f, 0.30f,
                "Emotional climax. Fewer jumps; the lori is clear and close. No loud signature scare.");
            Profile(ChapterHorrorProfile.AtticChapter, ChapterIntensity.EmotionalClimax, true, false, false, false, new List<ScareEvent>(), 1.5f, 0f, 1f, 0f,
                "The attic. The finale owns this space; the horror layer stays out of its way.");
        }

        private static void Profile(int chapter, ChapterIntensity intensity, bool ambient, bool psychological, bool environmental, bool major,
            List<ScareEvent> events, float cooldownScale, float observer, float memory, float elevator, string note)
        {
            string path = $"{ProfilesFolder}/HORROR_Chapter_{chapter:00}.asset";
            ChapterHorrorProfile profile = LoadOrCreate<ChapterHorrorProfile>(path);
            // Keep events and signature scares added by later milestones (they are rebuilt by their own steps).
            var keep = new List<ScareEvent>();
            foreach (ScareEvent e in profile.Events) if (e != null && !events.Contains(e) && !Scares.ContainsValue(e)) keep.Add(e);
            keep.AddRange(events);
            profile.Configure(chapter, intensity, ambient, psychological, environmental, major, keep, profile.SignatureScare,
                cooldownScale, observer, memory, elevator, note);
            EditorUtility.SetDirty(profile);
        }

        // ------------------------------------------------------------------ helpers

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
