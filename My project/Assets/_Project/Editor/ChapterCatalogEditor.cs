using EndlessHallway.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EndlessHallway.EditorTools
{
    /// <summary>Writes the built-in chapter text to Resources/Story/Chapters.asset for editing.</summary>
    public static class ChapterCatalogEditor
    {
        private const string AssetPath = "Assets/_Project/Resources/" + ChapterCatalog.ResourcePath + ".asset";

        public const string NotebookObjectName = "__EvidUpgrade_Binder";

        /// <summary>
        /// Turns the open binder notebook already on the reception desk into Imogen's case
        /// notebook: adds CaseNotebook and a slightly generous box collider so it is easy to aim at.
        /// </summary>
        [MenuItem("Endless Hallway/Setup Case Notebook")]
        public static void SetupCaseNotebook()
        {
            CreateCatalog();

            GameObject target = null;
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.name == NotebookObjectName && t.position.z < 0f)
                {
                    target = t.gameObject;
                    break;
                }
            }

            if (target == null)
            {
                Debug.LogError($"[Chapters] '{NotebookObjectName}' (the desk notebook) was not found in the open scene.");
                return;
            }

            if (target.GetComponent<CaseNotebook>() == null) target.AddComponent<CaseNotebook>();

            // The evidence group is inactive in edit mode (the intro director shows it at runtime), so
            // Renderer.bounds is empty here. Measure from the mesh data instead.
            bool any = false;
            Bounds world = new Bounds(target.transform.position, Vector3.zero);
            foreach (MeshFilter filter in target.GetComponentsInChildren<MeshFilter>(true))
            {
                // Only the open notebook: the closed one beside it sits close to the Incident Report.
                if (filter.sharedMesh == null || filter.sharedMesh.name != "binder_notebook") continue;
                Bounds local = filter.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 offset = new Vector3(
                        (corner & 1) == 0 ? -local.extents.x : local.extents.x,
                        (corner & 2) == 0 ? -local.extents.y : local.extents.y,
                        (corner & 4) == 0 ? -local.extents.z : local.extents.z);
                    Vector3 point = filter.transform.TransformPoint(local.center + offset);
                    if (!any) { world = new Bounds(point, Vector3.zero); any = true; }
                    else world.Encapsulate(point);
                }
            }

            BoxCollider box = target.GetComponent<BoxCollider>();
            if (box == null) box = target.AddComponent<BoxCollider>();
            Vector3 lossy = target.transform.lossyScale;
            box.center = target.transform.InverseTransformPoint(world.center);
            Vector3 size = world.size + new Vector3(0.04f, 0.08f, 0.04f);
            box.size = new Vector3(size.x / Mathf.Max(0.0001f, Mathf.Abs(lossy.x)), size.y / Mathf.Max(0.0001f, Mathf.Abs(lossy.y)), size.z / Mathf.Max(0.0001f, Mathf.Abs(lossy.z)));

            EditorSceneManager.MarkSceneDirty(target.scene);
            EditorSceneManager.SaveScene(target.scene);
            Debug.Log($"[Chapters] Case notebook ready on {target.name} at {target.transform.position}.");
        }

        [MenuItem("Endless Hallway/Create Chapter Catalog")]
        public static void CreateCatalog()
        {
            ChapterCatalog existing = AssetDatabase.LoadAssetAtPath<ChapterCatalog>(AssetPath);
            if (existing != null)
            {
                if (existing.FillMissingNotebookPages())
                {
                    EditorUtility.SetDirty(existing);
                    AssetDatabase.SaveAssets();
                    Debug.Log("[Chapters] Added missing notebook pages to the existing catalog.");
                }

                Selection.activeObject = existing;
                Debug.Log("[Chapters] Catalog already exists; edit it in the Inspector.");
                return;
            }

            ChapterCatalog catalog = ScriptableObject.CreateInstance<ChapterCatalog>();
            catalog.FillDefaults();
            AssetDatabase.CreateAsset(catalog, AssetPath);
            AssetDatabase.SaveAssets();
            Selection.activeObject = catalog;
            Debug.Log("[Chapters] Created " + AssetPath);
        }
    }
}
