using System.Collections;
using EndlessHallway.Anomalies;
using EndlessHallway.Interaction;
using EndlessHallway.Player;
using EndlessHallway.Progression;
using EndlessHallway.Story;
using EndlessHallway.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessHallway.Tests.PlayMode
{
    /// <summary>Imogen's case notebook: one saved page per loop, readable again from NOTES.</summary>
    public class CaseNotebookTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";

        private static IEnumerator LoadHotelScene()
        {
            Time.timeScale = 1f;
            AsyncOperation load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;
        }

        private static IEnumerator FreshRun()
        {
            yield return LoadHotelScene();
            GameSession.Instance.DeleteSave();
            Object.FindFirstObjectByType<LoopManager>().StartNewGame(true);
            yield return null;
        }

        private static IEnumerator ReadNotebook(CaseNotebook notebook)
        {
            yield return null;
            yield return null;
            notebook.Interact();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            NotebookView view = Object.FindFirstObjectByType<NotebookView>();
            if (view != null && view.IsOpen) view.Close();
            Time.timeScale = 1f;
            GameSession.Instance?.DeleteSave();
        }

        [Test]
        public void N01_EveryLoopHasADatedPage()
        {
            ChapterCatalog catalog = ChapterCatalog.Load();
            for (int loop = 1; loop <= LoopManager.MaxLoops; loop++)
            {
                ChapterInfo chapter = catalog.GetChapter(loop);
                Assert.IsTrue(chapter.HasNotebookPage, $"Loop {loop} needs a notebook page.");
                StringAssert.Contains("1974", chapter.notebookDate);
                Assert.AreEqual("notebook_page_" + loop, chapter.NotebookFlag);
            }
        }

        [UnityTest]
        public IEnumerator N02_TheDeskNotebookIsInTheLobbyAndDoesNotBlockTheIncidentReport()
        {
            yield return FreshRun();
            CaseNotebook[] notebooks = Object.FindObjectsByType<CaseNotebook>(FindObjectsSortMode.None);
            Assert.AreEqual(1, notebooks.Length, "Exactly one active notebook during gameplay.");
            CaseNotebook notebook = notebooks[0];
            Assert.Less(notebook.transform.position.z, 0f, "The notebook is on the lobby reception desk.");
            Collider collider = notebook.GetComponent<Collider>();
            Assert.IsNotNull(collider);
            Assert.AreEqual(CaseNotebook.NewPagePrompt, notebook.PromptText);

            Vector3 eye = new Vector3(3.9f, 1.55f, -9.75f);
            Assert.IsTrue(Physics.Raycast(eye, collider.bounds.center - eye, out RaycastHit hitNotebook, 3f));
            Assert.IsNotNull(hitNotebook.collider.GetComponentInParent<CaseNotebook>(), "Aiming at the notebook targets it.");

            InspectableProp report = null;
            foreach (InspectableProp prop in Object.FindObjectsByType<InspectableProp>(FindObjectsSortMode.None))
            {
                if (prop.name == "IncidentReport_Claim4471M") report = prop;
            }

            Assert.IsNotNull(report);
            Vector3 reportCenter = report.GetComponent<Collider>().bounds.center;
            Assert.IsTrue(Physics.Raycast(eye, reportCenter - eye, out RaycastHit hitReport, 3f));
            Assert.AreEqual(report, hitReport.collider.GetComponentInParent<InspectableProp>(), "The notebook must not block the Incident Report.");
        }

        [UnityTest]
        public IEnumerator N03_ReadingOpensThisLoopsPageFreezesTheWorldAndSaves()
        {
            yield return FreshRun();
            LoopManager loop = Object.FindFirstObjectByType<LoopManager>();
            CaseNotebook notebook = Object.FindFirstObjectByType<CaseNotebook>();
            FirstPersonController player = Object.FindFirstObjectByType<FirstPersonController>();
            loop.BeginLoop(3, true, null, false);

            yield return ReadNotebook(notebook);
            NotebookView view = Object.FindFirstObjectByType<NotebookView>();
            ChapterInfo three = ChapterCatalog.Load().GetChapter(3);
            Assert.IsTrue(view.IsOpen);
            Assert.AreEqual(three.notebookDate, view.CurrentDate);
            Assert.AreEqual(three.notebookEntry, view.CurrentBody);
            Assert.AreEqual(0f, Time.timeScale, "The world waits while you read.");
            Assert.IsTrue(player.MovementLocked);
            Assert.IsTrue(GameSession.Instance.Saves.Load().HasFlag(three.NotebookFlag), "The page is saved the moment it is read.");

            view.CloseButton.onClick.Invoke();
            yield return null;
            Assert.IsFalse(view.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(player.MovementLocked);
            Assert.AreEqual(CaseNotebook.ReadPrompt, notebook.PromptText, "No new page once this loop's page is read.");
        }

        [UnityTest]
        public IEnumerator N04_PauseNotesListsFoundPagesInOrder()
        {
            yield return FreshRun();
            LoopManager loop = Object.FindFirstObjectByType<LoopManager>();
            CaseNotebook notebook = Object.FindFirstObjectByType<CaseNotebook>();
            PauseMenuController pause = Object.FindFirstObjectByType<PauseMenuController>();

            yield return ReadNotebook(notebook);
            Object.FindFirstObjectByType<NotebookView>().Close();
            loop.BeginLoop(4, true, null, false);
            yield return ReadNotebook(notebook);
            NotebookView view = Object.FindFirstObjectByType<NotebookView>();
            Assert.AreEqual(2, view.PageCount, "In-world reading shows earlier pages too.");
            view.Close();
            yield return null;

            pause.Pause();
            yield return null;
            pause.NotesButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(view.IsOpen);
            Assert.IsFalse(pause.IsPanelVisible);
            Assert.AreEqual(2, view.PageCount);
            Assert.AreEqual(1, view.PageIndex, "Notes open on the newest page.");
            Assert.AreEqual(ChapterCatalog.Load().GetChapter(4).notebookDate, view.CurrentDate);

            view.PreviousButton.onClick.Invoke();
            Assert.AreEqual(ChapterCatalog.Load().GetChapter(1).notebookDate, view.CurrentDate);
            Assert.IsFalse(view.PreviousButton.interactable);

            view.Close();
            yield return null;
            Assert.IsTrue(pause.IsPaused, "Closing notes returns to the pause menu.");
            Assert.IsTrue(pause.IsPanelVisible);
            Assert.AreEqual(0f, Time.timeScale, "Notes opened from pause leave the pause in charge of time.");
            pause.Resume();
        }

        [UnityTest]
        public IEnumerator N05_FoundPagesSurviveContinueAndNewGameClearsThem()
        {
            yield return FreshRun();
            LoopManager loop = Object.FindFirstObjectByType<LoopManager>();
            loop.BeginLoop(2, true, null, false);
            yield return ReadNotebook(Object.FindFirstObjectByType<CaseNotebook>());
            Object.FindFirstObjectByType<NotebookView>().Close();

            yield return LoadHotelScene();
            Assert.IsTrue(GameSession.Instance.Continue());
            yield return null;
            Assert.IsTrue(GameSession.Instance.HasStoryFlag(ChapterCatalog.NotebookFlagFor(2)));
            Assert.AreEqual(1, CaseNotebook.GetReadPages().Count);

            Object.FindFirstObjectByType<LoopManager>().StartNewGame(true);
            Assert.AreEqual(0, CaseNotebook.GetReadPages().Count, "A new run starts with an unread notebook.");
            Assert.IsFalse(GameSession.Instance.Saves.Load().HasFlag(ChapterCatalog.NotebookFlagFor(2)));
        }

        [UnityTest]
        public IEnumerator N06_NotesWithNothingFoundSaysWhereToLook()
        {
            yield return FreshRun();
            PauseMenuController pause = Object.FindFirstObjectByType<PauseMenuController>();
            pause.Pause();
            yield return null;
            pause.OpenNotes();
            NotebookView view = Object.FindFirstObjectByType<NotebookView>();
            Assert.AreEqual(0, view.PageCount);
            Assert.AreEqual(NotebookView.EmptyText, view.CurrentBody);
            view.Close();
            pause.Resume();
        }
    }
}
