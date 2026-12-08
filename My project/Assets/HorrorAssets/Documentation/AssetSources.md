# Asset Sources and Licences

Every third-party asset in the game, with its source, author and licence.

**How it was checked (9 December 2026):**
- **Poly Haven:** each folder name was matched against Poly Haven's public asset list.
- **ambientCG:** each ID was looked up with ambientCG's API.
- **OpenGameArt:** each item page was read for its author, licence and file names, and the
  file names were matched to the files in the project.
- **Kenney:** each pack page was checked.
- **Sketchfab models:** searched with Sketchfab's public API. These carry no licence file, so they
  are marked by confidence.

**Status values:**
- **Verified:** source, author and licence confirmed, and files match.
- **Probable:** a strong name or author match, but the download page wasn't recorded. Confirm before release.
- **Unconfirmed:** the source isn't known. Confirm, or replace before release.

**Licence notes:**
- **CC0** needs no credit.
- **CC BY / OGA-BY** need the credit shown in the Credits section.
- Where an OpenGameArt item offers several licences, the most permissive one is used.

## New horror-layer downloads

Added in milestone M1 below. Each entry gives the original URL, author, licence, commercial use,
attribution, download date, the game copy under `Assets/HorrorAssets/`, the archive copy under
`D:\Unity-Game\My project\Downloaded Assets\HorrorAssets\`, and how the asset is used.

_(none yet)_

## Existing audio (`Art/DownloadedAssets/08_Audio/`)

| Folder | Source | Author | Licence | Status |
|---|---|---|---|---|
| Ambience/Ambient_Horror | [OGA: Ambient horror](https://opengameart.org/content/ambient-horror) | techiew | CC0 | Verified |
| Ambience/Fireplace_Sound_Loop | [OGA: Fireplace Sound loop](https://opengameart.org/content/fireplace-sound-loop) | PagDev | CC0 | Verified |
| Ambience/OGA_Ghostly_Humming | [OGA: Ghostly Humming](https://opengameart.org/content/ghostly-humming) | Nocturnal_Vanguard | CC0 | Verified |
| Ambience/OGA_Wind | [OGA: Wind](https://opengameart.org/content/wind) | IgnasD | CC0 | Verified |
| Ambience/Kenney_SciFi_Sounds | [Kenney: Sci-fi Sounds](https://kenney.nl/assets/sci-fi-sounds) | Kenney | CC0 | Verified |
| Elevator/OGA_Elevator_Ding | [OGA: Elevator ding](https://opengameart.org/content/elevator-ding) | fvcalderan | CC0 | Verified |
| Elevator/OGA_Old_Elevator_Door | [OGA: old elevator door](https://opengameart.org/content/old-elevator-door) | sinny | CC0 | Verified |
| Elevator/Kenney_Interface_Sounds | [Kenney: Interface Sounds](https://kenney.nl/assets/interface-sounds) | Kenney | CC0 | Verified |
| Footsteps/Footsteps_Leather_Cloth | [OGA: Footsteps Leather, Cloth, Armor](https://opengameart.org/content/footsteps-leather-cloth-armor) | HaelDB | CC0 (dual-licensed OGA-BY 3.0 / CC0; CC0 chosen) | Verified |
| Footsteps/OGA_Wood_Stone_Steps | [OGA: Different steps on wood, stone, leaves, gravel and mud](https://opengameart.org/content/different-steps-on-wood-stone-leaves-gravel-and-mud) | TinyWorlds | CC0 | Verified |
| Footsteps/Kenney_RPG_Audio | [Kenney: RPG Audio](https://kenney.nl/assets/rpg-audio) | Kenney | CC0 | Verified |
| Horror/Book_Page_Flips | [OGA: 10 Book Page Flips](https://opengameart.org/content/10-book-page-flips) (zip contents match) | StarNinjas | CC0 | Verified |
| Horror/Heartbeat_Sounds | [OGA: Heartbeat sounds](https://opengameart.org/content/heartbeat-sounds) | bart | CC0 | Verified |
| Horror/Horror_Breathing | [OGA: horror breathing](https://opengameart.org/content/horror-breathing) | primbal | CC0 | Verified |
| Horror/Kenney_Impact_Sounds | [Kenney: Impact Sounds](https://kenney.nl/assets/impact-sounds) | Kenney | CC0 | Verified |
| Horror/OGA_Sound_Effects_Pack | [OGA: Sound Effects Pack](https://opengameart.org/content/sound-effects-pack) | OwlishMedia | CC0 | Verified |
| Horror/OGA_Vocal_Samples | [OGA: Dialog vocal samples](https://opengameart.org/content/dialog-vocal-samples) | MirceaKitsune | CC0 | Verified |

## Existing VFX

| Asset | Source | Licence | Status |
|---|---|---|---|
| 09_VFX/Particles/Kenney_Particle_Pack | [Kenney: Particle Pack](https://kenney.nl/assets/particle-pack) | CC0 | Verified |
| 09_VFX/Shaders/*.shader | Written for this project | Project-owned | n/a |
| Art/StylizedHorror/MarrowPoint_*.fbx | Built for this project in Blender | Project-owned, but check what each was built from (see below) | Check |

## Existing models, textures and HDRIs: Poly Haven (CC0, verified)

All Poly Haven assets are CC0. Authors are listed for courtesy only; no credit is required.

| Asset | Type | Author(s) | Folder under `Art/DownloadedAssets/` |
|---|---|---|---|
| [ArmChair_01](https://polyhaven.com/a/ArmChair_01) | Model | Kirill Sannikov | 03_Furniture/Chairs/ArmChair_01 |
| [CashRegister_01](https://polyhaven.com/a/CashRegister_01) | Model | Joe Seabuhr | 03_Furniture/Reception/CashRegister_01 |
| [Chandelier_01](https://polyhaven.com/a/Chandelier_01) | Model | Kirill Sannikov | 03_Furniture/Decorations/Chandelier_01 |
| [Chandelier_02](https://polyhaven.com/a/Chandelier_02) | Model | Kirill Sannikov | 03_Furniture/Decorations/Chandelier_02 |
| [ClassicConsole_01](https://polyhaven.com/a/ClassicConsole_01) | Model | Kirill Sannikov | 03_Furniture/Tables/ClassicConsole_01 |
| [ClassicNightstand_01](https://polyhaven.com/a/ClassicNightstand_01) | Model | Kirill Sannikov | 03_Furniture/Tables/ClassicNightstand_01 |
| [CoffeeTable_01](https://polyhaven.com/a/CoffeeTable_01) | Model | Fernando Quinn | 03_Furniture/Tables/CoffeeTable_01 |
| [GothicBed_01](https://polyhaven.com/a/GothicBed_01) | Model | Kirill Sannikov | 03_Furniture/Reception/GothicBed_01 |
| [GothicCabinet_01](https://polyhaven.com/a/GothicCabinet_01) | Model | Kirill Sannikov | 03_Furniture/Reception/GothicCabinet_01 |
| [GothicCommode_01](https://polyhaven.com/a/GothicCommode_01) | Model | Kirill Sannikov | 03_Furniture/Reception/GothicCommode_01 |
| [GreenChair_01](https://polyhaven.com/a/GreenChair_01) | Model | Kirill Sannikov | 03_Furniture/Chairs/GreenChair_01 |
| [Lantern_01](https://polyhaven.com/a/Lantern_01) | Model | Rajil Jose Macatangay | 04_Story_Props/Lantern/Lantern_01 |
| [Rockingchair_01](https://polyhaven.com/a/Rockingchair_01) | Model | Jorge Camacho | 03_Furniture/Chairs/Rockingchair_01 |
| [Sofa_01](https://polyhaven.com/a/Sofa_01) | Model | Kirill Sannikov | 03_Furniture/Chairs/Sofa_01 |
| [Television_01](https://polyhaven.com/a/Television_01) | Model | Gabriel Radić | 03_Furniture/Props/Television_01 |
| [WetFloorSign_01](https://polyhaven.com/a/WetFloorSign_01) | Model | Fran Calvente | 01_Environment/Hotel_Corridor/WetFloorSign_01 |
| [WoodenChair_01](https://polyhaven.com/a/WoodenChair_01) | Model | Jake Mobley | 03_Furniture/Chairs/WoodenChair_01 |
| [WoodenTable_01](https://polyhaven.com/a/WoodenTable_01) | Model | Ethan Place | 03_Furniture/Tables/WoodenTable_01 |
| [WoodenTable_02](https://polyhaven.com/a/WoodenTable_02) | Model | Fran Calvente | 03_Furniture/Tables/WoodenTable_02 |
| [abandoned_hall_01](https://polyhaven.com/a/abandoned_hall_01) | HDRI | Octavian Tudose | 09_VFX/Lighting |
| [alarm_clock_01](https://polyhaven.com/a/alarm_clock_01) | Model | Yann Kervran, James Ray Cock | 04_Story_Props/Horror/alarm_clock_01 |
| [antique_ceramic_vase_01](https://polyhaven.com/a/antique_ceramic_vase_01) | Model | James Ray Cock | 03_Furniture/Decorations/antique_ceramic_vase_01 |
| [asphalt_snow](https://polyhaven.com/a/asphalt_snow) | Texture | eye-candy.xyz | 07_Textures/Additional_Textures/asphalt_snow_2k |
| [binder_notebook](https://polyhaven.com/a/binder_notebook) | Model | DaDrood | 04_Story_Props/Ledger/binder_notebook |
| [book_encyclopedia_set_01](https://polyhaven.com/a/book_encyclopedia_set_01) | Model | John Malcolm | 04_Story_Props/Ledger/book_encyclopedia_set_01 |
| [brass_candleholders](https://polyhaven.com/a/brass_candleholders) | Model | Tina | 03_Furniture/Decorations/brass_candleholders |
| [brass_vase_01](https://polyhaven.com/a/brass_vase_01) | Model | Rico Cilliers | 03_Furniture/Decorations/brass_vase_01 |
| [burned_ground_01](https://polyhaven.com/a/burned_ground_01) | Texture | Rob Tuytel | 07_Textures/Wood/burned_ground_01 |
| [caged_hanging_light](https://polyhaven.com/a/caged_hanging_light) | Model | Ulan Cabanilla | 01_Environment/Hotel_Corridor/caged_hanging_light |
| [can_rusted](https://polyhaven.com/a/can_rusted) | Model | Rahul Chaudhary | 03_Furniture/Decorations/can_rusted |
| [ceiling_fan](https://polyhaven.com/a/ceiling_fan) | Model | Ulan Cabanilla | 01_Environment/Hotel_Corridor/ceiling_fan |
| [ceiling_interior](https://polyhaven.com/a/ceiling_interior) | Texture | Dimitrios Savva | 07_Textures/Walls/ceiling_interior |
| [clipboard](https://polyhaven.com/a/clipboard) | Model | ProgrammerOnCoffee | 04_Story_Props/Incident_Reports/clipboard |
| [concrete_cat_statue](https://polyhaven.com/a/concrete_cat_statue) | Model | Rico Cilliers, Riley Queen | 04_Story_Props/Horror/concrete_cat_statue |
| [cracked_concrete](https://polyhaven.com/a/cracked_concrete) | Texture | Dimitrios Savva | 07_Textures/PBR/cracked_concrete |
| [damaged_plaster](https://polyhaven.com/a/damaged_plaster) | Texture | Amal Kumar | 07_Textures/Walls/damaged_plaster |
| [debris_basement_corridor](https://polyhaven.com/a/debris_basement_corridor) | HDRI | Elvis Posa | 09_VFX/Lighting |
| [decorative_book_set_01](https://polyhaven.com/a/decorative_book_set_01) | Model | James Ray Cock | 04_Story_Props/Ledger/decorative_book_set_01 |
| [decrepit_wallpaper](https://polyhaven.com/a/decrepit_wallpaper) | Texture | Rob Tuytel | 07_Textures/Walls/decrepit_wallpaper |
| [desk_lamp_arm_01](https://polyhaven.com/a/desk_lamp_arm_01) | Model | Yann Kervran, Kuutti Siitonen | 01_Environment/Hotel_Corridor/desk_lamp_arm_01 |
| [dirty_carpet](https://polyhaven.com/a/dirty_carpet) | Texture | Rohit Seervi | 07_Textures/Carpet/dirty_carpet |
| [dirty_concrete](https://polyhaven.com/a/dirty_concrete) | Texture | Rob Tuytel | 07_Textures/PBR/dirty_concrete |
| [drawer_cabinet](https://polyhaven.com/a/drawer_cabinet) | Model | Ulan Cabanilla | 03_Furniture/Reception/drawer_cabinet |
| [fancy_picture_frame_01](https://polyhaven.com/a/fancy_picture_frame_01) | Model | Rob Tuytel, Rico Cilliers | 04_Story_Props/Paintings/fancy_picture_frame_01 |
| [fancy_picture_frame_02](https://polyhaven.com/a/fancy_picture_frame_02) | Model | Rob Tuytel, Rico Cilliers | 04_Story_Props/Paintings/fancy_picture_frame_02 |
| [filmstrip_projector_8mm](https://polyhaven.com/a/filmstrip_projector_8mm) | Model | PeterM | 04_Story_Props/Horror/filmstrip_projector_8mm |
| [fire_alarm](https://polyhaven.com/a/fire_alarm) | Model | Slinc | 01_Environment/Hotel_Corridor/fire_alarm |
| [fireplace](https://polyhaven.com/a/fireplace) | HDRI | Greg Zaal | 09_VFX/Lighting |
| [flood_lights](https://polyhaven.com/a/flood_lights) | Model | James Ray Cock | 01_Environment/Hotel_Corridor/flood_lights |
| [gothic_statue](https://polyhaven.com/a/gothic_statue) | Model | Benny Weimer | 04_Story_Props/Horror/gothic_statue |
| [hanging_picture_frame_02](https://polyhaven.com/a/hanging_picture_frame_02) | Model | James Ray Cock | 04_Story_Props/Paintings/hanging_picture_frame_02 |
| [hanging_picture_frame_03](https://polyhaven.com/a/hanging_picture_frame_03) | Model | James Ray Cock | 04_Story_Props/Paintings/hanging_picture_frame_03 |
| [hotel_room](https://polyhaven.com/a/hotel_room) | HDRI | Greg Zaal | 09_VFX/Lighting |
| [industrial_caged_sconce](https://polyhaven.com/a/industrial_caged_sconce) | Model | Ulan Cabanilla | 01_Environment/Hotel_Corridor/industrial_caged_sconce |
| [industrial_wall_lamp](https://polyhaven.com/a/industrial_wall_lamp) | Model | Kuutti Siitonen | 01_Environment/Hotel_Corridor/industrial_wall_lamp |
| [industrial_wall_sconce](https://polyhaven.com/a/industrial_wall_sconce) | Model | Ulan Cabanilla | 01_Environment/Hotel_Corridor/industrial_wall_sconce |
| [industrial_wooden_attic](https://polyhaven.com/a/industrial_wooden_attic) | HDRI | Grzegorz Wronkowski | 09_VFX/Lighting |
| [mantel_clock_01](https://polyhaven.com/a/mantel_clock_01) | Model | Yann Kervran, Rico Cilliers | 03_Furniture/Decorations/mantel_clock_01 |
| [medical_box](https://polyhaven.com/a/medical_box) | Model | Ulan Cabanilla | 04_Story_Props/Horror/medical_box |
| [metal_office_desk](https://polyhaven.com/a/metal_office_desk) | Model | Ulan Cabanilla | 03_Furniture/Reception/metal_office_desk |
| [metal_trash_can](https://polyhaven.com/a/metal_trash_can) | Model | GurJas Studios | 03_Furniture/Reception/metal_trash_can |
| [mid_century_lounge_chair](https://polyhaven.com/a/mid_century_lounge_chair) | Model | Kuutti Siitonen | 03_Furniture/Chairs/mid_century_lounge_chair |
| [modular_airduct_circular_01](https://polyhaven.com/a/modular_airduct_circular_01) | Model | Riley Queen | 01_Environment/Attic/modular_airduct_circular_01 |
| [modular_industrial_pipes_01](https://polyhaven.com/a/modular_industrial_pipes_01) | Model | Jorge Camacho | 01_Environment/Attic/modular_industrial_pipes_01 |
| [modular_pipes](https://polyhaven.com/a/modular_pipes) | Model | Kuutti Siitonen | 01_Environment/Attic/modular_pipes |
| [old_bed_frame](https://polyhaven.com/a/old_bed_frame) | Model | Luca B | 03_Furniture/Reception/old_bed_frame |
| [old_gas_mask](https://polyhaven.com/a/old_gas_mask) | Model | Michał Wiśniewski | 04_Story_Props/Horror/old_gas_mask |
| [ornate_mirror_01](https://polyhaven.com/a/ornate_mirror_01) | Model | James Ray Cock | 03_Furniture/Decorations/ornate_mirror_01 |
| [painted_wooden_cabinet](https://polyhaven.com/a/painted_wooden_cabinet) | Model | Kirill Sannikov | 03_Furniture/Reception/painted_wooden_cabinet |
| [painted_wooden_chair_02](https://polyhaven.com/a/painted_wooden_chair_02) | Model | Kirill Sannikov | 03_Furniture/Chairs/painted_wooden_chair_02 |
| [painted_wooden_nightstand](https://polyhaven.com/a/painted_wooden_nightstand) | Model | Kirill Sannikov | 03_Furniture/Tables/painted_wooden_nightstand |
| [painted_wooden_table](https://polyhaven.com/a/painted_wooden_table) | Model | Kirill Sannikov | 03_Furniture/Tables/painted_wooden_table |
| [peeling_painted_wall](https://polyhaven.com/a/peeling_painted_wall) | Texture | Dimitrios Savva | 07_Textures/Walls/peeling_painted_wall |
| [portable_cassette_player](https://polyhaven.com/a/portable_cassette_player) | Model | Mateusz Sadek | 04_Story_Props/Horror/portable_cassette_player |
| [power_box_01](https://polyhaven.com/a/power_box_01) | Model | Rico Cilliers, Yann Kervran | 01_Environment/Hotel_Corridor/power_box_01 |
| [pull_chain_light_socket](https://polyhaven.com/a/pull_chain_light_socket) | Model | Josh Dean | 01_Environment/Attic/pull_chain_light_socket |
| [rust_coarse_01](https://polyhaven.com/a/rust_coarse_01) | Texture | Dimitrios Savva, Rico Cilliers | 07_Textures/Metal/rust_coarse_01 |
| [rusty_metal_02](https://polyhaven.com/a/rusty_metal_02) | Texture | Rob Tuytel | 07_Textures/Metal/rusty_metal_02 |
| [scandinavian_masonry_heater](https://polyhaven.com/a/scandinavian_masonry_heater) | Model | Kuutti Siitonen | 01_Environment/Attic/scandinavian_masonry_heater |
| [side_table_tall_01](https://polyhaven.com/a/side_table_tall_01) | Model | James Ray Cock | 03_Furniture/Tables/side_table_tall_01 |
| [small_wooden_table_01](https://polyhaven.com/a/small_wooden_table_01) | Model | Ulan Cabanilla | 03_Furniture/Tables/small_wooden_table_01 |
| [stair_planks](https://polyhaven.com/a/stair_planks) | Texture | Rob Tuytel | 07_Textures/Wood/stair_planks |
| [standing_picture_frame_02](https://polyhaven.com/a/standing_picture_frame_02) | Model | James Ray Cock | 04_Story_Props/Paintings/standing_picture_frame_02 |
| [stationery_supplies](https://polyhaven.com/a/stationery_supplies) | Model | Mateusz Sadek | 04_Story_Props/Incident_Reports/stationery_supplies |
| [television_02](https://polyhaven.com/a/television_02) | Model | Benny Weimer | 03_Furniture/Props/television_02 |
| [throw_pillows_01](https://polyhaven.com/a/throw_pillows_01) | Model | Serhii Khromov | 03_Furniture/Decorations/throw_pillows_01 |
| [utility_box_01](https://polyhaven.com/a/utility_box_01) | Model | James Ray Cock | 01_Environment/Hotel_Corridor/utility_box_01 |
| [vintage_cabinet_01](https://polyhaven.com/a/vintage_cabinet_01) | Model | Rico Cilliers | 03_Furniture/Reception/vintage_cabinet_01 |
| [vintage_crutches_01](https://polyhaven.com/a/vintage_crutches_01) | Model | James Ray Cock | 04_Story_Props/Horror/vintage_crutches_01 |
| [vintage_grandfather_clock_01](https://polyhaven.com/a/vintage_grandfather_clock_01) | Model | Yann Kervran, James Ray Cock | 03_Furniture/Decorations/vintage_grandfather_clock_01 |
| [vintage_oil_lamp](https://polyhaven.com/a/vintage_oil_lamp) | Model | Monsta3D | 04_Story_Props/Lantern/vintage_oil_lamp |
| [vintage_radio_transceiver](https://polyhaven.com/a/vintage_radio_transceiver) | Model | Mateusz Sadek | 04_Story_Props/Horror/vintage_radio_transceiver |
| [vintage_stapler](https://polyhaven.com/a/vintage_stapler) | Model | Mateusz Sadek | 04_Story_Props/Incident_Reports/vintage_stapler |
| [vintage_suitcase](https://polyhaven.com/a/vintage_suitcase) | Model | Maximilian Schuster | 03_Furniture/Decorations/vintage_suitcase |
| [vintage_telephone_wall_clock](https://polyhaven.com/a/vintage_telephone_wall_clock) | Model | Adrian C | 03_Furniture/Decorations/vintage_telephone_wall_clock |
| [wall_clock](https://polyhaven.com/a/wall_clock) | Model | PierreB3D | 03_Furniture/Decorations/wall_clock |
| [wheelchair_01](https://polyhaven.com/a/wheelchair_01) | Model | Garreth Dean | 03_Furniture/Decorations/wheelchair_01 |
| [wood_floor_worn](https://polyhaven.com/a/wood_floor_worn) | Texture | Dimitrios Savva | 07_Textures/Wood/wood_floor_worn |
| [wood_peeling_paint_weathered](https://polyhaven.com/a/wood_peeling_paint_weathered) | Texture | Rob Tuytel, Dimitrios Savva | 07_Textures/Wood/wood_peeling_paint_weathered |
| [wooden_bookshelf_worn](https://polyhaven.com/a/wooden_bookshelf_worn) | Model | Ulan Cabanilla | 03_Furniture/Reception/wooden_bookshelf_worn |
| [wooden_crate_01](https://polyhaven.com/a/wooden_crate_01) | Model | James Ray Cock | 01_Environment/Attic/wooden_crate_01 |
| [wooden_crate_02](https://polyhaven.com/a/wooden_crate_02) | Model | James Ray Cock, Jurita Burger | 01_Environment/Attic/wooden_crate_02 |
| [wooden_ladder](https://polyhaven.com/a/wooden_ladder) | Model | Miroslav Turura | 01_Environment/Attic/wooden_ladder |
| [wooden_ladder_02](https://polyhaven.com/a/wooden_ladder_02) | Model | JN_3DPRINTINGNERD | 01_Environment/Attic/wooden_ladder_02 |
| [wooden_lantern_01](https://polyhaven.com/a/wooden_lantern_01) | Model | James Ray Cock | 04_Story_Props/Lantern/wooden_lantern_01 |
| [worn_cracked_plaster](https://polyhaven.com/a/worn_cracked_plaster) | Texture | Amal Kumar | 07_Textures/Walls/worn_cracked_plaster |

## Existing textures: ambientCG (CC0, verified)

| Asset | Folder under `Art/DownloadedAssets/` |
|---|---|
| [Carpet015](https://ambientcg.com/view?id=Carpet015) | 07_Textures/Carpet/Carpet015 |
| [Concrete036](https://ambientcg.com/view?id=Concrete036) | 07_Textures/PBR/Concrete036 |
| [Fabric028](https://ambientcg.com/view?id=Fabric028) | 07_Textures/Carpet/Fabric028 |
| [Facade007](https://ambientcg.com/view?id=Facade007) | 07_Textures/PBR/Facade007 |
| [Metal008](https://ambientcg.com/view?id=Metal008) | 07_Textures/Metal/Metal008 |
| [Metal021](https://ambientcg.com/view?id=Metal021) | 07_Textures/Metal/Metal021 |
| [Metal041B](https://ambientcg.com/view?id=Metal041B) | 07_Textures/Metal/Metal041B |
| [Metal047B](https://ambientcg.com/view?id=Metal047B) | 07_Textures/Metal/Metal047B |
| [Metal048A](https://ambientcg.com/view?id=Metal048A) | 07_Textures/Metal/Metal048A |
| [Metal064](https://ambientcg.com/view?id=Metal064) | 07_Textures/Metal/Metal064 |
| [PaintedPlaster017](https://ambientcg.com/view?id=PaintedPlaster017) | 07_Textures/Walls/PaintedPlaster017 |
| [Plaster007](https://ambientcg.com/view?id=Plaster007) | 07_Textures/Walls/Plaster007 |
| [Rust009](https://ambientcg.com/view?id=Rust009) | 07_Textures/Metal/Rust009 |
| [Wallpaper001B](https://ambientcg.com/view?id=Wallpaper001B) | 07_Textures/Walls/Wallpaper001B |
| [Wallpaper002C](https://ambientcg.com/view?id=Wallpaper002C) | 07_Textures/Walls/Wallpaper002C |
| [Wood051](https://ambientcg.com/view?id=Wood051) | 07_Textures/Wood/Wood051 |
| [Wood098](https://ambientcg.com/view?id=Wood098) | 07_Textures/Wood/Wood098 |
| [WoodFloor064](https://ambientcg.com/view?id=WoodFloor064) | 07_Textures/Wood/WoodFloor064 |

## Existing models from Sketchfab-style downloads (need confirmation)

These folders hold `source/` and `textures/` downloads with no licence file. The Sketchfab public
search API was used to find likely origins. Every likely match is **CC Attribution (CC BY 4.0)**,
which allows commercial use with credit.

| Folder | Likely source | Author | Licence | Status |
|---|---|---|---|---|
| 03_Furniture/Decorations/Old_Wall_Telephone_Webster3D | [Old Wall Telephone (20th-century) Game-Ready](https://sketchfab.com/3d-models/3668271369024e019358519bbe7264fa) | Webster3D | CC BY 4.0 | Probable (the folder name and your archive file `old_wall_telephone_20th-century_game-ready.glb` both match) |
| 01_Environment/Hotel_Corridor/Modular_Corridor | [Modular Corridor](https://sketchfab.com/3d-models/5453132564bd48cea87479e4f03a9b38) | CMiskowicz | CC BY 4.0 | Probable (the file name contains the author's name) |
| 03_Furniture/Decorations/Victorian_Curtain | [Victorian Curtain](https://sketchfab.com/3d-models/3a7e18700d5c4033a67d1d143b3cf64c) | GameDevMoot | CC BY 4.0 | Probable |
| 01_Environment/Hotel_Corridor/Corridor_Hotel | [Corridor Hotel](https://sketchfab.com/3d-models/f3c8a8d11af94b72b719572bd6c3943d) | helyxsilveira | CC BY 4.0 | Probable |
| 05_Characters/Observer/Indian_Man_In_Suit (**the Observer**) | One of three CC BY candidates: [ar.jethin](https://sketchfab.com/3d-models/985dd9756d89464b9380414b5b12d8aa), [tech.service.allwe](https://sketchfab.com/3d-models/67216b0aee3b4704a0e90352e42e3728), [ap-school](https://sketchfab.com/3d-models/bad2760e94e547c689025dc0d2db7f29) | ? | CC BY 4.0 if one of these | **Unconfirmed: please confirm which one** |
| 01_Environment/Hotel_Corridor/Old_Wooden_Door | Possibly [Old wooden Door](https://sketchfab.com/3d-models/1cec090cd02142b094802d242e03ee7c) | Ellie3D? | CC BY 4.0 if so | Unconfirmed |
| Vase_Of_Dried_Flowers, Antique_Wooden_Desk, Weathered_Fluorescent_Light, Modular_Wooden_Stairs, Book_Open, Corkboard, Push_Pin, Key_9_CC0 (name says CC0), Attic_Draft, 10_ImportedLibrary/Chess, 10_ImportedLibrary/Dead_Rose | Unknown | ? | ? | Unconfirmed |
| 06_Animations/Observer/*.fbx | Adobe Mixamo (animation names match Mixamo's library) | Adobe | Mixamo terms: free, royalty-free in games | Probable |
| `D:\Unity-Game\My project\Downloaded Assets` archive (reception desk, curtains, fireplace, USSR elevator entrance…) | Unknown; moved from Downloads | ? | ? | Unconfirmed. The horror layer won't use these unless their source is confirmed. |

## Credits text (CC BY and similar)

Show this in the game's credits:

```
Old Wall Telephone (20th-century) by Webster3D, CC BY 4.0
Modular Corridor by CMiskowicz, CC BY 4.0
Victorian Curtain by GameDevMoot, CC BY 4.0
Corridor Hotel by helyxsilveira, CC BY 4.0
(+ the Observer model's author once confirmed)
CC0 assets courtesy of Poly Haven, ambientCG, Kenney and OpenGameArt contributors.
```
