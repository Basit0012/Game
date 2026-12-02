using System.Collections;
using System.Collections.Generic;
using EndlessHallway.Anomalies;
using EndlessHallway.Lighting;
using EndlessHallway.Observer;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessHallway.Tests.PlayMode
{
    public class AnomalyGameplayTests
    {
        private IEnumerator LoadHotelScene()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Hotel_MarrowPoint.unity", LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator A01_ExactlyTwentyUniqueAnomalyDefinitionsExist()
        {
            yield return LoadHotelScene();

            AnomalyManager mgr = Object.FindFirstObjectByType<AnomalyManager>();
            Assert.IsNotNull(mgr);
            Assert.AreEqual(20, mgr.DefinitionCount);

            HashSet<AnomalyId> ids = new HashSet<AnomalyId>();
            HashSet<string> codes = new HashSet<string>();
            for (int i = 0; i < mgr.Definitions.Count; i++)
            {
                AnomalyDefinition def = mgr.Definitions[i];
                Assert.IsNotNull(def);
                Assert.AreNotEqual(AnomalyId.None, def.AnomalyId);
                Assert.IsTrue(ids.Add(def.AnomalyId), $"Duplicate AnomalyId: {def.AnomalyId}");
                Assert.IsTrue(codes.Add(def.UniqueCode), $"Duplicate UniqueCode: {def.UniqueCode}");
            }
        }

        [UnityTest]
        public IEnumerator A02_AllTwentyAnomaliesActivateAndRestoreCleanly()
        {
            yield return LoadHotelScene();

            AnomalyManager mgr = Object.FindFirstObjectByType<AnomalyManager>();
            Assert.IsNotNull(mgr);

            for (int idVal = 1; idVal <= 20; idVal++)
            {
                AnomalyId id = (AnomalyId)idVal;
                bool activated = mgr.ActivateAnomalyById(id, true);
                Assert.IsTrue(activated, $"Anomaly {id} failed to activate in Hotel_MarrowPoint.");
                Assert.IsTrue(mgr.HasActiveAnomaly);

                yield return null;

                mgr.DeactivateAndRestoreAll(true);
                Assert.IsFalse(mgr.HasActiveAnomaly, $"Anomaly {id} failed to clear after restore.");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator A03_NoAnomalyProbabilityMeetsMinimumThirtyPercentThreshold()
        {
            yield return LoadHotelScene();

            AnomalyManager mgr = Object.FindFirstObjectByType<AnomalyManager>();
            Assert.GreaterOrEqual(mgr.ConfiguredNoAnomalyProbability, 0.30f);

            int seed = 0;
            mgr.SetRandomProvider(() =>
            {
                seed = (seed + 37) % 100;
                return seed / 100f;
            });

            int noAnomalyCount = 0;
            const int totalTrials = 100;
            for (int i = 0; i < totalTrials; i++)
            {
                AnomalyId rolled = mgr.PrepareLoopOutcome((i % 8) + 1);
                if (rolled == AnomalyId.None) noAnomalyCount++;
                mgr.DeactivateAndRestoreAll(true);
            }

            Assert.GreaterOrEqual(noAnomalyCount, 30, $"Expected >=30 no-anomaly outcomes out of 100, got {noAnomalyCount}.");
        }

        [UnityTest]
        public IEnumerator A04_CooldownsAndIncompatibleCombinationsAreEnforced()
        {
            yield return LoadHotelScene();

            AnomalyManager mgr = Object.FindFirstObjectByType<AnomalyManager>();
            Assert.IsFalse(mgr.AreAnomaliesCompatible(AnomalyId.Anomaly01_PaintingEyes, AnomalyId.Anomaly02_PaintingDisappearance));
            Assert.IsFalse(mgr.AreAnomaliesCompatible(AnomalyId.Anomaly14_MissingPin, AnomalyId.Anomaly15_ExtraPin));

            Assert.IsTrue(mgr.ActivateAnomalyById(AnomalyId.Anomaly01_PaintingEyes, true));
            Assert.IsFalse(mgr.ActivateAnomalyById(AnomalyId.Anomaly02_PaintingDisappearance, true));

            mgr.DeactivateAndRestoreAll(true);
            Assert.IsTrue(mgr.IsOnCooldown(AnomalyId.Anomaly01_PaintingEyes));
            Assert.IsFalse(mgr.ActivateAnomalyById(AnomalyId.Anomaly01_PaintingEyes, false));
        }

        [UnityTest]
        public IEnumerator A05_RepeatedLoopRestorationsProduceZeroTransformDrift()
        {
            yield return LoadHotelScene();

            AnomalyManager mgr = Object.FindFirstObjectByType<AnomalyManager>();
            GameObject chair = GameObject.Find("mid_century_lounge_chair_2k");
            GameObject wheelchair = GameObject.Find("wheelchair_01_2k");
            GameObject can = GameObject.Find("can_rusted_2k");

            Vector3 chairBase = chair.transform.position;
            Vector3 wcBase = wheelchair.transform.position;
            Vector3 canBase = can.transform.position;

            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(mgr.ActivateAnomalyById(AnomalyId.Anomaly09_MovingChair, true));
                mgr.DeactivateAndRestoreAll(true);

                Assert.IsTrue(mgr.ActivateAnomalyById(AnomalyId.Anomaly16_Wheelchair, true));
                mgr.DeactivateAndRestoreAll(true);

                Assert.IsTrue(mgr.ActivateAnomalyById(AnomalyId.Anomaly17_RollingCan, true));
                yield return null;
                mgr.DeactivateAndRestoreAll(true);
            }

            Assert.Less(Vector3.Distance(chairBase, chair.transform.position), 0.001f);
            Assert.Less(Vector3.Distance(wcBase, wheelchair.transform.position), 0.001f);
            Assert.Less(Vector3.Distance(canBase, can.transform.position), 0.001f);
        }

        [UnityTest]
        public IEnumerator A06_BlackoutAndObserverAnomaliesPreserveSingletonsAndRestore()
        {
            yield return LoadHotelScene();

            AnomalyManager mgr = Object.FindFirstObjectByType<AnomalyManager>();
            LightingController lighting = Object.FindFirstObjectByType<LightingController>();

            Assert.IsTrue(mgr.ActivateAnomalyById(AnomalyId.Anomaly08_DistantFigure, true));
            yield return null;
            Assert.AreEqual(1, Object.FindObjectsByType<ObserverAI>(FindObjectsSortMode.None).Length);
            mgr.DeactivateAndRestoreAll(true);

            var player = GameObject.Find("Player");
            if (player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = new Vector3(0f, 0.08f, 14f);
                if (cc != null) cc.enabled = true;
            }

            Assert.IsTrue(mgr.ActivateAnomalyById(AnomalyId.Anomaly18_Blackout, true));
            yield return null;
            Assert.IsTrue(lighting.IsBlackoutActive);

            mgr.DeactivateAndRestoreAll(true);
            yield return null;
            Assert.IsFalse(lighting.IsBlackoutActive);
        }

        [UnityTest]
        public IEnumerator A07_SceneReloadClearsAnomaliesAndHidesDebugOverlayByDefault()
        {
            yield return LoadHotelScene();

            AnomalyManager mgr = Object.FindFirstObjectByType<AnomalyManager>();
            AnomalyDebugOverlay overlay = Object.FindFirstObjectByType<AnomalyDebugOverlay>();
            Assert.IsFalse(overlay.IsOverlayVisible);

            overlay.ToggleOverlay();
            Assert.IsTrue(overlay.IsOverlayVisible);

            mgr.ActivateAnomalyById(AnomalyId.Anomaly12_BloodMark, true);
            Assert.IsNotNull(GameObject.Find("Anomaly_BloodMarkDecal"));

            yield return LoadHotelScene();

            AnomalyManager reloadedMgr = Object.FindFirstObjectByType<AnomalyManager>();
            AnomalyDebugOverlay reloadedOverlay = Object.FindFirstObjectByType<AnomalyDebugOverlay>();
            Assert.IsFalse(reloadedOverlay.IsOverlayVisible);
            Assert.IsNull(GameObject.Find("Anomaly_BloodMarkDecal"));
            Assert.IsNotNull(reloadedMgr);
        }
    }
}
