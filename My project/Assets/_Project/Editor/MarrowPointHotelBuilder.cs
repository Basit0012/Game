using System.Collections.Generic;
using System.IO;
using EndlessHallway.Interaction;
using EndlessHallway.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EndlessHallway.Editor
{
    /// <summary>
    /// Builds URP materials, reusable prefabs, and the repaired, fully enclosed 1974 hotel scene (Hotel_MarrowPoint.unity).
    /// </summary>
    public static class MarrowPointHotelBuilder
    {
        private const string MatRoot = "Assets/_Project/Art/Materials";
        private const string PrefabRoot = "Assets/_Project/Prefabs";
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";
        private const string VolumeProfilePath = "Assets/_Project/Art/MarrowPoint_VolumeProfile.asset";
        private const string ArtBase = "Assets/_Project/Art/DownloadedAssets";

        [MenuItem("TheEndlessHallway/Build Milestone 3 Polished Hotel")]
        public static void BuildAll()
        {
            EnsureFolders();
            UpgradeDownloadedMaterialsToUrp();

            var mats = CreateEnvironmentMaterials();
            var pfPlayer = BuildPlayerPrefab();
            var pfDoor = BuildDoorPrefab(mats);
            var pfElevator = BuildElevatorPrefab(mats);
            var pfCorridorSeg = BuildCorridorSegmentPrefab(mats);
            var pfStaircase = BuildStaircasePrefab(mats);

            BuildHotelScene(mats, pfPlayer, pfDoor, pfElevator, pfCorridorSeg, pfStaircase);
            ConfigureLightingSettings();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MarrowPointBuilder] Milestone 3 polished Hotel_MarrowPoint.unity built and saved.");
        }

        [MenuItem("TheEndlessHallway/Bake Hotel Lightmaps")]
        public static void BakeAndSave()
        {
            if (SceneManager.GetActiveScene().path != ScenePath)
            {
                EditorSceneManager.OpenScene(ScenePath);
            }
            ConfigureLightingSettings();
            Lightmapping.Bake();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[MarrowPointBuilder] CPU Lightmaps baked and Hotel_MarrowPoint.unity saved.");
        }

        private static void EnsureFolders()
        {
            string[] dirs = { "Assets/_Project/Art", MatRoot, PrefabRoot, "Assets/_Project/Scenes" };
            foreach (string d in dirs)
            {
                if (!AssetDatabase.IsValidFolder(d))
                {
                    AssetDatabase.CreateFolder(Path.GetDirectoryName(d).Replace('\\', '/'), Path.GetFileName(d));
                }
            }
        }

        private static void UpgradeDownloadedMaterialsToUrp()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return;

            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { ArtBase });
            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null || m.shader == null) continue;
                if (m.shader.name == "Standard" || m.shader.name == "Standard (Specular setup)" || m.shader.name.Contains("InternalErrorShader"))
                {
                    Texture albedo = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                    Color col = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                    Texture bump = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
                    Texture metallic = m.HasProperty("_MetallicGlossMap") ? m.GetTexture("_MetallicGlossMap") : null;

                    m.shader = urpLit;
                    if (albedo != null) m.SetTexture("_BaseMap", albedo);
                    m.SetColor("_BaseColor", col);
                    if (bump != null)
                    {
                        m.EnableKeyword("_NORMALMAP");
                        m.SetTexture("_BumpMap", bump);
                    }
                    if (metallic != null)
                    {
                        m.EnableKeyword("_METALLICSPECGLOSSMAP");
                        m.SetTexture("_MetallicGlossMap", metallic);
                    }
                    else if (m.HasProperty("_Smoothness") && m.GetFloat("_Smoothness") > 0.45f)
                    {
                        m.SetFloat("_Smoothness", 0.36f);
                    }
                    EditorUtility.SetDirty(m);
                }
            }
        }

        private static Dictionary<string, Material> CreateEnvironmentMaterials()
        {
            var dict = new Dictionary<string, Material>();

            // Restrained 1974 palette with proportional tiling to eliminate stretching
            dict["Carpet"] = MakeUrpMaterial("MAT_DirtyCarpet",
                $"{ArtBase}/07_Textures/Carpet/dirty_carpet/dirty_carpet_diff_2k.png",
                $"{ArtBase}/07_Textures/Carpet/dirty_carpet/dirty_carpet_nor_gl_2k.png",
                null,
                $"{ArtBase}/07_Textures/Carpet/dirty_carpet/dirty_carpet_ao_2k.png",
                new Color(0.76f, 0.42f, 0.36f), 0f, 0.14f, new Vector2(2.6f, 3.4f),
                null, $"{ArtBase}/07_Textures/Carpet/Carpet015/Carpet015_2K-PNG_NormalGL.png", new Vector2(2f, 2f), 1.25f);

            dict["CarpetRunner"] = MakeUrpMaterial("MAT_LobbyCarpetRunner",
                $"{ArtBase}/07_Textures/Carpet/dirty_carpet/dirty_carpet_diff_2k.png",
                $"{ArtBase}/07_Textures/Carpet/dirty_carpet/dirty_carpet_nor_gl_2k.png",
                null,
                $"{ArtBase}/07_Textures/Carpet/dirty_carpet/dirty_carpet_ao_2k.png",
                new Color(0.80f, 0.44f, 0.38f), 0f, 0.14f, new Vector2(2.2f, 9.5f),
                null, $"{ArtBase}/07_Textures/Carpet/Carpet015/Carpet015_2K-PNG_NormalGL.png", new Vector2(2f, 2f), 1.25f);

            dict["AreaRug"] = MakeUrpMaterial("MAT_AreaRug",
                $"{ArtBase}/07_Textures/Carpet/Carpet015/Carpet015_2K-PNG_Color.png",
                $"{ArtBase}/07_Textures/Carpet/Carpet015/Carpet015_2K-PNG_NormalGL.png",
                null,
                $"{ArtBase}/07_Textures/Carpet/Carpet015/Carpet015_2K-PNG_AmbientOcclusion.png",
                new Color(0.56f, 0.25f, 0.22f), 0f, 0.16f, new Vector2(2f, 2f),
                null, $"{ArtBase}/07_Textures/Carpet/dirty_carpet/dirty_carpet_nor_gl_2k.png", Vector2.one, 1.15f);

            dict["WoodFloor"] = MakeUrpMaterial("MAT_DarkWoodFloor",
                $"{ArtBase}/07_Textures/Wood/wood_floor_worn/wood_floor_worn_diff_2k.png",
                $"{ArtBase}/07_Textures/Wood/wood_floor_worn/wood_floor_worn_nor_gl_2k.png",
                null,
                $"{ArtBase}/07_Textures/Wood/wood_floor_worn/wood_floor_worn_ao_2k.png",
                new Color(0.72f, 0.56f, 0.42f), 0f, 0.22f, new Vector2(3f, 3f),
                null, $"{ArtBase}/07_Textures/Wood/WoodFloor064/WoodFloor064_2K-PNG_NormalGL.png", new Vector2(1.5f, 1.5f), 1.15f);

            dict["WoodFloorLobby"] = MakeUrpMaterial("MAT_LobbyWoodFloor",
                $"{ArtBase}/07_Textures/Wood/WoodFloor064/WoodFloor064_2K-PNG_Color.png",
                $"{ArtBase}/07_Textures/Wood/WoodFloor064/WoodFloor064_2K-PNG_NormalGL.png",
                null,
                $"{ArtBase}/07_Textures/Wood/WoodFloor064/WoodFloor064_2K-PNG_AmbientOcclusion.png",
                new Color(0.70f, 0.54f, 0.40f), 0f, 0.22f, new Vector2(5f, 7f),
                null, $"{ArtBase}/07_Textures/Wood/wood_floor_worn/wood_floor_worn_nor_gl_2k.png", new Vector2(2f, 2f), 1.1f);

            dict["StairPlanks"] = MakeUrpMaterial("MAT_StairPlanks",
                $"{ArtBase}/07_Textures/Wood/stair_planks/stair_planks_diff_2k.png",
                $"{ArtBase}/07_Textures/Wood/stair_planks/stair_planks_nor_gl_2k.png",
                null,
                $"{ArtBase}/07_Textures/Wood/stair_planks/stair_planks_ao_2k.png",
                new Color(0.58f, 0.46f, 0.36f), 0f, 0.26f, new Vector2(2f, 0.45f),
                null, null, Vector2.one, 1.2f);

            dict["Wallpaper"] = MakeUrpMaterial("MAT_AgedWallpaper",
                $"{ArtBase}/07_Textures/Walls/decrepit_wallpaper/decrepit_wallpaper_diff_2k.png",
                $"{ArtBase}/07_Textures/Walls/decrepit_wallpaper/decrepit_wallpaper_nor_gl_2k.png",
                null,
                $"{ArtBase}/07_Textures/Walls/decrepit_wallpaper/decrepit_wallpaper_ao_2k.png",
                new Color(0.67f, 0.60f, 0.45f), 0f, 0.17f, new Vector2(3.2f, 1.6f),
                $"{ArtBase}/07_Textures/Walls/Wallpaper001B/Wallpaper001B_2K-PNG_Color.png",
                $"{ArtBase}/07_Textures/Walls/Wallpaper001B/Wallpaper001B_2K-PNG_NormalGL.png", new Vector2(1.5f, 1f), 1.15f);

            dict["WallpaperLobbyLong"] = MakeUrpMaterial("MAT_LobbyLongWallpaper",
                $"{ArtBase}/07_Textures/Walls/decrepit_wallpaper/decrepit_wallpaper_diff_2k.png",
                $"{ArtBase}/07_Textures/Walls/decrepit_wallpaper/decrepit_wallpaper_nor_gl_2k.png",
                null,
                $"{ArtBase}/07_Textures/Walls/decrepit_wallpaper/decrepit_wallpaper_ao_2k.png",
                new Color(0.68f, 0.61f, 0.46f), 0f, 0.17f, new Vector2(7f, 1.6f),
                $"{ArtBase}/07_Textures/Walls/Wallpaper001B/Wallpaper001B_2K-PNG_Color.png",
                $"{ArtBase}/07_Textures/Walls/Wallpaper001B/Wallpaper001B_2K-PNG_NormalGL.png", new Vector2(1.5f, 1f), 1.15f);

            dict["WallpaperRoom"] = MakeUrpMaterial("MAT_RoomWallpaper",
                $"{ArtBase}/07_Textures/Walls/Wallpaper001B/Wallpaper001B_2K-PNG_Color.png",
                $"{ArtBase}/07_Textures/Walls/Wallpaper001B/Wallpaper001B_2K-PNG_NormalGL.png",
                null, null,
                new Color(0.65f, 0.59f, 0.45f), 0f, 0.18f, new Vector2(3f, 1.5f),
                $"{ArtBase}/07_Textures/Walls/decrepit_wallpaper/decrepit_wallpaper_diff_2k.png",
                $"{ArtBase}/07_Textures/Walls/decrepit_wallpaper/decrepit_wallpaper_nor_gl_2k.png", Vector2.one, 1.1f);

            dict["MoldWallpaper"] = MakeUrpMaterial("MAT_MoldWallpaper",
                $"{ArtBase}/07_Textures/Walls/Wallpaper002C/Wallpaper002C_2K-PNG_Color.png",
                $"{ArtBase}/07_Textures/Walls/Wallpaper002C/Wallpaper002C_2K-PNG_NormalGL.png",
                null,
                $"{ArtBase}/07_Textures/Walls/worn_cracked_plaster/worn_cracked_plaster_ao_2k.png",
                new Color(0.55f, 0.55f, 0.40f), 0f, 0.16f, new Vector2(3f, 1.6f),
                null, $"{ArtBase}/07_Textures/Walls/worn_cracked_plaster/worn_cracked_plaster_nor_gl_2k.png", Vector2.one, 1.2f);

            dict["Plaster"] = MakeUrpMaterial("MAT_DamagedPlaster",
                $"{ArtBase}/07_Textures/Walls/peeling_painted_wall/peeling_painted_wall_diff_2k.png",
                $"{ArtBase}/07_Textures/Walls/peeling_painted_wall/peeling_painted_wall_nor_gl_2k.png",
                null,
                $"{ArtBase}/07_Textures/Walls/peeling_painted_wall/peeling_painted_wall_ao_2k.png",
                new Color(0.58f, 0.52f, 0.42f), 0f, 0.15f, new Vector2(4f, 2f),
                null, $"{ArtBase}/07_Textures/Walls/worn_cracked_plaster/worn_cracked_plaster_nor_gl_2k.png", Vector2.one, 1.2f);

            dict["Ceiling"] = MakeUrpMaterial("MAT_WaterStainedCeiling",
                $"{ArtBase}/07_Textures/Walls/ceiling_interior/ceiling_interior_diff_2k.png",
                $"{ArtBase}/07_Textures/Walls/ceiling_interior/ceiling_interior_nor_gl_2k.png",
                null,
                $"{ArtBase}/07_Textures/Walls/ceiling_interior/ceiling_interior_ao_2k.png",
                new Color(0.56f, 0.53f, 0.46f), 0f, 0.14f, new Vector2(2.4f, 3f),
                $"{ArtBase}/07_Textures/Walls/damaged_plaster/damaged_plaster_diff_2k.png",
                $"{ArtBase}/07_Textures/Walls/damaged_plaster/damaged_plaster_nor_gl_2k.png", Vector2.one, 1.15f);

            dict["CeilingLobby"] = MakeUrpMaterial("MAT_LobbyCeiling",
                $"{ArtBase}/07_Textures/Walls/ceiling_interior/ceiling_interior_diff_2k.png",
                $"{ArtBase}/07_Textures/Walls/ceiling_interior/ceiling_interior_nor_gl_2k.png",
                null,
                $"{ArtBase}/07_Textures/Walls/ceiling_interior/ceiling_interior_ao_2k.png",
                new Color(0.56f, 0.53f, 0.46f), 0f, 0.14f, new Vector2(5f, 7f),
                $"{ArtBase}/07_Textures/Walls/damaged_plaster/damaged_plaster_diff_2k.png",
                $"{ArtBase}/07_Textures/Walls/damaged_plaster/damaged_plaster_nor_gl_2k.png", Vector2.one, 1.15f);

            dict["Brass"] = MakeUrpMaterial("MAT_BrushedBrass",
                $"{ArtBase}/07_Textures/Metal/Metal008/Metal008_2K-PNG_Color.png",
                $"{ArtBase}/07_Textures/Metal/Metal008/Metal008_2K-PNG_NormalGL.png",
                $"{ArtBase}/07_Textures/Metal/Metal008/Metal008_2K-PNG_Metalness.png",
                $"{ArtBase}/07_Textures/Metal/rusty_metal_02/rusty_metal_02_ao_2k.png",
                new Color(0.86f, 0.68f, 0.34f), 0.58f, 0.50f, Vector2.one,
                null, $"{ArtBase}/07_Textures/Metal/rusty_metal_02/rusty_metal_02_nor_gl_2k.png", new Vector2(2f, 2f), 1.0f);

            dict["ElevatorGate"] = MakeUrpMaterial("MAT_ElevatorGateMetal",
                $"{ArtBase}/07_Textures/Metal/Metal047B/Metal047B_2K-PNG_Color.png",
                $"{ArtBase}/07_Textures/Metal/Metal047B/Metal047B_2K-PNG_NormalGL.png",
                $"{ArtBase}/07_Textures/Metal/Metal047B/Metal047B_2K-PNG_Metalness.png",
                $"{ArtBase}/07_Textures/Metal/rusty_metal_02/rusty_metal_02_ao_2k.png",
                new Color(0.72f, 0.65f, 0.55f), 0.52f, 0.44f, Vector2.one,
                null, $"{ArtBase}/07_Textures/Metal/rusty_metal_02/rusty_metal_02_nor_gl_2k.png", new Vector2(1.5f, 1.5f), 1.1f);

            dict["Steel"] = MakeUrpMaterial("MAT_ScratchedSteel",
                $"{ArtBase}/07_Textures/Metal/Metal041B/Metal041B_2K-PNG_Color.png",
                $"{ArtBase}/07_Textures/Metal/Metal041B/Metal041B_2K-PNG_NormalGL.png",
                $"{ArtBase}/07_Textures/Metal/Metal041B/Metal041B_2K-PNG_Metalness.png",
                $"{ArtBase}/07_Textures/Metal/rust_coarse_01/rust_coarse_01_ao_2k.png",
                new Color(0.50f, 0.50f, 0.48f), 0.84f, 0.38f, Vector2.one,
                null, $"{ArtBase}/07_Textures/Metal/rust_coarse_01/rust_coarse_01_nor_gl_2k.png", new Vector2(2f, 2f), 1.0f);

            dict["Mirror"] = MakeUrpMaterial("MAT_AgedMirror", null, null, null, null,
                new Color(0.56f, 0.60f, 0.57f), 0.96f, 0.90f, Vector2.one);

            dict["DarkWoodTrim"] = MakeUrpMaterial("MAT_DarkWoodTrim",
                $"{ArtBase}/07_Textures/Wood/Wood051/Wood051_2K-PNG_Color.png",
                $"{ArtBase}/07_Textures/Wood/Wood051/Wood051_2K-PNG_NormalGL.png",
                null,
                $"{ArtBase}/07_Textures/Wood/wood_peeling_paint_weathered/wood_peeling_paint_weathered_ao_2k.png",
                new Color(0.54f, 0.38f, 0.24f), 0f, 0.24f, new Vector2(2f, 1f),
                null, $"{ArtBase}/07_Textures/Wood/Wood098/Wood098_2K-PNG_NormalGL.png", new Vector2(2f, 1f), 1.1f);

            dict["AtticWood"] = MakeUrpMaterial("MAT_AtticWood",
                $"{ArtBase}/07_Textures/Wood/stair_planks/stair_planks_diff_2k.png",
                $"{ArtBase}/07_Textures/Wood/stair_planks/stair_planks_nor_gl_2k.png",
                null,
                $"{ArtBase}/07_Textures/Wood/stair_planks/stair_planks_ao_2k.png",
                new Color(0.54f, 0.45f, 0.36f), 0f, 0.22f, new Vector2(4f, 4f),
                null, $"{ArtBase}/07_Textures/Wood/burned_ground_01/burned_ground_01_nor_gl_2k.png", new Vector2(2f, 2f), 1.1f);

            Material fluo = MakeUrpMaterial("MAT_FluorescentEmissive", null, null, null, null,
                new Color(0.95f, 0.86f, 0.56f), 0f, 0.78f, Vector2.one);
            fluo.EnableKeyword("_EMISSION");
            fluo.SetColor("_EmissionColor", new Color(0.96f, 0.84f, 0.48f) * 2.15f);
            EditorUtility.SetDirty(fluo);
            dict["Fluorescent"] = fluo;

            dict["WaterStain"] = MakeTransparentOverlayMaterial("MAT_WaterStainDecal",
                $"{ArtBase}/09_VFX/Particles/Kenney_Particle_Pack/PNG (Transparent)/smoke_07.png",
                new Color(0.14f, 0.11f, 0.08f, 0.36f), false);

            dict["HazeBeam"] = MakeTransparentOverlayMaterial("MAT_VolumetricHaze",
                $"{ArtBase}/09_VFX/Particles/Kenney_Particle_Pack/PNG (Transparent)/light_01.png",
                new Color(0.96f, 0.84f, 0.50f, 0.045f), true);

            dict["DustParticle"] = MakeParticleMaterial("MAT_DustMotes",
                $"{ArtBase}/09_VFX/Particles/Kenney_Particle_Pack/PNG (Transparent)/circle_05.png",
                new Color(0.94f, 0.85f, 0.64f, 0.14f));

            dict["WomanLamp"] = MakeUrpMaterial("MAT_Story_WomanWithLamp",
                $"{ArtBase}/04_Story_Props/Paintings/Canvases_Placeholder/Woman_With_Lamp_Placeholder.png",
                null, null, null, Color.white, 0f, 0.3f, Vector2.one);
            dict["DanielPortrait"] = MakeUrpMaterial("MAT_Story_DanielPortrait",
                $"{ArtBase}/04_Story_Props/Paintings/Canvases_Placeholder/Daniel_Reyes_Portrait_Placeholder.png",
                null, null, null, Color.white, 0f, 0.55f, Vector2.one);
            dict["IncidentReport"] = MakeUrpMaterial("MAT_Story_IncidentReport",
                $"{ArtBase}/04_Story_Props/Incident_Reports/Papers_Placeholder/Incident_Report_Claim_4471M.png",
                null, null, null, Color.white, 0f, 0.2f, Vector2.one);
            dict["NoticePaper"] = MakeUrpMaterial("MAT_Story_NoticePaper",
                $"{ArtBase}/04_Story_Props/Incident_Reports/Papers_Placeholder/Incident_Report_Claim_4471M.png",
                null, null, null, new Color(0.84f, 0.78f, 0.62f), 0f, 0.18f, Vector2.one);
            dict["BrassPlate"] = MakeUrpMaterial("MAT_Story_BrassPlate",
                $"{ArtBase}/04_Story_Props/Noticeboard/Brass_Counter_Plate_Placeholder/Brass_Plate_Loop_1.png",
                null, null, null, new Color(0.88f, 0.82f, 0.70f), 0.72f, 0.46f, Vector2.one);

            foreach (string num in new[] { "210", "212", "214", "216" })
            {
                dict[$"Plaque_{num}"] = MakeUrpMaterial($"MAT_Plaque_{num}",
                    $"{ArtBase}/04_Story_Props/Room_Numbers/Plaques_Placeholder/Plaque_{num}.png",
                    null, null, null, new Color(0.90f, 0.86f, 0.76f), 0.62f, 0.45f, Vector2.one);
            }

            return dict;
        }

        private static Material MakeUrpMaterial(string matName, string albedoPath, string normalPath, string metalPath, string aoPath,
            Color tint, float metallic, float smoothness, Vector2 tiling,
            string detailAlbedoPath = null, string detailNormalPath = null, Vector2? detailTiling = null, float bumpScale = 1.0f)
        {
            string path = $"{MatRoot}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = Shader.Find("Universal Render Pipeline/Lit");
            }

            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetTextureScale("_BaseMap", tiling);

            if (!string.IsNullOrEmpty(albedoPath))
            {
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
                if (tex != null) mat.SetTexture("_BaseMap", tex);
            }
            if (!string.IsNullOrEmpty(normalPath))
            {
                EnsureNormalMapType(normalPath);
                Texture2D nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                if (nrm != null)
                {
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetTexture("_BumpMap", nrm);
                    mat.SetFloat("_BumpScale", bumpScale);
                }
            }
            if (!string.IsNullOrEmpty(metalPath))
            {
                Texture2D mt = AssetDatabase.LoadAssetAtPath<Texture2D>(metalPath);
                if (mt != null)
                {
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    mat.SetTexture("_MetallicGlossMap", mt);
                }
            }
            if (!string.IsNullOrEmpty(aoPath))
            {
                Texture2D ao = AssetDatabase.LoadAssetAtPath<Texture2D>(aoPath);
                if (ao != null)
                {
                    mat.SetTexture("_OcclusionMap", ao);
                    mat.SetFloat("_OcclusionStrength", 0.75f);
                }
            }
            if (!string.IsNullOrEmpty(detailAlbedoPath) || !string.IsNullOrEmpty(detailNormalPath))
            {
                mat.EnableKeyword("_DETAIL_MULX2");
                if (!string.IsNullOrEmpty(detailAlbedoPath))
                {
                    Texture2D da = AssetDatabase.LoadAssetAtPath<Texture2D>(detailAlbedoPath);
                    if (da != null) mat.SetTexture("_DetailAlbedoMap", da);
                }
                if (!string.IsNullOrEmpty(detailNormalPath))
                {
                    EnsureNormalMapType(detailNormalPath);
                    Texture2D dn = AssetDatabase.LoadAssetAtPath<Texture2D>(detailNormalPath);
                    if (dn != null)
                    {
                        mat.SetTexture("_DetailNormalMap", dn);
                        mat.SetFloat("_DetailNormalMapScale", 0.45f);
                    }
                }
                if (detailTiling.HasValue)
                {
                    mat.SetTextureScale("_DetailAlbedoMap", detailTiling.Value);
                }
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeTransparentOverlayMaterial(string matName, string texPath, Color tint, bool additive)
        {
            string path = $"{MatRoot}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = sh;
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Cull", 0f);
            mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3000;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetColor("_BaseColor", tint);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeParticleMaterial(string matName, string texPath, Color tint)
        {
            string path = $"{MatRoot}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = sh;
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.One);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3000;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetColor("_BaseColor", tint);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureNormalMapType(string assetPath)
        {
            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.NormalMap)
            {
                imp.textureType = TextureImporterType.NormalMap;
                imp.SaveAndReimport();
            }
        }

        private static GameObject BuildPlayerPrefab()
        {
            GameObject root = new GameObject("PF_Player");
            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.34f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.38f;
            cc.slopeLimit = 50f;

            root.AddComponent<AudioSource>();
            var fpc = root.AddComponent<FirstPersonController>();
            var inter = root.AddComponent<PlayerInteraction>();

            GameObject pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1.62f, 0f);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(pivot.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 120f;
            cam.fieldOfView = 62f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            GameObject fillGo = new GameObject("PlayerFillLight");
            fillGo.transform.SetParent(camGo.transform, false);
            var fillLight = fillGo.AddComponent<Light>();
            fillLight.type = LightType.Spot;
            fillLight.color = new Color(0.98f, 0.88f, 0.68f);
            fillLight.intensity = 1.25f;
            fillLight.range = 10f;
            fillLight.spotAngle = 52f;
            fillLight.innerSpotAngle = 22f;
            fillLight.shadows = LightShadows.None;

            GameObject canvasGo = new GameObject("PlayerHUD");
            canvasGo.transform.SetParent(root.transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<CanvasScaler>();
            canvasGo.AddComponent<GraphicRaycaster>();

            Text promptText = CreateHudText(canvasGo.transform, "PromptText", new Vector2(0.5f, 0.42f), 20, new Color(0.95f, 0.90f, 0.75f));
            Text toastText = CreateHudText(canvasGo.transform, "ToastText", new Vector2(0.5f, 0.14f), 18, new Color(0.92f, 0.87f, 0.74f));
            Text crosshair = CreateHudText(canvasGo.transform, "Crosshair", new Vector2(0.5f, 0.5f), 18, new Color(1f, 1f, 1f, 0.55f));
            crosshair.text = "+";

            var soFpc = new SerializedObject(fpc);
            soFpc.FindProperty("cameraPivot").objectReferenceValue = pivot.transform;
            AssignClipArray(soFpc.FindProperty("carpetClips"), new[]
            {
                $"{ArtBase}/08_Audio/Footsteps/Footsteps_Leather_Cloth/footsteps/step_cloth1.ogg",
                $"{ArtBase}/08_Audio/Footsteps/Footsteps_Leather_Cloth/footsteps/step_cloth2.ogg",
                $"{ArtBase}/08_Audio/Footsteps/Footsteps_Leather_Cloth/footsteps/step_cloth3.ogg",
                $"{ArtBase}/08_Audio/Footsteps/Footsteps_Leather_Cloth/footsteps/step_cloth4.ogg"
            });
            AssignClipArray(soFpc.FindProperty("woodClips"), new[]
            {
                $"{ArtBase}/08_Audio/Footsteps/OGA_Wood_Stone_Steps/wood01.ogg",
                $"{ArtBase}/08_Audio/Footsteps/OGA_Wood_Stone_Steps/wood02.ogg",
                $"{ArtBase}/08_Audio/Footsteps/OGA_Wood_Stone_Steps/wood03.ogg"
            });
            AssignClipArray(soFpc.FindProperty("stoneClips"), new[]
            {
                $"{ArtBase}/08_Audio/Footsteps/OGA_Wood_Stone_Steps/stone01.ogg",
                $"{ArtBase}/08_Audio/Footsteps/Kenney_RPG_Audio/Audio/footstep05.ogg",
                $"{ArtBase}/08_Audio/Footsteps/Kenney_RPG_Audio/Audio/footstep06.ogg"
            });
            AssignClipArray(soFpc.FindProperty("metalClips"), new[]
            {
                $"{ArtBase}/08_Audio/Footsteps/Footsteps_Leather_Cloth/footsteps/step_metal.ogg",
                $"{ArtBase}/08_Audio/Footsteps/Footsteps_Leather_Cloth/footsteps/step_metal (2).ogg"
            });
            soFpc.ApplyModifiedPropertiesWithoutUndo();

            var soInt = new SerializedObject(inter);
            soInt.FindProperty("playerCamera").objectReferenceValue = cam;
            soInt.FindProperty("promptLabel").objectReferenceValue = promptText;
            soInt.FindProperty("statusToastLabel").objectReferenceValue = toastText;
            soInt.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabRoot}/PF_Player.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Text CreateHudText(Transform parent, string name, Vector2 anchor, int fontSize, Color col)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.sizeDelta = new Vector2(720f, 80f);
            rt.anchoredPosition = Vector2.zero;

            var txt = go.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = fontSize;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = col;
            txt.text = string.Empty;
            return txt;
        }

        private static void AssignClipArray(SerializedProperty prop, string[] paths)
        {
            prop.arraySize = paths.Length;
            for (int i = 0; i < paths.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(paths[i]);
            }
        }

        private static GameObject BuildDoorPrefab(Dictionary<string, Material> mats)
        {
            GameObject root = new GameObject("PF_HotelDoor");
            CreateBox(root.transform, "Frame_Left", new Vector3(-0.62f, 1.18f, 0f), new Vector3(0.08f, 2.36f, 0.22f), mats["DarkWoodTrim"], true, false);
            CreateBox(root.transform, "Frame_Right", new Vector3(0.62f, 1.18f, 0f), new Vector3(0.08f, 2.36f, 0.22f), mats["DarkWoodTrim"], true, false);
            CreateBox(root.transform, "Frame_Top", new Vector3(0f, 2.34f, 0f), new Vector3(1.32f, 0.08f, 0.22f), mats["DarkWoodTrim"], true, false);

            GameObject pivot = new GameObject("HingePivot");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(-0.56f, 0f, 0f);

            GameObject leaf = CreateBox(pivot.transform, "DoorLeaf", new Vector3(0.56f, 1.14f, 0f), new Vector3(1.12f, 2.28f, 0.06f), mats["DarkWoodTrim"], true, false);
            CreateBox(leaf.transform, "Handle_Front", new Vector3(0.45f, -0.1f, -0.05f), new Vector3(0.12f, 0.04f, 0.05f), mats["Brass"], false, false);
            CreateBox(leaf.transform, "Handle_Back", new Vector3(0.45f, -0.1f, 0.05f), new Vector3(0.12f, 0.04f, 0.05f), mats["Brass"], false, false);

            var door = root.AddComponent<InteractableDoor>();
            var so = new SerializedObject(door);
            so.FindProperty("hingePivot").objectReferenceValue = pivot.transform;
            so.FindProperty("openClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{ArtBase}/08_Audio/Footsteps/Kenney_RPG_Audio/Audio/doorOpen_1.ogg");
            so.FindProperty("closeClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{ArtBase}/08_Audio/Footsteps/Kenney_RPG_Audio/Audio/doorClose_1.ogg");
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabRoot}/PF_HotelDoor.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildElevatorPrefab(Dictionary<string, Material> mats)
        {
            GameObject root = new GameObject("PF_VintageElevator");

            // Cabin: X = -2.4 to 0, Z = -1.3 to 1.3, Y = 0 to 2.8 (1.36m clear doorway)
            var floor = CreateBox(root.transform, "CabinFloor", new Vector3(-1.2f, -0.25f, 0f), new Vector3(2.4f, 0.5f, 2.6f), mats["WoodFloor"], true, true);
            floor.AddComponent<FootstepSurface>().SetSurfaceType(SurfaceMaterialType.Metal);

            CreateBox(root.transform, "CabinCeiling", new Vector3(-1.2f, 2.85f, 0f), new Vector3(2.4f, 0.1f, 2.6f), mats["Steel"], true, true);
            CreateBox(root.transform, "Wall_Back", new Vector3(-2.35f, 1.4f, 0f), new Vector3(0.1f, 2.8f, 2.6f), mats["DarkWoodTrim"], true, true);
            CreateBox(root.transform, "Wall_South", new Vector3(-1.2f, 1.4f, -1.25f), new Vector3(2.4f, 2.8f, 0.1f), mats["DarkWoodTrim"], true, true);
            CreateBox(root.transform, "Wall_North", new Vector3(-1.2f, 1.4f, 1.25f), new Vector3(2.4f, 2.8f, 0.1f), mats["DarkWoodTrim"], true, true);

            // Interior Mirror, Brass Handrail, and Interior Floor Button Panel
            CreateBox(root.transform, "CabinMirror_Frame", new Vector3(-2.28f, 1.55f, 0f), new Vector3(0.04f, 1.18f, 1.28f), mats["Brass"], false, true);
            CreateBox(root.transform, "CabinMirror_Glass", new Vector3(-2.255f, 1.55f, 0f), new Vector3(0.02f, 1.06f, 1.16f), mats["Mirror"], false, true);
            CreateBox(root.transform, "BrassHandrail_Back", new Vector3(-2.18f, 0.92f, 0f), new Vector3(0.05f, 0.05f, 2.1f), mats["Brass"], false, true);
            CreateBox(root.transform, "BrassHandrail_North", new Vector3(-1.2f, 0.92f, 1.15f), new Vector3(1.9f, 0.05f, 0.05f), mats["Brass"], false, true);
            CreateBox(root.transform, "CabinControlPanel", new Vector3(-0.35f, 1.25f, -1.18f), new Vector3(0.24f, 0.42f, 0.04f), mats["Brass"], true, true);
            CreateBox(root.transform, "CabinBtn_1", new Vector3(-0.35f, 1.32f, -1.15f), new Vector3(0.05f, 0.05f, 0.03f), mats["Fluorescent"], false, true);
            CreateBox(root.transform, "CabinBtn_2", new Vector3(-0.35f, 1.22f, -1.15f), new Vector3(0.05f, 0.05f, 0.03f), mats["Fluorescent"], false, true);

            // Outer Brass Frame Surround & Decorative Oak Pilasters (non-blocking)
            CreateBox(root.transform, "BrassFrame_Left", new Vector3(-0.05f, 1.4f, -1.0f), new Vector3(0.16f, 2.8f, 0.62f), mats["Brass"], true, true);
            CreateBox(root.transform, "BrassFrame_Right", new Vector3(-0.05f, 1.4f, 1.0f), new Vector3(0.16f, 2.8f, 0.62f), mats["Brass"], true, true);
            CreateBox(root.transform, "BrassFrame_Top", new Vector3(-0.05f, 2.55f, 0f), new Vector3(0.16f, 0.5f, 1.4f), mats["Brass"], true, true);
            CreateBox(root.transform, "OakPilaster_Left", new Vector3(0.02f, 1.4f, -1.32f), new Vector3(0.06f, 2.84f, 0.14f), mats["DarkWoodTrim"], false, true);
            CreateBox(root.transform, "OakPilaster_Right", new Vector3(0.02f, 1.4f, 1.32f), new Vector3(0.06f, 2.84f, 0.14f), mats["DarkWoodTrim"], false, true);
            CreateBox(root.transform, "OakCornice_Header", new Vector3(0.03f, 2.84f, 0f), new Vector3(0.08f, 0.12f, 2.82f), mats["DarkWoodTrim"], false, true);
            CreateBox(root.transform, "BrassThresholdSill", new Vector3(0f, 0.004f, 0f), new Vector3(0.22f, 0.008f, 1.36f), mats["Brass"], false, true);

            // Brass Counter Plate (Loop 1)
            CreateBox(root.transform, "BrassCounterPlate", new Vector3(0.04f, 2.55f, 0f), new Vector3(0.02f, 0.34f, 0.34f), mats["BrassPlate"], false, true);

            // Sliding Gate Doors (Left at -0.34 slides to -1.02; Right at +0.34 slides to +1.02)
            GameObject leftDoor = CreateBox(root.transform, "GateDoor_Left", new Vector3(-0.04f, 1.15f, -0.34f), new Vector3(0.05f, 2.3f, 0.68f), mats["ElevatorGate"], true, false);
            GameObject rightDoor = CreateBox(root.transform, "GateDoor_Right", new Vector3(-0.04f, 1.15f, 0.34f), new Vector3(0.05f, 2.3f, 0.68f), mats["ElevatorGate"], true, false);

            // Call Button Panel on lobby wall side of frame
            GameObject btn = CreateBox(root.transform, "CallButtonPanel", new Vector3(0.05f, 1.25f, -0.95f), new Vector3(0.06f, 0.28f, 0.16f), mats["Brass"], true, false);
            CreateBox(btn.transform, "CallButtonGlow", new Vector3(0.03f, 0f, 0f), new Vector3(0.02f, 0.05f, 0.05f), mats["Fluorescent"], false, false);

            GameObject lightGo = new GameObject("CabinLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(-1.2f, 2.65f, 0f);
            Light cabLight = lightGo.AddComponent<Light>();
            cabLight.type = LightType.Point;
            cabLight.color = new Color(1.0f, 0.85f, 0.55f);
            cabLight.intensity = 1.4f;
            cabLight.range = 5.5f;
            cabLight.shadows = LightShadows.None;

            var elev = btn.AddComponent<InteractableElevator>();
            var so = new SerializedObject(elev);
            so.FindProperty("leftDoor").objectReferenceValue = leftDoor.transform;
            so.FindProperty("rightDoor").objectReferenceValue = rightDoor.transform;
            so.FindProperty("cabinLight").objectReferenceValue = cabLight;
            so.FindProperty("bellDingClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{ArtBase}/08_Audio/Elevator/OGA_Elevator_Ding/elevatording_0.ogg");
            so.FindProperty("doorSlideClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{ArtBase}/08_Audio/Elevator/OGA_Old_Elevator_Door/old_elevator_door.mp3");
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabRoot}/PF_VintageElevator.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildCorridorSegmentPrefab(Dictionary<string, Material> mats)
        {
            GameObject root = new GameObject("PF_CorridorSegment_6m");

            var floor = CreateBox(root.transform, "CorridorFloor", new Vector3(0f, -0.25f, 3f), new Vector3(4.5f, 0.5f, 6f), mats["Carpet"], true, true);
            floor.AddComponent<FootstepSurface>().SetSurfaceType(SurfaceMaterialType.Carpet);

            CreateBox(root.transform, "CorridorCeiling", new Vector3(0f, 3.45f, 3f), new Vector3(4.5f, 0.1f, 6f), mats["Ceiling"], true, true);
            CreateBox(root.transform, "Wall_West", new Vector3(-2.3f, 1.7f, 3f), new Vector3(0.1f, 3.4f, 6f), mats["Wallpaper"], true, true);
            CreateBox(root.transform, "Wall_East", new Vector3(2.3f, 1.7f, 3f), new Vector3(0.1f, 3.4f, 6f), mats["Wallpaper"], true, true);
            CreateBox(root.transform, "Trim_West", new Vector3(-2.22f, 0.45f, 3f), new Vector3(0.06f, 0.9f, 6f), mats["DarkWoodTrim"], false, true);
            CreateBox(root.transform, "Trim_East", new Vector3(2.22f, 0.45f, 3f), new Vector3(0.06f, 0.9f, 6f), mats["DarkWoodTrim"], false, true);
            CreateBox(root.transform, "ChairRail_West", new Vector3(-2.21f, 0.92f, 3f), new Vector3(0.08f, 0.05f, 6f), mats["DarkWoodTrim"], false, true);
            CreateBox(root.transform, "ChairRail_East", new Vector3(2.21f, 0.92f, 3f), new Vector3(0.08f, 0.05f, 6f), mats["DarkWoodTrim"], false, true);

            // Clean modular fluorescent fixture housing + emissive tube + subtle volumetric light haze
            CreateBox(root.transform, "FluorescentHousing", new Vector3(0f, 3.36f, 3f), new Vector3(0.28f, 0.08f, 1.35f), mats["Steel"], false, true);
            CreateBox(root.transform, "FluorescentTube", new Vector3(0f, 3.31f, 3f), new Vector3(0.18f, 0.04f, 1.24f), mats["Fluorescent"], false, true);
            AddHazeQuad(root.transform, "FluorescentHaze_X", new Vector3(0f, 2.35f, 3f), new Vector3(2.0f, 1.9f, 1f), Vector3.zero, mats["HazeBeam"]);
            AddHazeQuad(root.transform, "FluorescentHaze_Z", new Vector3(0f, 2.35f, 3f), new Vector3(2.0f, 1.9f, 1f), new Vector3(0f, 90f, 0f), mats["HazeBeam"]);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabRoot}/PF_CorridorSegment_6m.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildStaircasePrefab(Dictionary<string, Material> mats)
        {
            // 16 steps climbing +Z from (0,0,0) to (0, 3.6m, 7.2m), width 3.6m (X: -1.8 to +1.8)
            GameObject root = new GameObject("PF_Staircase_16Steps");
            const int stepCount = 16;
            const float stepRise = 0.225f;
            const float stepRun = 0.45f;
            const float stairWidth = 3.6f;

            for (int i = 0; i < stepCount; i++)
            {
                float y = (i + 0.5f) * stepRise;
                float z = (i + 0.5f) * stepRun;
                var step = CreateBox(root.transform, $"Step_{i + 1:00}", new Vector3(0f, y, z), new Vector3(stairWidth, stepRise, stepRun), mats["StairPlanks"], true, true);
                step.AddComponent<FootstepSurface>().SetSurfaceType(SurfaceMaterialType.Wood);
                CreateBox(root.transform, $"StepNosing_{i + 1:00}", new Vector3(0f, (i + 1) * stepRise - 0.008f, i * stepRun + 0.015f),
                    new Vector3(stairWidth, 0.016f, 0.03f), mats["Brass"], false, true);
            }

            // Solid underside soffit & full height side walls (overlap slightly for zero seams)
            CreateBox(root.transform, "StairWall_West", new Vector3(-1.85f, 3.45f, 3.6f), new Vector3(0.1f, 6.9f, 7.4f), mats["MoldWallpaper"], true, true);
            CreateBox(root.transform, "StairWall_East", new Vector3(1.85f, 3.45f, 3.6f), new Vector3(0.1f, 6.9f, 7.4f), mats["MoldWallpaper"], true, true);
            CreateBox(root.transform, "StairCeiling", new Vector3(0f, 6.95f, 3.6f), new Vector3(3.8f, 0.1f, 7.4f), mats["Ceiling"], true, true);

            // Handrail accents + vertical newel posts
            CreateBox(root.transform, "Handrail_West", new Vector3(-1.70f, 2.55f, 3.6f), new Vector3(0.06f, 0.08f, 7.6f), mats["DarkWoodTrim"], false, true)
                .transform.localRotation = Quaternion.Euler(-26.56f, 0f, 0f);
            CreateBox(root.transform, "Handrail_East", new Vector3(1.70f, 2.55f, 3.6f), new Vector3(0.06f, 0.08f, 7.6f), mats["DarkWoodTrim"], false, true)
                .transform.localRotation = Quaternion.Euler(-26.56f, 0f, 0f);
            CreateBox(root.transform, "Newel_West_Bot", new Vector3(-1.70f, 0.55f, 0.2f), new Vector3(0.09f, 0.95f, 0.09f), mats["DarkWoodTrim"], false, true);
            CreateBox(root.transform, "Newel_East_Bot", new Vector3(1.70f, 0.55f, 0.2f), new Vector3(0.09f, 0.95f, 0.09f), mats["DarkWoodTrim"], false, true);
            CreateBox(root.transform, "Newel_West_Top", new Vector3(-1.70f, 4.05f, 7.0f), new Vector3(0.09f, 0.95f, 0.09f), mats["DarkWoodTrim"], false, true);
            CreateBox(root.transform, "Newel_East_Top", new Vector3(1.70f, 4.05f, 7.0f), new Vector3(0.09f, 0.95f, 0.09f), mats["DarkWoodTrim"], false, true);

            // Caged sconce has child0 rot=(270,0,0), so native Y is up; mount cleanly on West stairwell wall
            PlaceModelLocal($"{ArtBase}/01_Environment/Hotel_Corridor/industrial_caged_sconce/industrial_caged_sconce_2k.fbx",
                root.transform, new Vector3(-1.74f, 3.2f, 3.6f), new Vector3(0f, 90f, 0f), Vector3.zero, 0.42f, false, false);

            GameObject lightGo = new GameObject("StairwellLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 4.7f, 3.6f);
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.95f, 0.76f, 0.46f);
            l.intensity = 3.2f;
            l.range = 11f;
            l.shadows = LightShadows.None;
            l.lightmapBakeType = LightmapBakeType.Baked;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabRoot}/PF_Staircase_16Steps.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildHotelScene(Dictionary<string, Material> mats, GameObject pfPlayer, GameObject pfDoor,
            GameObject pfElevator, GameObject pfCorridorSeg, GameObject pfStaircase)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.085f, 0.074f, 0.058f);
            RenderSettings.reflectionIntensity = 0.16f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.042f, 0.036f, 0.030f);
            RenderSettings.fogDensity = 0.026f;

            GameObject envRoot = new GameObject("--- ENVIRONMENT ---");
            GameObject roomsRoot = new GameObject("--- ROOMS ---");
            GameObject elevRoot = new GameObject("--- ELEVATOR ---");
            GameObject propsRoot = new GameObject("--- PROPS ---");
            GameObject lightingRoot = new GameObject("--- LIGHTING_AND_VFX ---");

            // 1. Hotel Entrance, Reception & Vintage Elevator Lobby (Z: -14 to +2, X: -6 to +6)
            BuildEntranceReceptionLobby(envRoot.transform, elevRoot.transform, propsRoot.transform, lightingRoot.transform, mats, pfElevator);

            // 2. 60-Metre Corridor (Z: +2 to +62, 10 segments x 6m)
            for (int i = 0; i < 10; i++)
            {
                float zStart = 2f + i * 6f;
                if (i == 2 || i == 4 || i == 6 || i == 8)
                {
                    bool doorOnEast = (i == 2 || i == 6);
                    BuildCorridorSegmentWithDoorway(envRoot.transform, mats, zStart, doorOnEast);
                }
                else
                {
                    GameObject seg = (GameObject)PrefabUtility.InstantiatePrefab(pfCorridorSeg);
                    seg.name = $"CorridorSegment_{i + 1:00}";
                    seg.transform.SetParent(envRoot.transform, false);
                    seg.transform.position = new Vector3(0f, 0f, zStart);
                }

                if (i % 2 == 0)
                {
                    // Warm aged 1974 fluorescent falloff; middle fixture #5 subtly dimmer for tension
                    float flInt = (i == 4) ? 1.85f : 3.30f;
                    AddPointLight(lightingRoot.transform, $"CorridorLight_{i + 1:00}", new Vector3(0f, 3.02f, zStart + 3f),
                        new Color(0.96f, 0.83f, 0.50f), flInt, 11.5f, LightShadows.None, LightmapBakeType.Baked);
                }
            }

            // Seal Corridor-to-Staircase junction at Z = 62 (no side slits or overhead gap!)
            GameObject junction = new GameObject("Corridor_Stair_Enclosure");
            junction.transform.SetParent(envRoot.transform, false);
            CreateBox(junction.transform, "Junction_Cheek_West", new Vector3(-2.075f, 3.45f, 62.05f), new Vector3(0.55f, 6.9f, 0.14f), mats["Wallpaper"], true, true);
            CreateBox(junction.transform, "Junction_Cheek_East", new Vector3(2.075f, 3.45f, 62.05f), new Vector3(0.55f, 6.9f, 0.14f), mats["Wallpaper"], true, true);
            CreateBox(junction.transform, "Junction_Header", new Vector3(0f, 5.15f, 62.05f), new Vector3(3.6f, 3.5f, 0.14f), mats["Plaster"], true, true);

            // Corridor dressing props
            BuildCorridorProps(propsRoot.transform, lightingRoot.transform, mats);

            // 3. Rooms 210, 212, 214, 216
            BuildHotelRoom(roomsRoot.transform, lightingRoot.transform, mats, pfDoor, "210", new Vector3(5.3f, 0f, 17f), true, 0);
            BuildHotelRoom(roomsRoot.transform, lightingRoot.transform, mats, pfDoor, "212", new Vector3(-5.3f, 0f, 29f), false, 1);
            BuildHotelRoom(roomsRoot.transform, lightingRoot.transform, mats, pfDoor, "214", new Vector3(5.3f, 0f, 41f), true, 2);
            BuildHotelRoom(roomsRoot.transform, lightingRoot.transform, mats, pfDoor, "216", new Vector3(-5.3f, 0f, 53f), false, 3);

            // 4. 16-Step Staircase (Z: +62 to +69.2)
            GameObject stairs = (GameObject)PrefabUtility.InstantiatePrefab(pfStaircase);
            stairs.name = "Staircase_16Steps";
            stairs.transform.SetParent(envRoot.transform, false);
            stairs.transform.position = new Vector3(0f, 0f, 62f);

            // 5. Completely Enclosed Attic (Z: +69.2 to +81.2, Y: +3.6)
            BuildAttic(envRoot.transform, propsRoot.transform, lightingRoot.transform, mats);

            // 6. Global URP Volume, Ambient Audio & Floating Dust Particles
            BuildPostProcessVolume(lightingRoot.transform);
            AddAmbientAudio(lightingRoot.transform);
            AddDustParticles(lightingRoot.transform, "DustMotes_Lobby", new Vector3(0f, 1.9f, -5.5f), new Vector3(9f, 2.4f, 12f), 40, mats["DustParticle"]);
            AddDustParticles(lightingRoot.transform, "DustMotes_Corridor", new Vector3(0f, 1.8f, 32f), new Vector3(3.4f, 2.4f, 54f), 60, mats["DustParticle"]);
            AddDustParticles(lightingRoot.transform, "DustMotes_Attic", new Vector3(0f, 5.4f, 75.5f), new Vector3(8.5f, 3.0f, 9f), 45, mats["DustParticle"]);

            // 7. Player Spawn at Hotel Entrance facing +Z
            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(pfPlayer);
            player.name = "Player";
            player.transform.position = new Vector3(0f, 0.05f, -11.5f);
            player.transform.rotation = Quaternion.identity;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
        }

        private static void BuildEntranceReceptionLobby(Transform envRoot, Transform elevRoot, Transform propsRoot,
            Transform lightRoot, Dictionary<string, Material> mats, GameObject pfElevator)
        {
            GameObject lobby = new GameObject("Entrance_Reception_Lobby");
            lobby.transform.SetParent(envRoot, false);

            var floor = CreateBox(lobby.transform, "LobbyFloor", new Vector3(0f, -0.25f, -6f), new Vector3(12f, 0.5f, 16f), mats["WoodFloorLobby"], true, true);
            floor.AddComponent<FootstepSurface>().SetSurfaceType(SurfaceMaterialType.Wood);

            var runner = CreateBox(lobby.transform, "LobbyCarpetRunner", new Vector3(0f, 0.005f, -6f), new Vector3(3.4f, 0.01f, 15.8f), mats["CarpetRunner"], true, true);
            runner.AddComponent<FootstepSurface>().SetSurfaceType(SurfaceMaterialType.Carpet);

            CreateBox(lobby.transform, "LobbyCeiling", new Vector3(0f, 3.65f, -6f), new Vector3(12f, 0.1f, 16f), mats["CeilingLobby"], true, true);
            CreateBox(lobby.transform, "Wall_Entrance_South", new Vector3(0f, 1.8f, -14.05f), new Vector3(12f, 3.6f, 0.1f), mats["Plaster"], true, true);
            CreateBox(lobby.transform, "Wall_Lobby_East", new Vector3(6.05f, 1.8f, -6f), new Vector3(0.1f, 3.6f, 16f), mats["WallpaperLobbyLong"], true, true);

            // West Wall split around Elevator opening (Z: -2.3 to +0.3)
            CreateBox(lobby.transform, "Wall_Lobby_West_South", new Vector3(-6.05f, 1.8f, -8.15f), new Vector3(0.1f, 3.6f, 11.7f), mats["WallpaperLobbyLong"], true, true);
            CreateBox(lobby.transform, "Wall_Lobby_West_North", new Vector3(-6.05f, 1.8f, 1.15f), new Vector3(0.1f, 3.6f, 1.7f), mats["Wallpaper"], true, true);
            CreateBox(lobby.transform, "Wall_Lobby_West_AboveElev", new Vector3(-6.05f, 3.2f, -1.0f), new Vector3(0.1f, 0.8f, 2.6f), mats["Wallpaper"], true, true);

            // North Lobby Wall split around 4.5m Corridor opening
            CreateBox(lobby.transform, "Wall_Lobby_North_West", new Vector3(-4.125f, 1.8f, 2.0f), new Vector3(3.75f, 3.6f, 0.12f), mats["Wallpaper"], true, true);
            CreateBox(lobby.transform, "Wall_Lobby_North_East", new Vector3(4.125f, 1.8f, 2.0f), new Vector3(3.75f, 3.6f, 0.12f), mats["Wallpaper"], true, true);
            CreateBox(lobby.transform, "Wall_Lobby_North_Header", new Vector3(0f, 3.5f, 2.0f), new Vector3(4.5f, 0.2f, 0.12f), mats["DarkWoodTrim"], true, true);

            // Subtle ceiling damp/water stain overlays
            AddStainQuad(lobby.transform, "LobbyCeiling_Stain_1", new Vector3(2.8f, 3.595f, -8.2f), new Vector2(2.8f, 2.4f), Quaternion.Euler(-90f, 0f, 0f), mats["WaterStain"]);
            AddStainQuad(lobby.transform, "LobbyCeiling_Stain_2", new Vector3(-3.6f, 3.595f, -2.5f), new Vector2(2.4f, 2.2f), Quaternion.Euler(-90f, 45f, 0f), mats["WaterStain"]);

            // Vintage Elevator Instance + Distinctive Lobby Mat & Flanking Decor
            GameObject elev = (GameObject)PrefabUtility.InstantiatePrefab(pfElevator);
            elev.name = "VintageSovietElevator";
            elev.transform.SetParent(elevRoot, false);
            elev.transform.position = new Vector3(-6.0f, 0f, -1.0f);

            var elevMat = CreateBox(propsRoot, "ElevatorLobbyMat", new Vector3(-4.95f, 0.004f, -1.0f), new Vector3(1.5f, 0.008f, 2.2f), mats["AreaRug"], false, true);
            elevMat.AddComponent<FootstepSurface>().SetSurfaceType(SurfaceMaterialType.Carpet);
            var sideTbl = PlaceModelLocal($"{ArtBase}/03_Furniture/Tables/side_table_tall_01/side_table_tall_01_2k.fbx",
                propsRoot, new Vector3(-5.65f, 0f, -3.1f), Vector3.zero, new Vector3(-90f, 0f, 0f), 0.76f, true, false);
            float sideTopY = sideTbl != null ? CalculateBounds(sideTbl).max.y : 0.76f;
            PlaceModelLocal($"{ArtBase}/03_Furniture/Decorations/brass_vase_01/brass_vase_01_2k.fbx",
                propsRoot, new Vector3(-5.65f, sideTopY, -3.1f), Vector3.zero, new Vector3(-90f, 0f, 0f), 0.42f, false, false);
            PlaceModelLocal($"{ArtBase}/03_Furniture/Decorations/wall_clock/wall_clock_2k.fbx",
                propsRoot, new Vector3(5.96f, 2.25f, -8.5f), new Vector3(0f, -90f, 0f), Vector3.zero, 0.42f, false, false);

            // Reception Desk & Props (East side)
            // desk.fbx has Y=0.80 up; wooden_bookshelf_worn/ArmChair_01 are Z-up noChild -> preRot (-90,0,0)
            var deskGo = PlaceModelLocal($"{ArtBase}/03_Furniture/Reception/Antique_Wooden_Desk/source/desk.fbx",
                propsRoot, new Vector3(4.0f, 0f, -8.5f), new Vector3(0f, -90f, 0f), Vector3.zero, 0.78f, true, false);
            float deskTopY = deskGo != null ? CalculateBounds(deskGo).max.y : 0.78f;

            PlaceModelLocal($"{ArtBase}/03_Furniture/Reception/CashRegister_01/CashRegister_01_2k.fbx",
                propsRoot, new Vector3(3.95f, deskTopY, -9.05f), new Vector3(0f, -90f, 0f), Vector3.zero, 0.35f, false, false);
            PlaceModelLocal($"{ArtBase}/03_Furniture/Decorations/Old_Wall_Telephone_Webster3D/source/Old_Telephone.fbx",
                propsRoot, new Vector3(4.55f, deskTopY, -8.48f), new Vector3(0f, 180f, 0f), Vector3.zero, 0.36f, false, false);
            PlaceModelLocal($"{ArtBase}/04_Story_Props/Incident_Reports/stationery_supplies/stationery_supplies_2k.fbx",
                propsRoot, new Vector3(4.15f, deskTopY, -8.12f), new Vector3(0f, -20f, 0f), Vector3.zero, 0.16f, false, false);
            PlaceModelLocal($"{ArtBase}/04_Story_Props/Incident_Reports/vintage_stapler/vintage_stapler_2k.fbx",
                propsRoot, new Vector3(3.65f, deskTopY, -8.92f), new Vector3(0f, 35f, 0f), Vector3.zero, 0.08f, false, false);
            PlaceModelLocal($"{ArtBase}/03_Furniture/Reception/wooden_bookshelf_worn/wooden_bookshelf_worn_2k.fbx",
                propsRoot, new Vector3(5.68f, 0f, -8.5f), new Vector3(0f, -90f, 0f), new Vector3(-90f, 0f, 0f), 2.1f, true, false);
            // Books placed cleanly onto Reception Bookshelf shelves (sized to fit inside 1.4m shelf width)
            PlaceModelLocal($"{ArtBase}/04_Story_Props/Ledger/book_encyclopedia_set_01/book_encyclopedia_set_01_2k.fbx",
                propsRoot, new Vector3(5.68f, 1.32f, -8.55f), new Vector3(0f, -90f, 0f), Vector3.zero, 0.24f, false, false);
            PlaceModelLocal($"{ArtBase}/04_Story_Props/Ledger/decorative_book_set_01/decorative_book_set_01_2k.fbx",
                propsRoot, new Vector3(5.68f, 0.90f, -8.50f), new Vector3(0f, -90f, 0f), Vector3.zero, 0.14f, false, false);
            PlaceModelLocal($"{ArtBase}/03_Furniture/Chairs/ArmChair_01/ArmChair_01_2k.fbx",
                propsRoot, new Vector3(4.95f, 0f, -8.5f), new Vector3(0f, -90f, 0f), new Vector3(-90f, 0f, 0f), 0.98f, true, false);
            PlaceModelLocal($"{ArtBase}/03_Furniture/Reception/metal_trash_can/metal_trash_can_2k.fbx",
                propsRoot, new Vector3(4.25f, 0f, -6.95f), new Vector3(0f, -15f, 0f), Vector3.zero, 0.45f, true, false);

            // Inspectable Incident Report resting flat on Reception Desk
            GameObject repSheet = CreateBox(propsRoot, "IncidentReport_Claim4471M", new Vector3(3.60f, deskTopY + 0.006f, -8.45f), new Vector3(0.32f, 0.01f, 0.42f), mats["IncidentReport"], true, false);
            var repNote = repSheet.AddComponent<InspectableProp>();
            var soRep = new SerializedObject(repNote);
            soRep.FindProperty("propName").stringValue = "Incident Report (Claim 4471-M)";
            soRep.FindProperty("inspectionMessage").stringValue = "Claim 4471-M: Marrow Point Residences (1974). Investigator: I. Hale. Rule: If something is different, go back.";
            soRep.ApplyModifiedPropertiesWithoutUndo();

            // Lobby Seating & Wall Decor (West & East sides)
            PlaceModelLocal($"{ArtBase}/03_Furniture/Chairs/Sofa_01/Sofa_01_2k.fbx",
                propsRoot, new Vector3(-4.85f, 0f, -8.5f), new Vector3(0f, 90f, 0f), new Vector3(-90f, 0f, 0f), 0.88f, true, false);
            PlaceModelLocal($"{ArtBase}/03_Furniture/Chairs/mid_century_lounge_chair/mid_century_lounge_chair_2k.fbx",
                propsRoot, new Vector3(-3.35f, 0f, -10.2f), new Vector3(0f, 25f, 0f), new Vector3(-90f, 0f, 0f), 0.88f, true, false);
            var coffeeGo = PlaceModelLocal($"{ArtBase}/03_Furniture/Tables/CoffeeTable_01/CoffeeTable_01_2k.fbx",
                propsRoot, new Vector3(-3.35f, 0f, -8.5f), new Vector3(0f, 90f, 0f), new Vector3(-90f, 0f, 0f), 0.46f, true, false);
            float coffeeTopY = coffeeGo != null ? CalculateBounds(coffeeGo).max.y : 0.46f;
            PlaceModelLocal($"{ArtBase}/03_Furniture/Decorations/Vase_Of_Dried_Flowers/source/Dried flowers/driedflowers.fbx",
                propsRoot, new Vector3(-3.35f, coffeeTopY, -8.5f), Vector3.zero, new Vector3(-90f, 0f, 0f), 0.46f, false, false);
            PlaceModelLocal($"{ArtBase}/03_Furniture/Decorations/vintage_suitcase/vintage_suitcase_2k.fbx",
                propsRoot, new Vector3(-2.3f, 0f, -11.8f), new Vector3(0f, 22f, 0f), Vector3.zero, 0.38f, true, false);
            PlaceModelLocal($"{ArtBase}/03_Furniture/Decorations/Victorian_Curtain/source/Curtain_Victorian.fbx",
                propsRoot, new Vector3(-5.82f, 0f, -12.0f), new Vector3(0f, 90f, 0f), new Vector3(-90f, 0f, 0f), 3.1f, false, false);
            PlaceModelLocal($"{ArtBase}/03_Furniture/Decorations/Chandelier_01/Chandelier_01_2k.fbx",
                propsRoot, new Vector3(0f, 2.55f, -7.0f), Vector3.zero, Vector3.zero, 1.0f, false, false);
            PlaceModelLocal($"{ArtBase}/04_Story_Props/Paintings/hanging_picture_frame_02/hanging_picture_frame_02_2k.fbx",
                propsRoot, new Vector3(-5.96f, 1.45f, -8.5f), new Vector3(0f, 90f, 0f), new Vector3(-90f, 0f, 0f), 0.72f, false, false);
            PlaceModelLocal($"{ArtBase}/04_Story_Props/Paintings/hanging_picture_frame_03/hanging_picture_frame_03_2k.fbx",
                propsRoot, new Vector3(5.96f, 1.45f, -4.5f), new Vector3(0f, -90f, 0f), Vector3.zero, 0.72f, false, false);

            // Cork Noticeboard upright on North Lobby Wall (Z = 1.90) + PBR material + 4 legible Quads + 11 deliberate pins
            var board = PlaceModelLocal($"{ArtBase}/04_Story_Props/Noticeboard/Corkboard/source/SM_Bunker_CorkBoard_A/SM_Bunker_CorkBoard_A.fbx",
                propsRoot, new Vector3(-4.0f, 1.15f, 1.90f), new Vector3(0f, 180f, 0f), new Vector3(-90f, 0f, 0f), 1.05f, false, false);
            Material corkMat = NoticeboardRepairEditor.CreateOrUpdateCorkboardMaterial();
            if (board != null && corkMat != null)
            {
                foreach (Renderer r in board.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] boardMats = r.sharedMaterials;
                    for (int m = 0; m < boardMats.Length; m++) boardMats[m] = corkMat;
                    r.sharedMaterials = boardMats;
                }
            }
            var noteDefs = new (string name, Vector3 pos, Vector2 size, float tiltZ, string matName)[]
            {
                ("CorkNote_1", new Vector3(-4.42f, 1.90f, 1.906f), new Vector2(0.30f, 0.30f), 1.8f, "MAT_Story_Notice_Claim4471M.mat"),
                ("CorkNote_2", new Vector3(-4.04f, 1.91f, 1.904f), new Vector2(0.30f, 0.30f), -1.5f, "MAT_Story_Notice_IHale.mat"),
                ("CorkNote_3", new Vector3(-4.40f, 1.56f, 1.905f), new Vector2(0.29f, 0.29f), -2.1f, "MAT_Story_Notice_Elevator.mat"),
                ("CorkNote_4", new Vector3(-4.02f, 1.55f, 1.903f), new Vector2(0.29f, 0.29f), 1.6f, "MAT_Story_Notice_CorridorMemo.mat")
            };
            foreach (var nd in noteDefs)
            {
                GameObject nq = GameObject.CreatePrimitive(PrimitiveType.Quad);
                nq.name = nd.name;
                nq.transform.SetParent(propsRoot, false);
                nq.transform.position = nd.pos;
                nq.transform.rotation = Quaternion.Euler(0f, 0f, nd.tiltZ);
                nq.transform.localScale = new Vector3(nd.size.x, nd.size.y, 1f);
                Collider col = nq.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
                nq.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{MatRoot}/{nd.matName}") ?? mats["NoticePaper"];
                GameObjectUtility.SetStaticEditorFlags(nq, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
            }
            GameObject pinAsset = AssetDatabase.LoadAssetAtPath<GameObject>($"{ArtBase}/04_Story_Props/Noticeboard/Push_Pin/source/Push Pin - Export - Sketchfab.fbx");
            if (pinAsset != null)
            {
                var pinCoords = new Vector3[]
                {
                    new Vector3(-4.53f, 2.02f, 1.932f), new Vector3(-4.30f, 2.02f, 1.932f), new Vector3(-4.30f, 1.78f, 1.932f),
                    new Vector3(-4.16f, 2.03f, 1.930f), new Vector3(-3.92f, 2.02f, 1.930f), new Vector3(-4.15f, 1.79f, 1.930f),
                    new Vector3(-4.51f, 1.67f, 1.931f), new Vector3(-4.29f, 1.68f, 1.931f), new Vector3(-4.28f, 1.45f, 1.931f),
                    new Vector3(-4.13f, 1.66f, 1.929f), new Vector3(-3.90f, 1.67f, 1.929f)
                };
                for (int p = 0; p < pinCoords.Length; p++)
                {
                    GameObject pinGo = (GameObject)PrefabUtility.InstantiatePrefab(pinAsset);
                    pinGo.name = $"CorkPin_{p + 1:00}";
                    pinGo.transform.SetParent(propsRoot, false);
                    pinGo.transform.position = pinCoords[p];
                    pinGo.transform.rotation = Quaternion.Euler(-89f, 0f, 0f);
                    pinGo.transform.localScale = Vector3.one * 0.0042f;
                }
            }

            // Key Hero + Focal Prop Inspection Lighting (mixed/baked balance for shadows + fast FPS)
            AddPointLight(lightRoot, "Lobby_ChandelierLight", new Vector3(0f, 2.55f, -7.0f), new Color(1.0f, 0.80f, 0.46f), 4.6f, 15f, LightShadows.Soft, LightmapBakeType.Mixed);
            AddPointLight(lightRoot, "ReceptionDesk_FocusLight", new Vector3(3.8f, 2.0f, -8.4f), new Color(1.0f, 0.82f, 0.50f), 2.4f, 6.5f, LightShadows.None, LightmapBakeType.Baked);
            AddPointLight(lightRoot, "ElevatorLobby_Light", new Vector3(-4.2f, 2.55f, -1.0f), new Color(0.96f, 0.80f, 0.48f), 3.4f, 9.0f, LightShadows.None, LightmapBakeType.Baked);
            AddPointLight(lightRoot, "Corkboard_WashLight", new Vector3(-3.8f, 2.25f, 0.9f), new Color(0.95f, 0.82f, 0.54f), 1.6f, 5.0f, LightShadows.None, LightmapBakeType.Baked);
        }

        private static void BuildCorridorSegmentWithDoorway(Transform parent, Dictionary<string, Material> mats, float zStart, bool doorOnEast)
        {
            GameObject seg = new GameObject($"CorridorSegment_Door_{zStart:0}");
            seg.transform.SetParent(parent, false);
            seg.transform.position = new Vector3(0f, 0f, zStart);

            var floor = CreateBox(seg.transform, "CorridorFloor", new Vector3(0f, -0.25f, 3f), new Vector3(4.5f, 0.5f, 6f), mats["Carpet"], true, true);
            floor.AddComponent<FootstepSurface>().SetSurfaceType(SurfaceMaterialType.Carpet);
            CreateBox(seg.transform, "CorridorCeiling", new Vector3(0f, 3.45f, 3f), new Vector3(4.5f, 0.1f, 6f), mats["Ceiling"], true, true);

            float solidX = doorOnEast ? -2.3f : 2.3f;
            float doorX = doorOnEast ? 2.3f : -2.3f;

            CreateBox(seg.transform, "Wall_Solid", new Vector3(solidX, 1.7f, 3f), new Vector3(0.1f, 3.4f, 6f), mats["Wallpaper"], true, true);
            CreateBox(seg.transform, "Trim_Solid", new Vector3(doorOnEast ? -2.22f : 2.22f, 0.45f, 3f), new Vector3(0.06f, 0.9f, 6f), mats["DarkWoodTrim"], false, true);
            CreateBox(seg.transform, "ChairRail_Solid", new Vector3(doorOnEast ? -2.21f : 2.21f, 0.92f, 3f), new Vector3(0.08f, 0.05f, 6f), mats["DarkWoodTrim"], false, true);

            CreateBox(seg.transform, "Wall_Door_South", new Vector3(doorX, 1.7f, 1.175f), new Vector3(0.1f, 3.4f, 2.35f), mats["Wallpaper"], true, true);
            CreateBox(seg.transform, "Wall_Door_North", new Vector3(doorX, 1.7f, 4.825f), new Vector3(0.1f, 3.4f, 2.35f), mats["Wallpaper"], true, true);
            CreateBox(seg.transform, "Wall_Door_Header", new Vector3(doorX, 2.875f, 3f), new Vector3(0.1f, 1.05f, 1.3f), mats["Wallpaper"], true, true);

            CreateBox(seg.transform, "FluorescentHousing", new Vector3(0f, 3.36f, 3f), new Vector3(0.28f, 0.08f, 1.35f), mats["Steel"], false, true);
            CreateBox(seg.transform, "FluorescentTube", new Vector3(0f, 3.31f, 3f), new Vector3(0.18f, 0.04f, 1.24f), mats["Fluorescent"], false, true);
            AddHazeQuad(seg.transform, "FluorescentHaze_X", new Vector3(0f, 2.35f, 3f), new Vector3(2.0f, 1.9f, 1f), Vector3.zero, mats["HazeBeam"]);
        }

        private static void BuildCorridorProps(Transform propsRoot, Transform lightRoot, Dictionary<string, Material> mats)
        {
            // Woman with Lamp painting flush on West Corridor Wall (X = -2.25)
            var frame1 = PlaceModelLocal($"{ArtBase}/04_Story_Props/Paintings/fancy_picture_frame_01/fancy_picture_frame_01_2k.fbx",
                propsRoot, new Vector3(-2.22f, 1.30f, 22f), new Vector3(0f, 90f, 0f), Vector3.zero, 0.85f, false, false);
            if (frame1 != null)
            {
                Bounds fb = CalculateBounds(frame1);
                CreateBox(propsRoot, "WomanWithLamp_Canvas", new Vector3(fb.max.x - 0.01f, fb.center.y, fb.center.z),
                    new Vector3(0.015f, fb.size.y * 0.76f, fb.size.z * 0.78f), mats["WomanLamp"], false, true);
            }

            // Additional believable corridor wall art
            PlaceModelLocal($"{ArtBase}/04_Story_Props/Paintings/hanging_picture_frame_02/hanging_picture_frame_02_2k.fbx",
                propsRoot, new Vector3(2.22f, 1.45f, 24.5f), new Vector3(0f, -90f, 0f), new Vector3(-90f, 0f, 0f), 0.70f, false, false);
            PlaceModelLocal($"{ArtBase}/04_Story_Props/Paintings/hanging_picture_frame_03/hanging_picture_frame_03_2k.fbx",
                propsRoot, new Vector3(-2.22f, 1.45f, 47.0f), new Vector3(0f, 90f, 0f), Vector3.zero, 0.70f, false, false);

            // Corridor console table + candleholders + aged book stack (East wall, X = +1.85)
            var console = PlaceModelLocal($"{ArtBase}/03_Furniture/Tables/ClassicConsole_01/ClassicConsole_01_2k.fbx",
                propsRoot, new Vector3(1.85f, 0f, 9.5f), new Vector3(0f, -90f, 0f), new Vector3(-90f, 0f, 0f), 0.82f, true, false);
            float consoleTopY = console != null ? CalculateBounds(console).max.y : 0.82f;
            PlaceModelLocal($"{ArtBase}/03_Furniture/Decorations/brass_candleholders/brass_candleholders_2k.fbx",
                propsRoot, new Vector3(1.85f, consoleTopY, 9.25f), Vector3.zero, Vector3.zero, 0.28f, false, false);
            PlaceModelLocal($"{ArtBase}/04_Story_Props/Ledger/book_encyclopedia_set_01/book_encyclopedia_set_01_2k.fbx",
                propsRoot, new Vector3(1.85f, consoleTopY, 9.85f), new Vector3(0f, -90f, 0f), Vector3.zero, 0.22f, false, false);

            // Subtle corridor ceiling water damage near Z = 25 and Z = 48
            AddStainQuad(propsRoot, "CorridorCeiling_Stain_1", new Vector3(0.6f, 3.395f, 25.0f), new Vector2(1.8f, 2.2f), Quaternion.Euler(-90f, 20f, 0f), mats["WaterStain"]);
            AddStainQuad(propsRoot, "CorridorCeiling_Stain_2", new Vector3(-0.7f, 3.395f, 48.0f), new Vector2(2.0f, 1.8f), Quaternion.Euler(-90f, -35f, 0f), mats["WaterStain"]);

            // Wheelchair upright on corridor floor (West side, Z = 35.5)
            PlaceModelLocal($"{ArtBase}/03_Furniture/Decorations/wheelchair_01/wheelchair_01_2k.fbx",
                propsRoot, new Vector3(-1.55f, 0f, 35.5f), new Vector3(0f, 145f, 0f), new Vector3(-90f, 0f, 0f), 0.95f, true, false);

            // Rusted can upright on floor (Z = 47)
            PlaceModelLocal($"{ArtBase}/03_Furniture/Decorations/can_rusted/can_rusted_2k.fbx",
                propsRoot, new Vector3(1.1f, 0f, 47.0f), new Vector3(0f, 25f, 0f), Vector3.zero, 0.14f, false, false);

            // Wall sconces flush on West wall + warm baked sconce accent lights
            for (float z = 8f; z < 60f; z += 12f)
            {
                PlaceModelLocal($"{ArtBase}/01_Environment/Hotel_Corridor/industrial_wall_sconce/industrial_wall_sconce_2k.fbx",
                    propsRoot, new Vector3(-2.14f, 2.2f, z), new Vector3(0f, 90f, 0f), new Vector3(-90f, 0f, 0f), 0.34f, false, false);
                AddPointLight(lightRoot, $"CorridorSconceLight_{z:0}", new Vector3(-1.85f, 2.25f, z),
                    new Color(0.98f, 0.72f, 0.36f), 1.35f, 5.2f, LightShadows.None, LightmapBakeType.Baked);
            }
        }

        private static void BuildHotelRoom(Transform roomsRoot, Transform lightRoot, Dictionary<string, Material> mats,
            GameObject pfDoor, string roomNum, Vector3 center, bool eastSide, int styleIndex)
        {
            GameObject room = new GameObject($"Room_{roomNum}");
            room.transform.SetParent(roomsRoot, false);
            room.transform.position = center;

            var floor = CreateBox(room.transform, "RoomFloor", new Vector3(0f, -0.25f, 0f), new Vector3(6f, 0.5f, 6f), mats["WoodFloor"], true, true);
            floor.AddComponent<FootstepSurface>().SetSurfaceType(SurfaceMaterialType.Wood);

            CreateBox(room.transform, "RoomCeiling", new Vector3(0f, 3.25f, 0f), new Vector3(6f, 0.1f, 6f), mats["Ceiling"], true, true);
            CreateBox(room.transform, "Wall_Back", new Vector3(eastSide ? 3.05f : -3.05f, 1.6f, 0f), new Vector3(0.1f, 3.2f, 6f), mats["MoldWallpaper"], true, true);
            CreateBox(room.transform, "Wall_South", new Vector3(0f, 1.6f, -3.05f), new Vector3(6f, 3.2f, 0.1f), mats["WallpaperRoom"], true, true);
            CreateBox(room.transform, "Wall_North", new Vector3(0f, 1.6f, 3.05f), new Vector3(6f, 3.2f, 0.1f), mats["WallpaperRoom"], true, true);
            AddStainQuad(room.transform, "RoomCeiling_Stain", new Vector3(eastSide ? 1.5f : -1.5f, 3.195f, -1.2f), new Vector2(1.9f, 1.6f), Quaternion.Euler(-90f, 30f, 0f), mats["WaterStain"]);

            GameObject doorGo = (GameObject)PrefabUtility.InstantiatePrefab(pfDoor);
            doorGo.name = $"Door_{roomNum}";
            doorGo.transform.SetParent(room.transform, false);
            doorGo.transform.localPosition = new Vector3(eastSide ? -3.0f : 3.0f, 0f, 0f);
            doorGo.transform.localRotation = Quaternion.Euler(0f, eastSide ? -90f : 90f, 0f);

            var doorComp = doorGo.GetComponent<InteractableDoor>();
            var soDoor = new SerializedObject(doorComp);
            soDoor.FindProperty("doorLabel").stringValue = $"Room {roomNum}";
            soDoor.ApplyModifiedPropertiesWithoutUndo();

            CreateBox(room.transform, $"Plaque_{roomNum}", new Vector3(eastSide ? -3.12f : 3.12f, 1.65f, -0.88f),
                new Vector3(0.02f, 0.18f, 0.34f), mats[$"Plaque_{roomNum}"], false, true);

            AddPointLight(lightRoot, $"Room_{roomNum}_Light", center + new Vector3(0f, 2.85f, 0f),
                new Color(0.95f, 0.78f, 0.46f), 3.4f, 11f, LightShadows.None, LightmapBakeType.Baked);

            // Room-local positions (relative to room.transform!)
            if (styleIndex == 0) // Room 210
            {
                var r210 = CreateBox(room.transform, "Room210_Rug", new Vector3(0.9f, 0.004f, -0.4f), new Vector3(2.8f, 0.008f, 3.2f), mats["AreaRug"], false, true);
                r210.AddComponent<FootstepSurface>().SetSurfaceType(SurfaceMaterialType.Carpet);
                PlaceModelLocal($"{ArtBase}/03_Furniture/Reception/old_bed_frame/old_bed_frame_2k.fbx", room.transform, new Vector3(1.5f, 0f, -1.2f), new Vector3(0f, -90f, 0f), new Vector3(-90f, 0f, 0f), 1.05f, true, true);
                var ns = PlaceModelLocal($"{ArtBase}/03_Furniture/Tables/ClassicNightstand_01/ClassicNightstand_01_2k.fbx", room.transform, new Vector3(2.25f, 0f, 0.85f), new Vector3(0f, -90f, 0f), new Vector3(-90f, 0f, 0f), 0.65f, true, true);
                float nsTop = ns != null ? ns.transform.localPosition.y + 0.65f : 0.65f;
                PlaceModelLocal($"{ArtBase}/04_Story_Props/Lantern/vintage_oil_lamp/vintage_oil_lamp_2k.fbx", room.transform, new Vector3(2.25f, nsTop, 0.85f), Vector3.zero, Vector3.zero, 0.34f, false, true);
                PlaceModelLocal($"{ArtBase}/03_Furniture/Chairs/WoodenChair_01/WoodenChair_01_2k.fbx", room.transform, new Vector3(-0.8f, 0f, 1.8f), new Vector3(0f, 150f, 0f), new Vector3(-90f, 0f, 0f), 0.92f, true, true);
                var commode = PlaceModelLocal($"{ArtBase}/03_Furniture/Reception/GothicCommode_01/GothicCommode_01_2k.fbx", room.transform, new Vector3(1.5f, 0f, 2.55f), new Vector3(0f, 180f, 0f), Vector3.zero, 1.15f, true, true);
                float commTop = commode != null ? CalculateBounds(commode).max.y : 1.15f;
                PlaceModelLocal($"{ArtBase}/04_Story_Props/Ledger/book_encyclopedia_set_01/book_encyclopedia_set_01_2k.fbx", room.transform, new Vector3(1.5f, commTop, 2.55f), Vector3.zero, Vector3.zero, 0.22f, false, true);
                PlaceModelLocal($"{ArtBase}/04_Story_Props/Paintings/hanging_picture_frame_02/hanging_picture_frame_02_2k.fbx", room.transform, new Vector3(2.96f, 1.55f, -0.3f), new Vector3(0f, -90f, 0f), new Vector3(-90f, 0f, 0f), 0.72f, false, true);
                AddPointLight(lightRoot, "Room_210_LampGlow", center + new Vector3(2.15f, 1.08f, 0.78f), new Color(1.0f, 0.68f, 0.32f), 2.1f, 5.5f, LightShadows.None, LightmapBakeType.Baked);
            }
            else if (styleIndex == 1) // Room 212
            {
                PlaceModelLocal($"{ArtBase}/03_Furniture/Reception/GothicBed_01/GothicBed_01_2k.fbx", room.transform, new Vector3(-1.4f, 0f, -1.1f), new Vector3(0f, 90f, 0f), new Vector3(-90f, 0f, 0f), 1.25f, true, true);
                var tbl = PlaceModelLocal($"{ArtBase}/03_Furniture/Tables/WoodenTable_01/WoodenTable_01_2k.fbx", room.transform, new Vector3(-1.2f, 0f, 1.8f), Vector3.zero, new Vector3(-90f, 0f, 0f), 0.76f, true, true);
                float tblTop = tbl != null ? CalculateBounds(tbl).max.y : 0.76f;
                PlaceModelLocal($"{ArtBase}/03_Furniture/Chairs/GreenChair_01/GreenChair_01_2k.fbx", room.transform, new Vector3(-1.2f, 0f, 1.0f), Vector3.zero, new Vector3(-90f, 0f, 0f), 0.92f, true, true);
                PlaceModelLocal($"{ArtBase}/04_Story_Props/Incident_Reports/clipboard/clipboard_2k.fbx", room.transform, new Vector3(-1.1f, tblTop, 1.8f), Vector3.zero, Vector3.zero, 0.04f, false, true);
                PlaceModelLocal($"{ArtBase}/03_Furniture/Decorations/mantel_clock_01/mantel_clock_01_2k.fbx", room.transform, new Vector3(-1.65f, tblTop, 1.85f), new Vector3(0f, 45f, 0f), Vector3.zero, 0.28f, false, true);
                PlaceModelLocal($"{ArtBase}/04_Story_Props/Lantern/wooden_lantern_01/wooden_lantern_01_2k.fbx", room.transform, new Vector3(-0.6f, tblTop, 1.85f), new Vector3(0f, -20f, 0f), Vector3.zero, 0.36f, false, true);
                var st212 = PlaceModelLocal($"{ArtBase}/03_Furniture/Tables/side_table_tall_01/side_table_tall_01_2k.fbx", room.transform, new Vector3(-2.55f, 0f, 0.6f), Vector3.zero, new Vector3(-90f, 0f, 0f), 0.74f, true, true);
                float st212Top = st212 != null ? CalculateBounds(st212).max.y : 0.74f;
                PlaceModelLocal($"{ArtBase}/03_Furniture/Decorations/antique_ceramic_vase_01/antique_ceramic_vase_01_2k.fbx", room.transform, new Vector3(-2.55f, st212Top, 0.6f), Vector3.zero, new Vector3(-90f, 0f, 0f), 0.38f, false, true);
                PlaceModelLocal($"{ArtBase}/04_Story_Props/Paintings/hanging_picture_frame_03/hanging_picture_frame_03_2k.fbx", room.transform, new Vector3(-2.96f, 1.55f, -0.3f), new Vector3(0f, 90f, 0f), Vector3.zero, 0.72f, false, true);
                AddPointLight(lightRoot, "Room_212_DeskGlow", center + new Vector3(-0.8f, 1.4f, 1.7f), new Color(1.0f, 0.74f, 0.40f), 2.0f, 6.0f, LightShadows.None, LightmapBakeType.Baked);
            }
            else if (styleIndex == 2) // Room 214
            {
                var r214 = CreateBox(room.transform, "Room214_Rug", new Vector3(0.4f, 0.004f, 0.2f), new Vector3(3.0f, 0.008f, 3.4f), mats["AreaRug"], false, true);
                r214.AddComponent<FootstepSurface>().SetSurfaceType(SurfaceMaterialType.Carpet);
                PlaceModelLocal($"{ArtBase}/03_Furniture/Chairs/Sofa_01/Sofa_01_2k.fbx", room.transform, new Vector3(1.9f, 0f, 0f), new Vector3(0f, -90f, 0f), new Vector3(-90f, 0f, 0f), 0.88f, true, true);
                PlaceModelLocal($"{ArtBase}/03_Furniture/Chairs/Rockingchair_01/Rockingchair_01_2k.fbx", room.transform, new Vector3(-0.5f, 0f, 1.7f), new Vector3(0f, 200f, 0f), new Vector3(-90f, 0f, 0f), 0.98f, true, true);
                PlaceModelLocal($"{ArtBase}/03_Furniture/Decorations/vintage_grandfather_clock_01/vintage_grandfather_clock_01_2k.fbx", room.transform, new Vector3(2.4f, 0f, -2.3f), new Vector3(0f, -45f, 0f), Vector3.zero, 2.15f, true, true);
                PlaceModelLocal($"{ArtBase}/03_Furniture/Decorations/ornate_mirror_01/ornate_mirror_01_2k.fbx", room.transform, new Vector3(0f, 1.25f, -2.93f), Vector3.zero, new Vector3(-90f, 0f, 0f), 1.1f, false, true);
                var smTbl = PlaceModelLocal($"{ArtBase}/03_Furniture/Tables/small_wooden_table_01/small_wooden_table_01_2k.fbx", room.transform, new Vector3(1.85f, 0f, 1.75f), new Vector3(0f, -90f, 0f), new Vector3(-90f, 0f, 0f), 0.54f, true, true);
                float smTop = smTbl != null ? CalculateBounds(smTbl).max.y : 0.54f;
                PlaceModelLocal($"{ArtBase}/04_Story_Props/Ledger/binder_notebook/binder_notebook_2k.fbx", room.transform, new Vector3(1.85f, smTop, 1.75f), new Vector3(0f, 18f, 0f), Vector3.zero, 0.03f, false, true);
                PlaceModelLocal($"{ArtBase}/04_Story_Props/Paintings/hanging_picture_frame_02/hanging_picture_frame_02_2k.fbx", room.transform, new Vector3(2.96f, 1.65f, 0f), new Vector3(0f, -90f, 0f), new Vector3(-90f, 0f, 0f), 0.74f, false, true);
                AddPointLight(lightRoot, "Room_214_Accent", center + new Vector3(1.4f, 2.1f, -0.5f), new Color(0.96f, 0.78f, 0.44f), 2.0f, 6.5f, LightShadows.None, LightmapBakeType.Baked);
            }
            else // Room 216
            {
                var md = PlaceModelLocal($"{ArtBase}/03_Furniture/Reception/metal_office_desk/metal_office_desk_2k.fbx", room.transform, new Vector3(-1.5f, 0f, 1.5f), new Vector3(0f, 90f, 0f), Vector3.zero, 0.76f, true, true);
                float mdTop = md != null ? CalculateBounds(md).max.y : 0.76f;
                PlaceModelLocal($"{ArtBase}/03_Furniture/Chairs/painted_wooden_chair_02/painted_wooden_chair_02_2k.fbx", room.transform, new Vector3(-0.6f, 0f, 1.5f), new Vector3(0f, -90f, 0f), new Vector3(-90f, 0f, 0f), 0.90f, true, true);
                PlaceModelLocal($"{ArtBase}/01_Environment/Attic/wooden_crate_01/wooden_crate_01_2k.fbx", room.transform, new Vector3(-2.1f, 0f, -1.8f), new Vector3(0f, 15f, 0f), Vector3.zero, 0.65f, true, true);
                PlaceModelLocal($"{ArtBase}/03_Furniture/Reception/drawer_cabinet/drawer_cabinet_2k.fbx", room.transform, new Vector3(-2.6f, 0f, -0.2f), new Vector3(0f, 90f, 0f), Vector3.zero, 1.85f, true, true);
                PlaceModelLocal($"{ArtBase}/03_Furniture/Reception/metal_trash_can/metal_trash_can_2k.fbx", room.transform, new Vector3(-1.5f, 0f, 2.55f), Vector3.zero, Vector3.zero, 0.45f, true, true);
                PlaceModelLocal($"{ArtBase}/04_Story_Props/Room_Numbers/Key_9_CC0/source/Key9.fbx", room.transform, new Vector3(-1.35f, mdTop, 1.35f), new Vector3(0f, 30f, 0f), Vector3.zero, 0.02f, false, true);
                PlaceModelLocal($"{ArtBase}/04_Story_Props/Ledger/binder_notebook/binder_notebook_2k.fbx", room.transform, new Vector3(-1.45f, mdTop, 1.75f), new Vector3(0f, -12f, 0f), Vector3.zero, 0.03f, false, true);
                PlaceModelLocal($"{ArtBase}/04_Story_Props/Incident_Reports/vintage_stapler/vintage_stapler_2k.fbx", room.transform, new Vector3(-1.62f, mdTop, 1.10f), new Vector3(0f, 40f, 0f), Vector3.zero, 0.08f, false, true);
                AddPointLight(lightRoot, "Room_216_DeskGlow", center + new Vector3(-1.35f, 1.55f, 1.45f), new Color(0.98f, 0.80f, 0.48f), 2.2f, 6.0f, LightShadows.None, LightmapBakeType.Baked);
            }
        }

        private static void BuildAttic(Transform envRoot, Transform propsRoot, Transform lightRoot, Dictionary<string, Material> mats)
        {
            // Floor at Y = 3.6, Z = 69.2 to 81.2, X = -5.5 to +5.5
            GameObject attic = new GameObject("Attic_ClimaxRoom");
            attic.transform.SetParent(envRoot, false);
            attic.transform.position = new Vector3(0f, 3.6f, 75.2f);

            var floor = CreateBox(attic.transform, "AtticFloor", new Vector3(0f, -0.25f, 0f), new Vector3(11f, 0.5f, 12f), mats["AtticWood"], true, true);
            floor.AddComponent<FootstepSurface>().SetSurfaceType(SurfaceMaterialType.Wood);

            // Tall gable end walls reaching Y=9.4 (above pitched roof apex at Y=8.95) so ZERO skybox leaks
            CreateBox(attic.transform, "AtticWall_North", new Vector3(0f, 2.9f, 6.05f), new Vector3(11.2f, 5.8f, 0.14f), mats["Plaster"], true, true);
            CreateBox(attic.transform, "AtticWall_West", new Vector3(-5.55f, 1.75f, 0f), new Vector3(0.14f, 3.5f, 12.2f), mats["Plaster"], true, true);
            CreateBox(attic.transform, "AtticWall_East", new Vector3(5.55f, 1.75f, 0f), new Vector3(0.14f, 3.5f, 12.2f), mats["Plaster"], true, true);

            // South wall split around 3.6m stair entry (X: -1.8 to +1.8, Y: 0..3.3 above Attic floor)
            CreateBox(attic.transform, "AtticWall_South_West", new Vector3(-3.65f, 2.9f, -6.05f), new Vector3(3.8f, 5.8f, 0.14f), mats["Plaster"], true, true);
            CreateBox(attic.transform, "AtticWall_South_East", new Vector3(3.65f, 2.9f, -6.05f), new Vector3(3.8f, 5.8f, 0.14f), mats["Plaster"], true, true);
            CreateBox(attic.transform, "AtticWall_South_Header", new Vector3(0f, 4.55f, -6.05f), new Vector3(3.8f, 2.5f, 0.14f), mats["Plaster"], true, true);

            // Overlapping pitched roof slopes reaching past side eaves (X: -5.8 to +5.8, peak Y: ~8.95)
            var roofW = CreateBox(attic.transform, "RoofSlope_West", new Vector3(-2.85f, 4.25f, 0f), new Vector3(6.8f, 0.18f, 12.4f), mats["AtticWood"], true, true);
            roofW.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
            var roofE = CreateBox(attic.transform, "RoofSlope_East", new Vector3(2.85f, 4.25f, 0f), new Vector3(6.8f, 0.18f, 12.4f), mats["AtticWood"], true, true);
            roofE.transform.localRotation = Quaternion.Euler(0f, 0f, -22f);

            // Attic Props (All Z-up models corrected with preRot (-90,0,0))
            Vector3 atticOrigin = new Vector3(0f, 3.6f, 75.2f);
            PlaceModelLocal($"{ArtBase}/01_Environment/Attic/scandinavian_masonry_heater/scandinavian_masonry_heater_2k.fbx",
                propsRoot, atticOrigin + new Vector3(0f, 0f, 4.9f), new Vector3(0f, 180f, 0f), new Vector3(-90f, 0f, 0f), 2.3f, true, false);

            var tbl = PlaceModelLocal($"{ArtBase}/03_Furniture/Tables/WoodenTable_02/WoodenTable_02_2k.fbx",
                propsRoot, atticOrigin + new Vector3(0f, 0f, 1.5f), Vector3.zero, new Vector3(-90f, 0f, 0f), 0.78f, true, false);
            float tblTop = tbl != null ? CalculateBounds(tbl).max.y : atticOrigin.y + 0.78f;

            // BookOpen.fbx lies flat open when preRot=(-90,0,0)
            PlaceModelLocal($"{ArtBase}/04_Story_Props/Ledger/Book_Open/source/BookOpen.fbx",
                propsRoot, new Vector3(-0.22f, tblTop, atticOrigin.z + 1.5f), new Vector3(0f, 12f, 0f), new Vector3(-90f, 0f, 0f), 0.06f, false, false);
            PlaceModelLocal($"{ArtBase}/04_Story_Props/Lantern/Lantern_01/Lantern_01_2k.fbx",
                propsRoot, new Vector3(0.32f, tblTop, atticOrigin.z + 1.45f), Vector3.zero, Vector3.zero, 0.36f, false, false);

            GameObject ledgerTrigger = CreateBox(propsRoot, "AtticLedger_Inspect", new Vector3(-0.22f, tblTop + 0.05f, atticOrigin.z + 1.5f), new Vector3(0.45f, 0.16f, 0.35f), mats["DarkWoodTrim"], true, false);
            ledgerTrigger.GetComponent<MeshRenderer>().enabled = false;
            var ledgerProp = ledgerTrigger.AddComponent<InspectableProp>();
            var soL = new SerializedObject(ledgerProp);
            soL.FindProperty("propName").stringValue = "Marrow Point Ledger";
            soL.FindProperty("inspectionMessage").stringValue = "Aurelio Marrow's 1974 Ledger. Pages list room occupants back to Daniel Reyes.";
            soL.ApplyModifiedPropertiesWithoutUndo();

            // Daniel Reyes Wet Portrait flush on West Attic Wall, canvas perfectly centered inside frame
            var frame2 = PlaceModelLocal($"{ArtBase}/04_Story_Props/Paintings/fancy_picture_frame_02/fancy_picture_frame_02_2k.fbx",
                propsRoot, atticOrigin + new Vector3(-5.42f, 1.35f, 1.2f), new Vector3(0f, 90f, 0f), Vector3.zero, 1.1f, false, false);
            if (frame2 != null)
            {
                Bounds fb = CalculateBounds(frame2);
                CreateBox(propsRoot, "DanielPortrait_Canvas", new Vector3(fb.max.x - 0.01f, fb.center.y, fb.center.z),
                    new Vector3(0.015f, fb.size.y * 0.78f, fb.size.z * 0.76f), mats["DanielPortrait"], false, true);
            }

            PlaceModelLocal($"{ArtBase}/01_Environment/Attic/wooden_ladder/wooden_ladder_2k.fbx",
                propsRoot, atticOrigin + new Vector3(4.2f, 0f, 3.2f), new Vector3(0f, -90f, 0f), Vector3.zero, 2.8f, true, false);
            PlaceModelLocal($"{ArtBase}/01_Environment/Attic/wooden_crate_02/wooden_crate_02_2k.fbx",
                propsRoot, atticOrigin + new Vector3(-3.8f, 0f, -2.5f), new Vector3(0f, 30f, 0f), Vector3.zero, 0.75f, true, false);
            PlaceModelLocal($"{ArtBase}/01_Environment/Attic/wooden_crate_01/wooden_crate_01_2k.fbx",
                propsRoot, atticOrigin + new Vector3(-3.4f, 0f, -1.1f), new Vector3(0f, -18f, 0f), Vector3.zero, 0.65f, true, false);
            PlaceModelLocal($"{ArtBase}/01_Environment/Attic/modular_pipes/modular_pipes_2k.fbx",
                propsRoot, atticOrigin + new Vector3(-3.3f, 0f, 5.65f), Vector3.zero, Vector3.zero, 2.4f, false, false);
            PlaceModelLocal($"{ArtBase}/03_Furniture/Reception/vintage_cabinet_01/vintage_cabinet_01_2k.fbx",
                propsRoot, atticOrigin + new Vector3(4.65f, 0f, -1.8f), new Vector3(0f, -90f, 0f), Vector3.zero, 2.1f, true, false);
            var atticRug = CreateBox(propsRoot, "AtticCenterRug", atticOrigin + new Vector3(0f, 0.004f, 1.5f), new Vector3(2.6f, 0.008f, 2.6f), mats["AreaRug"], false, true);
            atticRug.AddComponent<FootstepSurface>().SetSurfaceType(SurfaceMaterialType.Carpet);
            PlaceModelLocal($"{ArtBase}/01_Environment/Attic/pull_chain_light_socket/pull_chain_light_socket_2k.fbx",
                propsRoot, atticOrigin + new Vector3(0f, 4.6f, 1.5f), Vector3.zero, Vector3.zero, 0.35f, false, false);
            CreateBox(propsRoot, "AtticLightCord", atticOrigin + new Vector3(0f, 5.15f, 1.5f), new Vector3(0.018f, 0.55f, 0.018f), mats["DarkWoodTrim"], false, true);

            AddPointLight(lightRoot, "Attic_LanternLight", new Vector3(0.32f, tblTop + 0.38f, atticOrigin.z + 1.45f),
                new Color(1.0f, 0.64f, 0.28f), 4.0f, 12.5f, LightShadows.Soft, LightmapBakeType.Mixed);
            AddPointLight(lightRoot, "Attic_PortraitRimLight", atticOrigin + new Vector3(-4.2f, 2.5f, 1.2f),
                new Color(0.76f, 0.78f, 0.72f), 1.45f, 7.5f, LightShadows.None, LightmapBakeType.Baked);
            AddPointLight(lightRoot, "Attic_HeaterBounceLight", atticOrigin + new Vector3(0f, 2.8f, 3.8f),
                new Color(0.90f, 0.72f, 0.44f), 1.6f, 8.5f, LightShadows.None, LightmapBakeType.Baked);
        }

        private static void BuildPostProcessVolume(Transform lightRoot)
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }
            profile.components.Clear();

            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            var colAdj = profile.Add<ColorAdjustments>(true);
            colAdj.postExposure.Override(0.28f);
            colAdj.contrast.Override(14f);
            colAdj.saturation.Override(-14f);
            colAdj.colorFilter.Override(new Color(0.98f, 0.94f, 0.86f));
            var wb = profile.Add<WhiteBalance>(true);
            wb.temperature.Override(8f);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.36f);
            bloom.threshold.Override(0.95f);
            var vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.03f, 0.02f, 0.02f));
            vignette.intensity.Override(0.26f);
            vignette.smoothness.Override(0.45f);
            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Medium1);
            grain.intensity.Override(0.20f);
            grain.response.Override(0.75f);
            profile.Add<ChromaticAberration>(true).intensity.Override(0.025f);
            EditorUtility.SetDirty(profile);

            GameObject volGo = new GameObject("GlobalVolume_URP");
            volGo.transform.SetParent(lightRoot, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = profile;
        }

        private static void AddAmbientAudio(Transform lightRoot)
        {
            GameObject ambGo = new GameObject("HotelAmbienceAudio");
            ambGo.transform.SetParent(lightRoot, false);
            var src = ambGo.AddComponent<AudioSource>();
            src.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/HorrorAssets/Audio/Ambient/RoomTone_Dark_Loop_01.wav"); // room tone, not music
            src.loop = true;
            src.volume = 0.25f;
            src.spatialBlend = 0f;
            src.playOnAwake = true;
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat,
            bool withCollider, bool isStatic)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!withCollider)
            {
                var col = go.GetComponent<BoxCollider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            if (isStatic)
            {
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic);
            }
            return go;
        }

        private static GameObject PlaceModelLocal(string assetPath, Transform parent, Vector3 pos, Vector3 worldEuler,
            Vector3 preRotation, float targetHeightMeters, bool addBoxCollider, bool isLocalPos)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (asset == null)
            {
                Debug.LogWarning($"[MarrowPointBuilder] Missing model at path: {assetPath}");
                return null;
            }
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            inst.transform.SetParent(parent, false);

            Vector3 targetWorldPos = isLocalPos && parent != null ? parent.TransformPoint(pos) : pos;
            inst.transform.position = targetWorldPos;
            inst.transform.rotation = Quaternion.Euler(worldEuler) * Quaternion.Euler(preRotation);

            if (targetHeightMeters > 0f)
            {
                Bounds b = CalculateBounds(inst);
                if (b.size.y > 0.0001f)
                {
                    float factor = targetHeightMeters / b.size.y;
                    inst.transform.localScale *= factor;
                }
                Bounds bScaled = CalculateBounds(inst);
                Vector3 offset = new Vector3(targetWorldPos.x - bScaled.center.x, targetWorldPos.y - bScaled.min.y, targetWorldPos.z - bScaled.center.z);
                inst.transform.position += offset;
            }

            if (addBoxCollider)
            {
                Bounds b = CalculateBounds(inst);
                var bc = inst.AddComponent<BoxCollider>();
                bc.center = inst.transform.InverseTransformPoint(b.center);
                Vector3 localSize = inst.transform.InverseTransformVector(b.size);
                bc.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
            }
            return inst;
        }

        private static Bounds CalculateBounds(GameObject go)
        {
            Renderer[] rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.5f);
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            return b;
        }

        private static void AddPointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range,
            LightShadows shadows, LightmapBakeType bakeType = LightmapBakeType.Mixed)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows;
            l.lightmapBakeType = bakeType;
        }

        private static void AddStainQuad(Transform parent, string name, Vector3 localPos, Vector2 size, Quaternion rot, Material mat)
        {
            if (mat == null) return;
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void AddHazeQuad(Transform parent, string name, Vector3 localPos, Vector3 scale, Vector3 euler, Material mat)
        {
            if (mat == null) return;
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static void AddDustParticles(Transform parent, string name, Vector3 center, Vector3 boxSize, int maxCount, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 11f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.04f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.045f);
            main.startColor = new Color(0.95f, 0.86f, 0.66f, 0.16f);
            main.maxParticles = maxCount;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = maxCount / 6f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.004f, 0.004f);
            vel.y = new ParticleSystem.MinMaxCurve(0.005f, 0.02f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.004f, 0.004f);

            var rend = go.GetComponent<ParticleSystemRenderer>();
            if (mat != null) rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        private static void ConfigureLightingSettings()
        {
            string lsPath = "Assets/_Project/Art/MarrowPoint_LightingSettings.lighting";
            LightingSettings ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(lsPath);
            if (ls == null)
            {
                ls = new LightingSettings();
                AssetDatabase.CreateAsset(ls, lsPath);
            }
            ls.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            ls.directSampleCount = 12;
            ls.indirectSampleCount = 32;
            ls.lightmapResolution = 4f;
            ls.lightmapMaxSize = 1024;
            ls.ao = true;
            ls.aoMaxDistance = 1.5f;
            EditorUtility.SetDirty(ls);
            Lightmapping.lightingSettings = ls;
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in list)
            {
                if (s.path == scenePath) return;
            }
            list.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
