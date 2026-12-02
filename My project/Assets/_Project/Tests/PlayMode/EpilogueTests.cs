using System.Collections;
using System.IO;
using EndlessHallway.Anomalies;
using EndlessHallway.Finale;
using EndlessHallway.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessHallway.Tests.PlayMode
{
    public class EpilogueTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";

        private FinaleManager _finale;
        private EpilogueController _epilogue;
        private FirstPersonController _player;
        private string _savePath;

        [UnitySetUp]
        public IEnumerator LoadEpilogueScene()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;

            _finale = Object.FindFirstObjectByType<FinaleManager>();
            _epilogue = Object.FindFirstObjectByType<EpilogueController>();
            _player = Object.FindFirstObjectByType<FirstPersonController>();

            Assert.That(_finale, Is.Not.Null);
            Assert.That(_epilogue, Is.Not.Null);
            Assert.That(_player, Is.Not.Null);

            _savePath = Path.Combine(
                Application.temporaryCachePath,
                $"marrow_point_finale_epilogue_{System.Guid.NewGuid():N}.json");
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
        public IEnumerator E01_ApartmentHallwayStartsWith4BAndChangesTo4COnApproach()
        {
            Assert.That(_epilogue.IsActive, Is.False);
            Assert.That(GameObject.Find("Epilogue_ApartmentHallway"), Is.Null,
                "The apartment hallway must start hidden.");

            _epilogue.BeginEpilogue(FinaleEnding.Acceptance);
            yield return null;

            Assert.That(_epilogue.IsActive, Is.True);
            Assert.That(GameObject.Find("Epilogue_ApartmentHallway"), Is.Not.Null,
                "The apartment hallway must be visible after an ending.");
            Assert.That(_player.transform.position.x, Is.GreaterThan(100f),
                "The player must be placed in the separate apartment hallway.");
            Assert.That(_epilogue.PlaqueChanged, Is.False);
            Assert.That(_epilogue.CanReturnToLoopOne, Is.False);

            GameObject plaque = GameObject.Find("EpiloguePlaque_4B");
            Assert.That(plaque, Is.Not.Null, "The 4B plaque object must exist.");
            Renderer plaqueRenderer = plaque.GetComponent<Renderer>();
            Assert.That(plaqueRenderer, Is.Not.Null);
            Assert.That(plaqueRenderer.sharedMaterial.name, Is.EqualTo("MAT_Finale_Plaque_4B"));

            FinaleUI finaleUI = Object.FindFirstObjectByType<FinaleUI>();
            Assert.That(finaleUI, Is.Not.Null);
            Assert.That(finaleUI.CurrentCenterText, Is.EqualTo("THREE WEEKS LATER"));

            CharacterController controller = _player.GetComponent<CharacterController>();
            controller.enabled = false;
            _player.transform.position = new Vector3(
                _player.transform.position.x,
                _player.transform.position.y,
                5.7f);
            controller.enabled = true;
            yield return null;

            Assert.That(_epilogue.PlaqueChanged, Is.True);
            Assert.That(plaqueRenderer.sharedMaterial.name, Is.EqualTo("MAT_Finale_Plaque_4C"));
            Assert.That(_epilogue.CanReturnToLoopOne, Is.True);
            Assert.That(finaleUI.CurrentCenterText, Is.EqualTo("4C."));

            GameObject endDoor = GameObject.Find("EpilogueEndDoor");
            Assert.That(endDoor, Is.Not.Null);
            FinaleInteractable endDoorInteraction = endDoor.GetComponent<FinaleInteractable>();
            Assert.That(endDoorInteraction, Is.Not.Null);
            Assert.That(endDoorInteraction.IsAvailable, Is.True,
                "The Loop 1 door must unlock after 4B becomes 4C.");
        }

        [UnityTest]
        public IEnumerator E02_EndDoorReturnsToTheHotelAtLoopOne()
        {
            _epilogue.BeginEpilogue(FinaleEnding.Erosion);
            yield return null;

            Assert.That(_epilogue.IsActive, Is.True);
            FinaleUI finaleUI = Object.FindFirstObjectByType<FinaleUI>();
            Assert.That(finaleUI.CurrentCenterText, Is.EqualTo("THE SAME HALLWAY"));

            _epilogue.ForcePlaqueChangeForTesting();
            Assert.That(_epilogue.CanReturnToLoopOne, Is.True);

            _epilogue.ReturnToLoopOne();
            yield return new WaitForSeconds(3.2f);

            Assert.That(_epilogue.IsActive, Is.False);
            Assert.That(GameObject.Find("Epilogue_ApartmentHallway"), Is.Null,
                "The apartment hallway must be hidden after returning to Loop 1.");

            LoopManager loopManager = Object.FindFirstObjectByType<LoopManager>();
            Assert.That(loopManager, Is.Not.Null);
            Assert.That(loopManager.CurrentLoop, Is.EqualTo(1));
            Assert.That(_finale.CurrentStage, Is.EqualTo(FinaleStage.Complete));
            Assert.That(_player.transform.position.z, Is.LessThan(-10f),
                "The player must return to the authored hotel lobby start.");

            FinaleSaveSystem disk = new FinaleSaveSystem(_savePath);
            FinaleSaveData loaded = disk.Load();
            Assert.That(disk.LastLoadWasCorrupt, Is.False);
            Assert.That(loaded.epilogueSeen, Is.True);
            Assert.That(loaded.returnedToLoopOne, Is.True);
            Assert.That(loaded.lastSavedLoop, Is.EqualTo(1));
        }
    }
}
