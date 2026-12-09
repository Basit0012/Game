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

### Mixkit sound effects (59 files, downloaded 2026-12-09)

- **Licence:** Mixkit Sound Effects Free License, read at https://mixkit.co/license/#sfxFree on 2026-12-09.
  - Video games and commercial use are allowed. No attribution is required.
  - Not allowed: redistributing a sound on its own (as stock, in a tool or template), claiming it as your own, or registering it with Content ID.
  - A paraphrase of the terms is saved beside the originals.
- **Author:** Mixkit (Envato), as published on mixkit.co. Each file's download URL comes from its id: `https://assets.mixkit.co/active_storage/sfx/<id>/<id>.wav`.
- **Archive (untouched masters):** `D:\Unity-Game\My project\Downloaded Assets\HorrorAssets\Audio\Mixkit\<Category>\mixkit-<id>.wav`, plus `LICENSE_Mixkit_Sound_Effects_Free_License.txt` and `sources.tsv`.
- **Game copies:** `Assets/HorrorAssets/Audio/<Category>/<Name>.wav`.
  - All are 16-bit PCM; 24-bit masters were TPDF-dithered.
  - 3D sources and long textural beds were downmixed to mono. `Ambience_Horror_Bed_01` uses the left channel because its mono sum cancelled.
  - Music, jumpscares, short transitions and the rain/thunder stay stereo.
- **Import:** `Editor/HorrorAudioImportPostprocessor.cs` sets Vorbis for every clip:
  - under 5 s: decompress on load;
  - 5–20 s: compressed in memory;
  - over 20 s: streaming.
- **Peaks:** checked with numpy. No sustained clipping; three files have 1–4 isolated full-scale samples.
- **Not downloaded:** ids 1143 (Cinematic whoosh deep impact) and 788 (Big cinematic impact). The WAV URL returned HTTP 403, so they were skipped.

| Game file | Mixkit id | Mixkit title | Length | Ch | Peak dBFS |
|---|---|---|---|---|---|
| `Doors/Door_Wood_CreakOpen_01.wav` | 195 | Creaky door open | 2.68 s | 1 | -0.33 |
| `Doors/Door_Wood_SlowScaryOpen_01.wav` | 190 | Scary wooden door opening | 3.52 s | 1 | -0.0 |
| `Doors/Door_Wood_CreakClose_01.wav` | 189 | Creaky closing wood door | 2.4 s | 1 | -0.17 |
| `Doors/Door_Wood_CreakOpenClose_01.wav` | 199 | Creaking door open and close | 5.95 s | 1 | -0.09 |
| `Doors/Door_Wood_Slam_01.wav` | 194 | Slamming a door | 1.69 s | 1 | -1.56 |
| `Doors/Door_Wood_HardShut_01.wav` | 196 | Door hard shut | 0.46 s | 1 | -0.09 |
| `Doors/Door_Lock_OldMechanism_01.wav` | 187 | Old medieval door lock | 5.21 s | 1 | -4.6 |
| `Doors/Door_Lock_KeyTurn_01.wav` | 2842 | Door key in door lock | 2.52 s | 1 | -1.1 |
| `Doors/Door_Knock_ThickWood_01.wav` | 197 | Knocking on a thick wooden door | 1.15 s | 1 | -0.09 |
| `Doors/Door_Wood_WindCreak_01.wav` | 1163 | Door creak opened by the wind | 4.5 s | 1 | -0.6 |
| `Building/Floor_Wood_Creak_01.wav` | 337 | Wooden floorboard creak | 1.02 s | 1 | -1.01 |
| `Building/Building_Wood_Groan_01.wav` | 3076 | Ship hull creak | 7.87 s | 1 | -2.36 |
| `Building/Furniture_Wood_Scrape_01.wav` | 3157 | Creaky wooden scrap | 2.0 s | 1 | -2.17 |
| `Building/Furniture_Chair_Squeak_01.wav` | 1016 | Chair seat wood squeak | 0.65 s | 1 | -6.95 |
| `Building/Wall_Wood_HardKnock_01.wav` | 2182 | Wood hard hit | 0.42 s | 1 | -1.96 |
| `Building/Wall_Knock_SubBass_01.wav` | 2300 | Knocking sub bass | 3.0 s | 1 | -0.3 |
| `Building/Electric_Buzz_Glitch_01.wav` | 2594 | Electric buzz glitch | 1.02 s | 1 | -0.3 |
| `Building/Electric_Glitch_Small_01.wav` | 2595 | Small electric glitch | 1.02 s | 1 | -0.3 |
| `Building/Electric_Static_Crackle_01.wav` | 1455 | Static electric crackles | 1.9 s | 1 | -1.04 |
| `Building/Electric_LowHum_Loop_01.wav` | 2132 | Low electricity humming | 19.2 s | 1 | -3.14 |
| `Building/Electric_Buzz_02.wav` | 910 | Electricity buzz | 12.35 s | 1 | -14.45 |
| `Building/Clock_Pendulum_Old_Loop_01.wav` | 1072 | Old clock pendulum ticking | 60.0 s | 1 | -5.96 |
| `Building/Clock_Old_HourStrike_01.wav` | 1071 | Old big clock hour | 26.87 s | 1 | -0.09 |
| `Ambient/Rain_CalmNight_Loop_01.wav` | 1252 | Intense rain in a calm night | 12.17 s | 2 | -2.86 |
| `Ambient/Rain_Light_Loop_01.wav` | 2393 | Light rain loop | 15.0 s | 2 | 0.0 |
| `Ambient/Thunder_Single_Mid_01.wav` | 1298 | Mid strength single thunder | 10.5 s | 2 | -0.09 |
| `Ambient/Thunder_Distant_01.wav` | 1278 | Distant thunder explosion | 13.38 s | 2 | -1.52 |
| `Ambient/Thunder_DeepRumble_01.wav` | 1296 | Thunder deep rumble | 18.17 s | 2 | -0.1 |
| `Ambient/Wind_ColdInterior_Loop_01.wav` | 1172 | Wind cold interior | 26.24 s | 1 | -9.87 |
| `Ambient/Wind_HowlInterior_01.wav` | 1275 | Abstract wind howl interior | 29.01 s | 1 | -16.88 |
| `Ambient/RoomTone_Dark_Loop_01.wav` | 3081 | Dark cinematic room tone | 75.0 s | 1 | -1.0 |
| `Ambient/Ambience_Horror_Bed_01.wav` | 2482 | Horror ambience | 82.14 s | 1 | -2.77 |
| `Footsteps/Footsteps_Distant_Tunnel_Loop_01.wav` | 543 | Footsteps in a tunnel loop | 8.14 s | 1 | -3.17 |
| `Whispers/Whisper_Voices_Murmur_01.wav` | 302 | Male conspiracy voices whispers | 7.78 s | 1 | 0.0 |
| `Supernatural/Drone_Terror_Loop_01.wav` | 2749 | Drone terror ambience | 89.84 s | 1 | -0.26 |
| `Supernatural/Radio_TerrorFrequency_01.wav` | 2566 | Terror radio frequency | 25.76 s | 1 | -3.7 |
| `Supernatural/Radio_CreepyTransmission_01.wav` | 2565 | Bad and creepy radio transmission | 7.23 s | 1 | -1.08 |
| `Supernatural/Radio_CreepyFrequency_01.wav` | 2558 | Creepy radio frequency | 3.66 s | 1 | -7.05 |
| `Supernatural/Radio_StaticCrackle_01.wav` | 1446 | Radio noise static and crackles | 10.98 s | 1 | -3.61 |
| `Supernatural/Whoosh_GhostlyPass_01.wav` | 2623 | Ghostly whoosh passing | 3.76 s | 1 | -0.55 |
| `Observer/Observer_Breath_Heavy_01.wav` | 2240 | Creepy demon heavy breathing | 5.16 s | 1 | -8.14 |
| `Observer/Observer_MetallicResonance_01.wav` | 2609 | Whoosh resonating metallic hit | 3.33 s | 1 | -0.6 |
| `Observer/Observer_MetallicSweep_01.wav` | 670 | Metallic sweep suspense | 4.15 s | 1 | -1.07 |
| `Memories/Phone_Vintage_Ring_01.wav` | 1356 | Vintage telephone ringtone | 7.39 s | 1 | -0.09 |
| `Memories/Phone_Old_Ring_01.wav` | 1357 | Old telephone ring | 8.66 s | 1 | -0.09 |
| `Transitions/Transition_TerrorSweep_01.wav` | 2630 | Terror sweep of darkness | 7.95 s | 2 | -0.3 |
| `Transitions/Transition_Terror_01.wav` | 2484 | Terror transition | 12.48 s | 2 | -0.66 |
| `Transitions/Transition_TunnelReverb_01.wav` | 1486 | Cinematic tunnel reverb woosh | 6.75 s | 2 | -1.0 |
| `Transitions/Transition_DeepWindHum_01.wav` | 1177 | Deep cinematic wind hum | 54.0 s | 1 | -0.31 |
| `Transitions/Transition_SuspenseSwell_01.wav` | 786 | Cinematic suspense swell | 11.27 s | 2 | -0.1 |
| `Jumpscares/Jumpscare_HorrorImpact_01.wav` | 773 | Horror impact | 2.62 s | 2 | -0.5 |
| `Jumpscares/Jumpscare_HardHitDrum_02.wav` | 565 | Hard horror hit drum | 4.14 s | 2 | -0.69 |
| `Jumpscares/Jumpscare_Swish_03.wav` | 1495 | Horror swish | 2.84 s | 2 | -0.6 |
| `Jumpscares/Jumpscare_GlassHit_04.wav` | 677 | Cinematic glass hit suspense | 4.72 s | 2 | -0.93 |
| `Jumpscares/Jumpscare_SuspenseImpact_05.wav` | 2917 | Suspence cinematic impact | 10.98 s | 2 | -0.78 |
| `Jumpscares/Jumpscare_HeartbeatImpact_06.wav` | 498 | Deep heartbeat impact | 3.47 s | 2 | -0.73 |
| `Elevator/Elevator_Metal_ResonantImpact_01.wav` | 783 | Submarine metal impact | 8.88 s | 1 | -1.25 |
| `Elevator/Elevator_Metal_HardKnock_01.wav` | 2980 | Factory metal hard hit | 1.99 s | 1 | -1.0 |
| `Music/Music_HauntedSlowOrchestra_01.wav` | 634 | Haunted slow orchestra | 31.47 s | 2 | -3.13 |

Credit (optional, not required by the licence): *Sound effects from Mixkit (mixkit.co).*

### Opening cinematic narration (9 files, generated 2026-12-09)

- **What:** the narrator's lines in the opening cinematic, `Assets/Audio/Intro/Voiceover/VO_01_Rain.wav` … `VO_09_Welcome.wav`.
- **Source:** AI-generated speech from Google's Gemini API, model `gemini-3.8-flash-tts`, prebuilt voice **Algenib**, through the
  Interactions endpoint (`POST /v1beta/interactions`). The script and voice settings are in `Tools/IntroVoiceover/lines.json`; the
  generator is `Tools/IntroVoiceover/generate_voiceover.py`. The project owner authorised the use of Google AI Studio / the Gemini API.
  The API key comes from the `GEMINI_API_KEY` environment variable and is not stored in the project.
- **Words:** written for this game (see the Story Bible). No third-party text.
- **Terms:** generated under the owner's Google AI Studio account and the Gemini API Additional Terms of Service. Read the current
  terms for commercial use, and declare AI-generated audio where a store requires it (for example Steam's AI content disclosure),
  before release. Free-tier requests may be used by Google to improve its products.
- **Processing:** 24 kHz mono 16-bit PCM WAV as returned. Ends trimmed of digital silence, 8 ms fades, then normalised so speech
  RMS sits at -20 dBFS with a -1 dBFS peak ceiling (numpy).
- **Import:** `Editor/IntroVoiceoverImportPostprocessor.cs`: mono, Vorbis 0.85, decompress on load, preloaded.
- **Playback:** the Voice mixer group, head-locked.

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

## Lift telephone voice (1 file, added 2026-12-09)

| File | Source | Processing |
|---|---|---|
| `Assets/_Project/Resources/Audio/Lift_Telephone_Voice.wav` | Supplied by the project owner as `voice.mp4` for the lift's emergency telephone | Audio track extracted with the Windows Media Foundation transcoder, mixed to mono and peak-normalised to -3 dBFS; 16.4 s, 48 kHz |
