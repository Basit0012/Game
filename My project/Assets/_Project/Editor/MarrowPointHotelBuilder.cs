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
    /// Builds URP materials, reusable prefabs, and the first playable 1974 hotel scene (Hotel_MarrowPoint.unity).
    /// </summary>
    public static class MarrowPointHotelBuilder
    {
        private const string MatRoot = "Assets/_Project/Art/Materials";
        private const string PrefabRoot = "Assets/_Project/Prefabs";
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";
        private const string VolumeProfilePath = "Assets/_Project/Art/MarrowPoint_VolumeProfile.asset";
        private const string ArtBase = "Assets/_Project/Art/DownloadedAssets";

        [MenuItem("TheEndlessHallway/Build Milestone 2 Playable Hotel")]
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
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MarrowPointBuilder] Milestone 2 build complete: Hotel_MarrowPoint.unity ready.");
        }

        private static void EnsureFolders()
        {
            string[] dirs =
            {
                "Assets/_Project/Art",
                MatRoot,
                PrefabRoot,
                "Assets/_Project/Scenes"
            };
            foreach (string d in dirs)
            {
                if (!AssetDatabase.IsValidFolder(d))
                {
                    string parent = Path.GetDirectoryName(d).Replace('\\', '/');
                    string folderName = Path.GetFileName(d);
                    AssetDatabase.CreateFolder(parent, folderName);
                }
            }
        }

        private static void UpgradeDownloadedMaterialsToUrp()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return;

            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { ArtBase });
            int upgraded = 0;
            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null || m.shader == null) continue;
                if (m.shader.name == "Standard" || m.shader.name == "Standard (Specular setup)" || m.shader.name.Contains("Hidden/InternalErrorShader"))
                {
                    Texture albedo = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                    Color col = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                    Texture bump = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
                    Texture metallic = m.HasProperty("_MetallicGlossMap") ? m.GetTexture("_MetallicGlossMap") : null;

                    m.shader = urpLit;
                    if (albedo != null) m.SetTexture("_BaseMap", albedo);
                    m.SetColor("_BaseColor", col);
                    if (bump != null) m.SetTexture("_BumpMap", bump);
                    if (metallic != null) m.SetTexture("_MetallicGlossMap", metallic);
                    EditorUtility.SetDirty(m);
                    upgraded++;
                }
            }
            Debug.Log($"[MarrowPointBuilder] Upgraded {upgraded} imported materials to URP/Lit.");
        }

        private static Dictionary<string, Material> CreateEnvironmentMaterials()
        {
            var dict = new Dictionary<string, Material>();

            dict["Carpet"] = MakeUrpMaterial("MAT_DirtyCarpet",
                $"{ArtBase}/07_Textures/Carpet/Carpet015/Carpet015_2K-PNG_Color.png",
                $"{ArtBase}/07_Textures/Carpet/Carpet015/Carpet015_2K-PNG_NormalGL.png",
                null,
                $"{ArtBase}/07_Textures/Carpet/Carpet015/Carpet015_2K-PNG_AmbientOcclusion.png",
                new Color(0.68f, 0.56f, 0.54f), 0f, 0.22f, new Vector2(2f, 2f));

            dict["WoodFloor"] = MakeUrpMaterial("MAT_DarkWoodFloor",
                $"{ArtBase}/07_Textures/Wood/WoodFloor064/WoodFloor064_2K-PNG_Color.png",
                $"{ArtBase}/07_Textures/Wood/WoodFloor064/WoodFloor064_2K-PNG_NormalGL.png",
                null,
                $"{ArtBase}/07_Textures/Wood/WoodFloor064/WoodFloor064_2K-PNG_AmbientOcclusion.png",
                new Color(0.75f, 0.68f, 0.62f), 0f, 0.35f, new Vector2(2f, 2f));

            dict["Wallpaper"] = MakeUrpMaterial("MAT_AgedWallpaper",
                $"{ArtBase}/07_Textures/Walls/Wallpaper001B/Wallpaper001B_2K-PNG_Color.png",
                $"{ArtBase}/07_Textures/Walls/Wallpaper001B/Wallpaper001B_2K-PNG_NormalGL.png",
                null,
                null,
                new Color(0.78f, 0.75f, 0.64f), 0f, 0.25f, new Vector2(2f, 1.5f));

            dict["MoldWallpaper"] = MakeUrpMaterial("MAT_MoldWallpaper",
                $"{ArtBase}/07_Textures/Walls/Wallpaper002C/Wallpaper002C_2K-PNG_Color.png",
                $"{ArtBase}/07_Textures/Walls/Wallpaper002C/Wallpaper002C_2K-PNG_NormalGL.png",
                null,
                null,
                new Color(0.72f, 0.70f, 0.60f), 0f, 0.2f, new Vector2(2f, 1.5f));

            dict["Plaster"] = MakeUrpMaterial("MAT_DamagedPlaster",
                $"{ArtBase}/07_Textures/Walls/Plaster007/Plaster007_2K-PNG_Color.png",
                $"{ArtBase}/07_Textures/Walls/Plaster007/Plaster007_2K-PNG_NormalGL.png",
                null,
                $"{ArtBase}/07_Textures/Walls/Plaster007/Plaster007_2K-PNG_AmbientOcclusion.png",
                new Color(0.75f, 0.72f, 0.66f), 0f, 0.18f, new Vector2(2f, 1.5f));

            dict["Ceiling"] = MakeUrpMaterial("MAT_WaterStainedCeiling",
                $"{ArtBase}/07_Textures/Walls/ceiling_interior/ceiling_interior_diff_2k.png",
                $"{ArtBase}/07_Textures/Walls/ceiling_interior/ceiling_interior_nor_gl_2k.png",
                null,
                null,
                new Color(0.76f, 0.74f, 0.68f), 0f, 0.2f, new Vector2(2f, 2f));

            dict["Brass"] = MakeUrpMaterial("MAT_BrushedBrass",
                $"{ArtBase}/07_Textures/Metal/Metal008/Metal008_2K-PNG_Color.png",
                $"{ArtBase}/07_Textures/Metal/Metal008/Metal008_2K-PNG_NormalGL.png",
                $"{ArtBase}/07_Textures/Metal/Metal008/Metal008_2K-PNG_Metalness.png",
                null,
                new Color(0.88f, 0.74f, 0.44f), 0.9f, 0.58f, Vector2.one);

            dict["Steel"] = MakeUrpMaterial("MAT_ScratchedSteel",
                $"{ArtBase}/07_Textures/Metal/Metal041B/Metal041B_2K-PNG_Color.png",
                $"{ArtBase}/07_Textures/Metal/Metal041B/Metal041B_2K-PNG_NormalGL.png",
                $"{ArtBase}/07_Textures/Metal/Metal041B/Metal041B_2K-PNG_Metalness.png",
                null,
                new Color(0.58f, 0.59f, 0.60f), 0.85f, 0.45f, Vector2.one);

            dict["DarkWoodTrim"] = MakeUrpMaterial("MAT_DarkWoodTrim",
                $"{ArtBase}/07_Textures/Wood/Wood051/Wood051_2K-PNG_Color.png",
                $"{ArtBase}/07_Textures/Wood/Wood051/Wood051_2K-PNG_NormalGL.png",
                null,
                null,
                new Color(0.65f, 0.50f, 0.38f), 0f, 0.38f, Vector2.one);

            dict["AtticWood"] = MakeUrpMaterial("MAT_AtticWood",
                $"{ArtBase}/07_Textures/Wood/stair_planks/stair_planks_diff_2k.png",
                $"{ArtBase}/07_Textures/Wood/stair_planks/stair_planks_nor_gl_2k.png",
                null,
                null,
                new Color(0.62f, 0.54f, 0.46f), 0f, 0.25f, new Vector2(2f, 2f));

            Material fluo = MakeUrpMaterial("MAT_FluorescentEmissive", null, null, null, null,
                new Color(0.95f, 0.88f, 0.62f), 0f, 0.8f, Vector2.one);
            fluo.EnableKeyword("_EMISSION");
            fluo.SetColor("_EmissionColor", new Color(0.92f, 0.84f, 0.54f) * 2.1f);
            EditorUtility.SetDirty(fluo);
            dict["Fluorescent"] = fluo;

            dict["WomanLamp"] = MakeUrpMaterial("MAT_Story_WomanWithLamp",
                $"{ArtBase}/04_Story_Props/Paintings/Canvases_Placeholder/Woman_With_Lamp_Placeholder.png",
                null, null, null, Color.white, 0f, 0.3f, Vector2.one);
            dict["DanielPortrait"] = MakeUrpMaterial("MAT_Story_DanielPortrait",
                $"{ArtBase}/04_Story_Props/Paintings/Canvases_Placeholder/Daniel_Reyes_Portrait_Placeholder.png",
                null, null, null, Color.white, 0f, 0.55f, Vector2.one);
            dict["IncidentReport"] = MakeUrpMaterial("MAT_Story_IncidentReport",
                $"{ArtBase}/04_Story_Props/Incident_Reports/Papers_Placeholder/Incident_Report_Claim_4471M.png",
                null, null, null, Color.white, 0f, 0.2f, Vector2.one);
            dict["BrassPlate"] = MakeUrpMaterial("MAT_Story_BrassPlate",
                $"{ArtBase}/04_Story_Props/Noticeboard/Brass_Counter_Plate_Placeholder/Brass_Plate_Loop_1.png",
                null, null, null, Color.white, 0.7f, 0.5f, Vector2.one);

            foreach (string num in new[] { "210", "212", "214", "216" })
            {
                dict[$"Plaque_{num}"] = MakeUrpMaterial($"MAT_Plaque_{num}",
                    $"{ArtBase}/04_Story_Props/Room_Numbers/Plaques_Placeholder/Plaque_{num}.png",
                    null, null, null, Color.white, 0.6f, 0.5f, Vector2.one);
            }

            return dict;
        }

        private static Material MakeUrpMaterial(string matName, string albedoPath, string normalPath, string metalPath, string aoPath,
            Color tint, float metallic, float smoothness, Vector2 tiling)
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
                    mat.SetFloat("_BumpScale", 1.0f);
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
                if (ao != null) mat.SetTexture("_OcclusionMap", ao);
            }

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

            var audioSrc = root.AddComponent<AudioSource>();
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
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;

            // Subtle warm pocket flashlight / inspection fill light
            GameObject fillGo = new GameObject("PlayerFillLight");
            fillGo.transform.SetParent(camGo.transform, false);
            var fillLight = fillGo.AddComponent<Light>();
            fillLight.type = LightType.Spot;
            fillLight.color = new Color(1f, 0.92f, 0.78f);
            fillLight.intensity = 1.6f;
            fillLight.range = 12f;
            fillLight.spotAngle = 55f;
            fillLight.innerSpotAngle = 24f;
            fillLight.shadows = LightShadows.None;

            // Minimal HUD Canvas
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

            // Wire serialized fields via SerializedObject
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

            string path = $"{PrefabRoot}/PF_Player.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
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

            // Frame surround (1.3m opening, 2.35m height)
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

            // Cabin: 2.4m deep (X: -2.4 to 0), 2.6m wide (Z: -1.3 to 1.3), 2.8m tall
            var floor = CreateBox(root.transform, "CabinFloor", new Vector3(-1.2f, -0.25f, 0f), new Vector3(2.4f, 0.5f, 2.6f), mats["WoodFloor"], true, true);
            floor.AddComponent<FootstepSurface>().SetSurfaceType(SurfaceMaterialType.Metal);

            CreateBox(root.transform, "CabinCeiling", new Vector3(-1.2f, 2.85f, 0f), new Vector3(2.4f, 0.1f, 2.6f), mats["Steel"], true, true);
            CreateBox(root.transform, "Wall_Back", new Vector3(-2.35f, 1.4f, 0f), new Vector3(0.1f, 2.8f, 2.6f), mats["DarkWoodTrim"], true, true);
            CreateBox(root.transform, "Wall_South", new Vector3(-1.2f, 1.4f, -1.25f), new Vector3(2.4f, 2.8f, 0.1f), mats["DarkWoodTrim"], true, true);
            CreateBox(root.transform, "Wall_North", new Vector3(-1.2f, 1.4f, 1.25f), new Vector3(2.4f, 2.8f, 0.1f), mats["DarkWoodTrim"], true, true);

            // Brass handrail & counter plate
            CreateBox(root.transform, "BrassHandrail_Back", new Vector3(-2.22f, 0.95f, 0f), new Vector3(0.05f, 0.05f, 2.1f), mats["Brass"], false, true);
            CreateBox(root.transform, "BrassFrame_Left", new Vector3(-0.05f, 1.4f, -1.0f), new Vector3(0.14f, 2.8f, 0.6f), mats["Brass"], true, true);
            CreateBox(root.transform, "BrassFrame_Right", new Vector3(-0.05f, 1.4f, 1.0f), new Vector3(0.14f, 2.8f, 0.6f), mats["Brass"], true, true);
            CreateBox(root.transform, "BrassFrame_Top", new Vector3(-0.05f, 2.55f, 0f), new Vector3(0.14f, 0.5f, 1.4f), mats["Brass"], true, true);

            // Brass Counter Plate (Loop 1)
            CreateBox(root.transform, "BrassCounterPlate", new Vector3(0.03f, 2.55f, 0f), new Vector3(0.02f, 0.34f, 0.34f), mats["BrassPlate"], false, true);

            // Sliding brass gate doors
            GameObject leftDoor = CreateBox(root.transform, "GateDoor_Left", new Vector3(-0.04f, 1.15f, -0.34f), new Vector3(0.06f, 2.3f, 0.68f), mats["Steel"], true, false);
            GameObject rightDoor = CreateBox(root.transform, "GateDoor_Right", new Vector3(-0.04f, 1.15f, 0.34f), new Vector3(0.06f, 2.3f, 0.68f), mats["Steel"], true, false);

            // Call Button Panel
            GameObject btn = CreateBox(root.transform, "CallButtonPanel", new Vector3(0.04f, 1.25f, -0.95f), new Vector3(0.06f, 0.28f, 0.16f), mats["Brass"], true, false);

            // Cabin Light
            GameObject lightGo = new GameObject("CabinLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(-1.2f, 2.65f, 0f);
            Light cabLight = lightGo.AddComponent<Light>();
            cabLight.type = LightType.Point;
            cabLight.color = new Color(1.0f, 0.85f, 0.55f);
            cabLight.intensity = 1.2f;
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
            // 6m long along +Z (0..6), width 4.5m (-2.25..2.25), height 3.4m
            GameObject root = new GameObject("PF_CorridorSegment_6m");

            var floor = CreateBox(root.transform, "CorridorFloor", new Vector3(0f, -0.25f, 3f), new Vector3(4.5f, 0.5f, 6f), mats["Carpet"], true, true);
            floor.AddComponent<FootstepSurface>().SetSurfaceType(SurfaceMaterialType.Carpet);

            CreateBox(root.transform, "CorridorCeiling", new Vector3(0f, 3.45f, 3f), new Vector3(4.5f, 0.1f, 6f), mats["Ceiling"], true, true);
            CreateBox(root.transform, "Wall_West", new Vector3(-2.3f, 1.7f, 3f), new Vector3(0.1f, 3.4f, 6f), mats["Wallpaper"], true, true);
            CreateBox(root.transform, "Wall_East", new Vector3(2.3f, 1.7f, 3f), new Vector3(0.1f, 3.4f, 6f), mats["Wallpaper"], true, true);
            CreateBox(root.transform, "Trim_West", new Vector3(-2.22f, 0.45f, 3f), new Vector3(0.06f, 0.9f, 6f), mats["DarkWoodTrim"], false, true);
            CreateBox(root.transform, "Trim_East", new Vector3(2.22f, 0.45f, 3f), new Vector3(0.06f, 0.9f, 6f), mats["DarkWoodTrim"], false, true);

            // Fluorescent fixture housing + emissive bar
            PlaceModel($"{ArtBase}/01_Environment/Hotel_Corridor/Weathered_Fluorescent_Light/source/fluroscentlight2.fbx",
                root.transform, new Vector3(0f, 3.36f, 3f), Vector3.zero, 0.25f, false);
            CreateBox(root.transform, "FluorescentTube", new Vector3(0f, 3.30f, 3f), new Vector3(0.18f, 0.04f, 1.25f), mats["Fluorescent"], false, true);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabRoot}/PF_CorridorSegment_6m.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildStaircasePrefab(Dictionary<string, Material> mats)
        {
            // 16 individual steps climbing +Z from (0,0,0) to (0, 3.6m, 7.2m), width 3.6m
            GameObject root = new GameObject("PF_Staircase_16Steps");
            const int stepCount = 16;
            const float stepRise = 0.225f;
            const float stepRun = 0.45f;
            const float stairWidth = 3.6f;

            for (int i = 0; i < stepCount; i++)
            {
                float y = (i + 0.5f) * stepRise;
                float z = (i + 0.5f) * stepRun;
                var step = CreateBox(root.transform, $"Step_{i + 1:00}", new Vector3(0f, y, z), new Vector3(stairWidth, stepRise, stepRun), mats["WoodFloor"], true, true);
                step.AddComponent<FootstepSurface>().SetSurfaceType(SurfaceMaterialType.Wood);
            }

            // Enclosing stairwell walls & sloped ceiling
            CreateBox(root.transform, "StairWall_West", new Vector3(-1.85f, 3.4f, 3.6f), new Vector3(0.1f, 6.8f, 7.4f), mats["MoldWallpaper"], true, true);
            CreateBox(root.transform, "StairWall_East", new Vector3(1.85f, 3.4f, 3.6f), new Vector3(0.1f, 6.8f, 7.4f), mats["MoldWallpaper"], true, true);
            CreateBox(root.transform, "StairCeiling", new Vector3(0f, 6.85f, 3.6f), new Vector3(3.8f, 0.1f, 7.4f), mats["Plaster"], true, true);

            // Handrail accents
            CreateBox(root.transform, "Handrail_West", new Vector3(-1.70f, 2.55f, 3.6f), new Vector3(0.06f, 0.08f, 7.6f), mats["DarkWoodTrim"], false, true)
                .transform.localRotation = Quaternion.Euler(-26.56f, 0f, 0f);
            CreateBox(root.transform, "Handrail_East", new Vector3(1.70f, 2.55f, 3.6f), new Vector3(0.06f, 0.08f, 7.6f), mats["DarkWoodTrim"], false, true)
                .transform.localRotation = Quaternion.Euler(-26.56f, 0f, 0f);

            PlaceModel($"{ArtBase}/01_Environment/Hotel_Corridor/industrial_caged_sconce/industrial_caged_sconce_2k.fbx",
                root.transform, new Vector3(-1.74f, 3.6f, 3.6f), new Vector3(0f, 90f, 0f), 0.35f, false);

            GameObject lightGo = new GameObject("StairwellLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 4.6f, 3.6f);
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.95f, 0.78f, 0.50f);
            l.intensity = 2.4f;
            l.range = 10f;
            l.shadows = LightShadows.None;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabRoot}/PF_Staircase_16Steps.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildHotelScene(Dictionary<string, Material> mats, GameObject pfPlayer, GameObject pfDoor,
            GameObject pfElevator, GameObject pfCorridorSeg, GameObject pfStaircase)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting & Fog environment settings (1974 dark psychological horror)
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.075f, 0.068f, 0.058f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.06f, 0.055f, 0.048f);
            RenderSettings.fogDensity = 0.028f;

            GameObject envRoot = new GameObject("--- ENVIRONMENT ---");
            GameObject roomsRoot = new GameObject("--- ROOMS ---");
            GameObject elevRoot = new GameObject("--- ELEVATOR ---");
            GameObject propsRoot = new GameObject("--- PROPS ---");
            GameObject lightingRoot = new GameObject("--- LIGHTING_AND_VFX ---");

            // 1. Hotel Entrance & Reception & Elevator Lobby (Z: -14 to +2, X: -6 to +6)
            BuildEntranceReceptionLobby(envRoot.transform, elevRoot.transform, propsRoot.transform, lightingRoot.transform, mats, pfDoor, pfElevator);

            // 2. 60-Metre Corridor (Z: +2 to +62, 10 segments x 6m)
            // Room doorway segments: Z=14 (seg 2, East -> 210), Z=28 (seg 4, West -> 212), Z=42 (seg 6, East -> 214), Z=54 (seg 8, West -> 216)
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

                // Budgeted warm fluorescent point lights every 12m (5 corridor lights total)
                if (i % 2 == 0)
                {
                    AddPointLight(lightingRoot.transform, $"CorridorLight_{i + 1:00}", new Vector3(0f, 3.05f, zStart + 3f),
                        new Color(0.95f, 0.85f, 0.56f), 2.5f, 11f, LightShadows.None);
                }
            }

            // Corridor dressing props
            BuildCorridorProps(propsRoot.transform, mats);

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

            // 5. Attic (Z: +69.2 to +81.2, Y: +3.6)
            BuildAttic(envRoot.transform, propsRoot.transform, lightingRoot.transform, mats);

            // 6. Global URP Volume + Ambient Audio
            BuildPostProcessVolume(lightingRoot.transform);
            AddAmbientAudio(lightingRoot.transform);

            // 7. Player Spawn at Hotel Entrance
            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(pfPlayer);
            player.name = "Player";
            player.transform.position = new Vector3(0f, 0.05f, -11.5f);
            player.transform.rotation = Quaternion.identity;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
        }

        private static void BuildEntranceReceptionLobby(Transform envRoot, Transform elevRoot, Transform propsRoot,
            Transform lightRoot, Dictionary<string, Material> mats, GameObject pfDoor, GameObject pfElevator)
        {
            GameObject lobby = new GameObject("Entrance_Reception_Lobby");
            lobby.transform.SetParent(envRoot, false);

            var floor = CreateBox(lobby.transform, "LobbyFloor", new Vector3(0f, -0.25f, -6f), new Vector3(12f, 0.5f, 16f), mats["WoodFloor"], true, true);
            floor.AddComponent<FootstepSurface>().SetSurfaceType(SurfaceMaterialType.Wood);

            var runner = CreateBox(lobby.transform, "LobbyCarpetRunner", new Vector3(0f, 0.005f, -6f), new Vector3(3.4f, 0.01f, 15.8f), mats["Carpet"], true, true);
            runner.AddComponent<FootstepSurface>().SetSurfaceType(SurfaceMaterialType.Carpet);

            CreateBox(lobby.transform, "LobbyCeiling", new Vector3(0f, 3.65f, -6f), new Vector3(12f, 0.1f, 16f), mats["Ceiling"], true, true);

            // South Entrance Wall (Z = -14)
            CreateBox(lobby.transform, "Wall_Entrance_South", new Vector3(0f, 1.8f, -14.05f), new Vector3(12f, 3.6f, 0.1f), mats["Plaster"], true, true);

            // East Wall (X = +6)
            CreateBox(lobby.transform, "Wall_Lobby_East", new Vector3(6.05f, 1.8f, -6f), new Vector3(0.1f, 3.6f, 16f), mats["Wallpaper"], true, true);

            // West Wall split around Elevator opening (Z: -2.3 to +0.3)
            CreateBox(lobby.transform, "Wall_Lobby_West_South", new Vector3(-6.05f, 1.8f, -8.15f), new Vector3(0.1f, 3.6f, 11.7f), mats["Wallpaper"], true, true);
            CreateBox(lobby.transform, "Wall_Lobby_West_North", new Vector3(-6.05f, 1.8f, 1.15f), new Vector3(0.1f, 3.6f, 1.7f), mats["Wallpaper"], true, true);
            CreateBox(lobby.transform, "Wall_Lobby_West_AboveElev", new Vector3(-6.05f, 3.2f, -1.0f), new Vector3(0.1f, 0.8f, 2.6f), mats["Wallpaper"], true, true);

            // North Lobby Wall split around 4.5m Corridor opening (X: -2.25 to +2.25)
            CreateBox(lobby.transform, "Wall_Lobby_North_West", new Vector3(-4.125f, 1.8f, 2.0f), new Vector3(3.75f, 3.6f, 0.12f), mats["Wallpaper"], true, true);
            CreateBox(lobby.transform, "Wall_Lobby_North_East", new Vector3(4.125f, 1.8f, 2.0f), new Vector3(3.75f, 3.6f, 0.12f), mats["Wallpaper"], true, true);
            CreateBox(lobby.transform, "Wall_Lobby_North_Header", new Vector3(0f, 3.5f, 2.0f), new Vector3(4.5f, 0.2f, 0.12f), mats["DarkWoodTrim"], true, true);

            // Vintage Elevator Instance
            GameObject elev = (GameObject)PrefabUtility.InstantiatePrefab(pfElevator);
            elev.name = "VintageSovietElevator";
            elev.transform.SetParent(elevRoot, false);
            elev.transform.position = new Vector3(-6.0f, 0f, -1.0f);

            // Reception Desk & Props (East side)
            PlaceModel($"{ArtBase}/03_Furniture/Reception/Antique_Wooden_Desk/source/desk.fbx",
                propsRoot, new Vector3(4.2f, 0f, -8.5f), new Vector3(0f, -90f, 0f), 0.78f, true);
            PlaceModel($"{ArtBase}/03_Furniture/Reception/CashRegister_01/CashRegister_01_2k.fbx",
                propsRoot, new Vector3(4.1f, 0.78f, -9.1f), new Vector3(0f, -90f, 0f), 0.35f, false);
            PlaceModel($"{ArtBase}/03_Furniture/Decorations/Old_Wall_Telephone_Webster3D/source/Old_Telephone.fbx",
                propsRoot, new Vector3(5.92f, 1.35f, -7.8f), new Vector3(0f, -90f, 0f), 0.42f, false);
            PlaceModel($"{ArtBase}/03_Furniture/Reception/wooden_bookshelf_worn/wooden_bookshelf_worn_2k.fbx",
                propsRoot, new Vector3(5.65f, 0f, -8.5f), new Vector3(0f, -90f, 0f), 2.1f, true);
            PlaceModel($"{ArtBase}/03_Furniture/Chairs/ArmChair_01/ArmChair_01_2k.fbx",
                propsRoot, new Vector3(5.1f, 0f, -8.5f), new Vector3(0f, -90f, 0f), 0.98f, true);

            // Inspectable Incident Report on Reception Desk
            GameObject repSheet = CreateBox(propsRoot, "IncidentReport_Claim4471M", new Vector3(3.9f, 0.80f, -8.0f), new Vector3(0.32f, 0.01f, 0.42f), mats["IncidentReport"], true, false);
            var repNote = repSheet.AddComponent<InspectableProp>();
            var soRep = new SerializedObject(repNote);
            soRep.FindProperty("propName").stringValue = "Incident Report (Claim 4471-M)";
            soRep.FindProperty("inspectionMessage").stringValue = "Claim 4471-M: Marrow Point Residences (1974). Investigator: I. Hale. Rule: If something is different, go back.";
            soRep.ApplyModifiedPropertiesWithoutUndo();

            // Lobby Seating & Decor (West side)
            PlaceModel($"{ArtBase}/03_Furniture/Chairs/Sofa_01/Sofa_01_2k.fbx",
                propsRoot, new Vector3(-4.5f, 0f, -8.5f), new Vector3(0f, 90f, 0f), 0.88f, true);
            PlaceModel($"{ArtBase}/03_Furniture/Tables/CoffeeTable_01/CoffeeTable_01_2k.fbx",
                propsRoot, new Vector3(-3.0f, 0f, -8.5f), Vector3.zero, 0.48f, true);
            PlaceModel($"{ArtBase}/03_Furniture/Decorations/Vase_Of_Dried_Flowers/source/Dried flowers/driedflowers.fbx",
                propsRoot, new Vector3(-3.0f, 0.48f, -8.5f), Vector3.zero, 0.45f, false);
            PlaceModel($"{ArtBase}/03_Furniture/Decorations/vintage_suitcase/vintage_suitcase_2k.fbx",
                propsRoot, new Vector3(-2.1f, 0f, -11.5f), new Vector3(0f, 22f, 0f), 0.45f, true);
            PlaceModel($"{ArtBase}/03_Furniture/Decorations/Victorian_Curtain/source/Curtain_Victorian.fbx",
                propsRoot, new Vector3(-5.85f, 0f, -12.2f), new Vector3(0f, 90f, 0f), 3.1f, false);
            PlaceModel($"{ArtBase}/03_Furniture/Decorations/Chandelier_01/Chandelier_01_2k.fbx",
                propsRoot, new Vector3(0f, 2.55f, -7.0f), Vector3.zero, 1.0f, false);

            // Cork Noticeboard + 11 Pins in Elevator Lobby
            PlaceModel($"{ArtBase}/04_Story_Props/Noticeboard/Corkboard/source/SM_Bunker_CorkBoard_A/SM_Bunker_CorkBoard_A.fbx",
                propsRoot, new Vector3(-4.0f, 1.15f, 1.88f), new Vector3(0f, 180f, 0f), 1.05f, false);
            for (int p = 0; p < 11; p++)
            {
                float px = -4.35f + (p % 6) * 0.14f;
                float py = 1.68f - (p / 6) * 0.22f;
                PlaceModel($"{ArtBase}/04_Story_Props/Noticeboard/Push_Pin/source/Push Pin - Export - Sketchfab.fbx",
                    propsRoot, new Vector3(px, py, 1.82f), new Vector3(90f, 0f, 0f), 0.03f, false);
            }

            // Lobby Lights
            AddPointLight(lightRoot, "Lobby_ChandelierLight", new Vector3(0f, 2.7f, -7.0f), new Color(1.0f, 0.84f, 0.56f), 4.2f, 14f, LightShadows.Soft);
            AddPointLight(lightRoot, "ElevatorLobby_Light", new Vector3(-2.5f, 3.0f, -1.0f), new Color(0.95f, 0.82f, 0.54f), 2.8f, 10f, LightShadows.None);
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

            // Split wall around 1.3m door opening (z: 2.35 to 3.65, height 2.35)
            CreateBox(seg.transform, "Wall_Door_South", new Vector3(doorX, 1.7f, 1.175f), new Vector3(0.1f, 3.4f, 2.35f), mats["Wallpaper"], true, true);
            CreateBox(seg.transform, "Wall_Door_North", new Vector3(doorX, 1.7f, 4.825f), new Vector3(0.1f, 3.4f, 2.35f), mats["Wallpaper"], true, true);
            CreateBox(seg.transform, "Wall_Door_Header", new Vector3(doorX, 2.875f, 3f), new Vector3(0.1f, 1.05f, 1.3f), mats["Wallpaper"], true, true);

            PlaceModel($"{ArtBase}/01_Environment/Hotel_Corridor/Weathered_Fluorescent_Light/source/fluroscentlight2.fbx",
                seg.transform, new Vector3(0f, 3.36f, 3f), Vector3.zero, 0.25f, false);
            CreateBox(seg.transform, "FluorescentTube", new Vector3(0f, 3.30f, 3f), new Vector3(0.18f, 0.04f, 1.25f), mats["Fluorescent"], false, true);
        }

        private static void BuildCorridorProps(Transform propsRoot, Dictionary<string, Material> mats)
        {
            // Woman with Lamp painting at Z = 22 (West wall)
            PlaceModel($"{ArtBase}/04_Story_Props/Paintings/fancy_picture_frame_01/fancy_picture_frame_01_2k.fbx",
                propsRoot, new Vector3(-2.18f, 1.65f, 22f), new Vector3(0f, 90f, 0f), 1.0f, false);
            CreateBox(propsRoot, "WomanWithLamp_Canvas", new Vector3(-2.16f, 1.65f, 22f), new Vector3(0.02f, 0.82f, 0.56f), mats["WomanLamp"], false, true);

            // Corridor console tables, sconces, wheelchair, rusted can
            PlaceModel($"{ArtBase}/03_Furniture/Tables/ClassicConsole_01/ClassicConsole_01_2k.fbx",
                propsRoot, new Vector3(1.85f, 0f, 9.5f), new Vector3(0f, -90f, 0f), 0.82f, true);
            PlaceModel($"{ArtBase}/03_Furniture/Decorations/brass_candleholders/brass_candleholders_2k.fbx",
                propsRoot, new Vector3(1.85f, 0.82f, 9.5f), Vector3.zero, 0.28f, false);
            PlaceModel($"{ArtBase}/03_Furniture/Decorations/wheelchair_01/wheelchair_01_2k.fbx",
                propsRoot, new Vector3(-1.55f, 0f, 35.5f), new Vector3(0f, 145f, 0f), 0.95f, true);
            PlaceModel($"{ArtBase}/03_Furniture/Decorations/can_rusted/can_rusted_2k.fbx",
                propsRoot, new Vector3(0.8f, 0.06f, 47.0f), new Vector3(90f, 25f, 0f), 0.14f, false);

            for (float z = 8f; z < 60f; z += 12f)
            {
                PlaceModel($"{ArtBase}/01_Environment/Hotel_Corridor/industrial_wall_sconce/industrial_wall_sconce_2k.fbx",
                    propsRoot, new Vector3(-2.2f, 2.2f, z), new Vector3(0f, 90f, 0f), 0.35f, false);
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
            CreateBox(room.transform, "Wall_South", new Vector3(0f, 1.6f, -3.05f), new Vector3(6f, 3.2f, 0.1f), mats["Wallpaper"], true, true);
            CreateBox(room.transform, "Wall_North", new Vector3(0f, 1.6f, 3.05f), new Vector3(6f, 3.2f, 0.1f), mats["Wallpaper"], true, true);

            // Hinged door aligned to corridor doorway opening
            GameObject doorGo = (GameObject)PrefabUtility.InstantiatePrefab(pfDoor);
            doorGo.name = $"Door_{roomNum}";
            doorGo.transform.SetParent(room.transform, false);
            doorGo.transform.localPosition = new Vector3(eastSide ? -3.0f : 3.0f, 0f, 0f);
            doorGo.transform.localRotation = Quaternion.Euler(0f, eastSide ? -90f : 90f, 0f);

            var doorComp = doorGo.GetComponent<InteractableDoor>();
            var soDoor = new SerializedObject(doorComp);
            soDoor.FindProperty("doorLabel").stringValue = $"Room {roomNum}";
            soDoor.ApplyModifiedPropertiesWithoutUndo();

            // Brass room plaque on corridor side
            CreateBox(room.transform, $"Plaque_{roomNum}", new Vector3(eastSide ? -3.12f : 3.12f, 1.65f, -0.88f),
                new Vector3(0.02f, 0.18f, 0.34f), mats[$"Plaque_{roomNum}"], false, true);

            // Room Lighting
            AddPointLight(lightRoot, $"Room_{roomNum}_Light", center + new Vector3(0f, 2.85f, 0f),
                new Color(0.95f, 0.78f, 0.48f), 2.8f, 9.5f, LightShadows.None);

            // Furnish each room uniquely with verified downloaded assets
            if (styleIndex == 0) // Room 210
            {
                PlaceModel($"{ArtBase}/03_Furniture/Reception/old_bed_frame/old_bed_frame_2k.fbx", room.transform, new Vector3(1.5f, 0f, -1.2f), new Vector3(0f, -90f, 0f), 0.95f, true);
                PlaceModel($"{ArtBase}/03_Furniture/Tables/ClassicNightstand_01/ClassicNightstand_01_2k.fbx", room.transform, new Vector3(2.3f, 0f, 0.6f), new Vector3(0f, -90f, 0f), 0.65f, true);
                PlaceModel($"{ArtBase}/04_Story_Props/Lantern/vintage_oil_lamp/vintage_oil_lamp_2k.fbx", room.transform, new Vector3(2.3f, 0.65f, 0.6f), Vector3.zero, 0.34f, false);
                PlaceModel($"{ArtBase}/03_Furniture/Chairs/WoodenChair_01/WoodenChair_01_2k.fbx", room.transform, new Vector3(-0.8f, 0f, 1.8f), new Vector3(0f, 150f, 0f), 0.92f, true);
            }
            else if (styleIndex == 1) // Room 212
            {
                PlaceModel($"{ArtBase}/03_Furniture/Reception/GothicBed_01/GothicBed_01_2k.fbx", room.transform, new Vector3(-1.4f, 0f, -1.1f), new Vector3(0f, 90f, 0f), 1.15f, true);
                PlaceModel($"{ArtBase}/03_Furniture/Tables/WoodenTable_01/WoodenTable_01_2k.fbx", room.transform, new Vector3(-1.2f, 0f, 1.8f), Vector3.zero, 0.76f, true);
                PlaceModel($"{ArtBase}/03_Furniture/Chairs/GreenChair_01/GreenChair_01_2k.fbx", room.transform, new Vector3(-1.2f, 0f, 1.1f), Vector3.zero, 0.92f, true);
                PlaceModel($"{ArtBase}/04_Story_Props/Incident_Reports/clipboard/clipboard_2k.fbx", room.transform, new Vector3(-1.2f, 0.76f, 1.8f), Vector3.zero, 0.04f, false);
                PlaceModel($"{ArtBase}/03_Furniture/Decorations/mantel_clock_01/mantel_clock_01_2k.fbx", room.transform, new Vector3(-2.6f, 0.9f, 0.5f), new Vector3(0f, 90f, 0f), 0.35f, false);
            }
            else if (styleIndex == 2) // Room 214
            {
                PlaceModel($"{ArtBase}/03_Furniture/Chairs/Sofa_01/Sofa_01_2k.fbx", room.transform, new Vector3(1.9f, 0f, 0f), new Vector3(0f, -90f, 0f), 0.9f, true);
                PlaceModel($"{ArtBase}/03_Furniture/Chairs/Rockingchair_01/Rockingchair_01_2k.fbx", room.transform, new Vector3(-0.5f, 0f, 1.7f), new Vector3(0f, 200f, 0f), 0.98f, true);
                PlaceModel($"{ArtBase}/03_Furniture/Decorations/vintage_grandfather_clock_01/vintage_grandfather_clock_01_2k.fbx", room.transform, new Vector3(2.4f, 0f, -2.3f), new Vector3(0f, -45f, 0f), 2.15f, true);
                PlaceModel($"{ArtBase}/03_Furniture/Decorations/ornate_mirror_01/ornate_mirror_01_2k.fbx", room.transform, new Vector3(0f, 1.55f, -2.92f), Vector3.zero, 1.1f, false);
            }
            else // Room 216
            {
                PlaceModel($"{ArtBase}/03_Furniture/Reception/metal_office_desk/metal_office_desk_2k.fbx", room.transform, new Vector3(-1.5f, 0f, 1.5f), new Vector3(0f, 90f, 0f), 0.76f, true);
                PlaceModel($"{ArtBase}/03_Furniture/Chairs/painted_wooden_chair_02/painted_wooden_chair_02_2k.fbx", room.transform, new Vector3(-0.7f, 0f, 1.5f), new Vector3(0f, -90f, 0f), 0.90f, true);
                PlaceModel($"{ArtBase}/01_Environment/Attic/wooden_crate_01/wooden_crate_01_2k.fbx", room.transform, new Vector3(-2.1f, 0f, -1.8f), new Vector3(0f, 15f, 0f), 0.65f, true);
                PlaceModel($"{ArtBase}/04_Story_Props/Room_Numbers/Key_9_CC0/source/Key9.fbx", room.transform, new Vector3(-1.4f, 0.78f, 1.5f), new Vector3(90f, 0f, 30f), 0.04f, false);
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

            // Gable & side walls
            CreateBox(attic.transform, "AtticWall_North", new Vector3(0f, 1.7f, 6.05f), new Vector3(11f, 3.4f, 0.1f), mats["Plaster"], true, true);
            CreateBox(attic.transform, "AtticWall_West", new Vector3(-5.55f, 1.7f, 0f), new Vector3(0.1f, 3.4f, 12f), mats["Plaster"], true, true);
            CreateBox(attic.transform, "AtticWall_East", new Vector3(5.55f, 1.7f, 0f), new Vector3(0.1f, 3.4f, 12f), mats["Plaster"], true, true);

            // South wall split around 3.6m stair entry opening (X: -1.8 to +1.8)
            CreateBox(attic.transform, "AtticWall_South_West", new Vector3(-3.65f, 1.7f, -6.05f), new Vector3(3.7f, 3.4f, 0.1f), mats["Plaster"], true, true);
            CreateBox(attic.transform, "AtticWall_South_East", new Vector3(3.65f, 1.7f, -6.05f), new Vector3(3.7f, 3.4f, 0.1f), mats["Plaster"], true, true);

            // Pitched roof slopes
            var roofW = CreateBox(attic.transform, "RoofSlope_West", new Vector3(-2.9f, 4.1f, 0f), new Vector3(6.4f, 0.15f, 12.2f), mats["AtticWood"], true, true);
            roofW.transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
            var roofE = CreateBox(attic.transform, "RoofSlope_East", new Vector3(2.9f, 4.1f, 0f), new Vector3(6.4f, 0.15f, 12.2f), mats["AtticWood"], true, true);
            roofE.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);

            // Attic Props (Fireplace/Hearth, Ledger Table, Lantern, Daniel Wet Portrait, Crates, Ladder, Pipes)
            Vector3 atticOrigin = new Vector3(0f, 3.6f, 75.2f);
            PlaceModel($"{ArtBase}/01_Environment/Attic/scandinavian_masonry_heater/scandinavian_masonry_heater_2k.fbx",
                propsRoot, atticOrigin + new Vector3(0f, 0f, 4.9f), new Vector3(0f, 180f, 0f), 2.3f, true);
            PlaceModel($"{ArtBase}/03_Furniture/Tables/WoodenTable_02/WoodenTable_02_2k.fbx",
                propsRoot, atticOrigin + new Vector3(0f, 0f, 1.5f), Vector3.zero, 0.78f, true);
            PlaceModel($"{ArtBase}/04_Story_Props/Ledger/Book_Open/source/BookOpen.fbx",
                propsRoot, atticOrigin + new Vector3(-0.22f, 0.78f, 1.5f), new Vector3(0f, 12f, 0f), 0.12f, false);
            PlaceModel($"{ArtBase}/04_Story_Props/Lantern/Lantern_01/Lantern_01_2k.fbx",
                propsRoot, atticOrigin + new Vector3(0.32f, 0.78f, 1.45f), Vector3.zero, 0.36f, false);

            GameObject ledgerTrigger = CreateBox(propsRoot, "AtticLedger_Inspect", atticOrigin + new Vector3(-0.22f, 0.84f, 1.5f), new Vector3(0.42f, 0.16f, 0.32f), mats["DarkWoodTrim"], true, false);
            ledgerTrigger.GetComponent<MeshRenderer>().enabled = false;
            var ledgerProp = ledgerTrigger.AddComponent<InspectableProp>();
            var soL = new SerializedObject(ledgerProp);
            soL.FindProperty("propName").stringValue = "Marrow Point Ledger";
            soL.FindProperty("inspectionMessage").stringValue = "Aurelio Marrow's 1974 Ledger. Pages list room occupants back to Daniel Reyes.";
            soL.ApplyModifiedPropertiesWithoutUndo();

            // Daniel Reyes Wet Portrait on West Attic Wall
            PlaceModel($"{ArtBase}/04_Story_Props/Paintings/fancy_picture_frame_02/fancy_picture_frame_02_2k.fbx",
                propsRoot, atticOrigin + new Vector3(-5.42f, 1.75f, 1.2f), new Vector3(0f, 90f, 0f), 1.1f, false);
            CreateBox(propsRoot, "DanielPortrait_Canvas", atticOrigin + new Vector3(-5.39f, 1.75f, 1.2f), new Vector3(0.02f, 0.88f, 0.60f), mats["DanielPortrait"], false, true);

            PlaceModel($"{ArtBase}/01_Environment/Attic/wooden_ladder/wooden_ladder_2k.fbx",
                propsRoot, atticOrigin + new Vector3(4.5f, 0f, 3.2f), new Vector3(-16f, -90f, 0f), 2.8f, true);
            PlaceModel($"{ArtBase}/01_Environment/Attic/wooden_crate_02/wooden_crate_02_2k.fbx",
                propsRoot, atticOrigin + new Vector3(-3.8f, 0f, -2.5f), new Vector3(0f, 30f, 0f), 0.75f, true);
            PlaceModel($"{ArtBase}/01_Environment/Attic/pull_chain_light_socket/pull_chain_light_socket_2k.fbx",
                propsRoot, atticOrigin + new Vector3(0f, 4.6f, 1.5f), Vector3.zero, 0.35f, false);

            AddPointLight(lightRoot, "Attic_LanternLight", atticOrigin + new Vector3(0.32f, 1.15f, 1.45f),
                new Color(1.0f, 0.65f, 0.30f), 3.4f, 11f, LightShadows.None);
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

            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);

            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.45f);
            bloom.threshold.Override(1.1f);

            var vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.04f, 0.03f, 0.03f));
            vignette.intensity.Override(0.32f);
            vignette.smoothness.Override(0.45f);

            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Medium2);
            grain.intensity.Override(0.28f);
            grain.response.Override(0.8f);

            var ca = profile.Add<ChromaticAberration>(true);
            ca.intensity.Override(0.04f);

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
            src.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{ArtBase}/08_Audio/Ambience/Ambient_Horror/ambient_horror_0.ogg");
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

        private static GameObject PlaceModel(string assetPath, Transform parent, Vector3 pos, Vector3 euler,
            float targetHeightMeters, bool addBoxCollider)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (asset == null)
            {
                Debug.LogWarning($"[MarrowPointBuilder] Missing model at path: {assetPath}");
                return null;
            }
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            inst.transform.SetParent(parent, false);
            inst.transform.position = pos;
            inst.transform.rotation = Quaternion.Euler(euler);

            if (targetHeightMeters > 0f)
            {
                Bounds b = CalculateBounds(inst);
                float refSize = Mathf.Max(b.size.y, Mathf.Max(b.size.x, b.size.z) * 0.45f);
                if (refSize > 0.001f)
                {
                    float factor = targetHeightMeters / refSize;
                    inst.transform.localScale *= factor;
                }
                // Ground bottom to pos.y and center X/Z on pos so off-center FBX pivots never block corridors
                Bounds bScaled = CalculateBounds(inst);
                Vector3 offset = new Vector3(pos.x - bScaled.center.x, pos.y - bScaled.min.y, pos.z - bScaled.center.z);
                inst.transform.position += offset;
            }

            if (addBoxCollider)
            {
                Bounds b = CalculateBounds(inst);
                var bc = inst.AddComponent<BoxCollider>();
                bc.center = inst.transform.InverseTransformPoint(b.center);
                Vector3 lossy = inst.transform.lossyScale;
                bc.size = new Vector3(
                    Mathf.Abs(lossy.x) > 0.0001f ? b.size.x / Mathf.Abs(lossy.x) : b.size.x,
                    Mathf.Abs(lossy.y) > 0.0001f ? b.size.y / Mathf.Abs(lossy.y) : b.size.y,
                    Mathf.Abs(lossy.z) > 0.0001f ? b.size.z / Mathf.Abs(lossy.z) : b.size.z);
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

        private static void AddPointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range, LightShadows shadows)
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
            l.lightmapBakeType = LightmapBakeType.Mixed;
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
