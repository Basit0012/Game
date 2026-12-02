# Asset-Driven Horror World Upgrade Report

**Project:** The Endless Hallway (`D:\Unity-Game\Game-CA\My project`)
**Engine / Pipeline:** Unity `6000.3.10f1` (URP)
**Scene:** `Assets/_Project/Scenes/Hotel_MarrowPoint.unity`

## 1. Summary

Upgraded `Hotel_MarrowPoint.unity` from sparse rooms and primitive placeholder geometry into a dense, atmospheric, asset-driven psychological horror environment while preserving all gameplay scripts, colliders, interactions, anomaly systems, cinematics, and finale bindings.

Key improvements delivered:
- Fixed broken default shaders on `Old_Telephone` and dark crushed Poly Haven furniture materials, mapped URP Lit PBR textures across custom Blender assets, imported library props, and downloaded Poly Haven packs, and applied compressed textures with `streamingMipmaps`.
- Brought previously unused `Assets/_Project/Art/DownloadedAssets` models (`industrial_wall_lamp_2k.fbx`, `industrial_wall_sconce_2k.fbx`, `wooden_ladder_02_2k.fbx`, `painted_wooden_table_2k.fbx`, `flood_lights_2k.fbx`) and assets from `D:\Unity-Game\Game-CA\TheEndlessHallway_AssetLibrary` into `Hotel_MarrowPoint.unity`.
- Created and integrated custom stylized horror Blender 5.0.1 hero models (`MarrowPoint_SovietElevator`, `MarrowPoint_DoorsAndPlaques`, `MarrowPoint_StylizedHorrorProps`, `MarrowPoint_CorridorArchitecture`) alongside decimated 3-tier LOD models (`DriedFlowers_LODs.fbx`, `VictorianCurtain_LODs.fbx`, and `FloodLights_LODs.fbx`).
- Downloaded 22 verified CC0 Poly Haven asset packs into `D:\Unity-Game\Game-CA\My project\Download` and documented them in `D:\Unity-Game\Game-CA\My project\Download\Documentation\ThirdParty_Download_Ledger.md`.
- Dressed every major zone without overlapping furniture or blocked doorways: Elevator portal and interior hardware, deduplicated Reception & Lobby Fireplace Lounge, all 10 Corridor segments and 5 themed alcoves, Staircase landings, Rooms 210-216, Attic climax room, and `Epilogue_ApartmentHallway`.
- Configured `Hotel_LightProbeGroup`, `Mixed` room and corridor lighting (`2` baked lightmaps via Progressive GPU Lightmapper), `322` `LODGroup` components, `UmbraBytes=0`, and clean vertex-attribute static batching (`MissingAttrMeshes=0`).

## 2. Custom Blender 5.0.1 Hero Assets, Library Imports & LODs

### Stylized Horror Hero Assets (`Assets/_Project/Art/StylizedHorror`)
Saved `.blend` source files in `D:\Unity-Game\Game-CA\Blender` and exported `.fbx` models into `Assets/_Project/Art/StylizedHorror`:
- `MarrowPoint_SovietElevator.blend` -> `MarrowPoint_SovietElevator.fbx`: fluted oak pilasters, cornice header, scrolled frame, interior cabin trim, and scissor-trellis accordion gates on `GateDoor_Left` and `GateDoor_Right` preserving `InteractableElevator` sliding behavior and colliders.
- `MarrowPoint_DoorsAndPlaques.blend` -> `MarrowPoint_DoorsAndPlaques.fbx`: `HotelDoorFrame_Asset`, `HotelDoorLeaf_Asset`, `AtticDoorLeaf_Asset`, and riveted brass `WallPlaqueFrame_Asset` bezels across Rooms 210-216, Decision Plaques, `Finale_LeaveHimPlaque`, and `EpiloguePlaque_4B`.
- `MarrowPoint_StylizedHorrorProps.blend` -> `MarrowPoint_StylizedHorrorProps.fbx`: `Asset_BedBedding`, `Asset_RotaryTelephone`, `Asset_HauntedWardrobe`, `Asset_BrokenMirror`, `Asset_PorcelainDoll`, `Asset_FringedRug`, `Asset_WallSwitch`, `Asset_BrassFlashlight`, and `Asset_HangingChains`.
- `MarrowPoint_CorridorArchitecture.blend` -> `MarrowPoint_CorridorArchitecture.fbx`: `Asset_CorridorBayRib`, `Asset_LobbyCorridorPortal`, `Asset_AtticRoofTruss`, and `Asset_StairBalustrade`.
- `DecimatedLODs/`: `DriedFlowers_LODs.fbx`, `VictorianCurtain_LODs.fbx`, and `FloodLights_LODs.fbx` (3-tier `LODGroup` swaps eliminating high-poly bottlenecks).

### Imported & Decimated Asset Library Props (`Assets/_Project/Art/DownloadedAssets/10_ImportedLibrary`)
Converted `.glb` assets to `.fbx` and decimated heavy meshes in Blender 5.0.1 / 4.4.3, then wired URP Lit PBR materials in `HorrorAssetMaterializer.MaterializeImportedLibraryModels()`:
- **Old Fireplace:** `Old_Fireplace/Old_Fireplace.fbx` (`42,537` -> `9,500` polys, aged soot tint in Lobby corner).
- **Chess Set:** `Chess/Chess.fbx` (`2,240,454` -> `29,852` polys across Lobby coffee table, Corridor alcove console, Room 214, and Attic WorkTable).
- **Dead Rose & Brass Key & Grimoire:** `Dead_Rose/Dead_Rose.fbx` (`100,000` -> `8,499` polys), `Ornate_Brass_Key/Ornate_Brass_Key.fbx`, and `Medieval_Open_Book/Medieval_Open_Book.fbx`.
- **Flashlight & Battery:** `Flashlight/flashlight.fbx` (with `flashlight.png`) and `Flashlight/Battery_Flashlight.fbx` on Attic WorkTable and Room 216 desk.
- **Soviet Elevator Hardware:** `002_brass_call_button_plate.fbx` (`50,000` -> `4,000` polys), `004_vintage_brass_floor_indicator.fbx` (`50,000` -> `4,500` polys), `005_emergency_telephone_box.fbx` (`50,010` -> `4,500` polys), and `021_curved_brass_handrail.fbx`.

## 3. Existing Asset Reuse & Downloaded CC0 Packs

### Activated Existing & Unused Project Assets
- Activated `0x` assets across Lobby, Corridor, Rooms, Attic, and Epilogue: `industrial_wall_lamp_2k.fbx` (`15x`), `industrial_wall_sconce_2k.fbx` (`10x`), `wooden_ladder_02_2k.fbx` (`2x`), `painted_wooden_table_2k.fbx` (`3x`), and `FloodLights_LODs.fbx` (`meshRefs=6`).
- Retained and fixed `Weathered_Fluorescent_Light/source/fluroscentlight2.fbx` (`10x`), `Chandelier_02_2k.fbx`, `vintage_telephone_wall_clock_2k.fbx`, `GothicCabinet_01_2k.fbx`, `painted_wooden_nightstand_2k.fbx`, `standing_picture_frame_02_2k.fbx`, `clipboard_2k.fbx`, `binder_notebook_2k.fbx`, and `Old_Telephone` (`FixOldTelephoneRenderers`).

### Downloaded CC0 Packs (`D:\Unity-Game\Game-CA\My project\Download`)
22 Poly Haven CC0 1.0 asset packs organized across `Furniture`, `Environment`, and `HorrorProps`, plus `Kenney_Particle_Pack` sprites used for fireplace flames/embers/smoke and corridor electrical sparks:
- **Furniture:** `Television_01` (2k), `television_02` (1k), `painted_wooden_cabinet` (2k), `throw_pillows_01` (1k).
- **Environment:** `power_box_01`, `utility_box_01`, `fire_alarm`, `ceiling_fan`, `caged_hanging_light` (2k), `desk_lamp_arm_01`, `modular_industrial_pipes_01`, `modular_airduct_circular_01`, `WetFloorSign_01`.
- **HorrorProps:** `portable_cassette_player`, `vintage_radio_transceiver`, `gothic_statue` (2k), `concrete_cat_statue`, `vintage_crutches_01`, `medical_box`, `filmstrip_projector_8mm`, `old_gas_mask`, `alarm_clock_01`.

Full source URLs, creators, licenses, and file counts are recorded in `D:\Unity-Game\Game-CA\My project\Download\Documentation\ThirdParty_Download_Ledger.md`.

## 4. Optimization, Lighting & Placement Pipeline

Implemented in:
- `Assets/_Project/Editor/HorrorAssetMaterializer.cs`
- `Assets/_Project/Editor/HorrorWorldUpgradeEditor.cs`

Key fixes and optimization decisions:
- **Orientation-Preserving Pivot Wrapping:** `PlaceHeightFitted()` and `PlaceCeilingHangingModel()` wrap instantiated FBXs inside a clean `wrapper` pivot so Blender `-90` X root transforms and `100` root scales on single-mesh Poly Haven FBXs (consoles, tables, wall lamps, chairs, vases) remain upright and properly scaled instead of lying sideways.
- **Deduplication & Tabletop Grounding:** Added `__LobbyUpgrade` clear pass before rebuilding Lobby props, removed duplicate Lounge furniture overlapping `Sofa_01_2k` / `CoffeeTable_01_2k`, rebuilt the nested legacy `VictorianCurtain_LODGroup` cleanly via `PlaceDecimatedCurtain()`, fixed Attic tabletop local Y offsets, and pulled `Epilogue_ApartmentHallway` wall lamps, framed artwork, and switches flush onto the `+-2.10` inner wall faces.
- **Mesh / Batching / Streaming Hygiene:** Excluded dense meshes (`>4 MB`, `vase_of_dried_flowers`, `victorian_curtain`, `modular_corridor`) from Unity secondary UV chart packing; excluded meshes lacking `Position`, `Normal`, or `TexCoord0` from `BatchingStatic` / `ContributeGI` (`MissingAttrMeshes=0`); isolated non-uniform parent scales using `Object.Instantiate` child pivots.
- **Lighting & Culling:** Cleared thin-wall Umbra occlusion culling (`UmbraBytes=0` and deleted stale `OcclusionCullingData.asset`) to prevent false culling across `0.10m` partitions; enabled camera Frustum Culling, `322` `LODGroup` components, compressed streaming textures, `1` `Hotel_LightProbeGroup`, and Progressive GPU mixed lighting (`2` baked lightmaps).

## 5. Verification Results

### Visual Inspection
Captured and visually reviewed 15 camera views across `Hotel_MarrowPoint.unity` covering Elevator hardware, Lobby Fireplace & Lounge, Reception Desk, Main Corridor (near, mid, wide, door, Observer), Staircase landing, Attic Climax Room (WorkTable, Ladder, Masonry Heater, FloodLights), Rooms 210, 212, 214, and 216, and `Epilogue_ApartmentHallway` (`activeSelf` temporarily toggled for snapshot, restored to `false`).

### Play Mode Performance Benchmark
Sampled 25 frames per gameplay zone in Play Mode (`MainMenu` initial UI startup frame window averaged `83.08 ms` / `12.0 FPS`, `38` batches, `2,229` tris):
- **Lobby:** `10.07 ms` avg (`99.3 FPS`), `831` batches, `616,858` tris
- **Corridor:** `9.07 ms` avg (`110.3 FPS`), `2,661` batches, `3,357,178` tris
- **Room 210:** `6.45 ms` avg (`154.9 FPS`), `139` batches, `207,493` tris
- **Room 214:** `5.81 ms` avg (`172.0 FPS`), `277` batches, `382,741` tris
- **Attic:** `7.85 ms` avg (`127.4 FPS`), `928` batches, `712,407` tris

### Play Mode Regression Suite & Console Health
- Ran full PlayMode suite via `unity command test run --mode playmode --async-tests`:
  - **Total:** `78`
  - **Passed:** `78`
  - **Failed:** `0`
  - **Skipped:** `0`
  - **Inconclusive:** `0`
  - **Duration:** `71.25s`
- Verified `consoleErrors: 0` across scene upgrade, lightmap bake, PlayMode benchmark, PlayMode regression suite, and reopened `Hotel_MarrowPoint.unity`.
