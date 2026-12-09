using System.Collections;
using System.IO;
using EndlessHallway.Anomalies;
using EndlessHallway.Cinematics;
using EndlessHallway.Finale;
using EndlessHallway.Player;
using EndlessHallway.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EndlessHallway.Tests.PlayMode
{
    /// <summary>
    /// Vertical slice save milestone: versioned checkpoint file, Continue from the main menu,
    /// Restart Checkpoint from the pause menu, and recovery from a damaged save.
    /// </summary>
    public class SaveCheckpointTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";
        private static readonly Vector3 LoopStart = new Vector3(0f, 0.05f, -11.5f);

        private static IEnumerator LoadHotelScene()
        {
            Time.timeScale = 1f;
            AsyncOperation load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;
        }

        private static string ScratchPath(string name)
        {
            return Path.Combine(Application.temporaryCachePath, name);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            GameSession.Instance?.DeleteSave();
            GameSession.SavePathOverride = null;
        }

        [Test]
        public void S01_SaveServiceRoundTripsEveryField()
        {
            string path = ScratchPath("s01_save.json");
            var service = new SaveService(path);
            service.Delete();

            var data = new GameSaveData
            {
                loop = 5,
                totalFailures = 2,
                recentFailedLoops = 1,
                totalCorrectDecisions = 7,
                fourFingerBruise = true,
                twelvePins = true,
                secondSubject = false,
                atticReady = false,
                playTimeSeconds = 321.5f
            };
            data.SetFlag("read_incident_report");

            Assert.IsTrue(service.Save(data));
            GameSaveData loaded = service.Load();

            Assert.IsNotNull(loaded);
            Assert.AreEqual(SaveService.CurrentVersion, loaded.version);
            Assert.AreEqual(5, loaded.loop);
            Assert.AreEqual(2, loaded.totalFailures);
            Assert.AreEqual(1, loaded.recentFailedLoops);
            Assert.AreEqual(7, loaded.totalCorrectDecisions);
            Assert.IsTrue(loaded.fourFingerBruise);
            Assert.IsTrue(loaded.twelvePins);
            Assert.IsFalse(loaded.secondSubject);
            Assert.AreEqual(321.5f, loaded.playTimeSeconds, 0.001f);
            Assert.IsTrue(loaded.HasFlag("read_incident_report"));
            Assert.IsFalse(File.Exists(path + ".tmp"), "The temp file must not be left behind.");

            service.Delete();
            Assert.IsFalse(service.Exists());
        }

        [Test]
        public void S02_DamagedSaveFallsBackToBackupThenToNothing()
        {
            string path = ScratchPath("s02_save.json");
            var service = new SaveService(path);
            service.Delete();

            Assert.IsTrue(service.Save(new GameSaveData { loop = 3 }));
            Assert.IsTrue(service.Save(new GameSaveData { loop = 6 }));
            Assert.IsTrue(File.Exists(service.BackupPath), "A second save must keep the first as a backup.");

            File.WriteAllText(path, "{ this is not json");
            GameSaveData recovered = service.Load();
            Assert.IsNotNull(recovered, "A damaged save must fall back to the backup.");
            Assert.IsTrue(service.LastLoadWasCorrupt);
            Assert.IsTrue(service.LastLoadUsedBackup);
            Assert.AreEqual(3, recovered.loop);

            File.WriteAllText(service.BackupPath, string.Empty);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("unreadable"));
            Assert.IsNull(service.Load(), "With both copies damaged there is nothing to continue.");

            File.WriteAllText(path, "{\"version\":1,\"loop\":99,\"totalFailures\":-4}");
            GameSaveData clamped = service.Load();
            Assert.IsNotNull(clamped);
            Assert.AreEqual(LoopManager.MaxLoops, clamped.loop, "Out-of-range loops are clamped.");
            Assert.AreEqual(0, clamped.totalFailures);

            service.Delete();
        }

        [UnityTest]
        public IEnumerator S03_LoopStartsWriteCheckpointsButTheMenuBootDoesNot()
        {
            yield return LoadHotelScene();

            GameSession session = GameSession.Instance;
            LoopManager loop = Object.FindFirstObjectByType<LoopManager>();
            Assert.IsNotNull(session, "GameSession must be installed in the hotel scene.");
            Assert.AreEqual(1, Object.FindObjectsByType<GameSession>(FindObjectsSortMode.None).Length, "Exactly one GameSession.");
            StringAssert.Contains(GameSession.TestSaveFileName, session.Saves.FilePath, "Tests must never write the player's real save.");

            session.DeleteSave();
            Assert.IsFalse(session.HasContinue);

            loop.StartNewGame(true);
            Assert.IsTrue(session.HasContinue, "New Game writes a Loop 1 checkpoint.");
            Assert.AreEqual(1, session.Saves.Load().loop);

            // Fail on Loop 3: the hotel resets to Loop 1 and keeps the bruise and the twelfth pin.
            loop.BeginLoop(3, true, null, false);
            Assert.IsFalse(loop.SubmitDecision(LoopDecision.GoBack, false));
            GameSaveData afterFailure = session.Saves.Load();
            Assert.AreEqual(1, afterFailure.loop);
            Assert.AreEqual(1, afterFailure.totalFailures);
            Assert.IsTrue(afterFailure.fourFingerBruise);
            Assert.IsTrue(afterFailure.twelvePins);

            loop.BeginLoop(4, true, null, false);
            Assert.AreEqual(4, session.Saves.Load().loop, "Each loop start is a checkpoint.");

            // Reloading boots Loop 1 behind the scenes; that must not overwrite the save.
            yield return LoadHotelScene();
            Assert.IsNotNull(GameSession.Instance);
            Assert.IsTrue(GameSession.Instance.HasContinue);
            Assert.AreEqual(4, GameSession.Instance.Saves.Load().loop, "The automatic Loop 1 boot must not touch the save.");
        }

        [UnityTest]
        public IEnumerator S04_MenuContinueRestoresLoopAndFailureScars()
        {
            yield return LoadHotelScene();
            GameSession.Instance.DeleteSave();

            GameSession.Instance.Saves.Save(new GameSaveData
            {
                loop = 6,
                totalFailures = 3,
                recentFailedLoops = 2,
                totalCorrectDecisions = 9,
                fourFingerBruise = true,
                twelvePins = true,
                secondSubject = true
            });

            yield return LoadHotelScene();

            MainMenuController menu = Object.FindFirstObjectByType<MainMenuController>();
            LoopManager loop = Object.FindFirstObjectByType<LoopManager>();
            NoticeboardPinSystem board = Object.FindFirstObjectByType<NoticeboardPinSystem>();
            FirstPersonController player = Object.FindFirstObjectByType<FirstPersonController>();
            Assert.AreEqual(1, loop.CurrentLoop, "Before Continue the hotel is on its boot loop.");

            menu.OpenMenu();
            Assert.AreEqual(MainMenuController.ContinueLabel, menu.EnterLobbyButton.GetComponentInChildren<Text>().text);

            player.transform.position = new Vector3(0f, 0.05f, 30f);
            menu.ContinueOrEnterLobby();
            yield return null;

            Assert.IsFalse(menu.IsOpen);
            Assert.IsFalse(CinematicIntroDirector.IsAnyIntroPlaying, "Continue skips the opening story.");
            Assert.AreEqual(6, loop.CurrentLoop);
            Assert.AreEqual(3, loop.TotalFailures);
            Assert.AreEqual(9, loop.TotalCorrectDecisions);
            Assert.IsTrue(loop.HasFourFingerBruise);
            Assert.IsTrue(board.NarrativeExtraPinLocked);
            Assert.IsTrue(board.NarrativeSecondSubjectLocked);
            Assert.IsFalse(loop.IsAtticSequenceReady);
            Assert.Less(Vector3.Distance(player.transform.position, LoopStart), 0.5f, "Continue starts at the lobby.");
            Assert.IsFalse(player.MovementLocked, "The player can move after Continue.");
        }

        [UnityTest]
        public IEnumerator S05_PauseRestartCheckpointReturnsToLoopStart()
        {
            yield return LoadHotelScene();
            GameSession session = GameSession.Instance;
            session.DeleteSave();

            LoopManager loop = Object.FindFirstObjectByType<LoopManager>();
            PauseMenuController pause = Object.FindFirstObjectByType<PauseMenuController>();
            FirstPersonController player = Object.FindFirstObjectByType<FirstPersonController>();
            NoticeboardPinSystem board = Object.FindFirstObjectByType<NoticeboardPinSystem>();

            loop.StartNewGame(true);
            loop.BeginLoop(5, true, null, false);
            Assert.AreEqual(5, session.CurrentCheckpoint.loop);

            // Mid-loop the player walks deep into the corridor and an anomaly is live.
            loop.BeginLoop(5, false, AnomalyId.Anomaly07_WrongRoomNumber, false);
            session.SaveCheckpoint();
            player.transform.position = new Vector3(0f, 0.05f, 40f);

            pause.Pause();
            Assert.AreEqual(0f, Time.timeScale);
            pause.RestartCheckpoint();
            yield return null;

            Assert.IsFalse(pause.IsPaused);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(5, loop.CurrentLoop);
            Assert.AreEqual(0, loop.TotalFailures);
            Assert.IsFalse(board.HasNarrativeFailureMarks);
            Assert.Less(Vector3.Distance(player.transform.position, LoopStart), 0.5f);
        }

        [UnityTest]
        public IEnumerator S06_AtticReadySaveReopensTheStaircase()
        {
            yield return LoadHotelScene();
            GameSession.Instance.DeleteSave();
            GameSession.Instance.Saves.Save(new GameSaveData { loop = 8, totalCorrectDecisions = 8, atticReady = true });

            yield return LoadHotelScene();
            LoopManager loop = Object.FindFirstObjectByType<LoopManager>();
            FinaleManager finale = Object.FindFirstObjectByType<FinaleManager>();
            Assert.IsNotNull(finale);
            Assert.AreEqual(FinaleStage.Locked, finale.CurrentStage);

            Assert.IsTrue(GameSession.Instance.Continue());
            yield return null;

            Assert.AreEqual(LoopManager.MaxLoops, loop.CurrentLoop);
            Assert.IsTrue(loop.IsAtticSequenceReady);
            Assert.AreEqual(LoopState.AtticReady, loop.CurrentLoopState);
            Assert.GreaterOrEqual((int)finale.CurrentStage, (int)FinaleStage.AtticUnlocked, "The attic must be unlocked again.");
            Assert.IsTrue(GameSession.Instance.Saves.Load().atticReady, "The attic checkpoint stays saved.");
        }

        [UnityTest]
        public IEnumerator S07_NoSaveMeansEnterLobbyStartsLoopOne()
        {
            yield return LoadHotelScene();
            GameSession.Instance.DeleteSave();

            MainMenuController menu = Object.FindFirstObjectByType<MainMenuController>();
            LoopManager loop = Object.FindFirstObjectByType<LoopManager>();
            loop.BeginLoop(4, true, null, false);
            GameSession.Instance.DeleteSave();

            menu.OpenMenu();
            Assert.AreEqual(MainMenuController.EnterLobbyLabel, menu.EnterLobbyButton.GetComponentInChildren<Text>().text);
            menu.ContinueOrEnterLobby();
            yield return null;

            Assert.AreEqual(1, loop.CurrentLoop);
            Assert.AreEqual(0, loop.TotalFailures);
            Assert.IsTrue(GameSession.Instance.HasContinue, "Entering the lobby starts a fresh checkpoint.");
        }
    }
}
