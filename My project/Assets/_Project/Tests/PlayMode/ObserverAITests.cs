using System.Collections;
using System.Collections.Generic;
using EndlessHallway.Director;
using EndlessHallway.Observer;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessHallway.Tests.PlayMode
{
    public class ObserverAITests
    {
        private static readonly Vector3 SandboxOrigin = new Vector3(500f, 0f, 500f);

        private class MockLoopProvider : ILoopContextProvider
        {
            public int CurrentLoop { get; set; } = 3;
            public int RecentFailedLoops { get; set; } = 0;
            public bool IsPlayerInCorridor { get; set; } = true;
        }

        private class MockFailureBridge : IObserverFailureBridge
        {
            public int CaughtCount { get; private set; }
            public void NotifyObserverCaughtPlayer(ObserverAI observer) => CaughtCount++;
        }

        private readonly List<Object> _created = new List<Object>();
        private Keyboard _testKeyboard;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _savedEditorInputBehavior;
        private InputSettings.BackgroundBehavior _savedBackgroundBehavior;
        private bool _hasSavedEditorInputBehavior;
#endif

        [TearDown]
        public void Cleanup()
        {
            if (_testKeyboard != null)
            {
                InputSystem.QueueStateEvent(_testKeyboard, new KeyboardState());
                InputSystem.RemoveDevice(_testKeyboard);
                _testKeyboard = null;
            }

#if UNITY_EDITOR
            if (_hasSavedEditorInputBehavior)
            {
                InputSystem.settings.editorInputBehaviorInPlayMode = _savedEditorInputBehavior;
                InputSystem.settings.backgroundBehavior = _savedBackgroundBehavior;
                _hasSavedEditorInputBehavior = false;
            }
#endif

            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }
            _created.Clear();
        }

        private ObserverAI CreateSandboxObserver(
            out ObserverConfig cfg,
            out GameObject playerObj,
            out Camera cam,
            Vector3 playerOffset,
            Vector3 playerEuler)
        {
            cfg = ScriptableObject.CreateInstance<ObserverConfig>();
            _created.Add(cfg);

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "TestFloor";
            floor.transform.position = SandboxOrigin + new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(80f, 1f, 80f);
            _created.Add(floor);

            playerObj = new GameObject("TestPlayer");
            playerObj.transform.position = SandboxOrigin + playerOffset;
            playerObj.transform.rotation = Quaternion.Euler(playerEuler);
            _created.Add(playerObj);

            GameObject camObj = new GameObject("TestCamera");
            camObj.transform.SetParent(playerObj.transform, false);
            camObj.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            _created.Add(camObj);

            GameObject obsGo = new GameObject("TestObserver");
            obsGo.transform.position = SandboxOrigin + new Vector3(0f, 0f, 10f);
            CapsuleCollider cap = obsGo.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 0.94f, 0f);
            cap.radius = 0.38f;
            cap.height = 1.88f;
            _created.Add(obsGo);

            ObserverAI obs = obsGo.AddComponent<ObserverAI>();
            obs.Initialize(cfg, cam, playerObj.transform, null, null, false);
            Physics.SyncTransforms();
            return obs;
        }

        [Test]
        public void Test01_StateTransitionsCoverAllSixStates()
        {
            ObserverAI obs = CreateSandboxObserver(out _, out _, out _, new Vector3(0f, 0f, -15f), Vector3.zero);
            Assert.AreEqual(ObserverState.Dormant, obs.CurrentState);

            obs.AppearAt(SandboxOrigin + new Vector3(0f, 0f, 12f), Vector3.forward, ObserverState.Watching);
            Assert.AreEqual(ObserverState.Watching, obs.CurrentState);

            Assert.IsTrue(obs.EscalateStalking());
            Assert.AreEqual(ObserverState.Stalking, obs.CurrentState);

            Assert.IsTrue(obs.TriggerFullChase(null));
            Assert.AreEqual(ObserverState.Chase, obs.CurrentState);
            Assert.IsTrue(obs.IsChaseActive);

            Assert.IsTrue(obs.RequestDisappearance());
            Assert.AreEqual(ObserverState.Vanish, obs.CurrentState);

            obs.StepObserver(2.0f);
            Assert.AreEqual(ObserverState.Dormant, obs.CurrentState);

            obs.AppearAt(SandboxOrigin + new Vector3(0f, 0f, 12f), Vector3.back, ObserverState.Lowered);
            Assert.AreEqual(ObserverState.Lowered, obs.CurrentState);
        }

        [Test]
        public void Test02_VisibilityDetectionUsesCameraFrustumAndLineOfSight()
        {
            ObserverAI obs = CreateSandboxObserver(out _, out GameObject player, out _, Vector3.zero, Vector3.zero);
            obs.AppearAt(SandboxOrigin + new Vector3(0f, 0f, 10f), Vector3.forward, ObserverState.Watching);

            // Facing Observer directly (+Z)
            obs.StepObserver(0.05f);
            Assert.IsTrue(obs.IsVisibleToPlayer, "Observer in center of camera FOV with no wall should be visible.");
            Assert.IsTrue(obs.IsPlayerLookingAtObserver, "Observer in center of FOV should register direct gaze.");

            // Rotate player 180 deg away (-Z) at identical distance (10m)
            player.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            obs.StepObserver(0.05f);
            Assert.IsFalse(obs.IsVisibleToPlayer, "Observer behind player camera must NOT be marked visible based on distance alone.");
            Assert.IsFalse(obs.IsPlayerLookingAtObserver);
        }

        [Test]
        public void Test03_OcclusionBehindWallsBlocksVisibility()
        {
            ObserverAI obs = CreateSandboxObserver(out _, out _, out _, Vector3.zero, Vector3.zero);

            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "OcclusionWall";
            wall.transform.position = SandboxOrigin + new Vector3(0f, 1.5f, 5f);
            wall.transform.localScale = new Vector3(8f, 4f, 0.5f);
            _created.Add(wall);
            Physics.SyncTransforms();

            obs.AppearAt(SandboxOrigin + new Vector3(0f, 0f, 12f), Vector3.forward, ObserverState.Watching);

            for (int i = 0; i < 10; i++)
            {
                obs.StepObserver(0.1f);
            }

            Assert.IsFalse(obs.IsVisibleToPlayer, "Solid wall between camera and Observer must block visibility.");
            Assert.IsFalse(obs.IsPlayerLookingAtObserver);
            Assert.AreEqual(ObserverState.Watching, obs.CurrentState, "Occluded Observer must not false-vanish through walls.");
        }

        [Test]
        public void Test04_ObserverStopsImmediatelyWhenWatched()
        {
            ObserverAI obs = CreateSandboxObserver(out _, out GameObject player, out _, Vector3.zero, new Vector3(0f, 180f, 0f));
            obs.AppearAt(SandboxOrigin + new Vector3(0f, 0f, 12f), Vector3.back, ObserverState.Stalking);

            obs.StepObserver(0.5f);
            Assert.IsTrue(obs.HasUnseenMovementOccurring, "Unseen Stalking Observer should actively move.");
            Vector3 posBeforeLook = obs.transform.position;

            // Player turns to face +Z (looking directly at Observer)
            player.transform.rotation = Quaternion.identity;
            obs.StepObserver(0.1f);
            Assert.IsTrue(obs.IsVisibleToPlayer);
            Assert.IsFalse(obs.HasUnseenMovementOccurring, "Observed Stalking Observer must stop moving immediately.");

            Vector3 posAfterLook = obs.transform.position;
            Assert.LessOrEqual(Vector3.Distance(posBeforeLook, posAfterLook), 0.01f);
        }

        [Test]
        public void Test05_ObserverMovesTowardPlayerWhenUnseen()
        {
            ObserverAI obs = CreateSandboxObserver(out _, out GameObject player, out _, Vector3.zero, new Vector3(0f, 180f, 0f));
            obs.AppearAt(SandboxOrigin + new Vector3(0f, 0f, 14f), Vector3.back, ObserverState.Stalking);

            float initialDistance = Vector3.Distance(obs.transform.position, player.transform.position);
            for (int i = 0; i < 10; i++)
            {
                obs.StepObserver(0.25f);
            }

            float finalDistance = Vector3.Distance(obs.transform.position, player.transform.position);
            Assert.Less(finalDistance, initialDistance - 1.5f, "Unseen Stalking Observer must advance steadily toward player.");
        }

        [Test]
        public void Test06_RunningTriggersChaseInWatchingState()
        {
            ObserverAI obs = CreateSandboxObserver(out _, out _, out _, Vector3.zero, new Vector3(0f, 180f, 0f));
            obs.AppearAt(SandboxOrigin + new Vector3(0f, 0f, 10f), Vector3.forward, ObserverState.Watching);

            obs.SetManualLoopAndDreadOverrides(3, 60f, true);
            obs.StepObserver(0.05f);

            Assert.AreEqual(ObserverState.Chase, obs.CurrentState, "Sprinting while Observer is Watching must trigger Chase.");
            Assert.IsTrue(obs.IsChaseActive);
        }

        [Test]
        public void Test07_RunningTriggersChaseInLoweredState()
        {
            ObserverAI obs = CreateSandboxObserver(out _, out _, out _, Vector3.zero, new Vector3(0f, 180f, 0f));
            obs.AppearAt(SandboxOrigin + new Vector3(0f, 0f, 10f), Vector3.back, ObserverState.Lowered);

            obs.SetManualLoopAndDreadOverrides(3, 60f, true);
            obs.StepObserver(0.05f);

            Assert.AreEqual(ObserverState.Chase, obs.CurrentState, "Sprinting while Observer is Lowered must trigger Chase.");
            Assert.IsTrue(obs.IsChaseActive);
        }

        [Test]
        public void Test08_ApproachingObserverTriggersVanish()
        {
            ObserverAI obs = CreateSandboxObserver(out _, out GameObject player, out _, Vector3.zero, new Vector3(0f, 180f, 0f));
            obs.AppearAt(SandboxOrigin + new Vector3(0f, 0f, 10f), Vector3.back, ObserverState.Watching);

            // Approach inside approachVanishDistance (2.6m) without sprinting
            player.transform.position = SandboxOrigin + new Vector3(0f, 0f, 8.2f);
            obs.StepObserver(0.05f);

            Assert.AreEqual(ObserverState.Vanish, obs.CurrentState, "Approaching Watching Observer closely must trigger Vanish.");

            // Complete dissolve duration
            obs.StepObserver(1.5f);
            Assert.AreEqual(ObserverState.Dormant, obs.CurrentState);
        }

        [Test]
        public void Test09_TeleportPositionsValidateObstaclesFloorAndVisibility()
        {
            ObserverAI obs = CreateSandboxObserver(out _, out _, out _, Vector3.zero, Vector3.zero);
            obs.SetManualLoopAndDreadOverrides(3, 50f, false);

            // 1. Inside camera FOV (front +Z) -> rejected as VisibleToPlayer
            var visiblePattern = new ObserverTeleportPattern
            {
                PatternId = "FrontVisible",
                Position = SandboxOrigin + new Vector3(0f, 0f, 10f),
                ForwardDirection = Vector3.back,
                PreferredState = ObserverState.Watching,
                MinLoop = 1
            };
            var resVisible = obs.TryTeleportWithPattern(visiblePattern, ObserverState.Watching, true, true);
            Assert.IsFalse(resVisible.IsValid);
            Assert.AreEqual("VisibleToPlayer", resVisible.RejectionReason);

            // 2. Inside solid wall behind player -> rejected as ObstructedByGeometry
            GameObject blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blocker.transform.position = SandboxOrigin + new Vector3(0f, 1f, -10f);
            blocker.transform.localScale = new Vector3(2f, 3f, 2f);
            _created.Add(blocker);
            Physics.SyncTransforms();

            var wallPattern = new ObserverTeleportPattern
            {
                PatternId = "WallBlocked",
                Position = SandboxOrigin + new Vector3(0f, 0f, -10f),
                ForwardDirection = Vector3.forward,
                PreferredState = ObserverState.Watching,
                MinLoop = 1
            };
            var resWall = obs.TryTeleportWithPattern(wallPattern, ObserverState.Watching, true, true);
            Assert.IsFalse(resWall.IsValid);
            Assert.AreEqual("ObstructedByGeometry", resWall.RejectionReason);

            // 3. Outside floor bounds (empty air) -> rejected as NoValidFloor
            var voidPattern = new ObserverTeleportPattern
            {
                PatternId = "NoFloorVoid",
                Position = SandboxOrigin + new Vector3(120f, 0f, 0f),
                ForwardDirection = Vector3.forward,
                PreferredState = ObserverState.Watching,
                MinLoop = 1
            };
            var resVoid = obs.TryTeleportWithPattern(voidPattern, ObserverState.Watching, false, true);
            Assert.IsFalse(resVoid.IsValid);
            Assert.AreEqual("NoValidFloor", resVoid.RejectionReason);

            // 4. Behind player camera (-Z), clear floor, outside obstacles -> Valid!
            var validPattern = new ObserverTeleportPattern
            {
                PatternId = "BehindPlayerClear",
                Position = SandboxOrigin + new Vector3(4f, 0f, -10f),
                ForwardDirection = Vector3.forward,
                PreferredState = ObserverState.Watching,
                MinLoop = 1
            };
            var resValid = obs.TryTeleportWithPattern(validPattern, ObserverState.Watching, true, true);
            Assert.IsTrue(resValid.IsValid, $"Expected valid teleport behind player, got rejection: {resValid.RejectionReason}");
            Assert.AreEqual(ObserverState.Watching, obs.CurrentState);
        }

        [Test]
        public void Test10_TeleportPatternDoesNotRepeatWithinLoopAndResetsOnNewLoop()
        {
            ObserverAI obs = CreateSandboxObserver(out _, out _, out _, Vector3.zero, Vector3.zero);
            obs.SetManualLoopAndDreadOverrides(3, 50f, false);

            var patternA = new ObserverTeleportPattern
            {
                PatternId = "Corridor_Alcove_Test",
                Position = SandboxOrigin + new Vector3(0f, 0f, -12f),
                ForwardDirection = Vector3.forward,
                PreferredState = ObserverState.Watching,
                MinLoop = 1
            };

            var firstTry = obs.TryTeleportWithPattern(patternA, ObserverState.Watching, true, true);
            Assert.IsTrue(firstTry.IsValid);

            var secondTrySameLoop = obs.TryTeleportWithPattern(patternA, ObserverState.Watching, true, true);
            Assert.IsFalse(secondTrySameLoop.IsValid, "Same teleport pattern must not repeat in the same loop.");
            Assert.AreEqual("PatternAlreadyUsedThisLoop", secondTrySameLoop.RejectionReason);

            // Advance to Loop 4 -> pattern is eligible again!
            obs.NotifyLoopChanged(4);
            obs.SetManualLoopAndDreadOverrides(4, 50f, false);
            var thirdTryNextLoop = obs.TryTeleportWithPattern(patternA, ObserverState.Watching, true, true);
            Assert.IsTrue(thirdTryNextLoop.IsValid, "Pattern history must reset cleanly when loop increments.");
        }

        [Test]
        public void Test11_DirectorIntegrationWorksWithoutCircularDependencies()
        {
            ObserverAI obs = CreateSandboxObserver(out ObserverConfig cfg, out _, out _, Vector3.zero, Vector3.zero);
            var loopMock = new MockLoopProvider { CurrentLoop = 4, IsPlayerInCorridor = true };
            obs.SetIntegrations(loopMock, null, null, null, null);

            GameObject dirGo = new GameObject("TestDirector");
            _created.Add(dirGo);
            TensionDirector director = dirGo.AddComponent<TensionDirector>();
            TensionDirectorConfig dirCfg = ScriptableObject.CreateInstance<TensionDirectorConfig>();
            _created.Add(dirCfg);

            ScareEvent appearEvt = ScriptableObject.CreateInstance<ScareEvent>();
            appearEvt.Configure("ObserverAppearance", ScareEventType.ObserverAppearance, 3, 8, 40f, 60f, 1.0f, ScarePrecondition.RequiresObserverReady, 0f, 0, false, false, 0f, 6f);
            _created.Add(appearEvt);

            ScareEvent chaseEvt = ScriptableObject.CreateInstance<ScareEvent>();
            chaseEvt.Configure("FullChase", ScareEventType.FullChase, 4, 8, 70f, 240f, 0.8f, ScarePrecondition.None, 0f, 0, false, false, 0f, 10f);
            _created.Add(chaseEvt);

            director.Initialize(dirCfg, new[] { appearEvt, chaseEvt }, false);
            director.SetIntegrations(loopMock, null, null, null, obs, null);
            obs.SetIntegrations(loopMock, null, new MockFailureBridge(), null, director);

            // Supply an unseen teleport pattern behind player camera
            obs.SetSceneTeleportAnchors(null);
            GameObject anchor = new GameObject("BehindAnchor");
            anchor.transform.position = SandboxOrigin + new Vector3(0f, 0f, -12f);
            _created.Add(anchor);
            obs.SetSceneTeleportAnchors(new List<Transform> { anchor.transform });
            Physics.SyncTransforms();

            // Raise Director dread above event minDread (40) before triggering ObserverAppearance
            director.SetManualInputSnapshot(new DreadInputSnapshot
            {
                TimeSinceLastScare = 180f,
                NormalizedDarkness = 1f,
                LoopNumber = 4,
                RecentFailures = 2,
                StandingStillTime = 30f
            });
            for (int i = 0; i < 15; i++)
            {
                director.StepDirector(1.0f);
            }
            Assert.GreaterOrEqual(director.CurrentDread, 40f);

            Assert.IsTrue(director.TryExecuteScare(appearEvt, true));
            Assert.AreNotEqual(ObserverState.Dormant, obs.CurrentState, "Director ObserverAppearance must manifest the Observer.");

            Assert.IsTrue(director.TryExecuteScare(chaseEvt, true));
            Assert.AreEqual(ObserverState.Chase, obs.CurrentState, "Director FullChase must trigger Chase state.");
        }

        [UnityTest]
        public IEnumerator Test12_MissingIntegrationsDoNotThrowAndHotelSceneDemonstratesObserverAndAnimator()
        {
            // Verify completely unlinked Observer never throws on StepObserver or Director triggers
            GameObject bareGo = new GameObject("BareObserver");
            _created.Add(bareGo);
            ObserverAI bareObs = bareGo.AddComponent<ObserverAI>();
            bareObs.Initialize(null, null, null, null, null, false);
            Assert.DoesNotThrow(() =>
            {
                bareObs.AppearAt(SandboxOrigin + new Vector3(0f, 0f, 20f), Vector3.forward, ObserverState.Watching);
                bareObs.StepObserver(0.25f);
                bareObs.EscalateStalking();
                bareObs.StepObserver(0.25f);
                bareObs.RequestDisappearance();
                bareObs.StepObserver(1.5f);
            });

            // Now verify full Hotel_MarrowPoint.unity scene with baked NavMesh, Humanoid Animator, and DebugOverlay
            AsyncOperation load = SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Hotel_MarrowPoint.unity", LoadSceneMode.Single);
            while (!load.isDone) yield return null;

            yield return null;

            ObserverAI sceneObs = Object.FindAnyObjectByType<ObserverAI>();
            ObserverDebugOverlay overlay = Object.FindAnyObjectByType<ObserverDebugOverlay>();
            TensionDirector director = Object.FindAnyObjectByType<TensionDirector>();
            Animator anim = sceneObs != null ? sceneObs.GetComponentInChildren<Animator>(true) : null;

            Assert.IsNotNull(sceneObs, "ObserverAI must exist in Hotel_MarrowPoint.unity.");
            Assert.IsNotNull(overlay, "ObserverDebugOverlay must exist in Hotel_MarrowPoint.unity.");
            Assert.IsNotNull(director, "TensionDirector must exist in Hotel_MarrowPoint.unity.");
            Assert.IsNotNull(anim, "Observer Humanoid Animator must be attached.");
            Assert.IsTrue(anim.isHuman, "Observer Avatar must be Humanoid.");
            Assert.IsFalse(anim.applyRootMotion, "Root motion should stay disabled so AI movement drives position cleanly.");

            // Verify baked NavMesh connects corridor
            NavMeshPath path = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(new Vector3(0f, 0f, 5f), new Vector3(0f, 0f, 55f), NavMesh.AllAreas, path));
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status);

            // Verify face detail meshes stay hidden (featureless face rule)
            Transform lashes = anim.transform.Find("AvatarEyelashes");
            Transform leftEye = anim.transform.Find("AvatarLeftEyeball");
            Assert.IsNotNull(lashes);
            Assert.IsFalse(lashes.gameObject.activeSelf, "Eyes/lashes must stay disabled for featureless face.");
            Assert.IsFalse(leftEye.gameObject.activeSelf);

            // Live demonstration: Director triggers ObserverAppearance -> Watching -> Stalking -> Chase/Lunge -> Vanish
            sceneObs.SetManualLoopAndDreadOverrides(3, 60f, null);
            bool spawned = sceneObs.TriggerObserverAppearance(null);
            Assert.IsTrue(spawned, "Observer must appear cleanly in an unseen corridor anchor.");
            Assert.AreNotEqual(ObserverState.Dormant, sceneObs.CurrentState);
            yield return null;

            sceneObs.EscalateStalking();
            sceneObs.StepObserver(0.25f);
            yield return null;
            Assert.AreEqual(ObserverState.Stalking, sceneObs.CurrentState);

            sceneObs.TriggerFullChase(null);
            sceneObs.StepObserver(0.15f);
            yield return null;
            Assert.AreEqual(ObserverState.Chase, sceneObs.CurrentState);
            Assert.IsTrue(anim.GetCurrentAnimatorStateInfo(0).IsName("Lunge") || anim.IsInTransition(0),
                "Animator must enter Lunge / Chase transition.");

            sceneObs.RequestDisappearance();
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(ObserverState.Vanish, sceneObs.CurrentState);

            // A chase that starts while the Observer is hidden must show its body again.
            sceneObs.StepObserver(2f);
            Assert.AreEqual(ObserverState.Dormant, sceneObs.CurrentState);
            sceneObs.StepObserver(60f);
            sceneObs.SetManualLoopAndDreadOverrides(4, 60f, null);
            Assert.IsTrue(sceneObs.TriggerFullChase(null), "A chase must be able to start from Dormant.");
            bool bodyVisible = false;
            foreach (SkinnedMeshRenderer body in sceneObs.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bodyVisible |= body.enabled && body.gameObject.activeInHierarchy;
            }
            Assert.IsTrue(bodyVisible, "The Observer must be visible while it chases.");
            sceneObs.RequestDisappearance();
        }

        [UnityTest]
        public IEnumerator Test13_NoticeboardRepairedAndDebugOverlaysToggleCleanly()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Hotel_MarrowPoint.unity", LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;

            // 1. Verify corkboard PBR material and all texture maps
            GameObject board = GameObject.Find("SM_Bunker_CorkBoard_A");
            Assert.IsNotNull(board, "SM_Bunker_CorkBoard_A must exist.");
            Renderer[] boardRenderers = board.GetComponentsInChildren<Renderer>(true);
            Assert.GreaterOrEqual(boardRenderers.Length, 1);
            foreach (Renderer r in boardRenderers)
            {
                Material mat = r.sharedMaterial;
                Assert.IsNotNull(mat, $"{r.name} must have a valid material.");
                Assert.AreEqual("MAT_Corkboard_Bunker", mat.name);
                Assert.IsNotNull(mat.GetTexture("_BaseMap"), "Corkboard base map missing.");
                Assert.IsNotNull(mat.GetTexture("_BumpMap"), "Corkboard normal map missing.");
                Assert.IsNotNull(mat.GetTexture("_MetallicGlossMap"), "Corkboard packed metallic-smoothness map missing.");
            }

            // 2. Verify all 4 notes and all 11 pins are present and attached
            for (int i = 1; i <= 4; i++)
            {
                GameObject note = GameObject.Find($"CorkNote_{i}");
                Assert.IsNotNull(note, $"CorkNote_{i} missing.");
                Material noteMat = note.GetComponent<MeshRenderer>()?.sharedMaterial;
                Assert.IsNotNull(noteMat);
                Assert.IsNotNull(noteMat.GetTexture("_BaseMap"));
                Assert.IsFalse(noteMat.GetTexture("_BaseMap").name.Contains("Brass_Plate"));
            }

            for (int p = 1; p <= 11; p++)
            {
                GameObject pin = GameObject.Find($"CorkPin_{p:00}");
                Assert.IsNotNull(pin, $"CorkPin_{p:00} missing.");
            }

            // 3. Verify F3/F4 debug overlays start hidden by default and toggle cleanly
            TensionDirectorDebugOverlay dirOverlay = Object.FindAnyObjectByType<TensionDirectorDebugOverlay>();
            ObserverDebugOverlay obsOverlay = Object.FindAnyObjectByType<ObserverDebugOverlay>();
            Assert.IsNotNull(dirOverlay);
            Assert.IsNotNull(obsOverlay);
            Assert.IsFalse(dirOverlay.IsOverlayVisible, "F3 TensionDirectorDebugOverlay must start hidden by default.");
            Assert.IsFalse(obsOverlay.IsOverlayVisible, "F4 ObserverDebugOverlay must start hidden by default.");

#if UNITY_EDITOR
            _savedEditorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            _savedBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            _hasSavedEditorInputBehavior = true;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#endif

            _testKeyboard = InputSystem.AddDevice<Keyboard>();
            _testKeyboard.MakeCurrent();
            Keyboard kb = _testKeyboard;
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            yield return null;

            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.F3));
            yield return null;
            Assert.IsTrue(dirOverlay.IsOverlayVisible, "Pressing F3 must reveal TensionDirectorDebugOverlay.");

            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.F4));
            yield return null;
            Assert.IsTrue(obsOverlay.IsOverlayVisible, "Pressing F4 must reveal ObserverDebugOverlay.");

            InputSystem.QueueStateEvent(kb, new KeyboardState());
            yield return null;

            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.F3, Key.F4));
            yield return null;
            Assert.IsFalse(dirOverlay.IsOverlayVisible, "Pressing F3 again must hide TensionDirectorDebugOverlay.");
            Assert.IsFalse(obsOverlay.IsOverlayVisible, "Pressing F4 again must hide ObserverDebugOverlay.");
        }
    }
}
