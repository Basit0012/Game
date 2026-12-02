using System.Collections;
using EndlessHallway.Anomalies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessHallway.Tests.PlayMode
{
    public class NoticeboardPinTests
    {
        private IEnumerator LoadHotelScene()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Assets/_Project/Scenes/Hotel_MarrowPoint.unity", LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator P01_NoticeboardStartsWithElevenOriginalPins()
        {
            yield return LoadHotelScene();

            NoticeboardPinSystem pinSystem = Object.FindFirstObjectByType<NoticeboardPinSystem>();
            Assert.IsNotNull(pinSystem);
            Assert.AreEqual(11, pinSystem.OriginalPinCount);
            Assert.AreEqual(11, pinSystem.ActivePinCount);
            Assert.IsFalse(pinSystem.IsExtraPinActive);
            Assert.IsFalse(pinSystem.IsPinMissing);
        }

        [UnityTest]
        public IEnumerator P02_MissingPinRemovesAndRestoresCleanly()
        {
            yield return LoadHotelScene();

            NoticeboardPinSystem pinSystem = Object.FindFirstObjectByType<NoticeboardPinSystem>();
            GameObject pin11 = GameObject.Find("CorkPin_11");
            Assert.IsNotNull(pin11);
            Vector3 baselinePos = pin11.transform.localPosition;

            pinSystem.SetMissingPinState(true, 10);
            Assert.AreEqual(10, pinSystem.ActivePinCount);
            Assert.IsFalse(pin11.activeSelf);

            pinSystem.RestoreToBaseline(true);
            Assert.AreEqual(11, pinSystem.ActivePinCount);
            Assert.IsTrue(pin11.activeSelf);
            Assert.AreEqual(baselinePos, pin11.transform.localPosition);
        }

        [UnityTest]
        public IEnumerator P03_ExtraPinDoesNotDuplicatePinsAcrossRepeatedTriggers()
        {
            yield return LoadHotelScene();

            NoticeboardPinSystem pinSystem = Object.FindFirstObjectByType<NoticeboardPinSystem>();
            for (int i = 0; i < 4; i++)
            {
                pinSystem.SetExtraPinAnomalyState(true);
                Assert.AreEqual(12, pinSystem.ActivePinCount);
                Assert.AreEqual(11, pinSystem.OriginalPinCount);

                pinSystem.RestoreToBaseline(true);
                Assert.AreEqual(11, pinSystem.ActivePinCount);
            }

            int extraObjCount = 0;
            GameObject[] all = Resources.FindObjectsOfTypeAll<GameObject>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name == "CorkPin_12_Extra" && all[i].scene.IsValid())
                {
                    extraObjCount++;
                }
            }
            Assert.AreEqual(1, extraObjCount);
        }

        [UnityTest]
        public IEnumerator P04_DocumentChangesAndIncidentReportRewriteRestoreCleanly()
        {
            yield return LoadHotelScene();

            NoticeboardPinSystem pinSystem = Object.FindFirstObjectByType<NoticeboardPinSystem>();
            GameObject note4 = GameObject.Find("CorkNote_4");
            GameObject reportGo = GameObject.Find("IncidentReport_Claim4471M");
            var reportProp = reportGo.GetComponent<EndlessHallway.Interaction.InspectableProp>();
            var reportMr = reportGo.GetComponent<MeshRenderer>();
            var note4Mr = note4.GetComponent<MeshRenderer>();

            Material origNoteMat = note4Mr.sharedMaterial;
            Material origReportMat = reportMr.sharedMaterial;
            string origReportMsg = reportProp.InspectionMessage;

            pinSystem.SetAlteredNoticeState(true);
            pinSystem.SetIncidentReportRewriteState(true);

            Assert.IsTrue(pinSystem.IsNoticeAltered);
            Assert.IsTrue(pinSystem.IsIncidentReportRewritten);
            Assert.IsTrue(reportProp.InspectionMessage.Contains("Second subject: I. Hale"));
            Assert.AreNotSame(origReportMat, reportMr.sharedMaterial);

            pinSystem.RestoreToBaseline(true);

            Assert.IsFalse(pinSystem.IsNoticeAltered);
            Assert.IsFalse(pinSystem.IsIncidentReportRewritten);
            Assert.AreEqual(origNoteMat, note4Mr.sharedMaterial);
            Assert.AreEqual(origReportMat, reportMr.sharedMaterial);
            Assert.AreEqual(origReportMsg, reportProp.InspectionMessage);
        }
    }
}
