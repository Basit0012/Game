using System.Collections.Generic;
using System.IO;
using EndlessHallway.Director;
using EndlessHallway.Observer;
using EndlessHallway.Player;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace EndlessHallway.Editor
{
    /// <summary>
    /// Configures Humanoid rigs and Mixamo animation clips, builds AC_Observer.controller,
    /// authors featureless Fresnel dissolve materials, builds PF_Observer.prefab,
    /// bakes the hotel NavMeshSurface, and wires ObserverAI + ObserverDebugOverlay into Hotel_MarrowPoint.unity.
    /// </summary>
    public static class ObserverSetupEditor
    {
        private const string ObserverFbxPath = "Assets/_Project/Art/DownloadedAssets/05_Characters/Observer/Indian_Man_In_Suit/source/Male Standing Pose.fbx";
        private const string ObserverTexDir = "Assets/_Project/Art/DownloadedAssets/05_Characters/Observer/Indian_Man_In_Suit/textures";
        private const string MixamoAnimDir = "Assets/_Project/Art/DownloadedAssets/06_Animations/Observer";
        private const string AudioRoot = "Assets/_Project/Art/DownloadedAssets/08_Audio";
        private const string ObserverShaderName = "TheEndlessHallway/URP/ObserverFresnelDissolve";

        private const string AnimAssetRoot = "Assets/_Project/Animations/Observer";
        private const string MatAssetRoot = "Assets/_Project/Art/Materials/Observer";
        private const string ConfigAssetRoot = "Assets/_Project/ScriptableObjects/Observer";
        private const string PrefabPath = "Assets/_Project/Prefabs/PF_Observer.prefab";
        private const string ControllerPath = "Assets/_Project/Animations/Observer/AC_Observer.controller";
        private const string HeadTiltClipPath = "Assets/_Project/Animations/Observer/Observer_HeadTilt.anim";
        private const string ConfigAssetPath = "Assets/_Project/ScriptableObjects/Observer/ObserverConfig_Default.asset";
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";

        [MenuItem("TheEndlessHallway/Phase 2/Setup Observer Assets, NavMesh and Wire Scene")]
        public static void SetupAssetsAndScene()
        {
            EnsureFolders();
            Avatar observerAvatar = ConfigureCharacterRig();
            Dictionary<string, AnimationClip> clips = ConfigureMixamoAnimations();
            AnimationClip headTiltClip = CreateOrUpdateHeadTiltClip();
            AnimatorController controller = BuildObserverAnimatorController(clips, headTiltClip);

            CreateOrUpdateObserverMaterials(out Material suitMat, out Material handsMat, out Material headMat);
            ObserverConfig cfg = CreateOrUpdateConfig();
            GameObject prefab = BuildObserverPrefab(observerAvatar, controller, suitMat, handsMat, headMat, cfg);

            WireIntoHotelSceneAndBakeNavMesh(prefab, cfg);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ObserverSetup] Observer rigs, AnimatorController, featureless dissolve materials, PF_Observer, NavMesh, and scene wiring complete.");
        }

        private static void EnsureFolders()
        {
            string[] dirs =
            {
                "Assets/_Project/Animations",
                AnimAssetRoot,
                MatAssetRoot,
                "Assets/_Project/ScriptableObjects",
                ConfigAssetRoot,
                "Assets/_Project/Prefabs"
            };

            foreach (string d in dirs)
            {
                if (!AssetDatabase.IsValidFolder(d))
                {
                    AssetDatabase.CreateFolder(Path.GetDirectoryName(d).Replace('\\', '/'), Path.GetFileName(d));
                }
            }
        }

        private static Avatar ConfigureCharacterRig()
        {
            ModelImporter importer = AssetImporter.GetAtPath(ObserverFbxPath) as ModelImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (importer.animationType != ModelImporterAnimationType.Human)
                {
                    importer.animationType = ModelImporterAnimationType.Human;
                    dirty = true;
                }
                if (importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
                {
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    dirty = true;
                }
                if (!importer.useFileScale)
                {
                    importer.useFileScale = true;
                    dirty = true;
                }
                if (dirty)
                {
                    importer.SaveAndReimport();
                }
            }

            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(ObserverFbxPath))
            {
                if (obj is Avatar av && av.isValid)
                {
                    return av;
                }
            }

            return null;
        }

        private static Dictionary<string, AnimationClip> ConfigureMixamoAnimations()
        {
            var clipMap = new Dictionary<string, AnimationClip>();
            var specs = new (string fileName, string clipName, bool loopTime, bool bakeRotY)[]
            {
                ("zombie idle.fbx", "Observer_Idle", true, true),
                ("Walking Turn 180.fbx", "Observer_SlowTurn", false, false),
                ("Walking Left Turn.fbx", "Observer_TurnLeft", false, false),
                ("Walking.fbx", "Observer_Stalk", true, true),
                ("zombie run.fbx", "Observer_ChaseRun", true, true),
                ("zombie attack.fbx", "Observer_Lunge", false, true),
                ("Stop Walking.fbx", "Observer_Vanish", false, true)
            };

            foreach (var spec in specs)
            {
                string path = $"{MixamoAnimDir}/{spec.fileName}";
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    continue;
                }

                importer.importAnimation = true;
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;

                ModelImporterClipAnimation[] defaults = importer.defaultClipAnimations;
                if (defaults != null && defaults.Length > 0)
                {
                    ModelImporterClipAnimation clipAnim = defaults[0];
                    clipAnim.name = spec.clipName;
                    clipAnim.loopTime = spec.loopTime;
                    // Blend the last frame into the first so looping clips do not pop at the seam.
                    clipAnim.loopPose = spec.loopTime;
                    clipAnim.lockRootRotation = spec.bakeRotY;
                    clipAnim.lockRootHeightY = true;
                    clipAnim.lockRootPositionXZ = true;
                    clipAnim.keepOriginalOrientation = true;
                    clipAnim.keepOriginalPositionY = true;
                    clipAnim.keepOriginalPositionXZ = false;
                    importer.clipAnimations = new[] { clipAnim };
                }

                importer.SaveAndReimport();

                foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (obj is AnimationClip clip && !clip.name.StartsWith("__preview"))
                    {
                        clipMap[spec.clipName] = clip;
                        break;
                    }
                }
            }

            return clipMap;
        }

        private static AnimationClip CreateOrUpdateHeadTiltClip()
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(HeadTiltClipPath);
            if (clip == null)
            {
                clip = new AnimationClip { name = "Observer_HeadTilt" };
                AssetDatabase.CreateAsset(clip, HeadTiltClipPath);
            }

            clip.ClearCurves();
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            // Subtle Humanoid neck/head tilt + bowed posture using Unity Humanoid muscle channels
            var nodCurve = new AnimationCurve(
                new Keyframe(0f, -0.55f),
                new Keyframe(1f, -0.62f),
                new Keyframe(2f, -0.55f));
            var tiltCurve = new AnimationCurve(
                new Keyframe(0f, 0.35f),
                new Keyframe(1f, 0.45f),
                new Keyframe(2f, 0.35f));

            clip.SetCurve(string.Empty, typeof(Animator), "Head Nod Down-Up", nodCurve);
            clip.SetCurve(string.Empty, typeof(Animator), "Head Tilt Left-Right", tiltCurve);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimatorController BuildObserverAnimatorController(
            Dictionary<string, AnimationClip> clips,
            AnimationClip headTiltClip)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller != null)
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }

            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

            controller.AddParameter("Idle", AnimatorControllerParameterType.Bool);
            controller.AddParameter("SlowTurn", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("HeadTilt", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Stalk", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Lunge", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Vanish", AnimatorControllerParameterType.Trigger);

            // Default Idle true
            var parameters = controller.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].name == "Idle")
                {
                    parameters[i].defaultBool = true;
                }
            }
            controller.parameters = parameters;

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            AnimatorState idleState = sm.AddState("Idle");
            idleState.motion = clips.GetValueOrDefault("Observer_Idle");
            idleState.speed = 0.75f;
            sm.defaultState = idleState;

            AnimatorState slowTurnState = sm.AddState("SlowTurn");
            // Kept for parameter compatibility only; nothing transitions into it (the 180-degree walking turn
            // spun the body round and snapped it back).
            slowTurnState.motion = clips.GetValueOrDefault("Observer_Idle");
            slowTurnState.speed = 0.75f;

            AnimatorState headTiltState = sm.AddState("HeadTilt");
            // The head-only clip drove every other muscle to its neutral value, snapping the body into a stiff
            // default pose. The tilt is now applied procedurally on top of the idle body instead.
            headTiltState.motion = clips.GetValueOrDefault("Observer_Idle");
            headTiltState.speed = 0.75f;
            headTiltState.speed = 1.0f;

            AnimatorState stalkState = sm.AddState("Stalk");
            stalkState.motion = clips.GetValueOrDefault("Observer_Stalk");
            stalkState.speed = 0.78f;

            AnimatorState chaseRunState = sm.AddState("ChaseRun");
            chaseRunState.motion = clips.GetValueOrDefault("Observer_ChaseRun");
            chaseRunState.speed = 1.15f;

            AnimatorState lungeState = sm.AddState("Lunge");
            lungeState.motion = clips.GetValueOrDefault("Observer_Lunge");
            lungeState.speed = 1.15f;

            AnimatorState vanishState = sm.AddState("Vanish");
            vanishState.motion = clips.GetValueOrDefault("Observer_Vanish");
            vanishState.speed = 0.65f;

            // Idle <-> Stalk
            var idleToStalk = idleState.AddTransition(stalkState);
            idleToStalk.AddCondition(AnimatorConditionMode.If, 0f, "Stalk");
            idleToStalk.hasExitTime = false;
            idleToStalk.duration = 0.3f;

            var stalkToIdle = stalkState.AddTransition(idleState);
            stalkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "Stalk");
            stalkToIdle.hasExitTime = false;
            stalkToIdle.duration = 0.3f;

            // Idle <-> HeadTilt
            var idleToHeadTilt = idleState.AddTransition(headTiltState);
            idleToHeadTilt.AddCondition(AnimatorConditionMode.If, 0f, "HeadTilt");
            idleToHeadTilt.hasExitTime = false;
            idleToHeadTilt.duration = 0.25f;

            var headTiltToIdle = headTiltState.AddTransition(idleState);
            headTiltToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "HeadTilt");
            headTiltToIdle.hasExitTime = false;
            headTiltToIdle.duration = 0.2f;

            // HeadTilt -> Stalk
            var headTiltToStalk = headTiltState.AddTransition(stalkState);
            headTiltToStalk.AddCondition(AnimatorConditionMode.If, 0f, "Stalk");
            headTiltToStalk.hasExitTime = false;
            headTiltToStalk.duration = 0.2f;

            // SlowTurn -> Idle (no AnyState entry any more)
            var slowTurnToIdle = slowTurnState.AddTransition(idleState);
            slowTurnToIdle.hasExitTime = true;
            slowTurnToIdle.exitTime = 0.9f;
            slowTurnToIdle.duration = 0.25f;

            // AnyState -> Lunge -> ChaseRun / Idle
            var anyToLunge = sm.AddAnyStateTransition(lungeState);
            anyToLunge.AddCondition(AnimatorConditionMode.If, 0f, "Lunge");
            anyToLunge.hasExitTime = false;
            anyToLunge.duration = 0.1f;

            var lungeToChase = lungeState.AddTransition(chaseRunState);
            lungeToChase.AddCondition(AnimatorConditionMode.If, 0f, "Stalk");
            lungeToChase.hasExitTime = true;
            lungeToChase.exitTime = 0.72f;
            lungeToChase.duration = 0.18f;

            var lungeToIdle = lungeState.AddTransition(idleState);
            lungeToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "Stalk");
            lungeToIdle.hasExitTime = true;
            lungeToIdle.exitTime = 0.85f;
            lungeToIdle.duration = 0.2f;

            var chaseToIdle = chaseRunState.AddTransition(idleState);
            chaseToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "Stalk");
            chaseToIdle.hasExitTime = false;
            chaseToIdle.duration = 0.15f;

            // AnyState -> Vanish -> Idle
            var anyToVanish = sm.AddAnyStateTransition(vanishState);
            anyToVanish.AddCondition(AnimatorConditionMode.If, 0f, "Vanish");
            anyToVanish.hasExitTime = false;
            anyToVanish.duration = 0.1f;

            var vanishToIdle = vanishState.AddTransition(idleState);
            vanishToIdle.AddCondition(AnimatorConditionMode.If, 0f, "Idle");
            vanishToIdle.hasExitTime = true;
            vanishToIdle.exitTime = 0.95f;
            vanishToIdle.duration = 0.15f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void CreateOrUpdateObserverMaterials(
            out Material suitMat,
            out Material handsMat,
            out Material headMat)
        {
            Shader dissolveShader = Shader.Find(ObserverShaderName);
            if (dissolveShader == null)
            {
                dissolveShader = Shader.Find("Universal Render Pipeline/Lit");
            }

            Texture2D suitTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ObserverTexDir}/ARARAT_Color_1K.jpeg");
            Texture2D bodyTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ObserverTexDir}/AvatarBodyMale_Color_1K.jpeg");

            suitMat = CreateOrLoadDissolveMaterial("MAT_Observer_Suit", dissolveShader, suitTex, new Color(0.55f, 0.55f, 0.57f, 1f));
            handsMat = CreateOrLoadDissolveMaterial("MAT_Observer_Hands", dissolveShader, bodyTex, new Color(0.72f, 0.68f, 0.64f, 1f));
            // Featureless dark head with no face albedo texture
            headMat = CreateOrLoadDissolveMaterial("MAT_Observer_FeaturelessHead", dissolveShader, null, new Color(0.09f, 0.08f, 0.08f, 1f));
        }

        private static Material CreateOrLoadDissolveMaterial(string matName, Shader shader, Texture2D baseMap, Color baseColor)
        {
            string path = $"{MatAssetRoot}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.shader = shader;
            mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseMap);
            if (mat.HasProperty("_DissolveAmount")) mat.SetFloat("_DissolveAmount", 0f);
            if (mat.HasProperty("_FresnelPower")) mat.SetFloat("_FresnelPower", 3.2f);
            if (mat.HasProperty("_EdgeColor")) mat.SetColor("_EdgeColor", new Color(0.68f, 0.56f, 0.38f, 1f));
            if (mat.HasProperty("_EdgeWidth")) mat.SetFloat("_EdgeWidth", 0.08f);
            if (mat.HasProperty("_NoiseScale")) mat.SetFloat("_NoiseScale", 18.0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static ObserverConfig CreateOrUpdateConfig()
        {
            if (AssetDatabase.LoadAssetAtPath<ObserverConfig>(ConfigAssetPath) != null)
            {
                AssetDatabase.DeleteAsset(ConfigAssetPath);
            }
            ObserverConfig cfg = ScriptableObject.CreateInstance<ObserverConfig>();
            AssetDatabase.CreateAsset(cfg, ConfigAssetPath);

            AudioClip[] footsteps = LoadClips(
                $"{AudioRoot}/Horror/Kenney_Impact_Sounds/Audio/footstep_carpet_000.ogg",
                $"{AudioRoot}/Horror/Kenney_Impact_Sounds/Audio/footstep_carpet_001.ogg",
                $"{AudioRoot}/Horror/Kenney_Impact_Sounds/Audio/footstep_wood_000.ogg");
            AudioClip[] pageTurns = LoadClips(
                $"{AudioRoot}/Horror/Book_Page_Flips/book_flip.1.ogg",
                $"{AudioRoot}/Horror/Book_Page_Flips/book_flip.2.ogg",
                $"{AudioRoot}/Horror/Book_Page_Flips/book_flip.3.ogg",
                $"{AudioRoot}/Horror/Book_Page_Flips/book_flip.4.ogg");
            AudioClip[] breathings = LoadClips(
                $"{AudioRoot}/Horror/Horror_Breathing/horrorbreathing/horrorbreathing.ogg");
            AudioClip vanish = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioRoot}/Ambience/OGA_Ghostly_Humming/ghostly_humming.ogg");
            AudioClip chase = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioRoot}/Horror/Heartbeat_Sounds/heartbeat_fast_0.wav");

            cfg.AssignPlaceholderAudio(footsteps, pageTurns, breathings, vanish, chase);
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static AudioClip[] LoadClips(params string[] paths)
        {
            var list = new List<AudioClip>();
            foreach (string p in paths)
            {
                AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                if (c != null) list.Add(c);
            }
            return list.ToArray();
        }

        private static GameObject BuildObserverPrefab(
            Avatar avatar,
            AnimatorController controller,
            Material suitMat,
            Material handsMat,
            Material headMat,
            ObserverConfig cfg)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ObserverFbxPath);
            if (fbx == null)
            {
                Debug.LogError($"[ObserverSetup] Missing character FBX at {ObserverFbxPath}");
                return null;
            }

            GameObject root = new GameObject("PF_Observer");

            CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.94f, 0f);
            capsule.radius = 0.38f;
            capsule.height = 1.88f;

            NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.38f;
            agent.height = 1.88f;
            agent.speed = 1.4f;
            agent.angularSpeed = 360f;
            agent.acceleration = 12f;
            agent.stoppingDistance = 1.15f;
            agent.enabled = false;

            AudioSource src = root.AddComponent<AudioSource>();
            src.spatialBlend = 1.0f;
            src.minDistance = 1.5f;
            src.maxDistance = 24f;
            src.playOnAwake = false;

            ObserverAI observerAi = root.AddComponent<ObserverAI>();
            ObserverDebugOverlay overlay = root.AddComponent<ObserverDebugOverlay>();

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.name = "ObserverModel";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            model.transform.localRotation = Quaternion.identity;

            Animator anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.avatar = avatar;
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var visibleBodyRenderers = new List<Renderer>();
            var faceDetailObjects = new List<GameObject>();
            var hiddenParts = new HashSet<string>
            {
                "AvatarEyelashes",
                "AvatarLeftCornea",
                "AvatarLeftEyeball",
                "AvatarRightCornea",
                "AvatarRightEyeball",
                "AvatarTeethLower",
                "AvatarTeethUpper",
                "glasses"
            };

            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (hiddenParts.Contains(r.gameObject.name))
                {
                    r.gameObject.SetActive(false);
                    faceDetailObjects.Add(r.gameObject);
                    continue;
                }

                if (r.gameObject.name == "AvatarHead")
                {
                    r.sharedMaterial = headMat;
                }
                else if (r.gameObject.name == "AvatarBody")
                {
                    r.sharedMaterial = handsMat;
                }
                else
                {
                    r.sharedMaterial = suitMat;
                }

                visibleBodyRenderers.Add(r);
            }

            SerializedObject soObserver = new SerializedObject(observerAi);
            soObserver.FindProperty("config").objectReferenceValue = cfg;
            soObserver.FindProperty("animator").objectReferenceValue = anim;
            soObserver.FindProperty("physicalCollider").objectReferenceValue = capsule;
            soObserver.FindProperty("navMeshAgent").objectReferenceValue = agent;
            soObserver.FindProperty("audioSource").objectReferenceValue = src;

            SerializedProperty renderersProp = soObserver.FindProperty("bodyRenderers");
            renderersProp.arraySize = visibleBodyRenderers.Count;
            for (int i = 0; i < visibleBodyRenderers.Count; i++)
            {
                renderersProp.GetArrayElementAtIndex(i).objectReferenceValue = visibleBodyRenderers[i];
            }

            SerializedProperty faceProp = soObserver.FindProperty("atticFinaleFaceObjects");
            faceProp.arraySize = faceDetailObjects.Count;
            for (int i = 0; i < faceDetailObjects.Count; i++)
            {
                faceProp.GetArrayElementAtIndex(i).objectReferenceValue = faceDetailObjects[i];
            }
            soObserver.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject soOverlay = new SerializedObject(overlay);
            soOverlay.FindProperty("observer").objectReferenceValue = observerAi;
            soOverlay.ApplyModifiedPropertiesWithoutUndo();

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return savedPrefab;
        }

        private static void WireIntoHotelSceneAndBakeNavMesh(GameObject observerPrefab, ObserverConfig cfg)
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

            // Remove previous Observer before NavMesh bake so its collider is never baked in
            Transform existingObs = systemsRoot.transform.Find("Observer");
            if (existingObs != null)
            {
                Object.DestroyImmediate(existingObs.gameObject);
            }

            // 1. Setup and Bake NavMeshSurface without altering any room/corridor geometry
            Transform navTr = systemsRoot.transform.Find("NavigationSurface");
            GameObject navGo = navTr != null ? navTr.gameObject : new GameObject("NavigationSurface");
            navGo.transform.SetParent(systemsRoot.transform, false);

            NavMeshSurface navSurface = navGo.GetComponent<NavMeshSurface>();
            if (navSurface == null)
            {
                navSurface = navGo.AddComponent<NavMeshSurface>();
            }
            navSurface.collectObjects = CollectObjects.All;
            navSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            navSurface.BuildNavMesh();

            // 2. Setup validated corridor & lobby anchor transforms
            Transform anchorsRootTr = systemsRoot.transform.Find("ObserverAnchors");
            if (anchorsRootTr != null)
            {
                Object.DestroyImmediate(anchorsRootTr.gameObject);
            }
            GameObject anchorsRoot = new GameObject("ObserverAnchors");
            anchorsRoot.transform.SetParent(systemsRoot.transform, false);

            var anchorList = new List<Transform>();
            if (cfg != null && cfg.DefaultTeleportPatterns != null)
            {
                foreach (ObserverTeleportPattern p in cfg.DefaultTeleportPatterns)
                {
                    GameObject a = new GameObject(p.PatternId);
                    a.transform.SetParent(anchorsRoot.transform, false);
                    a.transform.position = p.Position;
                    if (p.ForwardDirection.sqrMagnitude > 0.01f)
                    {
                        a.transform.rotation = Quaternion.LookRotation(p.ForwardDirection.normalized, Vector3.up);
                    }
                    anchorList.Add(a.transform);
                }
            }

            // 3. Instantiate PF_Observer under --- SYSTEMS ---
            GameObject obsInstance = (GameObject)PrefabUtility.InstantiatePrefab(observerPrefab);
            obsInstance.name = "Observer";
            obsInstance.transform.SetParent(systemsRoot.transform, false);
            obsInstance.transform.position = new Vector3(0f, 0f, 32f);

            ObserverAI obsAi = obsInstance.GetComponent<ObserverAI>();
            TensionDirector director = Object.FindAnyObjectByType<TensionDirector>();
            FirstPersonController fpc = Object.FindAnyObjectByType<FirstPersonController>();
            Camera mainCam = Camera.main;

            SerializedObject so = new SerializedObject(obsAi);
            so.FindProperty("tensionDirector").objectReferenceValue = director;
            so.FindProperty("playerController").objectReferenceValue = fpc;
            so.FindProperty("playerTransform").objectReferenceValue = fpc != null ? fpc.transform : null;
            so.FindProperty("playerCamera").objectReferenceValue = mainCam;

            SerializedProperty anchorsProp = so.FindProperty("sceneTeleportAnchors");
            anchorsProp.arraySize = anchorList.Count;
            for (int i = 0; i < anchorList.Count; i++)
            {
                anchorsProp.GetArrayElementAtIndex(i).objectReferenceValue = anchorList[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(obsInstance);
            EditorUtility.SetDirty(navGo);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
    }
}
