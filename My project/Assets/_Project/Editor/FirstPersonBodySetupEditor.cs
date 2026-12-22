using System.IO;
using System.Linq;
using EndlessHallway.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace EndlessHallway.EditorTools
{
    /// <summary>
    /// Builds the full-body first-person rig into PF_Player:
    ///  - Daniel's humanoid body (the same man the Observer is made from) under the player root,
    ///  - AC_PlayerBody animator (idle / walk / run / crouch / air) driven by FirstPersonBody,
    ///  - a flashlight model held in the right hand, with a real-time spot beam at the lens.
    /// Existing player scripts, camera and lights are untouched. Safe to run again: it replaces
    /// only what it created.
    /// Optional better clips (Mixamo "Breathing Idle", "Running", "Jump", "Crouch Idle") are picked up
    /// automatically from Art/DownloadedAssets/06_Animations/Player when present.
    /// </summary>
    public static class FirstPersonBodySetupEditor
    {
        private const string PlayerPrefab = "Assets/_Project/Prefabs/PF_Player.prefab";
        private const string BodyModel = "Assets/_Project/Art/DownloadedAssets/05_Characters/Observer/Indian_Man_In_Suit/source/Male Standing Pose.fbx";
        private const string TexDir = "Assets/_Project/Art/DownloadedAssets/05_Characters/Observer/Indian_Man_In_Suit/textures";
        private const string ObserverAnims = "Assets/_Project/Art/DownloadedAssets/06_Animations/Observer";
        private const string PlayerAnims = "Assets/_Project/Art/DownloadedAssets/06_Animations/Player";
        private const string FlashlightModel = "Assets/_Project/Art/DownloadedAssets/10_ImportedLibrary/Flashlight/flashlight.fbx";
        private const string ClickClip = "Assets/_Project/Art/DownloadedAssets/08_Audio/Elevator/Kenney_Interface_Sounds/Audio/click_003.ogg";
        private const string ClickOffClip = "Assets/_Project/Art/DownloadedAssets/08_Audio/Elevator/Kenney_Interface_Sounds/Audio/click_002.ogg";
        private const string AnimDir = "Assets/_Project/Animations/Player";
        private const string ControllerPath = AnimDir + "/AC_PlayerBody.controller";
        private const string MatDir = "Assets/_Project/Art/Materials/Player";

        private const string BodyName = "PlayerBody_Daniel";
        private const string HoldTargetName = "FlashlightHoldTarget";
        private const string FlashlightName = "HeldFlashlight";

        // Real torch: 25 cm long; the FBX is 0.5 m along +Z with the lens at z = 0.5.
        private const float TorchLength = 0.25f;
        private const float TorchModelLength = 0.5f;
        private const float GripFromTail = 0.36f; // fraction of the length where the fist closes

        [MenuItem("Tools/The Endless Hallway/Player/Build Full-Body First Person")]
        public static void BuildMenu()
        {
            Debug.Log("[FirstPersonBody] " + Build());
        }

        public static string Build()
        {
            var log = new System.Text.StringBuilder();
            EnsureLoopingClips(log);
            Material[] mats = EnsureMaterials();
            AnimatorController controller = BuildController(log);

            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefab);
            try
            {
                FirstPersonController fpc = root.GetComponent<FirstPersonController>();
                Transform pivot = fpc != null ? fpc.CameraPivot : root.transform.Find("CameraPivot");
                if (fpc == null || pivot == null) return "PF_Player has no FirstPersonController/CameraPivot; nothing changed.";

                // Replace earlier builds.
                Transform old = root.transform.Find(BodyName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                Transform oldTarget = pivot.Find(HoldTargetName);
                if (oldTarget != null) Object.DestroyImmediate(oldTarget.gameObject);

                // ---- Body
                GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(BodyModel);
                GameObject body = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform);
                body.name = BodyName;
                body.transform.localPosition = new Vector3(0f, 0f, -0.10f);
                body.transform.localRotation = Quaternion.identity;

                Animator anim = body.GetComponent<Animator>();
                anim.runtimeAnimatorController = controller;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                anim.updateMode = AnimatorUpdateMode.Normal;

                // Scale so the model's eyes sit at the controller's standing eye height.
                SerializedObject so = new SerializedObject(fpc);
                float eyeY = so.FindProperty("standingEyeY").floatValue;
                Transform eye = anim.GetBoneTransform(HumanBodyBones.LeftEye);
                if (eye == null) eye = anim.GetBoneTransform(HumanBodyBones.Head);
                float modelEye = eye.position.y - root.transform.position.y;
                float scale = Mathf.Clamp(eyeY / Mathf.Max(0.5f, modelEye), 0.85f, 1.15f);
                body.transform.localScale = Vector3.one * scale;
                log.AppendLine($"body scaled {scale:F3} (model eye {modelEye:F2} m -> {eyeY:F2} m)");

                foreach (SkinnedMeshRenderer smr in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    smr.updateWhenOffscreen = true;
                    smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    smr.receiveShadows = true;
                    string n = smr.name.ToLowerInvariant();
                    if (n == "outfit") smr.sharedMaterials = Enumerable.Repeat(mats[0], smr.sharedMaterials.Length).ToArray();
                    else if (n == "avatarbody") smr.sharedMaterials = Enumerable.Repeat(mats[1], smr.sharedMaterials.Length).ToArray();
                    else if (n == "avatarhead") smr.sharedMaterials = Enumerable.Repeat(mats[2], smr.sharedMaterials.Length).ToArray();
                }

                // ---- Hold point in front of the view (right hand, chest height, ~arm's length).
                GameObject target = new GameObject(HoldTargetName);
                target.transform.SetParent(pivot, false);
                // Lower right of the view, a little under arm's length; rolled so the knuckles face out
                // and the thumb sits on top, the way a torch is really held.
                target.transform.localPosition = new Vector3(0.18f, -0.17f, 0.30f);
                target.transform.localRotation = Quaternion.Euler(4f, -2f, 75f);

                FirstPersonBody fpBody = body.AddComponent<FirstPersonBody>();
                SerializedObject bso = new SerializedObject(fpBody);
                bso.FindProperty("controller").objectReferenceValue = fpc;
                bso.FindProperty("holdTarget").objectReferenceValue = target.transform;
                bso.ApplyModifiedPropertiesWithoutUndo();

                // ---- Flashlight in the right hand.
                fpBody.GetItemPoseInHand(out Vector3 gripLocal, out Quaternion gripRot);
                Transform hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
                GameObject torch = new GameObject(FlashlightName);
                torch.transform.SetParent(hand, false);
                torch.transform.localPosition = gripLocal;
                torch.transform.localRotation = gripRot;
                // Undo the hand's world scale so the torch keeps its real size.
                float handScale = hand.lossyScale.x;
                torch.transform.localScale = Vector3.one / Mathf.Max(0.0001f, handScale);

                GameObject torchModelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FlashlightModel);
                GameObject torchModel = (GameObject)PrefabUtility.InstantiatePrefab(torchModelAsset, torch.transform);
                torchModel.name = "FlashlightModel";
                float modelScale = TorchLength / TorchModelLength;
                torchModel.transform.localScale = Vector3.one * modelScale;
                torchModel.transform.localRotation = Quaternion.identity;
                // Grip point at the origin of the HeldFlashlight transform.
                torchModel.transform.localPosition = new Vector3(0f, 0f, -TorchLength * GripFromTail);
                Renderer[] torchRenderers = torchModel.GetComponentsInChildren<Renderer>(true);
                foreach (Renderer r in torchRenderers)
                {
                    // The torch must not shadow its own beam.
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }

                GameObject beamGo = new GameObject("FlashlightBeam");
                beamGo.transform.SetParent(torch.transform, false);
                beamGo.transform.localPosition = new Vector3(0f, 0f, TorchLength * (1f - GripFromTail) + 0.01f);
                beamGo.transform.localRotation = Quaternion.identity;
                Light beam = beamGo.AddComponent<Light>();
                beam.type = LightType.Spot;
                beamGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();

                AudioSource click = torch.AddComponent<AudioSource>();
                click.playOnAwake = false;
                click.spatialBlend = 0f;
                click.volume = 0.7f;

                PlayerFlashlight flash = torch.AddComponent<PlayerFlashlight>();
                SerializedObject fso = new SerializedObject(flash);
                fso.FindProperty("beam").objectReferenceValue = beam;
                fso.FindProperty("body").objectReferenceValue = fpBody;
                fso.FindProperty("controller").objectReferenceValue = fpc;
                SerializedProperty rends = fso.FindProperty("modelRenderers");
                rends.arraySize = torchRenderers.Length;
                for (int i = 0; i < torchRenderers.Length; i++) rends.GetArrayElementAtIndex(i).objectReferenceValue = torchRenderers[i];
                Transform lantern = root.transform.Find("Finale_HandLantern");
                fso.FindProperty("putAwayWhileActive").objectReferenceValue = lantern != null ? lantern.gameObject : null;
                fso.FindProperty("clickSource").objectReferenceValue = click;
                fso.FindProperty("clickOn").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickClip);
                fso.FindProperty("clickOff").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickOffClip);
                fso.ApplyModifiedPropertiesWithoutUndo();
                flash.ApplyBeamSettings();

                // Camera: the body is close to the lens; a shorter near plane stops the hand clipping.
                Camera cam = pivot.GetComponentInChildren<Camera>(true);
                if (cam != null && cam.nearClipPlane > 0.05f)
                {
                    cam.nearClipPlane = 0.05f;
                    log.AppendLine("camera near plane 0.05");
                }

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefab);
                log.AppendLine($"PF_Player: body '{BodyName}', hold target, flashlight '{FlashlightName}' with beam built.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return log.ToString();
        }

        // ------------------------------------------------------------------ Clips

        private static void EnsureLoopingClips(System.Text.StringBuilder log)
        {
            // Player copies of the Observer's Mixamo takes, locked in place on the centre of mass.
            // The Observer's own clips keep their original settings.
            EnsurePlayerClip($"{ObserverAnims}/Walking.fbx", "Player_Walk", true, log);
            EnsurePlayerClip($"{ObserverAnims}/Stop Walking.fbx", "Player_Settle", false, log);
            // The crouch take is authored turned ~45 deg off forward; face it along the body orientation instead.
            EnsurePlayerClip($"{ObserverAnims}/Crouched Walking.fbx", "Player_CrouchWalk", true, log, keepOriginalOrientation: false);
            SetLoop(BodyModel, log);
            if (AssetDatabase.IsValidFolder(PlayerAnims))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { PlayerAnims }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    string n = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                    if (!n.Contains("jump") && !n.Contains("land")) SetLoop(path, log);
                }
            }
        }

        private static void SetLoop(string path, System.Text.StringBuilder log)
        {
            ModelImporter imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) return;
            ModelImporterClipAnimation[] clips = imp.clipAnimations;
            if (clips == null || clips.Length == 0) clips = imp.defaultClipAnimations;
            bool changed = false;
            foreach (ModelImporterClipAnimation c in clips)
            {
                if (c.loopTime) continue;
                c.loopTime = true;
                c.loopPose = true;
                changed = true;
            }
            if (!changed) return;
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
            log.AppendLine($"looping enabled: {Path.GetFileName(path)}");
        }

        /// <summary>Adds (or refreshes) an in-place clip entry on a Mixamo FBX without touching its other clips.</summary>
        private static void EnsurePlayerClip(string path, string clipName, bool loop, System.Text.StringBuilder log, bool keepOriginalOrientation = true)
        {
            ModelImporter imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) return;
            var clips = (imp.clipAnimations != null && imp.clipAnimations.Length > 0 ? imp.clipAnimations : imp.defaultClipAnimations).ToList();
            ModelImporterClipAnimation src = clips[0];
            ModelImporterClipAnimation c = clips.FirstOrDefault(x => x.name == clipName);
            bool isNew = c == null;
            if (isNew)
            {
                c = new ModelImporterClipAnimation
                {
                    name = clipName,
                    takeName = src.takeName,
                    firstFrame = src.firstFrame,
                    lastFrame = src.lastFrame,
                };
            }
            bool dirty = isNew
                || c.loopTime != loop || !c.lockRootRotation || !c.lockRootHeightY || !c.lockRootPositionXZ
                || c.keepOriginalPositionXZ || !c.keepOriginalPositionY || c.keepOriginalOrientation != keepOriginalOrientation;
            if (!dirty) return;
            c.loopTime = loop;
            c.loopPose = loop;
            c.lockRootRotation = true;
            c.keepOriginalOrientation = keepOriginalOrientation;
            c.lockRootHeightY = true;
            c.keepOriginalPositionY = true;
            c.lockRootPositionXZ = true;
            c.keepOriginalPositionXZ = false; // centre of mass: hips stay over the feet
            if (isNew) clips.Add(c);
            imp.clipAnimations = clips.ToArray();
            imp.SaveAndReimport();
            log.AppendLine($"in-place clip {clipName} on {Path.GetFileName(path)}");
        }

        private static AnimationClip NamedClip(string path, string clipName)
        {
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => c.name == clipName) ?? Clip(path);
        }

        private static AnimationClip Clip(string path)
        {
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        }

        /// <summary>First clip in the optional Player folder whose file name contains any of the keys.</summary>
        private static AnimationClip Optional(params string[] keys)
        {
            if (!AssetDatabase.IsValidFolder(PlayerAnims)) return null;
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { PlayerAnims }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string n = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                if (keys.Any(k => n.Contains(k))) return Clip(path);
            }
            return null;
        }

        // ------------------------------------------------------------------ Animator

        private static AnimatorController BuildController(System.Text.StringBuilder log)
        {
            EnsureFolder(AnimDir);
            AssetDatabase.DeleteAsset(ControllerPath);
            AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("StrideRate", AnimatorControllerParameterType.Float);
            ac.AddParameter("Moving", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Sprint", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Airborne", AnimatorControllerParameterType.Bool);
            ac.parameters = ac.parameters.Select(p => { if (p.name == "StrideRate") p.defaultFloat = 1f; return p; }).ToArray();

            AnimationClip standPose = Clip(BodyModel);
            AnimationClip walk = NamedClip($"{ObserverAnims}/Walking.fbx", "Player_Walk");
            AnimationClip crouchWalk = NamedClip($"{ObserverAnims}/Crouched Walking.fbx", "Player_CrouchWalk");
            // "Stop Walking" ends on a relaxed stance with the arms down; held on its last frame it is a far
            // better idle than the T-ish showroom pose the model ships in. Breathing is added procedurally.
            AnimationClip settle = NamedClip($"{ObserverAnims}/Stop Walking.fbx", "Player_Settle");
            AnimationClip idleOptional = Optional("idle", "breath");
            AnimationClip idle = idleOptional ?? settle ?? standPose;
            AnimationClip run = Optional("run", "jog", "sprint");
            AnimationClip crouchIdle = Optional("crouch idle", "crouching idle", "crouchidle");
            AnimationClip jump = Optional("jump");
            log.AppendLine($"clips: idle={idle?.name} walk={walk?.name} run={(run != null ? run.name : "walk x1.7")} crouch={crouchWalk?.name} crouchIdle={(crouchIdle != null ? crouchIdle.name : "crouch walk held")} air={(jump != null ? jump.name : "crouch pose")}");

            AnimatorStateMachine sm = ac.layers[0].stateMachine;
            AnimatorState sIdle = sm.AddState("Idle", new Vector3(300, 0));
            sIdle.motion = idle;
            if (idleOptional == null && settle != null)
            {
                sIdle.speed = 0f;
                sIdle.cycleOffset = 0.985f;
            }
            sm.defaultState = sIdle;

            AnimatorState sWalk = sm.AddState("Walk", new Vector3(300, 100));
            sWalk.motion = walk;
            sWalk.speedParameterActive = true;
            sWalk.speedParameter = "StrideRate";

            AnimatorState sRun = sm.AddState("Run", new Vector3(300, 200));
            sRun.motion = run != null ? run : walk;
            sRun.speedParameterActive = true;
            sRun.speedParameter = "StrideRate";
            // Without a dedicated run clip the walk cycle is played faster with a longer reach.

            AnimatorState sCrouchIdle = sm.AddState("CrouchIdle", new Vector3(600, 0));
            sCrouchIdle.motion = crouchIdle != null ? crouchIdle : crouchWalk;
            // Held crouch-walk frame doubles as a crouch idle when no dedicated clip exists.
            sCrouchIdle.speed = crouchIdle != null ? 1f : 0f;

            AnimatorState sCrouchWalk = sm.AddState("CrouchWalk", new Vector3(600, 100));
            sCrouchWalk.motion = crouchWalk;
            sCrouchWalk.speedParameterActive = true;
            sCrouchWalk.speedParameter = "StrideRate";

            AnimatorState sAir = sm.AddState("Air", new Vector3(0, 100));
            sAir.motion = jump != null ? jump : crouchWalk;
            sAir.speed = jump != null ? 1f : 0f;

            // Ground locomotion.
            Link(sIdle, sWalk, 0.18f, ("Moving", true), ("Crouch", false));
            Link(sWalk, sIdle, 0.22f, ("Moving", false));
            Link(sWalk, sRun, 0.2f, ("Sprint", true));
            Link(sRun, sWalk, 0.25f, ("Sprint", false));
            Link(sRun, sIdle, 0.25f, ("Moving", false));
            Link(sIdle, sCrouchIdle, 0.3f, ("Crouch", true), ("Moving", false));
            Link(sIdle, sCrouchWalk, 0.3f, ("Crouch", true), ("Moving", true));
            Link(sWalk, sCrouchWalk, 0.3f, ("Crouch", true));
            Link(sRun, sCrouchWalk, 0.3f, ("Crouch", true));
            Link(sCrouchIdle, sCrouchWalk, 0.2f, ("Moving", true));
            Link(sCrouchWalk, sCrouchIdle, 0.2f, ("Moving", false));
            // Standing up.
            Link(sCrouchIdle, sIdle, 0.35f, ("Crouch", false));
            Link(sCrouchWalk, sWalk, 0.35f, ("Crouch", false));

            // Air from anywhere, landing back into the right ground state.
            AnimatorStateTransition toAir = sm.AddAnyStateTransition(sAir);
            toAir.AddCondition(AnimatorConditionMode.If, 0, "Airborne");
            toAir.duration = 0.15f;
            toAir.canTransitionToSelf = false;
            toAir.hasExitTime = false;
            Link(sAir, sIdle, 0.12f, ("Airborne", false), ("Moving", false));
            Link(sAir, sWalk, 0.12f, ("Airborne", false), ("Moving", true));

            EditorUtility.SetDirty(ac);
            AssetDatabase.SaveAssets();
            return ac;
        }

        private static void Link(AnimatorState from, AnimatorState to, float duration, params (string param, bool value)[] conditions)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = duration;
            t.interruptionSource = TransitionInterruptionSource.Destination;
            foreach ((string param, bool value) in conditions)
            {
                t.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, param);
            }
        }

        // ------------------------------------------------------------------ Materials

        private static Material[] EnsureMaterials()
        {
            EnsureFolder(MatDir);
            return new[]
            {
                Lit("MAT_Daniel_Suit", $"{TexDir}/ARARAT_Color_1K.jpeg", 0.28f),
                Lit("MAT_Daniel_Skin", $"{TexDir}/AvatarBodyMale_Color_1K.jpeg", 0.38f),
                Lit("MAT_Daniel_Head", $"{TexDir}/AvatarHeadMale_Color_1K.jpeg", 0.38f),
            };
        }

        private static Material Lit(string name, string albedo, float smoothness)
        {
            string path = $"{MatDir}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(albedo));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
