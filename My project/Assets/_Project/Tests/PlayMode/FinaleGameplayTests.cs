using System.Collections;
using System.IO;
using System.Linq;
using EndlessHallway.Anomalies;
using EndlessHallway.Finale;
using EndlessHallway.Interaction;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessHallway.Tests.PlayMode
{
    public class FinaleGameplayTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";

        private FinaleManager _finale;
        private string _savePath;

        [UnitySetUp]
        public IEnumerator LoadFinaleScene()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;

            _finale = Object.FindFirstObjectByType<FinaleManager>();
            Assert.That(_finale, Is.Not.Null, "FinaleManager must exist in the hotel scene.");

            _savePath = Path.Combine(
                Application.temporaryCachePath,
                $"marrow_point_finale_gameplay_{System.Guid.NewGuid():N}.json");
            _finale.SetSaveSystem(new FinaleSaveSystem(_savePath));
        }

        [TearDown]
        public void CleanupSaveFile()
        {
            if (!string.IsNullOrWhiteSpace(_savePath))
            {
                new FinaleSaveSystem(_savePath).Delete();
            }
        }

        [UnityTest]
        public IEnumerator F01_AtticGateStartsLockedAndUnlocksTheElevatorRouteNotTheStairs()
        {
            GameObject barrier = GameObject.Find("AtticBarrier");
            FinaleStaircase staircase = Object.FindFirstObjectByType<FinaleStaircase>();
            AtticDoor door = Object.FindFirstObjectByType<AtticDoor>();

            Assert.That(barrier, Is.Not.Null, "The physical attic barrier must exist.");
            Assert.That(staircase, Is.Not.Null, "FinaleStaircase must exist.");
            Assert.That(door, Is.Not.Null, "AtticDoor must exist.");
            Assert.That(_finale.CurrentStage, Is.EqualTo(FinaleStage.Locked));
            Assert.That(barrier.activeSelf, Is.True, "The attic must start physically sealed.");
            Assert.That(staircase.IsAtticUnlocked, Is.False);
            Assert.That(staircase.TotalSteps, Is.EqualTo(16), "The finale must use all sixteen authored steps.");
            Assert.That(door.IsOpen, Is.False);

            _finale.UnlockAtticSequence();
            yield return null;

            Assert.That(_finale.CurrentStage, Is.EqualTo(FinaleStage.AtticUnlocked));
            Assert.That(staircase.IsAtticUnlocked, Is.True);
            Assert.That(barrier.activeSelf, Is.False, "The earned attic gate must remove the physical barrier.");
            // The elevator carries the player up (ElevatorLoopTransit); the stairs are scenery and
            // end at the shut attic door, and their climb trigger is off.
            Assert.That(staircase.IsStairClimbEnabled, Is.False, "The staircase does not drive the finale.");
            Assert.That(door.IsOpen, Is.False, "The stair door stays shut: the attic is reached by elevator.");

            _finale.UnlockAtticSequence();
            Assert.That(_finale.CurrentStage, Is.EqualTo(FinaleStage.AtticUnlocked),
                "A repeated unlock request must not rewind progression.");
        }

        [UnityTest]
        public IEnumerator F02_PortraitAndLedgerDiscoveriesStageTheObserverAndOpenTheChoice()
        {
            _finale.UnlockAtticSequence();
            _finale.NotifyStaircaseStarted();
            _finale.NotifyPlayerEnteredAttic();
            yield return null;

            FinaleInteractable portrait = FindInteractable(FinaleInteractionKind.Portrait);
            Assert.That(portrait, Is.Not.Null, "The wet portrait interaction must exist.");
            Assert.That(portrait.IsAvailable, Is.True, "The portrait must be readable after entering the attic.");

            portrait.Interact();
            Assert.That(_finale.HasPortraitExamined, Is.True);
            Assert.That(_finale.CurrentStage, Is.EqualTo(FinaleStage.PortraitExamined));

            InspectableProp ledger = FindLedger();
            Assert.That(ledger, Is.Not.Null, "The Marrow Point Ledger must remain inspectable.");
            ledger.Interact();
            yield return null;

            Assert.That(_finale.HasReadLedger, Is.True);
            Assert.That(_finale.CurrentStage, Is.EqualTo(FinaleStage.ObserverApproach));
            Assert.That(_finale.ObserverFinale, Is.Not.Null);
            Assert.That(_finale.ObserverFinale.Mode, Is.EqualTo(FinaleObserverMode.Approach));

            _finale.NotifyFaceRevealed();
            Assert.That(_finale.HasFaceRevealed, Is.True);
            Assert.That(_finale.CurrentStage, Is.EqualTo(FinaleStage.FaceRevealed));

            _finale.OpenEndingChoice();
            Assert.That(_finale.CurrentStage, Is.EqualTo(FinaleStage.EndingChoice));
            Assert.That(_finale.IsEndingChoiceOpen, Is.True);

            FinaleInteractable leaveHim = FindInteractable(FinaleInteractionKind.LeaveHim);
            Assert.That(leaveHim, Is.Not.Null, "The Leave him ending interaction must exist.");
            Assert.That(leaveHim.IsAvailable, Is.True, "Leave him must only be offered at the ending choice.");
            Assert.That(ledger.PromptText, Is.EqualTo("Burn the ledger"),
                "The ledger must become the Burn the ledger ending choice.");

            FinaleInteractable[] endingInteractables = Object
                .FindObjectsByType<FinaleInteractable>(FindObjectsSortMode.None)
                .Where(item => item.Kind == FinaleInteractionKind.LeaveHim)
                .ToArray();
            Assert.That(endingInteractables.Length, Is.EqualTo(1),
                "There must be exactly one separate Leave him choice object.");
        }

        [UnityTest]
        public IEnumerator F03_AcceptanceBurnsTheLedgerAndErosionLeavesHim()
        {
            AdvanceToEndingChoice();

            InspectableProp ledger = FindLedger();
            Assert.That(ledger.PromptText, Is.EqualTo("Burn the ledger"));
            ledger.Interact();
            yield return null;

            Assert.That(_finale.SelectedEnding, Is.EqualTo(FinaleEnding.Acceptance));
            Assert.That(_finale.CurrentStage, Is.EqualTo(FinaleStage.Acceptance));
            Assert.That(_finale.SaveData.acceptanceSeen, Is.True);
            Assert.That(_finale.SaveData.erosionSeen, Is.False);
            Assert.That(_finale.ChooseEnding(FinaleEnding.Erosion), Is.False,
                "The ending must commit exactly once.");

            AsyncOperation reload = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            while (!reload.isDone)
            {
                yield return null;
            }
            yield return null;

            _finale = Object.FindFirstObjectByType<FinaleManager>();
            Assert.That(_finale, Is.Not.Null);
            _finale.SetSaveSystem(new FinaleSaveSystem(_savePath));
            AdvanceToEndingChoice();

            FinaleInteractable leaveHim = FindInteractable(FinaleInteractionKind.LeaveHim);
            Assert.That(leaveHim, Is.Not.Null);
            leaveHim.Interact();
            yield return null;

            Assert.That(_finale.SelectedEnding, Is.EqualTo(FinaleEnding.Erosion));
            Assert.That(_finale.CurrentStage, Is.EqualTo(FinaleStage.Erosion));
            Assert.That(_finale.SaveData.erosionSeen, Is.True);
            Assert.That(_finale.SaveData.acceptanceSeen, Is.True,
                "Previously seen ending records must be preserved.");
        }

        private void AdvanceToEndingChoice()
        {
            _finale.UnlockAtticSequence();
            _finale.NotifyStaircaseStarted();
            _finale.NotifyPlayerEnteredAttic();
            _finale.NotifyPortraitExamined();
            _finale.NotifyLedgerRead();
            _finale.NotifyFaceRevealed();
            _finale.OpenEndingChoice();
        }

        [UnityTest]
        public IEnumerator F04_ClearingLoopEightUnlocksTheFinaleThroughTheAtticReadyGate()
        {
            LoopManager loopManager = Object.FindFirstObjectByType<LoopManager>();
            Assert.That(loopManager, Is.Not.Null);
            Assert.That(_finale.HasAtticUnlocked, Is.False);

            loopManager.BeginLoop(8, true, null, false);
            Assert.That(loopManager.CurrentLoop, Is.EqualTo(8));

            bool cleared = loopManager.SubmitDecision(LoopDecision.GoOn, false);
            Assert.That(cleared, Is.True);
            Assert.That(loopManager.IsAtticSequenceReady, Is.True);

            yield return null;

            Assert.That(_finale.HasAtticUnlocked, Is.True,
                "Clearing Loop 8 must open the earned attic finale.");
            Assert.That(_finale.CurrentStage, Is.EqualTo(FinaleStage.AtticUnlocked));
        }

        [UnityTest]
        public IEnumerator F05_EarlyFaceRevealAndStairInterruptionAreBlocked()
        {
            Assert.That(_finale.CurrentStage, Is.EqualTo(FinaleStage.Locked));

            _finale.NotifyStaircaseStarted();
            _finale.NotifyPlayerEnteredAttic();
            _finale.NotifyPortraitExamined();
            _finale.NotifyLedgerRead();
            _finale.NotifyFaceRevealed();
            _finale.OpenEndingChoice();
            _finale.ChooseEnding(FinaleEnding.Acceptance);
            Assert.That(_finale.CurrentStage, Is.EqualTo(FinaleStage.Locked),
                "Finale stages must not advance before AtticReady unlocks.");

            _finale.UnlockAtticSequence();
            _finale.NotifyStaircaseStarted();
            _finale.NotifyPlayerEnteredAttic();
            _finale.NotifyPortraitExamined();
            _finale.NotifyFaceRevealed();
            Assert.That(_finale.HasFaceRevealed, Is.False,
                "Observer face reveal must remain blocked until ObserverApproach starts.");

            FinaleStaircase staircase = Object.FindFirstObjectByType<FinaleStaircase>();
            ObserverFinaleController observerFinale = Object.FindFirstObjectByType<ObserverFinaleController>();
            Assert.That(staircase, Is.Not.Null);
            Assert.That(observerFinale, Is.Not.Null);

            observerFinale.BeginStairClimb(staircase);
            _finale.NotifyLedgerRead();
            yield return null;

            Assert.That(observerFinale.Mode, Is.EqualTo(FinaleObserverMode.Approach));
            observerFinale.PlaceOnStairStep(staircase, 5);
            Assert.That(observerFinale.Mode, Is.EqualTo(FinaleObserverMode.Approach),
                "Remaining stair ticks must never pull the Observer back down once Approach begins.");
        }

        [UnityTest]
        public IEnumerator F06_NewGameResetsFinaleProgressAndClosesAttic()
        {
            LoopManager loopManager = Object.FindFirstObjectByType<LoopManager>();
            AtticDoor door = Object.FindFirstObjectByType<AtticDoor>();
            FinaleStaircase staircase = Object.FindFirstObjectByType<FinaleStaircase>();
            Assert.That(loopManager, Is.Not.Null);
            Assert.That(door, Is.Not.Null);
            Assert.That(staircase, Is.Not.Null);

            _finale.UnlockAtticSequence();
            _finale.NotifyStaircaseStarted();
            _finale.NotifyPlayerEnteredAttic();
            yield return null;
            Assert.That(_finale.HasAtticUnlocked, Is.True);

            loopManager.StartNewGame(true);
            yield return null;

            Assert.That(_finale.CurrentStage, Is.EqualTo(FinaleStage.Locked));
            Assert.That(_finale.HasAtticUnlocked, Is.False);
            Assert.That(staircase.IsAtticUnlocked, Is.False);
            Assert.That(door.IsOpen, Is.False);
        }

        private static FinaleInteractable FindInteractable(FinaleInteractionKind kind)
        {
            return Object
                .FindObjectsByType<FinaleInteractable>(FindObjectsSortMode.None)
                .FirstOrDefault(item => item.Kind == kind);
        }

        private static InspectableProp FindLedger()
        {
            return Object
                .FindObjectsByType<InspectableProp>(FindObjectsSortMode.None)
                .FirstOrDefault(item => item.PropName == "Marrow Point Ledger");
        }
    }
}
