> **Superseded (9 December 2026).** The opening is now the directed cinematic with Gemini narration described in
> `Assets/Documentation/ImplementationStatus.md` (section 6). The subtitle prologue (`OpeningStory`) that replaced this
> fly-through has been removed. Kept for history.

# Opening Cinematic Integration Report - The Endless Hallway

## Summary

Integrated a hybrid Blender 5.0.1 + Unity 6 URP opening sequence flowing cleanly through **Main Menu -> New Game -> Opening Cinematic -> Loop 1 Gameplay** inside `Hotel_MarrowPoint.unity`, while preserving all original files under `D:\Unity-Game\Game-CA\Blender\CinematicIntro\` and stopping prior to Phase 7 as requested.

## 1. Blender Inspection and Exterior Asset Creation

- **Inspected Source Folder**: `D:\Unity-Game\Game-CA\Blender` originally contained only `CinematicIntro/` (`README.md`, `PHASE_6_CINEMATIC_INTRO_REPORT.md`, and `Assets/EndlessHallway/CinematicIntro/CinematicIntroDirector.cs`). Those original files were left unmodified.
- **Created 1974 Marrow Point Residences Exterior**:
  - Blender source file: `D:\Unity-Game\Game-CA\Blender\MarrowPoint_Exterior.blend`
  - Exported FBX asset: `Assets/_Project/Art/Cinematics/Opening/MarrowPoint_Exterior.fbx`
  - Architectural details: 3-story weathered stone/brick residential facade, overhanging entry marquee canopy with extruded brass lettering (`MARROW POINT`, `RESIDENCES`, `1974`), recessed double brass-and-glass entrance doors, warm entry sconces, front stone steps with iron railings, lone lit fourth-floor `4B` window, gooseneck streetlamp, wet asphalt street, reflective rain puddles, and dead courtyard planters.
  - URP Materials generated in `Assets/_Project/Art/Cinematics/Opening/Materials/` reusing existing 2K PBR textures (`07_Textures`) alongside `MAT_BrushedBrass.mat` and `MAT_DarkWoodTrim.mat`: `MAT_Opening_DarkGlass.mat`, `MAT_Opening_DarkMetal.mat`, `MAT_Opening_FacadeBrick.mat`, `MAT_Opening_NightSky.mat`, `MAT_Opening_SidewalkStone.mat`, `MAT_Opening_WarmWindowGlow.mat`, `MAT_Opening_WetAsphalt.mat`, `MAT_Opening_WetPuddle.mat`.

## 2. Architecture and Scene Wiring

- **Extended Existing Director (`Assets/_Project/Scripts/Cinematics/CinematicIntroDirector.cs`)**:
  - Extended rather than replaced the original `CinematicIntroDirector` concept without adding any duplicate player controller, audio manager, or competing cinematic system.
  - Added per-shot `startAnchor` / `cutFadeOnEntry` transitions (clean cut-to-black between isolated interior zones), `usesExteriorStage` toggling, per-shot `fogDensityOverride`, timed audio cues via `AudioManager.PlayPositionalClip`, optional faint narrative whisper line, and `ObserverAI` backlit corridor staging (`BeginAtticFinale` with `SetAtticFinaleFaceReveal(false)` so the face stays hidden).
  - Reliably pauses and restores `FirstPersonController`, `PlayerInteraction`, `CameraHorrorController` (including `RestoreBaselineImmediate()`), `LoopManager`, `Crosshair`, fog density, light intensities, and `Time.timeScale = 1f` on completion or `Escape` skip.
- **Main Menu (`Assets/_Project/Scripts/Cinematics/MainMenuController.cs`)**:
  - Frames the lit `Cinematic_MarrowPointExterior` (`MainMenu_CameraAnchor` at `z = -150`) with `New Game`, `Enter Lobby (Loop 1)`, and `Quit`, and auto-suppresses during Unity `InitTestScene` PlayMode runs (`SuppressAutoMenuForTestRunner`).
- **Pause Menu (`Assets/_Project/Scripts/Player/PauseMenuController.cs`)**:
  - Respects `CinematicIntroDirector.SuppressPauseUntilRealtime` so skipping the cinematic with `Escape` never opens the Pause Menu on the same frame, and adds `New Game (Replay Intro)` (`RestartNewGameWithIntro`) while loop resets via `BeginLoop` never replay the intro.
- **Editor Setup Script (`Assets/_Project/Editor/OpeningCinematicSetupEditor.cs`)**:
  - Placed `Cinematic_MarrowPointExterior` at `(0, 0, -150)` rotated `(0, 180, 0)` with exterior lighting and sky backdrop, disabled outside menu/exterior shots.
  - Placed 3D physical investigation evidence on the reception desk (`Cinematic_DanielPhotoFrame`, `Cinematic_DanielPhoto`, `Cinematic_ImogenNotebook`, `Cinematic_LooseCaseSheet`, `Cinematic_BrassFlashlight`) beside `IncidentReport_Claim4471M`.

## 3. Opening Sequence Shot List and Audio

- **Camera Timeline (`openingBlackSeconds = 1.6s`, `titleAtSeconds = 44.4s`, `titleHoldSeconds = 4.2s`, `closingFadeSeconds = 1.2s`, 49.8s total)**:
  1. `Shot 1` (`7.4s`, `52 -> 46 FOV`, Exterior Wide -> Approach): Slow push across the rain-slick street toward the 1974 Marrow Point facade.
  2. `Shot 2` (`7.2s`, `46 -> 39 FOV`, Exterior Marquee & Signage): Low push up toward `MARROW POINT / RESIDENCES` and the vestibule doors.
  3. `Shot 3` (`7.4s`, `52 -> 46 FOV`, Lobby -> Soviet Elevator): Cut into `Hotel_MarrowPoint` lobby gliding toward `VintageSovietElevator`.
  4. `Shot 4` (`6.2s`, `46 -> 38 FOV`, Reception Desk Evidence): Close inspection of `IncidentReport_Claim4471M`, Daniel Reyes framed portrait, Imogen's notebook, loose case sheet, and brass flashlight.
  5. `Shot 5` (`6.2s`, `46 -> 40 FOV`, Noticeboard): Glide into `SM_Bunker_CorkBoard_A` with the 11 red pins and clippings, accompanied by the faint whisper text (`October 1974. Daniel Reyes checked into 4B. His ledger file was never closed.`).
  6. `Shot 6` (`8.4s`, `54 -> 40 FOV`, Corridor Push): Push down the foggy flickering corridor toward the backlit `ObserverAI` silhouette with face concealed, cutting to `THE ENDLESS HALLWAY` title card before handing off to playable Loop 1.
- **Audio Integration**: Continuous stereo wind bed (`Ambience/OGA_Wind/wind1.wav`), whisper narration (`Horror/OGA_Vocal_Samples/whisper_1.ogg` at `26.0s`), and 11 timed ambient/positional cues reusing existing `08_Audio` clips (`ambient_horror_0.ogg`, `creak1.ogg`, `creak3.ogg`, `computerNoise_000.ogg`, `bong_001.ogg`, `impactMetal_heavy_001.ogg`, `book_flip.4.ogg`, `book_flip.1.ogg`, `ghostly_humming.ogg`, `whisper_2.ogg`, `impactBell_heavy_000.ogg`).

## 4. Verification Results

- **Blender 5.0.1 Inspection**: Verified `.blend` build and Cycles test renders showing exterior signage, `1974` transom, sconces, wet puddles, dead courtyard foliage, and fourth-floor `4B` glow before FBX export.
- **Unity Game View Verification**: Captured and visually inspected live 1280x720 Game View frames covering Main Menu, Shot 1 wide exterior, Shot 2 `MARROW POINT RESIDENCES` marquee closeup, Shot 3 lobby and Soviet elevator, Shot 4 reception desk evidence, Shot 5 noticeboard with whisper line, Shot 6 corridor push with backlit featureless Observer silhouette, `THE ENDLESS HALLWAY` title card, and post-skip playable Loop 1 lobby state.
- **Automated PlayMode Regression (`HotelPlayModeTests`)**:
  - `76 / 76` tests passed in `51.96s` (`0` failed, `0` skipped, `0` inconclusive), with `0` compilation or console errors.
  - Includes `OpeningCinematicTests` (`O01`..`O04`), `PlayerControlsTests` (`C01`), `ObserverAITests` (`Test01`..`Test13`), `TensionDirectorTests` (`10`), `AudioHorrorTests` (`7`), `LightingHorrorTests`, `AnomalyGameplayTests`, `NoticeboardPinTests`, `LoopProgressionTests`, `HotelEnvironmentSmokeTests`, `FinaleGameplayTests`, `EndingPersistenceTests`, and `EpilogueTests`.
  - Test harness stabilization note: Added `#if UNITY_EDITOR` save/restore of `InputSystem.settings.editorInputBehaviorInPlayMode = AllDeviceInputAlwaysGoesToGameView` and `backgroundBehavior = IgnoreFocus` in `OpeningCinematicTests.cs`, `PlayerControlsTests.cs`, and `ObserverAITests.cs` (`Test13`) so automated InputSystem tests do not drop synthetic keyboard events when Unity Editor Game View is unfocused during background test runs.
