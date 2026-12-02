using System.Collections;
using EndlessHallway.Anomalies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessHallway.Tests.PlayMode
{
    public class LoopProgressionTests
    {
        private IEnumerator LoadHotelScene()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Hotel_MarrowPoint.unity", LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator L01_CorrectGoBackAndGoOnDecisionsAdvanceLoops()
        {
            yield return LoadHotelScene();

            LoopManager loopMgr = Object.FindFirstObjectByType<LoopManager>();
            AnomalyManager anomMgr = Object.FindFirstObjectByType<AnomalyManager>();
            Assert.IsNotNull(loopMgr);
            Assert.IsNotNull(anomMgr);

            loopMgr.BeginLoop(1, false, AnomalyId.Anomaly07_WrongRoomNumber, false);
            Assert.IsTrue(anomMgr.HasActiveAnomaly);

            bool okBack = loopMgr.SubmitDecision(LoopDecision.GoBack, false);
            Assert.IsTrue(okBack);
            Assert.AreEqual(2, loopMgr.CurrentLoop);
            Assert.IsFalse(anomMgr.HasActiveAnomaly && anomMgr.ActiveAnomalyId == AnomalyId.Anomaly07_WrongRoomNumber);

            yield return new WaitForSeconds(0.75f);

            loopMgr.BeginLoop(2, true, null, false);
            Assert.IsFalse(anomMgr.HasActiveAnomaly);

            bool okOn = loopMgr.SubmitDecision(LoopDecision.GoOn, false);
            Assert.IsTrue(okOn);
            Assert.AreEqual(3, loopMgr.CurrentLoop);
        }

        [UnityTest]
        public IEnumerator L02_DuplicateDecisionsBlockedDuringCooldownAndTransition()
        {
            yield return LoadHotelScene();

            LoopManager loopMgr = Object.FindFirstObjectByType<LoopManager>();
            loopMgr.BeginLoop(1, true, null, false);

            bool first = loopMgr.SubmitDecision(LoopDecision.GoOn, false);
            bool duplicate = loopMgr.SubmitDecision(LoopDecision.GoOn, false);

            Assert.IsTrue(first);
            Assert.IsFalse(duplicate);
            Assert.AreEqual(2, loopMgr.CurrentLoop);
        }

        [UnityTest]
        public IEnumerator L03_IncorrectDecisionsResetLoopAndEscalateNarrativeConsequences()
        {
            yield return LoadHotelScene();

            LoopManager loopMgr = Object.FindFirstObjectByType<LoopManager>();
            NoticeboardPinSystem pinSys = Object.FindFirstObjectByType<NoticeboardPinSystem>();

            // Mistake #1 on Loop 1 (wrongly choose GoBack on a clean loop) -> lights die + reset to 1
            loopMgr.BeginLoop(1, true, null, false);
            bool res1 = loopMgr.SubmitDecision(LoopDecision.GoBack, false);
            Assert.IsFalse(res1);
            Assert.AreEqual(1, loopMgr.CurrentLoop);
            Assert.AreEqual(1, loopMgr.TotalFailures);
            Assert.AreEqual(1, pinSys.CurrentBrassLoopNumber);

            yield return new WaitForSeconds(0.75f);

            // Mistake #2 -> Four-finger bruise + 12 pins narrative failure mark
            loopMgr.BeginLoop(3, false, AnomalyId.Anomaly02_PaintingDisappearance, false);
            bool res2 = loopMgr.SubmitDecision(LoopDecision.GoOn, false);
            Assert.IsFalse(res2);
            Assert.AreEqual(1, loopMgr.CurrentLoop);
            Assert.AreEqual(2, loopMgr.TotalFailures);
            Assert.IsTrue(loopMgr.HasFourFingerBruise);
            Assert.AreEqual(12, pinSys.ActivePinCount);

            yield return new WaitForSeconds(0.75f);

            // Mistake #3 -> Severe escalation: Incident report adds Second subject: I. Hale
            loopMgr.BeginLoop(6, true, null, false);
            bool res3 = loopMgr.SubmitDecision(LoopDecision.GoBack, false);
            Assert.IsFalse(res3);
            Assert.AreEqual(1, loopMgr.CurrentLoop);
            Assert.IsTrue(pinSys.IsIncidentReportRewritten);
        }

        [UnityTest]
        public IEnumerator L04_ProgressionThroughAllEightLoopsReachesAtticReady()
        {
            yield return LoadHotelScene();

            LoopManager loopMgr = Object.FindFirstObjectByType<LoopManager>();
            NoticeboardPinSystem pinSys = Object.FindFirstObjectByType<NoticeboardPinSystem>();
            AnomalyManager anomMgr = Object.FindFirstObjectByType<AnomalyManager>();

            for (int loop = 1; loop <= 8; loop++)
            {
                loopMgr.BeginLoop(loop, null, null, false);
                Assert.AreEqual(loop, loopMgr.CurrentLoop);
                Assert.AreEqual(loop, pinSys.CurrentBrassLoopNumber);

                LoopDecision correct = anomMgr.HasActiveAnomaly ? LoopDecision.GoBack : LoopDecision.GoOn;
                bool passed = loopMgr.SubmitDecision(correct, false);
                Assert.IsTrue(passed, $"Decision on Loop {loop} should succeed.");

                if (loop < 8)
                {
                    yield return new WaitForSeconds(0.70f);
                }
            }

            Assert.IsTrue(loopMgr.IsAtticSequenceReady);
            Assert.AreEqual(LoopState.AtticReady, loopMgr.CurrentLoopState);
            Assert.AreEqual(8, pinSys.CurrentBrassLoopNumber);
        }
    }
}
