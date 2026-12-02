using System.Collections.Generic;
using System.IO;
using EndlessHallway.Director;
using EndlessHallway.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EndlessHallway.Editor
{
    /// <summary>
    /// Creates TensionDirectorConfig and all 8 ScareEvent ScriptableObject assets and wires
    /// TensionDirector + TensionDirectorDebugOverlay into Hotel_MarrowPoint.unity without altering
    /// any existing hotel geometry, art, materials, or baked lightmaps.
    /// </summary>
    public static class DirectorSetupEditor
    {
        private const string DirectorAssetRoot = "Assets/_Project/ScriptableObjects/Director";
        private const string EventsAssetRoot = "Assets/_Project/ScriptableObjects/Director/Events";
        private const string ConfigAssetPath = "Assets/_Project/ScriptableObjects/Director/TensionDirectorConfig_Default.asset";
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";

        [MenuItem("TheEndlessHallway/Phase 1/Create Director Assets and Wire Scene")]
        public static void SetupAssetsAndScene()
        {
            EnsureFolders();

            TensionDirectorConfig cfg = CreateOrLoadConfig();
            List<ScareEvent> events = CreateOrUpdateAllScareEvents();
            WireIntoHotelScene(cfg, events);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[DirectorSetup] Created/updated config and {events.Count} ScareEvent assets, wired into Hotel_MarrowPoint.unity.");
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/_Project/ScriptableObjects",
                DirectorAssetRoot,
                EventsAssetRoot
            };
            foreach (string f in folders)
            {
                if (!AssetDatabase.IsValidFolder(f))
                {
                    AssetDatabase.CreateFolder(Path.GetDirectoryName(f).Replace('\\', '/'), Path.GetFileName(f));
                }
            }
        }

        private static TensionDirectorConfig CreateOrLoadConfig()
        {
            TensionDirectorConfig cfg = AssetDatabase.LoadAssetAtPath<TensionDirectorConfig>(ConfigAssetPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<TensionDirectorConfig>();
                AssetDatabase.CreateAsset(cfg, ConfigAssetPath);
            }
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static List<ScareEvent> CreateOrUpdateAllScareEvents()
        {
            var list = new List<ScareEvent>
            {
                CreateOrUpdateEvent("SCARE_AudioStinger", ScareEventType.AudioStinger, 1, 8, 8f, 25f, 1.6f, ScarePrecondition.None, 0f, 0, false, false, 0f, 3f),
                CreateOrUpdateEvent("SCARE_LightFlicker", ScareEventType.LightFlicker, 1, 8, 16f, 35f, 1.5f, ScarePrecondition.RequiresCorridorLocation, 0f, 0, false, false, 0f, 4f),
                CreateOrUpdateEvent("SCARE_PropMove", ScareEventType.PropMove, 2, 8, 24f, 45f, 1.2f, ScarePrecondition.RequiresPriorMinorScare, 0f, 0, false, false, 0f, 4f),
                CreateOrUpdateEvent("SCARE_FalseSafety", ScareEventType.FalseSafety, 2, 8, 32f, 90f, 1.1f, ScarePrecondition.None, 0f, 0, false, false, 0f, 12f),
                CreateOrUpdateEvent("SCARE_ObserverAppearance", ScareEventType.ObserverAppearance, 3, 8, 45f, 75f, 1.0f, ScarePrecondition.RequiresObserverReady, 0f, 0, true, false, 1.8f, 6f),
                CreateOrUpdateEvent("SCARE_Blackout", ScareEventType.Blackout, 4, 8, 60f, 120f, 0.9f, ScarePrecondition.RequiresMinimumDarkness, 0.45f, 3, true, true, 2.5f, 8f),
                CreateOrUpdateEvent("SCARE_FoldHallway", ScareEventType.FoldHallway, 5, 8, 70f, 180f, 0.8f, ScarePrecondition.RequiresCorridorLocation, 0f, 2, true, true, 2.5f, 10f),
                CreateOrUpdateEvent("SCARE_FullChase", ScareEventType.FullChase, 6, 8, 82f, 240f, 0.7f, ScarePrecondition.RequiresObserverReady, 0f, 2, true, true, 2.5f, 12f)
            };
            return list;
        }

        private static ScareEvent CreateOrUpdateEvent(
            string assetName,
            ScareEventType type,
            int minLoop,
            int maxLoop,
            float minDread,
            float cooldown,
            float weight,
            ScarePrecondition precondition,
            float minDarkness,
            int maxOccurrences,
            bool silenceDrop,
            bool majorScare,
            float silenceLead,
            float duration)
        {
            string path = $"{EventsAssetRoot}/{assetName}.asset";
            ScareEvent ev = AssetDatabase.LoadAssetAtPath<ScareEvent>(path);
            if (ev == null)
            {
                ev = ScriptableObject.CreateInstance<ScareEvent>();
                AssetDatabase.CreateAsset(ev, path);
            }
            ev.Configure(assetName.Replace("SCARE_", ""), type, minLoop, maxLoop, minDread, cooldown, weight,
                precondition, minDarkness, maxOccurrences, silenceDrop, majorScare, silenceLead, duration);
            EditorUtility.SetDirty(ev);
            return ev;
        }

        private static void WireIntoHotelScene(TensionDirectorConfig cfg, List<ScareEvent> events)
        {
            if (SceneManager.GetActiveScene().path != ScenePath)
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            GameObject systemsRoot = GameObject.Find("--- SYSTEMS ---");
            if (systemsRoot == null)
            {
                systemsRoot = new GameObject("--- SYSTEMS ---");
            }

            Transform existing = systemsRoot.transform.Find("TensionDirector");
            GameObject dirGo = existing != null ? existing.gameObject : new GameObject("TensionDirector");
            dirGo.transform.SetParent(systemsRoot.transform, false);

            var director = dirGo.GetComponent<TensionDirector>();
            if (director == null) director = dirGo.AddComponent<TensionDirector>();

            var overlay = dirGo.GetComponent<TensionDirectorDebugOverlay>();
            if (overlay == null) overlay = dirGo.AddComponent<TensionDirectorDebugOverlay>();

            var player = Object.FindAnyObjectByType<FirstPersonController>();
            var so = new SerializedObject(director);
            so.FindProperty("config").objectReferenceValue = cfg;
            SerializedProperty listProp = so.FindProperty("scareEvents");
            listProp.arraySize = events.Count;
            for (int i = 0; i < events.Count; i++)
            {
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = events[i];
            }
            so.FindProperty("playerController").objectReferenceValue = player;
            so.FindProperty("playerTransform").objectReferenceValue = player != null ? player.transform : null;
            so.FindProperty("autoRunInUpdate").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            var soOv = new SerializedObject(overlay);
            soOv.FindProperty("director").objectReferenceValue = director;
            soOv.FindProperty("showOverlay").boolValue = true;
            soOv.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
        }
    }
}
