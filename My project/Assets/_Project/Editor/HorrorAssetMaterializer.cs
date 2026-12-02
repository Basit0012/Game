using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EndlessHallway.Editor
{
    /// <summary>
    /// Configures FBX lightmap UVs, URP Lit PBR materials, Blender custom hero textures,
    /// Poly Haven downloaded pack materials, broken Legacy/Lit telephone materials,
    /// dark furniture reflectance balance, and streaming texture compression budgets.
    /// </summary>
    public static class HorrorAssetMaterializer
    {
        private const string DownloadedBase = "Assets/_Project/Art/DownloadedAssets";
        private const string TexturesBase = DownloadedBase + "/07_Textures";
        private const string StylizedDir = "Assets/_Project/Art/StylizedHorror";
        private const string StylizedMatDir = StylizedDir + "/Materials";
        private const string SharedMatDir = "Assets/_Project/Art/Materials";

        public static void PrepareAllModelsAndMaterials()
        {
            PrepareModelsAndMaterialsOnly();
            OptimizeTexturesAndMipmaps(int.MaxValue);
            AssetDatabase.SaveAssets();
        }

        public static void PrepareModelsAndMaterialsOnly()
        {
            EnsureFolder(StylizedMatDir);
            EnsureModelSecondaryUvs(StylizedDir);
            EnsureModelSecondaryUvs(DownloadedBase + "/01_Environment");
            EnsureModelSecondaryUvs(DownloadedBase + "/03_Furniture");
            EnsureModelSecondaryUvs(DownloadedBase + "/04_Story_Props");
            EnsureModelSecondaryUvs(DownloadedBase + "/10_ImportedLibrary");

            Dictionary<string, Material> stylizedMats = BuildStylizedHorrorMaterials();
            MapFbxRendererMaterials(StylizedDir, stylizedMats);
            MaterializeNewlyDownloadedPolyHavenModels();
            MaterializeImportedLibraryModels(stylizedMats);
            LiftOverlyDarkFurnitureMaterials();
            AssetDatabase.SaveAssets();
        }

        public static int OptimizeTexturesBatch(int maxUpdates)
        {
            return OptimizeTexturesAndMipmaps(maxUpdates);
        }

        public static Material GetOrBuildPhoneBakeliteMaterial()
        {
            EnsureFolder(StylizedMatDir);
            return CreateOrUpdateUrpLit(
                $"{StylizedMatDir}/MAT_Horror_PhoneBakelite.mat",
                null, null, null,
                new Color(0.11f, 0.10f, 0.095f, 1f), 0.12f, 0.68f, Vector2.one);
        }

        public static void FixOldTelephoneRenderers(GameObject phoneRoot)
        {
            if (phoneRoot == null) return;
            Material bakelite = GetOrBuildPhoneBakeliteMaterial();
            Material brass = AssetDatabase.LoadAssetAtPath<Material>($"{SharedMatDir}/MAT_BrushedBrass.mat");
            Material steel = AssetDatabase.LoadAssetAtPath<Material>($"{SharedMatDir}/MAT_ScratchedSteel.mat");

            foreach (Renderer r in phoneRoot.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name.ToLowerInvariant();
                Material target = bakelite;
                if (n.Contains("circle") || n.Contains("cylinder.008") || n.Contains("cylinder.007"))
                {
                    target = brass != null ? brass : bakelite;
                }
                else if (n.Contains("plane") && steel != null)
                {
                    target = steel;
                }

                Material[] arr = r.sharedMaterials;
                for (int i = 0; i < arr.Length; i++)
                {
                    arr[i] = target;
                }
                r.sharedMaterials = arr;
            }
        }

        private static Dictionary<string, Material> BuildStylizedHorrorMaterials()
        {
            Material matBrass = AssetDatabase.LoadAssetAtPath<Material>($"{SharedMatDir}/MAT_BrushedBrass.mat");
            Material matAtticWood = AssetDatabase.LoadAssetAtPath<Material>($"{SharedMatDir}/MAT_AtticWood.mat");
            Material matSteel = AssetDatabase.LoadAssetAtPath<Material>($"{SharedMatDir}/MAT_ScratchedSteel.mat");
            Material matMirror = AssetDatabase.LoadAssetAtPath<Material>($"{SharedMatDir}/MAT_AgedMirror.mat");
            Material matRug = AssetDatabase.LoadAssetAtPath<Material>($"{SharedMatDir}/MAT_AreaRug.mat");

            string woodColor = $"{TexturesBase}/Wood/stair_planks/stair_planks_diff_2k.png";
            string woodNorm = $"{TexturesBase}/Wood/stair_planks/stair_planks_nor_gl_2k.png";
            string woodAo = $"{TexturesBase}/Wood/stair_planks/stair_planks_ao_2k.png";

            string metalColor = $"{TexturesBase}/Metal/Metal041B/Metal041B_2K-PNG_Color.png";
            string metalNorm = $"{TexturesBase}/Metal/Metal041B/Metal041B_2K-PNG_NormalGL.png";

            string plasterColor = $"{TexturesBase}/Walls/worn_cracked_plaster/worn_cracked_plaster_diff_2k.png";
            string plasterNorm = $"{TexturesBase}/Walls/worn_cracked_plaster/worn_cracked_plaster_nor_gl_2k.png";

            var map = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);

            Material walnut = CreateOrUpdateUrpLit(
                $"{StylizedMatDir}/MAT_Stylized_Walnut.mat",
                woodColor, woodNorm, woodAo,
                new Color(0.56f, 0.36f, 0.22f, 1f), 0.0f, 0.38f, new Vector2(1.5f, 1.5f));
            Material darkTimber = CreateOrUpdateUrpLit(
                $"{StylizedMatDir}/MAT_Stylized_DarkTimber.mat",
                woodColor, woodNorm, woodAo,
                new Color(0.38f, 0.25f, 0.16f, 1f), 0.0f, 0.34f, new Vector2(1.5f, 1.5f));
            Material iron = CreateOrUpdateUrpLit(
                $"{StylizedMatDir}/MAT_Stylized_BlackIron.mat",
                metalColor, metalNorm, null,
                new Color(0.26f, 0.25f, 0.24f, 1f), 0.82f, 0.44f, Vector2.one);
            Material agedBrass = matBrass != null ? matBrass : CreateOrUpdateUrpLit(
                $"{StylizedMatDir}/MAT_Stylized_Brass.mat",
                null, null, null,
                new Color(0.76f, 0.57f, 0.24f, 1f), 0.88f, 0.62f, Vector2.one);
            Material agedSteel = matSteel != null ? matSteel : CreateOrUpdateUrpLit(
                $"{StylizedMatDir}/MAT_Stylized_Steel.mat",
                metalColor, metalNorm, null,
                new Color(0.45f, 0.44f, 0.42f, 1f), 0.78f, 0.48f, Vector2.one);
            Material bakelite = GetOrBuildPhoneBakeliteMaterial();

            Material stainedLinen = CreateOrUpdateUrpLit(
                $"{StylizedMatDir}/MAT_Stylized_StainedLinen.mat",
                plasterColor, plasterNorm, null,
                new Color(0.70f, 0.65f, 0.54f, 1f), 0.0f, 0.18f, new Vector2(2f, 2f));
            Material burgundyWool = CreateOrUpdateUrpLit(
                $"{StylizedMatDir}/MAT_Stylized_BurgundyWool.mat",
                plasterColor, plasterNorm, null,
                new Color(0.42f, 0.14f, 0.13f, 1f), 0.0f, 0.16f, new Vector2(2f, 2f));
            Material oldPillow = CreateOrUpdateUrpLit(
                $"{StylizedMatDir}/MAT_Stylized_OldPillow.mat",
                plasterColor, plasterNorm, null,
                new Color(0.76f, 0.70f, 0.58f, 1f), 0.0f, 0.20f, new Vector2(1.5f, 1.5f));
            Material porcelain = CreateOrUpdateUrpLit(
                $"{StylizedMatDir}/MAT_Stylized_Porcelain.mat",
                null, null, null,
                new Color(0.78f, 0.73f, 0.65f, 1f), 0.0f, 0.65f, Vector2.one);
            Material dollCloth = CreateOrUpdateUrpLit(
                $"{StylizedMatDir}/MAT_Stylized_DollDress.mat",
                plasterColor, plasterNorm, null,
                new Color(0.32f, 0.36f, 0.42f, 1f), 0.0f, 0.18f, Vector2.one);
            Material wovenRug = matRug != null ? matRug : CreateOrUpdateUrpLit(
                $"{StylizedMatDir}/MAT_Stylized_WovenRug.mat",
                plasterColor, plasterNorm, null,
                new Color(0.45f, 0.14f, 0.12f, 1f), 0.0f, 0.14f, new Vector2(3f, 3f));
            Material rugFringe = CreateOrUpdateUrpLit(
                $"{StylizedMatDir}/MAT_Stylized_RugFringe.mat",
                null, null, null,
                new Color(0.62f, 0.56f, 0.43f, 1f), 0.0f, 0.18f, Vector2.one);

            // Elevator slots
            map["Mat_Elev_Walnut"] = walnut;
            map["Mat_Elev_Brass"] = agedBrass;
            map["Mat_Elev_DarkIron"] = iron;
            map["Mat_Elev_Bakelite"] = bakelite;
            map["Mat_Elev_AgedSteel"] = agedSteel;

            // Door & Plaque slots
            map["Mat_HotelDoor_Wood"] = walnut;
            map["Mat_HotelDoor_Trim"] = darkTimber;
            map["Mat_HotelDoor_Brass"] = agedBrass;
            map["Mat_AtticDoor_Timber"] = matAtticWood != null ? matAtticWood : walnut;
            map["Mat_AtticDoor_Iron"] = iron;

            // Architecture slots
            map["Mat_Arch_DarkWood"] = darkTimber;
            map["Mat_Arch_AtticTimber"] = matAtticWood != null ? matAtticWood : walnut;
            map["Mat_Arch_Brass"] = agedBrass;
            map["Mat_Arch_Iron"] = iron;

            // Stylized Props slots
            map["Mat_Prop_StainedLinen"] = stainedLinen;
            map["Mat_Prop_BurgundyWool"] = burgundyWool;
            map["Mat_Prop_OldPillow"] = oldPillow;
            map["Mat_Prop_Bakelite"] = bakelite;
            map["Mat_Prop_AgedBrass"] = agedBrass;
            map["Mat_Prop_WarpedWood"] = walnut;
            map["Mat_Prop_DarkTimber"] = darkTimber;
            map["Mat_Prop_Porcelain"] = porcelain;
            map["Mat_Prop_DollDress"] = dollCloth;
            map["Mat_Prop_BlackIron"] = iron;
            map["Mat_Prop_MirrorGlass"] = matMirror != null ? matMirror : agedSteel;
            map["Mat_Prop_WovenRug"] = wovenRug;
            map["Mat_Prop_RugFringe"] = rugFringe;

            return map;
        }

        private static void MapFbxRendererMaterials(string folder, Dictionary<string, Material> slotMap)
        {
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { folder });
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                if (path.Contains("DecimatedLODs")) continue;
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model == null) continue;

                foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] mats = r.sharedMaterials;
                    bool modified = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] != null && slotMap.TryGetValue(mats[i].name, out Material mapped))
                        {
                            // Record remap directly on ModelImporter so instantiating prefabs picks up URP assets automatically
                            ModelImporter imp = AssetImporter.GetAtPath(path) as ModelImporter;
                            if (imp != null)
                            {
                                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mats[i].name), mapped);
                                modified = true;
                            }
                        }
                    }
                    if (modified)
                    {
                        EditorUtility.SetDirty(AssetImporter.GetAtPath(path));
                        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    }
                }
            }
        }

        private static void MaterializeImportedLibraryModels(Dictionary<string, Material> stylizedMats)
        {
            string libRoot = $"{DownloadedBase}/10_ImportedLibrary";
            if (!AssetDatabase.IsValidFolder(libRoot)) return;

            Material brass = AssetDatabase.LoadAssetAtPath<Material>($"{SharedMatDir}/MAT_BrushedBrass.mat");
            Material steel = AssetDatabase.LoadAssetAtPath<Material>($"{SharedMatDir}/MAT_ScratchedSteel.mat");
            Material darkWood = AssetDatabase.LoadAssetAtPath<Material>($"{SharedMatDir}/MAT_DarkWoodTrim.mat");
            Material agedIvory = CreateOrUpdateUrpLit($"{StylizedMatDir}/MAT_Horror_ChessIvory.mat",
                null, null, null, new Color(0.80f, 0.75f, 0.66f, 1f), 0.05f, 0.42f, Vector2.one);
            Material flashMat = CreateOrUpdateUrpLit($"{StylizedMatDir}/MAT_Horror_LibraryFlashlight.mat",
                $"{libRoot}/Flashlight/flashlight.png", null, null, Color.white, 0.45f, 0.52f, Vector2.one);

            string[] fbxGuids = AssetDatabase.FindAssets("t:Model", new[] { libRoot });
            foreach (string g in fbxGuids)
            {
                string fbxPath = AssetDatabase.GUIDToAssetPath(g);
                ModelImporter imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (imp == null) continue;

                string dir = Path.GetDirectoryName(fbxPath)?.Replace("\\", "/");
                string texOut = $"{dir}/ExtractedTextures";
                if (!AssetDatabase.IsValidFolder(texOut))
                {
                    EnsureFolder(texOut);
                    imp.ExtractTextures(texOut);
                    imp.SaveAndReimport();
                }

                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (go == null) continue;

                string lowPath = fbxPath.ToLowerInvariant();
                bool remapped = false;
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (Material srcMat in r.sharedMaterials)
                    {
                        if (srcMat == null) continue;
                        Material target = null;
                        string mn = srcMat.name.ToLowerInvariant();

                        if (lowPath.Contains("flashlight.fbx"))
                        {
                            target = flashMat;
                        }
                        else if (lowPath.Contains("battery_flashlight"))
                        {
                            target = mn.Contains("copper") || mn.Contains("gold") ? brass : darkWood;
                        }
                        else if (lowPath.Contains("002_brass") || lowPath.Contains("004_vintage") || lowPath.Contains("021_curved") || lowPath.Contains("ornate_brass_key"))
                        {
                            target = brass;
                        }
                        else if (lowPath.Contains("005_emergency_telephone"))
                        {
                            target = steel != null ? steel : brass;
                        }
                        else if (lowPath.Contains("chess"))
                        {
                            target = mn.Contains("white") || mn.Contains("002") || mn.Contains("004") ? agedIvory : darkWood;
                        }
                        else if (srcMat.GetTexture("_BaseMap") == null)
                        {
                            string foundDiff = FindBestTexture(dir, "image_0");
                            if (!string.IsNullOrEmpty(foundDiff))
                            {
                                target = CreateOrUpdateUrpLit(
                                    $"{StylizedMatDir}/MAT_Lib_{Path.GetFileNameWithoutExtension(fbxPath)}_{srcMat.name}.mat",
                                    foundDiff, null, null, Color.white, 0.08f, 0.42f, Vector2.one);
                            }
                        }

                        if (target != null)
                        {
                            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), srcMat.name), target);
                            remapped = true;
                        }
                    }
                }
                if (remapped) imp.SaveAndReimport();
            }
        }

        private static void MaterializeNewlyDownloadedPolyHavenModels()
        {
            string[] roots =
            {
                $"{DownloadedBase}/01_Environment/Hotel_Corridor",
                $"{DownloadedBase}/01_Environment/Attic",
                $"{DownloadedBase}/03_Furniture/Props",
                $"{DownloadedBase}/03_Furniture/Reception/painted_wooden_cabinet",
                $"{DownloadedBase}/03_Furniture/Decorations/throw_pillows_01",
                $"{DownloadedBase}/04_Story_Props/Horror"
            };

            foreach (string root in roots)
            {
                if (!AssetDatabase.IsValidFolder(root)) continue;
                string[] fbxGuids = AssetDatabase.FindAssets("t:Model", new[] { root });
                foreach (string guid in fbxGuids)
                {
                    string fbxPath = AssetDatabase.GUIDToAssetPath(guid);
                    string dir = Path.GetDirectoryName(fbxPath)?.Replace("\\", "/");
                    if (string.IsNullOrEmpty(dir)) continue;

                    string diffTex = FindBestTexture(dir, "_diff_");
                    string norTex = FindBestTexture(dir, "_nor_gl_");
                    string armTex = FindBestTexture(dir, "_arm_");
                    if (string.IsNullOrEmpty(diffTex)) continue;

                    string matName = "MAT_PH_" + Path.GetFileNameWithoutExtension(fbxPath);
                    string matPath = $"{StylizedMatDir}/{matName}.mat";
                    Material urpMat = CreateOrUpdateUrpLit(
                        matPath, diffTex, norTex, armTex,
                        Color.white, 0.0f, 0.42f, Vector2.one);

                    ModelImporter imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                    if (imp != null)
                    {
                        GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                        if (go != null)
                        {
                            bool changed = false;
                            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                            {
                                foreach (Material srcMat in r.sharedMaterials)
                                {
                                    if (srcMat == null) continue;
                                    string n = srcMat.name.ToLowerInvariant();
                                    Material target = urpMat;
                                    if (n.Contains("glass") || n.Contains("lens") || n.Contains("screen"))
                                    {
                                        target = CreateOrUpdateUrpLit(
                                            $"{StylizedMatDir}/{matName}_ScreenGlass.mat",
                                            diffTex, norTex, armTex,
                                            new Color(0.55f, 0.62f, 0.60f, 1f), 0.15f, 0.85f, Vector2.one);
                                        if (fbxPath.ToLowerInvariant().Contains("television"))
                                        {
                                            target.EnableKeyword("_EMISSION");
                                            target.SetColor("_EmissionColor", new Color(0.08f, 0.11f, 0.10f) * 1.1f);
                                            EditorUtility.SetDirty(target);
                                        }
                                    }
                                    imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), srcMat.name), target);
                                    changed = true;
                                }
                            }
                            if (changed)
                            {
                                imp.SaveAndReimport();
                            }
                        }
                    }
                }
            }
        }

        private static void LiftOverlyDarkFurnitureMaterials()
        {
            // Ensure Poly Haven dark wood/upholstery FBXs use Linear/clean light response without crushing to pitch black
            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { DownloadedBase });
            foreach (string g in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                if (path.Contains("Observer")) continue;
                Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null || m.shader == null || !m.shader.name.Contains("Universal Render Pipeline/Lit")) continue;
                if (m.HasProperty("_BaseColor"))
                {
                    Color c = m.GetColor("_BaseColor");
                    if (c.r < 0.25f && c.g < 0.25f && c.b < 0.25f && m.GetTexture("_BaseMap") != null)
                    {
                        m.SetColor("_BaseColor", new Color(1f, 1f, 1f, c.a));
                        EditorUtility.SetDirty(m);
                    }
                }
            }
        }

        private static int OptimizeTexturesAndMipmaps(int maxUpdates)
        {
            string[] tGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Art" });
            int updated = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string g in tGuids)
                {
                    if (updated >= maxUpdates) break;
                    string path = AssetDatabase.GUIDToAssetPath(g);
                    string lower = path.ToLowerInvariant();
                    if (lower.Contains("/ui/") || lower.Contains("placeholder")) continue;

                    TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (imp == null) continue;

                    int desiredMax = 1024;
                    if (lower.Contains("07_textures/") || lower.Contains("marrowpoint_exterior") || lower.Contains("corkboard") || lower.Contains("indian_man"))
                    {
                        desiredMax = 2048;
                    }
                    else if (lower.Contains("stapler") || lower.Contains("clipboard") || lower.Contains("stationery") || lower.Contains("can_rusted")
                        || lower.Contains("alarm_clock") || lower.Contains("book") || lower.Contains("medical_box")
                        || lower.Contains("cassette") || lower.Contains("gas_mask") || lower.Contains("vase"))
                    {
                        desiredMax = 512;
                    }

                    bool dirty = false;
                    if (imp.maxTextureSize > desiredMax)
                    {
                        imp.maxTextureSize = desiredMax;
                        dirty = true;
                    }
                    if (imp.textureCompression != TextureImporterCompression.Compressed)
                    {
                        imp.textureCompression = TextureImporterCompression.Compressed;
                        dirty = true;
                    }
                    if (!imp.streamingMipmaps && imp.mipmapEnabled)
                    {
                        imp.streamingMipmaps = true;
                        dirty = true;
                    }

                    if (dirty)
                    {
                        imp.SaveAndReimport();
                        updated++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            return updated;
        }

        private static void EnsureModelSecondaryUvs(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return;
            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { folder });
            foreach (string g in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                string lower = p.ToLowerInvariant();
                if (lower.Contains("06_animations") || lower.Contains("05_characters")
                    || lower.Contains("vase_of_dried_flowers") || lower.Contains("victorian_curtain")
                    || lower.Contains("decimatedlods") || lower.Contains("modular_corridor"))
                {
                    continue;
                }

                string full = Path.GetFullPath(p);
                if (File.Exists(full) && new FileInfo(full).Length > 4 * 1024 * 1024)
                {
                    // Very dense meshes (>4 MB) are lit via Hotel_LightProbeGroup instead of blocking FBX UV2 packing.
                    continue;
                }

                ModelImporter imp = AssetImporter.GetAtPath(p) as ModelImporter;
                if (imp != null && !imp.generateSecondaryUV)
                {
                    imp.generateSecondaryUV = true;
                    imp.SaveAndReimport();
                }
            }
        }

        private static string FindBestTexture(string folder, string token)
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            foreach (string g in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (p.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return p;
                }
            }
            return null;
        }

        private static Material CreateOrUpdateUrpLit(
            string path, string albedoPath, string normalPath, string aoPath,
            Color tint, float metallic, float smoothness, Vector2 tiling)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != sh)
            {
                mat.shader = sh;
            }

            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetTextureScale("_BaseMap", tiling);

            if (!string.IsNullOrEmpty(albedoPath))
            {
                Texture2D diff = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
                if (diff != null) mat.SetTexture("_BaseMap", diff);
            }
            if (!string.IsNullOrEmpty(normalPath))
            {
                TextureImporter imp = AssetImporter.GetAtPath(normalPath) as TextureImporter;
                if (imp != null && imp.textureType != TextureImporterType.NormalMap)
                {
                    imp.textureType = TextureImporterType.NormalMap;
                    imp.SaveAndReimport();
                }
                Texture2D nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                if (nrm != null)
                {
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetTexture("_BumpMap", nrm);
                    mat.SetFloat("_BumpScale", 0.9f);
                }
            }
            if (!string.IsNullOrEmpty(aoPath))
            {
                Texture2D ao = AssetDatabase.LoadAssetAtPath<Texture2D>(aoPath);
                if (ao != null)
                {
                    mat.SetTexture("_OcclusionMap", ao);
                    mat.SetFloat("_OcclusionStrength", 0.65f);
                }
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
