using EndlessHallway.Story;
using UnityEditor;
using UnityEngine;

namespace EndlessHallway.EditorTools
{
    /// <summary>Writes the built-in chapter text to Resources/Story/Chapters.asset for editing.</summary>
    public static class ChapterCatalogEditor
    {
        private const string AssetPath = "Assets/_Project/Resources/" + ChapterCatalog.ResourcePath + ".asset";

        [MenuItem("Endless Hallway/Create Chapter Catalog")]
        public static void CreateCatalog()
        {
            ChapterCatalog existing = AssetDatabase.LoadAssetAtPath<ChapterCatalog>(AssetPath);
            if (existing != null)
            {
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
