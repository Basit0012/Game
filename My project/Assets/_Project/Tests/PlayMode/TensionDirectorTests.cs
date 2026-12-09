using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using EndlessHallway.Director;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessHallway.Tests.PlayMode
{
    public class TensionDirectorTests
    {
        private class MockLoopProvider : ILoopContextProvider
        {
            public int CurrentLoop { get; set; } = 1;
            public int RecentFailedLoops { get; set; } = 0;
            public bool IsPlayerInCorridor { get; set; } = true;
        }

        private class MockObserverBridge : IObserverDirectorBridge
        {
            public bool IsPlayerLookingAtObserver { get; set; }
            public bool CanSpawnObserver { get; set; } = true;
            public int AppearanceCount { get; private set; }
            public int ChaseCount { get; private set; }
            public bool TriggerObserverAppearance(ScareEvent scareEvent) { AppearanceCount++; return true; }
            public bool TriggerFullChase(ScareEvent scareEvent) { ChaseCount++; return true; }
        }

        private class MockAudioBridge : IAudioDirectorBridge
        {
            public int ScareAudioCalls { get; private set; }
            public int SilenceDrops { get; private set; }
            public float LastSilenceDuration { get; private set; }
            public void PlayScareAudio(ScareEvent scareEvent) { ScareAudioCalls++; }
            public void TriggerSilenceDrop(float durationSeconds) { SilenceDrops++; LastSilenceDuration = durationSeconds; }
        }

        private readonly List<Object> _createdObjects = new List<Object>();

        [TearDown]
        public void Cleanup()
        {
            foreach (Object o in _createdObjects)
            {
                if (o != null) Object.DestroyImmediate(o);
            }
            _createdObjects.Clear();
        }

        private TensionDirector CreateTestDirector(out TensionDirectorConfig cfg)
        {
            cfg = ScriptableObject.CreateInstance<TensionDirectorConfig>();
            _createdObjects.Add(cfg);
            GameObject go = new GameObject("TestTensionDirector");
            _createdObjects.Add(go);
            var director = go.AddComponent<TensionDirector>();
            director.Initialize(cfg, null, false);
            return director;
        }

        private ScareEvent MakeEvent(
            string id,
            ScareEventType type,
            int minLoop = 1,
            int maxLoop = 8,
            float minDread = 0f,
            float cooldown = 30f,
            float weight = 1f,
            ScarePrecondition pre = ScarePrecondition.None,
            bool silence = false,
            bool major = false)
        {
            var ev = ScriptableObject.CreateInstance<ScareEvent>();
            ev.Configure(id, type, minLoop, maxLoop, minDread, cooldown, weight, pre, 0.5f, 0, silence, major, 1.5f, 4f);
            _createdObjects.Add(ev);
            return ev;
        }

        [Test]
        public void Test01_DreadRemainsClampedBetween0And100()
        {
            var director = CreateTestDirector(out var cfg);

            director.SetCurrentDreadImmediate(-50f);
            Assert.That(director.CurrentDread, Is.EqualTo(0f));

            director.SetCurrentDreadImmediate(999f);
            Assert.That(director.CurrentDread, Is.EqualTo(100f));

            float maxTarget = director.CalculateTargetDread(new DreadInputSnapshot
            {
                TimeSinceLastScare = 5000f,
                MovementSpeed = 20f,
                IsSprinting = true,
                IsLookingAtObserver = true,
                NormalizedDarkness = 10f,
                LoopNumber = 50,
                RecentFailures = 20,
                StandingStillTime = 500f
            });
            Assert.That(maxTarget, Is.InRange(0f, 100f));

            director.SetManualInputSnapshot(new DreadInputSnapshot
            {
                TimeSinceLastScare = 5000f,
                MovementSpeed = 20f,
                IsSprinting = true,
                IsLookingAtObserver = true,
                NormalizedDarkness = 1f,
                LoopNumber = 8,
                RecentFailures = 5,
                StandingStillTime = 100f
            });
            for (int i = 0; i < 60; i++) director.StepDirector(1f);
            Assert.That(director.CurrentDread, Is.InRange(0f, 100f));
        }

        [Test]
        public void Test02_DreadRespondsCorrectlyAndGraduallyToInputs()
        {
            var director = CreateTestDirector(out _);
            director.SetCurrentDreadImmediate(10f);

            float calmTarget = director.CalculateTargetDread(new DreadInputSnapshot
            {
                TimeSinceLastScare = 2f,
                MovementSpeed = 0f,
                IsSprinting = false,
                IsLookingAtObserver = false,
                NormalizedDarkness = 0.1f,
                LoopNumber = 1,
                RecentFailures = 0,
                StandingStillTime = 0f
            });

            float intenseTarget = director.CalculateTargetDread(new DreadInputSnapshot
            {
                TimeSinceLastScare = 90f,
                MovementSpeed = 5.4f,
                IsSprinting = true,
                IsLookingAtObserver = true,
                NormalizedDarkness = 0.9f,
                LoopNumber = 6,
                RecentFailures = 2,
                StandingStillTime = 0f
            });

            Assert.That(intenseTarget, Is.GreaterThan(calmTarget + 40f), "High tension inputs must yield higher target dread.");

            director.SetManualInputSnapshot(new DreadInputSnapshot
            {
                TimeSinceLastScare = 90f,
                MovementSpeed = 5.4f,
                IsSprinting = true,
                IsLookingAtObserver = true,
                NormalizedDarkness = 0.9f,
                LoopNumber = 6,
                RecentFailures = 2,
                StandingStillTime = 0f
            });
            director.StepDirector(0.5f);
            Assert.That(director.CurrentDread, Is.GreaterThan(10f).And.LessThan(intenseTarget),
                "Dread should ramp gradually rather than teleporting to target in a single half-second frame.");
        }

        [Test]
        public void Test03_CooldownsPreventRepeatedEvents()
        {
            var director = CreateTestDirector(out _);
            var flicker = MakeEvent("LightFlicker", ScareEventType.LightFlicker, cooldown: 40f);
            director.Initialize(director.Config, new[] { flicker }, false);
            director.SetCurrentDreadImmediate(80f);

            Assert.That(director.TryExecuteScare(flicker, true), Is.True);
            Assert.That(director.TryExecuteScare(flicker, true), Is.False, "Immediate repeat must be rejected during cooldown.");
            Assert.That(director.CheckEligibility(flicker, out string reason, out float remCd), Is.False);
            Assert.That(reason, Is.EqualTo("Cooldown"));
            Assert.That(remCd, Is.GreaterThan(30f));

            director.StepDirector(41f);
            Assert.That(director.TryExecuteScare(flicker, true), Is.True, "Event should become eligible again after cooldown expires.");
        }

        [Test]
        public void Test04_LoopRestrictionsWork()
        {
            var director = CreateTestDirector(out _);
            var loops = new MockLoopProvider { CurrentLoop = 2 };
            director.SetIntegrations(loopProvider: loops);

            var loopLocked = MakeEvent("FoldHallway", ScareEventType.FoldHallway, minLoop: 5, maxLoop: 7, major: false);
            director.Initialize(director.Config, new[] { loopLocked }, false);
            director.SetCurrentDreadImmediate(90f);

            Assert.That(director.CheckEligibility(loopLocked, out string reasonLow, out _), Is.False);
            Assert.That(reasonLow, Is.EqualTo("LoopRestriction"));

            loops.CurrentLoop = 6;
            Assert.That(director.CheckEligibility(loopLocked, out _, out _), Is.True);

            loops.CurrentLoop = 8;
            Assert.That(director.CheckEligibility(loopLocked, out string reasonHigh, out _), Is.False);
            Assert.That(reasonHigh, Is.EqualTo("LoopRestriction"));
        }

        [Test]
        public void Test05_DreadThresholdsWork()
        {
            var director = CreateTestDirector(out _);
            var propMove = MakeEvent("PropMove", ScareEventType.PropMove, minDread: 55f);
            director.Initialize(director.Config, new[] { propMove }, false);

            director.SetCurrentDreadImmediate(30f);
            Assert.That(director.CheckEligibility(propMove, out string reason, out _), Is.False);
            Assert.That(reason, Is.EqualTo("InsufficientDread"));

            director.SetCurrentDreadImmediate(55f);
            Assert.That(director.CheckEligibility(propMove, out _, out _), Is.True);
        }

        [Test]
        public void Test06_MajorScareCooldownEnforcedAtMinimumFourMinutes()
        {
            var director = CreateTestDirector(out var cfg);
            Assert.That(cfg.MajorScareMinCooldownSeconds, Is.GreaterThanOrEqualTo(240f));

            var loops = new MockLoopProvider { CurrentLoop = 7 };
            director.SetIntegrations(loopProvider: loops);

            var blackout = MakeEvent("Blackout", ScareEventType.Blackout, minLoop: 1, maxLoop: 8, minDread: 20f, cooldown: 10f, major: true);
            var chase = MakeEvent("FullChase", ScareEventType.FullChase, minLoop: 1, maxLoop: 8, minDread: 20f, cooldown: 10f, major: true);
            director.Initialize(cfg, new[] { blackout, chase }, false);
            director.SetCurrentDreadImmediate(90f);
            director.SetFalseSafetyState(false, true);

            Assert.That(director.TryExecuteScare(blackout, true), Is.True);

            director.SetFalseSafetyState(false, true);
            director.StepDirector(120f);
            Assert.That(director.CheckEligibility(chase, out string reason, out float cd), Is.False);
            Assert.That(reason, Is.EqualTo("MajorScareCooldown"));
            Assert.That(cd, Is.GreaterThan(100f));

            director.StepDirector(121f);
            Assert.That(director.CheckEligibility(chase, out _, out _), Is.True, "Another major scare type is allowed after 240s + false safety.");
        }

        [Test]
        public void Test07_ConsecutiveMajorScareTypesAreNotRepeated()
        {
            var director = CreateTestDirector(out var cfg);
            var blackout = MakeEvent("Blackout", ScareEventType.Blackout, minDread: 20f, cooldown: 10f, major: true);
            var fold = MakeEvent("FoldHallway", ScareEventType.FoldHallway, minDread: 20f, cooldown: 10f, major: true);
            director.Initialize(cfg, new[] { blackout, fold }, false);
            director.SetCurrentDreadImmediate(90f);
            director.SetFalseSafetyState(false, true);

            Assert.That(director.TryExecuteScare(blackout, true), Is.True);

            // Advance past 4 minutes + grant false safety; same type must still be blocked
            director.StepDirector(300f);
            director.SetFalseSafetyState(false, true);

            Assert.That(director.CheckEligibility(blackout, out string reasonSame, out _), Is.False);
            Assert.That(reasonSame, Is.EqualTo("ConsecutiveMajorRepeat"));
            Assert.That(director.CheckEligibility(fold, out _, out _), Is.True);
        }

        [Test]
        public void Test08_WeightedSelectionSelectsOnlyEligibleEventsAndRespectsPreconditions()
        {
            var director = CreateTestDirector(out _);
            var loops = new MockLoopProvider { CurrentLoop = 2, IsPlayerInCorridor = false };
            var obs = new MockObserverBridge { CanSpawnObserver = false };
            director.SetIntegrations(loopProvider: loops, observerBridge: obs);

            var ineligibleLoop = MakeEvent("TooLate", ScareEventType.FoldHallway, minLoop: 5, weight: 100f);
            var ineligiblePrecond = MakeEvent("CorridorOnly", ScareEventType.LightFlicker, minLoop: 1, weight: 100f, pre: ScarePrecondition.RequiresCorridorLocation);
            var ineligibleObs = MakeEvent("Observer", ScareEventType.ObserverAppearance, minLoop: 1, weight: 100f, pre: ScarePrecondition.RequiresObserverReady);
            var eligibleOnly = MakeEvent("AudioStinger", ScareEventType.AudioStinger, minLoop: 1, weight: 1f);

            director.Initialize(director.Config, new[] { ineligibleLoop, ineligiblePrecond, ineligibleObs, eligibleOnly }, false);
            director.SetCurrentDreadImmediate(90f);
            director.SetRandomProvider(() => 0.5f);

            for (int i = 0; i < 15; i++)
            {
                ScareEvent picked = director.SelectNextEligibleEvent(false, false);
                Assert.That(picked, Is.SameAs(eligibleOnly), "Weighted selection must never pick ineligible events.");
            }
        }

        [Test]
        public void Test09_NoEventOutcomesAreSupportedAndMaintainAtLeast30PercentQuietChecks()
        {
            var director = CreateTestDirector(out var cfg);
            Assert.That(cfg.NoEventAnomalyRatio, Is.GreaterThanOrEqualTo(0.30f));

            var audio = MakeEvent("AudioStinger", ScareEventType.AudioStinger);
            director.Initialize(cfg, new[] { audio }, false);
            director.SetCurrentDreadImmediate(50f);

            int noEventCount = 0;
            const int samples = 100;
            for (int i = 0; i < samples; i++)
            {
                float syntheticRoll = i / (float)samples;
                director.SetRandomProvider(() => syntheticRoll);
                if (!director.EvaluateCorridorAnomalyCheck(out _))
                {
                    noEventCount++;
                }
            }

            Assert.That(noEventCount, Is.GreaterThanOrEqualTo(30), "At least 30% of anomaly checks must result in nothing different.");
        }

        [UnityTest]
        public IEnumerator Test10_MissingIntegrationsDoNotThrowAndHotelSceneDemonstratesDirector()
        {
            // Isolated null-integrations check first
            var isolated = CreateTestDirector(out var isolatedCfg);
            var stinger = MakeEvent("AudioStinger", ScareEventType.AudioStinger, minDread: 0f);
            var blackout = MakeEvent("Blackout", ScareEventType.Blackout, minDread: 0f, silence: true, major: true);
            isolated.Initialize(isolatedCfg, new[] { stinger, blackout }, false);
            isolated.SetIntegrations(null, null, null, null, null, null);
            isolated.SetCurrentDreadImmediate(80f);
            isolated.SetFalseSafetyState(false, true);

            Assert.DoesNotThrow(() =>
            {
                isolated.StepDirector(5f);
                isolated.TryExecuteScare(stinger, true);
                isolated.TryExecuteScare(blackout, true);
                isolated.EvaluateCorridorAnomalyCheck(out _);
            }, "Director must handle missing managers cleanly without throwing.");

            // Live scene demonstration in Hotel_MarrowPoint.unity
            var op = SceneManager.LoadSceneAsync("Hotel_MarrowPoint", LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;

            TensionDirector sceneDirector = Object.FindAnyObjectByType<TensionDirector>();
            Assert.That(sceneDirector, Is.Not.Null, "TensionDirector must be present in Hotel_MarrowPoint.unity.");
            TensionDirectorDebugOverlay overlay = Object.FindAnyObjectByType<TensionDirectorDebugOverlay>();
            Assert.That(overlay, Is.Not.Null, "TensionDirectorDebugOverlay must be present in Hotel_MarrowPoint.unity.");

            sceneDirector.SetManualInputSnapshot(new DreadInputSnapshot
            {
                TimeSinceLastScare = 65f,
                MovementSpeed = 3.2f,
                IsSprinting = false,
                IsLookingAtObserver = false,
                NormalizedDarkness = 0.72f,
                LoopNumber = 3,
                RecentFailures = 1,
                StandingStillTime = 0f
            });
            sceneDirector.SetCurrentDreadImmediate(48f);
            sceneDirector.SetRandomProvider(() => 0.65f);

            int executedCount = 0;
            sceneDirector.OnScareExecuted += _ => executedCount++;

            // Step enough frames cleanly to trigger a scheduled event + demonstrate debug overlay logs
            for (int i = 0; i < 6; i++)
            {
                sceneDirector.StepDirector(5f);
                yield return null;
            }

            Assert.That(sceneDirector.CurrentDread, Is.InRange(0f, 100f));
            Assert.That(executedCount, Is.GreaterThanOrEqualTo(1), "Director should schedule and execute at least one eligible scare in scene demo.");

            // Verify overlay reflection check
            var eligibility = new List<EventEligibilityInfo>();
            sceneDirector.EvaluateAllEventEligibility(eligibility);
            Assert.That(sceneDirector.ConfiguredEvents.Count, Is.EqualTo(8), "All 8 ScareEvent ScriptableObjects must be wired in Hotel_MarrowPoint.unity.");
            Assert.That(eligibility.Count, Is.GreaterThanOrEqualTo(8), "The overlay lists the scene's events plus the active chapter's horror-layer events.");
            Debug.Log($"[DirectorDemo] OverlayVisible={overlay.IsOverlayVisible} Dread={sceneDirector.CurrentDread:F1} Executed={executedCount}");
        }
    }
}
