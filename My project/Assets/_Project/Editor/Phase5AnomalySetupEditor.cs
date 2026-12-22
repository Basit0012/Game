using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using EndlessHallway.Anomalies;
using EndlessHallway.Audio;
using EndlessHallway.Director;
using EndlessHallway.Lighting;
using EndlessHallway.Observer;

namespace EndlessHallway.Editor
{
    /// <summary>
    /// Creates all 20 Phase 5 AnomalyDefinition ScriptableObjects, story/anomaly materials
    /// using existing project assets, diegetic decision plaques, and wires NoticeboardPinSystem,
    /// AnomalyManager, LoopManager, and AnomalyDebugOverlay into Hotel_MarrowPoint.
    /// </summary>
    public static class Phase5AnomalySetupEditor
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";
        private const string AnomalySoDir = "Assets/_Project/ScriptableObjects/Anomalies";
        private const string MatDir = "Assets/_Project/Art/Materials";
        private const string StoryRoot = "Assets/_Project/Art/DownloadedAssets/04_Story_Props";
        private const string AudioRoot = "Assets/_Project/Art/DownloadedAssets/08_Audio";

        [MenuItem("Endless Hallway/Phase 5/Setup 20 Anomalies and Pin System")]
        public static void SetupPhase5InOpenScene()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ScenePath)
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            EnsureFolder(AnomalySoDir);

            List<AnomalyDefinition> defs = CreateOrUpdateAll20Definitions();
            Material[] brassLoopMats = CreateOrUpdateBrassLoopMaterials();
            Material plaque241Mat = CreateOrUpdateLitTextureMaterial(
                $"{MatDir}/MAT_Plaque_241.mat",
                $"{StoryRoot}/Room_Numbers/Plaques_Placeholder/Plaque_241.png",
                Color.white, 0.55f, 0.45f);
            Material reportIHaleMat = CreateOrUpdateLitTextureMaterial(
                $"{MatDir}/MAT_Story_IncidentReport_IHale.mat",
                $"{StoryRoot}/Incident_Reports/Papers_Placeholder/Incident_Report_Second_Subject_IHale.png",
                new Color(0.94f, 0.90f, 0.85f, 1f), 0f, 0.14f);
            Material alteredNoticeMat = CreateOrUpdateLitTextureMaterial(
                $"{MatDir}/MAT_Story_Notice_CorridorMemo_Anomalous.mat",
                $"{StoryRoot}/Incident_Reports/Papers_Placeholder/Incident_Report_Second_Subject_IHale.png",
                new Color(0.84f, 0.52f, 0.48f, 1f), 0f, 0.16f);
            Material bloodMarkMat = CreateOrUpdateBloodMarkMaterial();
            Material arachnidMat = CreateOrUpdateArachnidMaterial();

            ClearStaticBatchingOnDynamicStoryProps();

            GameObject systemsRoot = GameObject.Find("--- SYSTEMS ---");
            if (systemsRoot == null)
            {
                systemsRoot = new GameObject("--- SYSTEMS ---");
            }

            Transform existingRoot = systemsRoot.transform.Find("AnomalyAndLoopSystem");
            GameObject systemObj = existingRoot != null ? existingRoot.gameObject : new GameObject("AnomalyAndLoopSystem");
            systemObj.transform.SetParent(systemsRoot.transform, false);

            NoticeboardPinSystem pinSystem = GetOrAdd<NoticeboardPinSystem>(systemObj);
            AnomalyManager anomalyManager = GetOrAdd<AnomalyManager>(systemObj);
            LoopManager loopManager = GetOrAdd<LoopManager>(systemObj);
            AnomalyDebugOverlay debugOverlay = GetOrAdd<AnomalyDebugOverlay>(systemObj);

            ConfigurePinSystemSerialized(pinSystem, alteredNoticeMat, reportIHaleMat, brassLoopMats);
            ConfigureAnomalyManagerSerialized(anomalyManager, pinSystem, defs, plaque241Mat, bloodMarkMat, alteredNoticeMat, reportIHaleMat, arachnidMat);
            ConfigureLoopManagerSerialized(loopManager, anomalyManager, pinSystem);
            ConfigureDebugOverlaySerialized(debugOverlay, loopManager, anomalyManager, pinSystem);

            CreateOrUpdateDecisionPlaques(loopManager);

            var activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[Phase5] Configured all 20 AnomalyDefinitions, NoticeboardPinSystem (11 pins), LoopManager (8 loops), AnomalyManager, decision plaques, and F6 overlay (hidden by default).");
        }

        private static List<AnomalyDefinition> CreateOrUpdateAll20Definitions()
        {
            var specs = new (
                AnomalyId id, string code, string devName, string desc,
                AnomalyDifficulty diff, int minLoop, int maxLoop, float weight, int cd,
                bool majorNarrative, bool corridorReq, FailureConsequenceTier tier, AnomalyId[] excl)[]
            {
                (AnomalyId.Anomaly01_PaintingEyes, "ANOM_01", "Painting Eyes",
                    "The woman in the corridor painting tracks the player camera with subtle eye movement.",
                    AnomalyDifficulty.Subtle, 1, 8, 1.15f, 2, false, true, FailureConsequenceTier.EarlySubtle,
                    new[] { AnomalyId.Anomaly02_PaintingDisappearance, AnomalyId.Anomaly03_WrongPainting }),

                (AnomalyId.Anomaly02_PaintingDisappearance, "ANOM_02", "Painting Disappearance",
                    "The woman with the lamp canvas vanishes while the empty frame remains on the corridor wall.",
                    AnomalyDifficulty.Moderate, 1, 8, 1.0f, 2, false, true, FailureConsequenceTier.EarlySubtle,
                    new[] { AnomalyId.Anomaly01_PaintingEyes, AnomalyId.Anomaly03_WrongPainting }),

                (AnomalyId.Anomaly03_WrongPainting, "ANOM_03", "Wrong Painting",
                    "The original woman with the lamp canvas is replaced with Daniel Reyes' unfamiliar portrait.",
                    AnomalyDifficulty.Moderate, 2, 8, 0.95f, 2, false, true, FailureConsequenceTier.MidEscalation,
                    new[] { AnomalyId.Anomaly01_PaintingEyes, AnomalyId.Anomaly02_PaintingDisappearance }),

                (AnomalyId.Anomaly04_ElevatorOpen, "ANOM_04", "Elevator Open",
                    "Vintage elevator sliding gates stand unexpectedly open in the elevator lobby.",
                    AnomalyDifficulty.Subtle, 1, 8, 1.05f, 2, false, false, FailureConsequenceTier.EarlySubtle,
                    new[] { AnomalyId.Anomaly05_ElevatorLight }),

                (AnomalyId.Anomaly05_ElevatorLight, "ANOM_05", "Elevator Light",
                    "Elevator panel indicators emit an impossible sickly pulsing floor signal.",
                    AnomalyDifficulty.Subtle, 1, 8, 1.0f, 2, false, false, FailureConsequenceTier.EarlySubtle,
                    new[] { AnomalyId.Anomaly04_ElevatorOpen }),

                (AnomalyId.Anomaly06_OpenRoomDoor, "ANOM_06", "Open Room Door",
                    "Room 212 door stands ominously open into the corridor while preserving door interaction.",
                    AnomalyDifficulty.Moderate, 1, 8, 1.1f, 2, false, true, FailureConsequenceTier.EarlySubtle,
                    System.Array.Empty<AnomalyId>()),

                (AnomalyId.Anomaly07_WrongRoomNumber, "ANOM_07", "Wrong Room Number",
                    "Room 214 plaque displays 241 visually while Room 214 retains its internal identity.",
                    AnomalyDifficulty.Subtle, 1, 8, 1.1f, 2, false, true, FailureConsequenceTier.MidEscalation,
                    System.Array.Empty<AnomalyId>()),

                (AnomalyId.Anomaly08_DistantFigure, "ANOM_08", "Distant Figure",
                    "The existing Observer appears silently as a distant silhouette at the corridor far end.",
                    AnomalyDifficulty.Severe, 3, 8, 0.85f, 3, false, true, FailureConsequenceTier.SevereFold,
                    new[] { AnomalyId.Anomaly18_Blackout }),

                (AnomalyId.Anomaly09_MovingChair, "ANOM_09", "Moving Chair",
                    "Lobby lounge chair relocates upright into the corridor entry facing the player.",
                    AnomalyDifficulty.Moderate, 1, 8, 1.0f, 2, false, false, FailureConsequenceTier.EarlySubtle,
                    System.Array.Empty<AnomalyId>()),

                (AnomalyId.Anomaly10_MissingFurniture, "ANOM_10", "Missing Furniture",
                    "Corridor console table and tabletop items unexpectedly vanish from the East wall.",
                    AnomalyDifficulty.Subtle, 1, 8, 1.05f, 2, false, true, FailureConsequenceTier.EarlySubtle,
                    System.Array.Empty<AnomalyId>()),

                (AnomalyId.Anomaly11_WrongWallpaper, "ANOM_11", "Wrong Wallpaper",
                    "One selected corridor segment shifts to dark mold-stained wallpaper.",
                    AnomalyDifficulty.Subtle, 2, 8, 0.95f, 2, false, true, FailureConsequenceTier.MidEscalation,
                    System.Array.Empty<AnomalyId>()),

                (AnomalyId.Anomaly12_BloodMark, "ANOM_12", "Blood Mark",
                    "A subtle dried dark mark appears flush along the corridor East wall.",
                    AnomalyDifficulty.Moderate, 2, 8, 0.95f, 2, false, true, FailureConsequenceTier.MidEscalation,
                    System.Array.Empty<AnomalyId>()),

                (AnomalyId.Anomaly13_NoticeboardChange, "ANOM_13", "Noticeboard Change",
                    "One pinned note on the repaired lobby corkboard swaps to an altered corridor document.",
                    AnomalyDifficulty.Subtle, 2, 8, 0.95f, 2, false, false, FailureConsequenceTier.MidEscalation,
                    new[] { AnomalyId.Anomaly14_MissingPin, AnomalyId.Anomaly15_ExtraPin }),

                (AnomalyId.Anomaly14_MissingPin, "ANOM_14", "Missing Pin",
                    "One of the 11 original push pins disappears from the lobby noticeboard.",
                    AnomalyDifficulty.Subtle, 1, 8, 1.0f, 2, false, false, FailureConsequenceTier.EarlySubtle,
                    new[] { AnomalyId.Anomaly13_NoticeboardChange, AnomalyId.Anomaly15_ExtraPin }),

                (AnomalyId.Anomaly15_ExtraPin, "ANOM_15", "Extra Pin",
                    "A twelfth red push pin appears unexpectedly on the lobby noticeboard as a narrative omen.",
                    AnomalyDifficulty.Severe, 3, 8, 0.90f, 3, true, false, FailureConsequenceTier.MidEscalation,
                    new[] { AnomalyId.Anomaly13_NoticeboardChange, AnomalyId.Anomaly14_MissingPin }),

                (AnomalyId.Anomaly16_Wheelchair, "ANOM_16", "Wheelchair",
                    "The vintage wheelchair relocates into a new corridor position facing South.",
                    AnomalyDifficulty.Moderate, 2, 8, 1.0f, 2, false, true, FailureConsequenceTier.MidEscalation,
                    System.Array.Empty<AnomalyId>()),

                (AnomalyId.Anomaly17_RollingCan, "ANOM_17", "Rolling Can",
                    "The rusted tin can tips onto its side and rolls smoothly across the corridor floor.",
                    AnomalyDifficulty.Moderate, 2, 8, 0.95f, 2, false, true, FailureConsequenceTier.MidEscalation,
                    System.Array.Empty<AnomalyId>()),

                (AnomalyId.Anomaly18_Blackout, "ANOM_18", "Blackout",
                    "Corridor lighting fails through LightingController after an AudioManager silence drop.",
                    AnomalyDifficulty.Severe, 3, 8, 0.80f, 4, true, true, FailureConsequenceTier.SevereFold,
                    new[] { AnomalyId.Anomaly08_DistantFigure }),

                (AnomalyId.Anomaly19_Arachnid, "ANOM_19", "Arachnid",
                    "A dark articulated arachnid silhouette scurries rapidly up the corridor wall into shadow.",
                    AnomalyDifficulty.Moderate, 3, 8, 0.85f, 3, false, true, FailureConsequenceTier.MidEscalation,
                    System.Array.Empty<AnomalyId>()),

                (AnomalyId.Anomaly20_IncidentReportRewrite, "ANOM_20", "Incident Report Rewrite",
                    "The Reception Incident Report adds Second subject: I. Hale without breaking interaction.",
                    AnomalyDifficulty.Severe, 3, 8, 0.90f, 3, true, false, FailureConsequenceTier.SevereFold,
                    System.Array.Empty<AnomalyId>())
            };

            List<AnomalyDefinition> result = new List<AnomalyDefinition>();
            for (int i = 0; i < specs.Length; i++)
            {
                var s = specs[i];
                string assetName = $"{s.code}_{s.devName.Replace(" ", string.Empty)}.asset";
                string path = $"{AnomalySoDir}/{assetName}";
                AnomalyDefinition asset = AssetDatabase.LoadAssetAtPath<AnomalyDefinition>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<AnomalyDefinition>();
                    AssetDatabase.CreateAsset(asset, path);
                }

                asset.Configure(
                    s.id, s.code, s.devName, s.desc, s.diff,
                    s.minLoop, s.maxLoop, s.weight, s.cd,
                    s.majorNarrative, s.corridorReq, s.tier, s.excl);
                EditorUtility.SetDirty(asset);
                result.Add(asset);
            }

            return result;
        }

        private static Material[] CreateOrUpdateBrassLoopMaterials()
        {
            Material[] mats = new Material[8];
            for (int i = 0; i < 8; i++)
            {
                string texPath = $"{StoryRoot}/Noticeboard/Brass_Counter_Plate_Placeholder/Brass_Plate_Loop_{i + 1}.png";
                string matPath = $"{MatDir}/MAT_Story_BrassPlate_Loop_{i + 1}.mat";
                mats[i] = CreateOrUpdateLitTextureMaterial(matPath, texPath, new Color(0.88f, 0.78f, 0.56f, 1f), 0.72f, 0.45f);
            }
            return mats;
        }

        private static Material CreateOrUpdateLitTextureMaterial(
            string matPath,
            string texPath,
            Color tint,
            float metallic,
            float smoothness)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = lit;
            }

            mat.SetColor("_BaseColor", tint);
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateBloodMarkMaterial()
        {
            string matPath = $"{MatDir}/MAT_Anomaly_BloodMark.mat";
            Material source = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/MAT_WaterStainDecal.mat");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (source != null)
            {
                mat.shader = source.shader;
                mat.CopyPropertiesFromMaterial(source);
            }

            mat.SetColor("_BaseColor", new Color(0.26f, 0.025f, 0.02f, 0.90f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateArachnidMaterial()
        {
            string matPath = $"{MatDir}/MAT_Anomaly_Arachnid.mat";
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = lit;
            }

            mat.SetColor("_BaseColor", new Color(0.03f, 0.025f, 0.025f, 1f));
            mat.SetFloat("_Metallic", 0.25f);
            mat.SetFloat("_Smoothness", 0.62f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ClearStaticBatchingOnDynamicStoryProps()
        {
            string[] dynamicPropNames =
            {
                "WomanWithLamp_Canvas",
                "Plaque_214",
                "BrassCounterPlate",
                "CorkNote_1", "CorkNote_2", "CorkNote_3", "CorkNote_4",
                "CorkPin_01", "CorkPin_02", "CorkPin_03", "CorkPin_04", "CorkPin_05", "CorkPin_06",
                "CorkPin_07", "CorkPin_08", "CorkPin_09", "CorkPin_10", "CorkPin_11"
            };

            for (int i = 0; i < dynamicPropNames.Length; i++)
            {
                GameObject go = GameObject.Find(dynamicPropNames[i]);
                if (go == null) continue;
                var flags = GameObjectUtility.GetStaticEditorFlags(go);
                if ((flags & StaticEditorFlags.BatchingStatic) != 0)
                {
                    GameObjectUtility.SetStaticEditorFlags(go, flags & ~StaticEditorFlags.BatchingStatic);
                    EditorUtility.SetDirty(go);
                }
            }

            GameObject seg14 = GameObject.Find("CorridorSegment_Door_14");
            if (seg14 != null)
            {
                foreach (MeshRenderer mr in seg14.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!mr.name.StartsWith("Wall_")) continue;
                    var flags = GameObjectUtility.GetStaticEditorFlags(mr.gameObject);
                    if ((flags & StaticEditorFlags.BatchingStatic) != 0)
                    {
                        GameObjectUtility.SetStaticEditorFlags(mr.gameObject, flags & ~StaticEditorFlags.BatchingStatic);
                        EditorUtility.SetDirty(mr.gameObject);
                    }
                }
            }
        }

        private static void ConfigurePinSystemSerialized(
            NoticeboardPinSystem pinSystem,
            Material alteredNoticeMat,
            Material rewrittenReportMat,
            Material[] brassLoopMats)
        {
            SerializedObject so = new SerializedObject(pinSystem);

            SerializedProperty pinsProp = so.FindProperty("originalPins");
            pinsProp.ClearArray();
            for (int i = 1; i <= NoticeboardPinSystem.BaselinePinCount; i++)
            {
                GameObject pinGo = GameObject.Find($"CorkPin_{i:00}");
                pinsProp.InsertArrayElementAtIndex(i - 1);
                pinsProp.GetArrayElementAtIndex(i - 1).objectReferenceValue = pinGo;
            }

            SerializedProperty notesProp = so.FindProperty("noteRenderers");
            SerializedProperty origNoteMatsProp = so.FindProperty("originalNoteMaterials");
            notesProp.arraySize = 4;
            origNoteMatsProp.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                GameObject noteGo = GameObject.Find($"CorkNote_{i + 1}");
                MeshRenderer mr = noteGo != null ? noteGo.GetComponent<MeshRenderer>() : null;
                notesProp.GetArrayElementAtIndex(i).objectReferenceValue = mr;
                origNoteMatsProp.GetArrayElementAtIndex(i).objectReferenceValue = mr != null ? mr.sharedMaterial : null;
            }

            so.FindProperty("alteredCorridorNoteMaterial").objectReferenceValue = alteredNoticeMat;
            so.FindProperty("pushPinPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{StoryRoot}/Noticeboard/Push_Pin/source/Push Pin - Export - Sketchfab.fbx");
            so.FindProperty("redPinHeadMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/MAT_PushPin_Head_Red.mat");
            so.FindProperty("steelPinShaftMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/MAT_PushPin_Steel.mat");

            GameObject repGo = GameObject.Find("IncidentReport_Claim4471M");
            MeshRenderer repMr = repGo != null ? repGo.GetComponent<MeshRenderer>() : null;
            so.FindProperty("incidentReportProp").objectReferenceValue = repGo != null ? repGo.GetComponent<EndlessHallway.Interaction.InspectableProp>() : null;
            so.FindProperty("incidentReportRenderer").objectReferenceValue = repMr;
            so.FindProperty("originalIncidentReportMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/MAT_Story_IncidentReport.mat");
            so.FindProperty("rewrittenIncidentReportMaterial").objectReferenceValue = rewrittenReportMat;

            GameObject plateGo = GameObject.Find("BrassCounterPlate");
            so.FindProperty("brassCounterPlateRenderer").objectReferenceValue = plateGo != null ? plateGo.GetComponent<MeshRenderer>() : null;
            SerializedProperty brassProp = so.FindProperty("brassLoopMaterials");
            brassProp.arraySize = 8;
            for (int i = 0; i < 8; i++)
            {
                brassProp.GetArrayElementAtIndex(i).objectReferenceValue = brassLoopMats[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pinSystem);
        }

        private static void ConfigureAnomalyManagerSerialized(
            AnomalyManager mgr,
            NoticeboardPinSystem pinSystem,
            List<AnomalyDefinition> defs,
            Material plaque241Mat,
            Material bloodMarkMat,
            Material alteredNoticeMat,
            Material reportIHaleMat,
            Material arachnidMat)
        {
            SerializedObject so = new SerializedObject(mgr);

            SerializedProperty defsProp = so.FindProperty("definitions");
            defsProp.ClearArray();
            for (int i = 0; i < defs.Count; i++)
            {
                defsProp.InsertArrayElementAtIndex(i);
                defsProp.GetArrayElementAtIndex(i).objectReferenceValue = defs[i];
            }

            so.FindProperty("minNoAnomalyProbability").floatValue = 0.35f;
            so.FindProperty("earlyLoopNoAnomalyProbability").floatValue = 0.42f;
            so.FindProperty("noticeboardPinSystem").objectReferenceValue = pinSystem;
            so.FindProperty("observerAI").objectReferenceValue = Object.FindFirstObjectByType<ObserverAI>();
            so.FindProperty("audioManager").objectReferenceValue = Object.FindFirstObjectByType<AudioManager>();
            so.FindProperty("lightingController").objectReferenceValue = Object.FindFirstObjectByType<LightingController>();
            so.FindProperty("cameraHorrorController").objectReferenceValue = Object.FindFirstObjectByType<CameraHorrorController>();

            Camera mainCam = Camera.main;
            var fps = Object.FindFirstObjectByType<EndlessHallway.Player.FirstPersonController>();
            so.FindProperty("playerTransform").objectReferenceValue = fps != null ? fps.transform : (mainCam != null ? mainCam.transform : null);
            so.FindProperty("playerCamera").objectReferenceValue = mainCam;

            so.FindProperty("alternatePortraitMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/MAT_Story_DanielPortrait.mat");
            so.FindProperty("wrongPlaque241Material").objectReferenceValue = plaque241Mat;
            so.FindProperty("wrongWallpaperMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/MAT_MoldWallpaper.mat");
            so.FindProperty("bloodMarkMaterial").objectReferenceValue = bloodMarkMat;
            so.FindProperty("alteredNoticeMaterial").objectReferenceValue = alteredNoticeMat;
            so.FindProperty("rewrittenReportMaterial").objectReferenceValue = reportIHaleMat;
            so.FindProperty("arachnidMaterial").objectReferenceValue = arachnidMat;
            so.FindProperty("pushPinPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"{StoryRoot}/Noticeboard/Push_Pin/source/Push Pin - Export - Sketchfab.fbx");
            so.FindProperty("pushPinRedMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/MAT_PushPin_Head_Red.mat");
            so.FindProperty("pushPinSteelMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/MAT_PushPin_Steel.mat");
            so.FindProperty("canRollClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioRoot}/Horror/Kenney_Impact_Sounds/Audio/impactMetal_light_002.ogg");
            so.FindProperty("arachnidRustleClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioRoot}/Horror/Book_Page_Flips/pageturn_0.wav");

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mgr);
        }

        private static void ConfigureLoopManagerSerialized(
            LoopManager loopMgr,
            AnomalyManager anomalyMgr,
            NoticeboardPinSystem pinSystem)
        {
            SerializedObject so = new SerializedObject(loopMgr);
            so.FindProperty("anomalyManager").objectReferenceValue = anomalyMgr;
            so.FindProperty("noticeboardPinSystem").objectReferenceValue = pinSystem;
            so.FindProperty("tensionDirector").objectReferenceValue = Object.FindFirstObjectByType<TensionDirector>();
            so.FindProperty("observerAI").objectReferenceValue = Object.FindFirstObjectByType<ObserverAI>();
            so.FindProperty("audioManager").objectReferenceValue = Object.FindFirstObjectByType<AudioManager>();
            so.FindProperty("lightingController").objectReferenceValue = Object.FindFirstObjectByType<LightingController>();
            so.FindProperty("cameraHorrorController").objectReferenceValue = Object.FindFirstObjectByType<CameraHorrorController>();
            var fps = Object.FindFirstObjectByType<EndlessHallway.Player.FirstPersonController>();
            so.FindProperty("playerRoot").objectReferenceValue = fps != null ? fps.transform : null;
            so.FindProperty("enableMovementDecisionThresholds").boolValue = true;
            so.FindProperty("autoStartFirstLoop").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(loopMgr);
        }

        private static void ConfigureDebugOverlaySerialized(
            AnomalyDebugOverlay overlay,
            LoopManager loopMgr,
            AnomalyManager anomalyMgr,
            NoticeboardPinSystem pinSystem)
        {
            SerializedObject so = new SerializedObject(overlay);
            so.FindProperty("loopManager").objectReferenceValue = loopMgr;
            so.FindProperty("anomalyManager").objectReferenceValue = anomalyMgr;
            so.FindProperty("noticeboardSystem").objectReferenceValue = pinSystem;
            so.FindProperty("showOverlay").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(overlay);
        }

        private static void CreateOrUpdateDecisionPlaques(LoopManager loopManager)
        {
            GameObject propsRoot = GameObject.Find("--- PROPS ---");
            if (propsRoot == null) return;

            Material brassMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/MAT_BrushedBrass.mat");

            BuildSinglePlaque(
                propsRoot.transform,
                "DecisionPlaque_GoBack",
                new Vector3(2.55f, 1.42f, 1.92f),
                new Vector3(0.42f, 0.24f, 0.03f),
                brassMat,
                LoopDecision.GoBack,
                loopManager,
                "Go Back (Something has changed)");

            // Go On is the lobby elevator ride (ElevatorLoopTransit). The staircase is scenery, so the
            // old Go On plaque at the stair foot is removed if an older scene still has it.
            Transform oldGoOn = propsRoot.transform.Find("DecisionPlaque_GoOn");
            if (oldGoOn != null)
            {
                Object.DestroyImmediate(oldGoOn.gameObject);
            }
        }

        private static void BuildSinglePlaque(
            Transform parent,
            string name,
            Vector3 worldPos,
            Vector3 scale,
            Material mat,
            LoopDecision decision,
            LoopManager loopMgr,
            string prompt)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = scale;

            if (mat != null)
            {
                go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }

            LoopDecisionInteractable comp = GetOrAdd<LoopDecisionInteractable>(go);
            comp.Configure(decision, loopMgr, prompt);
            EditorUtility.SetDirty(go);
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            return comp != null ? comp : go.AddComponent<T>();
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string parent = Path.GetDirectoryName(folderPath).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folderPath));
        }
    }
}
