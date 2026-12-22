using System.Collections;
using EndlessHallway.Interaction;
using EndlessHallway.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace EndlessHallway.Tests.PlayMode
{
    public class HotelEnvironmentSmokeTests
    {
        [UnitySetUp]
        public IEnumerator LoadHotelScene()
        {
            var op = SceneManager.LoadSceneAsync("Hotel_MarrowPoint", LoadSceneMode.Single);
            while (!op.isDone)
            {
                yield return null;
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator SceneHasUrpRenderingAndNoBrokenShaders()
        {
            Assert.That(GraphicsSettings.currentRenderPipeline, Is.Not.Null, "URP asset must be active.");

            var vol = Object.FindAnyObjectByType<Volume>();
            Assert.That(vol, Is.Not.Null, "Global URP Volume must exist.");
            Assert.That(vol.sharedProfile, Is.Not.Null, "Global URP Volume must have a VolumeProfile.");

            var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            Assert.That(renderers.Length, Is.GreaterThan(30), "Hotel environment must have rendered meshes.");

            int brokenCount = 0;
            foreach (var r in renderers)
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m != null && m.shader != null && m.shader.name.Contains("InternalErrorShader"))
                    {
                        brokenCount++;
                    }
                }
            }
            Assert.That(brokenCount, Is.EqualTo(0), "No renderer should use InternalErrorShader.");

            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            int shadowLights = 0;
            foreach (var l in lights)
            {
                if (l.shadows != LightShadows.None) shadowLights++;
            }
            Debug.Log($"[Milestone2Test] Renderers={renderers.Length}, Lights={lights.Length}, ShadowCasters={shadowLights}");
            Assert.That(shadowLights, Is.LessThanOrEqualTo(3), "Shadow-casting lights should stay within performance budget.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayerWalksCorridorEntersRoomsTestsElevatorAndClimbsAttic()
        {
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            Assert.That(player, Is.Not.Null, "FirstPersonController must be present.");

            var cc = player.GetComponent<CharacterController>();
            Assert.That(cc, Is.Not.Null, "CharacterController must be present.");
            Assert.That(player.transform.position.z, Is.LessThan(-10f), "Player should spawn in hotel entrance.");

            // 1. Test Elevator Interaction & Physical Cabin Entry/Exit
            var elevator = Object.FindAnyObjectByType<InteractableElevator>();
            Assert.That(elevator, Is.Not.Null, "InteractableElevator must exist.");
            Assert.That(elevator.IsOpen, Is.False);
            elevator.Interact();
            // The call brings the cabin down the shaft first, then the gate slides open.
            float waited = 0f;
            float limit = elevator.ArrivalSeconds + elevator.DoorPhaseSeconds + 2f;
            while (elevator.State != ElevatorState.Open && waited < limit)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            Assert.That(elevator.IsOpen, Is.True, "Elevator gate should open after the call.");
            Assert.That(elevator.State, Is.EqualTo(ElevatorState.Open));

            cc.enabled = false;
            player.transform.position = new Vector3(-4.8f, 0.1f, -1.0f);
            cc.enabled = true;
            for (int step = 0; step < 30; step++)
            {
                cc.Move(new Vector3(-0.08f, -0.05f, 0f));
                yield return null;
            }
            Assert.That(player.transform.position.x, Is.LessThan(-6.6f), "Player must physically enter opened elevator cabin.");
            for (int step = 0; step < 25; step++)
            {
                cc.Move(new Vector3(0.08f, -0.05f, 0f));
                yield return null;
            }
            Assert.That(player.transform.position.x, Is.GreaterThan(-5.4f), "Player must physically exit elevator cabin back into lobby.");

            // 2. Traverse 60m corridor with CharacterController.Move steps
            cc.enabled = false;
            player.transform.position = new Vector3(0f, 0.1f, 3f);
            cc.enabled = true;
            for (int step = 0; step < 116; step++)
            {
                cc.Move(new Vector3(0f, -0.05f, 0.5f));
                yield return null;
            }
            Assert.That(player.transform.position.z, Is.GreaterThanOrEqualTo(60f), "Player must traverse full 60m corridor.");
            Assert.That(player.transform.position.y, Is.InRange(-0.2f, 0.6f), "Player must stay grounded on corridor floor.");

            // 3. Test all 4 Room Doors (210, 212, 214, 216) and Room Floor Bounds
            var doors = Object.FindObjectsByType<InteractableDoor>(FindObjectsSortMode.None);
            Assert.That(doors.Length, Is.EqualTo(4), "All 4 hotel room doors must exist.");
            foreach (var d in doors)
            {
                Assert.That(d.IsOpen, Is.False);
                d.Interact();
                Assert.That(d.IsOpen, Is.True, $"Door {d.name} should open on Interact().");
            }
            yield return new WaitForSeconds(0.9f);

            string[] roomNames = { "Room_210", "Room_212", "Room_214", "Room_216" };
            foreach (string rName in roomNames)
            {
                GameObject rm = GameObject.Find(rName);
                Assert.That(rm, Is.Not.Null, $"{rName} must exist.");
                Assert.That(Physics.Raycast(rm.transform.position + Vector3.up, Vector3.down, out RaycastHit hit, 2.5f),
                    Is.True, $"{rName} must have walkable floor collider.");
                Assert.That(hit.collider.GetComponentInParent<FootstepSurface>(), Is.Not.Null, $"{rName} floor must have FootstepSurface.");
            }

            // Verify player can physically walk through open Room 210 doorway into Room 210
            cc.enabled = false;
            player.transform.position = new Vector3(1.2f, 0.1f, 17.0f);
            cc.enabled = true;
            for (int step = 0; step < 25; step++)
            {
                cc.Move(new Vector3(0.1f, -0.05f, 0f));
                yield return null;
            }
            Assert.That(player.transform.position.x, Is.GreaterThan(3.0f), "Player must walk freely into open Room 210.");

            // Verify interior world enclosure (up/left/right raycasts in Reception, Corridor End, Staircase, Attic hit walls/roofs)
            Assert.That(Physics.Raycast(new Vector3(0f, 1.5f, 61.5f), Vector3.up, 12f), Is.True, "Corridor-staircase ceiling transition must be enclosed.");
            Assert.That(Physics.Raycast(new Vector3(0f, 5.2f, 75.2f), Vector3.up, 12f), Is.True, "Attic roof must be enclosed.");
            Assert.That(Physics.Raycast(new Vector3(0f, 5.2f, 75.2f), Vector3.forward, 12f), Is.True, "Attic north gable wall must be enclosed.");
            Assert.That(Physics.Raycast(new Vector3(0f, 7.2f, 75.2f), Vector3.back, 12f), Is.True, "Attic south gable header must be enclosed.");

            // 4. Verify 16-Step Staircase and Walk Up to Attic
            GameObject stairs = GameObject.Find("Staircase_16Steps");
            Assert.That(stairs, Is.Not.Null, "Staircase_16Steps must exist.");
            for (int i = 1; i <= 16; i++)
            {
                Assert.That(stairs.transform.Find($"Step_{i:00}"), Is.Not.Null, $"Step_{i:00} missing.");
            }

            // Phase 6 seals the attic until Loop 8 is cleared. Unlock the earned access path
            // first so this smoke test keeps verifying the physical sixteen-step traversal.
            var finale = Object.FindFirstObjectByType<EndlessHallway.Finale.FinaleManager>();
            Assert.That(finale, Is.Not.Null, "FinaleManager must exist for the earned attic gate.");
            finale.UnlockAtticSequence();
            yield return null;

            cc.enabled = false;
            player.transform.position = new Vector3(0f, 0.15f, 61.5f);
            cc.enabled = true;
            for (int frame = 0; frame < 95; frame++)
            {
                // Climb +Z while letting CharacterController stepOffset handle each 0.225m step
                cc.Move(new Vector3(0f, -0.05f, 0.11f));
                yield return null;
            }
            Debug.Log($"[Milestone2Test] Player position after staircase climb: {player.transform.position}");
            Assert.That(player.transform.position.z, Is.GreaterThanOrEqualTo(69.5f), "Player should reach Attic Z entry.");
            Assert.That(player.transform.position.y, Is.GreaterThanOrEqualTo(3.45f), "Player should reach Attic floor elevation Y=3.6.");

            // 5. Inspect Attic & Reception story props
            var inspectables = Object.FindObjectsByType<InspectableProp>(FindObjectsSortMode.None);
            Assert.That(inspectables.Length, Is.GreaterThanOrEqualTo(2), "Incident Report and Attic Ledger inspectables must exist.");
            foreach (var insp in inspectables)
            {
                insp.Interact();
            }
        }
    }
}
