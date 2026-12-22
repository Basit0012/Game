using System.Collections;
using System.Collections.Generic;
using EndlessHallway.Anomalies;
using EndlessHallway.Director;
using EndlessHallway.Horror;
using EndlessHallway.Player;
using EndlessHallway.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessHallway.Tests.PlayMode
{
    /// <summary>
    /// Horror layer M2-M3: chapter profiles on the TensionDirector, scare history, story-critical
    /// guard, priority, handlers, and the pooled HorrorAudioController.
    /// </summary>
    public class HorrorDirectorTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";
        private readonly List<Object> _created = new List<Object>();

        private class MockLoop : ILoopContextProvider
        {
            public int CurrentLoop { get; set; } = 1;
            public int RecentFailedLoops { get; set; }
            public bool IsPlayerInCorridor { get; set; } = true;
        }

        private class MockAudio : IAudioDirectorBridge
        {
            public int Calls;
            public void PlayScareAudio(ScareEvent scareEvent) { Calls++; }
            public void TriggerSilenceDrop(float durationSeconds) { }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
            ScareHistory.ClearRuntime();
            GameSession.Instance?.DeleteSave();
        }

        private T Make<T>() where T : ScriptableObject
        {
            T so = ScriptableObject.CreateInstance<T>();
            _created.Add(so);
            return so;
        }

        private TensionDirector MakeDirector(MockLoop loop = null)
        {
            var go = new GameObject("HorrorTestDirector");
            _created.Add(go);
            var director = go.AddComponent<TensionDirector>();
            director.Initialize(Make<TensionDirectorConfig>(), null, false);
            director.SetIntegrations(loopProvider: loop ?? new MockLoop());
            director.SetCurrentDreadImmediate(50f);
            return director;
        }

        private ScareEvent MakeEvent(string id, ScareEventType type, HorrorCategory category, float cooldown = 30f,
            bool once = false, bool signature = false, string[] required = null, string[] blocked = null)
        {
            var e = Make<ScareEvent>();
            e.Configure(id, type, 1, 9, 0f, cooldown, 1f, duration: 4f);
            e.ConfigureHorror(category, HorrorLocation.Any, once, signature, required, blocked);
            return e;
        }

        private ChapterHorrorProfile MakeProfile(int chapter, bool env, bool major, float cooldownScale, params ScareEvent[] events)
        {
            var p = Make<ChapterHorrorProfile>();
            p.Configure(chapter, ChapterIntensity.Medium, true, true, env, major, events, null, cooldownScale, 0.3f, 0.3f, 0.3f);
            return p;
        }

        private AudioClip MakeClip(string name, float seconds = 0.5f)
        {
            var clip = AudioClip.Create(name, Mathf.CeilToInt(44100 * seconds), 1, 44100, false);
            _created.Add(clip);
            return clip;
        }

        [Test]
        public void H01_ChapterProfileAddsEventsBlocksCategoriesAndScalesCooldowns()
        {
            var director = MakeDirector();
            var ambient = MakeEvent("H01_Ambient", ScareEventType.AudioStinger, HorrorCategory.Ambient, 100f);
            var env = MakeEvent("H01_Env", ScareEventType.EnvironmentalHaunting, HorrorCategory.Environmental);
            Assert.AreEqual(0, director.GetCandidateEvents().Count, "No profile: no horror-layer events.");

            director.SetChapterProfile(MakeProfile(1, false, false, 0.5f, ambient, env));
            Assert.AreEqual(2, director.GetCandidateEvents().Count);
            Assert.IsTrue(director.CheckEligibility(ambient, out _, out _));
            Assert.IsFalse(director.CheckEligibility(env, out string reason, out _));
            Assert.AreEqual("ChapterCategoryBlocked", reason);

            Assert.IsTrue(director.TryExecuteScare(ambient, true));
            director.StepDirector(0.01f);
            Assert.AreEqual(50f, director.GetRemainingEventCooldown(ambient), 0.5f, "Cooldown 100 s at scale 0.5.");

            director.SetChapterProfile(null);
            Assert.AreEqual(0, director.GetCandidateEvents().Count);
        }

        [Test]
        public void H02_OncePerRunAndSignatureScaresNeverRepeatUntilNewGame()
        {
            var director = MakeDirector();
            var sig = MakeEvent("H02_Signature", ScareEventType.SignatureScare, HorrorCategory.Major, 0f, signature: true);
            var once = MakeEvent("H02_Once", ScareEventType.AudioStinger, HorrorCategory.Ambient, 0f, once: true);
            var profile = MakeProfile(3, true, true, 1f, once);
            director.SetChapterProfile(profile);
            director.SetFalseSafetyState(false, true);

            Assert.IsTrue(sig.OncePerRun, "Signature implies once per run.");
            Assert.IsTrue(director.TryExecuteScare(once, true));
            Assert.IsFalse(director.CheckEligibility(once, out string reason, out _));
            Assert.AreEqual("AlreadyPlayedThisRun", reason);
            Assert.IsTrue(ScareHistory.HasPlayed(once));

            // New Game: GameSession drops its story flags, and the runtime clears the in-memory copy.
            GameSession.Instance?.DeleteSave();
            ScareHistory.ClearRuntime();
            Assert.IsTrue(director.CheckEligibility(once, out _, out _), "New Game clears the history.");
        }

        [Test]
        public void H03_StoryFlagsGateEvents()
        {
            var director = MakeDirector();
            var needs = MakeEvent("H03_Needs", ScareEventType.MemoryManifestation, HorrorCategory.Psychological, required: new[] { "page_lori" });
            var blocked = MakeEvent("H03_Blocked", ScareEventType.AudioStinger, HorrorCategory.Ambient, blocked: new[] { "page_lori" });
            director.SetChapterProfile(MakeProfile(4, true, false, 1f, needs, blocked));

            Assert.IsFalse(director.CheckEligibility(needs, out string reason, out _));
            StringAssert.StartsWith("StoryFlagMissing", reason);
            Assert.IsTrue(director.CheckEligibility(blocked, out _, out _), "Without a session no flag is set, so nothing blocks.");
        }

        [Test]
        public void H04_GatesRefuseAndStoryCriticalPreemptsSelection()
        {
            var director = MakeDirector();
            var ambient = MakeEvent("H04_Ambient", ScareEventType.AudioStinger, HorrorCategory.Ambient);
            var critical = MakeEvent("H04_Critical", ScareEventType.MemoryManifestation, HorrorCategory.StoryCritical);
            director.SetChapterProfile(MakeProfile(5, true, false, 1f, ambient, critical));

            System.Func<ScareEvent, string> gate = e => e.Category == HorrorCategory.StoryCritical ? null : "Guard_ChapterCard";
            director.AddEligibilityGate(gate);
            Assert.IsFalse(director.CheckEligibility(ambient, out string reason, out _));
            Assert.AreEqual("Guard_ChapterCard", reason);
            director.RemoveEligibilityGate(gate);

            director.SetRandomProvider(() => 0.99f);
            for (int i = 0; i < 10; i++)
            {
                Assert.AreEqual(critical, director.SelectNextEligibleEvent(false), "StoryCritical always wins over weighted picks.");
            }
        }

        [Test]
        public void H05_OnlyOneMajorEventRunsAtATime()
        {
            var director = MakeDirector();
            var a = MakeEvent("H05_A", ScareEventType.SignatureScare, HorrorCategory.Major, 0f);
            var b = MakeEvent("H05_B", ScareEventType.ObserverWatch, HorrorCategory.Major, 0f);
            director.SetChapterProfile(MakeProfile(6, true, true, 1f, a, b));

            Assert.IsTrue(director.TryExecuteScare(a, true));
            Assert.IsTrue(director.IsMajorEventRunning);
            Assert.IsFalse(director.CheckEligibility(b, out string reason, out _));
            Assert.AreEqual("MajorEventRunning", reason);

            director.StepDirector(5f);
            Assert.IsFalse(director.IsMajorEventRunning);
            Assert.IsTrue(director.CheckEligibility(b, out _, out _));
        }

        [Test]
        public void H06_HandlersConsumeOrFallThroughToBridges()
        {
            var director = MakeDirector();
            var audio = new MockAudio();
            director.SetIntegrations(new MockLoop(), audio);
            var haunting = MakeEvent("H06_Haunt", ScareEventType.EnvironmentalHaunting, HorrorCategory.Environmental, 0f);
            var stinger = MakeEvent("H06_Stinger", ScareEventType.AudioStinger, HorrorCategory.Ambient, 0f);
            director.SetChapterProfile(MakeProfile(2, true, false, 1f, haunting, stinger));

            int hauntCalls = 0;
            director.RegisterEventHandler(ScareEventType.EnvironmentalHaunting, e => { hauntCalls++; return true; });
            director.RegisterEventHandler(ScareEventType.AudioStinger, e => false);

            director.TryExecuteScare(haunting, true);
            director.TryExecuteScare(stinger, true);
            Assert.AreEqual(1, hauntCalls);
            Assert.AreEqual(1, audio.Calls, "A declined stinger still reaches AudioManager.");
        }

        [UnityTest]
        public IEnumerator H07_AudioControllerPoolsRoutesAndAppliesSpatialSettings()
        {
            HorrorAudioController ctrl = HorrorAudioController.Instance;
            if (ctrl == null)
            {
                var go = new GameObject("H07_Audio");
                _created.Add(go);
                ctrl = go.AddComponent<HorrorAudioController>();
            }
            ctrl.StopAll(0f);
            yield return null;

            var def = Make<AudioEventDefinition>();
            def.Configure("H07", new[] { MakeClip("a"), MakeClip("b") }, HorrorMixerRoute.Horror, 1f, 2f, 18f, 0.5f, 0.5f, cooldown: 10f);

            Vector3 at = new Vector3(3f, 1f, 9f);
            int h = ctrl.PlayAt(def, at);
            Assert.AreNotEqual(0, h);
            AudioSource s = ctrl.GetSource(h);
            Assert.AreEqual(Time.frameCount, ctrl.LastPlayFrame, "Starts on the same frame it is asked for.");
            Assert.AreEqual(1f, s.spatialBlend);
            Assert.AreEqual(2f, s.minDistance, 0.001f);
            Assert.AreEqual(18f, s.maxDistance, 0.001f);
            Assert.AreEqual(at, s.transform.position);
            Assert.AreEqual(0.5f, s.volume, 0.001f);
            if (ctrl.GetGroup(HorrorMixerRoute.Horror) != null)
            {
                Assert.AreEqual(HorrorAudioController.HorrorGroupName, s.outputAudioMixerGroup.name);
            }

            Assert.AreEqual(0, ctrl.PlayAt(def, at), "Cooldown holds the second request.");
            int h2 = ctrl.PlayAt(def, at, 1f, true);
            Assert.AreNotSame(ctrl.GetSource(h).clip, ctrl.GetSource(h2).clip, "Variations alternate.");

            for (int i = 0; i < ctrl.PoolSize + 4; i++) ctrl.PlayAt(def, at, 1f, true);
            Assert.LessOrEqual(ctrl.ActiveVoiceCount, ctrl.PoolSize, "Never more voices than the pool.");

            ctrl.StopAll(0f);
            Assert.AreEqual(0, ctrl.ActiveVoiceCount);
        }

        [Test]
        public void H08_ChapterProfilesCoverEveryChapterWithPlayableAudio()
        {
            ChapterHorrorProfile[] profiles = Resources.LoadAll<ChapterHorrorProfile>(HorrorDirectorRuntime.ProfilesResourcePath);
            var chapters = new HashSet<int>();
            foreach (ChapterHorrorProfile p in profiles)
            {
                Assert.IsTrue(chapters.Add(p.Chapter), $"Chapter {p.Chapter} has two profiles.");
                foreach (ScareEvent e in p.AllEvents())
                {
                    foreach (AudioEventDefinition a in e.AudioEvents)
                    {
                        Assert.IsNotNull(a, $"{e.EventId} has an empty audio slot.");
                        Assert.IsTrue(a.HasClips, $"{a.EventId} has no clips.");
                        if (a.Is3D) Assert.Greater(a.MaxDistance, a.MinDistance, a.EventId);
                    }
                }
            }
            for (int c = 1; c <= ChapterHorrorProfile.AtticChapter; c++) Assert.IsTrue(chapters.Contains(c), $"Chapter {c} has no profile.");
            Assert.IsFalse(profiles[0].AllowsCategory(HorrorCategory.Major), "Chapter 1 allows no major scares.");
        }

        private static IEnumerator LoadHotel()
        {
            Time.timeScale = 1f;
            AsyncOperation load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator H09_HotelInstallsRuntimeGuardsStairsAndFollowsLoops()
        {
            yield return LoadHotel();
            HorrorDirectorRuntime runtime = HorrorDirectorRuntime.Instance;
            Assert.IsNotNull(runtime, "The horror runtime installs next to the TensionDirector.");
            Assert.IsNotNull(HorrorAudioController.Instance, "The audio controller installs with gameplay audio.");
            Assert.IsNotNull(runtime.Director.ActiveChapterProfile, "A chapter profile is active.");

            LoopManager loop = Object.FindFirstObjectByType<LoopManager>();
            loop.BeginLoop(4, true, null, false);
            yield return null;
            Assert.AreEqual(4, runtime.ActiveChapter);
            Assert.AreEqual(4, runtime.Director.ActiveChapterProfile.Chapter);

            var env = MakeEvent("H09_Env", ScareEventType.EnvironmentalHaunting, HorrorCategory.Environmental);
            var ambient = MakeEvent("H09_Ambient", ScareEventType.AudioStinger, HorrorCategory.Ambient);
            Transform player = Object.FindFirstObjectByType<FirstPersonController>().transform;
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.position = new Vector3(0f, 0.05f, 63f);
            cc.enabled = true;
            yield return null;
            float waited = 0f;
            while (EndlessHallway.UI.StoryHud.Instance != null && EndlessHallway.UI.StoryHud.Instance.IsCardShowing && waited < 15f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            while (loop.IsDecisionCoolingDown && waited < 20f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.AreEqual("Guard_StairZone", runtime.GetBlockReason(env), "No hauntings on the stairs.");
            string ambientReason = runtime.GetBlockReason(ambient);
            Assert.IsTrue(string.IsNullOrEmpty(ambientReason),
                "Ambient sound is not blocked by the stair rule: " + ambientReason);

            cc.enabled = false;
            player.position = new Vector3(0f, 0.05f, -11.5f);
            cc.enabled = true;
            yield return null;
            Assert.AreEqual(HorrorLocation.Lobby, runtime.CurrentLocation);
        }

        [UnityTest]
        public IEnumerator H10_ScareHistoryIsSavedAndClearedByNewGame()
        {
            yield return LoadHotel();
            GameSession session = GameSession.Instance;
            LoopManager loop = Object.FindFirstObjectByType<LoopManager>();
            session.DeleteSave();
            loop.StartNewGame(true);

            var sig = MakeEvent("H10_Signature", ScareEventType.SignatureScare, HorrorCategory.Major, signature: true);
            ScareHistory.MarkPlayed(sig);
            Assert.IsTrue(session.HasStoryFlag(ScareHistory.FlagFor(sig)));
            Assert.IsTrue(session.Saves.Load().HasFlag(ScareHistory.FlagFor(sig)), "Written to the save file.");

            loop.StartNewGame(true);
            yield return null;
            Assert.IsFalse(ScareHistory.HasPlayed(sig), "New Game clears signature history.");
        }
    }
}
