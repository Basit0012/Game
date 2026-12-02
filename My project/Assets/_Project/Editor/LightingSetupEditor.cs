using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using EndlessHallway.Director;
using EndlessHallway.Lighting;
using EndlessHallway.Observer;
using EndlessHallway.Player;

namespace EndlessHallway.Editor
{
    /// <summary>
    /// Editor utility that generates Phase 4 ScriptableObject configs and wires
    /// LightingController, CameraHorrorController, LightingDebugOverlay, and subtle
    /// real-time dynamic accent lights into Hotel_MarrowPoint without disturbing baked lightmaps.
    /// </summary>
    public static class LightingSetupEditor
    {
        private const string LightingConfigPath = "Assets/_Project/ScriptableObjects/LightingHorrorConfig_Default.asset";
        private const string CameraConfigPath = "Assets/_Project/ScriptableObjects/CameraHorrorConfig_Default.asset";

        [MenuItem("Endless Hallway/Phase 4/Setup Lighting and Camera Horror")]
        public static void SetupPhase4InOpenScene()
        {
            LightingHorrorConfig lightingConfig = EnsureLightingConfigAsset();
            CameraHorrorConfig cameraConfig = EnsureCameraConfigAsset();

            GameObject lightingRoot = GameObject.Find("--- LIGHTING_AND_VFX ---");
            if (lightingRoot == null)
            {
                lightingRoot = new GameObject("--- LIGHTING_AND_VFX ---");
            }

            CreateOrUpdateDynamicAccentLights(lightingRoot.transform);

            GameObject systemsRoot = GameObject.Find("--- SYSTEMS ---");
            if (systemsRoot == null)
            {
                systemsRoot = new GameObject("--- SYSTEMS ---");
            }

            Transform existingCtrl = systemsRoot.transform.Find("LightingController");
            GameObject lightingObj = existingCtrl != null ? existingCtrl.gameObject : new GameObject("LightingController");
            lightingObj.transform.SetParent(systemsRoot.transform, false);

            LightingController lightingController = lightingObj.GetComponent<LightingController>();
            if (lightingController == null)
            {
                lightingController = lightingObj.AddComponent<LightingController>();
            }

            LightingDebugOverlay debugOverlay = lightingObj.GetComponent<LightingDebugOverlay>();
            if (debugOverlay == null)
            {
                debugOverlay = lightingObj.AddComponent<LightingDebugOverlay>();
            }

            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                mainCam = Object.FindFirstObjectByType<Camera>();
            }

            CameraHorrorController cameraHorror = null;
            if (mainCam != null)
            {
                cameraHorror = mainCam.GetComponent<CameraHorrorController>();
                if (cameraHorror == null)
                {
                    cameraHorror = mainCam.gameObject.AddComponent<CameraHorrorController>();
                }
            }

            TensionDirector director = Object.FindFirstObjectByType<TensionDirector>();
            ObserverAI observer = Object.FindFirstObjectByType<ObserverAI>();
            Volume volume = Object.FindFirstObjectByType<Volume>();
            FirstPersonController fps = Object.FindFirstObjectByType<FirstPersonController>();
            GameObject fillGo = GameObject.Find("PlayerFillLight");
            Light fillLight = fillGo != null ? fillGo.GetComponent<Light>() : null;

            if (cameraHorror != null)
            {
                SerializedObject camSo = new SerializedObject(cameraHorror);
                camSo.FindProperty("config").objectReferenceValue = cameraConfig;
                camSo.FindProperty("targetCamera").objectReferenceValue = mainCam;
                camSo.FindProperty("globalVolume").objectReferenceValue = volume;
                camSo.FindProperty("tensionDirector").objectReferenceValue = director;
                camSo.FindProperty("firstPersonController").objectReferenceValue = fps;
                camSo.FindProperty("characterController").objectReferenceValue = fps != null ? fps.GetComponent<CharacterController>() : null;
                camSo.FindProperty("effectsEnabled").boolValue = true;
                camSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(cameraHorror);
            }

            SerializedObject lightSo = new SerializedObject(lightingController);
            lightSo.FindProperty("config").objectReferenceValue = lightingConfig;
            lightSo.FindProperty("tensionDirector").objectReferenceValue = director;
            lightSo.FindProperty("observerAI").objectReferenceValue = observer;
            lightSo.FindProperty("cameraHorrorController").objectReferenceValue = cameraHorror;
            lightSo.FindProperty("globalVolume").objectReferenceValue = volume;
            lightSo.FindProperty("playerTransform").objectReferenceValue = mainCam != null ? mainCam.transform : (fps != null ? fps.transform : null);
            lightSo.FindProperty("playerFillLight").objectReferenceValue = fillLight;
            lightSo.FindProperty("registerSceneLightsOnStart").boolValue = true;
            lightSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(lightingController);

            SerializedObject overlaySo = new SerializedObject(debugOverlay);
            overlaySo.FindProperty("lightingController").objectReferenceValue = lightingController;
            overlaySo.FindProperty("cameraHorrorController").objectReferenceValue = cameraHorror;
            overlaySo.FindProperty("tensionDirector").objectReferenceValue = director;
            overlaySo.FindProperty("showOverlay").boolValue = false;
            overlaySo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(debugOverlay);

            var activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[Phase4] Configured LightingHorrorConfig_Default, CameraHorrorConfig_Default, dynamic accent lights, LightingController, CameraHorrorController, and LightingDebugOverlay (hidden by default).");
        }

        private static LightingHorrorConfig EnsureLightingConfigAsset()
        {
            LightingHorrorConfig cfg = AssetDatabase.LoadAssetAtPath<LightingHorrorConfig>(LightingConfigPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<LightingHorrorConfig>();
                AssetDatabase.CreateAsset(cfg, LightingConfigPath);
                EditorUtility.SetDirty(cfg);
            }
            return cfg;
        }

        private static CameraHorrorConfig EnsureCameraConfigAsset()
        {
            CameraHorrorConfig cfg = AssetDatabase.LoadAssetAtPath<CameraHorrorConfig>(CameraConfigPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<CameraHorrorConfig>();
                AssetDatabase.CreateAsset(cfg, CameraConfigPath);
                EditorUtility.SetDirty(cfg);
            }
            return cfg;
        }

        private static void CreateOrUpdateDynamicAccentLights(Transform lightingRoot)
        {
            // Remove previous dynamic accent lights cleanly so setup is idempotent.
            List<GameObject> toDestroy = new List<GameObject>();
            for (int i = 0; i < lightingRoot.childCount; i++)
            {
                Transform c = lightingRoot.GetChild(i);
                if (c != null && c.name.Contains("DynamicGlow"))
                {
                    toDestroy.Add(c.gameObject);
                }
            }

            for (int i = 0; i < toDestroy.Count; i++)
            {
                Object.DestroyImmediate(toDestroy[i]);
            }

            // Lightweight real-time fill accents aligned with key overhead fixtures so flickers,
            // localized darkness, and blackouts visibly affect speculars & surfaces without replacing baked GI
            // and while staying strictly within URP MaxPerObjectLights = 4.
            SpawnRealtimeAccent(lightingRoot, "CorridorDynamicGlow_01", new Vector3(0f, 3.04f, 5f), new Color(0.98f, 0.85f, 0.54f), 0.42f, 7.5f);
            SpawnRealtimeAccent(lightingRoot, "CorridorDynamicGlow_03", new Vector3(0f, 3.04f, 17f), new Color(0.98f, 0.85f, 0.54f), 0.42f, 7.5f);
            SpawnRealtimeAccent(lightingRoot, "CorridorDynamicGlow_05", new Vector3(0f, 3.04f, 29f), new Color(0.96f, 0.82f, 0.50f), 0.30f, 7.5f);
            SpawnRealtimeAccent(lightingRoot, "CorridorDynamicGlow_07", new Vector3(0f, 3.04f, 41f), new Color(0.98f, 0.85f, 0.54f), 0.42f, 7.5f);
            SpawnRealtimeAccent(lightingRoot, "CorridorDynamicGlow_09", new Vector3(0f, 3.04f, 53f), new Color(0.98f, 0.85f, 0.54f), 0.42f, 7.5f);
            SpawnRealtimeAccent(lightingRoot, "ElevatorDynamicGlow", new Vector3(-4.2f, 2.55f, -1.0f), new Color(0.96f, 0.80f, 0.48f), 0.36f, 7.0f);
            SpawnRealtimeAccent(lightingRoot, "StairwellDynamicGlow", new Vector3(0f, 4.70f, 65.6f), new Color(0.95f, 0.76f, 0.46f), 0.36f, 7.5f);
        }

        private static void SpawnRealtimeAccent(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            l.lightmapBakeType = LightmapBakeType.Realtime;
        }
    }
}
