using System.Collections.Generic;
using System.IO;
using EndlessHallway.Director;
using EndlessHallway.Observer;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EndlessHallway.Editor
{
    /// <summary>
    /// Repairs the Marrow Point lobby corkboard PBR material, story notice documents,
    /// 11 push pins, and sets development debug overlays (F3/F4) hidden by default.
    /// Does not rebuild unrelated hotel geometry or alter story content.
    /// </summary>
    public static class NoticeboardRepairEditor
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";
        private const string PrefabObserverPath = "Assets/_Project/Prefabs/PF_Observer.prefab";
        private const string CorkTexDir = "Assets/_Project/Art/DownloadedAssets/04_Story_Props/Noticeboard/Corkboard/source/SM_Bunker_CorkBoard_A/Textures";
        private const string PapersDir = "Assets/_Project/Art/DownloadedAssets/04_Story_Props/Incident_Reports/Papers_Placeholder";
        private const string PushPinFbxPath = "Assets/_Project/Art/DownloadedAssets/04_Story_Props/Noticeboard/Push_Pin/source/Push Pin - Export - Sketchfab.fbx";

        private const string GenTexDir = "Assets/_Project/Art/Textures/Noticeboard";
        private const string MatDir = "Assets/_Project/Art/Materials";

        [MenuItem("TheEndlessHallway/Repairs/Repair Corkboard Material Only (Preview)")]
        public static void ApplyCorkboardMaterialPreview()
        {
            EnsureFolders();
            Material corkMat = CreateOrUpdateCorkboardMaterial();
            OpenHotelScene();
            ApplyCorkboardMaterialToScene(corkMat);
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[NoticeboardRepair] Corkboard PBR material applied to SM_Bunker_CorkBoard_A.");
        }

        [MenuItem("TheEndlessHallway/Repairs/Repair Noticeboard and Hide Debug Overlays")]
        public static void RepairAll()
        {
            EnsureFolders();
            AssetDatabase.Refresh();

            Material corkMat = CreateOrUpdateCorkboardMaterial();
            Material[] noteMats = CreateOrUpdateNoticeMaterials();
            CreateOrUpdatePushPinMaterials(out Material pinRedMat, out Material pinBrassMat, out Material pinSteelMat);

            OpenHotelScene();
            ApplyCorkboardMaterialToScene(corkMat);
            RebuildNotesAndPinsInScene(noteMats, pinRedMat, pinBrassMat, pinSteelMat);
            HideDebugOverlaysInSceneAndPrefab();

            Scene scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[NoticeboardRepair] Repaired corkboard PBR material, 4 notice quads, 11 push pins, and default F3/F4 overlay visibility.");
        }

        public static void EnsureFolders()
        {
            string[] dirs =
            {
                "Assets/_Project/Art/Textures",
                GenTexDir,
                MatDir
            };
            foreach (string d in dirs)
            {
                if (!AssetDatabase.IsValidFolder(d))
                {
                    AssetDatabase.CreateFolder(Path.GetDirectoryName(d).Replace('\\', '/'), Path.GetFileName(d));
                }
            }
        }

        public static void OpenHotelScene()
        {
            if (SceneManager.GetActiveScene().path != ScenePath)
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
        }

        public static Material CreateOrUpdateCorkboardMaterial()
        {
            string bcPath = $"{CorkTexDir}/T_Bunker_CorkBoard_A_BC.jpg";
            string nPath = $"{CorkTexDir}/T_Bunker_CorkBoard_A_N.jpg";
            string mPath = $"{CorkTexDir}/T_Bunker_CorkBoard_A_M.jpg";
            string rPath = $"{CorkTexDir}/T_Bunker_CorkBoard_A_R.jpg";

            ConfigureTextureImporter(bcPath, TextureImporterType.Default, true, false);
            ConfigureTextureImporter(nPath, TextureImporterType.NormalMap, false, false);
            ConfigureTextureImporter(mPath, TextureImporterType.Default, false, true);
            ConfigureTextureImporter(rPath, TextureImporterType.Default, false, true);

            Texture2D bcTex = AssetDatabase.LoadAssetAtPath<Texture2D>(bcPath);
            Texture2D nTex = AssetDatabase.LoadAssetAtPath<Texture2D>(nPath);
            Texture2D mTex = AssetDatabase.LoadAssetAtPath<Texture2D>(mPath);
            Texture2D rTex = AssetDatabase.LoadAssetAtPath<Texture2D>(rPath);

            string msPath = $"{GenTexDir}/T_Bunker_CorkBoard_A_MetallicSmoothness.png";
            Texture2D packedMs = PackMetallicSmoothness(mTex, rTex, msPath);

            ConfigureTextureImporter(mPath, TextureImporterType.Default, false, false);
            ConfigureTextureImporter(rPath, TextureImporterType.Default, false, false);

            Material mat = CreateOrLoadLitMaterial($"{MatDir}/MAT_Corkboard_Bunker.mat");
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BaseMap", bcTex);
            mat.SetTextureScale("_BaseMap", Vector2.one);
            mat.SetTextureOffset("_BaseMap", Vector2.zero);

            if (nTex != null)
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", nTex);
                mat.SetFloat("_BumpScale", 1.0f);
            }

            if (packedMs != null)
            {
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetTexture("_MetallicGlossMap", packedMs);
                mat.SetFloat("_Metallic", 1.0f);
                mat.SetFloat("_Smoothness", 0.90f);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material[] CreateOrUpdateNoticeMaterials()
        {
            string[] texPaths =
            {
                $"{PapersDir}/Incident_Report_Claim_4471M.png",
                $"{PapersDir}/Incident_Report_Second_Subject_IHale.png",
                $"{GenTexDir}/Notice_Floor2_Elevator.png",
                $"{GenTexDir}/Notice_Corridor_Memo.png"
            };
            string[] matPaths =
            {
                $"{MatDir}/MAT_Story_Notice_Claim4471M.mat",
                $"{MatDir}/MAT_Story_Notice_IHale.mat",
                $"{MatDir}/MAT_Story_Notice_Elevator.mat",
                $"{MatDir}/MAT_Story_Notice_CorridorMemo.mat"
            };
            Color[] tints =
            {
                new Color(0.96f, 0.94f, 0.89f, 1f),
                new Color(0.95f, 0.92f, 0.86f, 1f),
                new Color(0.96f, 0.93f, 0.87f, 1f),
                new Color(0.94f, 0.90f, 0.84f, 1f)
            };

            var mats = new Material[4];
            for (int i = 0; i < 4; i++)
            {
                ConfigureTextureImporter(texPaths[i], TextureImporterType.Default, true, false);
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPaths[i]);
                Material m = CreateOrLoadLitMaterial(matPaths[i]);
                m.SetColor("_BaseColor", tints[i]);
                m.SetTexture("_BaseMap", tex);
                m.SetFloat("_Metallic", 0f);
                m.SetFloat("_Smoothness", 0.14f);
                EditorUtility.SetDirty(m);
                mats[i] = m;
            }

            // Ensure legacy MAT_Story_NoticePaper uses Claim4471M cleanly as well
            Material legacyMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/MAT_Story_NoticePaper.mat");
            if (legacyMat != null)
            {
                legacyMat.SetColor("_BaseColor", tints[0]);
                legacyMat.SetTexture("_BaseMap", mats[0].GetTexture("_BaseMap"));
                legacyMat.SetFloat("_Metallic", 0f);
                legacyMat.SetFloat("_Smoothness", 0.14f);
                EditorUtility.SetDirty(legacyMat);
            }

            return mats;
        }

        private static void CreateOrUpdatePushPinMaterials(
            out Material pinRedMat,
            out Material pinBrassMat,
            out Material pinSteelMat)
        {
            pinRedMat = CreateOrLoadLitMaterial($"{MatDir}/MAT_PushPin_Head_Red.mat");
            pinRedMat.SetColor("_BaseColor", new Color(0.56f, 0.14f, 0.12f, 1f));
            pinRedMat.SetFloat("_Metallic", 0.08f);
            pinRedMat.SetFloat("_Smoothness", 0.60f);
            EditorUtility.SetDirty(pinRedMat);

            pinBrassMat = CreateOrLoadLitMaterial($"{MatDir}/MAT_PushPin_Head_Brass.mat");
            pinBrassMat.SetColor("_BaseColor", new Color(0.76f, 0.60f, 0.30f, 1f));
            pinBrassMat.SetFloat("_Metallic", 0.72f);
            pinBrassMat.SetFloat("_Smoothness", 0.58f);
            EditorUtility.SetDirty(pinBrassMat);

            pinSteelMat = CreateOrLoadLitMaterial($"{MatDir}/MAT_PushPin_Steel.mat");
            pinSteelMat.SetColor("_BaseColor", new Color(0.74f, 0.74f, 0.76f, 1f));
            pinSteelMat.SetFloat("_Metallic", 0.85f);
            pinSteelMat.SetFloat("_Smoothness", 0.65f);
            EditorUtility.SetDirty(pinSteelMat);
        }

        private static Material CreateOrLoadLitMaterial(string path)
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(litShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = litShader;
            }
            return mat;
        }

        private static void ConfigureTextureImporter(string assetPath, TextureImporterType type, bool srgb, bool readable)
        {
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;

            bool dirty = false;
            if (imp.textureType != type) { imp.textureType = type; dirty = true; }
            if (imp.sRGBTexture != srgb) { imp.sRGBTexture = srgb; dirty = true; }
            if (imp.isReadable != readable) { imp.isReadable = readable; dirty = true; }
            if (imp.maxTextureSize < 2048) { imp.maxTextureSize = 2048; dirty = true; }

            if (dirty)
            {
                imp.SaveAndReimport();
            }
        }

        private static Texture2D PackMetallicSmoothness(Texture2D metalTex, Texture2D roughTex, string outputPngPath)
        {
            if (roughTex == null) return null;

            int w = roughTex.width;
            int h = roughTex.height;
            Color32[] roughPixels = roughTex.GetPixels32();
            Color32[] metalPixels = (metalTex != null && metalTex.width == w && metalTex.height == h)
                ? metalTex.GetPixels32()
                : null;

            Color32[] packed = new Color32[w * h];
            for (int i = 0; i < packed.Length; i++)
            {
                byte m = metalPixels != null ? metalPixels[i].r : (byte)0;
                byte smoothness = (byte)(255 - roughPixels[i].r);
                packed[i] = new Color32(m, m, m, smoothness);
            }

            Texture2D outTex = new Texture2D(w, h, TextureFormat.RGBA32, true, true);
            outTex.SetPixels32(packed);
            outTex.Apply(true, false);

            File.WriteAllBytes(Path.GetFullPath(outputPngPath), outTex.EncodeToPNG());
            Object.DestroyImmediate(outTex);

            AssetDatabase.ImportAsset(outputPngPath, ImportAssetOptions.ForceUpdate);
            TextureImporter outImp = AssetImporter.GetAtPath(outputPngPath) as TextureImporter;
            if (outImp != null)
            {
                outImp.textureType = TextureImporterType.Default;
                outImp.sRGBTexture = false;
                outImp.alphaIsTransparency = false;
                outImp.maxTextureSize = 2048;
                outImp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(outputPngPath);
        }

        private static void ApplyCorkboardMaterialToScene(Material corkMat)
        {
            GameObject board = GameObject.Find("SM_Bunker_CorkBoard_A");
            if (board == null)
            {
                Debug.LogWarning("[NoticeboardRepair] SM_Bunker_CorkBoard_A not found in active scene.");
                return;
            }

            foreach (Renderer r in board.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    mats[i] = corkMat;
                }
                r.sharedMaterials = mats;
                EditorUtility.SetDirty(r);
            }
        }

        private static void RebuildNotesAndPinsInScene(
            Material[] noteMats,
            Material pinRedMat,
            Material pinBrassMat,
            Material pinSteelMat)
        {
            GameObject propsRoot = GameObject.Find("--- PROPS ---");
            if (propsRoot == null)
            {
                Debug.LogWarning("[NoticeboardRepair] --- PROPS --- root not found in scene.");
                return;
            }

            // Remove old CorkNote_* and old Push Pin* instances cleanly before placing exact repaired ones
            var toDelete = new List<GameObject>();
            foreach (Transform child in propsRoot.transform)
            {
                if (child.name.StartsWith("CorkNote_") || child.name.Contains("Push Pin") || child.name.StartsWith("CorkPin_"))
                {
                    toDelete.Add(child.gameObject);
                }
            }
            for (int i = 0; i < toDelete.Count; i++)
            {
                Object.DestroyImmediate(toDelete[i]);
            }

            // Place 4 crisp upright Quads facing -Z cleanly within flat central cork zone (X: -4.58..-3.88, Y: 1.40..2.06)
            // Z = 1.894..1.898 clears all built-in mesh pins/curls with zero Z-fighting and zero overlap.
            var noteSpecs = new (string name, Vector3 pos, Vector2 size, float tiltZ, int matIdx)[]
            {
                ("CorkNote_1", new Vector3(-4.42f, 1.90f, 1.906f), new Vector2(0.30f, 0.30f), 1.8f, 0),
                ("CorkNote_2", new Vector3(-4.04f, 1.91f, 1.904f), new Vector2(0.30f, 0.30f), -1.5f, 1),
                ("CorkNote_3", new Vector3(-4.40f, 1.56f, 1.905f), new Vector2(0.29f, 0.29f), -2.1f, 2),
                ("CorkNote_4", new Vector3(-4.02f, 1.55f, 1.903f), new Vector2(0.29f, 0.29f), 1.6f, 3)
            };

            for (int i = 0; i < noteSpecs.Length; i++)
            {
                var s = noteSpecs[i];
                GameObject noteGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                noteGo.name = s.name;
                noteGo.transform.SetParent(propsRoot.transform, false);
                noteGo.transform.position = s.pos;
                noteGo.transform.rotation = Quaternion.Euler(0f, 0f, s.tiltZ);
                noteGo.transform.localScale = new Vector3(s.size.x, s.size.y, 1f);

                // Remove unused MeshCollider on decorative paper quads so Physics remains lightweight
                Collider col = noteGo.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);

                MeshRenderer mr = noteGo.GetComponent<MeshRenderer>();
                mr.sharedMaterial = noteMats[s.matIdx];
                GameObjectUtility.SetStaticEditorFlags(noteGo, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
                EditorUtility.SetDirty(noteGo);
            }

            // Place all 11 Push Pins intentionally on note corners/top attachment points.
            // In Push Pin FBX: Needle tip = Y:0, Ball center = Y:11.01 -> rotated (-90,0,0), +Y points out (-Z), -Y penetrates (+Z).
            // Setting root at noteZ + 0.024f embeds 2.4cm of needle into corkboard and leaves collar + ball cleanly visible on paper.
            GameObject pinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PushPinFbxPath);
            if (pinPrefab == null)
            {
                Debug.LogWarning($"[NoticeboardRepair] Push Pin FBX not found at {PushPinFbxPath}");
                return;
            }

            var pinSpecs = new (Vector2 xy, float noteZ, Vector3 tiltEuler, bool useBrass)[]
            {
                // Note 1 (3 pins)
                (new Vector2(-4.53f, 2.02f), 1.906f, new Vector3(-87f, 6f, 0f), false),
                (new Vector2(-4.30f, 2.02f), 1.906f, new Vector3(-92f, -5f, 0f), true),
                (new Vector2(-4.30f, 1.78f), 1.906f, new Vector3(-88f, -4f, 0f), false),
                // Note 2 (3 pins)
                (new Vector2(-4.16f, 2.03f), 1.904f, new Vector3(-91f, 4f, 0f), true),
                (new Vector2(-3.92f, 2.02f), 1.904f, new Vector3(-87f, -6f, 0f), false),
                (new Vector2(-4.15f, 1.79f), 1.904f, new Vector3(-89f, 5f, 0f), true),
                // Note 3 (3 pins)
                (new Vector2(-4.51f, 1.67f), 1.905f, new Vector3(-86f, 4f, 0f), false),
                (new Vector2(-4.29f, 1.68f), 1.905f, new Vector3(-92f, -3f, 0f), true),
                (new Vector2(-4.28f, 1.45f), 1.905f, new Vector3(-88f, -5f, 0f), false),
                // Note 4 (2 pins)
                (new Vector2(-4.13f, 1.66f), 1.903f, new Vector3(-91f, 5f, 0f), true),
                (new Vector2(-3.90f, 1.67f), 1.903f, new Vector3(-87f, -4f, 0f), false)
            };

            const float PinScale = 0.0042f;
            for (int i = 0; i < pinSpecs.Length; i++)
            {
                var p = pinSpecs[i];
                GameObject pinGo = (GameObject)PrefabUtility.InstantiatePrefab(pinPrefab);
                pinGo.name = $"CorkPin_{i + 1:00}";
                pinGo.transform.SetParent(propsRoot.transform, false);
                pinGo.transform.position = new Vector3(p.xy.x, p.xy.y, p.noteZ + 0.026f);
                pinGo.transform.rotation = Quaternion.Euler(p.tiltEuler);
                pinGo.transform.localScale = Vector3.one * PinScale;

                foreach (Renderer r in pinGo.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = r.name == "Sphere"
                        ? (p.useBrass ? pinBrassMat : pinRedMat)
                        : pinSteelMat;
                    EditorUtility.SetDirty(r);
                }

                GameObjectUtility.SetStaticEditorFlags(pinGo, StaticEditorFlags.BatchingStatic);
                EditorUtility.SetDirty(pinGo);
            }
        }

        private static void HideDebugOverlaysInSceneAndPrefab()
        {
            TensionDirectorDebugOverlay dirOverlay = Object.FindAnyObjectByType<TensionDirectorDebugOverlay>();
            if (dirOverlay != null)
            {
                var soDir = new SerializedObject(dirOverlay);
                soDir.FindProperty("showOverlay").boolValue = false;
                soDir.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(dirOverlay);
            }

            ObserverDebugOverlay obsOverlay = Object.FindAnyObjectByType<ObserverDebugOverlay>();
            if (obsOverlay != null)
            {
                var soObs = new SerializedObject(obsOverlay);
                soObs.FindProperty("showOverlay").boolValue = false;
                soObs.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(obsOverlay);
            }

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PrefabObserverPath);
            if (prefabRoot != null)
            {
                ObserverDebugOverlay pfOverlay = prefabRoot.GetComponent<ObserverDebugOverlay>();
                if (pfOverlay != null)
                {
                    var soPf = new SerializedObject(pfOverlay);
                    soPf.FindProperty("showOverlay").boolValue = false;
                    soPf.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabObserverPath);
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }
    }
}
