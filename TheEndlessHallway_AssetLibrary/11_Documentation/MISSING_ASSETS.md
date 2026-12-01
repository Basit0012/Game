# The Endless Hallway - Missing Assets & Manual Action Required

## 1. Mixamo Character Animations (Manual Login Required)
- **Reason:** `https://www.mixamo.com/` requires Adobe ID authentication (Google sign-in prompt opened on Chrome Tab 16).
- **Action Required:** Sign into Mixamo, upload `05_Characters/Observer/Indian_Man_In_Suit/source/Male Standing Pose.fbx` (already Mixamo-rigged), and download FBX (Without Skin, 30 fps) for:
  1. `Idle` (neutral standing / subtle breathing)
  2. `Slow Turn` (90/180 degree turn)
  3. `Head Tilt` (subtle neck/head tilt or idle look)
  4. `Slow Walking` (stiff formal walk)
  5. `Stalking` (creeping forward walk)
  6. `Lunge` / `Chase Run` (sprint/attack lunge)
- Save downloaded animation FBXs to `TheEndlessHallway_AssetLibrary/06_Animations/Observer_Mixamo/` and copy to `Assets/_Project/Art/DownloadedAssets/06_Animations/Observer_Mixamo/`.

## 2. Elevator Pack Commercial License Confirmation
- **Asset:** `Modular Elevator and Lobby 3D Props: 50 Models for Buildings and Games` by `spajx123c` (`https://spajx123c.itch.io/modular-elevator-and-lobby-3d-props-50-models-for-buildings-and-games`).
- **Action Required:** Leave a comment or message `spajx123c` on itch.io confirming commercial game usage & modification rights apply to this specific pack (and note AI-assisted origin in Steam Content Survey), OR replace elevator pieces with Poly Haven/Sketchfab CC0/CC-BY models before commercial release.

## 3. GLB-Only Models (glTFast Package Needed)
- The Unity project's `Packages/manifest.json` does not currently include `com.unity.cloud.gltfast`.
- The 8 GLB files (`detailed_door.glb`, `old_fireplace.glb`, `ornate_brass_key.glb`, `medieval_open_book_1.glb`, `old_curtains.glb`, `dead_rose.glb`, `ceiling_fluorescent_light.glb`, `reception_desk.glb`) are stored in `TheEndlessHallway_AssetLibrary/`.
- **Action Required:** Install `com.unity.cloud.gltfast` via Unity Package Manager (by name) if you wish to import those `.glb` files directly; note that FBX alternatives are already integrated for Door, Key, Book, Curtain, Dried Flowers, Fluorescent Light, and Desk, while `Old_Fireplace` is currently GLB-only (Poly Haven's `scandinavian_masonry_heater` FBX is already integrated as a stove/heater alternative).

## 4. Audio Gaps & Story-Specific Voice Lines
- **Covered by CC0 Downloads:** Hotel hum/electrical buzz (`Kenney_SciFi_Sounds`, `Ambient_Horror`, `OGA_Ghostly_Humming`), footsteps (`Kenney_RPG_Audio`, `OGA_Wood_Stone_Steps`, `Footsteps_Leather_Cloth`), heartbeat (`Heartbeat_Sounds`), page turning (`Book_Page_Flips`), fireplace (`Fireplace_Sound_Loop`), wind (`OGA_Wind`), breathing (`Ghost_Breath`, `Horror_Breathing`), elevator door & ding (`OGA_Old_Elevator_Door`, `OGA_Elevator_Ding`).
- **Still Needed / Recommended Manual Freesound CC0 Downloads (requires free Freesound login):**
  - Specific 60Hz fluorescent ballast buzz loop.
  - Distant building structural groans (deep low-frequency metal/wood creak).
  - Carpet footsteps (soft muffled steps) & reversed whisper layers (can also be created in Audacity by reversing `OGA_Vocal_Samples` / `Ghost_Breath`).
  - Burning paper crackle (can layer `Fireplace_Sound_Loop` + `Book_Page_Flips`).
  - Story voice line: spoken whisper `"Dan"` for the Attic reveal.

## 5. Custom Story Art to Finalize Later
- Placeholder PNG textures are already generated and integrated for: `Woman_With_Lamp_Placeholder.png`, `Daniel_Reyes_Portrait_Placeholder.png`, `Incident_Report_Claim_4471M.png`, `Incident_Report_Second_Subject_IHale.png`, `Brass_Plate_Loop_1..8.png`, and `Plaque_210/212/214/216/241/4B/4C.png`.
- Replace the two painting placeholders with final painted portraits before release, and blank/smooth the Observer's face geometry/texture in Blender/Unity except for the Attic reveal.
