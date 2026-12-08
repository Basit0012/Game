using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EndlessHallway.Anomalies;
using EndlessHallway.Finale;
using EndlessHallway.Interaction;
using EndlessHallway.Lighting;
using EndlessHallway.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace EndlessHallway.Editor
{
    /// <summary>
    /// Upgrades Hotel_MarrowPoint.unity into a cohesive, stylized Courage-inspired
    /// asset-driven horror world with zero primitive placeholders, multi-tier LODs,
    /// URP Particle VFX, light probes, baked indirect illumination, and occlusion culling.
    /// </summary>
    public static class HorrorWorldUpgradeEditor
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hotel_MarrowPoint.unity";
        private const string DownloadedBase = "Assets/_Project/Art/DownloadedAssets";
        private const string StylizedDir = "Assets/_Project/Art/StylizedHorror";
        private const string DriedFlowersLodFbx = StylizedDir + "/DecimatedLODs/DriedFlowers_LODs.fbx";
        private const string CurtainLodFbx = StylizedDir + "/DecimatedLODs/VictorianCurtain_LODs.fbx";
        private const string FloodLightsLodFbx = StylizedDir + "/DecimatedLODs/FloodLights_LODs.fbx";
        private const string ElevatorFbx = StylizedDir + "/MarrowPoint_SovietElevator.fbx";
        private const string DoorsFbx = StylizedDir + "/MarrowPoint_DoorsAndPlaques.fbx";
        private const string PropsFbx = StylizedDir + "/MarrowPoint_StylizedHorrorProps.fbx";
        private const string ArchFbx = StylizedDir + "/MarrowPoint_CorridorArchitecture.fbx";
        private const string ParticlesBase = DownloadedBase + "/09_VFX/Particles/Kenney_Particle_Pack/PNG (Transparent)";

        [MenuItem("Endless Hallway/Upgrade World - Assets, VFX & Optimization")]
        public static void RunCompleteWorldUpgrade()
        {
            UpgradeWorldWithoutBake(runTextures: true);
            BakeLightingSafe(asyncBake: false);
            SaveUpgradedScene();
            Debug.Log("[HorrorWorldUpgrade] Complete asset-driven horror world upgrade, LODs, VFX, light bake, and occlusion culling completed.");
        }

        public static void UpgradeWorldWithoutBake(bool runTextures = false)
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            if (runTextures)
            {
                HorrorAssetMaterializer.PrepareAllModelsAndMaterials();
            }
            else
            {
                HorrorAssetMaterializer.PrepareModelsAndMaterialsOnly();
            }

            Transform envRoot = EnsureRoot("--- ENVIRONMENT ---");
            Transform roomsRoot = EnsureRoot("--- ROOMS ---");
            Transform elevRoot = EnsureRoot("--- ELEVATOR ---");
            Transform propsRoot = EnsureRoot("--- PROPS ---");
            Transform lightRoot = EnsureRoot("--- LIGHTING_AND_VFX ---");
            Transform upgradeRoot = GetOrRecreateChild(envRoot, "__WorldUpgrade_Visuals");

            PurgeLegacyUpgradeArtifacts();

            UpgradeElevator(elevRoot);
            UpgradeAllDoorsAndPlaques(roomsRoot, propsRoot, envRoot);
            UpgradeCorridorArchitectureAndFixtures(envRoot, propsRoot, upgradeRoot, lightRoot);
            UpgradeStaircase(envRoot);
            UpgradeReceptionAndLobby(envRoot, propsRoot, lightRoot, upgradeRoot);
            UpgradeAllRooms(roomsRoot);
            UpgradeAtticAndVfx(envRoot, propsRoot, lightRoot);
            UpgradeEpilogueVisuals();
            UpgradeCinematicEvidenceProps(envRoot);
            UpgradeHeavyPropLods(propsRoot, roomsRoot);
            // Re-align everything the steps above spawned (wall clipping, doors, floating props, room layouts).
            EndlessHallway.EditorTools.HotelSetDressingPass.Apply();

            BuildLightProbesAndRefineLighting(lightRoot, roomsRoot);
            ConfigureStaticFlagsAndLodGroups();
            EnsureOcclusionAreas(envRoot);
            // Clear thin-wall Umbra occlusion data and delete stale disk asset to prevent false culling across 0.10m interior partitions.
            StaticOcclusionCulling.Clear();
            string occAsset = "Assets/_Project/Scenes/Hotel_MarrowPoint/OcclusionCullingData.asset";
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(occAsset) != null)
            {
                AssetDatabase.DeleteAsset(occAsset);
            }

            SaveUpgradedScene();
            Debug.Log("[HorrorWorldUpgrade] Scene geometry, VFX, LODs, light probes, and occlusion culling completed (ready for light bake).");
        }

        public static void StartAsyncLightingBake()
        {
            BakeLightingSafe(asyncBake: true);
        }

        public static void SaveUpgradedScene()
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
        }

        // =========================================================================
        // 1. SOVIET CAGE ELEVATOR (RETAINING SLIDING DOORS & SCRIPT ANCHORS)
        // =========================================================================
        private static void UpgradeElevator(Transform elevRoot)
        {
            GameObject elev = GameObject.Find("VintageSovietElevator");
            if (elev == null) return;

            ClearExistingVisualMounts(elev.transform, "__ElevUpgrade");

            // Hide primitive cube shells while preserving GateDoor transforms, CallButtonGlow, CabinBtn_1/2, Mirror_Glass, BrassCounterPlate
            string[] stripMeshNames =
            {
                "BrassFrame_Left", "BrassFrame_Right", "BrassFrame_Top",
                "OakPilaster_Left", "OakPilaster_Right", "OakCornice_Header",
                "BrassThresholdSill", "CabinMirror_Frame", "BrassHandrail_Back",
                "BrassHandrail_North", "CabinControlPanel", "CallButtonPanel",
                "GateDoor_Left", "GateDoor_Right"
            };

            foreach (string n in stripMeshNames)
            {
                Transform tr = FindDescendant(elev.transform, n);
                if (tr != null)
                {
                    StripPrimitiveRenderer(tr.gameObject);
                }
            }

            // Instantiate sculpted Blender Soviet elevator surround + interior cabin trim rotated 180 deg around Y so cabin spans -2.4..0
            MountSubAsset(ElevatorFbx, "Elev_PortalAndCabin", elev.transform, "__ElevUpgrade_Portal",
                Vector3.zero, new Vector3(0f, 180f, 0f), Vector3.one, true, false);

            // Attach articulated 3D scissor-trellis accordion gates onto GateDoor_Left and GateDoor_Right so InteractableElevator animates them!
            Transform leftDoor = FindDescendant(elev.transform, "GateDoor_Left");
            if (leftDoor != null)
            {
                MountSubAsset(ElevatorFbx, "GateMesh_Left", leftDoor, "__ElevUpgrade_GateL",
                    Vector3.zero, new Vector3(0f, 180f, 0f), Vector3.one, false, false);
            }

            Transform rightDoor = FindDescendant(elev.transform, "GateDoor_Right");
            if (rightDoor != null)
            {
                MountSubAsset(ElevatorFbx, "GateMesh_Right", rightDoor, "__ElevUpgrade_GateR",
                    Vector3.zero, new Vector3(0f, 180f, 0f), Vector3.one, false, false);
            }

            // Mount unused ElevatorHardware FBXs from 10_ImportedLibrary (call plate, vintage floor dial, cabin emergency phone, brass handrail)
            string elevHwDir = $"{DownloadedBase}/10_ImportedLibrary/ElevatorHardware";
            PlaceHeightFitted($"{elevHwDir}/002_brass_call_button_plate.fbx", elev.transform, "__ElevUpgrade_CallPlate",
                new Vector3(-5.93f, 1.15f, -2.02f), new Vector3(0f, 90f, 0f), 0.24f, false);
            PlaceHeightFitted($"{elevHwDir}/004_vintage_brass_floor_indicator.fbx", elev.transform, "__ElevUpgrade_FloorDial",
                new Vector3(-5.93f, 2.55f, -1.00f), new Vector3(0f, 90f, 0f), 0.26f, false);
            PlaceHeightFitted($"{elevHwDir}/005_emergency_telephone_box.fbx", elev.transform, "__ElevUpgrade_CabinPhone",
                new Vector3(-8.22f, 1.15f, -1.65f), new Vector3(0f, 90f, 0f), 0.34f, false);
            PlaceHeightFitted($"{elevHwDir}/021_curved_brass_handrail.fbx", elev.transform, "__ElevUpgrade_BrassRail",
                new Vector3(-8.24f, 0.96f, -1.00f), new Vector3(0f, 90f, 0f), 0.14f, false);
        }

        // =========================================================================
        // 2. HOTEL ROOM DOORS, ATTIC DOOR, EPILOGUE DOORS & BRASS PLAQUES
        // =========================================================================
        private static void UpgradeAllDoorsAndPlaques(Transform roomsRoot, Transform propsRoot, Transform envRoot)
        {
            // Room Doors 210, 212, 214, 216
            string[] roomNums = { "210", "212", "214", "216" };
            foreach (string num in roomNums)
            {
                GameObject doorGo = GameObject.Find($"Door_{num}");
                if (doorGo != null)
                {
                    ClearExistingVisualMounts(doorGo.transform, "__DoorUpgrade");
                    StripPrimitiveRenderer(FindDescendant(doorGo.transform, "Frame_Left")?.gameObject);
                    StripPrimitiveRenderer(FindDescendant(doorGo.transform, "Frame_Right")?.gameObject);
                    StripPrimitiveRenderer(FindDescendant(doorGo.transform, "Frame_Top")?.gameObject);

                    MountSubAsset(DoorsFbx, "HotelDoorFrame_Asset", doorGo.transform, "__DoorUpgrade_Frame",
                        Vector3.zero, new Vector3(0f, 180f, 0f), Vector3.one, true, false);

                    Transform leaf = FindDescendant(doorGo.transform, "DoorLeaf");
                    if (leaf != null)
                    {
                        // Strip DoorLeaf Cube & Handle Cubes (preserving HingePivot + DoorLeaf BoxCollider + InteractableDoor)
                        StripPrimitiveRenderer(leaf.gameObject);
                        StripPrimitiveRenderer(FindDescendant(leaf, "Handle_Front")?.gameObject);
                        StripPrimitiveRenderer(FindDescendant(leaf, "Handle_Back")?.gameObject);

                        Transform hinge = leaf.parent; // HingePivot at x = -0.56
                        MountSubAsset(DoorsFbx, "HotelDoorLeaf_Asset", hinge, "__DoorUpgrade_Leaf",
                            Vector3.zero, new Vector3(0f, 180f, 0f), Vector3.one, false, false);
                    }
                }

                // Ornate brass plaque bezel around Plaque_{num}
                GameObject plaque = GameObject.Find($"Plaque_{num}");
                if (plaque != null)
                {
                    AddBrassPlaqueBezel(plaque.transform, new Vector3(0.36f, 0.19f, 1f), new Vector3(0f, 90f, 0f));
                }
            }

            // Attic Door (heavy forged-iron braced timber door under AtticDoor_Pivot)
            Transform atticPivot = GameObject.Find("AtticDoor_Pivot")?.transform;
            if (atticPivot != null)
            {
                ClearExistingVisualMounts(atticPivot, "__AtticDoorUpgrade");
                string[] stripAttic = { "AtticDoor_Leaf", "DoorBrace_Top", "DoorBrace_Mid", "DoorBrace_Bottom", "DoorBrace_Diagonal", "DoorHandle" };
                foreach (string s in stripAttic)
                {
                    StripPrimitiveRenderer(atticPivot.Find(s)?.gameObject);
                }

                MountSubAsset(DoorsFbx, "AtticDoorLeaf_Asset", atticPivot, "__AtticDoorUpgrade_Leaf",
                    Vector3.zero, new Vector3(0f, 180f, 0f), Vector3.one, false, false);
            }

            // Epilogue Apartment Hallway Doors (include inactive!)
            GameObject epilogue = FindSceneObjectInactive("Epilogue_ApartmentHallway");
            if (epilogue != null)
            {
                ClearExistingVisualMounts(epilogue.transform, "__EpUpgrade");
                string[] epDoors = { "EpilogueDoor_4A", "EpilogueDoor_4B", "EpilogueDoor_4C", "EpilogueEndDoor" };
                foreach (string dn in epDoors)
                {
                    Transform dtr = epilogue.transform.Find(dn);
                    if (dtr == null) continue;
                    StripPrimitiveRenderer(dtr.gameObject);
                    StripPrimitiveRenderer(dtr.Find("EndDoorHandle")?.gameObject);
                    StripPrimitiveRenderer(epilogue.transform.Find(dn + "_Frame")?.gameObject);

                    bool isEnd = dn == "EpilogueEndDoor";
                    Vector3 pivotRot = isEnd ? Vector3.zero : new Vector3(0f, dtr.localPosition.x > 0f ? 270f : 90f, 0f);
                    Vector3 basePos = new Vector3(dtr.localPosition.x, 0f, dtr.localPosition.z);

                    GameObject epPivot = new GameObject($"__EpUpgrade_Pivot_{dn}");
                    epPivot.transform.SetParent(epilogue.transform, false);
                    epPivot.transform.localPosition = basePos;
                    epPivot.transform.localRotation = Quaternion.Euler(pivotRot);

                    MountSubAsset(DoorsFbx, "HotelDoorFrame_Asset", epPivot.transform, $"__EpUpgrade_Frame_{dn}",
                        Vector3.zero, new Vector3(0f, 180f, 0f), Vector3.one, true, true);
                    MountSubAsset(DoorsFbx, "HotelDoorLeaf_Asset", epPivot.transform, $"__EpUpgrade_Leaf_{dn}",
                        new Vector3(-0.56f, 0f, 0f), new Vector3(0f, 180f, 0f), Vector3.one, true, true);
                }

                Transform epPlaque = epilogue.transform.Find("EpiloguePlaque_4B");
                if (epPlaque != null)
                {
                    AddBrassPlaqueBezel(epPlaque, new Vector3(0.30f, 0.16f, 1f), new Vector3(0f, 90f, 0f));
                }
            }

            // Decision & LeaveHim plaques
            foreach (string pn in new[] { "DecisionPlaque_GoOn", "DecisionPlaque_GoBack", "Finale_LeaveHimPlaque" })
            {
                GameObject pq = GameObject.Find(pn);
                if (pq != null)
                {
                    AddBrassPlaqueBezel(pq.transform, new Vector3(0.38f, 0.42f, 1f), Vector3.zero);
                }
            }
        }

        // =========================================================================
        // 3. CORRIDOR ARCHITECTURE, WEATHERED FLUORESCENTS, PIPES, ELECTRICAL BOXES
        // =========================================================================
        private static void UpgradeCorridorArchitectureAndFixtures(
            Transform envRoot, Transform propsRoot, Transform upgradeRoot, Transform lightRoot)
        {
            ClearExistingVisualMounts(upgradeRoot, "__CorridorUpgrade");

            // Grand Entrance Arch Portal between Lobby & Corridor at Z=2.0
            MountSubAsset(ArchFbx, "Asset_LobbyCorridorPortal", upgradeRoot, "__CorridorUpgrade_LobbyPortal",
                new Vector3(0f, 0f, 2.0f), new Vector3(0f, 180f, 0f), Vector3.one, true, false);

            // Replace every CorridorSegment_XX / CorridorSegment_Door_XX FluorescentHousing Cube with Weathered_Fluorescent_Light FBX
            string fluoFbx = $"{DownloadedBase}/01_Environment/Hotel_Corridor/Weathered_Fluorescent_Light/source/fluroscentlight2.fbx";
            GameObject fluoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(fluoFbx);

            foreach (Transform seg in envRoot)
            {
                if (!seg.name.StartsWith("CorridorSegment")) continue;
                ClearExistingVisualMounts(seg, "__FluoModel");

                Transform oldHousing = seg.Find("FluorescentHousing");
                if (oldHousing != null)
                {
                    StripPrimitiveRenderer(oldHousing.gameObject);
                    if (fluoPrefab != null)
                    {
                        Transform tubeTr = seg.Find("FluorescentTube");
                        bool alignX = tubeTr != null && tubeTr.lossyScale.x > tubeTr.lossyScale.z;
                        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(fluoPrefab, seg);
                        inst.name = "__FluoModel_Fixture";
                        inst.transform.localPosition = new Vector3(0f, 3.36f, 3f);
                        // Preserve fluroscentlight2.fbx's native -90 X axis orientation so the fixture lies horizontally flush on the ceiling
                        inst.transform.localRotation = Quaternion.Euler(0f, alignX ? 90f : 0f, 0f) * Quaternion.Euler(-90f, 0f, 0f);
                        AlignTopToY(inst, seg.TransformPoint(new Vector3(0f, 3.40f, 3f)).y);
                        MarkStaticOccluder(inst, false, true);
                    }
                }
            }

            // Bay pilasters + overhead cross beams at 6m joints
            for (int i = 1; i <= 9; i++)
            {
                float z = 2f + i * 6f;
                MountSubAsset(ArchFbx, "Asset_CorridorBayRib", upgradeRoot, $"__CorridorUpgrade_BayRib_{i}",
                    new Vector3(0f, 0f, z), Vector3.zero, Vector3.one, true, false);
            }

            // Overhead continuous conduit/steam pipe runs along upper West corridor ceiling corner
            string pipePath = $"{DownloadedBase}/01_Environment/Attic/modular_industrial_pipes_01/modular_industrial_pipes_01_1k.fbx";
            for (float z = 6f; z <= 56f; z += 12f)
            {
                PlaceBestSubmeshOrModel(pipePath, new[] { "pipe02", "pipe03" },
                    upgradeRoot, $"__CorridorUpgrade_PipeW_{z:0}", new Vector3(-2.14f, 3.24f, z), new Vector3(90f, 0f, 0f), 1.95f, false);
            }

            // Wall electrical boxes, utility boxes, fire alarm & doorway wall light switches
            string powerBox = $"{DownloadedBase}/01_Environment/Hotel_Corridor/power_box_01/power_box_01_1k.fbx";
            string utilBox = $"{DownloadedBase}/01_Environment/Hotel_Corridor/utility_box_01/utility_box_01_1k.fbx";
            string fireAlarm = $"{DownloadedBase}/01_Environment/Hotel_Corridor/fire_alarm/fire_alarm_1k.fbx";

            PlaceHeightFitted(powerBox, upgradeRoot, "__CorridorUpgrade_PowerBox", new Vector3(-2.24f, 1.15f, 31.8f), new Vector3(0f, 90f, 0f), 0.72f, true);
            GameObject ubox = PlaceHeightFitted(utilBox, upgradeRoot, "__CorridorUpgrade_UtilBox", new Vector3(2.18f, 1.42f, 12.8f), new Vector3(0f, -90f, 0f), 0.32f, false);
            if (ubox != null)
            {
                Bounds ub = CalcWorldBounds(ubox);
                ubox.transform.position += new Vector3(2.24f - ub.max.x, 0f, 0f);
            }
            PlaceHeightFitted(fireAlarm, upgradeRoot, "__CorridorUpgrade_FireAlarm_S", new Vector3(2.24f, 1.55f, 4.2f), new Vector3(0f, -90f, 0f), 0.28f, false);
            PlaceHeightFitted(fireAlarm, upgradeRoot, "__CorridorUpgrade_FireAlarm_N", new Vector3(-2.24f, 1.55f, 59.5f), new Vector3(0f, 90f, 0f), 0.28f, false);

            // Place tactile Bakelite Wall Switch next to every room door & elevator
            var switches = new (Vector3 pos, Vector3 rot)[]
            {
                (new Vector3(2.24f, 1.25f, 18.0f), new Vector3(0f, 90f, 0f)),
                (new Vector3(-2.24f, 1.25f, 30.0f), new Vector3(0f, -90f, 0f)),
                (new Vector3(2.24f, 1.25f, 42.0f), new Vector3(0f, 90f, 0f)),
                (new Vector3(-2.24f, 1.25f, 54.0f), new Vector3(0f, -90f, 0f)),
                (new Vector3(-5.94f, 1.25f, -2.55f), new Vector3(0f, -90f, 0f))
            };
            for (int s = 0; s < switches.Length; s++)
            {
                MountSubAsset(PropsFbx, "Asset_WallSwitch", upgradeRoot, $"__CorridorUpgrade_Switch_{s}",
                    switches[s].pos, switches[s].rot, Vector3.one, false, false);
            }

            // Electrical spark particle emitter under flickering CorridorLight_05 (Z = 29)
            AddSparkEmitter(lightRoot, "__VFX_CorridorSparks_05", new Vector3(0f, 3.24f, 29.0f));

            // Dress all 10 corridor bays with alternating sconces, wall lamps, artwork, mirrors, and side alcoves (keeping center walkway clear)
            string wallLamp = $"{DownloadedBase}/01_Environment/Hotel_Corridor/industrial_wall_lamp/industrial_wall_lamp_2k.fbx";
            string wallSconce = $"{DownloadedBase}/01_Environment/Hotel_Corridor/industrial_wall_sconce/industrial_wall_sconce_2k.fbx";
            string fancyFrame1 = $"{DownloadedBase}/04_Story_Props/Paintings/fancy_picture_frame_01/fancy_picture_frame_01_2k.fbx";
            string fancyFrame2 = $"{DownloadedBase}/04_Story_Props/Paintings/fancy_picture_frame_02/fancy_picture_frame_02_2k.fbx";
            string hangFrame2 = $"{DownloadedBase}/04_Story_Props/Paintings/hanging_picture_frame_02/hanging_picture_frame_02_2k.fbx";
            string hangFrame3 = $"{DownloadedBase}/04_Story_Props/Paintings/hanging_picture_frame_03/hanging_picture_frame_03_2k.fbx";
            string mirrorFbx = $"{DownloadedBase}/03_Furniture/Decorations/ornate_mirror_01/ornate_mirror_01_2k.fbx";
            string consoleFbx = $"{DownloadedBase}/03_Furniture/Tables/ClassicConsole_01/ClassicConsole_01_2k.fbx";
            string paintedTbl = $"{DownloadedBase}/03_Furniture/Tables/painted_wooden_table/painted_wooden_table_2k.fbx";
            string sideTblTall = $"{DownloadedBase}/03_Furniture/Tables/side_table_tall_01/side_table_tall_01_2k.fbx";
            string ladder2 = $"{DownloadedBase}/01_Environment/Attic/wooden_ladder_02/wooden_ladder_02_2k.fbx";
            string greenChair = $"{DownloadedBase}/03_Furniture/Chairs/GreenChair_01/GreenChair_01_2k.fbx";
            string woodenChair = $"{DownloadedBase}/03_Furniture/Chairs/WoodenChair_01/WoodenChair_01_2k.fbx";
            string armChair = $"{DownloadedBase}/03_Furniture/Chairs/ArmChair_01/ArmChair_01_2k.fbx";
            string paintedChair = $"{DownloadedBase}/03_Furniture/Chairs/painted_wooden_chair_02/painted_wooden_chair_02_2k.fbx";
            string suitcase = $"{DownloadedBase}/03_Furniture/Decorations/vintage_suitcase/vintage_suitcase_2k.fbx";
            string trashCan = $"{DownloadedBase}/03_Furniture/Reception/metal_trash_can/metal_trash_can_2k.fbx";
            string lantern1 = $"{DownloadedBase}/04_Story_Props/Lantern/Lantern_01/Lantern_01_2k.fbx";
            string oilLamp = $"{DownloadedBase}/04_Story_Props/Lantern/vintage_oil_lamp/vintage_oil_lamp_2k.fbx";
            string woodLantern = $"{DownloadedBase}/04_Story_Props/Lantern/wooden_lantern_01/wooden_lantern_01_2k.fbx";
            string candle = $"{DownloadedBase}/03_Furniture/Decorations/brass_candleholders/brass_candleholders_2k.fbx";
            string mantelClk = $"{DownloadedBase}/03_Furniture/Decorations/mantel_clock_01/mantel_clock_01_2k.fbx";
            string wallClk = $"{DownloadedBase}/03_Furniture/Decorations/wall_clock/wall_clock_2k.fbx";
            string radioFbx = $"{DownloadedBase}/04_Story_Props/Horror/vintage_radio_transceiver/vintage_radio_transceiver_1k.fbx";
            string cassetteFbx = $"{DownloadedBase}/04_Story_Props/Horror/portable_cassette_player/portable_cassette_player_1k.fbx";
            string wetSign = $"{DownloadedBase}/01_Environment/Hotel_Corridor/WetFloorSign_01/WetFloorSign_01_1k.fbx";
            string crate1 = $"{DownloadedBase}/01_Environment/Attic/wooden_crate_01/wooden_crate_01_2k.fbx";
            string canRusted = $"{DownloadedBase}/03_Furniture/Decorations/can_rusted/can_rusted_2k.fbx";
            string deadRose = $"{DownloadedBase}/10_ImportedLibrary/Dead_Rose/Dead_Rose.fbx";
            string brassVase = $"{DownloadedBase}/03_Furniture/Decorations/brass_vase_01/brass_vase_01_2k.fbx";
            string brassKey = $"{DownloadedBase}/10_ImportedLibrary/Ornate_Brass_Key/Ornate_Brass_Key.fbx";

            for (int b = 0; b < 10; b++)
            {
                float cz = 5.0f + b * 6.0f;
                bool west = (b % 2 == 0);
                float wx = west ? -2.18f : 2.18f;
                float wrot = west ? 90f : -90f;
                string lampAsset = (b % 2 == 0) ? wallLamp : wallSconce;
                PlaceHeightFitted(lampAsset, upgradeRoot, $"__CorridorUpgrade_Lamp_{b}",
                    new Vector3(wx, 2.05f, cz), new Vector3(0f, wrot, 0f), 0.38f, false);

                string frameAsset = (b % 4) switch { 0 => fancyFrame1, 1 => fancyFrame2, 2 => hangFrame2, _ => hangFrame3 };
                PlaceHeightFitted(frameAsset, upgradeRoot, $"__CorridorUpgrade_Art_{b}",
                    new Vector3(-wx * 1.015f, 1.72f, cz), new Vector3(0f, -wrot, 0f), 0.62f, false);
            }

            PlaceHeightFitted(mirrorFbx, upgradeRoot, "__CorridorUpgrade_Mirror_W", new Vector3(-2.22f, 1.50f, 36.5f), new Vector3(0f, 90f, 0f), 0.92f, false);
            PlaceHeightFitted(wallClk, upgradeRoot, "__CorridorUpgrade_Clock_E", new Vector3(2.22f, 2.02f, 57.5f), new Vector3(0f, -90f, 0f), 0.42f, false);

            // Alcove 1 (Z=6.5, West wall)
            GameObject c1 = PlaceHeightFitted(consoleFbx, upgradeRoot, "__CorridorUpgrade_Alcove1_Console", new Vector3(-1.90f, 0f, 6.5f), new Vector3(0f, 90f, 0f), 0.78f, false);
            if (c1 != null)
            {
                float ty = CalcWorldBounds(c1).max.y;
                PlaceHeightFitted(lantern1, upgradeRoot, "__CorridorUpgrade_Alcove1_Lantern", new Vector3(-1.90f, ty, 6.22f), new Vector3(0f, 25f, 0f), 0.30f, false);
                PlaceHeightFitted(brassKey, upgradeRoot, "__CorridorUpgrade_Alcove1_Key", new Vector3(-1.82f, ty, 6.55f), new Vector3(0f, 45f, 0f), 0.03f, false);
                PlaceDecimatedFlowers(upgradeRoot, "__CorridorUpgrade_Alcove1_Flowers", new Vector3(-1.92f, ty, 6.82f), 0.44f);
            }
            PlaceHeightFitted(suitcase, upgradeRoot, "__CorridorUpgrade_Alcove1_Suitcase", new Vector3(-1.92f, 0f, 5.55f), new Vector3(0f, 76f, 0f), 0.46f, false);
            PlaceHeightFitted(greenChair, upgradeRoot, "__CorridorUpgrade_Alcove1_Chair", new Vector3(-1.84f, 0f, 7.65f), new Vector3(0f, 102f, 0f), 0.86f, false);

            // Alcove 2 (Z=22.0, East wall)
            GameObject c2 = PlaceHeightFitted(paintedTbl, upgradeRoot, "__CorridorUpgrade_Alcove2_Table", new Vector3(1.86f, 0f, 22.0f), new Vector3(0f, -90f, 0f), 0.76f, false);
            if (c2 != null)
            {
                float ty = CalcWorldBounds(c2).max.y;
                PlaceHeightFitted(oilLamp, upgradeRoot, "__CorridorUpgrade_Alcove2_Lamp", new Vector3(1.86f, ty, 21.75f), new Vector3(0f, -35f, 0f), 0.32f, false);
                PlaceHeightFitted(mantelClk, upgradeRoot, "__CorridorUpgrade_Alcove2_Clock", new Vector3(1.86f, ty, 22.25f), new Vector3(0f, -90f, 0f), 0.28f, false);
            }
            PlaceHeightFitted(woodenChair, upgradeRoot, "__CorridorUpgrade_Alcove2_Chair", new Vector3(1.80f, 0f, 23.35f), new Vector3(0f, -135f, 0f), 1.12f, false);
            PlaceHeightFitted(trashCan, upgradeRoot, "__CorridorUpgrade_Alcove2_Bin", new Vector3(-1.94f, 0f, 19.50f), Vector3.zero, 0.56f, false);

            // Alcove 3 (Z=34.0, West wall)
            GameObject c3 = PlaceHeightFitted(sideTblTall, upgradeRoot, "__CorridorUpgrade_Alcove3_Table", new Vector3(-1.90f, 0f, 34.0f), new Vector3(0f, 90f, 0f), 0.74f, false);
            if (c3 != null)
            {
                float ty = CalcWorldBounds(c3).max.y;
                GameObject bv = PlaceHeightFitted(brassVase, upgradeRoot, "__CorridorUpgrade_Alcove3_Vase", new Vector3(-1.90f, ty, 34.0f), Vector3.zero, 0.28f, false);
                if (bv != null) PlaceHeightFitted(deadRose, upgradeRoot, "__CorridorUpgrade_Alcove3_Rose", new Vector3(-1.90f, CalcWorldBounds(bv).max.y - 0.04f, 34.0f), new Vector3(0f, 30f, 0f), 0.30f, false);
                PlaceHeightFitted(candle, upgradeRoot, "__CorridorUpgrade_Alcove3_Candle", new Vector3(-1.86f, ty, 33.80f), new Vector3(0f, 20f, 0f), 0.22f, false);
            }
            PlaceHeightFitted(armChair, upgradeRoot, "__CorridorUpgrade_Alcove3_Chair", new Vector3(-1.82f, 0f, 35.10f), new Vector3(0f, 75f, 0f), 0.88f, false);
            PlaceHeightFitted(suitcase, upgradeRoot, "__CorridorUpgrade_Alcove3_Suitcase", new Vector3(-1.92f, 0f, 33.15f), new Vector3(0f, 110f, 0f), 0.44f, false);

            // Alcove 4 (Z=46.5, East wall)
            GameObject c4 = PlaceHeightFitted(consoleFbx, upgradeRoot, "__CorridorUpgrade_Alcove4_Console", new Vector3(1.90f, 0f, 46.5f), new Vector3(0f, -90f, 0f), 0.78f, false);
            if (c4 != null)
            {
                float ty = CalcWorldBounds(c4).max.y;
                PlaceHeightFitted(radioFbx, upgradeRoot, "__CorridorUpgrade_Alcove4_Radio", new Vector3(1.88f, ty, 46.25f), new Vector3(0f, -110f, 0f), 0.26f, false);
                PlaceHeightFitted(cassetteFbx, upgradeRoot, "__CorridorUpgrade_Alcove4_Cassette", new Vector3(1.86f, ty, 46.72f), new Vector3(0f, -72f, 0f), 0.14f, false);
            }
            PlaceHeightFitted(paintedChair, upgradeRoot, "__CorridorUpgrade_Alcove4_Chair", new Vector3(1.82f, 0f, 47.65f), new Vector3(0f, -82f, 0f), 0.86f, false);
            PlaceHeightFitted(wetSign, upgradeRoot, "__CorridorUpgrade_Alcove4_WetSign", new Vector3(1.72f, 0f, 45.15f), new Vector3(0f, -55f, 0f), 0.65f, false);

            // Alcove 5 (Z=57.5, West wall near stairs)
            PlaceHeightFitted(ladder2, upgradeRoot, "__CorridorUpgrade_Alcove5_Ladder", new Vector3(-1.88f, 0f, 57.6f), new Vector3(-8f, 90f, 0f), 2.10f, false);
            GameObject cr5 = PlaceHeightFitted(crate1, upgradeRoot, "__CorridorUpgrade_Alcove5_Crate", new Vector3(-1.90f, 0f, 56.2f), new Vector3(0f, 12f, 0f), 0.56f, false);
            if (cr5 != null)
            {
                PlaceHeightFitted(woodLantern, upgradeRoot, "__CorridorUpgrade_Alcove5_Lantern", new Vector3(-1.88f, CalcWorldBounds(cr5).max.y, 56.2f), new Vector3(0f, 40f, 0f), 0.28f, false);
            }
            PlaceHeightFitted(canRusted, upgradeRoot, "__CorridorUpgrade_Alcove5_Can", new Vector3(-1.94f, 0f, 55.4f), new Vector3(0f, 35f, 0f), 0.34f, false);
        }

        // =========================================================================
        // 4. STAIRCASE (16 STEPS BALUSTERS, MOLDED RAILS & CAGED HANGING LIGHT)
        // =========================================================================
        private static void UpgradeStaircase(Transform envRoot)
        {
            Transform stairs = GameObject.Find("Staircase_16Steps")?.transform;
            if (stairs == null) return;
            ClearExistingVisualMounts(stairs, "__StairUpgrade");

            StripPrimitiveRenderer(stairs.Find("Handrail_West")?.gameObject);
            StripPrimitiveRenderer(stairs.Find("Handrail_East")?.gameObject);

            MountSubAsset(ArchFbx, "Asset_StairBalustrade", stairs, "__StairUpgrade_BalustradeW",
                new Vector3(-1.70f, 0f, 0f), new Vector3(0f, 180f, 0f), Vector3.one, true, false);
            MountSubAsset(ArchFbx, "Asset_StairBalustrade", stairs, "__StairUpgrade_BalustradeE",
                new Vector3(1.70f, 0f, 0f), new Vector3(0f, 180f, 0f), Vector3.one, true, false);

            string cagedLamp = $"{DownloadedBase}/01_Environment/Hotel_Corridor/caged_hanging_light/caged_hanging_light_2k.fbx";
            PlaceCeilingHangingModel(cagedLamp, stairs, "__StairUpgrade_CagedLamp", new Vector3(0f, 6.85f, 3.6f), 0.85f);

            string wallLamp = $"{DownloadedBase}/01_Environment/Hotel_Corridor/industrial_wall_lamp/industrial_wall_lamp_2k.fbx";
            string crate1 = $"{DownloadedBase}/01_Environment/Attic/wooden_crate_01/wooden_crate_01_2k.fbx";
            string canRusted = $"{DownloadedBase}/03_Furniture/Decorations/can_rusted/can_rusted_2k.fbx";
            PlaceHeightFitted(wallLamp, stairs, "__StairUpgrade_EastLamp", new Vector3(1.76f, 3.25f, 3.6f), new Vector3(0f, -90f, 0f), 0.38f, true);
            PlaceHeightFitted(crate1, stairs, "__StairUpgrade_BottomCrate", new Vector3(-1.42f, 0f, -0.75f), new Vector3(0f, 22f, 0f), 0.50f, true);
            PlaceHeightFitted(canRusted, stairs, "__StairUpgrade_BottomCan", new Vector3(1.48f, 0f, -0.65f), new Vector3(0f, -45f, 0f), 0.32f, true);
        }

        // =========================================================================
        // 5. LOBBY & RECEPTION DESK (TELEPHONE FIX, ROTARY PHONE, FRINGED RUGS, DECOR)
        // =========================================================================
        private static void UpgradeReceptionAndLobby(
            Transform envRoot, Transform propsRoot, Transform lightRoot, Transform upgradeRoot)
        {
            // Clear previous __LobbyUpgrade objects so re-running never creates duplicate stacked Lobby props
            ClearExistingVisualMounts(propsRoot, "__LobbyUpgrade");

            // Fix Old_Telephone broken default Lit materials & mount on West Lobby wall (where a wall telephone belongs!)
            GameObject wallPhone = GameObject.Find("Old_Telephone");
            if (wallPhone != null)
            {
                HorrorAssetMaterializer.FixOldTelephoneRenderers(wallPhone);
                wallPhone.transform.position = new Vector3(-5.93f, 1.38f, -3.75f);
                wallPhone.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            }

            // Place crisp 1974 Rotary Desk Telephone + Banker Lamp on Reception Desk
            float deskTopY = 0.785f;
            GameObject deskGo = GameObject.Find("desk");
            if (deskGo != null)
            {
                deskTopY = CalcWorldBounds(deskGo).max.y;
            }

            MountSubAsset(PropsFbx, "Asset_RotaryTelephone", propsRoot, "__LobbyUpgrade_DeskPhone",
                new Vector3(4.52f, deskTopY, -8.52f), new Vector3(0f, -110f, 0f), Vector3.one, true, false);

            string deskLamp = $"{DownloadedBase}/01_Environment/Hotel_Corridor/desk_lamp_arm_01/desk_lamp_arm_01_1k.fbx";
            PlaceHeightFitted(deskLamp, propsRoot, "__LobbyUpgrade_DeskLamp", new Vector3(4.15f, deskTopY, -7.75f), new Vector3(0f, -135f, 0f), 0.44f, false);

            // Clipboard backing under IncidentReport_Claim4471M (mounted on propsRoot so non-uniform report scale doesn't squash it)
            GameObject report = GameObject.Find("IncidentReport_Claim4471M");
            if (report != null)
            {
                ClearExistingVisualMounts(propsRoot, "__ReportClipboard");
                ClearExistingVisualMounts(report.transform, "__ReportClipboard");
                string clipFbx = $"{DownloadedBase}/04_Story_Props/Incident_Reports/clipboard/clipboard_2k.fbx";
                PlaceHeightFitted(clipFbx, propsRoot, "__ReportClipboard_Prop",
                    report.transform.position + new Vector3(0f, 0.002f, 0f), new Vector3(0f, 8f, 0f), 0.025f, false);
            }

            // Fix rotated decorative_book_set_01 on bookshelf so spines stand upright
            Transform badBooks = FindSceneChildByAssetName(propsRoot, "decorative_book_set_01");
            if (badBooks != null)
            {
                badBooks.rotation = Quaternion.Euler(-90f, -90f, 0f);
                Bounds bb = CalcWorldBounds(badBooks.gameObject);
                badBooks.position += new Vector3(0f, 0.895f - bb.min.y, 0f);
            }

            // Replace plain rectangular rugs with fringed woven rug meshes (keeping FootstepSurface + Collider)
            UpgradeRugWithFringe("LobbyCarpetRunner", 3.4f, 15.8f, false);
            UpgradeRugWithFringe("ElevatorLobbyMat", 1.5f, 2.2f, false);

            // Add Chandelier_02 in Elevator Lobby, WetFloorSign, Gothic Statue & Vintage Wall Clock
            string chand2 = $"{DownloadedBase}/03_Furniture/Decorations/Chandelier_02/Chandelier_02_2k.fbx";
            PlaceCeilingHangingModel(chand2, propsRoot, "__LobbyUpgrade_ElevChandelier", new Vector3(-4.2f, 3.60f, -1.0f), 0.92f);

            string wetSign = $"{DownloadedBase}/01_Environment/Hotel_Corridor/WetFloorSign_01/WetFloorSign_01_1k.fbx";
            PlaceHeightFitted(wetSign, propsRoot, "__LobbyUpgrade_WetSign", new Vector3(-2.6f, 0f, 0.8f), new Vector3(0f, 28f, 0f), 0.68f, true);

            string statue = $"{DownloadedBase}/04_Story_Props/Horror/gothic_statue/gothic_statue_2k.fbx";
            PlaceHeightFitted(statue, propsRoot, "__LobbyUpgrade_GothicStatue", new Vector3(5.35f, 0f, -0.65f), new Vector3(0f, -145f, 0f), 1.65f, true);

            string wallPhoneClock = $"{DownloadedBase}/03_Furniture/Decorations/vintage_telephone_wall_clock/vintage_telephone_wall_clock_2k.fbx";
            PlaceHeightFitted(wallPhoneClock, propsRoot, "__LobbyUpgrade_WallClock", new Vector3(5.94f, 1.95f, -3.2f), new Vector3(0f, -90f, 0f), 0.56f, false);

            // Ceiling fan in Lobby entrance
            string ceilFan = $"{DownloadedBase}/01_Environment/Hotel_Corridor/ceiling_fan/ceiling_fan_1k.fbx";
            PlaceCeilingHangingModel(ceilFan, propsRoot, "__LobbyUpgrade_CeilingFan", new Vector3(0f, 3.60f, -11.4f), 0.52f);

            // Desk register open book + ornate master brass key + second lamp
            string openBook = $"{DownloadedBase}/10_ImportedLibrary/Medieval_Open_Book/Medieval_Open_Book.fbx";
            string brassKey = $"{DownloadedBase}/10_ImportedLibrary/Ornate_Brass_Key/Ornate_Brass_Key.fbx";
            PlaceHeightFitted(openBook, propsRoot, "__LobbyUpgrade_Guestbook", new Vector3(3.12f, deskTopY, -8.35f), new Vector3(0f, 165f, 0f), 0.08f, false);
            PlaceHeightFitted(brassKey, propsRoot, "__LobbyUpgrade_MasterKey", new Vector3(3.48f, deskTopY, -8.02f), new Vector3(0f, 35f, 0f), 0.03f, false);

            // Southwest Guest Waiting Lounge (Fireplace, Sofa, Coffee Table + Chess, Lounge Chair, Grandfather Clock, Cabinet, Chandelier)
            string oldFireplace = $"{DownloadedBase}/10_ImportedLibrary/Old_Fireplace/Old_Fireplace.fbx";
            string sofaFbx = $"{DownloadedBase}/03_Furniture/Chairs/Sofa_01/Sofa_01_2k.fbx";
            string coffeeFbx = $"{DownloadedBase}/03_Furniture/Tables/CoffeeTable_01/CoffeeTable_01_2k.fbx";
            string chessFbx = $"{DownloadedBase}/10_ImportedLibrary/Chess/Chess.fbx";
            string loungeChair = $"{DownloadedBase}/03_Furniture/Chairs/mid_century_lounge_chair/mid_century_lounge_chair_2k.fbx";
            string gfClock = $"{DownloadedBase}/03_Furniture/Decorations/vintage_grandfather_clock_01/vintage_grandfather_clock_01_2k.fbx";
            string paintedCab = $"{DownloadedBase}/03_Furniture/Reception/painted_wooden_cabinet/painted_wooden_cabinet_2k.fbx";
            string paintedTbl = $"{DownloadedBase}/03_Furniture/Tables/painted_wooden_table/painted_wooden_table_2k.fbx";
            string armChair = $"{DownloadedBase}/03_Furniture/Chairs/ArmChair_01/ArmChair_01_2k.fbx";
            string chand1 = $"{DownloadedBase}/03_Furniture/Decorations/Chandelier_01/Chandelier_01_2k.fbx";
            string wallLamp = $"{DownloadedBase}/01_Environment/Hotel_Corridor/industrial_wall_lamp/industrial_wall_lamp_2k.fbx";
            string candle = $"{DownloadedBase}/03_Furniture/Decorations/brass_candleholders/brass_candleholders_2k.fbx";
            string deadRose = $"{DownloadedBase}/10_ImportedLibrary/Dead_Rose/Dead_Rose.fbx";
            string brassVase = $"{DownloadedBase}/03_Furniture/Decorations/brass_vase_01/brass_vase_01_2k.fbx";
            string oilLamp = $"{DownloadedBase}/04_Story_Props/Lantern/vintage_oil_lamp/vintage_oil_lamp_2k.fbx";
            string suitcase = $"{DownloadedBase}/03_Furniture/Decorations/vintage_suitcase/vintage_suitcase_2k.fbx";
            string trashCan = $"{DownloadedBase}/03_Furniture/Reception/metal_trash_can/metal_trash_can_2k.fbx";
            string fancy1 = $"{DownloadedBase}/04_Story_Props/Paintings/fancy_picture_frame_01/fancy_picture_frame_01_2k.fbx";
            string fancy2 = $"{DownloadedBase}/04_Story_Props/Paintings/fancy_picture_frame_02/fancy_picture_frame_02_2k.fbx";
            string hang2 = $"{DownloadedBase}/04_Story_Props/Paintings/hanging_picture_frame_02/hanging_picture_frame_02_2k.fbx";
            string hang3 = $"{DownloadedBase}/04_Story_Props/Paintings/hanging_picture_frame_03/hanging_picture_frame_03_2k.fbx";
            string booksDeco = $"{DownloadedBase}/04_Story_Props/Ledger/decorative_book_set_01/decorative_book_set_01_2k.fbx";

            GameObject hearth = PlaceHeightFitted(oldFireplace, propsRoot, "__LobbyUpgrade_Hearth", new Vector3(-3.35f, 0f, -13.62f), new Vector3(0f, 180f, 0f), 1.85f, false);
            if (hearth != null)
            {
                foreach (Renderer hr in hearth.GetComponentsInChildren<Renderer>(true))
                {
                    if (hr.sharedMaterial != null && hr.sharedMaterial.HasProperty("_BaseColor"))
                    {
                        hr.sharedMaterial.SetColor("_BaseColor", new Color(0.42f, 0.36f, 0.32f, 1f));
                    }
                }
            }
            PlaceHeightFitted(gfClock, propsRoot, "__LobbyUpgrade_GFClock", new Vector3(-5.45f, 0f, -13.25f), new Vector3(0f, 35f, 0f), 2.15f, false);
            // Existing Lobby Lounge already holds Sofa_01, CoffeeTable_01 (-3.35, 0, -8.50), and mid_century_lounge_chair; place Chess & Candles directly on CoffeeTable_01
            PlaceHeightFitted(chessFbx, propsRoot, "__LobbyUpgrade_Chess", new Vector3(-3.35f, 0.44f, -8.82f), new Vector3(0f, 14f, 0f), 0.14f, false);
            PlaceHeightFitted(candle, propsRoot, "__LobbyUpgrade_LoungeCandles", new Vector3(-3.35f, 0.44f, -8.12f), Vector3.zero, 0.22f, false);
            PlaceCeilingHangingModel(chand1, propsRoot, "__LobbyUpgrade_MainChandelier", new Vector3(-3.85f, 3.60f, -8.50f), 0.96f);

            GameObject cabW = PlaceHeightFitted(paintedCab, propsRoot, "__LobbyUpgrade_WestCab", new Vector3(-5.45f, 0f, -5.85f), new Vector3(0f, 90f, 0f), 1.32f, false);
            if (cabW != null)
            {
                PlaceHeightFitted(oilLamp, propsRoot, "__LobbyUpgrade_WestCabLamp", new Vector3(-5.42f, CalcWorldBounds(cabW).max.y, -5.85f), Vector3.zero, 0.34f, false);
            }

            // Southeast Arrival Corner (Table with Dead Rose + Guest Luggage + Armchair + Trash)
            GameObject seTbl = PlaceHeightFitted(paintedTbl, propsRoot, "__LobbyUpgrade_EastGuestTable", new Vector3(4.85f, 0f, -12.35f), new Vector3(0f, -35f, 0f), 0.76f, false);
            if (seTbl != null)
            {
                float sty = CalcWorldBounds(seTbl).max.y;
                GameObject bv = PlaceHeightFitted(brassVase, propsRoot, "__LobbyUpgrade_EastVase", new Vector3(4.75f, sty, -12.25f), Vector3.zero, 0.28f, false);
                if (bv != null) PlaceHeightFitted(deadRose, propsRoot, "__LobbyUpgrade_EastRose", new Vector3(4.75f, CalcWorldBounds(bv).max.y - 0.04f, -12.25f), new Vector3(0f, 20f, 0f), 0.30f, false);
                PlaceHeightFitted(booksDeco, propsRoot, "__LobbyUpgrade_EastBooks", new Vector3(5.05f, sty, -12.45f), new Vector3(0f, -45f, 0f), 0.22f, false);
            }
            PlaceHeightFitted(armChair, propsRoot, "__LobbyUpgrade_EastArmChair", new Vector3(3.35f, 0f, -12.55f), new Vector3(0f, 30f, 0f), 0.88f, false);
            GameObject lug1 = PlaceHeightFitted(suitcase, propsRoot, "__LobbyUpgrade_Luggage1", new Vector3(5.35f, 0f, -10.55f), new Vector3(0f, -72f, 0f), 0.48f, false);
            if (lug1 != null) PlaceHeightFitted(suitcase, propsRoot, "__LobbyUpgrade_Luggage2", new Vector3(5.32f, CalcWorldBounds(lug1).max.y, -10.55f), new Vector3(0f, -48f, 0f), 0.36f, false);
            PlaceHeightFitted(trashCan, propsRoot, "__LobbyUpgrade_TrashCan", new Vector3(-5.45f, 0f, -4.45f), Vector3.zero, 0.56f, false);

            // Lobby Wall Artwork & Wall Lamps
            PlaceHeightFitted(fancy1, propsRoot, "__LobbyUpgrade_ArtW1", new Vector3(-5.93f, 1.90f, -11.55f), new Vector3(0f, 90f, 0f), 0.82f, false);
            PlaceHeightFitted(fancy2, propsRoot, "__LobbyUpgrade_ArtW2", new Vector3(-5.93f, 1.90f, -5.85f), new Vector3(0f, 90f, 0f), 0.78f, false);
            PlaceHeightFitted(hang2, propsRoot, "__LobbyUpgrade_ArtE1", new Vector3(5.93f, 1.95f, -11.50f), new Vector3(0f, -90f, 0f), 0.72f, false);
            PlaceHeightFitted(hang3, propsRoot, "__LobbyUpgrade_ArtN1", new Vector3(3.95f, 2.05f, 1.92f), new Vector3(0f, 180f, 0f), 0.68f, false);
            PlaceHeightFitted(wallLamp, propsRoot, "__LobbyUpgrade_WallLamp_W1", new Vector3(-5.90f, 2.08f, -11.6f), new Vector3(0f, 90f, 0f), 0.38f, false);
            PlaceHeightFitted(wallLamp, propsRoot, "__LobbyUpgrade_WallLamp_W2", new Vector3(-5.90f, 2.08f, -7.8f), new Vector3(0f, 90f, 0f), 0.38f, false);
            PlaceHeightFitted(wallLamp, propsRoot, "__LobbyUpgrade_WallLamp_E1", new Vector3(5.90f, 2.08f, -9.8f), new Vector3(0f, -90f, 0f), 0.38f, false);
            PlaceHeightFitted(wallLamp, propsRoot, "__LobbyUpgrade_WallLamp_E2", new Vector3(5.90f, 2.08f, -5.8f), new Vector3(0f, -90f, 0f), 0.38f, false);
        }

        // =========================================================================
        // 6. ALL 4 HOTEL ROOMS (BEDDING, WARDROBES, TVs, RADIOS, DOLLS, MIRRORS)
        // =========================================================================
        private static void UpgradeAllRooms(Transform roomsRoot)
        {
            string tv1 = $"{DownloadedBase}/03_Furniture/Props/Television_01/Television_01_2k.fbx";
            string tv2 = $"{DownloadedBase}/03_Furniture/Props/television_02/television_02_1k.fbx";
            string paintedCab = $"{DownloadedBase}/03_Furniture/Reception/painted_wooden_cabinet/painted_wooden_cabinet_2k.fbx";
            string gothicCab = $"{DownloadedBase}/03_Furniture/Reception/GothicCabinet_01/GothicCabinet_01_2k.fbx";
            string nightstand2 = $"{DownloadedBase}/03_Furniture/Tables/painted_wooden_nightstand/painted_wooden_nightstand_2k.fbx";
            string pillows = $"{DownloadedBase}/03_Furniture/Decorations/throw_pillows_01/throw_pillows_01_1k.fbx";
            string radio = $"{DownloadedBase}/04_Story_Props/Horror/vintage_radio_transceiver/vintage_radio_transceiver_1k.fbx";
            string cassette = $"{DownloadedBase}/04_Story_Props/Horror/portable_cassette_player/portable_cassette_player_1k.fbx";
            string crutches = $"{DownloadedBase}/04_Story_Props/Horror/vintage_crutches_01/vintage_crutches_01_1k.fbx";
            string medBox = $"{DownloadedBase}/04_Story_Props/Horror/medical_box/medical_box_1k.fbx";
            string catStatue = $"{DownloadedBase}/04_Story_Props/Horror/concrete_cat_statue/concrete_cat_statue_1k.fbx";
            string gasMask = $"{DownloadedBase}/04_Story_Props/Horror/old_gas_mask/old_gas_mask_1k.fbx";
            string alarmClock = $"{DownloadedBase}/04_Story_Props/Horror/alarm_clock_01/alarm_clock_01_1k.fbx";
            string powerBox = $"{DownloadedBase}/01_Environment/Hotel_Corridor/power_box_01/power_box_01_1k.fbx";
            string ceilFan = $"{DownloadedBase}/01_Environment/Hotel_Corridor/ceiling_fan/ceiling_fan_1k.fbx";

            // --- ROOM 210 ---
            Transform r210 = GameObject.Find("Room_210")?.transform;
            if (r210 != null)
            {
                ClearExistingVisualMounts(r210, "__R210Upgrade");
                UpgradeRugWithFringe("Room210_Rug", 2.8f, 3.2f, true);

                // Sculpted mattress, wrinkled duvet & pillows fitted directly onto old_bed_frame
                Transform bed = FindChildContaining(r210, "old_bed_frame");
                if (bed != null)
                {
                    Bounds b = CalcWorldBounds(bed.gameObject);
                    MountSubAsset(PropsFbx, "Asset_BedBedding", r210, "__R210Upgrade_Bedding",
                        new Vector3(b.center.x - r210.position.x, b.min.y + 0.36f, b.center.z - r210.position.z),
                        new Vector3(0f, -90f, 0f), new Vector3(1.06f, 1.0f, 1.05f), true, true);
                }

                // Haunted tilted wardrobe, CRT TV, vintage radio, crutches & medical kit
                MountSubAsset(PropsFbx, "Asset_HauntedWardrobe", r210, "__R210Upgrade_Wardrobe",
                    new Vector3(-1.85f, 0f, -2.55f), new Vector3(0f, 14f, 0f), Vector3.one, true, true);
                PlaceHeightFitted(tv2, r210, "__R210Upgrade_TV", new Vector3(2.25f, 0f, -2.42f), new Vector3(0f, -150f, 0f), 0.72f, true);
                PlaceHeightFitted(radio, r210, "__R210Upgrade_Radio", new Vector3(1.25f, 0.92f, 2.52f), new Vector3(0f, 195f, 0f), 0.28f, true);
                PlaceHeightFitted(crutches, r210, "__R210Upgrade_Crutches", new Vector3(2.75f, 0f, 1.95f), new Vector3(14f, -85f, 0f), 1.18f, true);
                PlaceHeightFitted(medBox, r210, "__R210Upgrade_MedBox", new Vector3(0.45f, 0f, 2.55f), new Vector3(0f, -25f, 0f), 0.24f, true);
                PlaceCeilingHangingModel(ceilFan, r210, "__R210Upgrade_Fan", new Vector3(0f, 3.18f, 0f), 0.45f);
            }

            // --- ROOM 212 ---
            Transform r212 = GameObject.Find("Room_212")?.transform;
            if (r212 != null)
            {
                ClearExistingVisualMounts(r212, "__R212Upgrade");
                PlaceHeightFitted(paintedCab, r212, "__R212Upgrade_Cabinet", new Vector3(-2.35f, 0f, -2.55f), new Vector3(0f, 25f, 0f), 1.35f, true);
                PlaceHeightFitted(nightstand2, r212, "__R212Upgrade_Nightstand", new Vector3(-2.45f, 0f, 0.05f), new Vector3(0f, 90f, 0f), 0.62f, true);
                PlaceHeightFitted(pillows, r212, "__R212Upgrade_Pillows", new Vector3(-1.35f, 0.46f, -1.75f), new Vector3(0f, 80f, 0f), 0.24f, true);
                PlaceHeightFitted(cassette, r212, "__R212Upgrade_Cassette", new Vector3(-1.55f, 0.76f, 1.75f), new Vector3(0f, 140f, 0f), 0.14f, true);
                MountSubAsset(PropsFbx, "Asset_PorcelainDoll", r212, "__R212Upgrade_Doll",
                    new Vector3(-1.20f, 0.44f, 1.02f), new Vector3(0f, 12f, 0f), Vector3.one, false, true);
                // LOD Curtain drape on West wall corner
                PlaceDecimatedCurtain(r212, "__R212Upgrade_Curtain", new Vector3(-2.90f, 0f, -2.15f), new Vector3(0f, 90f, 0f), 2.85f);
                PlaceCeilingHangingModel(ceilFan, r212, "__R212Upgrade_Fan", new Vector3(0f, 3.18f, 0f), 0.45f);
            }

            // --- ROOM 214 ---
            Transform r214 = GameObject.Find("Room_214")?.transform;
            if (r214 != null)
            {
                ClearExistingVisualMounts(r214, "__R214Upgrade");
                UpgradeRugWithFringe("Room214_Rug", 3.0f, 3.4f, true);
                PlaceHeightFitted(tv1, r214, "__R214Upgrade_TV", new Vector3(-1.95f, 0f, -2.42f), new Vector3(0f, 35f, 0f), 0.92f, true);
                PlaceHeightFitted(gothicCab, r214, "__R214Upgrade_Wardrobe", new Vector3(2.35f, 0f, 2.52f), new Vector3(0f, -180f, 0f), 1.95f, true);
                PlaceHeightFitted(pillows, r214, "__R214Upgrade_SofaPillows", new Vector3(1.85f, 0.44f, 0.25f), new Vector3(0f, -90f, 0f), 0.24f, true);
                PlaceHeightFitted(catStatue, r214, "__R214Upgrade_CatStatue", new Vector3(1.85f, 0.56f, 1.95f), new Vector3(0f, -125f, 0f), 0.36f, true);
                MountSubAsset(PropsFbx, "Asset_BrokenMirror", r214, "__R214Upgrade_BrokenMirror",
                    new Vector3(-0.95f, 1.52f, 2.95f), new Vector3(0f, 180f, 0f), Vector3.one, false, true);
                PlaceDecimatedCurtain(r214, "__R214Upgrade_Curtain", new Vector3(2.88f, 0f, -1.95f), new Vector3(0f, -90f, 0f), 2.85f);
            }

            // --- ROOM 216 (Investigator & Maintenance Room) ---
            Transform r216 = GameObject.Find("Room_216")?.transform;
            if (r216 != null)
            {
                ClearExistingVisualMounts(r216, "__R216Upgrade");
                PlaceHeightFitted(gasMask, r216, "__R216Upgrade_GasMask", new Vector3(-2.12f, 0.65f, -1.75f), new Vector3(0f, 42f, 0f), 0.22f, true);
                PlaceHeightFitted(alarmClock, r216, "__R216Upgrade_Clock", new Vector3(-1.75f, 0.76f, 1.55f), new Vector3(0f, 75f, 0f), 0.16f, true);
                PlaceHeightFitted(paintedCab, r216, "__R216Upgrade_Cabinet", new Vector3(-2.35f, 0f, -2.55f), Vector3.zero, 1.35f, true);
                PlaceHeightFitted(powerBox, r216, "__R216Upgrade_PowerBox", new Vector3(-0.35f, 1.25f, -2.93f), Vector3.zero, 0.72f, true);
                MountSubAsset(PropsFbx, "Asset_BrokenMirror", r216, "__R216Upgrade_BrokenMirror",
                    new Vector3(-2.95f, 1.52f, 1.65f), new Vector3(0f, 90f, 0f), Vector3.one, false, true);
                MountSubAsset(PropsFbx, "Asset_PorcelainDoll", r216, "__R216Upgrade_Doll",
                    new Vector3(-2.55f, 1.85f, -0.20f), new Vector3(0f, 95f, 0f), Vector3.one, false, true);

                // Additional Investigator & Room storytelling clutter across Rooms 210, 212, 214, 216
                string woodLantern = $"{DownloadedBase}/04_Story_Props/Lantern/wooden_lantern_01/wooden_lantern_01_2k.fbx";
                string candle = $"{DownloadedBase}/03_Furniture/Decorations/brass_candleholders/brass_candleholders_2k.fbx";
                string suitcase = $"{DownloadedBase}/03_Furniture/Decorations/vintage_suitcase/vintage_suitcase_2k.fbx";
                string crate1 = $"{DownloadedBase}/01_Environment/Attic/wooden_crate_01/wooden_crate_01_2k.fbx";
                string canRusted = $"{DownloadedBase}/03_Furniture/Decorations/can_rusted/can_rusted_2k.fbx";
                string fancy1 = $"{DownloadedBase}/04_Story_Props/Paintings/fancy_picture_frame_01/fancy_picture_frame_01_2k.fbx";
                string fancy2 = $"{DownloadedBase}/04_Story_Props/Paintings/fancy_picture_frame_02/fancy_picture_frame_02_2k.fbx";
                string paintedChair = $"{DownloadedBase}/03_Furniture/Chairs/painted_wooden_chair_02/painted_wooden_chair_02_2k.fbx";
                string deadRose = $"{DownloadedBase}/10_ImportedLibrary/Dead_Rose/Dead_Rose.fbx";
                string brassKey = $"{DownloadedBase}/10_ImportedLibrary/Ornate_Brass_Key/Ornate_Brass_Key.fbx";
                string flashLib = $"{DownloadedBase}/10_ImportedLibrary/Flashlight/flashlight.fbx";
                string battLib = $"{DownloadedBase}/10_ImportedLibrary/Flashlight/Battery_Flashlight.fbx";
                string chessFbx = $"{DownloadedBase}/10_ImportedLibrary/Chess/Chess.fbx";
                string wallLamp = $"{DownloadedBase}/01_Environment/Hotel_Corridor/industrial_wall_lamp/industrial_wall_lamp_2k.fbx";

                PlaceHeightFitted(flashLib, r216, "__R216Upgrade_Flashlight", new Vector3(-1.35f, 0.76f, 1.35f), new Vector3(0f, 25f, 0f), 0.08f, true);
                PlaceHeightFitted(battLib, r216, "__R216Upgrade_Battery", new Vector3(-1.18f, 0.76f, 1.55f), new Vector3(0f, 15f, 0f), 0.09f, true);
                PlaceHeightFitted(crate1, r216, "__R216Upgrade_Crate", new Vector3(2.35f, 0f, -2.45f), new Vector3(0f, -18f, 0f), 0.56f, true);
                PlaceHeightFitted(canRusted, r216, "__R216Upgrade_Can", new Vector3(2.45f, 0f, -1.65f), new Vector3(0f, 40f, 0f), 0.34f, true);
                PlaceHeightFitted(woodLantern, r216, "__R216Upgrade_Lantern", new Vector3(2.35f, 0.56f, -2.45f), Vector3.zero, 0.28f, true);
                PlaceFloodLightLod(r216, "__R216Upgrade_FloodLight", new Vector3(2.30f, 0f, 2.35f), new Vector3(0f, -135f, 0f), 1.45f);
                PlaceHeightFitted(fancy1, r216, "__R216Upgrade_Art", new Vector3(2.94f, 1.75f, 0f), new Vector3(0f, -90f, 0f), 0.68f, true);

                if (r210 != null)
                {
                    PlaceHeightFitted(paintedChair, r210, "__R210Upgrade_Chair", new Vector3(-1.65f, 0f, 2.35f), new Vector3(0f, 155f, 0f), 0.86f, true);
                    PlaceHeightFitted(suitcase, r210, "__R210Upgrade_Suitcase", new Vector3(0.85f, 0f, -2.55f), new Vector3(0f, 12f, 0f), 0.44f, true);
                    PlaceHeightFitted(candle, r210, "__R210Upgrade_Candle", new Vector3(-0.32f, 0.56f, 2.55f), Vector3.zero, 0.22f, true);
                    PlaceHeightFitted(fancy1, r210, "__R210Upgrade_Art", new Vector3(0f, 1.85f, -2.94f), Vector3.zero, 0.72f, true);
                    PlaceHeightFitted(wallLamp, r210, "__R210Upgrade_Lamp", new Vector3(-2.92f, 2.02f, 0f), new Vector3(0f, 90f, 0f), 0.36f, true);
                }
                if (r212 != null)
                {
                    PlaceHeightFitted(woodLantern, r212, "__R212Upgrade_Lantern", new Vector3(-2.45f, 0.62f, 0.05f), new Vector3(0f, 35f, 0f), 0.26f, true);
                    PlaceHeightFitted(deadRose, r212, "__R212Upgrade_Rose", new Vector3(-1.82f, 0.76f, 1.35f), new Vector3(0f, 55f, 0f), 0.26f, true);
                    PlaceHeightFitted(brassKey, r212, "__R212Upgrade_Key", new Vector3(-1.42f, 0.76f, 2.15f), new Vector3(0f, -20f, 0f), 0.03f, true);
                    PlaceHeightFitted(fancy2, r212, "__R212Upgrade_Art", new Vector3(2.94f, 1.75f, 0f), new Vector3(0f, -90f, 0f), 0.70f, true);
                }
                if (r214 != null)
                {
                    PlaceHeightFitted(chessFbx, r214, "__R214Upgrade_Chess", new Vector3(1.85f, 0.54f, 1.45f), new Vector3(0f, 10f, 0f), 0.14f, true);
                    PlaceHeightFitted(suitcase, r214, "__R214Upgrade_Suitcase", new Vector3(2.45f, 0f, -2.45f), new Vector3(0f, -32f, 0f), 0.44f, true);
                    PlaceHeightFitted(candle, r214, "__R214Upgrade_Candle", new Vector3(1.85f, 0.54f, 2.12f), Vector3.zero, 0.22f, true);
                }
            }
        }

        // =========================================================================
        // 7. ATTIC CLIMAX ROOM (REMOVE KIT SHEET, ADD TRUSSES, CHAINS, PROJECTOR & FIRE VFX)
        // =========================================================================
        private static void UpgradeAtticAndVfx(Transform envRoot, Transform propsRoot, Transform lightRoot)
        {
            Transform attic = GameObject.Find("Attic_ClimaxRoom")?.transform;
            if (attic == null) return;
            ClearExistingVisualMounts(attic, "__AtticUpgrade");

            // REMOVE the flat modular_pipes_2k kit-of-parts showcase sheet from propsRoot!
            List<GameObject> kitGrids = new List<GameObject>();
            foreach (Transform t in propsRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t.name.Contains("modular_pipes"))
                {
                    kitGrids.Add(t.gameObject);
                }
            }
            foreach (var kg in kitGrids)
            {
                if (kg != null) UnityEngine.Object.DestroyImmediate(kg);
            }

            // Replace AtticCenterRug Cube & AtticLightCord Cube
            UpgradeRugWithFringe("AtticCenterRug", 2.6f, 2.6f, false);
            StripPrimitiveRenderer(GameObject.Find("AtticLightCord"));

            // Upgrade AtticLedger_Inspect trigger box to sit seamlessly around BookOpen
            GameObject ledger = GameObject.Find("AtticLedger_Inspect");
            if (ledger != null)
            {
                StripPrimitiveRenderer(ledger);
            }

            // 4 Exposed Timber Roof Trusses spanning the gabled attic ceiling
            for (int i = 0; i < 4; i++)
            {
                float zLoc = -4.2f + i * 2.8f;
                MountSubAsset(ArchFbx, "Asset_AtticRoofTruss", attic, $"__AtticUpgrade_Truss_{i}",
                    new Vector3(0f, 0f, zLoc), Vector3.zero, Vector3.one, true, true);
            }

            // Hanging Forged Chains from rafters + hanging caged light + chandelier
            MountSubAsset(PropsFbx, "Asset_HangingChains", attic, "__AtticUpgrade_ChainsL",
                new Vector3(-2.25f, 3.65f, 2.2f), Vector3.zero, Vector3.one, false, true);
            MountSubAsset(PropsFbx, "Asset_HangingChains", attic, "__AtticUpgrade_ChainsR",
                new Vector3(2.35f, 3.65f, 3.1f), new Vector3(0f, 45f, 0f), Vector3.one, false, true);

            string cagedLight = $"{DownloadedBase}/01_Environment/Hotel_Corridor/caged_hanging_light/caged_hanging_light_2k.fbx";
            PlaceCeilingHangingModel(cagedLight, attic, "__AtticUpgrade_CenterLamp", new Vector3(0f, 4.95f, 1.5f), 0.90f);

            // Real overhead air duct & routed pipe runs instead of kit grid
            string ductPath = $"{DownloadedBase}/01_Environment/Attic/modular_airduct_circular_01/modular_airduct_circular_01_1k.fbx";
            PlaceBestSubmeshOrModel(ductPath, new[] { "circular_triple", "circular_double" },
                attic, "__AtticUpgrade_RoofDuct", new Vector3(-4.55f, 3.10f, 2.5f), new Vector3(0f, 0f, 0f), 1.8f, true);

            // Horror Clutter: 8mm Filmstrip Projector + Crutches + Wall Switch + Ladder + Floodlight + Table/Chess/Books/Flashlight
            string proj = $"{DownloadedBase}/04_Story_Props/Horror/filmstrip_projector_8mm/filmstrip_projector_8mm_1k.fbx";
            string ladder2 = $"{DownloadedBase}/01_Environment/Attic/wooden_ladder_02/wooden_ladder_02_2k.fbx";
            string paintedTbl = $"{DownloadedBase}/03_Furniture/Tables/painted_wooden_table/painted_wooden_table_2k.fbx";
            string woodenChair = $"{DownloadedBase}/03_Furniture/Chairs/WoodenChair_01/WoodenChair_01_2k.fbx";
            string crate1 = $"{DownloadedBase}/01_Environment/Attic/wooden_crate_01/wooden_crate_01_2k.fbx";
            string crate2 = $"{DownloadedBase}/01_Environment/Attic/wooden_crate_02/wooden_crate_02_2k.fbx";
            string canRusted = $"{DownloadedBase}/03_Furniture/Decorations/can_rusted/can_rusted_2k.fbx";
            string suitcase = $"{DownloadedBase}/03_Furniture/Decorations/vintage_suitcase/vintage_suitcase_2k.fbx";
            string chessFbx = $"{DownloadedBase}/10_ImportedLibrary/Chess/Chess.fbx";
            string flashLib = $"{DownloadedBase}/10_ImportedLibrary/Flashlight/flashlight.fbx";
            string battLib = $"{DownloadedBase}/10_ImportedLibrary/Flashlight/Battery_Flashlight.fbx";
            string brassKey = $"{DownloadedBase}/10_ImportedLibrary/Ornate_Brass_Key/Ornate_Brass_Key.fbx";
            string openBook = $"{DownloadedBase}/10_ImportedLibrary/Medieval_Open_Book/Medieval_Open_Book.fbx";
            string booksEncyc = $"{DownloadedBase}/04_Story_Props/Ledger/book_encyclopedia_set_01/book_encyclopedia_set_01_2k.fbx";

            PlaceHeightFitted(proj, attic, "__AtticUpgrade_Projector", new Vector3(2.65f, 0f, -1.8f), new Vector3(0f, -125f, 0f), 0.42f, true);
            MountSubAsset(PropsFbx, "Asset_WallSwitch", attic, "__AtticUpgrade_Switch",
                new Vector3(-1.95f, 1.35f, -5.94f), new Vector3(0f, 180f, 0f), Vector3.one, false, true);
            PlaceFloodLightLod(attic, "__AtticUpgrade_FloodLight", new Vector3(-3.35f, 0f, -2.85f), new Vector3(0f, 38f, 0f), 1.55f);
            PlaceHeightFitted(ladder2, attic, "__AtticUpgrade_Ladder02", new Vector3(4.65f, 0f, -1.65f), new Vector3(-10f, -90f, 0f), 2.35f, true);

            GameObject atticTbl = PlaceHeightFitted(paintedTbl, attic, "__AtticUpgrade_WorkTable", new Vector3(3.45f, 0f, 3.65f), new Vector3(0f, -110f, 0f), 0.76f, true);
            if (atticTbl != null)
            {
                float aty = CalcWorldBounds(atticTbl).max.y - attic.position.y;
                PlaceHeightFitted(chessFbx, attic, "__AtticUpgrade_Chess", new Vector3(3.45f, aty, 3.35f), new Vector3(0f, 20f, 0f), 0.14f, true);
                PlaceHeightFitted(openBook, attic, "__AtticUpgrade_Grimoire", new Vector3(3.38f, aty, 3.92f), new Vector3(0f, -85f, 0f), 0.08f, true);
                PlaceHeightFitted(flashLib, attic, "__AtticUpgrade_Flashlight", new Vector3(3.22f, aty, 3.65f), new Vector3(0f, -35f, 0f), 0.08f, true);
                PlaceHeightFitted(battLib, attic, "__AtticUpgrade_Battery", new Vector3(3.15f, aty, 3.52f), Vector3.zero, 0.09f, true);
                PlaceHeightFitted(brassKey, attic, "__AtticUpgrade_Key", new Vector3(3.62f, aty, 3.72f), new Vector3(0f, 65f, 0f), 0.03f, true);
            }
            PlaceHeightFitted(woodenChair, attic, "__AtticUpgrade_Chair", new Vector3(2.45f, 0f, 3.75f), new Vector3(0f, 82f, 0f), 1.12f, true);
            GameObject cAtt = PlaceHeightFitted(crate1, attic, "__AtticUpgrade_Crate1", new Vector3(-4.25f, 0f, 4.45f), new Vector3(0f, 18f, 0f), 0.62f, true);
            if (cAtt != null) PlaceHeightFitted(booksEncyc, attic, "__AtticUpgrade_Books", new Vector3(-4.25f, CalcWorldBounds(cAtt).max.y - attic.position.y, 4.45f), new Vector3(0f, 75f, 0f), 0.24f, true);
            PlaceHeightFitted(crate2, attic, "__AtticUpgrade_Crate2", new Vector3(-3.35f, 0f, 4.85f), new Vector3(0f, -24f, 0f), 0.48f, true);
            PlaceHeightFitted(suitcase, attic, "__AtticUpgrade_Suitcase", new Vector3(-4.55f, 0f, 3.25f), new Vector3(0f, 68f, 0f), 0.46f, true);
            PlaceHeightFitted(canRusted, attic, "__AtticUpgrade_Can", new Vector3(4.55f, 0f, 4.85f), Vector3.zero, 0.34f, true);

            // Replace flat FlameQuad_A / FlameQuad_B with real Multi-Layer URP Particle Fire, Embers & Smoke!
            GameObject fireRoot = GameObject.Find("Finale_LedgerFire");
            if (fireRoot != null)
            {
                ClearExistingVisualMounts(fireRoot.transform, "__FireVFX");
                // Keep FlameQuad_A & FlameQuad_B tiny/invisible or disable renderers so AtticFireEffect still compiles & scales smoothly without showing flat paper quads
                foreach (string fq in new[] { "FlameQuad_A", "FlameQuad_B" })
                {
                    Transform q = fireRoot.transform.Find(fq);
                    if (q != null) StripPrimitiveRenderer(q.gameObject);
                }

                AddParticleEffect(fireRoot.transform, "__FireVFX_Flames", "flame_01.png",
                    new Color(1.0f, 0.46f, 0.12f, 0.85f), 0.34f, 0.65f, 18f, 0.16f, true);
                AddParticleEffect(fireRoot.transform, "__FireVFX_Embers", "spark_02.png",
                    new Color(1.0f, 0.72f, 0.24f, 0.92f), 0.06f, 1.45f, 12f, 0.22f, true);
                AddParticleEffect(fireRoot.transform, "__FireVFX_Smoke", "smoke_04.png",
                    new Color(0.14f, 0.12f, 0.11f, 0.28f), 0.45f, 2.2f, 8f, 0.25f, false);
            }
        }

        // =========================================================================
        // 7B. EPILOGUE APARTMENT HALLWAY DRESSING (RUG, CONSOLE, ARTWORK, SCONCES, SWITCHES)
        // =========================================================================
        private static void UpgradeEpilogueVisuals()
        {
            GameObject epilogue = FindSceneObjectInactive("Epilogue_ApartmentHallway");
            if (epilogue == null) return;
            Transform ep = epilogue.transform;
            ClearExistingVisualMounts(ep, "__EpProp");

            MountSubAsset(PropsFbx, "Asset_FringedRug", ep, "__EpProp_HallRunner",
                new Vector3(0f, 0.012f, 7.2f), Vector3.zero, Vector3.one, true, true, overrideWorldSize: new Vector3(1.8f, 0.014f, 11.4f));

            string consoleFbx = $"{DownloadedBase}/03_Furniture/Tables/ClassicConsole_01/ClassicConsole_01_2k.fbx";
            string wallLamp = $"{DownloadedBase}/01_Environment/Hotel_Corridor/industrial_wall_lamp/industrial_wall_lamp_2k.fbx";
            string hang2 = $"{DownloadedBase}/04_Story_Props/Paintings/hanging_picture_frame_02/hanging_picture_frame_02_2k.fbx";
            string hang3 = $"{DownloadedBase}/04_Story_Props/Paintings/hanging_picture_frame_03/hanging_picture_frame_03_2k.fbx";
            string suitcase = $"{DownloadedBase}/03_Furniture/Decorations/vintage_suitcase/vintage_suitcase_2k.fbx";
            string trashCan = $"{DownloadedBase}/03_Furniture/Reception/metal_trash_can/metal_trash_can_2k.fbx";
            string deadRose = $"{DownloadedBase}/10_ImportedLibrary/Dead_Rose/Dead_Rose.fbx";
            string brassVase = $"{DownloadedBase}/03_Furniture/Decorations/brass_vase_01/brass_vase_01_2k.fbx";

            GameObject con = PlaceHeightFitted(consoleFbx, ep, "__EpProp_ConsoleW", new Vector3(-1.82f, 0f, 5.5f), new Vector3(0f, 90f, 0f), 0.78f, true);
            if (con != null)
            {
                float cty = CalcWorldBounds(con).max.y;
                GameObject bv = PlaceHeightFitted(brassVase, ep, "__EpProp_Vase", new Vector3(-1.82f, cty, 5.5f), Vector3.zero, 0.28f, true);
                if (bv != null) PlaceHeightFitted(deadRose, ep, "__EpProp_Rose", new Vector3(-1.82f, CalcWorldBounds(bv).max.y - 0.04f, 5.5f), new Vector3(0f, 25f, 0f), 0.28f, true);
            }
            PlaceHeightFitted(suitcase, ep, "__EpProp_Suitcase", new Vector3(1.85f, 0f, 6.85f), new Vector3(0f, -82f, 0f), 0.44f, true);
            PlaceHeightFitted(trashCan, ep, "__EpProp_Trash", new Vector3(1.90f, 0f, 11.45f), Vector3.zero, 0.56f, true);

            for (int i = 0; i < 4; i++)
            {
                float z = 2.5f + i * 3.0f;
                bool west = (i % 2 == 0);
                PlaceHeightFitted(wallLamp, ep, $"__EpProp_WallLamp_{i}",
                    new Vector3(west ? -2.04f : 2.04f, 2.02f, z), new Vector3(0f, west ? 90f : -90f, 0f), 0.36f, true);
                PlaceHeightFitted(west ? hang3 : hang2, ep, $"__EpProp_Art_{i}",
                    new Vector3(west ? -2.07f : 2.07f, 1.65f, z + 1.2f), new Vector3(0f, west ? 90f : -90f, 0f), 0.56f, true);
            }

            foreach (float sz in new[] { 3.72f, 6.22f, 10.72f })
            {
                MountSubAsset(PropsFbx, "Asset_WallSwitch", ep, $"__EpProp_Switch_{sz:0}",
                    new Vector3(2.09f, 1.25f, sz), new Vector3(0f, 90f, 0f), Vector3.one, false, true);
            }
        }

        private static void PlaceDecimatedFlowers(Transform parent, string name, Vector3 worldPos, float targetHeight)
        {
            GameObject lodAsset = AssetDatabase.LoadAssetAtPath<GameObject>(DriedFlowersLodFbx);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(
                $"{DownloadedBase}/03_Furniture/Decorations/Vase_Of_Dried_Flowers/source/Dried flowers/driedflowers.mat");
            if (lodAsset == null) return;

            GameObject container = new GameObject(name);
            container.transform.SetParent(parent, false);
            container.transform.position = worldPos;

            LOD[] lods = new LOD[3];
            float[] thresholds = { 0.35f, 0.14f, 0.04f };
            for (int t = 0; t < 3; t++)
            {
                Transform srcTier = FindDescendant(lodAsset.transform, $"DriedFlowers_LOD{t}");
                if (srcTier == null) continue;
                GameObject tierGo = UnityEngine.Object.Instantiate(srcTier.gameObject, container.transform);
                tierGo.name = $"DriedFlowers_LOD{t}";
                tierGo.transform.localPosition = Vector3.zero;
                tierGo.transform.localRotation = srcTier.localRotation;
                tierGo.transform.localScale = srcTier.localScale;
                if (mat != null)
                {
                    foreach (Renderer r in tierGo.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;
                }
                lods[t] = new LOD(thresholds[t], tierGo.GetComponentsInChildren<Renderer>(true));
            }

            Bounds b = CalcWorldBounds(container);
            if (b.size.y > 0.001f)
            {
                container.transform.localScale *= targetHeight / b.size.y;
                Bounds after = CalcWorldBounds(container);
                container.transform.position += new Vector3(worldPos.x - after.center.x, worldPos.y - after.min.y, worldPos.z - after.center.z);
            }

            LODGroup group = container.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
        }

        private static void PlaceFloodLightLod(Transform parent, string name, Vector3 localPos, Vector3 euler, float height)
        {
            GameObject lodAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FloodLightsLodFbx);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>($"{StylizedDir}/Materials/MAT_PH_flood_lights_2k.mat");
            if (lodAsset == null)
            {
                string fb = $"{DownloadedBase}/01_Environment/Hotel_Corridor/flood_lights/flood_lights_2k.fbx";
                PlaceHeightFitted(fb, parent, name, localPos, euler, height, true);
                return;
            }

            GameObject container = new GameObject(name);
            container.transform.SetParent(parent, false);
            container.transform.localPosition = localPos;
            container.transform.localRotation = Quaternion.Euler(euler);

            LOD[] lods = new LOD[3];
            float[] thresholds = { 0.35f, 0.14f, 0.04f };
            for (int t = 0; t < 3; t++)
            {
                Transform srcTier = FindDescendant(lodAsset.transform, $"FloodLights_LOD{t}");
                if (srcTier == null) continue;
                GameObject tierGo = UnityEngine.Object.Instantiate(srcTier.gameObject, container.transform);
                tierGo.name = $"FloodLights_LOD{t}";
                tierGo.transform.localPosition = Vector3.zero;
                tierGo.transform.localRotation = srcTier.localRotation;
                tierGo.transform.localScale = srcTier.localScale;
                if (mat != null)
                {
                    foreach (Renderer r in tierGo.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;
                }
                lods[t] = new LOD(thresholds[t], tierGo.GetComponentsInChildren<Renderer>(true));
            }

            Bounds b = CalcWorldBounds(container);
            if (b.size.y > 0.001f)
            {
                container.transform.localScale *= height / b.size.y;
                Bounds after = CalcWorldBounds(container);
                Vector3 wp = parent != null ? parent.TransformPoint(localPos) : localPos;
                container.transform.position += new Vector3(0f, wp.y - after.min.y, 0f);
            }

            LODGroup group = container.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
        }

        // =========================================================================
        // 8. CINEMATIC RECEPTION DESK EVIDENCE UPGRADE (ZERO CUBES/CYLINDERS!)
        // =========================================================================
        private static void UpgradeCinematicEvidenceProps(Transform envRoot)
        {
            Transform ev = FindSceneObjectInactive("Cinematic_EvidenceProps")?.transform;
            if (ev == null) return;

            ClearExistingVisualMounts(ev, "__EvidUpgrade");

            // Upgrade Daniel Photo Frame with Standing Picture Frame 02 FBX
            Transform frame = ev.Find("Cinematic_DanielPhotoFrame");
            if (frame != null)
            {
                StripPrimitiveRenderer(frame.gameObject);
                string standFrame = $"{DownloadedBase}/04_Story_Props/Paintings/standing_picture_frame_02/standing_picture_frame_02_2k.fbx";
                PlaceHeightFitted(standFrame, ev, "__EvidUpgrade_PhotoFrameModel",
                    frame.position, new Vector3(0f, -16f, 0f), 0.36f, false);
                Transform photo = frame.Find("Cinematic_DanielPhoto");
                if (photo != null)
                {
                    photo.localPosition = new Vector3(0f, 0.17f, 0.012f);
                    photo.localRotation = Quaternion.Euler(-12f, 180f, 0f);
                }
            }

            // Replace Cinematic_ImogenNotebook Cube with Binder Notebook FBX
            Transform nb = ev.Find("Cinematic_ImogenNotebook");
            if (nb != null)
            {
                StripPrimitiveRenderer(nb.gameObject);
                string binderFbx = $"{DownloadedBase}/04_Story_Props/Ledger/binder_notebook/binder_notebook_2k.fbx";
                PlaceHeightFitted(binderFbx, ev, "__EvidUpgrade_Binder", nb.position, new Vector3(0f, 14f, 0f), 0.045f, false);
            }

            // Replace Cinematic_BrassFlashlight Cylinder with Sculpted Blender Flashlight
            Transform flash = ev.Find("Cinematic_BrassFlashlight");
            if (flash != null)
            {
                StripPrimitiveRenderer(flash.gameObject);
                MountSubAsset(PropsFbx, "Asset_BrassFlashlight", ev, "__EvidUpgrade_Flashlight",
                    flash.position, new Vector3(0f, 38f, 0f), Vector3.one * 3.5f, false, false);
            }
        }

        // =========================================================================
        // 9. DECIMATED LOD SWAP FOR ULTRA-HEAVY PROPS (DRIED FLOWERS & CURTAIN)
        // =========================================================================
        private static void UpgradeHeavyPropLods(Transform propsRoot, Transform roomsRoot)
        {
            SwapToDecimatedLodPrefab(propsRoot, "driedflowers", DriedFlowersLodFbx, "DriedFlowers", true);
            SwapToDecimatedLodPrefab(propsRoot, "Curtain_Victorian", CurtainLodFbx, "VictorianCurtain", true);

            // Rebuild any legacy nested VictorianCurtain_LODGroup whose raw LOD0 sub-mesh was sideways (0,0,0)
            Transform staleCurtain = propsRoot != null ? propsRoot.Find("VictorianCurtain_LODGroup") : null;
            if (staleCurtain != null && staleCurtain.Find("VictorianCurtain_LODs") != null)
            {
                Vector3 cLocal = propsRoot.InverseTransformPoint(staleCurtain.position);
                cLocal.y = 0f;
                Vector3 cEuler = staleCurtain.eulerAngles;
                UnityEngine.Object.DestroyImmediate(staleCurtain.gameObject);
                PlaceDecimatedCurtain(propsRoot, "VictorianCurtain_LODGroup", cLocal, new Vector3(0f, cEuler.y, 0f), 3.05f);
            }
        }

        private static void SwapToDecimatedLodPrefab(
            Transform parent, string nameToken, string lodFbxPath, string lodPrefix, bool keepMatFromOriginal)
        {
            GameObject lodAsset = AssetDatabase.LoadAssetAtPath<GameObject>(lodFbxPath);
            if (lodAsset == null) return;

            Transform old = FindChildContaining(parent, nameToken);
            if (old == null) return;

            Material preservedMat = old.GetComponentInChildren<Renderer>(true)?.sharedMaterial;
            Vector3 worldPos = old.position;
            Bounds origBounds = CalcWorldBounds(old.gameObject);
            float origHeight = origBounds.size.y;
            Quaternion origRot = Quaternion.Euler(0f, old.eulerAngles.y, 0f);

            UnityEngine.Object.DestroyImmediate(old.gameObject);

            GameObject container = new GameObject($"{lodPrefix}_LODGroup");
            container.transform.SetParent(parent, false);
            container.transform.position = worldPos;
            container.transform.rotation = origRot;

            LOD[] lods = new LOD[3];
            float[] thresholds = { 0.35f, 0.14f, 0.04f };
            for (int t = 0; t < 3; t++)
            {
                Transform srcTier = FindDescendant(lodAsset.transform, $"{lodPrefix}_LOD{t}");
                if (srcTier == null) continue;
                GameObject tierGo = UnityEngine.Object.Instantiate(srcTier.gameObject, container.transform);
                tierGo.name = $"{lodPrefix}_LOD{t}";
                tierGo.transform.localPosition = Vector3.zero;
                tierGo.transform.localRotation = srcTier.localRotation;
                tierGo.transform.localScale = srcTier.localScale;
                if (preservedMat != null)
                {
                    foreach (Renderer r in tierGo.GetComponentsInChildren<Renderer>(true))
                    {
                        Material[] arr = r.sharedMaterials;
                        for (int m = 0; m < arr.Length; m++) arr[m] = preservedMat;
                        r.sharedMaterials = arr;
                    }
                }
                lods[t] = new LOD(thresholds[t], tierGo.GetComponentsInChildren<Renderer>(true));
            }

            Bounds curBounds = CalcWorldBounds(container);
            if (curBounds.size.y > 0.001f && origHeight > 0.01f)
            {
                container.transform.localScale *= origHeight / curBounds.size.y;
                Bounds after = CalcWorldBounds(container);
                container.transform.position += new Vector3(
                    origBounds.center.x - after.center.x,
                    origBounds.min.y - after.min.y,
                    origBounds.center.z - after.center.z);
            }

            LODGroup group = container.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
        }

        private static void PlaceDecimatedCurtain(Transform parent, string name, Vector3 localPos, Vector3 euler, float height)
        {
            GameObject lodAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CurtainLodFbx);
            Material curtainMat = AssetDatabase.LoadAssetAtPath<Material>(
                $"{DownloadedBase}/03_Furniture/Decorations/Victorian_Curtain/source/Victorian_Curtain.mat");
            if (lodAsset == null)
            {
                string fallback = $"{DownloadedBase}/03_Furniture/Decorations/Victorian_Curtain/source/Curtain_Victorian.fbx";
                PlaceHeightFitted(fallback, parent, name, localPos, euler, height, false);
                return;
            }

            GameObject container = new GameObject(name);
            container.transform.SetParent(parent, false);
            container.transform.localPosition = localPos;
            container.transform.localRotation = Quaternion.Euler(euler);

            LOD[] lods = new LOD[3];
            float[] thresholds = { 0.35f, 0.14f, 0.04f };
            for (int t = 0; t < 3; t++)
            {
                Transform srcTier = FindDescendant(lodAsset.transform, $"VictorianCurtain_LOD{t}");
                if (srcTier == null) continue;
                GameObject tierGo = UnityEngine.Object.Instantiate(srcTier.gameObject, container.transform);
                tierGo.name = $"Curtain_LOD{t}";
                tierGo.transform.localPosition = Vector3.zero;
                tierGo.transform.localRotation = srcTier.localRotation;
                tierGo.transform.localScale = srcTier.localScale;
                if (curtainMat != null)
                {
                    foreach (Renderer r in tierGo.GetComponentsInChildren<Renderer>(true))
                    {
                        r.sharedMaterial = curtainMat;
                    }
                }
                lods[t] = new LOD(thresholds[t], tierGo.GetComponentsInChildren<Renderer>(true));
            }

            Bounds b = CalcWorldBounds(container);
            if (b.size.y > 0.001f)
            {
                container.transform.localScale *= height / b.size.y;
                Bounds after = CalcWorldBounds(container);
                Vector3 wp = parent.TransformPoint(localPos);
                container.transform.position += new Vector3(0f, wp.y - after.min.y, 0f);
            }

            LODGroup group = container.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
        }

        // =========================================================================
        // 10. LIGHT PROBES, MIXED LIGHTING COHESION, STATIC OCCLUDERS & BAKE
        // =========================================================================
        private static void BuildLightProbesAndRefineLighting(Transform lightRoot, Transform roomsRoot)
        {
            GameObject oldProbes = GameObject.Find("Hotel_LightProbeGroup");
            if (oldProbes != null) UnityEngine.Object.DestroyImmediate(oldProbes);

            GameObject probeGo = new GameObject("Hotel_LightProbeGroup");
            probeGo.transform.SetParent(lightRoot, false);
            LightProbeGroup lpg = probeGo.AddComponent<LightProbeGroup>();

            List<Vector3> pts = new List<Vector3>();
            // Lobby probes
            for (float x = -5f; x <= 5f; x += 2.5f)
                for (float z = -12f; z <= 1f; z += 3.25f)
                    for (float y = 0.5f; y <= 2.6f; y += 1.4f)
                        pts.Add(new Vector3(x, y, z));

            // Corridor probes
            for (float z = 4f; z <= 60f; z += 4.5f)
                for (float x = -1.3f; x <= 1.3f; x += 2.6f)
                    for (float y = 0.6f; y <= 2.5f; y += 1.5f)
                        pts.Add(new Vector3(x, y, z));

            // 4 Rooms probes
            Vector3[] roomCenters = { new Vector3(5.3f, 0f, 17f), new Vector3(-5.3f, 0f, 29f), new Vector3(5.3f, 0f, 41f), new Vector3(-5.3f, 0f, 53f) };
            foreach (Vector3 rc in roomCenters)
                for (float dx = -2.2f; dx <= 2.2f; dx += 2.2f)
                    for (float dz = -2.2f; dz <= 2.2f; dz += 2.2f)
                        for (float dy = 0.5f; dy <= 2.4f; dy += 1.5f)
                            pts.Add(rc + new Vector3(dx, dy, dz));

            // Staircase & Attic probes
            for (float z = 70f; z <= 80f; z += 2.5f)
                for (float x = -4.2f; x <= 4.2f; x += 2.8f)
                    for (float y = 4.2f; y <= 6.8f; y += 1.8f)
                        pts.Add(new Vector3(x, y, z));

            lpg.probePositions = pts.ToArray();

            // Lift global indirect bounce & convert room key lights to Mixed so furniture receives clean specular & diffuse detail
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.125f, 0.110f, 0.088f);
            RenderSettings.reflectionIntensity = 0.28f;

            foreach (Light l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (l == null) continue;
                if (l.name.Contains("_Light") && (l.name.StartsWith("Room_") || l.name.Contains("ElevatorLobby") || l.name.Contains("ReceptionDesk")))
                {
                    l.lightmapBakeType = LightmapBakeType.Mixed;
                    if (l.name.StartsWith("Room_"))
                    {
                        l.intensity = Mathf.Max(l.intensity, 4.2f);
                        l.range = Mathf.Max(l.range, 12.5f);
                    }
                }
                else if (l.name.StartsWith("CorridorLight_"))
                {
                    l.lightmapBakeType = LightmapBakeType.Mixed;
                }
            }
        }

        private static void EnsureOcclusionAreas(Transform envRoot)
        {
            ClearExistingVisualMounts(envRoot, "__OcclusionArea");

            GameObject hotelArea = new GameObject("__OcclusionArea_Hotel");
            hotelArea.transform.SetParent(envRoot, false);
            OcclusionArea oa1 = hotelArea.AddComponent<OcclusionArea>();
            oa1.center = new Vector3(0f, 3.8f, 34f);
            oa1.size = new Vector3(24f, 11f, 108f);

            GameObject epArea = new GameObject("__OcclusionArea_Epilogue");
            epArea.transform.SetParent(envRoot, false);
            OcclusionArea oa2 = epArea.AddComponent<OcclusionArea>();
            oa2.center = new Vector3(200f, 2f, 7f);
            oa2.size = new Vector3(10f, 6f, 20f);
        }

        private static void ConfigureStaticFlagsAndLodGroups()
        {
            // Structural Occluders + Occludees for crisp 60 FPS occlusion culling
            string[] occluderTokens = { "Wall_", "CorridorFloor", "CorridorCeiling", "RoomFloor", "RoomCeiling", "LobbyFloor", "LobbyCeiling", "AtticFloor", "AtticWall", "RoofSlope", "Junction_", "StairWall", "StairCeiling" };

            // Door hinges, elevator door panels and the attic door move at runtime: never batch them.
            List<Transform> movingRoots = EndlessHallway.EditorTools.DoorAnimationFixer.CollectMovingRoots();

            foreach (Renderer r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r == null) continue;
                if (EndlessHallway.EditorTools.DoorAnimationFixer.IsUnderMovingRoot(r.transform, movingRoots))
                {
                    GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.OccludeeStatic);
                    continue;
                }

                string gname = r.gameObject.name;
                bool isOccluder = occluderTokens.Any(t => gname.StartsWith(t));
                if (isOccluder)
                {
                    GameObjectUtility.SetStaticEditorFlags(r.gameObject,
                        StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic);
                    continue;
                }

                // Dynamic anomaly / moving door / observer objects remain Occludees only
                bool dynamicActor = gname.Contains("GateDoor") || gname.Contains("DoorLeaf") || gname.Contains("AtticDoor")
                    || r.GetComponentInParent<EndlessHallway.Observer.ObserverAI>() != null
                    || r.GetComponentInParent<FirstPersonController>() != null;
                if (!dynamicActor && r.gameObject.activeInHierarchy)
                {
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    bool completeVertexAttrs = mf != null && mf.sharedMesh != null
                        && mf.sharedMesh.vertexCount > 0
                        && mf.sharedMesh.HasVertexAttribute(VertexAttribute.Position)
                        && mf.sharedMesh.HasVertexAttribute(VertexAttribute.Normal)
                        && mf.sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord0);
                    StaticEditorFlags flags = completeVertexAttrs
                        ? (StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic)
                        : 0;
                    GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags);
                }
            }

            // Attach distance-cull LODGroups to high-poly furniture/decor (>2500 tris) that don't already have LODGroup
            var roots = new[] { GameObject.Find("--- PROPS ---"), GameObject.Find("--- ROOMS ---"), GameObject.Find("--- ENVIRONMENT ---") };
            foreach (GameObject root in roots)
            {
                if (root == null) continue;
                foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf == null || mf.sharedMesh == null) continue;
                    int tris = mf.sharedMesh.triangles.Length / 3;
                    if (tris < 2500) continue;
                    if (mf.GetComponentInParent<LODGroup>() != null) continue;

                    GameObject targetGo = mf.gameObject;
                    if (PrefabUtility.IsPartOfPrefabInstance(targetGo) && !PrefabUtility.IsAnyPrefabInstanceRoot(targetGo))
                    {
                        GameObject prefabRoot = PrefabUtility.GetNearestPrefabInstanceRoot(targetGo);
                        if (prefabRoot != null) targetGo = prefabRoot;
                    }
                    if (targetGo.GetComponentInParent<LODGroup>() != null || targetGo.GetComponent<LODGroup>() != null) continue;

                    Renderer[] rends = targetGo == mf.gameObject
                        ? mf.GetComponents<Renderer>()
                        : targetGo.GetComponentsInChildren<Renderer>(true);
                    if (rends == null || rends.Length == 0) continue;

                    LODGroup group = targetGo.AddComponent<LODGroup>();
                    if (group == null) continue;
                    group.SetLODs(new[] { new LOD(0.03f, rends) });
                    group.RecalculateBounds();
                }
            }
        }

        private static void BakeLightingSafe(bool asyncBake)
        {
            LightingSettings ls = Lightmapping.lightingSettings;
            if (ls == null)
            {
                ls = new LightingSettings();
                AssetDatabase.CreateAsset(ls, "Assets/_Project/Scenes/Hotel_LightingSettings.lighting");
                Lightmapping.lightingSettings = ls;
            }
            ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            ls.lightmapResolution = 16f;
            ls.indirectSampleCount = 128;
            ls.directSampleCount = 16;
            ls.mixedBakeMode = MixedLightingMode.Shadowmask;
            if (asyncBake)
            {
                Lightmapping.BakeAsync();
            }
            else
            {
                Lightmapping.Bake();
            }
        }

        // =========================================================================
        // HELPER METHODS
        // =========================================================================
        private static void UpgradeRugWithFringe(string rugName, float widthX, float lengthZ, bool isLocalParent)
        {
            GameObject rug = GameObject.Find(rugName);
            if (rug == null) return;
            ClearExistingVisualMounts(rug.transform, "__RugModel");
            StripPrimitiveRenderer(rug);
            MountSubAsset(PropsFbx, "Asset_FringedRug", rug.transform, "__RugModel_Mesh",
                Vector3.zero, Vector3.zero, new Vector3(1f, 1f, 1f), true, false, overrideWorldSize: new Vector3(widthX, 0.014f, lengthZ));
        }

        private static void AddBrassPlaqueBezel(Transform plaque, Vector3 worldSize, Vector3 localRotEuler)
        {
            ClearExistingVisualMounts(plaque, "__BezelModel");
            Transform child = MountSubAsset(DoorsFbx, "WallPlaqueFrame_Asset", plaque, "__BezelModel_Frame",
                Vector3.zero, localRotEuler, Vector3.one, false, false);
            if (child != null)
            {
                child.localScale = new Vector3(worldSize.x, worldSize.y, 1f);
            }
        }

        private static Transform MountSubAsset(
            string fbxPath, string subName, Transform parent, string instName,
            Vector3 pos, Vector3 euler, Vector3 scale, bool markStatic, bool posIsLocal, Vector3? overrideWorldSize = null)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null)
            {
                Debug.LogWarning($"[HorrorUpgrade] Missing FBX: {fbxPath}");
                return null;
            }
            Transform sub = FindDescendant(fbx.transform, subName);
            if (sub == null)
            {
                Debug.LogWarning($"[HorrorUpgrade] Missing sub-object '{subName}' in {fbxPath}");
                return null;
            }

            Transform mountParent = parent;
            Vector3 ls = parent != null ? parent.lossyScale : Vector3.one;
            bool nonUnitScale = parent != null && (Mathf.Abs(ls.x - 1f) > 0.01f || Mathf.Abs(ls.y - 1f) > 0.01f || Mathf.Abs(ls.z - 1f) > 0.01f);
            GameObject wrapper = new GameObject(instName);

            if (nonUnitScale)
            {
                GameObject unscale = new GameObject(instName);
                unscale.transform.SetParent(parent, false);
                if (posIsLocal) unscale.transform.localPosition = pos;
                else if (pos == Vector3.zero) unscale.transform.localPosition = Vector3.zero;
                else unscale.transform.position = pos;
                unscale.transform.localRotation = Quaternion.identity;
                unscale.transform.localScale = new Vector3(
                    Mathf.Abs(ls.x) > 0.0001f ? 1f / ls.x : 1f,
                    Mathf.Abs(ls.y) > 0.0001f ? 1f / ls.y : 1f,
                    Mathf.Abs(ls.z) > 0.0001f ? 1f / ls.z : 1f);
                mountParent = unscale.transform;
                wrapper.name = instName + "_Pivot";
                wrapper.transform.SetParent(mountParent, false);
                wrapper.transform.localPosition = Vector3.zero;
            }
            else
            {
                wrapper.transform.SetParent(mountParent, false);
                if (posIsLocal) wrapper.transform.localPosition = pos;
                else if (mountParent != null && pos == Vector3.zero) wrapper.transform.localPosition = Vector3.zero;
                else wrapper.transform.position = pos;
            }

            wrapper.transform.localRotation = Quaternion.Euler(euler);
            wrapper.transform.localScale = scale;

            // Instantiate ONLY the sub-object branch (not the entire root FBX!) and preserve Blender's -90 X rotation
            GameObject go = UnityEngine.Object.Instantiate(sub.gameObject, wrapper.transform);
            go.name = sub.gameObject.name;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = sub.localRotation;
            go.transform.localScale = sub.localScale;

            if (overrideWorldSize.HasValue)
            {
                Bounds b = CalcWorldBounds(wrapper);
                if (b.size.x > 0.001f && b.size.z > 0.001f)
                {
                    Vector3 s = wrapper.transform.localScale;
                    wrapper.transform.localScale = new Vector3(
                        s.x * (overrideWorldSize.Value.x / Mathf.Max(0.001f, b.size.x)),
                        1f,
                        s.z * (overrideWorldSize.Value.z / Mathf.Max(0.001f, b.size.z)));
                }
            }

            if (markStatic) MarkStaticOccluder(wrapper, false, true);
            return wrapper.transform;
        }

        private static GameObject PlaceHeightFitted(
            string fbxPath, Transform parent, string instName, Vector3 pos, Vector3 euler, float targetHeight, bool posIsLocal)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null) return null;

            // Wrap prefab in a clean container so single-mesh Poly Haven FBXs preserve their root (-90, 0, 0) & (100, 100, 100) transform
            GameObject wrapper = new GameObject(instName);
            wrapper.transform.SetParent(parent, false);
            Vector3 worldTarget = posIsLocal && parent != null ? parent.TransformPoint(pos) : pos;
            wrapper.transform.position = worldTarget;
            wrapper.transform.rotation = Quaternion.Euler(euler);

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, wrapper.transform);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = fbx.transform.localRotation;
            inst.transform.localScale = fbx.transform.localScale;

            Bounds b = CalcWorldBounds(wrapper);
            if (b.size.y > 0.0001f && targetHeight > 0f)
            {
                wrapper.transform.localScale *= targetHeight / b.size.y;
                Bounds after = CalcWorldBounds(wrapper);
                wrapper.transform.position += new Vector3(
                    worldTarget.x - after.center.x,
                    worldTarget.y - after.min.y,
                    worldTarget.z - after.center.z);
            }

            return wrapper;
        }

        private static GameObject PlaceCeilingHangingModel(
            string fbxPath, Transform parent, string instName, Vector3 ceilingPos, float targetHeight)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null) return null;

            GameObject wrapper = new GameObject(instName);
            wrapper.transform.SetParent(parent, false);
            Vector3 worldCeiling = parent != null ? parent.TransformPoint(ceilingPos) : ceilingPos;
            wrapper.transform.position = worldCeiling;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, wrapper.transform);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = fbx.transform.localRotation;
            inst.transform.localScale = fbx.transform.localScale;

            Bounds b = CalcWorldBounds(wrapper);
            if (b.size.y > 0.0001f && targetHeight > 0f)
            {
                wrapper.transform.localScale *= targetHeight / b.size.y;
                Bounds after = CalcWorldBounds(wrapper);
                wrapper.transform.position += new Vector3(
                    worldCeiling.x - after.center.x,
                    worldCeiling.y - after.max.y,
                    worldCeiling.z - after.center.z);
            }

            return wrapper;
        }

        private static void PlaceBestSubmeshOrModel(
            string fbxPath, string[] tokens, Transform parent, string instName, Vector3 pos, Vector3 euler, float lengthMeters, bool isLocal)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null) return;

            Transform picked = null;
            foreach (Transform t in fbx.GetComponentsInChildren<Transform>(true))
            {
                if (t == fbx.transform || t.GetComponent<Renderer>() == null) continue;
                string low = t.name.ToLowerInvariant();
                if (tokens.Any(tok => low.Contains(tok)))
                {
                    picked = t;
                    break;
                }
            }
            if (picked == null) picked = fbx.GetComponentInChildren<Renderer>(true)?.transform;
            if (picked == null) return;

            GameObject inst = new GameObject(instName);
            inst.transform.SetParent(parent, false);
            Vector3 worldTarget = isLocal && parent != null ? parent.TransformPoint(pos) : pos;
            inst.transform.position = worldTarget;
            inst.transform.rotation = Quaternion.Euler(euler);
            GameObject subClone = UnityEngine.Object.Instantiate(picked.gameObject, inst.transform);
            subClone.name = picked.gameObject.name;
            subClone.transform.localPosition = Vector3.zero;
            subClone.transform.localRotation = picked.localRotation;
            subClone.transform.localScale = picked.localScale;
            Bounds b = CalcWorldBounds(inst);
            float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (maxDim > 0.001f)
            {
                inst.transform.localScale *= lengthMeters / maxDim;
                Bounds after = CalcWorldBounds(inst);
                inst.transform.position += worldTarget - after.center;
            }
        }

        private static void AddParticleEffect(
            Transform parent, string name, string spriteFile, Color color,
            float size, float lifetime, float rate, float radius, bool additive)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = lifetime;
            main.startSpeed = additive ? 0.35f : 0.22f;
            main.startSize = size;
            main.startColor = color;
            main.maxParticles = 60;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = rate;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = radius;

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Material mat = new Material(shader);
            mat.SetFloat("_Surface", 1f);
            mat.SetColor("_BaseColor", color);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ParticlesBase}/{spriteFile}");
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            psr.sharedMaterial = mat;
        }

        private static void AddSparkEmitter(Transform parent, string name, Vector3 worldPos)
        {
            Transform existing = parent.Find(name);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.35f;
            main.startSpeed = 1.6f;
            main.startSize = 0.045f;
            main.startColor = new Color(1f, 0.78f, 0.36f, 0.9f);
            main.gravityModifier = 0.65f;
            main.maxParticles = 18;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0.2f, 4, 7, 1, 4.2f) });

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 35f;
            sh.radius = 0.06f;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            mat.SetFloat("_Surface", 1f);
            mat.SetColor("_BaseColor", new Color(1f, 0.78f, 0.36f, 0.9f));
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.One);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{ParticlesBase}/spark_01.png");
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            psr.sharedMaterial = mat;
        }

        private static void StripPrimitiveRenderer(GameObject go)
        {
            if (go == null) return;
            if (go.TryGetComponent(out MeshRenderer mr)) UnityEngine.Object.DestroyImmediate(mr);
            if (go.TryGetComponent(out MeshFilter mf)) UnityEngine.Object.DestroyImmediate(mf);
        }

        private static void PurgeLegacyUpgradeArtifacts()
        {
            List<GameObject> doom = new List<GameObject>();
            foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t == null) continue;
                string n = t.name;
                // Only purge root-level stray clones whose parent is NOT our wrapper/pivot
                if (t.parent != null && (t.parent.name.StartsWith("__") || t.parent.name.EndsWith("_LODGroup"))) continue;
                if (n.StartsWith("MarrowPoint_")
                    || n.StartsWith("modular_airduct_circular_01_1k")
                    || n.StartsWith("modular_industrial_pipes_01_1k"))
                {
                    doom.Add(t.gameObject);
                }
            }
            foreach (GameObject g in doom)
            {
                if (g != null) UnityEngine.Object.DestroyImmediate(g);
            }
            if (doom.Count > 0)
            {
                Debug.Log($"[HorrorWorldUpgrade] Purged {doom.Count} legacy unprefixed prefab clones.");
            }
        }

        private static void ClearExistingVisualMounts(Transform parent, string prefix)
        {
            if (parent == null) return;
            List<GameObject> doom = new List<GameObject>();
            foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t != parent && t.name.StartsWith(prefix))
                {
                    doom.Add(t.gameObject);
                }
            }
            foreach (var g in doom)
            {
                if (g != null) UnityEngine.Object.DestroyImmediate(g);
            }
        }

        private static void MarkStaticOccluder(GameObject go, bool isOccluder, bool contributeGi)
        {
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                MeshFilter mf = t.GetComponent<MeshFilter>();
                bool completeVertexAttrs = mf != null && mf.sharedMesh != null
                    && mf.sharedMesh.vertexCount > 0
                    && mf.sharedMesh.HasVertexAttribute(VertexAttribute.Position)
                    && mf.sharedMesh.HasVertexAttribute(VertexAttribute.Normal)
                    && mf.sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord0);
                StaticEditorFlags flags = completeVertexAttrs ? StaticEditorFlags.OccludeeStatic : 0;
                if (completeVertexAttrs) flags |= StaticEditorFlags.BatchingStatic;
                if (contributeGi && completeVertexAttrs) flags |= StaticEditorFlags.ContributeGI;
                if (isOccluder && completeVertexAttrs) flags |= StaticEditorFlags.OccluderStatic;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
            }
        }

        private static void FitUniformToWidth(GameObject go, float targetZOrXLength)
        {
            Bounds b = CalcWorldBounds(go);
            float maxH = Mathf.Max(b.size.x, b.size.z);
            if (maxH > 0.001f) go.transform.localScale *= targetZOrXLength / maxH;
        }

        private static void AlignTopToY(GameObject go, float worldTopY)
        {
            Bounds b = CalcWorldBounds(go);
            go.transform.position += new Vector3(0f, worldTopY - b.max.y, 0f);
        }

        private static Bounds CalcWorldBounds(GameObject go)
        {
            Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            bool init = false;
            foreach (Renderer r in rends)
            {
                if (r == null) continue;
                if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        private static Transform FindDescendant(Transform root, string exactName)
        {
            if (root == null) return null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == exactName) return t;
            }
            return null;
        }

        private static Transform FindChildContaining(Transform root, string token)
        {
            if (root == null) return null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t != root && t.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0) return t;
            }
            return null;
        }

        private static Transform FindSceneChildByAssetName(Transform root, string token) => FindChildContaining(root, token);

        private static GameObject FindSceneObjectInactive(string name)
        {
            foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.name == name) return t.gameObject;
            }
            return null;
        }

        private static Transform EnsureRoot(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go == null) go = new GameObject(name);
            return go.transform;
        }

        private static Transform GetOrRecreateChild(Transform parent, string name)
        {
            Transform old = parent.Find(name);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }
    }
}
