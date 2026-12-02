using System.Collections.Generic;
using EndlessHallway.Anomalies;
using EndlessHallway.Audio;
using EndlessHallway.Cinematics;
using EndlessHallway.Interaction;
using EndlessHallway.Lighting;
using EndlessHallway.Observer;
using EndlessHallway.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace EndlessHallway.Editor
{
    /// <summary>
    /// Idempotent editor setup for the hybrid Blender + Unity opening cinematic sequence.
    /// Imports MarrowPoint_Exterior.fbx materials using existing 2K URP textures, places the
    /// 1974 exterior stage, authors investigation evidence props, builds all camera anchors,
    /// and wires CinematicIntroDirector + MainMenuController cleanly into Hotel_MarrowPoint.
    /// </summary>
    public static class OpeningCinematicSetupEditor
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";
        private const string OpeningDir = "Assets/_Project/Art/Cinematics/Opening";
        private const string OpeningMatDir = OpeningDir + "/Materials";
        private const string ExteriorFbxPath = OpeningDir + "/MarrowPoint_Exterior.fbx";
        private const string ArtBase = "Assets/_Project/Art/DownloadedAssets";
        private const string AudioBase = ArtBase + "/08_Audio";
        private static readonly Vector3 ExteriorOrigin = new Vector3(0f, 0f, -150f);

        public static void SetupOpeningCinematic()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            GameObject systemsRoot = GameObject.Find("--- SYSTEMS ---");
            GameObject environmentRoot = GameObject.Find("--- ENVIRONMENT ---");
            GameObject playerRoot = GameObject.Find("Player");
            Camera mainCamera = Camera.main;

            if (systemsRoot == null || environmentRoot == null || playerRoot == null || mainCamera == null)
            {
                Debug.LogError("[OpeningSetup] Required Hotel_MarrowPoint scene objects are missing.");
                return;
            }

            FirstPersonController playerController = Object.FindFirstObjectByType<FirstPersonController>();
            PlayerInteraction playerInteraction = Object.FindFirstObjectByType<PlayerInteraction>();
            CameraHorrorController cameraHorror = Object.FindFirstObjectByType<CameraHorrorController>();
            LoopManager loopManager = Object.FindFirstObjectByType<LoopManager>();
            AudioManager audioManager = Object.FindFirstObjectByType<AudioManager>();
            ObserverAI observerAI = Object.FindFirstObjectByType<ObserverAI>();

            EnsureFolder(OpeningMatDir);
            Dictionary<string, Material> matMap = BuildExteriorMaterials();

            GameObject exteriorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ExteriorFbxPath);
            if (exteriorPrefab == null)
            {
                Debug.LogError($"[OpeningSetup] Exported Blender FBX not found at {ExteriorFbxPath}.");
                return;
            }

            // 1. Place Blender Exterior Stage at z = -150 (completely isolated from Lobby/Corridor)
            Transform oldExterior = environmentRoot.transform.Find("Cinematic_MarrowPointExterior");
            if (oldExterior != null)
            {
                Object.DestroyImmediate(oldExterior.gameObject);
            }

            GameObject exteriorStage = new GameObject("Cinematic_MarrowPointExterior");
            exteriorStage.transform.SetParent(environmentRoot.transform, false);
            exteriorStage.transform.position = ExteriorOrigin;

            GameObject buildingInstance = (GameObject)PrefabUtility.InstantiatePrefab(exteriorPrefab, exteriorStage.transform);
            buildingInstance.name = "MarrowPoint_Exterior_Model";
            buildingInstance.transform.localPosition = Vector3.zero;
            buildingInstance.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            buildingInstance.transform.localScale = Vector3.one;

            ApplyMaterialsBySlotName(buildingInstance, matMap);
            BuildExteriorLightsAndBackdrop(exteriorStage.transform);

            // 2. Evidence Props on Reception Desk alongside IncidentReport_Claim4471M (3.60, 0.79, -8.45)
            GameObject evidenceRoot = BuildEvidenceProps(environmentRoot.transform);

            // 3. Author CinematicDirector + MainMenu + Camera Anchors
            Transform cinematicRoot = GetOrCreateChild(systemsRoot.transform, "OpeningCinematic");
            CinematicIntroDirector director = GetOrAdd<CinematicIntroDirector>(cinematicRoot.gameObject);
            MainMenuController mainMenu = GetOrAdd<MainMenuController>(cinematicRoot.gameObject);

            AudioSource cinematicAudioSource = GetOrAdd<AudioSource>(cinematicRoot.gameObject);
            cinematicAudioSource.playOnAwake = false;
            cinematicAudioSource.spatialBlend = 0f;

            Transform anchorsRoot = GetOrCreateChild(cinematicRoot, "Anchors");
            Transform menuCamAnchor = CreateAnchor(
                anchorsRoot, "MainMenu_CameraAnchor",
                new Vector3(3.6f, 2.15f, -166.8f),
                new Vector3(0.0f, 4.45f, -150.0f));

            Transform s1Start = CreateAnchor(
                anchorsRoot, "Shot1_ExteriorWide",
                new Vector3(5.2f, 2.05f, -169.5f),
                new Vector3(-0.6f, 5.45f, -150.0f));
            Transform s1End = CreateAnchor(
                anchorsRoot, "Shot1_ExteriorApproach",
                new Vector3(-2.1f, 2.25f, -159.4f),
                new Vector3(0.0f, 3.65f, -150.2f));
            Transform s2End = CreateAnchor(
                anchorsRoot, "Shot2_SignageClose",
                new Vector3(0.0f, 2.55f, -152.95f),
                new Vector3(0.0f, 3.10f, -149.75f));

            Transform s3Start = CreateAnchor(
                anchorsRoot, "Shot3_LobbyStart",
                new Vector3(2.2f, 1.72f, -10.4f),
                new Vector3(-3.2f, 1.55f, -2.5f));
            Transform s3End = CreateAnchor(
                anchorsRoot, "Shot3_ElevatorHold",
                new Vector3(-2.35f, 1.60f, -1.65f),
                new Vector3(-6.0f, 1.48f, -1.0f));

            Transform s4Start = CreateAnchor(
                anchorsRoot, "Shot4_EvidenceStart",
                new Vector3(2.55f, 1.45f, -9.85f),
                new Vector3(3.48f, 0.82f, -8.42f));
            Transform s4End = CreateAnchor(
                anchorsRoot, "Shot4_EvidenceClose",
                new Vector3(3.32f, 1.24f, -8.92f),
                new Vector3(3.46f, 0.80f, -8.38f));

            Transform s5Start = CreateAnchor(
                anchorsRoot, "Shot5_NoticeboardStart",
                new Vector3(-3.45f, 1.72f, -0.35f),
                new Vector3(-4.02f, 1.69f, 1.90f));
            Transform s5End = CreateAnchor(
                anchorsRoot, "Shot5_NoticeboardClose",
                new Vector3(-4.02f, 1.69f, 0.90f),
                new Vector3(-4.02f, 1.69f, 1.90f));

            Transform s6Start = CreateAnchor(
                anchorsRoot, "Shot6_CorridorStart",
                new Vector3(0.0f, 1.66f, 3.2f),
                new Vector3(0.0f, 1.52f, 36.5f));
            Transform s6End = CreateAnchor(
                anchorsRoot, "Shot6_CorridorPush",
                new Vector3(0.0f, 1.56f, 15.0f),
                new Vector3(0.0f, 1.45f, 36.5f));

            Light[] corridorFlickerLights = CollectLights(
                "CorridorLight_01", "CorridorLight_03", "CorridorSconceLight_8", "CorridorSconceLight_20");

            CinematicIntroDirector.Shot[] shots = new[]
            {
                new CinematicIntroDirector.Shot
                {
                    startAnchor = s1Start,
                    anchor = s1End,
                    seconds = 7.4f,
                    startFieldOfView = 52f,
                    fieldOfView = 46f,
                    cutFadeOnEntry = false,
                    usesExteriorStage = true,
                    fogDensityOverride = 0.010f
                },
                new CinematicIntroDirector.Shot
                {
                    startAnchor = s1End,
                    anchor = s2End,
                    seconds = 7.2f,
                    startFieldOfView = 46f,
                    fieldOfView = 39f,
                    cutFadeOnEntry = false,
                    usesExteriorStage = true,
                    fogDensityOverride = 0.008f
                },
                new CinematicIntroDirector.Shot
                {
                    startAnchor = s3Start,
                    anchor = s3End,
                    seconds = 7.4f,
                    startFieldOfView = 52f,
                    fieldOfView = 46f,
                    cutFadeOnEntry = true,
                    usesExteriorStage = false,
                    fogDensityOverride = -1f
                },
                new CinematicIntroDirector.Shot
                {
                    startAnchor = s4Start,
                    anchor = s4End,
                    seconds = 6.2f,
                    startFieldOfView = 46f,
                    fieldOfView = 38f,
                    cutFadeOnEntry = true,
                    usesExteriorStage = false,
                    fogDensityOverride = -1f
                },
                new CinematicIntroDirector.Shot
                {
                    startAnchor = s5Start,
                    anchor = s5End,
                    seconds = 6.2f,
                    startFieldOfView = 46f,
                    fieldOfView = 40f,
                    cutFadeOnEntry = true,
                    usesExteriorStage = false,
                    fogDensityOverride = -1f
                },
                new CinematicIntroDirector.Shot
                {
                    startAnchor = s6Start,
                    anchor = s6End,
                    seconds = 8.4f,
                    startFieldOfView = 54f,
                    fieldOfView = 40f,
                    cutFadeOnEntry = true,
                    flickerLights = corridorFlickerLights,
                    usesExteriorStage = false,
                    fogDensityOverride = 0.040f
                }
            };

            Transform lobbyAudioAnchor = CreateAnchor(anchorsRoot, "CueAnchor_Lobby", new Vector3(0f, 1.5f, -6f), Vector3.zero);
            Transform elevatorAudioAnchor = CreateAnchor(anchorsRoot, "CueAnchor_Elevator", new Vector3(-6f, 1.5f, -1f), Vector3.zero);
            Transform deskAudioAnchor = CreateAnchor(anchorsRoot, "CueAnchor_Desk", new Vector3(3.6f, 1.0f, -8.4f), Vector3.zero);
            Transform corridorAudioAnchor = CreateAnchor(anchorsRoot, "CueAnchor_Corridor", new Vector3(0f, 1.5f, 18f), Vector3.zero);

            CinematicIntroDirector.TimedCue[] cues = new[]
            {
                MakeCue(0.4f, "Ambience/Ambient_Horror/ambient_horror_0.ogg", 0.34f, 0.90f, null),
                MakeCue(6.8f, "Footsteps/Kenney_RPG_Audio/Audio/creak1.ogg", 0.42f, 0.85f, null),
                MakeCue(10.8f, "Ambience/Kenney_SciFi_Sounds/Audio/computerNoise_000.ogg", 0.25f, 0.58f, null),
                MakeCue(15.2f, "Footsteps/Kenney_RPG_Audio/Audio/creak3.ogg", 0.50f, 0.88f, null),
                MakeCue(17.8f, "Elevator/Kenney_Interface_Sounds/Audio/bong_001.ogg", 0.50f, 0.92f, elevatorAudioAnchor),
                MakeCue(20.6f, "Horror/Kenney_Impact_Sounds/Audio/impactMetal_heavy_001.ogg", 0.55f, 0.82f, elevatorAudioAnchor),
                MakeCue(25.2f, "Horror/Book_Page_Flips/book_flip.4.ogg", 0.55f, 0.95f, deskAudioAnchor),
                MakeCue(30.8f, "Horror/Book_Page_Flips/book_flip.1.ogg", 0.50f, 0.95f, lobbyAudioAnchor),
                MakeCue(36.2f, "Ambience/OGA_Ghostly_Humming/ghostly_humming.ogg", 0.42f, 0.95f, corridorAudioAnchor),
                MakeCue(41.8f, "Horror/OGA_Vocal_Samples/whisper_2.ogg", 0.38f, 0.90f, null),
                MakeCue(44.2f, "Horror/Kenney_Impact_Sounds/Audio/impactBell_heavy_000.ogg", 0.72f, 0.85f, null)
            };

            CinematicIntroDirector.WhisperLine[] whispers = new[]
            {
                new CinematicIntroDirector.WhisperLine
                {
                    atSeconds = 25.4f,
                    durationSeconds = 4.6f,
                    text = "October 1974. Daniel Reyes checked into 4B. His ledger file was never closed."
                }
            };

            AudioClip windBed = LoadAudio("Ambience/OGA_Wind/wind1.wav");
            AudioClip narrationClip = LoadAudio("Horror/OGA_Vocal_Samples/whisper_1.ogg");

            Behaviour[] disableDuringIntro = new Behaviour[]
            {
                playerController,
                playerInteraction,
                cameraHorror
            };

            director.ConfigureRuntime(
                mainCamera,
                shots,
                cues,
                whispers,
                cinematicAudioSource,
                windBed,
                narrationClip,
                exteriorStage,
                evidenceRoot,
                disableDuringIntro);

            SerializedObject dirSo = new SerializedObject(director);
            dirSo.FindProperty("playOnStart").boolValue = false;
            dirSo.FindProperty("allowEscapeToSkip").boolValue = true;
            dirSo.FindProperty("openingBlackSeconds").floatValue = 1.6f;
            dirSo.FindProperty("titleAtSeconds").floatValue = 44.4f;
            dirSo.FindProperty("titleHoldSeconds").floatValue = 4.2f;
            dirSo.FindProperty("closingFadeSeconds").floatValue = 1.2f;
            dirSo.FindProperty("playerController").objectReferenceValue = playerController;
            dirSo.FindProperty("playerInteraction").objectReferenceValue = playerInteraction;
            dirSo.FindProperty("cameraHorrorController").objectReferenceValue = cameraHorror;
            dirSo.FindProperty("loopManager").objectReferenceValue = loopManager;
            dirSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            dirSo.FindProperty("observerAI").objectReferenceValue = observerAI;
            dirSo.FindProperty("observerCorridorPosition").vector3Value = new Vector3(0f, 0.05f, 36.5f);
            dirSo.FindProperty("observerVisibleAtSeconds").floatValue = 35.8f;
            dirSo.ApplyModifiedPropertiesWithoutUndo();

            mainMenu.ConfigureRuntime(menuCamAnchor, mainCamera, director);
            SerializedObject menuSo = new SerializedObject(mainMenu);
            menuSo.FindProperty("showMenuOnGameStart").boolValue = true;
            menuSo.FindProperty("playerController").objectReferenceValue = playerController;
            menuSo.FindProperty("playerInteraction").objectReferenceValue = playerInteraction;
            menuSo.FindProperty("cameraHorrorController").objectReferenceValue = cameraHorror;
            menuSo.FindProperty("loopManager").objectReferenceValue = loopManager;
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            MainMenuSetupHelper.BuildAndBindMainMenu(systemsRoot.transform, cinematicRoot, mainMenu);

            exteriorStage.SetActive(false);
            evidenceRoot.SetActive(false);

            EditorUtility.SetDirty(director);
            EditorUtility.SetDirty(mainMenu);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();

            Debug.Log("[OpeningSetup] Blender exterior, Main Menu, and CinematicIntroDirector wired and saved cleanly.");
        }

        private static GameObject BuildEvidenceProps(Transform envRoot)
        {
            Transform old = envRoot.Find("Cinematic_EvidenceProps");
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            GameObject root = new GameObject("Cinematic_EvidenceProps");
            root.transform.SetParent(envRoot, false);

            Material brassMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/MAT_BrushedBrass.mat");
            Material portraitMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/MAT_Story_DanielPortrait.mat");
            Material noteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/MAT_Story_Notice_IHale.mat");
            Material woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/MAT_DarkWoodTrim.mat");

            // Framed photograph of Daniel Reyes lying on the reception counter beside Claim 4471-M
            GameObject frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            frame.name = "Cinematic_DanielPhotoFrame";
            frame.transform.SetParent(root.transform, false);
            frame.transform.position = new Vector3(3.14f, 0.80f, -8.34f);
            frame.transform.rotation = Quaternion.Euler(0f, -18f, 0f);
            frame.transform.localScale = new Vector3(0.32f, 0.025f, 0.40f);
            Object.DestroyImmediate(frame.GetComponent<Collider>());
            frame.GetComponent<Renderer>().sharedMaterial = brassMat;

            GameObject photo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            photo.name = "Cinematic_DanielPhoto";
            photo.transform.SetParent(frame.transform, false);
            photo.transform.localPosition = new Vector3(0f, 0.56f, 0f);
            photo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            photo.transform.localScale = new Vector3(0.84f, 0.86f, 1f);
            Object.DestroyImmediate(photo.GetComponent<Collider>());
            photo.GetComponent<Renderer>().sharedMaterial = portraitMat != null ? portraitMat : noteMat;

            // Investigator notebook & loose sheet on opposite corner of desk
            GameObject notebook = GameObject.CreatePrimitive(PrimitiveType.Cube);
            notebook.name = "Cinematic_ImogenNotebook";
            notebook.transform.SetParent(root.transform, false);
            notebook.transform.position = new Vector3(3.96f, 0.805f, -8.25f);
            notebook.transform.rotation = Quaternion.Euler(0f, 14f, 0f);
            notebook.transform.localScale = new Vector3(0.28f, 0.03f, 0.36f);
            Object.DestroyImmediate(notebook.GetComponent<Collider>());
            notebook.GetComponent<Renderer>().sharedMaterial = woodMat;

            GameObject looseSheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
            looseSheet.name = "Cinematic_LooseCaseSheet";
            looseSheet.transform.SetParent(root.transform, false);
            looseSheet.transform.position = new Vector3(3.86f, 0.822f, -8.38f);
            looseSheet.transform.rotation = Quaternion.Euler(90f, 26f, 0f);
            looseSheet.transform.localScale = new Vector3(0.24f, 0.30f, 1f);
            Object.DestroyImmediate(looseSheet.GetComponent<Collider>());
            looseSheet.GetComponent<Renderer>().sharedMaterial = noteMat;

            // Brass investigator torch resting angled toward the evidence
            GameObject torch = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            torch.name = "Cinematic_BrassFlashlight";
            torch.transform.SetParent(root.transform, false);
            torch.transform.position = new Vector3(3.26f, 0.815f, -8.68f);
            torch.transform.rotation = Quaternion.Euler(90f, 38f, 0f);
            torch.transform.localScale = new Vector3(0.045f, 0.14f, 0.045f);
            Object.DestroyImmediate(torch.GetComponent<Collider>());
            torch.GetComponent<Renderer>().sharedMaterial = brassMat;

            return root;
        }

        private static void BuildExteriorLightsAndBackdrop(Transform exteriorRoot)
        {
            GameObject backdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
            backdrop.name = "Exterior_NightSkyBackdrop";
            backdrop.transform.SetParent(exteriorRoot, false);
            backdrop.transform.localPosition = new Vector3(0f, 18f, 16f);
            backdrop.transform.localRotation = Quaternion.identity;
            backdrop.transform.localScale = new Vector3(140f, 80f, 1f);
            Object.DestroyImmediate(backdrop.GetComponent<Collider>());
            backdrop.GetComponent<Renderer>().sharedMaterial = CreateOrUpdateUnlit(
                "MAT_Opening_NightSky", new Color(0.015f, 0.020f, 0.032f, 1f));

            AddSpotLight(exteriorRoot, "Exterior_MoonKeyLight",
                new Vector3(11f, 18f, -22f), new Vector3(0f, 5f, 0f),
                new Color(0.62f, 0.74f, 0.98f), 460f, 75f, 78f);

            AddPointLight(exteriorRoot, "Exterior_StreetLampLight",
                new Vector3(-4.12f, 4.60f, -4.55f),
                new Color(1.0f, 0.72f, 0.38f), 18f, 18f);

            AddPointLight(exteriorRoot, "Exterior_SconceLight_L",
                new Vector3(-2.50f, 2.28f, -0.45f),
                new Color(1.0f, 0.68f, 0.32f), 7.5f, 9f);

            AddPointLight(exteriorRoot, "Exterior_SconceLight_R",
                new Vector3(2.50f, 2.28f, -0.45f),
                new Color(1.0f, 0.68f, 0.32f), 7.5f, 9f);

            AddPointLight(exteriorRoot, "Exterior_MarqueeSoffitLight",
                new Vector3(0f, 3.22f, -1.05f),
                new Color(1.0f, 0.76f, 0.46f), 6.5f, 8f);

            AddPointLight(exteriorRoot, "Exterior_Room4BWindowGlow",
                new Vector3(-5.80f, 11.55f, -0.40f),
                new Color(1.0f, 0.68f, 0.32f), 5.0f, 7f);
        }

        private static Dictionary<string, Material> BuildExteriorMaterials()
        {
            Material matBrass = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/MAT_BrushedBrass.mat");
            Material matWood = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/MAT_DarkWoodTrim.mat");

            Dictionary<string, Material> map = new Dictionary<string, Material>
            {
                ["Mat_WetAsphalt"] = CreateOrUpdateLit(
                    "MAT_Opening_WetAsphalt",
                    ArtBase + "/07_Textures/Additional_Textures/asphalt_snow_2k/textures/asphalt_snow_diff_2k.jpg",
                    null,
                    ArtBase + "/07_Textures/Additional_Textures/asphalt_snow_2k/textures/asphalt_snow_ao_2k.jpg",
                    new Color(0.24f, 0.25f, 0.28f, 1f), 0.04f, 0.48f, new Vector2(4f, 2f)),

                ["Mat_WetPuddle"] = CreateOrUpdateLit(
                    "MAT_Opening_WetPuddle",
                    null, null, null,
                    new Color(0.05f, 0.06f, 0.075f, 1f), 0.12f, 0.94f, Vector2.one),

                ["Mat_SidewalkStone"] = CreateOrUpdateLit(
                    "MAT_Opening_SidewalkStone",
                    ArtBase + "/07_Textures/Walls/peeling_painted_wall/peeling_painted_wall_diff_2k.png",
                    ArtBase + "/07_Textures/Walls/peeling_painted_wall/peeling_painted_wall_nor_gl_2k.png",
                    ArtBase + "/07_Textures/Walls/peeling_painted_wall/peeling_painted_wall_ao_2k.png",
                    new Color(0.42f, 0.40f, 0.36f, 1f), 0.0f, 0.22f, new Vector2(2f, 2f)),

                ["Mat_FacadeBrick"] = CreateOrUpdateLit(
                    "MAT_Opening_FacadeBrick",
                    ArtBase + "/07_Textures/Walls/worn_cracked_plaster/worn_cracked_plaster_diff_2k.png",
                    ArtBase + "/07_Textures/Walls/worn_cracked_plaster/worn_cracked_plaster_nor_gl_2k.png",
                    ArtBase + "/07_Textures/Walls/worn_cracked_plaster/worn_cracked_plaster_ao_2k.png",
                    new Color(0.36f, 0.24f, 0.21f, 1f), 0.0f, 0.16f, new Vector2(2f, 2f)),

                ["Mat_DarkMetal"] = CreateOrUpdateLit(
                    "MAT_Opening_DarkMetal",
                    ArtBase + "/07_Textures/Metal/Metal041B/Metal041B_2K-PNG_Color.png",
                    ArtBase + "/07_Textures/Metal/Metal041B/Metal041B_2K-PNG_NormalGL.png",
                    null,
                    new Color(0.18f, 0.18f, 0.20f, 1f), 0.85f, 0.44f, Vector2.one),

                ["Mat_BrushedBrass"] = matBrass != null ? matBrass : CreateOrUpdateLit(
                    "MAT_Opening_BrushedBrass", null, null, null,
                    new Color(0.78f, 0.58f, 0.24f, 1f), 0.88f, 0.65f, Vector2.one),

                ["Mat_DarkWood"] = matWood != null ? matWood : CreateOrUpdateLit(
                    "MAT_Opening_DarkWood", null, null, null,
                    new Color(0.20f, 0.12f, 0.08f, 1f), 0f, 0.32f, Vector2.one),

                ["Mat_DarkGlass"] = CreateOrUpdateLit(
                    "MAT_Opening_DarkGlass", null, null, null,
                    new Color(0.04f, 0.055f, 0.075f, 1f), 0.25f, 0.90f, Vector2.one),

                ["Mat_WarmWindowGlow"] = CreateOrUpdateEmissiveLit(
                    "MAT_Opening_WarmWindowGlow",
                    new Color(0.92f, 0.66f, 0.30f, 1f),
                    new Color(1.0f, 0.68f, 0.30f, 1f) * 2.6f)
            };

            return map;
        }

        private static void ApplyMaterialsBySlotName(GameObject root, Dictionary<string, Material> matMap)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null) continue;
                    string key = mats[m].name;
                    if (matMap.TryGetValue(key, out Material replacement) && replacement != null)
                    {
                        mats[m] = replacement;
                        changed = true;
                    }
                }
                if (changed)
                {
                    r.sharedMaterials = mats;
                }
            }
        }

        private static Material CreateOrUpdateLit(
            string name,
            string albedoPath,
            string normalPath,
            string aoPath,
            Color tint,
            float metallic,
            float smoothness,
            Vector2 tiling)
        {
            string path = $"{OpeningMatDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetTextureScale("_BaseMap", tiling);

            if (!string.IsNullOrEmpty(albedoPath))
            {
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
                if (tex != null) mat.SetTexture("_BaseMap", tex);
            }

            if (!string.IsNullOrEmpty(normalPath))
            {
                Texture2D nor = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                if (nor != null)
                {
                    mat.SetTexture("_BumpMap", nor);
                    mat.SetFloat("_BumpScale", 1.0f);
                    mat.EnableKeyword("_NORMALMAP");
                }
            }

            if (!string.IsNullOrEmpty(aoPath))
            {
                Texture2D ao = AssetDatabase.LoadAssetAtPath<Texture2D>(aoPath);
                if (ao != null)
                {
                    mat.SetTexture("_OcclusionMap", ao);
                    mat.SetFloat("_OcclusionStrength", 0.7f);
                }
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateEmissiveLit(string name, Color baseColor, Color emissionColor)
        {
            Material mat = CreateOrUpdateLit(name, null, null, null, baseColor, 0f, 0.65f, Vector2.one);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionColor);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateUnlit(string name, Color color)
        {
            string path = $"{OpeningMatDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Transform CreateAnchor(Transform parent, string name, Vector3 pos, Vector3 lookAt)
        {
            Transform t = GetOrCreateChild(parent, name);
            t.position = pos;
            if (lookAt != Vector3.zero && (lookAt - pos).sqrMagnitude > 0.001f)
            {
                t.rotation = Quaternion.LookRotation((lookAt - pos).normalized, Vector3.up);
            }
            return t;
        }

        private static Light[] CollectLights(params string[] names)
        {
            List<Light> list = new List<Light>();
            for (int i = 0; i < names.Length; i++)
            {
                GameObject go = GameObject.Find(names[i]);
                if (go != null && go.TryGetComponent(out Light light))
                {
                    list.Add(light);
                }
            }
            return list.ToArray();
        }

        private static CinematicIntroDirector.TimedCue MakeCue(
            float atSeconds,
            string relAudioPath,
            float volume,
            float pitch,
            Transform worldAnchor)
        {
            return new CinematicIntroDirector.TimedCue
            {
                atSeconds = atSeconds,
                clip = LoadAudio(relAudioPath),
                volume = volume,
                pitch = pitch,
                worldAnchor = worldAnchor
            };
        }

        private static AudioClip LoadAudio(string relativePath)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioBase}/{relativePath}");
        }

        private static void AddSpotLight(
            Transform parent, string name, Vector3 localPos, Vector3 localLookAt,
            Color color, float intensity, float range, float spotAngle)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.LookRotation((localLookAt - localPos).normalized, Vector3.up);
            Light light = go.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = spotAngle;
            light.shadows = LightShadows.None;
        }

        private static void AddPointLight(
            Transform parent, string name, Vector3 localPos,
            Color color, float intensity, float range)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        private static Transform GetOrCreateChild(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null) return existing;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            return go.TryGetComponent<T>(out T existing) ? existing : go.AddComponent<T>();
        }

        private static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
