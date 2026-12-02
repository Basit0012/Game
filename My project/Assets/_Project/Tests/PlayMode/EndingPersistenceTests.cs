using System.Collections;
using System.IO;
using System.Linq;
using EndlessHallway.Finale;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessHallway.Tests.PlayMode
{
    public class EndingPersistenceTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";

        private string _savePath;

        [SetUp]
        public void CreateSavePath()
        {
            _savePath = Path.Combine(
                Application.temporaryCachePath,
                $"marrow_point_finale_persistence_{System.Guid.NewGuid():N}.json");
        }

        [TearDown]
        public void DeleteSavePath()
        {
            if (!string.IsNullOrWhiteSpace(_savePath))
            {
                new FinaleSaveSystem(_savePath).Delete();
            }
        }

        [Test]
        public void P01_SaveRoundTripPreservesEndingRecordAndCleansTemporaryFiles()
        {
            FinaleSaveSystem saveSystem = new FinaleSaveSystem(_savePath);
            FinaleSaveData data = new FinaleSaveData
            {
                atticUnlocked = true,
                atticEntered = true,
                portraitExamined = true,
                ledgerRead = true,
                faceRevealed = true,
                acceptanceSeen = true,
                lastEnding = FinaleEnding.Acceptance.ToString(),
                lastSavedLoop = 8
            };

            Assert.That(saveSystem.Save(data), Is.True);
            Assert.That(saveSystem.Save(data), Is.True);
            Assert.That(File.Exists(_savePath), Is.True);
            Assert.That(File.Exists(_savePath + ".tmp"), Is.False);
            Assert.That(File.Exists(_savePath + ".bak"), Is.False);
            Assert.That(data.saveCount, Is.EqualTo(2));

            FinaleSaveData loaded = saveSystem.Load();
            Assert.That(saveSystem.LastOperationSucceeded, Is.True);
            Assert.That(saveSystem.LastLoadWasCorrupt, Is.False);
            Assert.That(loaded.version, Is.EqualTo(FinaleSaveSystem.CurrentVersion));
            Assert.That(loaded.atticUnlocked, Is.True);
            Assert.That(loaded.atticEntered, Is.True);
            Assert.That(loaded.portraitExamined, Is.True);
            Assert.That(loaded.ledgerRead, Is.True);
            Assert.That(loaded.faceRevealed, Is.True);
            Assert.That(loaded.acceptanceSeen, Is.True);
            Assert.That(loaded.erosionSeen, Is.False);
            Assert.That(loaded.lastEnding, Is.EqualTo("Acceptance"));
            Assert.That(loaded.lastSavedLoop, Is.EqualTo(8));
            Assert.That(loaded.saveCount, Is.EqualTo(2));
            Assert.That(string.IsNullOrWhiteSpace(loaded.lastSavedUtc), Is.False);
            Assert.That(loaded.HasSeenEnding(FinaleEnding.Acceptance), Is.True);
            Assert.That(loaded.HasSeenEnding(FinaleEnding.Erosion), Is.False);
        }

        [Test]
        public void P02_CorruptSaveLoadsCleanStateWithoutThrowing()
        {
            File.WriteAllText(_savePath, "{ this is not valid json");
            FinaleSaveSystem saveSystem = new FinaleSaveSystem(_savePath);

            FinaleSaveData loaded = saveSystem.Load();

            Assert.That(loaded, Is.Not.Null);
            Assert.That(saveSystem.LastLoadWasCorrupt, Is.True);
            Assert.That(loaded.version, Is.EqualTo(FinaleSaveSystem.CurrentVersion));
            Assert.That(loaded.acceptanceSeen, Is.False);
            Assert.That(loaded.erosionSeen, Is.False);
            Assert.That(loaded.lastEnding, Is.EqualTo("None"));
        }

        [Test]
        public void P03_DeleteRemovesTheEndingRecordAndSecondaryFiles()
        {
            FinaleSaveSystem saveSystem = new FinaleSaveSystem(_savePath);
            Assert.That(saveSystem.Save(new FinaleSaveData { erosionSeen = true }), Is.True);
            File.WriteAllText(_savePath + ".tmp", "stale");
            File.WriteAllText(_savePath + ".bak", "stale");

            Assert.That(saveSystem.Delete(), Is.True);
            Assert.That(saveSystem.Exists(), Is.False);
            Assert.That(File.Exists(_savePath + ".tmp"), Is.False);
            Assert.That(File.Exists(_savePath + ".bak"), Is.False);
        }

        [UnityTest]
        public IEnumerator P04_FinaleManagerPersistsTheCommittedEndingToDisk()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;

            FinaleManager finale = Object.FindFirstObjectByType<FinaleManager>();
            Assert.That(finale, Is.Not.Null);
            finale.SetSaveSystem(new FinaleSaveSystem(_savePath));

            finale.UnlockAtticSequence();
            finale.NotifyStaircaseStarted();
            finale.NotifyPlayerEnteredAttic();
            finale.NotifyPortraitExamined();
            finale.NotifyLedgerRead();
            finale.NotifyFaceRevealed();
            finale.OpenEndingChoice();

            FinaleInteractable leaveHim = Object
                .FindObjectsByType<FinaleInteractable>(FindObjectsSortMode.None)
                .FirstOrDefault(item => item.Kind == FinaleInteractionKind.LeaveHim);
            Assert.That(leaveHim, Is.Not.Null);
            leaveHim.Interact();
            yield return null;

            Assert.That(finale.SelectedEnding, Is.EqualTo(FinaleEnding.Erosion));

            FinaleSaveSystem disk = new FinaleSaveSystem(_savePath);
            FinaleSaveData loaded = disk.Load();
            Assert.That(disk.LastLoadWasCorrupt, Is.False);
            Assert.That(loaded.erosionSeen, Is.True);
            Assert.That(loaded.acceptanceSeen, Is.False);
            Assert.That(loaded.faceRevealed, Is.True);
            Assert.That(loaded.ledgerRead, Is.True);
            Assert.That(loaded.portraitExamined, Is.True);
            Assert.That(loaded.lastEnding, Is.EqualTo("Erosion"));
            Assert.That(loaded.lastSavedLoop, Is.EqualTo(1));
            Assert.That(loaded.epilogueSeen, Is.False);
        }
    }
}
