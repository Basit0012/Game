using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EndlessHallway.EditorTools
{
    /// <summary>
    /// Layout pass for Hotel_MarrowPoint, run after the world upgrade has spawned its props.
    /// It fixes props that clip into walls, doors or each other, float in the air or sit
    /// sunk into furniture, and re-dresses each area the way real period hotels are laid out:
    ///  - furniture squared to the walls and pushed flush, only deliberately "disturbed" items left askew
    ///  - beds with the headboard on a wall, a nightstand at the head and art centred above
    ///  - reception counter facing the guests with the clerk between counter and key shelf
    ///  - lounge seating grouped around a coffee table, chandelier centred above it
    ///  - wall art and sconces in a steady rhythm, never mounted on a door
    /// Every step uses absolute targets, so running it again changes nothing.
    /// </summary>
    public static class HotelSetDressingPass
    {
        private const string Props = "--- PROPS ---";
        private const string Corridor = "__WorldUpgrade_Visuals";

        private static StringBuilder _log;

        [MenuItem("Tools/The Endless Hallway/Fix Hotel Set Dressing")]
        public static void RunMenu()
        {
            string log = Apply();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[SetDressing] Layout pass applied.\n" + log);
            Debug.Log("[SetDressing] Audit after pass:\n" + Audit());
        }

        [MenuItem("Tools/The Endless Hallway/Audit Hotel Set Dressing")]
        public static void AuditMenu()
        {
            Debug.Log("[SetDressing] Audit:\n" + Audit());
        }

        public static string Apply()
        {
            _log = new StringBuilder();
            Lobby();
            CorridorAndStairs();
            Room210();
            Room212();
            Room214();
            Room216();
            Attic();
            EpilogueHallway();
            Materials();
            return _log.ToString();
        }

        // ------------------------------------------------------------------ Lobby

        private static void Lobby()
        {
            // Reception: counter runs along the east wall facing the guests, clerk behind it, key shelf behind the clerk.
            GameObject desk = P(Props, "desk", 4.0f, -8.5f);
            Fit(desk, 180f, Ctr(4.0f), Ctr(-8.5f), Min(0f),
                P(Props, "CashRegister_01_2k", 4.0f, -9.0f),
                P(Props, "stationery_supplies_2k", 4.1f, -8.1f),
                P(Props, "vintage_stapler_2k", 3.6f, -8.9f),
                P(Props, "IncidentReport_Claim4471M", 3.6f, -8.5f),
                P(Props, "__ReportClipboard_Prop", 3.6f, -8.5f),
                P(Props, "__LobbyUpgrade_DeskPhone", 4.5f, -8.5f),
                P(Props, "__LobbyUpgrade_DeskLamp", 4.0f, -7.6f),
                P(Props, "__LobbyUpgrade_Guestbook", 3.1f, -8.4f),
                P(Props, "__LobbyUpgrade_MasterKey", 3.4f, -8.1f));
            // The till hung half off the counter edge; keep every counter item fully on the top.
            // A night-desk counter holds a few things with a purpose, not a supply cupboard:
            // till at the north end, bell-phone at the south end, the open register and the claim file
            // in the middle facing the guest, and the master key laid by the till.
            // The lamp, stapler and pen pot only crowded the top, so they go.
            Hide(P(Props, "__LobbyUpgrade_DeskLamp", 3.8f, -8.35f));
            Hide(P(Props, "stationery_supplies_2k", 3.65f, -8.36f));
            Hide(P(Props, "vintage_stapler_2k", 4.37f, -8.85f));
            if (desk != null)
            {
                Bounds d = WB(desk);
                float top = d.max.y;
                Fit(P(Props, "CashRegister_01_2k", 4.25f, -8.55f), null, Ctr(d.center.x + 0.12f), Max(d.max.z - 0.10f), Min(top));
                Fit(P(Props, "__LobbyUpgrade_DeskPhone", 4.0f, -7.98f), null, Ctr(d.center.x + 0.12f), Min(d.min.z + 0.12f), Min(top));
                // The claim file and its clipboard travel together, squarely in front of the guest.
                Fit(P(Props, "IncidentReport_Claim4471M", 3.95f, -8.9f), null, Ctr(d.min.x + 0.26f), Ctr(d.center.z - 0.15f), Min(top),
                    P(Props, "__ReportClipboard_Prop", 3.95f, -8.9f));
                Fit(P(Props, "__LobbyUpgrade_Guestbook", 3.85f, -9.38f), null, Ctr(d.min.x + 0.15f), Ctr(d.center.z + 0.38f), Min(top));
                GameObject key = P(Props, "__LobbyUpgrade_MasterKey", 3.8f, -9.0f);
                ScaleToFootprint(key, 0.16f);
                Fit(key, null, Ctr(d.center.x + 0.05f), Ctr(d.max.z - 0.62f), Min(top));
            }
            Fit(P(Props, "ArmChair_01_2k", 4.9f, -8.5f), null, Ctr(5.0f), Ctr(-8.5f), Min(0f));
            // Pair of outdoor bins behind the counter and another by the lift read as clutter in a grand lobby.
            Hide(P(Props, "metal_trash_can_2k", 5.4f, -6.9f));
            Hide(P(Props, "__LobbyUpgrade_TrashCan", -5.4f, -4.45f));

            // Sconces flank the key shelf symmetrically.
            Fit(P(Props, "__LobbyUpgrade_WallLamp_E1", 5.9f, -9.8f), null, Keep, Ctr(-9.8f), Keep);
            Fit(P(Props, "__LobbyUpgrade_WallLamp_E2", 5.9f, -6.5f), null, Keep, Ctr(-7.2f), Keep);
            Fit(P(Props, "__LobbyUpgrade_GothicStatue", 5.0f, -0.7f), null, Max(5.97f), Keep, Min(0f));

            // East guest table squared to the wall with its vase, rose and books, art centred above it.
            Fit(P(Props, "__LobbyUpgrade_EastGuestTable", 4.85f, -12.35f), 0f, Max(5.97f), Ctr(-12.35f), Min(0f),
                P(Props, "__LobbyUpgrade_EastVase", 4.75f, -12.25f),
                P(Props, "__LobbyUpgrade_EastRose", 4.75f, -12.25f),
                P(Props, "__LobbyUpgrade_EastBooks", 5.0f, -12.4f));
            Fit(P(Props, "__LobbyUpgrade_ArtE1", 5.95f, -11.9f), null, Keep, Ctr(-12.35f), Keep);
            // The 1.9 m row of books was longer than the table itself and repeated the shelf behind the desk;
            // the vase and dead rose carry the table on their own.
            Hide(P(Props, "__LobbyUpgrade_EastBooks", 5.0f, -12.4f));

            // Lounge: sofa back to the west wall, coffee table in front, chandelier centred above the group.
            Fit(P(Props, "Sofa_01_2k", -5.0f, -8.5f), null, Min(-5.97f), Ctr(-8.5f), Min(0f));
            GameObject flowers = P(Props, "DriedFlowers_LODGroup", -3.6f, -8.4f);
            Fit(P(Props, "CoffeeTable_01_2k", -3.8f, -8.5f), null, Ctr(-4.35f), Ctr(-8.5f), Min(0f),
                P(Props, "__LobbyUpgrade_Chess", -3.6f, -8.6f),
                P(Props, "__LobbyUpgrade_LoungeCandles", -3.6f, -8.1f),
                flowers);
            // Flowers sat inside the chess board.
            Fit(flowers, null, Keep, Ctr(-8.33f), Keep);
            Fit(P(Props, "__LobbyUpgrade_MainChandelier", -4.1f, -8.5f), null, Ctr(-4.35f), Ctr(-8.5f), Keep);
            // The lounge chair sat alone in the walkway; it closes the conversation group, facing the sofa across the table.
            Fit(P(Props, "mid_century_lounge_chair_2k", -3.35f, -10.2f), LoungeChairYaw, Ctr(-3.2f), Ctr(-8.5f), Min(0f));

            // West wall rhythm: sconce pair around the sofa painting, curtain clear of the art, clock squared in the corner.
            Fit(P(Props, "__LobbyUpgrade_WallLamp_W1", -5.9f, -10.6f), null, Keep, Ctr(-9.65f), Keep);
            Fit(P(Props, "__LobbyUpgrade_WallLamp_W2", -5.9f, -7.6f), null, Keep, Ctr(-7.35f), Keep);
            Fit(P(Props, "VictorianCurtain_LODGroup", -5.9f, -11.6f), null, Keep, Ctr(-11.6f), Min(0f));
            Fit(P(Props, "__LobbyUpgrade_GFClock", -5.4f, -13.3f), 90f, Min(-5.98f), Ctr(-13.35f), Min(0f));

            // Fireplace flush to the entrance wall with the large painting hung above the mantel.
            GameObject hearth = P(Props, "__LobbyUpgrade_Hearth", -3.35f, -13.6f);
            Fit(hearth, null, Ctr(-3.35f), Min(-13.99f), Min(0f));
            float mantelTop = hearth != null ? WB(hearth).max.y : 1.85f;
            Fit(P(Props, "__LobbyUpgrade_ArtW1", -4.0f, -12.5f), 0f, Ctr(-3.35f), Min(-13.99f), Min(mantelTop + 0.15f));
        }

        // ------------------------------------------------------------------ Corridor & stairs

        private static void CorridorAndStairs()
        {
            // The stair balustrades were built at z=0 (corridor entrance) instead of on the stairs (z 62 to 69).
            Fit(P("Staircase_16Steps", "__StairUpgrade_BalustradeW", -1.7f, 3.6f), null, Keep, Min(62.07f), Min(0f));
            Fit(P("Staircase_16Steps", "__StairUpgrade_BalustradeE", 1.7f, 3.6f), null, Keep, Min(62.07f), Min(0f));

            // Art and sconces that were mounted on top of the room doors move beside them.
            Fit(P(Corridor, "__CorridorUpgrade_Art_2", 2.2f, 16.0f), null, Keep, Ctr(15.1f), Keep);
            Fit(P(Corridor, "__CorridorUpgrade_Lamp_4", -2.2f, 28.0f), null, Keep, Ctr(27.1f), Keep);
            Fit(P(Corridor, "__CorridorUpgrade_Art_6", 2.2f, 40.0f), null, Keep, Ctr(39.1f), Keep);
            Fit(P(Corridor, "__CorridorUpgrade_Lamp_8", -2.2f, 52.0f), null, Keep, Ctr(51.1f), Keep);

            // Frames stacked on top of other frames.
            Fit(P(Corridor, "__CorridorUpgrade_Art_3", -2.2f, 23.7f), null, Keep, Ctr(24.4f), Keep);
            Fit(P(Corridor, "__CorridorUpgrade_Art_7", -2.2f, 46.1f), null, Keep, Ctr(45.2f), Keep);
            // A modern branded fuse box poked through into Room 212 and broke the period look.
            Hide(P(Corridor, "__CorridorUpgrade_PowerBox", -2.24f, 31.0f));

            // Alcove furniture pushed out of the walls and the bay pilasters.
            Fit(P(Corridor, "__CorridorUpgrade_Alcove1_Chair", -1.8f, 7.6f), null, Keep, Max(7.82f), Min(0f));
            Fit(P(Corridor, "__CorridorUpgrade_Alcove1_Suitcase", -1.9f, 5.5f), null, Keep, Max(5.80f), Min(0f));
            // Twin street bins in a hotel corridor looked dropped in; the alcove keeps its table, lamp and clock.
            Hide(P(Corridor, "__CorridorUpgrade_Alcove2_Bin", -1.66f, 19.5f));
            Fit(P(Corridor, "__CorridorUpgrade_Alcove2_Table", 1.8f, 22.0f), null, Max(2.23f), Keep, Min(0f),
                P(Corridor, "__CorridorUpgrade_Alcove2_Lamp", 1.8f, 21.75f),
                P(Corridor, "__CorridorUpgrade_Alcove2_Clock", 1.8f, 22.25f));
            Fit(P(Corridor, "__CorridorUpgrade_Alcove5_Ladder", -1.8f, 57.6f), null, Min(-2.23f), Keep, Min(0f));
            GameObject crate = P(Corridor, "__CorridorUpgrade_Alcove5_Crate", -1.9f, 56.2f);
            Fit(crate, LongSideYaw(crate, alongZ: true), Min(-2.23f), Ctr(56.2f), Min(0f),
                P(Corridor, "__CorridorUpgrade_Alcove5_Lantern", -1.9f, 56.2f));

            // The round pedestal table only fits the vase and rose: the candelabra hung half off its edge in mid-air.
            // Stand it on the suitcase beside the table instead.
            GameObject alcoveCase = P(Corridor, "__CorridorUpgrade_Alcove3_Suitcase", -1.9f, 33.1f);
            GameObject alcoveCandle = P(Corridor, "__CorridorUpgrade_Alcove3_Candle", -1.86f, 33.8f);
            if (alcoveCase != null && alcoveCandle != null)
            {
                Bounds sc = WB(alcoveCase);
                Fit(alcoveCandle, 0f, Ctr(sc.center.x), Ctr(sc.center.z - sc.extents.z * 0.35f), Min(sc.max.y));
                SettleOnSurface(alcoveCandle, alcoveCase);
            }

            // The wheelchair was parked inside the alcove chair; leave it abandoned mid-hall instead.
            Fit(P(Props, "wheelchair_01_2k", -1.0f, 36.5f), null, Ctr(-0.55f), Ctr(37.4f), Min(0f));
        }

        // ------------------------------------------------------------------ Rooms

        private static void Room210()
        {
            const string R = "Room_210";
            // Bed: headboard on the back wall, nightstand at the head, painting centred over the bed.
            GameObject bed = P(R, "old_bed_frame_2k", 7.0f, 16.2f);
            // The quilt hangs 9 cm past the frame, so the frame stops short of the wall to keep the quilt out of it.
            Fit(bed, null, Max(8.18f), Ctr(16.6f), Min(0f), P(R, "__R210Upgrade_Bedding", 7.0f, 16.2f));
            float bedMaxZ = bed != null ? WB(bed).max.z : 17.0f;
            Fit(P(R, "ClassicNightstand_01_2k", 7.8f, 17.6f), null, Max(8.27f), Min(bedMaxZ + 0.08f), Min(0f),
                P(R, "vintage_oil_lamp_2k", 7.8f, 17.6f));
            Fit(P(R, "hanging_picture_frame_02_2k", 8.28f, 16.6f), null, Keep, Ctr(16.6f), Keep);

            // Dresser flush to the north wall; radio sat sunk into it and the books overlapped the radio.
            GameObject commode = P(R, "GothicCommode_01_2k", 6.8f, 19.6f);
            Fit(commode, null, Keep, Max(19.98f), Min(0f));
            if (commode != null)
            {
                Bounds c = WB(commode);
                GameObject books = P(R, "book_encyclopedia_set_01_2k", 6.4f, 19.6f);
                Fit(books, LongSideYaw(books, alongZ: true), Min(c.min.x + 0.03f), Ctr(c.center.z), Min(c.max.y));
                Fit(P(R, "__R210Upgrade_Radio", 6.9f, 19.6f), 180f, Max(c.max.x - 0.03f), Ctr(c.center.z), Min(c.max.y));
            }

            // Old TV squared into the corner by the bed foot, screen turned to face into the room (at 180 it showed
            // its vented back to the player), with the candle stood on its real top rather than its bounding box.
            GameObject tv = P(R, "__R210Upgrade_TV", 7.5f, 14.5f);
            Fit(tv, 0f, Ctr(7.55f), Min(14.03f), Min(0f));
            if (tv != null)
            {
                Bounds t = WB(tv);
                GameObject tvCandle = P(R, "__R210Upgrade_Candle", 5.0f, 19.55f);
                Fit(tvCandle, null, Ctr(t.center.x), Ctr(t.center.z), Min(t.max.y));
                SettleOnSurface(tvCandle, tv);
            }

            // The first-aid case was 1.5 m wide and buried in the dresser: scale to a real case and set it by the bed.
            GameObject med = P(R, "__R210Upgrade_MedBox", 5.8f, 19.5f);
            ScaleToFootprint(med, 0.48f);
            Fit(med, null, Ctr(7.9f), Ctr(18.25f), Min(0f));

            Fit(P(R, "__R210Upgrade_Suitcase", 6.15f, 14.45f), 0f, Keep, Min(14.03f), Min(0f));
            Fit(P(R, "__R210Upgrade_Wardrobe", 3.45f, 14.47f), 0f, Min(2.35f), Min(14.02f), Min(0f));
            // Wall lamp was mounted on the inside of the door.
            Fit(P(R, "__R210Upgrade_Lamp", 2.38f, 17.5f), null, Keep, Ctr(18.6f), Keep);
        }

        private static void Room212()
        {
            const string R = "Room_212";
            GameObject bed = P(R, "GothicBed_01_2k", -6.7f, 27.9f);
            Fit(bed, null, Min(-8.27f), Ctr(28.0f), Min(0f));
            if (bed != null)
            {
                Bounds b = WB(bed);
                // Pillows were hanging off the side of the mattress; put them at the headboard.
                Fit(P(R, "__R212Upgrade_Pillows", -6.7f, 27.3f), null, Min(b.min.x + 0.14f), Ctr(b.center.z), Keep);
                Fit(P(R, "__R212Upgrade_Nightstand", -7.8f, 29.0f), null, Min(-8.27f), Min(b.max.z + 0.07f), Min(0f),
                    P(R, "__R212Upgrade_Lantern", -7.8f, 29.0f));
            }
            Fit(P(R, "hanging_picture_frame_03_2k", -8.26f, 28.4f), null, Keep, Ctr(28.0f), Keep);

            // Cabinet was twisted 25 degrees into both walls with the curtain clipping through it.
            Fit(P(R, "__R212Upgrade_Cabinet", -7.6f, 26.45f), 0f, Min(-8.27f), Min(26.02f), Min(0f));
            // Curtain stuck 0.6 m through the south wall; hang it behind the writing table like a window drape.
            Fit(P(R, "__R212Upgrade_Curtain", -8.2f, 28.5f), null, Min(-8.29f), Ctr(31.0f), Min(0f));
            // Tall side table with vase moves beside the door instead of touching the nightstand.
            Fit(P(R, "side_table_tall_01_2k", -5.0f, 30.6f), null, Ctr(-2.75f), Max(31.97f), Min(0f),
                P(R, "antique_ceramic_vase_01_2k", -5.0f, 30.6f));
            // Painting was hung over the door.
            Fit(P(R, "__R212Upgrade_Art", -2.36f, 30.0f), null, Keep, Ctr(31.0f), Keep);
            // Cassette player sat inside the mantel clock.
            Fit(P(R, "__R212Upgrade_Cassette", -6.85f, 30.75f), null, Ctr(-6.42f), Ctr(30.55f), Keep);
        }

        private static void Room214()
        {
            const string R = "Room_214";
            // Back wall run: corner clock, window drape, then the sofa with art centred above.
            GameObject sofa = P(R, "Sofa_01_2k", 7.5f, 41.5f);
            Fit(sofa, null, Max(8.25f), Ctr(41.87f), Min(0f), P(R, "__R214Upgrade_SofaPillows", 7.5f, 41.5f));
            Fit(P(R, "__R214Upgrade_Curtain", 8.18f, 39.6f), null, Max(8.29f), Ctr(40.0f), Min(0f));
            Fit(P(R, "hanging_picture_frame_02_2k", 8.28f, 41.4f), null, Keep, Ctr(41.87f), Keep);

            // Side table becomes the coffee table in front of the sofa; it was buried in the wardrobe.
            float sofaFront = sofa != null ? WB(sofa).min.x : 7.53f;
            Fit(P(R, "small_wooden_table_01_2k", 7.15f, 42.5f), null, Max(sofaFront - 0.28f), Ctr(41.87f), Min(0f),
                P(R, "__R214Upgrade_Chess", 7.15f, 42.5f),
                P(R, "__R214Upgrade_Candle", 7.15f, 42.9f));

            GameObject wardrobe = P(R, "__R214Upgrade_Wardrobe", 7.6f, 43.5f);
            Fit(wardrobe, null, Max(8.27f), Max(43.98f), Min(0f));
            if (wardrobe != null)
            {
                // The cat watches from the top of the wardrobe instead of crowding the table.
                Bounds w = WB(wardrobe);
                Fit(P(R, "__R214Upgrade_CatStatue", 7.15f, 42.9f), null, Ctr(w.center.x), Ctr(w.center.z), Min(w.max.y));
            }

            GameObject tv = P(R, "__R214Upgrade_TV", 3.4f, 38.6f);
            Fit(tv, 0f, Ctr(3.4f), Min(38.03f), Min(0f));
            if (tv != null)
            {
                Bounds t = WB(tv);
                Fit(P(R, "binder_notebook_2k", 7.2f, 42.7f), null, Ctr(t.center.x), Ctr(t.center.z), Min(t.max.y));
            }

            // Suitcase was inside the grandfather clock.
            Fit(P(R, "__R214Upgrade_Suitcase", 7.0f, 38.5f), 0f, Ctr(6.3f), Min(38.03f), Min(0f));
        }

        private static void Room216()
        {
            const string R = "Room_216";
            // Desk against the back wall with the chair in front of it, everything on top moves with it.
            GameObject desk = P(R, "metal_office_desk_2k", -7.5f, 54.5f);
            Fit(desk, null, Min(-8.26f), Keep, Min(0f),
                P(R, "Key9", -7.0f, 54.35f),
                P(R, "binder_notebook_2k", -7.0f, 54.75f),
                P(R, "vintage_stapler_2k", -7.3f, 54.1f),
                P(R, "__R216Upgrade_Clock", -7.4f, 54.55f),
                P(R, "__R216Upgrade_Flashlight", -7.1f, 54.3f),
                P(R, "__R216Upgrade_Battery", -6.9f, 54.55f));
            float deskFront = desk != null ? WB(desk).max.x : -7.34f;
            Fit(P(R, "painted_wooden_chair_02_2k", -6.4f, 54.5f), null, Ctr(deskFront + 0.30f), Keep, Min(0f));

            GameObject shelf = P(R, "drawer_cabinet_2k", -7.95f, 52.8f);
            GameObject doll = P(R, "__R216Upgrade_Doll", -7.9f, 52.8f);
            Fit(shelf, null, Min(-8.27f), Keep, Min(0f), doll);
            // The shelf's corner posts rise above its top board, so bounds put the doll 13 cm in the air.
            SettleOnSurface(doll, shelf);
            Fit(P(R, "__R216Upgrade_Cabinet", -7.65f, 50.45f), null, Min(-8.27f), Min(50.03f), Min(0f));

            // Crate was pushed into the white cabinet; move it along the south wall with the gas mask on top.
            GameObject crate = P(R, "wooden_crate_01_2k", -5.5f, 50.8f);
            Fit(crate, 0f, Ctr(-4.7f), Min(50.03f), Min(0f), P(R, "__R216Upgrade_GasMask", -5.5f, 50.8f));
            Fit(P(R, "__R216Upgrade_Crate", -2.95f, 50.55f), null, Max(-2.33f), Min(50.03f), Min(0f),
                P(R, "__R216Upgrade_Lantern", -3.0f, 50.55f));

            // The floodlight mesh is a sprawling multi-light pack preview that ran through the wall into the corridor.
            Hide(P(R, "__R216Upgrade_FloodLight", -3.0f, 55.35f));
            // Painting was hung over the door (door spans z 52.3 to 53.7); give it the clear wall beyond.
            Fit(P(R, "__R216Upgrade_Art", -2.36f, 53.0f), null, Keep, Ctr(54.9f), Keep);
            Hide(P(R, "__R216Upgrade_PowerBox", -5.65f, 50.07f));
        }

        private static void Attic()
        {
            const string A = "Attic_ClimaxRoom";
            Hide(P(A, "__AtticUpgrade_FloodLight", -3.35f, 72.35f));

            // The finale lantern hung off the table edge; pull it on with its interaction point and light.
            GameObject table = P(Props, "WoodenTable_02_2k", 0f, 76.7f);
            if (table != null)
            {
                float edge = WB(table).max.x - 0.03f;
                Fit(P(Props, "Lantern_01_2k", 0.32f, 76.65f), null, Max(edge), Keep, Keep,
                    P(A, "Finale_LanternInteract", 0.32f, 76.65f),
                    P(A, "Finale_LanternLight", 0.32f, 76.65f));
            }

            // East wall run: cabinet, then both ladders leaning on the wall instead of inside the cabinet and the work table.
            Fit(P(Props, "vintage_cabinet_01_2k", 4.65f, 73.4f), null, Max(5.46f), Ctr(73.4f), Min(3.6f));
            Fit(P(A, "__AtticUpgrade_Ladder02", 4.65f, 73.55f), null, Max(5.46f), Ctr(75.35f), Min(3.6f));
            Fit(P(Props, "wooden_ladder_2k", 4.6f, 77.6f), null, Max(5.46f), Min(76.15f), Min(3.6f));

            // Two crates were occupying the same spot; set the second one beside the first.
            Fit(P(A, "__AtticUpgrade_Crate2", -3.0f, 80.05f), null, Min(-3.34f), Keep, Min(3.6f));
        }

        // ------------------------------------------------------------------ Audit

        private struct Zone
        {
            public string Name; public float MinX, MaxX, MinZ, MaxZ, Floor;
            public Zone(string n, float x0, float x1, float z0, float z1, float f) { Name = n; MinX = x0; MaxX = x1; MinZ = z0; MaxZ = z1; Floor = f; }
            public bool Contains(Vector3 p) => p.x > MinX && p.x < MaxX && p.z > MinZ && p.z < MaxZ;
        }

        private static readonly Zone[] Zones =
        {
            new Zone("Lobby", -6f, 6f, -14f, 1.94f, 0f),
            new Zone("Corridor", -2.25f, 2.25f, 2.06f, 61.9f, 0f),
            new Zone("Room_210", 2.3f, 8.3f, 14f, 20f, 0f),
            new Zone("Room_212", -8.3f, -2.3f, 26f, 32f, 0f),
            new Zone("Room_214", 2.3f, 8.3f, 38f, 44f, 0f),
            new Zone("Room_216", -8.3f, -2.3f, 50f, 56f, 0f),
            new Zone("Attic", -5.48f, 5.48f, 69.22f, 81.18f, 3.6f),
        };

        private static readonly string[] StructuralTokens =
        {
            "Wall_", "Floor", "Ceiling", "Door_", "Plaque_", "_Rug", "Rug", "Stain", "BayRib", "PipeW", "Portal",
            "Fan", "Chandelier", "Truss", "RoofSlope", "Finale_", "Attic Door", "AtticDoor", "AtticBarrier", "Lamp_",
            "Sconce", "sconce", "Switch", "FireAlarm", "Mat", "Curtain", "Cork", "Plaque", "CenterLamp", "Chains",
            "Duct", "LightCord", "pull_chain", "Canvas", "Art", "picture_frame", "Mirror", "mirror", "Clock_E", "WallClock",
            "wall_clock", "Old_Telephone", "PowerBox", "UtilBox", "Balustrade", "Drips", "Inspect"
        };

        /// <summary>Lists floor props that still clip into a wall, overlap another floor prop, or float.</summary>
        public static string Audit()
        {
            var items = new List<(GameObject go, Bounds b, Zone z)>();
            foreach (Transform root in CandidateRoots())
            {
                foreach (Transform t in root)
                {
                    if (!t.gameObject.activeInHierarchy || StructuralTokens.Any(s => t.name.Contains(s))) continue;
                    if (!TryBounds(t.gameObject, out Bounds b) || b.size.y < 0.02f) continue;
                    foreach (Zone z in Zones)
                    {
                        if (z.Contains(b.center)) { items.Add((t.gameObject, b, z)); break; }
                    }
                }
            }

            var sb = new StringBuilder();
            int issues = 0;
            const float tol = 0.04f;
            foreach (var it in items)
            {
                Bounds b = it.b; Zone z = it.z;
                if (b.min.x < z.MinX - tol || b.max.x > z.MaxX + tol || b.min.z < z.MinZ - tol || b.max.z > z.MaxZ + tol)
                {
                    sb.AppendLine($"WALL   {z.Name}: {it.go.name} pokes through a wall ({b.min.x:F2}..{b.max.x:F2}, {b.min.z:F2}..{b.max.z:F2})");
                    issues++;
                }

                bool onFloor = b.min.y <= z.Floor + 0.03f;
                if (!onFloor && b.min.y < z.Floor + 1.6f)
                {
                    // Supported when something below it reaches up to its base under its centre
                    // (a tabletop, a mattress, a shelf it sits inside).
                    bool supported = items.Any(o => o.go != it.go && o.z.Name == z.Name
                        && o.b.min.x - 0.02f <= b.center.x && o.b.max.x + 0.02f >= b.center.x
                        && o.b.min.z - 0.02f <= b.center.z && o.b.max.z + 0.02f >= b.center.z
                        && o.b.min.y < b.min.y - 0.02f && o.b.max.y >= b.min.y - 0.08f);
                    if (!supported)
                    {
                        sb.AppendLine($"FLOAT  {z.Name}: {it.go.name} bottom at y={b.min.y:F2} with nothing under it");
                        issues++;
                    }
                }
            }

            for (int i = 0; i < items.Count; i++)
            {
                for (int j = i + 1; j < items.Count; j++)
                {
                    if (items[i].z.Name != items[j].z.Name) continue;
                    Bounds a = items[i].b, c = items[j].b;
                    // Only furniture standing on the floor can clash; things resting on furniture are expected inside its box.
                    float floor = items[i].z.Floor + 0.05f;
                    if (a.min.y > floor || c.min.y > floor) continue;
                    float dx = Mathf.Min(a.max.x, c.max.x) - Mathf.Max(a.min.x, c.min.x);
                    float dy = Mathf.Min(a.max.y, c.max.y) - Mathf.Max(a.min.y, c.min.y);
                    float dz = Mathf.Min(a.max.z, c.max.z) - Mathf.Max(a.min.z, c.min.z);
                    if (dx > 0.08f && dy > 0.10f && dz > 0.08f)
                    {
                        sb.AppendLine($"CLASH  {items[i].z.Name}: {items[i].go.name} overlaps {items[j].go.name} ({dx:F2} x {dz:F2} m)");
                        issues++;
                    }
                }
            }

            sb.Insert(0, $"{issues} issue(s) across {items.Count} floor props.\n");
            return sb.ToString();
        }

        private static IEnumerable<Transform> CandidateRoots()
        {
            foreach (string n in new[] { Props, Corridor, "Room_210", "Room_212", "Room_214", "Room_216", "Attic_ClimaxRoom", "Staircase_16Steps" })
            {
                GameObject g = GameObject.Find(n);
                if (g != null) yield return g.transform;
            }
        }

        // ------------------------------------------------------------------ Placement helpers

        private enum Mode { Keep, Min, Max, Center }

        private struct Edge
        {
            public Mode Mode; public float Value;
            public Edge(Mode m, float v) { Mode = m; Value = v; }
        }

        private static readonly Edge Keep = new Edge(Mode.Keep, 0f);
        private static Edge Min(float v) => new Edge(Mode.Min, v);
        private static Edge Max(float v) => new Edge(Mode.Max, v);
        private static Edge Ctr(float v) => new Edge(Mode.Center, v);

        /// <summary>
        /// Rotates <paramref name="go"/> to an absolute heading about its own bounds centre, then moves it so the
        /// chosen bounds edges land on the targets. Riders (things standing on it) get the same rotation and move.
        /// </summary>
        private static void Fit(GameObject go, float? yaw, Edge x, Edge z, Edge y, params GameObject[] riders)
        {
            if (go == null) return;
            Vector3 before = go.transform.position;

            if (yaw.HasValue)
            {
                float delta = Mathf.DeltaAngle(Heading(go.transform), yaw.Value);
                if (Mathf.Abs(delta) > 0.05f)
                {
                    Vector3 pivot = WB(go).center;
                    Rotate(go, pivot, delta);
                    foreach (GameObject r in riders) if (r != null) Rotate(r, pivot, delta);
                }
            }

            Bounds b = WB(go);
            Vector3 move = new Vector3(Solve(x, b.min.x, b.max.x, b.center.x), Solve(y, b.min.y, b.max.y, b.center.y), Solve(z, b.min.z, b.max.z, b.center.z));
            if (move.sqrMagnitude > 1e-6f)
            {
                Undo.RecordObject(go.transform, "Hotel Set Dressing");
                go.transform.position += move;
                foreach (GameObject r in riders)
                {
                    if (r == null) continue;
                    Undo.RecordObject(r.transform, "Hotel Set Dressing");
                    r.transform.position += move;
                }
            }

            if ((go.transform.position - before).sqrMagnitude > 1e-6f || yaw.HasValue)
            {
                _log?.AppendLine($"{go.transform.parent?.name}/{go.name}: {before} -> {go.transform.position}");
            }
        }

        private static float Solve(Edge e, float min, float max, float center)
        {
            switch (e.Mode)
            {
                case Mode.Min: return e.Value - min;
                case Mode.Max: return e.Value - max;
                case Mode.Center: return e.Value - center;
                default: return 0f;
            }
        }

        private static void Rotate(GameObject go, Vector3 pivot, float deltaYaw)
        {
            Undo.RecordObject(go.transform, "Hotel Set Dressing");
            go.transform.RotateAround(pivot, Vector3.up, deltaYaw);
        }

        /// <summary>Heading about world up, read from the local X axis so Blender's -90 X tilt does not confuse it.</summary>
        private static float Heading(Transform t)
        {
            Vector3 r = t.rotation * Vector3.right;
            return Mathf.Atan2(-r.z, r.x) * Mathf.Rad2Deg;
        }

        /// <summary>Picks the square heading closest to the current one that lays the long side along Z (or X).</summary>
        private static float? LongSideYaw(GameObject go, bool alongZ)
        {
            if (go == null) return null;
            float current = Heading(go.transform);
            float snapped = Mathf.Round(current / 90f) * 90f;
            Bounds b = WB(go);
            // Bounds are measured at the current heading; measure the square heading by rotating a probe copy of the extents.
            float delta = Mathf.DeltaAngle(current, snapped);
            Quaternion q = Quaternion.AngleAxis(delta, Vector3.up);
            Vector3 e = b.extents;
            float ex = Mathf.Abs((q * new Vector3(e.x, 0, 0)).x) + Mathf.Abs((q * new Vector3(0, 0, e.z)).x);
            float ez = Mathf.Abs((q * new Vector3(e.x, 0, 0)).z) + Mathf.Abs((q * new Vector3(0, 0, e.z)).z);
            bool longIsZ = ez >= ex;
            return longIsZ == alongZ ? snapped : snapped + 90f;
        }

        /// <summary>Moves an item the least distance so its footprint sits inside the support's top, resting on it.</summary>
        private static void KeepOnTop(GameObject item, GameObject support, float margin)
        {
            if (item == null || support == null) return;
            Bounds s = WB(support);
            Bounds b = WB(item);
            float dx = Mathf.Max(0f, (s.min.x + margin) - b.min.x) - Mathf.Max(0f, b.max.x - (s.max.x - margin));
            float dz = Mathf.Max(0f, (s.min.z + margin) - b.min.z) - Mathf.Max(0f, b.max.z - (s.max.z - margin));
            Fit(item, null, Ctr(b.center.x + dx), Ctr(b.center.z + dz), Min(s.max.y));
        }

        /// <summary>
        /// Drops an item straight down onto the real top surface of its support. Bounds-based placement puts an
        /// item on the support's bounding box, which floats it above anything whose bounds are taller than its top
        /// surface (shelf posts above the top board, a CRT's raised back housing). Raycasts against temporary mesh
        /// colliders on the support's own meshes find the board the item should rest on.
        /// </summary>
        private static void SettleOnSurface(GameObject item, GameObject support)
        {
            if (item == null || support == null) return;
            var temp = new List<MeshCollider>();
            try
            {
                foreach (MeshFilter mf in support.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.sharedMesh == null) continue;
                    MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    temp.Add(mc);
                }
                Physics.SyncTransforms();

                Bounds b = WB(item);
                var heights = new List<float>();
                for (int ix = -1; ix <= 1; ix++)
                {
                    for (int iz = -1; iz <= 1; iz++)
                    {
                        Vector3 origin = new Vector3(b.center.x + ix * b.extents.x * 0.35f, b.min.y + 0.3f, b.center.z + iz * b.extents.z * 0.35f);
                        float best = float.NegativeInfinity;
                        foreach (MeshCollider mc in temp)
                        {
                            if (mc.Raycast(new Ray(origin, Vector3.down), out RaycastHit hit, 3f) && hit.point.y > best) best = hit.point.y;
                        }
                        if (!float.IsNegativeInfinity(best)) heights.Add(best);
                    }
                }
                if (heights.Count == 0) return;

                // Median, so one sample landing on a post or a rail does not lift the whole item.
                heights.Sort();
                float surface = heights[heights.Count / 2];
                float drop = b.min.y - surface;
                if (Mathf.Abs(drop) < 0.002f) return;
                Undo.RecordObject(item.transform, "Hotel Set Dressing");
                item.transform.position += Vector3.down * drop;
                _log?.AppendLine($"{item.name}: settled {drop:F3} m onto {support.name}");
            }
            finally
            {
                foreach (MeshCollider mc in temp) if (mc != null) Object.DestroyImmediate(mc);
                Physics.SyncTransforms();
            }
        }

        private static void ScaleToFootprint(GameObject go, float maxHorizontal)
        {
            if (go == null) return;
            Bounds b = WB(go);
            float size = Mathf.Max(b.size.x, b.size.z);
            if (size <= maxHorizontal + 0.01f) return;
            Undo.RecordObject(go.transform, "Hotel Set Dressing");
            go.transform.localScale *= maxHorizontal / size;
            _log?.AppendLine($"{go.name}: scaled footprint {size:F2} m -> {maxHorizontal:F2} m");
        }

        // ------------------------------------------------------------------ Materials

        private const float LoungeChairYaw = 270f;
        private const string GeneratedMaterials = "Assets/_Project/Art/Materials/Generated";
        private const string MirrorTextures = "Assets/_Project/Art/DownloadedAssets/03_Furniture/Decorations/ornate_mirror_01/textures";

        /// <summary>
        /// The Poly Haven frames ship a glass pane that became an opaque grey card after the URP conversion,
        /// hiding the painting behind it, and the ornate mirrors lost their metal/gloss maps and read as beige board.
        /// </summary>
        private static void Materials()
        {
            Material glass = PictureGlass();
            Material mirror = OrnateMirror();
            int panes = 0, mirrors = 0;
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null) continue;
                    if (glass != null && m != glass && m.name.EndsWith("_glass") && m.name.Contains("picture_frame"))
                    {
                        mats[i] = glass; changed = true; panes++;
                    }
                    else if (mirror != null && m != mirror && m.name == "ornate_mirror_01")
                    {
                        mats[i] = mirror; changed = true; mirrors++;
                    }
                }
                if (!changed) continue;
                Undo.RecordObject(r, "Hotel Set Dressing");
                r.sharedMaterials = mats;
            }
            if (panes + mirrors > 0) _log?.AppendLine($"materials: {panes} picture panes made clear, {mirrors} mirrors given real silvering");

            // Without a local probe a silvered mirror reflects the outdoor sky; bake the room around each one instead.
            MirrorProbe("__SetDressing_MirrorProbe_Corridor", new Vector3(0f, 1.7f, 36.5f), new Vector3(4.5f, 3.6f, 9f));
            MirrorProbe("__SetDressing_MirrorProbe_Room214", new Vector3(5.3f, 1.7f, 41.0f), new Vector3(6f, 3.6f, 6f));
        }

        private static void MirrorProbe(string name, Vector3 centre, Vector3 size)
        {
            GameObject go = GameObject.Find(name);
            if (go == null)
            {
                go = new GameObject(name);
                Undo.RegisterCreatedObjectUndo(go, "Hotel Set Dressing");
                _log?.AppendLine($"{name}: created");
            }
            go.transform.position = centre;
            // Not "??": a missing component comes back as Unity's fake null in the editor.
            ReflectionProbe probe = go.GetComponent<ReflectionProbe>();
            if (probe == null) probe = go.AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Baked;
            probe.size = size;
            probe.boxProjection = true;
            probe.resolution = 256;
            probe.importance = 2;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ReflectionProbeStatic);
        }

        private static Material PictureGlass()
        {
            string path = GeneratedMaterials + "/MAT_PictureGlass.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) return null;
            EnsureFolder(GeneratedMaterials);
            m = new Material(lit) { name = "MAT_PictureGlass" };
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Smoothness", 0.92f);
            m.SetFloat("_Metallic", 0f);
            m.SetColor("_BaseColor", new Color(0.85f, 0.88f, 0.85f, 0.07f));
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static Material OrnateMirror()
        {
            string path = GeneratedMaterials + "/MAT_OrnateMirror.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Texture2D diff = AssetDatabase.LoadAssetAtPath<Texture2D>(MirrorTextures + "/ornate_mirror_01_diff_2k.jpg");
            Texture2D metal = AssetDatabase.LoadAssetAtPath<Texture2D>(MirrorTextures + "/ornate_mirror_01_metallic_2k.exr");
            if (lit == null || diff == null) return null;
            EnsureFolder(GeneratedMaterials);
            m = new Material(lit) { name = "MAT_OrnateMirror" };
            m.SetTexture("_BaseMap", diff);
            m.SetColor("_BaseColor", Color.white);
            if (metal != null)
            {
                // URP reads metal from R and gloss from A; the EXR has a solid alpha, so gloss comes from the slider.
                m.SetTexture("_MetallicGlossMap", metal);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            else
            {
                m.SetFloat("_Metallic", 0.9f);
            }
            // The pack's normal map is imported as a colour texture, so it is left off rather than shading wrongly.
            m.SetFloat("_Smoothness", 0.88f);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        // ------------------------------------------------------------------ Epilogue

        /// <summary>
        /// The apartment hallway was built with an end wall only at the far end: turning round at the spawn showed
        /// the sky through the open start. Close it with the same wall and a stairwell door, mirrored from the far end.
        /// </summary>
        private static void EpilogueHallway()
        {
            GameObject root = EditorSceneManager.GetActiveScene().GetRootGameObjects()
                .FirstOrDefault(g => g.name == "Epilogue_ApartmentHallway");
            if (root == null) return;

            Transform endWall = root.transform.Find("EpilogueWall_End");
            if (endWall != null && root.transform.Find("EpilogueWall_Start") == null)
            {
                GameObject start = Object.Instantiate(endWall.gameObject, root.transform);
                start.name = "EpilogueWall_Start";
                start.transform.localPosition = new Vector3(endWall.localPosition.x, endWall.localPosition.y, -1f);
                start.transform.localRotation = endWall.localRotation;
                Undo.RegisterCreatedObjectUndo(start, "Hotel Set Dressing");
                _log?.AppendLine("Epilogue: closed the open start of the hallway with a wall.");
            }

            Transform endDoor = root.transform.Find("__EpUpgrade_Pivot_EpilogueEndDoor");
            if (endDoor != null && root.transform.Find("__EpUpgrade_Pivot_EpilogueStairDoor") == null)
            {
                // Mirror of the end door about the hallway's middle (z 7): the stair door the player came up through.
                GameObject stairDoor = Object.Instantiate(endDoor.gameObject, root.transform);
                stairDoor.name = "__EpUpgrade_Pivot_EpilogueStairDoor";
                stairDoor.transform.localPosition = new Vector3(endDoor.localPosition.x, endDoor.localPosition.y, 14f - endDoor.localPosition.z);
                stairDoor.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * endDoor.localRotation;
                Undo.RegisterCreatedObjectUndo(stairDoor, "Hotel Set Dressing");
                _log?.AppendLine("Epilogue: added the stairwell door at the start of the hallway.");
            }
        }

        private static void Hide(GameObject go)
        {
            if (go == null || !go.activeSelf) return;
            Undo.RecordObject(go, "Hotel Set Dressing");
            go.SetActive(false);
            _log?.AppendLine($"{go.name}: hidden");
        }

        /// <summary>Finds a named prop under a root; duplicates are told apart by the nearest bounds centre to the hint.</summary>
        private static GameObject P(string rootName, string name, float hintX, float hintZ)
        {
            GameObject root = GameObject.Find(rootName);
            if (root == null)
            {
                _log?.AppendLine($"MISSING root {rootName}");
                return null;
            }

            GameObject best = null;
            float bestDist = float.MaxValue;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != name || t == root.transform) continue;
                Vector3 c = TryBounds(t.gameObject, out Bounds b) ? b.center : t.position;
                float d = new Vector2(c.x - hintX, c.z - hintZ).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = t.gameObject; }
            }

            if (best == null) _log?.AppendLine($"MISSING {rootName}/{name}");
            return best;
        }

        private static Bounds WB(GameObject go)
        {
            return TryBounds(go, out Bounds b) ? b : new Bounds(go.transform.position, Vector3.zero);
        }

        private static bool TryBounds(GameObject go, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                // LOD groups: measure LOD0 only.
                if (r.name.Contains("_LOD") && !r.name.Contains("_LOD0")) continue;
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            return any;
        }
    }
}
