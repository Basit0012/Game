using System.Collections;
using System.IO;
using EndlessHallway.Audio;
using EndlessHallway.Cinematics;
using EndlessHallway.Player;
using EndlessHallway.Settings;
using EndlessHallway.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EndlessHallway.Tests.PlayMode
{
    /// <summary>
    /// Settings milestone: AudioMixer buses, persisted preferences, look options, and the uGUI
    /// pause and settings screens reachable from both the pause menu and the main menu.
    /// </summary>
    public class SettingsMenuTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";
        private string _path;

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
            _path = Path.Combine(Application.temporaryCachePath, "settings_menu_tests.json");
            if (File.Exists(_path)) File.Delete(_path);
            SettingsManager.SettingsPathOverride = _path;
            SettingsManager.Instance.Reload();
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            if (SettingsMenuView.IsAnyOpen)
            {
                Object.FindFirstObjectByType<SettingsMenuView>()?.Close();
            }

            SettingsManager.Instance.ResetToDefaults(false);
            if (File.Exists(_path)) File.Delete(_path);
            SettingsManager.SettingsPathOverride = null;
            SettingsManager.Instance.Reload();
        }

        [UnityTest]
        public IEnumerator T01_MixerBusesAndVolumesApply()
        {
            yield return LoadHotelScene();
            SettingsManager settings = SettingsManager.Instance;
            Assert.IsNotNull(settings.Mixer, "The AudioMixer must load from Resources.");
            Assert.IsNotNull(settings.AmbienceGroup);
            Assert.IsNotNull(settings.EffectsGroup);
            Assert.IsNotNull(settings.VoiceGroup);

            GameSettings s = settings.Current;
            s.masterVolume = 0.5f;
            s.ambienceVolume = 0.25f;
            s.effectsVolume = 0f;
            settings.Apply(s);

            Assert.AreEqual(0.5f, AudioListener.volume, 0.001f);
            Assert.IsTrue(settings.Mixer.GetFloat(SettingsManager.AmbienceVolumeParam, out float ambienceDb));
            Assert.AreEqual(SettingsManager.LinearToDecibels(0.25f), ambienceDb, 0.05f);
            Assert.IsTrue(settings.Mixer.GetFloat(SettingsManager.EffectsVolumeParam, out float effectsDb));
            Assert.AreEqual(-80f, effectsDb, 0.05f, "Zero volume must be silent, not -inf.");
        }

        [UnityTest]
        public IEnumerator T02_SettingsPersistAndDamagedFileFallsBackToDefaults()
        {
            yield return LoadHotelScene();
            SettingsManager settings = SettingsManager.Instance;
            GameSettings s = settings.Current;
            s.masterVolume = 0.33f;
            s.mouseSensitivity = 1.75f;
            s.invertY = true;
            s.subtitles = false;
            settings.Apply(s);
            Assert.IsTrue(File.Exists(_path));

            settings.ResetToDefaults(false);
            settings.Reload();
            Assert.AreEqual(0.33f, settings.Current.masterVolume, 0.001f);
            Assert.AreEqual(1.75f, settings.Current.mouseSensitivity, 0.001f);
            Assert.IsTrue(settings.Current.invertY);
            Assert.IsFalse(settings.SubtitlesEnabled);

            File.WriteAllText(_path, "{ broken");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("unreadable"));
            settings.Reload();
            Assert.AreEqual(new GameSettings().masterVolume, settings.Current.masterVolume, 0.001f);

            File.WriteAllText(_path, "{\"version\":1,\"masterVolume\":7,\"mouseSensitivity\":-3}");
            settings.Reload();
            Assert.AreEqual(1f, settings.Current.masterVolume, 0.001f, "Volumes are clamped to 0..1.");
            Assert.AreEqual(GameSettings.MinSensitivity, settings.Current.mouseSensitivity, 0.001f);
        }

        [UnityTest]
        public IEnumerator T03_LookPreferencesReachThePlayer()
        {
            yield return LoadHotelScene();
            FirstPersonController player = Object.FindFirstObjectByType<FirstPersonController>();
            float authored = player.LookSensitivity;

            GameSettings s = SettingsManager.Instance.Current;
            s.mouseSensitivity = 2f;
            s.invertY = true;
            s.headBob = false;
            SettingsManager.Instance.Apply(s, false);

            Assert.AreEqual(2f, player.LookSensitivityScale, 0.001f);
            Assert.IsTrue(player.InvertLookY);
            Assert.IsFalse(player.HeadBobEnabled);
            Assert.AreEqual(authored, player.LookSensitivity, 0.0001f, "The authored sensitivity is left alone.");

            yield return LoadHotelScene();
            player = Object.FindFirstObjectByType<FirstPersonController>();
            Assert.AreEqual(2f, player.LookSensitivityScale, 0.001f, "Preferences re-apply after a scene load.");
        }

        [UnityTest]
        public IEnumerator T04_SourcesAreRoutedToBuses()
        {
            yield return LoadHotelScene();
            yield return null;
            var extra = new GameObject("StoryLullabyTest").AddComponent<AudioSource>();
            var cue = new GameObject("DoorCreakTest").AddComponent<AudioSource>();
            SettingsManager.Instance.RouteAudioSources();

            Assert.AreEqual(SettingsManager.Instance.AmbienceGroup, extra.outputAudioMixerGroup);
            Assert.AreEqual(SettingsManager.Instance.EffectsGroup, cue.outputAudioMixerGroup);

            AudioManager audio = Object.FindFirstObjectByType<AudioManager>();
            Transform hum = audio.transform.Find("VentilationHumChannel");
            if (hum != null)
            {
                // Beds go to AmbienceBed (a child of Ambience, so the Ambience slider still governs them).
                var bedGroup = hum.GetComponent<AudioSource>().outputAudioMixerGroup;
                Assert.IsTrue(bedGroup == SettingsManager.Instance.AmbienceGroup || bedGroup.name == SettingsManager.AmbienceBedGroupName,
                    "The hum must play through the ambience bus.");
            }

            AudioSource[] all = Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
            foreach (AudioSource source in all)
            {
                Assert.IsNotNull(source.outputAudioMixerGroup, $"{source.name} must be routed to a bus.");
            }

            Object.Destroy(extra.gameObject);
            Object.Destroy(cue.gameObject);
        }

        [UnityTest]
        public IEnumerator T05_PauseMenuIsUguiAndOpensSettings()
        {
            yield return LoadHotelScene();
            PauseMenuController pause = Object.FindFirstObjectByType<PauseMenuController>();

            pause.Pause();
            yield return null;
            Assert.IsTrue(pause.IsPanelVisible);
            Assert.AreEqual(PauseMenuController.CanvasSortingOrder, pause.MenuCanvas.sortingOrder);
            Assert.AreEqual("RESUME", pause.ResumeButton.GetComponentInChildren<Text>().text);
            Assert.IsNotNull(pause.RestartCheckpointButton);
            Assert.IsNotNull(pause.MainMenuButton);
            Assert.IsNotNull(pause.QuitButton);

            pause.SettingsButton.onClick.Invoke();
            yield return null;
            SettingsMenuView view = Object.FindFirstObjectByType<SettingsMenuView>();
            Assert.IsNotNull(view);
            Assert.IsTrue(view.IsOpen);
            Assert.IsFalse(pause.IsPanelVisible, "The pause card hides behind the settings screen.");
            Assert.IsTrue(pause.IsPaused);

            view.BackButton.onClick.Invoke();
            yield return null;
            Assert.IsFalse(view.IsOpen);
            Assert.IsTrue(pause.IsPanelVisible);

            pause.ResumeButton.onClick.Invoke();
            yield return null;
            Assert.IsFalse(pause.IsPaused);
            Assert.IsFalse(pause.MenuCanvas.gameObject.activeSelf);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator T06_SettingsControlsEditAndResetValues()
        {
            yield return LoadHotelScene();
            SettingsMenuView view = SettingsMenuView.GetOrCreate();
            view.Open();
            yield return null;

            view.MasterSlider.value = 0.4f;
            Assert.AreEqual(0.4f, SettingsManager.Instance.Current.masterVolume, 0.001f, "Sliders preview live.");
            Assert.AreEqual(0.4f, AudioListener.volume, 0.001f);

            bool invertBefore = SettingsManager.Instance.Current.invertY;
            view.InvertYButton.onClick.Invoke();
            Assert.AreNotEqual(invertBefore, SettingsManager.Instance.Current.invertY);
            Assert.AreEqual(SettingsManager.Instance.Current.invertY ? "ON" : "OFF", view.InvertYButton.GetComponentInChildren<Text>().text);
            Assert.IsFalse(File.Exists(_path), "Nothing is written until the screen closes.");

            view.ResetButton.onClick.Invoke();
            Assert.AreEqual(new GameSettings().masterVolume, view.MasterSlider.value, 0.001f);

            view.SensitivitySlider.value = 2.5f;
            view.Close();
            Assert.IsTrue(File.Exists(_path), "Closing saves.");
            SettingsManager.Instance.Reload();
            Assert.AreEqual(2.5f, SettingsManager.Instance.Current.mouseSensitivity, 0.001f);
        }

        [UnityTest]
        public IEnumerator T07_MainMenuSettingsButtonOpensAndReturns()
        {
            yield return LoadHotelScene();
            MainMenuController menu = Object.FindFirstObjectByType<MainMenuController>();
            menu.OpenMenu();
            yield return null;

            Assert.IsNotNull(menu.SettingsButton, "The main menu needs a SETTINGS button.");
            Assert.AreEqual("SETTINGS", menu.SettingsButton.GetComponentInChildren<Text>().text);

            menu.SettingsButton.onClick.Invoke();
            yield return null;
            SettingsMenuView view = Object.FindFirstObjectByType<SettingsMenuView>();
            Assert.IsTrue(view.IsOpen);
            Assert.IsFalse(menu.MenuPanel.gameObject.activeSelf);
            Assert.IsTrue(menu.IsOpen, "The title screen stays open underneath.");

            view.Close();
            yield return null;
            Assert.IsTrue(menu.MenuPanel.gameObject.activeSelf);
        }
    }
}
