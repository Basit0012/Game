using System.Collections.Generic;
using System.IO;
using EndlessHallway.Audio;
using EndlessHallway.Director;
using EndlessHallway.Observer;
using EndlessHallway.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EndlessHallway.Editor
{
    /// <summary>
    /// Creates AudioHorrorConfig_Default.asset populated with verified CC0 08_Audio clips
    /// and wires AudioManager + RoomAmbienceZones into Hotel_MarrowPoint.unity.
    /// </summary>
    public static class AudioSetupEditor
    {
        private const string AudioRoot = "Assets/_Project/Art/DownloadedAssets/08_Audio";
        private const string ConfigDir = "Assets/_Project/ScriptableObjects/Audio";
        private const string ConfigPath = "Assets/_Project/ScriptableObjects/Audio/AudioHorrorConfig_Default.asset";
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";

        [MenuItem("TheEndlessHallway/Phase 3/Setup Audio Horror Config and Wire Scene")]
        public static void SetupAssetsAndScene()
        {
            EnsureFolders();
            AudioHorrorConfig cfg = CreateOrUpdateConfig();
            WireIntoHotelScene(cfg);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[AudioSetup] AudioHorrorConfig_Default and Hotel_MarrowPoint AudioManager setup complete.");
        }

        private static void EnsureFolders()
        {
            string[] dirs =
            {
                "Assets/_Project/ScriptableObjects",
                ConfigDir
            };
            foreach (string d in dirs)
            {
                if (!AssetDatabase.IsValidFolder(d))
                {
                    AssetDatabase.CreateFolder(Path.GetDirectoryName(d).Replace('\\', '/'), Path.GetFileName(d));
                }
            }
        }

        private static AudioHorrorConfig CreateOrUpdateConfig()
        {
            if (AssetDatabase.LoadAssetAtPath<AudioHorrorConfig>(ConfigPath) != null)
            {
                AssetDatabase.DeleteAsset(ConfigPath);
            }

            AudioHorrorConfig cfg = ScriptableObject.CreateInstance<AudioHorrorConfig>();
            AssetDatabase.CreateAsset(cfg, ConfigPath);

            cfg.AssignAllClipPools(
                hotelAmbience: LoadClips(
                    $"{AudioRoot}/Ambience/Ambient_Horror/ambient_horror_0.ogg",
                    $"{AudioRoot}/Ambience/Ambient_Horror/ambient_horror.wav"),
                ventHum: LoadClips(
                    $"{AudioRoot}/Ambience/Kenney_SciFi_Sounds/Audio/spaceEngineLow_000.ogg",
                    $"{AudioRoot}/Ambience/Kenney_SciFi_Sounds/Audio/engineCircular_000.ogg",
                    $"{AudioRoot}/Ambience/Kenney_SciFi_Sounds/Audio/computerNoise_000.ogg"),
                creaks: LoadClips(
                    $"{AudioRoot}/Footsteps/Kenney_RPG_Audio/Audio/creak1.ogg",
                    $"{AudioRoot}/Footsteps/Kenney_RPG_Audio/Audio/creak2.ogg",
                    $"{AudioRoot}/Footsteps/Kenney_RPG_Audio/Audio/creak3.ogg",
                    $"{AudioRoot}/Horror/Kenney_Impact_Sounds/Audio/impactWood_heavy_000.ogg",
                    $"{AudioRoot}/Ambience/OGA_Wind/wind1.wav"),
                lobbyZone: LoadClips(
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Ambience/loopable-ticking-clock.wav",
                    $"{AudioRoot}/Ambience/Ambient_Horror/ambient_horror.wav"),
                corridorZone: LoadClips(
                    $"{AudioRoot}/Ambience/Kenney_SciFi_Sounds/Audio/engineCircular_001.ogg",
                    $"{AudioRoot}/Ambience/OGA_Ghostly_Humming/ghostly_humming.ogg"),
                roomZone: LoadClips(
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Technology/record_player_loop.wav",
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Ambience/loopable-ticking-clock.wav"),
                atticZone: LoadClips(
                    $"{AudioRoot}/Ambience/OGA_Wind/wind3.wav",
                    $"{AudioRoot}/Ambience/Fireplace_Sound_Loop/fire.wav"),
                elevatorSubtle: LoadClips(
                    $"{AudioRoot}/Ambience/Kenney_SciFi_Sounds/Audio/engineCircular_002.ogg",
                    $"{AudioRoot}/Elevator/OGA_Elevator_Ding/elevatording_0.ogg",
                    $"{AudioRoot}/Elevator/OGA_Old_Elevator_Door/old_elevator_door.mp3"),
                breathingSlow: LoadClips(
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Human/breath-male.wav",
                    $"{AudioRoot}/Horror/Horror_Breathing/horrorbreathing/horrorbreathing.ogg"),
                breathingFast: LoadClips(
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Human/scared-breathing.wav",
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Human/freakedbreath.wav",
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Human/gasp1.wav"),
                behindBreathing: LoadClips(
                    $"{AudioRoot}/Horror/Horror_Breathing/horrorbreathing/horrorbreathing.ogg",
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Human/breath-male.wav",
                    $"{AudioRoot}/Horror/OGA_Vocal_Samples/whisper_1.ogg"),
                hbSlow: LoadClips(
                    $"{AudioRoot}/Horror/Heartbeat_Sounds/heartbeat_slow_0.wav",
                    $"{AudioRoot}/Horror/Heartbeat_Sounds/heartbeat_slow_reverb.wav"),
                hbFast: LoadClips(
                    $"{AudioRoot}/Horror/Heartbeat_Sounds/heartbeat_fast_0.wav",
                    $"{AudioRoot}/Horror/Heartbeat_Sounds/heartbeat_fast_reverb.wav"),
                whispers: LoadClips(
                    $"{AudioRoot}/Horror/OGA_Vocal_Samples/whisper_1.ogg",
                    $"{AudioRoot}/Horror/OGA_Vocal_Samples/whisper_2.ogg",
                    $"{AudioRoot}/Horror/OGA_Vocal_Samples/whisper_3.ogg",
                    $"{AudioRoot}/Horror/OGA_Vocal_Samples/whisper_4.ogg",
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Human/shh1.wav"),
                unexplainedSteps: LoadClips(
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Footsteps/heel-reverb2.wav",
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Footsteps/heel-reverb4.wav",
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Footsteps/reverb_step_1.wav",
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Footsteps/step2_reverb.wav"),
                emptyRooms: LoadClips(
                    $"{AudioRoot}/Footsteps/Kenney_RPG_Audio/Audio/creak1.ogg",
                    $"{AudioRoot}/Footsteps/Kenney_RPG_Audio/Audio/doorClose_1.ogg",
                    $"{AudioRoot}/Horror/Kenney_Impact_Sounds/Audio/impactWood_light_000.ogg",
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Technology/Phonering-otherend.wav"),
                anomalyDistorted: LoadClips(
                    $"{AudioRoot}/Ambience/OGA_Ghostly_Humming/ghostly_humming.ogg",
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Scifi/blackhole.wav",
                    $"{AudioRoot}/Horror/OGA_Vocal_Samples/demon_1.ogg"),
                stingers: LoadClips(
                    $"{AudioRoot}/Horror/Kenney_Impact_Sounds/Audio/impactBell_heavy_000.ogg",
                    $"{AudioRoot}/Horror/Kenney_Impact_Sounds/Audio/impactMetal_heavy_000.ogg",
                    $"{AudioRoot}/Horror/OGA_Vocal_Samples/whisper_3.ogg"),
                blackoutStingers: LoadClips(
                    $"{AudioRoot}/Ambience/Kenney_SciFi_Sounds/Audio/lowFrequency_explosion_000.ogg",
                    $"{AudioRoot}/Horror/Kenney_Impact_Sounds/Audio/impactBell_heavy_001.ogg"),
                foldHallway: LoadClips(
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Scifi/blackhole1.wav",
                    $"{AudioRoot}/Ambience/OGA_Ghostly_Humming/ghostly_humming.ogg"),
                obsFootsteps: LoadClips(
                    $"{AudioRoot}/Horror/Kenney_Impact_Sounds/Audio/footstep_carpet_000.ogg",
                    $"{AudioRoot}/Horror/Kenney_Impact_Sounds/Audio/footstep_carpet_001.ogg",
                    $"{AudioRoot}/Horror/Kenney_Impact_Sounds/Audio/footstep_wood_000.ogg"),
                obsCloth: LoadClips(
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Cloth, Rustle/320137__owlstorm__blanket-movement-1.wav",
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Cloth, Rustle/320138__owlstorm__blanket-movement-2.wav",
                    $"{AudioRoot}/Footsteps/Kenney_RPG_Audio/Audio/cloth1.ogg"),
                obsPageTurns: LoadClips(
                    $"{AudioRoot}/Horror/Book_Page_Flips/book_flip.1.ogg",
                    $"{AudioRoot}/Horror/Book_Page_Flips/book_flip.2.ogg",
                    $"{AudioRoot}/Horror/Book_Page_Flips/book_flip.3.ogg",
                    $"{AudioRoot}/Horror/Book_Page_Flips/book_flip.4.ogg",
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Paper/pageturn1.wav"),
                obsWatch: LoadClips(
                    $"{AudioRoot}/Ambience/OGA_Ghostly_Humming/ghostly_humming.ogg",
                    $"{AudioRoot}/Horror/OGA_Vocal_Samples/whisper_2.ogg"),
                obsStalk: LoadClips(
                    $"{AudioRoot}/Horror/Horror_Breathing/horrorbreathing/horrorbreathing.ogg",
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Human/breath-male.wav"),
                obsChase: LoadClips(
                    $"{AudioRoot}/Horror/Heartbeat_Sounds/heartbeat_fast_0.wav",
                    $"{AudioRoot}/Horror/OGA_Sound_Effects_Pack/Human/SCREAM.wav"),
                obsVanish: LoadClips(
                    $"{AudioRoot}/Ambience/OGA_Wind/wind1.wav",
                    $"{AudioRoot}/Ambience/OGA_Ghostly_Humming/ghostly_humming.ogg"));

            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static AudioClip[] LoadClips(params string[] paths)
        {
            var list = new List<AudioClip>();
            foreach (string p in paths)
            {
                AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                if (c != null)
                {
                    list.Add(c);
                }
                else
                {
                    Debug.LogWarning($"[AudioSetup] Missing AudioClip at {p}");
                }
            }
            return list.ToArray();
        }

        private static void WireIntoHotelScene(AudioHorrorConfig cfg)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            GameObject systemsRoot = GameObject.Find("--- SYSTEMS ---");
            if (systemsRoot == null)
            {
                systemsRoot = new GameObject("--- SYSTEMS ---");
            }

            // 1. Setup AudioZones container cleanly
            Transform existingZones = systemsRoot.transform.Find("AudioZones");
            if (existingZones != null)
            {
                Object.DestroyImmediate(existingZones.gameObject);
            }
            GameObject zonesRoot = new GameObject("AudioZones");
            zonesRoot.transform.SetParent(systemsRoot.transform, false);

            var zonesList = new List<RoomAmbienceZone>
            {
                CreateZone(zonesRoot.transform, "Zone_ElevatorLobby", HotelAudioZoneType.Elevator, new Vector3(-5.0f, 1.8f, -1.0f), new Vector3(3.2f, 3.6f, 4.0f), 1.15f),
                CreateZone(zonesRoot.transform, "Zone_Room210", HotelAudioZoneType.GuestRoom, new Vector3(5.3f, 1.6f, 17f), new Vector3(6.0f, 3.2f, 6.0f), 1.0f),
                CreateZone(zonesRoot.transform, "Zone_Room212", HotelAudioZoneType.GuestRoom, new Vector3(-5.3f, 1.6f, 29f), new Vector3(6.0f, 3.2f, 6.0f), 1.0f),
                CreateZone(zonesRoot.transform, "Zone_Room214", HotelAudioZoneType.GuestRoom, new Vector3(5.3f, 1.6f, 41f), new Vector3(6.0f, 3.2f, 6.0f), 1.0f),
                CreateZone(zonesRoot.transform, "Zone_Room216", HotelAudioZoneType.GuestRoom, new Vector3(-5.3f, 1.6f, 53f), new Vector3(6.0f, 3.2f, 6.0f), 1.0f),
                CreateZone(zonesRoot.transform, "Zone_Attic", HotelAudioZoneType.Attic, new Vector3(0f, 5.4f, 75.2f), new Vector3(11.0f, 4.0f, 12.0f), 1.2f),
                CreateZone(zonesRoot.transform, "Zone_Corridor", HotelAudioZoneType.Corridor, new Vector3(0f, 1.7f, 32f), new Vector3(4.5f, 3.4f, 60.0f), 1.0f),
                CreateZone(zonesRoot.transform, "Zone_Lobby", HotelAudioZoneType.Lobby, new Vector3(0f, 1.8f, -6f), new Vector3(12.0f, 3.6f, 16.0f), 0.9f)
            };

            // 2. Setup or refresh AudioManager under --- SYSTEMS ---
            Transform existingAm = systemsRoot.transform.Find("AudioManager");
            GameObject amGo = existingAm != null ? existingAm.gameObject : new GameObject("AudioManager");
            amGo.transform.SetParent(systemsRoot.transform, false);

            AudioManager audioMgr = amGo.GetComponent<AudioManager>();
            if (audioMgr == null)
            {
                audioMgr = amGo.AddComponent<AudioManager>();
            }

            TensionDirector director = Object.FindAnyObjectByType<TensionDirector>();
            ObserverAI observer = Object.FindAnyObjectByType<ObserverAI>();
            FirstPersonController fpc = Object.FindAnyObjectByType<FirstPersonController>();
            GameObject elevGo = GameObject.Find("VintageSovietElevator");
            GameObject ambGo = GameObject.Find("HotelAmbienceAudio");

            var so = new SerializedObject(audioMgr);
            so.FindProperty("config").objectReferenceValue = cfg;
            so.FindProperty("tensionDirector").objectReferenceValue = director;
            so.FindProperty("observerAI").objectReferenceValue = observer;
            so.FindProperty("playerController").objectReferenceValue = fpc;
            so.FindProperty("playerTransform").objectReferenceValue = fpc != null ? fpc.transform : null;
            so.FindProperty("elevatorTransform").objectReferenceValue = elevGo != null ? elevGo.transform : null;
            so.FindProperty("existingHotelAmbienceSource").objectReferenceValue = ambGo != null ? ambGo.GetComponent<AudioSource>() : null;

            SerializedProperty zonesProp = so.FindProperty("roomZones");
            zonesProp.arraySize = zonesList.Count;
            for (int i = 0; i < zonesList.Count; i++)
            {
                zonesProp.GetArrayElementAtIndex(i).objectReferenceValue = zonesList[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(amGo);
            EditorUtility.SetDirty(zonesRoot);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static RoomAmbienceZone CreateZone(
            Transform parent,
            string zoneName,
            HotelAudioZoneType zoneType,
            Vector3 position,
            Vector3 size,
            float volScale)
        {
            GameObject go = new GameObject(zoneName);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            RoomAmbienceZone z = go.AddComponent<RoomAmbienceZone>();
            z.Configure(zoneName, zoneType, size, volScale);
            return z;
        }
    }
}
