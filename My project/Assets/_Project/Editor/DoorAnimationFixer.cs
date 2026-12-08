using System.Collections.Generic;
using EndlessHallway.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace EndlessHallway.EditorTools
{
    /// <summary>
    /// Doors rotate (InteractableDoor hinge) and elevator doors slide (InteractableElevator), but the
    /// art meshes mounted under them were marked Batching Static / Contribute GI by the world upgrade.
    /// Static-batched meshes are frozen at play time, so the doors looked dead. This tool removes the
    /// static flags from everything that has to move and switches it to light-probe lighting.
    /// </summary>
    public static class DoorAnimationFixer
    {
        private const StaticEditorFlags MovingObjectBlockers =
            StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic;

        [MenuItem("Tools/The Endless Hallway/Fix Door Animations")]
        public static void FixDoorsMenu()
        {
            int changed = FixMovingObjects(out List<string> roots);
            EditorSceneManager.MarkAllScenesDirty();
            string list = roots.Count > 0 ? "\n- " + string.Join("\n- ", roots) : string.Empty;
            Debug.Log($"[DoorFix] Cleared static flags on {changed} objects under {roots.Count} moving door roots.{list}");
            EditorUtility.DisplayDialog("Fix Door Animations",
                $"Fixed {changed} objects across {roots.Count} doors.\n\nSave the scene (Ctrl+S), then press Play and try the doors.",
                "OK");
        }

        /// <summary>Returns every transform whose children must stay dynamic (door hinges, elevator doors, attic door).</summary>
        public static List<Transform> CollectMovingRoots()
        {
            var roots = new List<Transform>();

            foreach (InteractableDoor door in Object.FindObjectsByType<InteractableDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(door);
                var hinge = so.FindProperty("hingePivot").objectReferenceValue as Transform;
                roots.Add(hinge != null ? hinge : door.transform);
            }

            foreach (InteractableElevator elevator in Object.FindObjectsByType<InteractableElevator>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(elevator);
                foreach (string field in new[] { "leftDoor", "rightDoor" })
                {
                    if (so.FindProperty(field)?.objectReferenceValue is Transform t) roots.Add(t);
                }
            }

            GameObject attic = GameObject.Find("AtticDoor_Pivot");
            if (attic != null) roots.Add(attic.transform);

            return roots;
        }

        public static bool IsUnderMovingRoot(Transform t, List<Transform> roots)
        {
            foreach (Transform root in roots)
            {
                if (root != null && t.IsChildOf(root)) return true;
            }
            return false;
        }

        public static int FixMovingObjects(out List<string> rootNames)
        {
            List<Transform> roots = CollectMovingRoots();
            rootNames = new List<string>();
            int changed = 0;

            foreach (Transform root in roots)
            {
                if (root == null) continue;
                rootNames.Add(root.parent != null ? root.parent.name + "/" + root.name : root.name);

                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    GameObject go = t.gameObject;
                    StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(go);
                    if ((flags & MovingObjectBlockers) != 0)
                    {
                        Undo.RecordObject(go, "Fix Door Animations");
                        GameObjectUtility.SetStaticEditorFlags(go, flags & ~MovingObjectBlockers);
                        changed++;
                    }

                    // A moving mesh cannot use baked lightmaps; light it from probes instead.
                    if (t.TryGetComponent(out MeshRenderer mr) && mr.receiveGI != ReceiveGI.LightProbes)
                    {
                        Undo.RecordObject(mr, "Fix Door Animations");
                        mr.receiveGI = ReceiveGI.LightProbes;
                        mr.lightProbeUsage = LightProbeUsage.BlendProbes;
                    }
                }
            }

            return changed;
        }
    }
}
