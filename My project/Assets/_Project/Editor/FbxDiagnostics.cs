using System.Text;
using UnityEditor;
using UnityEngine;

namespace EndlessHallway.Editor
{
    public static class FbxDiagnostics
    {
        private const string ArtBase = "Assets/_Project/Art/DownloadedAssets";

        public static void InspectAllUsedModels()
        {
            string[] paths =
            {
                $"{ArtBase}/01_Environment/Hotel_Corridor/Weathered_Fluorescent_Light/source/fluroscentlight2.fbx",
                $"{ArtBase}/01_Environment/Hotel_Corridor/industrial_wall_sconce/industrial_wall_sconce_2k.fbx",
                $"{ArtBase}/01_Environment/Hotel_Corridor/industrial_caged_sconce/industrial_caged_sconce_2k.fbx",
                $"{ArtBase}/01_Environment/Attic/scandinavian_masonry_heater/scandinavian_masonry_heater_2k.fbx",
                $"{ArtBase}/01_Environment/Attic/wooden_crate_01/wooden_crate_01_2k.fbx",
                $"{ArtBase}/01_Environment/Attic/wooden_crate_02/wooden_crate_02_2k.fbx",
                $"{ArtBase}/01_Environment/Attic/wooden_ladder/wooden_ladder_2k.fbx",
                $"{ArtBase}/01_Environment/Attic/pull_chain_light_socket/pull_chain_light_socket_2k.fbx",
                $"{ArtBase}/03_Furniture/Reception/Antique_Wooden_Desk/source/desk.fbx",
                $"{ArtBase}/03_Furniture/Reception/CashRegister_01/CashRegister_01_2k.fbx",
                $"{ArtBase}/03_Furniture/Reception/wooden_bookshelf_worn/wooden_bookshelf_worn_2k.fbx",
                $"{ArtBase}/03_Furniture/Reception/old_bed_frame/old_bed_frame_2k.fbx",
                $"{ArtBase}/03_Furniture/Reception/GothicBed_01/GothicBed_01_2k.fbx",
                $"{ArtBase}/03_Furniture/Reception/metal_office_desk/metal_office_desk_2k.fbx",
                $"{ArtBase}/03_Furniture/Chairs/ArmChair_01/ArmChair_01_2k.fbx",
                $"{ArtBase}/03_Furniture/Chairs/Sofa_01/Sofa_01_2k.fbx",
                $"{ArtBase}/03_Furniture/Chairs/WoodenChair_01/WoodenChair_01_2k.fbx",
                $"{ArtBase}/03_Furniture/Chairs/GreenChair_01/GreenChair_01_2k.fbx",
                $"{ArtBase}/03_Furniture/Chairs/Rockingchair_01/Rockingchair_01_2k.fbx",
                $"{ArtBase}/03_Furniture/Chairs/painted_wooden_chair_02/painted_wooden_chair_02_2k.fbx",
                $"{ArtBase}/03_Furniture/Tables/CoffeeTable_01/CoffeeTable_01_2k.fbx",
                $"{ArtBase}/03_Furniture/Tables/ClassicConsole_01/ClassicConsole_01_2k.fbx",
                $"{ArtBase}/03_Furniture/Tables/ClassicNightstand_01/ClassicNightstand_01_2k.fbx",
                $"{ArtBase}/03_Furniture/Tables/WoodenTable_01/WoodenTable_01_2k.fbx",
                $"{ArtBase}/03_Furniture/Tables/WoodenTable_02/WoodenTable_02_2k.fbx",
                $"{ArtBase}/03_Furniture/Decorations/Old_Wall_Telephone_Webster3D/source/Old_Telephone.fbx",
                $"{ArtBase}/03_Furniture/Decorations/Vase_Of_Dried_Flowers/source/Dried flowers/driedflowers.fbx",
                $"{ArtBase}/03_Furniture/Decorations/vintage_suitcase/vintage_suitcase_2k.fbx",
                $"{ArtBase}/03_Furniture/Decorations/Victorian_Curtain/source/Curtain_Victorian.fbx",
                $"{ArtBase}/03_Furniture/Decorations/Chandelier_01/Chandelier_01_2k.fbx",
                $"{ArtBase}/03_Furniture/Decorations/brass_candleholders/brass_candleholders_2k.fbx",
                $"{ArtBase}/03_Furniture/Decorations/wheelchair_01/wheelchair_01_2k.fbx",
                $"{ArtBase}/03_Furniture/Decorations/can_rusted/can_rusted_2k.fbx",
                $"{ArtBase}/03_Furniture/Decorations/mantel_clock_01/mantel_clock_01_2k.fbx",
                $"{ArtBase}/03_Furniture/Decorations/vintage_grandfather_clock_01/vintage_grandfather_clock_01_2k.fbx",
                $"{ArtBase}/03_Furniture/Decorations/ornate_mirror_01/ornate_mirror_01_2k.fbx",
                $"{ArtBase}/04_Story_Props/Noticeboard/Corkboard/source/SM_Bunker_CorkBoard_A/SM_Bunker_CorkBoard_A.fbx",
                $"{ArtBase}/04_Story_Props/Noticeboard/Push_Pin/source/Push Pin - Export - Sketchfab.fbx",
                $"{ArtBase}/04_Story_Props/Paintings/fancy_picture_frame_01/fancy_picture_frame_01_2k.fbx",
                $"{ArtBase}/04_Story_Props/Paintings/fancy_picture_frame_02/fancy_picture_frame_02_2k.fbx",
                $"{ArtBase}/04_Story_Props/Lantern/Lantern_01/Lantern_01_2k.fbx",
                $"{ArtBase}/04_Story_Props/Lantern/vintage_oil_lamp/vintage_oil_lamp_2k.fbx",
                $"{ArtBase}/04_Story_Props/Incident_Reports/clipboard/clipboard_2k.fbx",
                $"{ArtBase}/04_Story_Props/Ledger/Book_Open/source/BookOpen.fbx",
                $"{ArtBase}/04_Story_Props/Room_Numbers/Key_9_CC0/source/Key9.fbx",
            };

            var sb = new StringBuilder();
            foreach (string p in paths)
            {
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (asset == null) { sb.AppendLine($"MISSING: {p}"); continue; }
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                inst.transform.position = Vector3.zero;
                inst.transform.rotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;

                var rends = inst.GetComponentsInChildren<Renderer>();
                Bounds b = rends.Length > 0 ? rends[0].bounds : new Bounds();
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);

                string childInfo = inst.transform.childCount > 0
                    ? $"child0={inst.transform.GetChild(0).name} rot={inst.transform.GetChild(0).localEulerAngles}"
                    : "noChild";
                sb.AppendLine($"{System.IO.Path.GetFileName(p)} | rawSize=({b.size.x:F4}, {b.size.y:F4}, {b.size.z:F4}) | {childInfo}");
                Object.DestroyImmediate(inst);
            }
            System.IO.File.WriteAllText(@"C:\Users\BASIT\.gemini\antigravity\brain\583a4576-0ac7-4836-93f0-bdfaa97817ce\scratch\fbx_raw_bounds.txt", sb.ToString());
        }
    }
}
