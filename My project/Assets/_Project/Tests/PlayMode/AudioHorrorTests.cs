using System.Collections;
using System.Collections.Generic;
using EndlessHallway.Audio;
using EndlessHallway.Director;
using EndlessHallway.Observer;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessHallway.Tests.PlayMode
{
    public class AudioHorrorTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void Cleanup()
        {
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }
            _created.Clear();
        }

        private AudioClip CreateSilentTestClip(string clipName, float lengthSeconds = 0.25f)
        {
            int samples = Mathf.Max(256, Mathf.RoundToInt(44100f * lengthSeconds));
            AudioClip clip = AudioClip.Create(clipName, samples, 1, 44100, false);
            _created.Add(clip);
            return clip;
        }

        private AudioManager CreateSandboxAudioManager(out AudioHorrorConfig cfg, out GameObject playerGo)
        {
            cfg = ScriptableObject.CreateInstance<AudioHorrorConfig>();
            _created.Add(cfg);

            AudioClip loopA = CreateSilentTestClip("TestAmbience", 0.5f);
            AudioClip stepA = CreateSilentTestClip("TestStep", 0.1f);
            AudioClip cueA = CreateSilentTestClip("TestCue", 0.15f);

            cfg.AssignAllClipPools(
                hotelAmbience: new[] { loopA },
                ventHum: new[] { loopA },
                creaks: new[] { cueA },
                lobbyZone: new[] { loopA },
                corridorZone: new[] { loopA },
                roomZone: new[] { loopA },
                atticZone: new[] { loopA },
                elevatorSubtle: new[] { cueA },
                breathingSlow: new[] { cueA },
                breathingFast: new[] { cueA },
                behindBreathing: new[] { cueA },
                hbSlow: new[] { cueA },
                hbFast: new[] { cueA },
                whispers: new[] { cueA },
                unexplainedSteps: new[] { stepA },
                emptyRooms: new[] { cueA },
                anomalyDistorted: new[] { cueA },
                stingers: new[] { cueA },
                blackoutStingers: new[] { cueA },
                foldHallway: new[] { cueA },
                obsFootsteps: new[] { stepA },
                obsCloth: new[] { cueA },
                obsPageTurns: new[] { cueA },
                obsWatch: new[] { cueA },
                obsStalk: new[] { cueA },
                obsChase: new[] { cueA },
                obsVanish: new[] { cueA });

            playerGo = new GameObject("TestAudioPlayer");
            playerGo.transform.position = Vector3.zero;
            playerGo.transform.rotation = Quaternion.identity;
            _created.Add(playerGo);

            GameObject amGo = new GameObject("TestAudioManager");
            _created.Add(amGo);
            AudioManager am = amGo.AddComponent<AudioManager>();
            am.Initialize(cfg, null, null, playerGo.transform, null, false);
            return am;
        }

        [Test]
        public void Test01_SilenceDropInterruptsAmbienceAndRestoresCleanly()
        {
            AudioManager am = CreateSandboxAudioManager(out _, out _);
            am.SetManualDreadOverride(30f);
            am.StepAudio(0.1f);
            Assert.Greater(am.CurrentAmbienceVolume, 0.05f, "Ambience must play above zero volume before silence.");

            bool silenceEndedFired = false;
            am.OnSilenceEnded += () => silenceEndedFired = true;

            am.DropToSilence(3.0f);
            Assert.IsTrue(am.IsSilent);
            Assert.AreEqual(0f, am.SilenceMultiplier, 0.001f);
            Assert.AreEqual(0f, am.CurrentAmbienceVolume, 0.001f);

            am.StepAudio(2.0f);
            Assert.IsTrue(am.IsSilent, "Silence must remain active for full requested duration.");
            Assert.IsFalse(silenceEndedFired);

            am.StepAudio(1.5f);
            Assert.IsFalse(am.IsSilent);
            Assert.IsTrue(silenceEndedFired, "OnSilenceEnded should fire once silence timer finishes.");
            am.StepAudio(0.2f);
            Assert.Greater(am.CurrentAmbienceVolume, 0.05f, "Ambience must restore smoothly after silence ends.");
        }

        [Test]
        public void Test02_DreadScalingScalesAmbienceBreathingAndBehindPlayerAudio()
        {
            AudioManager am = CreateSandboxAudioManager(out _, out GameObject playerGo);
            playerGo.transform.position = new Vector3(0f, 0f, 10f);
            playerGo.transform.rotation = Quaternion.identity; // Facing +Z

            am.SetManualDreadOverride(5f);
            am.StepAudio(0.2f);
            float lowAmb = am.CurrentAmbienceVolume;
            float lowBreath = am.CurrentBreathingVolume;

            am.SetManualDreadOverride(90f);
            am.StepAudio(0.2f);
            float highAmb = am.CurrentAmbienceVolume;
            float highBreath = am.CurrentBreathingVolume;

            Assert.Greater(highAmb, lowAmb, "Hotel ambience must scale louder with high dread.");
            Assert.Greater(highBreath, lowBreath, "Player breathing must scale up with high dread.");

            Assert.IsTrue(am.TriggerBehindPlayerBreathing());
            Vector3 toAudio = am.LastBehindPlayerAudioPosition - playerGo.transform.position;
            Assert.Less(Vector3.Dot(playerGo.transform.forward, toAudio.normalized), -0.5f,
                "Behind-player breathing source must be positioned behind the player's forward view.");
        }

        [Test]
        public void Test03_RoomSpecificZonesTransitionCleanly()
        {
            AudioManager am = CreateSandboxAudioManager(out _, out GameObject playerGo);

            GameObject zoneA = new GameObject("Zone_LobbyTest");
            zoneA.transform.position = new Vector3(0f, 1.5f, -6f);
            var zLobby = zoneA.AddComponent<RoomAmbienceZone>();
            zLobby.Configure("Lobby", HotelAudioZoneType.Lobby, new Vector3(10f, 4f, 10f));
            _created.Add(zoneA);

            GameObject zoneB = new GameObject("Zone_Room210Test");
            zoneB.transform.position = new Vector3(5.3f, 1.5f, 17f);
            var zRoom = zoneB.AddComponent<RoomAmbienceZone>();
            zRoom.Configure("Room 210", HotelAudioZoneType.GuestRoom, new Vector3(6f, 4f, 6f));
            _created.Add(zoneB);

            am.SetRoomZones(new[] { zLobby, zRoom });
            var transitions = new List<HotelAudioZoneType>();
            am.OnRoomZoneChanged += (zoneType, _) => transitions.Add(zoneType);

            playerGo.transform.position = new Vector3(5.3f, 1f, 17f);
            am.StepAudio(0.1f);
            Assert.AreEqual(HotelAudioZoneType.GuestRoom, am.ActiveZoneType);

            playerGo.transform.position = new Vector3(0f, 1f, -6f);
            am.StepAudio(0.1f);
            Assert.AreEqual(HotelAudioZoneType.Lobby, am.ActiveZoneType);
            Assert.GreaterOrEqual(transitions.Count, 2);
        }

        [Test]
        public void Test04_ObserverAudioEventsTriggerFromPositionalSource()
        {
            AudioManager am = CreateSandboxAudioManager(out _, out _);

            GameObject obsGo = new GameObject("TestObsForAudio");
            obsGo.transform.position = new Vector3(0f, 0f, 18f);
            _created.Add(obsGo);

            ObserverConfig obsCfg = ScriptableObject.CreateInstance<ObserverConfig>();
            _created.Add(obsCfg);

            ObserverAI obs = obsGo.AddComponent<ObserverAI>();
            obs.Initialize(obsCfg, null, null, null, null, false);
            obs.SetIntegrations(null, am, null, null, null);
            am.Initialize(am.Config, null, obs, null, null, false);

            var cues = new List<string>();
            am.OnObserverAudioTriggered += (cue, _) => cues.Add(cue);

            obs.AppearAt(new Vector3(0f, 0f, 18f), Vector3.forward, ObserverState.Watching);
            am.StepAudio(0.05f);
            Assert.Contains("ObserverState_Watching", cues);
            Assert.Contains("PageTurnVoice", cues);

            am.PlayObserverFootstep(new Vector3(0f, 0f, 14f), false);
            Assert.AreEqual("ObserverStalkStep", am.LastObserverAudioCue);
            Assert.Less(Vector3.Distance(am.LastObserverAudioPosition, new Vector3(0f, 0f, 14f)), 0.1f);

            obs.TriggerFullChase(null);
            Assert.Contains("ObserverChase", cues);

            obs.RequestDisappearance();
            Assert.Contains("ObserverVanish", cues);
        }

        [Test]
        public void Test05_TensionDirectorAudioBridgeRespectsSilenceAndCooldowns()
        {
            AudioManager am = CreateSandboxAudioManager(out _, out _);

            GameObject dirGo = new GameObject("TestDirAudio");
            _created.Add(dirGo);
            TensionDirector dir = dirGo.AddComponent<TensionDirector>();
            TensionDirectorConfig dirCfg = ScriptableObject.CreateInstance<TensionDirectorConfig>();
            _created.Add(dirCfg);

            ScareEvent stinger = ScriptableObject.CreateInstance<ScareEvent>();
            stinger.Configure("AudioStinger", ScareEventType.AudioStinger, 1, 8, 5f, 30f, 1f);
            _created.Add(stinger);

            ScareEvent blackout = ScriptableObject.CreateInstance<ScareEvent>();
            blackout.Configure("Blackout", ScareEventType.Blackout, 1, 8, 5f, 60f, 1f, ScarePrecondition.None, 0f, 0, true, true, 2.0f, 6f);
            _created.Add(blackout);

            dir.Initialize(dirCfg, new[] { stinger, blackout }, false);
            dir.SetIntegrations(null, am, null, null, null, null);
            dir.SetCurrentDreadImmediate(60f);

            int played = 0;
            am.OnStingerPlayed += _ => played++;

            Assert.IsTrue(dir.TryExecuteScare(stinger, true));
            Assert.AreEqual(1, played);
            Assert.AreEqual("AudioStinger", am.LastTriggeredStingerId);

            // Second try rejected by Director cooldown -> no audio played
            Assert.IsFalse(dir.TryExecuteScare(stinger, true));
            Assert.AreEqual(1, played);

            // Silence drop via Director major scare silences audio safely once False-Safety is satisfied
            dir.SetFalseSafetyState(false, true);
            Assert.IsTrue(dir.TryExecuteScare(blackout, false));
            Assert.IsTrue(am.IsSilent);

            // While silence is active, stinger call is deferred cleanly
            am.PlayScareAudio(stinger);
            Assert.AreEqual(1, played);
        }

        [Test]
        public void Test06_PsychologicalCuesWorkPositionallyAndRespectSilence()
        {
            AudioManager am = CreateSandboxAudioManager(out _, out _);
            var playedCues = new List<PsychologicalCueType>();
            am.OnPsychologicalCuePlayed += (type, _) => playedCues.Add(type);

            Assert.IsTrue(am.PlayPsychologicalCue(PsychologicalCueType.DistantWhisper, new Vector3(2f, 1.4f, 12f)));
            Assert.IsTrue(am.PlayPsychologicalCue(PsychologicalCueType.UnexplainedFootstep, new Vector3(-2f, 1.4f, 20f)));
            Assert.IsTrue(am.PlayPsychologicalCue(PsychologicalCueType.EmptyRoomSound, new Vector3(5.3f, 1.4f, 17f)));
            Assert.IsTrue(am.PlayPsychologicalCue(PsychologicalCueType.ReversedAnomaly, new Vector3(0f, 1.4f, 30f)));
            Assert.AreEqual(4, playedCues.Count);

            am.DropToSilence(2.0f);
            Assert.IsFalse(am.PlayPsychologicalCue(PsychologicalCueType.DistantWhisper, Vector3.zero),
                "Psychological cues must not interrupt an active DropToSilence window.");
        }

        [UnityTest]
        public IEnumerator Test07_MissingClipsOrIntegrationsSafeAndHotelSceneAudioVerified()
        {
            GameObject bareGo = new GameObject("BareAudioManager");
            _created.Add(bareGo);
            AudioManager bare = bareGo.AddComponent<AudioManager>();
            bare.Initialize(null, null, null, null, null, false);

            Assert.DoesNotThrow(() =>
            {
                bare.DropToSilence(1.0f);
                bare.StepAudio(0.5f);
                bare.StepAudio(1.0f);
                bare.PlayPositionalClip(null, Vector3.zero, 0.5f, -1f, true);
                bare.PlayScareAudio(null);
                bare.PlayObserverFootstep(Vector3.zero, false);
                bare.PlayObserverPageTurnVoice(Vector3.zero);
                bare.PlayObserverBreathing(Vector3.zero, 1f);
                bare.PlayObserverVanish(Vector3.zero);
                bare.PlayObserverChase(Vector3.zero);
            }, "Null clips or missing scene subsystems must never throw exceptions.");

            AsyncOperation load = SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Hotel_MarrowPoint.unity", LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;

            AudioManager sceneAudio = Object.FindAnyObjectByType<AudioManager>();
            Assert.IsNotNull(sceneAudio, "AudioManager must be present in Hotel_MarrowPoint.unity.");
            Assert.IsNotNull(sceneAudio.Config, "AudioHorrorConfig asset must be wired on AudioManager.");
            Assert.Greater(sceneAudio.Config.HotelAmbienceLoops.Length, 0);
            Assert.Greater(sceneAudio.Config.ObserverPageTurnClips.Length, 0);

            RoomAmbienceZone[] zones = Object.FindObjectsByType<RoomAmbienceZone>(FindObjectsSortMode.None);
            Assert.AreEqual(8, zones.Length, "All 8 hotel audio zones must exist in Hotel_MarrowPoint.unity.");

            sceneAudio.StepAudio(0.1f);
            Assert.IsFalse(sceneAudio.IsSilent);
            Assert.Greater(sceneAudio.CurrentAmbienceVolume, 0f);
        }
    }
}
