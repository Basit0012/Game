using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using EndlessHallway.Anomalies;
using EndlessHallway.Audio;
using EndlessHallway.Finale;
using EndlessHallway.Interaction;
using EndlessHallway.Lighting;
using EndlessHallway.Observer;
using EndlessHallway.Player;

namespace EndlessHallway.Editor
{
    /// <summary>
    /// Phase 6 scene setup and wiring. It extends the existing hotel scene with the earned attic
    /// gate, the sixteen-step finale staging, the wet portrait and ledger discoveries, the single
    /// face reveal, exactly two ending interactions, the apartment epilogue, and the Loop 1 return.
    /// The script is idempotent so it can be rerun while the finale is being tuned.
    /// </summary>
    public static class Phase6FinaleSetupEditor
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";
        private const string MatDir = "Assets/_Project/Art/Materials";
        private const string ArtBase = "Assets/_Project/Art/DownloadedAssets";
        private const string AudioBase = ArtBase + "/08_Audio";
        private const string PlaqueBase = ArtBase + "/04_Story_Props/Room_Numbers/Plaques_Placeholder";
        private const string SkinTexture = ArtBase + "/05_Characters/Observer/Indian_Man_In_Suit/textures/AvatarHeadMale_Color_1K.jpeg";

        public static void SetupPhase6Finale()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            GameObject systemsRoot = FindSceneObject("--- SYSTEMS ---");
            GameObject environmentRoot = FindSceneObject("--- ENVIRONMENT ---");
            GameObject propsRoot = FindSceneObject("--- PROPS ---");
            GameObject playerRoot = FindSceneObject("Player");
            GameObject stairsRoot = FindSceneObject("Staircase_16Steps");
            GameObject atticRoot = FindSceneObject("Attic_ClimaxRoom");

            if (systemsRoot == null || environmentRoot == null || propsRoot == null || playerRoot == null
                || stairsRoot == null || atticRoot == null)
            {
                Debug.LogError("[Phase6Setup] Required hotel scene roots are missing. Setup aborted.");
                return;
            }

            GameObject portraitCanvas = FindSceneObject("DanielPortrait_Canvas");
            GameObject ledgerInspect = FindSceneObject("AtticLedger_Inspect");
            GameObject ledgerBook = FindSceneObject("BookOpen");
            GameObject tableLantern = FindSceneObject("Lantern_01_2k");
            GameObject playerHud = FindSceneObject("PlayerHUD");

            if (portraitCanvas == null || ledgerInspect == null || ledgerBook == null
                || tableLantern == null || playerHud == null)
            {
                Debug.LogError("[Phase6Setup] One or more finale props or HUD roots are missing. Setup aborted.");
                return;
            }

            LoopManager loopManager = Object.FindFirstObjectByType<LoopManager>();
            NoticeboardPinSystem pinSystem = Object.FindFirstObjectByType<NoticeboardPinSystem>();
            ObserverAI observer = Object.FindFirstObjectByType<ObserverAI>();
            AudioManager audioManager = Object.FindFirstObjectByType<AudioManager>();
            LightingController lightingController = Object.FindFirstObjectByType<LightingController>();
            CameraHorrorController cameraHorror = Object.FindFirstObjectByType<CameraHorrorController>();
            FirstPersonController playerController = playerRoot.GetComponent<FirstPersonController>();
            PlayerInteraction playerInteraction = playerRoot.GetComponent<PlayerInteraction>();

            if (loopManager == null || pinSystem == null || observer == null || audioManager == null
                || lightingController == null || cameraHorror == null || playerController == null
                || playerInteraction == null)
            {
                Debug.LogError("[Phase6Setup] One or more hotel systems are missing. Setup aborted.");
                return;
            }

            EnsureFolder(MatDir);

            Material skinMaterial = CreateOrUpdateLitMaterial(
                "MAT_Finale_DanielSkin", SkinTexture, Color.white, 0f, 0.35f);
            Material plaque4B = CreateOrUpdateLitMaterial(
                "MAT_Finale_Plaque_4B", PlaqueBase + "/Plaque_4B.png", Color.white, 0.3f, 0.5f);
            Material plaque4C = CreateOrUpdateLitMaterial(
                "MAT_Finale_Plaque_4C", PlaqueBase + "/Plaque_4C.png", Color.white, 0.3f, 0.5f);
            Material dripMaterial = CreateOrUpdateUnlitMaterial(
                "MAT_Finale_WaterDrip", null, new Color(0.11f, 0.16f, 0.15f, 0.62f), false);
            Material flameMaterial = CreateOrUpdateUnlitMaterial(
                "MAT_Finale_Flame", ArtBase + "/09_VFX/Particles/Kenney_Particle_Pack/PNG (Transparent)/flame_01.png",
                new Color(1f, 0.52f, 0.16f, 1f), true);

            Material atticWood = LoadMaterial("MAT_AtticWood");
            Material darkWood = LoadMaterial("MAT_DarkWoodTrim");
            Material brass = LoadMaterial("MAT_BrushedBrass");
            Material carpet = LoadMaterial("MAT_DirtyCarpet");
            Material wallpaper = LoadMaterial("MAT_AgedWallpaper");
            Material ceiling = LoadMaterial("MAT_LobbyCeiling");

            if (atticWood == null) atticWood = darkWood;
            if (darkWood == null) darkWood = atticWood;
            if (carpet == null) carpet = darkWood;
            if (wallpaper == null) wallpaper = darkWood;
            if (ceiling == null) ceiling = wallpaper;

            GameObject finaleSystem = GetOrCreateChild(systemsRoot.transform, "FinaleSystem").gameObject;
            FinaleManager finaleManager = GetOrAdd<FinaleManager>(finaleSystem);
            FinaleUI finaleUI = GetOrAdd<FinaleUI>(finaleSystem);
            FinaleLantern finaleLantern = GetOrAdd<FinaleLantern>(finaleSystem);
            EpilogueController epilogue = GetOrAdd<EpilogueController>(finaleSystem);

            AudioSource finaleAudioSource = GetOrAdd<AudioSource>(finaleSystem);
            finaleAudioSource.playOnAwake = false;
            finaleAudioSource.spatialBlend = 0f;

            AudioClip atticUnlockClip = LoadAudio("Footsteps/Kenney_RPG_Audio/Audio/creak3.ogg");
            AudioClip portraitClip = LoadAudio("Footsteps/Kenney_RPG_Audio/Audio/creak2.ogg");
            AudioClip ledgerClip = LoadAudio("Horror/Book_Page_Flips/book_flip.4.ogg");
            AudioClip faceRevealClip = LoadAudio("Ambience/Kenney_SciFi_Sounds/Audio/impactMetal_004.ogg");
            AudioClip acceptanceClip = LoadAudio("Ambience/Fireplace_Sound_Loop/fire.wav");
            AudioClip erosionClip = LoadAudio("Ambience/Ambient_Horror/ambient_horror_0.ogg");
            AudioClip doorOpenClip = LoadAudio("Footsteps/Kenney_RPG_Audio/Audio/creak1.ogg");
            AudioClip doorCloseClip = LoadAudio("Footsteps/Kenney_RPG_Audio/Audio/creak3.ogg");

            Transform attic = atticRoot.transform;
            Transform stairs = stairsRoot.transform;

            GameObject atticBarrier = GetOrCreateChild(attic, "AtticBarrier").gameObject;
            atticBarrier.transform.localPosition = new Vector3(0f, 1.65f, -6.05f);
            atticBarrier.transform.localRotation = Quaternion.identity;
            atticBarrier.transform.localScale = Vector3.one;
            BoxCollider barrierCollider = GetOrAdd<BoxCollider>(atticBarrier);
            barrierCollider.size = new Vector3(3.5f, 3.3f, 0.22f);
            barrierCollider.center = Vector3.zero;
            barrierCollider.isTrigger = false;

            Transform doorPivot = GetOrCreateChild(attic, "AtticDoor_Pivot");
            doorPivot.localPosition = new Vector3(-1.75f, 0f, -6.0f);
            doorPivot.localRotation = Quaternion.identity;
            doorPivot.localScale = Vector3.one;

            GameObject doorLeaf = GetOrCreateChild(doorPivot, "AtticDoor_Leaf").gameObject;
            doorLeaf.transform.localPosition = new Vector3(1.75f, 1.65f, 0f);
            doorLeaf.transform.localRotation = Quaternion.identity;
            doorLeaf.transform.localScale = new Vector3(3.5f, 3.3f, 0.1f);
            EnsurePrimitiveVisual(doorLeaf, atticWood, false);

            CreateBox(doorPivot, "DoorBrace_Top", new Vector3(1.75f, 2.72f, 0.07f),
                new Vector3(3.3f, 0.14f, 0.04f), Vector3.zero, darkWood, false, false);
            CreateBox(doorPivot, "DoorBrace_Mid", new Vector3(1.75f, 1.65f, 0.07f),
                new Vector3(3.3f, 0.14f, 0.04f), Vector3.zero, darkWood, false, false);
            CreateBox(doorPivot, "DoorBrace_Bottom", new Vector3(1.75f, 0.48f, 0.07f),
                new Vector3(3.3f, 0.14f, 0.04f), Vector3.zero, darkWood, false, false);
            CreateBox(doorPivot, "DoorBrace_Diagonal", new Vector3(1.75f, 1.65f, 0.075f),
                new Vector3(3.4f, 0.12f, 0.04f), new Vector3(0f, 0f, 38f), darkWood, false, false);
            CreateBox(doorPivot, "DoorHandle", new Vector3(3.38f, 1.52f, 0.12f),
                new Vector3(0.07f, 0.09f, 0.07f), Vector3.zero, brass, false, false);

            CreateBox(attic, "AtticDoor_FrameWest", new Vector3(-1.84f, 1.65f, -6.02f),
                new Vector3(0.16f, 3.3f, 0.2f), Vector3.zero, darkWood, false, false);
            CreateBox(attic, "AtticDoor_FrameEast", new Vector3(1.84f, 1.65f, -6.02f),
                new Vector3(0.16f, 3.3f, 0.2f), Vector3.zero, darkWood, false, false);
            CreateBox(attic, "AtticDoor_FrameHeader", new Vector3(0f, 3.35f, -6.02f),
                new Vector3(3.84f, 0.16f, 0.2f), Vector3.zero, darkWood, false, false);

            AudioSource doorAudio = GetOrAdd<AudioSource>(doorPivot.gameObject);
            doorAudio.playOnAwake = false;
            doorAudio.spatialBlend = 1f;
            doorAudio.minDistance = 2f;
            doorAudio.maxDistance = 18f;
            doorAudio.rolloffMode = AudioRolloffMode.Linear;

            AtticDoor atticDoor = GetOrAdd<AtticDoor>(doorPivot.gameObject);
            atticDoor.Configure(doorPivot, doorAudio, doorOpenClip, doorCloseClip);

            SerializedObject doorSo = new SerializedObject(atticDoor);
            SetField(doorSo, "openAngle", -98f);
            SetField(doorSo, "swingSpeed", 2.4f);
            doorSo.ApplyModifiedPropertiesWithoutUndo();

            FinaleStaircase staircase = GetOrAdd<FinaleStaircase>(stairs.gameObject);
            Transform[] stepMarkers = new Transform[16];
            for (int i = 0; i < stepMarkers.Length; i++)
            {
                Transform step = stairs.Find($"Step_{i + 1:00}");
                if (step == null)
                {
                    Debug.LogWarning($"[Phase6Setup] Step_{i + 1:00} was not found under the staircase.");
                    continue;
                }
                stepMarkers[i] = step;
            }

            ObserverFinaleController observerFinale = GetOrAdd<ObserverFinaleController>(observer.gameObject);

            Transform atticDoorPoint = GetOrCreateChild(attic, "Finale_AtticDoorPoint");
            atticDoorPoint.localPosition = new Vector3(0f, 0f, -5.75f);
            atticDoorPoint.localRotation = Quaternion.identity;

            Transform atticRestPoint = GetOrCreateChild(attic, "Finale_AtticRestPoint");
            atticRestPoint.localPosition = new Vector3(0f, 0f, 3.4f);
            atticRestPoint.localRotation = Quaternion.identity;

            GameObject portraitDripsRoot = GetOrCreateChild(attic, "Finale_PortraitDrips").gameObject;
            portraitDripsRoot.transform.localPosition = new Vector3(-5.35f, 1.9f, 1.2f);
            portraitDripsRoot.transform.localRotation = Quaternion.identity;
            portraitDripsRoot.transform.localScale = Vector3.one;

            Transform[] dripTransforms = new Transform[8];
            Renderer[] dripRenderers = new Renderer[8];
            for (int i = 0; i < dripTransforms.Length; i++)
            {
                float d = (i - 3.5f) * 0.075f;
                float length = 0.16f + (i % 3) * 0.07f;
                GameObject drip = CreateBox(
                    portraitDripsRoot.transform,
                    $"Finale_Drip_{i + 1:00}",
                    new Vector3(0.045f, 0.34f - (i % 4) * 0.16f, d),
                    new Vector3(0.012f, length, 0.018f),
                    Vector3.zero,
                    dripMaterial,
                    false,
                    false);

                dripTransforms[i] = drip.transform;
                dripRenderers[i] = drip.GetComponent<Renderer>();
            }

            WetPortraitEffect portraitEffect = GetOrAdd<WetPortraitEffect>(portraitCanvas);
            SerializedObject portraitSo = new SerializedObject(portraitEffect);
            SetField(portraitSo, "portraitRenderer", portraitCanvas.GetComponent<Renderer>());
            SetObjectArray(portraitSo, "dripTransforms", dripTransforms);
            SetObjectArray(portraitSo, "dripRenderers", dripRenderers);
            SetField(portraitSo, "dripColor", new Color(0.11f, 0.16f, 0.15f, 0.62f));
            portraitSo.ApplyModifiedPropertiesWithoutUndo();

            BoxCollider portraitCollider = GetOrAdd<BoxCollider>(portraitCanvas);
            portraitCollider.isTrigger = false;
            portraitCollider.center = Vector3.zero;
            portraitCollider.size = new Vector3(14f, 1.4f, 1.4f);

            FinaleInteractable portraitInteractable = GetOrAdd<FinaleInteractable>(portraitCanvas);
            portraitInteractable.Configure(
                FinaleInteractionKind.Portrait, finaleManager, null, null, "Examine the wet portrait", true);

            GameObject lanternProxy = GetOrCreateChild(attic, "Finale_LanternInteract").gameObject;
            lanternProxy.transform.localPosition = new Vector3(0.32f, 0.9f, 1.45f);
            lanternProxy.transform.localRotation = Quaternion.identity;
            lanternProxy.transform.localScale = Vector3.one;
            BoxCollider lanternCollider = GetOrAdd<BoxCollider>(lanternProxy);
            lanternCollider.isTrigger = false;
            lanternCollider.size = new Vector3(0.55f, 0.7f, 0.55f);
            lanternCollider.center = Vector3.zero;

            FinaleInteractable lanternInteractable = GetOrAdd<FinaleInteractable>(lanternProxy);
            lanternInteractable.Configure(
                FinaleInteractionKind.Lantern, finaleManager, finaleLantern, null, "Take the lantern", true);

            GameObject tableLanternLightGo = GetOrCreateChild(attic, "Finale_LanternLight").gameObject;
            tableLanternLightGo.transform.localPosition = new Vector3(0.32f, 1.02f, 1.45f);
            tableLanternLightGo.transform.localRotation = Quaternion.identity;
            tableLanternLightGo.transform.localScale = Vector3.one;
            Light tableLanternLight = GetOrAdd<Light>(tableLanternLightGo);
            tableLanternLight.type = LightType.Point;
            tableLanternLight.color = new Color(1f, 0.72f, 0.38f);
            tableLanternLight.intensity = 2.2f;
            tableLanternLight.range = 5.5f;
            tableLanternLight.shadows = LightShadows.None;

            GameObject handLantern = CreateHandLantern(tableLantern, playerRoot.transform, flameMaterial);
            Light handLanternLight = GetOrAdd<Light>(GetOrCreateChild(handLantern.transform, "HandLanternLight").gameObject);
            handLanternLight.type = LightType.Point;
            handLanternLight.color = new Color(1f, 0.72f, 0.4f);
            handLanternLight.intensity = 2.6f;
            handLanternLight.range = 7f;
            handLanternLight.shadows = LightShadows.None;

            AudioSource pickupAudio = GetOrAdd<AudioSource>(finaleSystem);
            pickupAudio.playOnAwake = false;
            pickupAudio.spatialBlend = 0f;

            SerializedObject lanternSo = new SerializedObject(finaleLantern);
            SetField(lanternSo, "finaleManager", finaleManager);
            SetField(lanternSo, "tableLantern", tableLantern);
            SetField(lanternSo, "tableLanternLight", tableLanternLight);
            SetField(lanternSo, "handLanternRoot", handLantern);
            SetField(lanternSo, "handLanternLight", handLanternLight);
            SetField(lanternSo, "audioSource", pickupAudio);
            SetField(lanternSo, "pickupClip", LoadAudio("Ambience/Kenney_SciFi_Sounds/Audio/impactMetal_001.ogg"));
            lanternSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject ledgerFireGo = GetOrCreateChild(attic, "Finale_LedgerFire").gameObject;
            ledgerFireGo.transform.localPosition = new Vector3(0.13f, 0.35f, 4.55f);
            ledgerFireGo.transform.localRotation = Quaternion.identity;
            ledgerFireGo.transform.localScale = Vector3.one;

            Transform flameQuadA = CreateBox(
                ledgerFireGo.transform, "FlameQuad_A", Vector3.zero,
                new Vector3(0.5f, 0.75f, 0.02f), Vector3.zero, flameMaterial, false, false).transform;
            Transform flameQuadB = CreateBox(
                ledgerFireGo.transform, "FlameQuad_B", Vector3.zero,
                new Vector3(0.5f, 0.75f, 0.02f), new Vector3(0f, 90f, 0f), flameMaterial, false, false).transform;

            GameObject fireLightGo = GetOrCreateChild(ledgerFireGo.transform, "FireLight").gameObject;
            fireLightGo.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            fireLightGo.transform.localRotation = Quaternion.identity;
            Light fireLight = GetOrAdd<Light>(fireLightGo);
            fireLight.type = LightType.Point;
            fireLight.color = new Color(1f, 0.55f, 0.2f);
            fireLight.intensity = 3.2f;
            fireLight.range = 7f;
            fireLight.shadows = LightShadows.None;

            AtticFireEffect ledgerFire = GetOrAdd<AtticFireEffect>(ledgerFireGo);
            SerializedObject fireSo = new SerializedObject(ledgerFire);
            SetField(fireSo, "fireLight", fireLight);
            SetObjectArray(fireSo, "flameQuads", new Transform[] { flameQuadA, flameQuadB });
            SetField(fireSo, "baseLightIntensity", 3.2f);
            SetField(fireSo, "flickerSpeed", 9f);
            SetField(fireSo, "flameGrowth", 0.08f);
            fireSo.ApplyModifiedPropertiesWithoutUndo();

            Transform ledgerBurnPoint = GetOrCreateChild(attic, "Finale_LedgerBurnPoint");
            ledgerBurnPoint.localPosition = new Vector3(0.13f, 0.4f, 4.62f);
            ledgerBurnPoint.localRotation = Quaternion.Euler(0f, 24f, 0f);

            InspectableProp ledgerProp = ledgerInspect.GetComponent<InspectableProp>();
            ledgerProp.SetInspectionContent(
                "Marrow Point Ledger",
                "Aurelio Marrow's 1974 Ledger. Pages list room occupants back to Daniel Reyes. Room 4B is written in a hand that is still wet.");
            ledgerProp.SetPromptOverride(string.Empty);

            BoxCollider ledgerCollider = GetOrAdd<BoxCollider>(ledgerInspect);
            ledgerCollider.isTrigger = false;

            FinaleLedgerBridge ledgerBridge = GetOrAdd<FinaleLedgerBridge>(ledgerInspect);
            SerializedObject ledgerBridgeSo = new SerializedObject(ledgerBridge);
            SetField(ledgerBridgeSo, "ledgerProp", ledgerProp);
            SetField(ledgerBridgeSo, "finaleManager", finaleManager);
            ledgerBridgeSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject leaveHimGo = GetOrCreateChild(attic, "Finale_LeaveHimPlaque").gameObject;
            leaveHimGo.transform.localPosition = new Vector3(1.48f, 1.55f, -5.88f);
            leaveHimGo.transform.localRotation = Quaternion.identity;
            leaveHimGo.transform.localScale = new Vector3(0.3f, 0.36f, 0.04f);
            EnsurePrimitiveVisual(leaveHimGo, brass, true);
            FinaleInteractable leaveHim = GetOrAdd<FinaleInteractable>(leaveHimGo);
            leaveHim.Configure(
                FinaleInteractionKind.LeaveHim, finaleManager, null, null, "Leave him", true);

            Text promptText = FindText(playerHud, "PromptText");
            Font hudFont = promptText != null ? promptText.font : null;

            Image fadeOverlay = CreateFadeOverlay(playerHud.transform, hudFont);
            Text narrationLabel = CreateHudText(
                playerHud.transform, "Finale_Narration", hudFont, 20, new Vector2(0.5f, 0.25f),
                new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.5f), new Vector2(960f, 80f), Vector2.zero);
            Text centerLabel = CreateHudText(
                playerHud.transform, "Finale_Center", hudFont, 40, new Vector2(0.5f, 0.72f),
                new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.5f), new Vector2(1000f, 120f), Vector2.zero);

            SerializedObject uiSo = new SerializedObject(finaleUI);
            SetField(uiSo, "fadeOverlay", fadeOverlay);
            SetField(uiSo, "narrationLabel", narrationLabel);
            SetField(uiSo, "centerLabel", centerLabel);
            uiSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject staircaseSo = new SerializedObject(staircase);
            SetField(staircaseSo, "finaleManager", finaleManager);
            SetField(staircaseSo, "observerFinale", observerFinale);
            SetField(staircaseSo, "atticDoor", atticDoor);
            SetField(staircaseSo, "audioManager", audioManager);
            SetField(staircaseSo, "playerRoot", playerRoot.transform);
            SetObjectArray(staircaseSo, "stepMarkers", stepMarkers);
            SetField(staircaseSo, "startTriggerZ", 62.18f);
            SetField(staircaseSo, "atticEntryZ", 71.2f);
            SetField(staircaseSo, "atticEntryY", 3.35f);
            SetField(staircaseSo, "observerStepIntervalSeconds", 1.25f);
            SetField(staircaseSo, "stairFootstepClip", doorOpenClip);
            SetField(staircaseSo, "stairFootstepVolume", 0.85f);
            staircaseSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject observerFinaleSo = new SerializedObject(observerFinale);
            SetField(observerFinaleSo, "observer", observer);
            SetField(observerFinaleSo, "finaleManager", finaleManager);
            SetField(observerFinaleSo, "playerRoot", playerRoot.transform);
            SetField(observerFinaleSo, "atticDoorPoint", atticDoorPoint);
            SetField(observerFinaleSo, "atticRestPoint", atticRestPoint);
            SetField(observerFinaleSo, "audioManager", audioManager);
            SetField(observerFinaleSo, "stairMoveSpeed", 1.15f);
            SetField(observerFinaleSo, "approachSpeed", 0.5f);
            SetField(observerFinaleSo, "stopDistanceMeters", 2.15f);
            SetField(observerFinaleSo, "faceRevealPauseSeconds", 2.6f);
            SetField(observerFinaleSo, "faceRevealMaxWaitSeconds", 7f);
            SetField(observerFinaleSo, "faceRevealLookDot", 0.7f);
            SetField(observerFinaleSo, "footstepIntervalSeconds", 0.95f);
            SetField(observerFinaleSo, "turnSpeedDegreesPerSecond", 180f);
            SetField(observerFinaleSo, "stairStartPosition", new Vector3(0f, 0.05f, 61.75f));
            observerFinaleSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject observerSo = new SerializedObject(observer);
            Renderer headRenderer = FindRenderer(observer.transform, "AvatarHead");
            SetField(observerSo, "atticFinaleHeadRenderer", headRenderer);
            SetField(observerSo, "atticFinaleFaceMaterial", skinMaterial);
            observerSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject managerSo = new SerializedObject(finaleManager);
            SetField(managerSo, "loopManager", loopManager);
            SetField(managerSo, "noticeboardPinSystem", pinSystem);
            SetField(managerSo, "observerAI", observer);
            SetField(managerSo, "observerFinale", observerFinale);
            SetField(managerSo, "staircase", staircase);
            SetField(managerSo, "atticDoor", atticDoor);
            SetField(managerSo, "finaleUI", finaleUI);
            OutroSequence outro = GetOrAdd<OutroSequence>(finaleManager.gameObject);
            outro.Configure(AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/HorrorAssets/Audio/Music/Music_HauntedSlowOrchestra_01.wav"));
            EditorUtility.SetDirty(outro);
            SetField(managerSo, "outro", outro);
            SetField(managerSo, "portraitEffect", portraitEffect);
            SetField(managerSo, "lantern", finaleLantern);
            SetField(managerSo, "epilogue", epilogue);
            SetField(managerSo, "audioManager", audioManager);
            SetField(managerSo, "lightingController", lightingController);
            SetField(managerSo, "cameraHorrorController", cameraHorror);
            SetField(managerSo, "playerController", playerController);
            SetField(managerSo, "playerInteraction", playerInteraction);
            SetField(managerSo, "playerRoot", playerRoot.transform);
            SetField(managerSo, "atticBarrier", atticBarrier);
            SetField(managerSo, "portraitInteractable", portraitInteractable);
            SetField(managerSo, "lanternInteractable", lanternInteractable);
            SetField(managerSo, "burnLedgerInteractable", null);
            SetField(managerSo, "leaveHimInteractable", leaveHim);
            SetField(managerSo, "ledgerProp", ledgerProp);
            SetField(managerSo, "ledgerFire", ledgerFire);
            SetField(managerSo, "ledgerObject", ledgerBook);
            SetField(managerSo, "ledgerInspectObject", ledgerInspect);
            SetField(managerSo, "ledgerBurnPoint", ledgerBurnPoint);
            SetField(managerSo, "atticUnlockClip", atticUnlockClip);
            SetField(managerSo, "portraitDiscoverClip", portraitClip);
            SetField(managerSo, "ledgerReadClip", ledgerClip);
            SetField(managerSo, "faceRevealClip", faceRevealClip);
            SetField(managerSo, "acceptanceClip", acceptanceClip);
            SetField(managerSo, "erosionClip", erosionClip);
            SetField(managerSo, "finaleAudioSource", finaleAudioSource);
            SetField(managerSo, "faceRevealHoldSeconds", 4.2f);
            SetField(managerSo, "endingHoldSeconds", 5.5f);
            SetField(managerSo, "endingFadeSeconds", 1.3f);
            SetField(managerSo, "loadPersistentStateOnStart", true);
            managerSo.ApplyModifiedPropertiesWithoutUndo();
            // Lantern_01 imports with an empty body; swap it for the wooden lantern and hold it in the left hand.
            EndlessHallway.EditorTools.LanternRepairEditor.Apply();

            GameObject epilogueRoot = FindSceneObject("Epilogue_ApartmentHallway");
            if (epilogueRoot == null)
            {
                epilogueRoot = new GameObject("Epilogue_ApartmentHallway");
                epilogueRoot.transform.position = new Vector3(200f, 0f, 0f);
                epilogueRoot.transform.rotation = Quaternion.identity;
                epilogueRoot.transform.localScale = Vector3.one;
            }

            Transform epilogueSpawn;
            Renderer plaqueRenderer;
            FinaleInteractable endDoorInteractable;
            Light[] hallwayLights;
            BuildEpilogueHallway(
                epilogueRoot.transform,
                carpet,
                wallpaper,
                ceiling,
                darkWood,
                brass,
                plaque4B,
                epilogue,
                finaleManager,
                out epilogueSpawn,
                out plaqueRenderer,
                out endDoorInteractable,
                out hallwayLights);

            SerializedObject epilogueSo = new SerializedObject(epilogue);
            SetField(epilogueSo, "epilogueRoot", epilogueRoot);
            SetField(epilogueSo, "epilogueSpawn", epilogueSpawn);
            SetField(epilogueSo, "playerController", playerController);
            SetField(epilogueSo, "playerInteraction", playerInteraction);
            SetField(epilogueSo, "finaleManager", finaleManager);
            SetField(epilogueSo, "loopManager", loopManager);
            SetField(epilogueSo, "noticeboardPinSystem", pinSystem);
            SetField(epilogueSo, "finaleUI", finaleUI);
            SetField(epilogueSo, "audioManager", audioManager);
            SetField(epilogueSo, "cameraHorrorController", cameraHorror);
            SetField(epilogueSo, "plaqueRenderer", plaqueRenderer);
            SetField(epilogueSo, "plaque4BMaterial", plaque4B);
            SetField(epilogueSo, "plaque4CMaterial", plaque4C);
            SetField(epilogueSo, "plaqueTriggerLocalZ", 5f);
            SetField(epilogueSo, "endDoorInteractable", endDoorInteractable);
            SetField(epilogueSo, "plaqueChangeClip", doorOpenClip);
            SetField(epilogueSo, "endDoorClip", doorCloseClip);
            SetObjectArray(epilogueSo, "hallwayLights", hallwayLights);
            SetField(epilogueSo, "returnFadeSeconds", 1.0f);
            SetField(epilogueSo, "returnHoldSeconds", 1.2f);
            SetField(epilogueSo, "returnRevealSeconds", 1.8f);
            epilogueSo.ApplyModifiedPropertiesWithoutUndo();

            epilogueRoot.SetActive(false);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Phase6Setup] Finale scene wiring complete. Attic gate, staircase staging, portrait, ledger, Observer reveal, endings, epilogue, and Loop 1 return are wired.");
        }

        private static void BuildEpilogueHallway(
            Transform root,
            Material carpet,
            Material wallpaper,
            Material ceiling,
            Material darkWood,
            Material brass,
            Material plaque4B,
            EpilogueController epilogue,
            FinaleManager finaleManager,
            out Transform spawn,
            out Renderer plaqueRenderer,
            out FinaleInteractable endDoorInteractable,
            out Light[] hallwayLights)
        {
            Transform existingSpawn = root.Find("EpilogueSpawn");
            if (existingSpawn == null)
            {
                CreateBox(root, "EpilogueFloor", new Vector3(0f, -0.15f, 7f),
                    new Vector3(4.4f, 0.3f, 16f), Vector3.zero, carpet, true, false);
                CreateBox(root, "EpilogueCeiling", new Vector3(0f, 3.15f, 7f),
                    new Vector3(4.4f, 0.2f, 16f), Vector3.zero, ceiling, false, false);
                CreateBox(root, "EpilogueWall_West", new Vector3(-2.2f, 1.55f, 7f),
                    new Vector3(0.2f, 3.2f, 16f), Vector3.zero, wallpaper, true, false);
                CreateBox(root, "EpilogueWall_East", new Vector3(2.2f, 1.55f, 7f),
                    new Vector3(0.2f, 3.2f, 16f), Vector3.zero, wallpaper, true, false);
                CreateBox(root, "EpilogueWall_End", new Vector3(0f, 1.55f, 15f),
                    new Vector3(4.4f, 3.2f, 0.2f), Vector3.zero, wallpaper, true, false);
                // The player arrives at this end; without it the hallway opened onto the sky.
                CreateBox(root, "EpilogueWall_Start", new Vector3(0f, 1.55f, -1f),
                    new Vector3(4.4f, 3.2f, 0.2f), Vector3.zero, wallpaper, true, false);

                CreateBox(root, "EpilogueDoor_4A_Frame", new Vector3(2.1f, 1.15f, 3f),
                    new Vector3(0.12f, 2.3f, 1.1f), Vector3.zero, darkWood, false, false);
                CreateBox(root, "EpilogueDoor_4A", new Vector3(2.04f, 1.1f, 3f),
                    new Vector3(0.06f, 2.2f, 1f), Vector3.zero, darkWood, false, false);
                CreateBox(root, "EpilogueDoor_4B_Frame", new Vector3(2.1f, 1.15f, 5.5f),
                    new Vector3(0.12f, 2.3f, 1.1f), Vector3.zero, darkWood, false, false);
                CreateBox(root, "EpilogueDoor_4B", new Vector3(2.04f, 1.1f, 5.5f),
                    new Vector3(0.06f, 2.2f, 1f), Vector3.zero, darkWood, false, false);
                CreateBox(root, "EpilogueDoor_4C_Frame", new Vector3(2.1f, 1.15f, 10f),
                    new Vector3(0.12f, 2.3f, 1.1f), Vector3.zero, darkWood, false, false);
                CreateBox(root, "EpilogueDoor_4C", new Vector3(2.04f, 1.1f, 10f),
                    new Vector3(0.06f, 2.2f, 1f), Vector3.zero, darkWood, false, false);

                GameObject plaque = CreateBox(root, "EpiloguePlaque_4B", new Vector3(2.0f, 1.65f, 5.0f),
                    new Vector3(0.03f, 0.18f, 0.34f), Vector3.zero, plaque4B, false, false);
                plaqueRenderer = plaque.GetComponent<Renderer>();

                CreateBox(root, "EpilogueEndDoor_Frame", new Vector3(0f, 1.15f, 14.85f),
                    new Vector3(1.3f, 2.4f, 0.14f), Vector3.zero, darkWood, false, false);
                GameObject endDoor = CreateBox(root, "EpilogueEndDoor", new Vector3(0f, 1.1f, 14.75f),
                    new Vector3(1.06f, 2.2f, 0.1f), Vector3.zero, darkWood, true, false);
                CreateBox(endDoor.transform, "EndDoorHandle", new Vector3(0.42f, 0f, -0.1f),
                    new Vector3(0.08f, 0.08f, 0.08f), Vector3.zero, brass, false, false);
                endDoorInteractable = GetOrAdd<FinaleInteractable>(endDoor);
                endDoorInteractable.Configure(
                    FinaleInteractionKind.EpilogueDoor, finaleManager, null, epilogue, "Open the door", true);

                GameObject spawnGo = new GameObject("EpilogueSpawn");
                spawnGo.transform.SetParent(root, false);
                spawnGo.transform.localPosition = new Vector3(0f, 0.05f, 1.2f);
                spawnGo.transform.localRotation = Quaternion.identity;
                spawn = spawnGo.transform;

                hallwayLights = new Light[3];
                for (int i = 0; i < hallwayLights.Length; i++)
                {
                    GameObject lightGo = new GameObject($"EpilogueHallLight_{i + 1}");
                    lightGo.transform.SetParent(root, false);
                    lightGo.transform.localPosition = new Vector3(0f, 2.75f, 2.5f + i * 4.5f);
                    Light light = lightGo.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = new Color(0.95f, 0.78f, 0.5f);
                    light.intensity = 2.4f;
                    light.range = 6.5f;
                    light.shadows = LightShadows.None;
                    hallwayLights[i] = light;
                }
            }
            else
            {
                spawn = existingSpawn;
                Transform plaque = root.Find("EpiloguePlaque_4B");
                plaqueRenderer = plaque != null ? plaque.GetComponent<Renderer>() : null;
                endDoorInteractable = root.Find("EpilogueEndDoor")?.GetComponent<FinaleInteractable>();
                hallwayLights = root.GetComponentsInChildren<Light>(true);
            }
        }

        private static GameObject CreateHandLantern(GameObject source, Transform player, Material flameMaterial)
        {
            Transform existing = player.Find("Finale_HandLantern");
            if (existing != null)
            {
                return existing.gameObject;
            }

            GameObject hand = Object.Instantiate(source, player);
            hand.name = "Finale_HandLantern";
            hand.transform.localPosition = new Vector3(0.42f, 1.06f, 0.56f);
            hand.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            hand.transform.localScale = source.transform.localScale * 0.28f;

            foreach (Collider collider in hand.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(collider);
            }

            foreach (MonoBehaviour behaviour in hand.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour is FinaleInteractable || behaviour is FinaleLantern || behaviour is InspectableProp)
                {
                    Object.DestroyImmediate(behaviour);
                }
            }

            GameObject glow = CreateBox(hand.transform, "HandLanternGlow", new Vector3(0f, 0.22f, 0f),
                new Vector3(0.22f, 0.3f, 0.22f), Vector3.zero, flameMaterial, false, false);
            glow.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            hand.SetActive(false);
            return hand;
        }

        private static Renderer FindRenderer(Transform root, string name)
        {
            Transform child = FindChildRecursive(root, name);
            return child != null ? child.GetComponent<Renderer>() : null;
        }

        private static Transform FindChildRecursive(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildRecursive(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static Text FindText(GameObject root, string name)
        {
            Transform child = FindChildRecursive(root.transform, name);
            return child != null ? child.GetComponent<Text>() : null;
        }

        private static Image CreateFadeOverlay(Transform hud, Font font)
        {
            Transform existing = hud.Find("Finale_Fade");
            GameObject go = existing != null ? existing.gameObject : new GameObject("Finale_Fade", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(hud, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;

            Image image = go.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = false;

            Text label = go.GetComponent<Text>();
            if (label != null)
            {
                Object.DestroyImmediate(label);
            }

            go.transform.SetAsFirstSibling();
            return image;
        }

        private static Text CreateHudText(
            Transform hud,
            string name,
            Font font,
            int fontSize,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 size,
            Vector2 position)
        {
            Transform existing = hud.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(hud, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            rect.localScale = Vector3.one;

            Text text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.color = new Color(1f, 1f, 1f, 0f);
            text.text = string.Empty;
            return text;
        }

        private static Material CreateOrUpdateLitMaterial(
            string name,
            string albedoPath,
            Color tint,
            float metallic,
            float smoothness)
        {
            string path = $"{MatDir}/{name}.mat";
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

            Texture2D texture = !string.IsNullOrEmpty(albedoPath)
                ? AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath)
                : null;
            if (texture != null)
            {
                mat.SetTexture("_BaseMap", texture);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateUnlitMaterial(
            string name,
            string texturePath,
            Color tint,
            bool additive)
        {
            string path = $"{MatDir}/{name}.mat";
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

            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Cull", 0f);
            mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3000;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetColor("_BaseColor", tint);

            Texture2D texture = !string.IsNullOrEmpty(texturePath)
                ? AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath)
                : null;
            if (texture != null)
            {
                mat.SetTexture("_BaseMap", texture);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material LoadMaterial(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{name}.mat");
        }

        private static AudioClip LoadAudio(string relativePath)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioBase}/{relativePath}");
        }

        private static GameObject CreateBox(
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 localScale,
            Vector3 localEuler,
            Material material,
            bool withCollider,
            bool isStatic)
        {
            Transform existing = parent.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(parent, false);
            }

            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;

            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer == null)
            {
                renderer = go.AddComponent<MeshRenderer>();
            }
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            BoxCollider collider = go.GetComponent<BoxCollider>();
            if (!withCollider && collider != null)
            {
                Object.DestroyImmediate(collider);
            }
            else if (withCollider && collider == null)
            {
                collider = go.AddComponent<BoxCollider>();
            }

            if (isStatic)
            {
                GameObjectUtility.SetStaticEditorFlags(
                    go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic);
            }

            return go;
        }

        private static void EnsurePrimitiveVisual(GameObject go, Material material, bool withCollider)
        {
            if (go.GetComponent<MeshFilter>() == null)
            {
                MeshFilter source = GameObject.CreatePrimitive(PrimitiveType.Cube).GetComponent<MeshFilter>();
                Mesh mesh = source.sharedMesh;
                Object.DestroyImmediate(source.gameObject);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
            }

            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer == null)
            {
                renderer = go.AddComponent<MeshRenderer>();
            }
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            if (withCollider)
            {
                GetOrAdd<BoxCollider>(go);
            }
            else
            {
                BoxCollider collider = go.GetComponent<BoxCollider>();
                if (collider != null)
                {
                    Object.DestroyImmediate(collider);
                }
            }
        }

        private static Transform GetOrCreateChild(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                return existing;
            }

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }

        private static GameObject FindSceneObject(string name)
        {
            GameObject active = GameObject.Find(name);
            if (active != null)
            {
                return active;
            }

            GameObject[] all = Resources.FindObjectsOfTypeAll<GameObject>();
            for (int i = 0; i < all.Length; i++)
            {
                GameObject candidate = all[i];
                if (candidate.name == name && candidate.scene.IsValid() && !EditorUtility.IsPersistent(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string parent = System.IO.Path.GetDirectoryName(folderPath)?.Replace('\\', '/');
            string leaf = System.IO.Path.GetFileName(folderPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static void SetField(SerializedObject so, string fieldName, Object value)
        {
            SerializedProperty property = so.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError($"[Phase6Setup] Serialized field not found: {fieldName} on {so.targetObject.GetType().Name}");
                return;
            }

            property.objectReferenceValue = value;
        }

        private static void SetField(SerializedObject so, string fieldName, bool value)
        {
            SerializedProperty property = so.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError($"[Phase6Setup] Serialized field not found: {fieldName} on {so.targetObject.GetType().Name}");
                return;
            }

            property.boolValue = value;
        }

        private static void SetField(SerializedObject so, string fieldName, float value)
        {
            SerializedProperty property = so.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError($"[Phase6Setup] Serialized field not found: {fieldName} on {so.targetObject.GetType().Name}");
                return;
            }

            property.floatValue = value;
        }

        private static void SetField(SerializedObject so, string fieldName, Vector3 value)
        {
            SerializedProperty property = so.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError($"[Phase6Setup] Serialized field not found: {fieldName} on {so.targetObject.GetType().Name}");
                return;
            }

            property.vector3Value = value;
        }

        private static void SetField(SerializedObject so, string fieldName, Color value)
        {
            SerializedProperty property = so.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError($"[Phase6Setup] Serialized field not found: {fieldName} on {so.targetObject.GetType().Name}");
                return;
            }

            property.colorValue = value;
        }

        private static void SetObjectArray(SerializedObject so, string fieldName, IReadOnlyList<Object> items)
        {
            SerializedProperty property = so.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError($"[Phase6Setup] Serialized array not found: {fieldName} on {so.targetObject.GetType().Name}");
                return;
            }

            property.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }

        private static void SetObjectArray<T>(SerializedObject so, string fieldName, IReadOnlyList<T> items) where T : Object
        {
            SerializedProperty property = so.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError($"[Phase6Setup] Serialized array not found: {fieldName} on {so.targetObject.GetType().Name}");
                return;
            }

            property.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }
    }
}
