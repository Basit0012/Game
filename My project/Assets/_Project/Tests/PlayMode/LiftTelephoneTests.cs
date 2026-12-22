using System.Collections;
using System.Reflection;
using EndlessHallway.Cinematics;
using EndlessHallway.Interaction;
using EndlessHallway.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessHallway.Tests.PlayMode
{
    public class LiftTelephoneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            AsyncOperation load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            while (!load.isDone) yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator L01_TelephoneInTheLiftPlaysTheVoiceOnEveryPress()
        {
            LiftTelephone phone = Object.FindFirstObjectByType<LiftTelephone>();
            Assert.IsNotNull(phone, "The lift's emergency telephone must carry a LiftTelephone.");
            Assert.IsNotNull(phone.GetComponent<Collider>(), "The telephone needs a collider to be aimed at.");
            Assert.IsNotNull(phone.VoiceClip, "The telephone voice clip must be assigned.");
            Assert.IsTrue(phone is IClickInteractable, "The telephone must answer a mouse click.");

            phone.Interact();
            yield return null;
            Assert.IsTrue(phone.IsPlaying, "Pressing the telephone must play the voice.");
            Assert.AreEqual("Voice", phone.Source.outputAudioMixerGroup.name, "The call plays on the Voice bus.");

            yield return new WaitForSeconds(0.5f);
            phone.Interact();
            yield return null;
            Assert.IsTrue(phone.IsPlaying);
            Assert.Less(phone.Source.time, 0.3f, "Each press restarts the call from the beginning.");
            Assert.AreEqual(2, phone.TimesAnswered);
            phone.Source.Stop();
        }

        [UnityTest]
        public IEnumerator L02_PlayerCanFocusTheTelephoneFromInsideTheCabin()
        {
            MainMenuController menu = Object.FindFirstObjectByType<MainMenuController>();
            CinematicIntroDirector intro = Object.FindFirstObjectByType<CinematicIntroDirector>();
            menu.StartNewGame();
            yield return null;
            intro.Skip();
            yield return null;

            LiftTelephone phone = Object.FindFirstObjectByType<LiftTelephone>();
            FirstPersonController player = Object.FindFirstObjectByType<FirstPersonController>();
            PlayerInteraction interaction = Object.FindFirstObjectByType<PlayerInteraction>();
            Vector3 target = phone.GetComponent<Collider>().bounds.center;
            Vector3 stand = new Vector3(target.x + 1.2f, player.transform.position.y, target.z + 0.25f);
            Vector3 flat = target - stand; flat.y = 0f;
            player.TeleportTo(stand, Quaternion.LookRotation(flat), true);
            yield return null;

            Camera cam = Camera.main;
            cam.transform.rotation = Quaternion.LookRotation(target - cam.transform.position);
            BindingFlags bf = BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(PlayerInteraction).GetMethod("UpdateFocusTarget", bf).Invoke(interaction, null);
            object focus = typeof(PlayerInteraction).GetField("_currentTarget", bf).GetValue(interaction);
            Assert.AreSame(phone, focus, "Looking down at the telephone must focus it, not the player's own capsule.");
        }
    }
}
