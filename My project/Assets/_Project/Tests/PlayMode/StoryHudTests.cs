using System.Collections;
using System.Collections.Generic;
using System.IO;
using EndlessHallway.Anomalies;
using EndlessHallway.Cinematics;
using EndlessHallway.Finale;
using EndlessHallway.Progression;
using EndlessHallway.Settings;
using EndlessHallway.Story;
using EndlessHallway.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessHallway.Tests.PlayMode
{
    /// <summary>Chapter title cards, the objective line and subtitles.</summary>
    public class StoryHudTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";
        private string _settingsPath;

        private static IEnumerator LoadHotelScene()
        {
            Time.timeScale = 1f;
            AsyncOperation load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;
        }

        [SetUp]
        public void SetUp()
        {
            _settingsPath = Path.Combine(Application.temporaryCachePath, "story_hud_settings_tests.json");
            if (File.Exists(_settingsPath)) File.Delete(_settingsPath);
            SettingsManager.SettingsPathOverride = _settingsPath;
            SettingsManager.Instance.Reload();
        }

        [TearDown]
        public void TearDown()
        {
            GameSession.Instance?.DeleteSave();
            SettingsManager.Instance.ResetToDefaults(false);
            if (File.Exists(_settingsPath)) File.Delete(_settingsPath);
            SettingsManager.SettingsPathOverride = null;
            SettingsManager.Instance.Reload();
        }

        [Test]
        public void H01_CatalogCoversEveryLoopAndTheAttic()
        {
            ChapterCatalog catalog = ChapterCatalog.Load();
            Assert.AreEqual("Chapters", catalog.name, "The editable asset in Resources/Story must be used.");
            var titles = new HashSet<string>();
            for (int loop = 1; loop <= LoopManager.MaxLoops; loop++)
            {
                ChapterInfo chapter = catalog.GetChapter(loop);
                Assert.AreEqual(loop, chapter.loop);
                Assert.IsNotEmpty(chapter.numeral);
                Assert.IsNotEmpty(chapter.title);
                Assert.IsNotEmpty(chapter.objective);
                Assert.IsNotEmpty(chapter.arrivalLine);
                Assert.IsTrue(titles.Add(chapter.title), $"Duplicate chapter title {chapter.title}.");
            }

            Assert.IsNotEmpty(catalog.attic.title);
            Assert.IsNotEmpty(catalog.GetFinaleObjective(FinaleStage.AtticEntered));
            Assert.IsNotEmpty(catalog.GetFinaleObjective(FinaleStage.EndingChoice));
        }

        [UnityTest]
        public IEnumerator H02_NewGameShowsChapterOneCardObjectiveAndArrivalLine()
        {
            yield return LoadHotelScene();
            StoryHud hud = StoryHud.Instance;
            Assert.IsNotNull(hud, "StoryHud must be installed in the hotel scene.");
            Assert.AreEqual(1, Object.FindObjectsByType<StoryHud>(FindObjectsSortMode.None).Length);

            LoopManager loop = Object.FindFirstObjectByType<LoopManager>();
            ChapterInfo one = ChapterCatalog.Load().GetChapter(1);
            loop.StartNewGame(true);

            Assert.IsTrue(hud.IsCardShowing);
            Assert.AreEqual("CHAPTER I", hud.CurrentChapterEyebrow);
            Assert.AreEqual(one.title, hud.CurrentChapterTitle);
            Assert.AreEqual(one.objective, hud.CurrentObjective);

            yield return new WaitForSeconds(1.0f);
            Assert.Greater(hud.CardAlpha, 0.9f, "The card is fully visible during its hold.");
            Assert.IsFalse(hud.IsSubtitleShowing, "The arrival line waits for the title to land.");

            yield return new WaitForSeconds(0.8f);
            Assert.IsTrue(hud.IsSubtitleShowing);
            Assert.AreEqual(one.arrivalLine, hud.CurrentSubtitle);
            StringAssert.Contains(ChapterCatalog.DanielSpeaker, hud.SubtitleLabel.text);

            yield return new WaitForSeconds(3.6f);
            Assert.IsFalse(hud.IsCardShowing, "The card fades away by itself.");
            Assert.AreEqual(0f, hud.CardAlpha, 0.001f);
            Assert.AreEqual(one.objective, hud.CurrentObjective, "The objective stays after the card.");
        }

        [UnityTest]
        public IEnumerator H03_EachLoopHasItsChapterAndAFailureRepeatsChapterOne()
        {
            yield return LoadHotelScene();
            StoryHud hud = StoryHud.Instance;
            LoopManager loop = Object.FindFirstObjectByType<LoopManager>();
            loop.StartNewGame(true);

            loop.BeginLoop(3, true, null, false);
            Assert.AreEqual(ChapterCatalog.Load().GetChapter(3).title, hud.CurrentChapterTitle);
            Assert.AreEqual("CHAPTER III", hud.CurrentChapterEyebrow);

            Assert.IsFalse(loop.SubmitDecision(LoopDecision.GoBack, false));
            Assert.AreEqual(1, loop.CurrentLoop);
            Assert.AreEqual(ChapterCatalog.Load().GetChapter(1).title, hud.CurrentChapterTitle);
            StringAssert.Contains("AGAIN", hud.CurrentChapterEyebrow, "Back at Loop 1 after a mistake, the card says so.");
        }

        [UnityTest]
        public IEnumerator H04_NoCardBehindTheTitleScreen()
        {
            yield return LoadHotelScene();
            StoryHud hud = StoryHud.Instance;
            MainMenuController menu = Object.FindFirstObjectByType<MainMenuController>();
            LoopManager loop = Object.FindFirstObjectByType<LoopManager>();
            menu.OpenMenu();
            yield return null;

            loop.BeginLoop(2, true, null, false);
            yield return null;
            Assert.IsFalse(hud.IsCardShowing, "Loops started behind the menu show no card.");
            Assert.AreEqual(0f, hud.Canvas.GetComponent<CanvasGroup>().alpha, "The story HUD is hidden on the title screen.");
            Assert.AreEqual(ChapterCatalog.Load().GetChapter(2).objective, hud.CurrentObjective, "The objective is still kept current.");

            menu.ContinueOrEnterLobby();
            yield return null;
            Assert.IsTrue(hud.IsCardShowing, "Entering the lobby shows the chapter card.");
            Assert.AreEqual(1f, hud.Canvas.GetComponent<CanvasGroup>().alpha);
        }

        [UnityTest]
        public IEnumerator H05_SubtitleSettingHidesSpeechButNotNarration()
        {
            yield return LoadHotelScene();
            StoryHud hud = StoryHud.Instance;

            Assert.IsTrue(hud.ShowLine("IMOGEN", "Daniel... uthao na.", 2f, SubtitleKind.Speech));
            Assert.AreEqual("Daniel... uthao na.", hud.CurrentSubtitle);
            hud.ClearLine();

            GameSettings settings = SettingsManager.Instance.Current;
            settings.subtitles = false;
            SettingsManager.Instance.Apply(settings, false);

            Assert.IsFalse(hud.ShowLine("IMOGEN", "Daniel... uthao na.", 2f, SubtitleKind.Speech), "Speech is hidden with subtitles off.");
            Assert.IsNull(hud.CurrentSubtitle);
            Assert.IsTrue(hud.ShowLine(ChapterCatalog.DanielSpeaker, "Fifty years.", 2f, SubtitleKind.Narration), "Narration is the story and always shows.");

            yield return new WaitForSeconds(2.3f);
            Assert.IsFalse(hud.IsSubtitleShowing, "Lines clear themselves.");
        }

        [UnityTest]
        public IEnumerator H06_AtticAndFinaleStagesDriveTheObjective()
        {
            yield return LoadHotelScene();
            StoryHud hud = StoryHud.Instance;
            LoopManager loop = Object.FindFirstObjectByType<LoopManager>();
            FinaleManager finale = Object.FindFirstObjectByType<FinaleManager>();
            ChapterCatalog catalog = ChapterCatalog.Load();

            loop.RestoreProgress(new LoopProgressSnapshot { Loop = 8, TotalCorrectDecisions = 8, AtticReady = true });
            yield return null;

            Assert.AreEqual(catalog.attic.title, hud.CurrentChapterTitle);
            Assert.AreEqual("CHAPTER IX", hud.CurrentChapterEyebrow);
            Assert.GreaterOrEqual((int)finale.CurrentStage, (int)FinaleStage.AtticUnlocked);
            Assert.AreEqual(catalog.GetFinaleObjective(finale.CurrentStage) ?? catalog.attic.objective, hud.CurrentObjective);

            loop.StartNewGame(true);
            Assert.AreEqual(catalog.GetChapter(1).objective, hud.CurrentObjective, "A new game resets the objective to Chapter I.");
        }
    }
}
