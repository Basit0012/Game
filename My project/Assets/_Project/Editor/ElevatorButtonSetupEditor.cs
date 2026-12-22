using EndlessHallway.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EndlessHallway.EditorTools
{
    /// <summary>
    /// Wires the elevator's existing panels to the single InteractableElevator controller:
    /// the second lobby call box becomes an exterior call button, and both cabin panels become
    /// interior ride buttons. Colliders are fitted to the panel meshes only. Safe to run twice.
    /// </summary>
    public static class ElevatorButtonSetupEditor
    {
        private const string ElevatorRoot = "--- ELEVATOR ---/VintageSovietElevator";
        private const string PortalRoot = ElevatorRoot + "/__ElevUpgrade_Portal/Elev_PortalAndCabin";
        private const string HumClipPath = "Assets/_Project/Art/DownloadedAssets/08_Audio/Ambience/Kenney_SciFi_Sounds/Audio/engineCircular_002.ogg";

        private const string ShaftTexturePath = "Assets/_Project/Art/DownloadedAssets/07_Textures/PBR/dirty_concrete/dirty_concrete_diff_2k.png";

        [MenuItem("Endless Hallway/Setup Elevator Buttons")]
        public static void Setup()
        {
            GameObject root = GameObject.Find(ElevatorRoot);
            if (root == null)
            {
                Debug.LogError("[ElevatorSetup] VintageSovietElevator not found in the open scene.");
                return;
            }

            InteractableElevator controller = root.GetComponentInChildren<InteractableElevator>(true);
            if (controller == null)
            {
                Debug.LogError("[ElevatorSetup] InteractableElevator controller not found.");
                return;
            }

            int wired = 0;
            wired += Wire(GameObject.Find(PortalRoot + "/CallBoxBezel"), controller, ElevatorButton.ButtonKind.ExteriorCall, true);
            wired += Wire(GameObject.Find(ElevatorRoot + "/CabinControlPanel"), controller, ElevatorButton.ButtonKind.InteriorRide, false);
            wired += Wire(GameObject.Find(PortalRoot + "/CabinControlHousing"), controller, ElevatorButton.ButtonKind.InteriorRide, true);

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(HumClipPath);
            var so = new SerializedObject(controller);
            SerializedProperty hum = so.FindProperty("travelHumClip");
            if (hum != null && hum.objectReferenceValue == null && clip != null)
            {
                hum.objectReferenceValue = clip;
                so.ApplyModifiedProperties();
            }

            ElevatorMotionEffects fx = root.GetComponent<ElevatorMotionEffects>();
            if (fx == null)
            {
                fx = Undo.AddComponent<ElevatorMotionEffects>(root);
            }
            var fxSo = new SerializedObject(fx);
            fxSo.FindProperty("elevator").objectReferenceValue = controller;
            fxSo.FindProperty("elevatorRoot").objectReferenceValue = root.transform;
            SerializedProperty tex = fxSo.FindProperty("shaftTexture");
            if (tex.objectReferenceValue == null)
            {
                tex.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(ShaftTexturePath);
            }
            fxSo.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(root.scene);
            Debug.Log($"[ElevatorSetup] Wired {wired} elevator panel(s) to {controller.name}.");
        }

        private static int Wire(GameObject panel, InteractableElevator controller, ElevatorButton.ButtonKind kind, bool fitCollider)
        {
            if (panel == null)
            {
                Debug.LogWarning($"[ElevatorSetup] Panel for {kind} not found; skipped.");
                return 0;
            }

            if (fitCollider)
            {
                BoxCollider box = panel.GetComponent<BoxCollider>();
                if (box == null)
                {
                    box = Undo.AddComponent<BoxCollider>(panel);
                }
                MeshFilter mf = panel.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    Bounds b = mf.sharedMesh.bounds;
                    box.center = b.center;
                    box.size = b.size;
                }
                box.isTrigger = false;
            }

            ElevatorButton button = panel.GetComponent<ElevatorButton>();
            if (button == null)
            {
                button = Undo.AddComponent<ElevatorButton>(panel);
            }
            Undo.RecordObject(button, "Configure elevator button");
            button.Configure(controller, kind);
            EditorUtility.SetDirty(button);
            return 1;
        }
    }
}
