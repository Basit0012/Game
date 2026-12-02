# PHASE 4: LIGHTING AND CAMERA HORROR SYSTEM
## Verification and Implementation Report

**Project:** The Endless Hallway (`D:\Unity-Game\Game-CA\My project`)  
**Engine / Pipeline:** Unity 6 (`6000.3.10f1`) with Universal Render Pipeline (URP)  
**Primary Scene:** `Assets/_Project/Scenes/Hotel_MarrowPoint.unity`

---

## 1. Architecture Summary

Phase 4 adds a dedicated atmospheric lighting and subtle psychological camera horror layer under `Assets/_Project/Scripts/Lighting/` without modifying hotel geometry, rewriting `TensionDirector`, rewriting `ObserverAI`, rewriting `AudioManager`, or replacing `FirstPersonController`.

### Created Scripts & Config Assets
- **Runtime Assembly (`Assets/_Project/Scripts/EndlessHallway.Runtime.asmdef`):** Added `Unity.RenderPipelines.Universal.Runtime` and `Unity.RenderPipelines.Core.Runtime`.
- **`Assets/_Project/Scripts/Lighting/LightingTypes.cs`:** Defines `HotelLightingZone`, `FlickerProfile`, `DreadTier`, and `LightingEvent`.
- **`Assets/_Project/Scripts/Lighting/LightingHorrorConfig.cs` (`LightingHorrorConfig_Default.asset`):** Data-driven ScriptableObject exposing Dread thresholds (`20/40/65/85`), intensity curves, color temperature shifts, zone multipliers, 5 flicker profile timings/floors, localized darkness bounds, blackout hold/recovery timings, and Observer mood modifiers.
- **`Assets/_Project/Scripts/Lighting/CameraHorrorConfig.cs` (`CameraHorrorConfig_Default.asset`):** Data-driven ScriptableObject exposing breathing motion, walk/sprint roll, high-dread micro-instability, bounded event impacts, safe FOV bounds, and URP post-processing scaling limits.
- **`Assets/_Project/Scripts/Lighting/LightFlickerController.cs`:** Per-light controller managing cached baseline intensity/color/enabled state, paired `FluorescentTube` emissive `MaterialPropertyBlock` updates, per-light cooldowns, and all 5 flicker profiles (`SubtleInstability`, `ShortIrregular`, `GradualDimming`, `SuddenBlackout`, `SlowRecovery`).
- **`Assets/_Project/Scripts/Lighting/LightingController.cs`:** Implements `ILightingDirectorBridge` cleanly for `TensionDirector`. Classifies hotel lights across zones (`Lobby`, `ElevatorLobby`, `Corridor`, `Rooms`, `Stairwell`, `Attic`, `Player`), pairs corridor ceiling and intermediate emissive tubes, scales ambiance/fog/exposure across Dread bands, runs localized darkness regions, coordinates Blackout hold and gradual recovery, and subscribes cleanly to `ObserverAI.OnStateChanged`. Guarantees immediate clean baseline restoration on `ResetAllLighting()`, component disable/destroy, or scene reload.
- **`Assets/_Project/Scripts/Lighting/CameraHorrorController.cs`:** Attached directly to the child `Main Camera` (`Player/CameraPivot/Main Camera`), keeping `FirstPersonController`'s `CameraPivot` pitch and movement headbob 100% isolated. Applies subtle breathing, movement roll, high-dread micro-instability, transient impact pulses, and runtime-cloned URP Volume overrides (`Vignette`, `FilmGrain`, `ChromaticAberration`, `ColorAdjustments`, `LensDistortion`), always recovering smoothly to baseline and handling missing `VolumeProfile` assets safely without exceptions.
- **`Assets/_Project/Scripts/Lighting/LightingDebugOverlay.cs`:** Runtime verification panel toggled with `F5`, defaulting cleanly to hidden (`showOverlay = false`).
- **`Assets/_Project/Editor/LightingSetupEditor.cs`:** Idempotent Editor utility (`Endless Hallway/Phase 4/Setup Lighting and Camera Horror`) generating default configs, configuring lightweight real-time dynamic ceiling accents (`CorridorDynamicGlow_*`, `ElevatorDynamicGlow`, `StairwellDynamicGlow` with `LightShadows.None` inside URP `MaxPerObjectLights = 4`) while preserving baked GI lightmaps, and wiring scene controllers into `Hotel_MarrowPoint.unity`.

---

## 2. Scene Inspection & Compatibility Notes

- Preserved the existing 3 baked lightmaps (`MarrowPoint_LightingSettings.lighting`, `MixedBakeMode = Shadowmask`) and hotel static geometry.
- Verified URP pipeline limits (`PC_RPAsset`: `AdditionalLightsMode = PerPixel`, `MaxPerObjectLights = 4`, `HDR = True`, `ShadowDistance = 50.0`).
- During live Game View blackout inspection, intermediate corridor `FluorescentTube` meshes between every second bay initially remained glowing during a Blackout; updated `LightingController.RegisterSceneLights()` to track unpaired intermediate tubes in `_intermediateEmissiveRenderers` so all corridor tubes dim and extinguish cleanly together.

---

## 3. Automated & Live Verification Results

- **PlayMode Test Suite (`Assets/_Project/Tests/PlayMode/LightingHorrorTests.cs` + all prior suites):**
  - `LightingHorrorTests`: **12 / 12 passed** (`T01` initialization/registration, `T02` flicker execution, `T03` cooldown rate limits, `T04` localized darkness isolation, `T05` dread progression across tiers & camera unease, `T06` blackout drop & gradual recovery, `T07` `TensionDirector` `ILightingDirectorBridge` integration & darkness sampling, `T08` `ObserverAI` state lighting & vanish pulse integration, `T09` camera horror baseline recovery, `T10` missing `VolumeProfile` null safety, `T11` mid-blackout scene reload recovery, `T12` `F5` overlay hidden default & toggle).
  - Full PlayMode suite run: **44 / 44 passed** (`AudioHorrorTests` 7/7, `HotelEnvironmentSmokeTests` 2/2, `LightingHorrorTests` 12/12, `ObserverAITests` 13/13, `TensionDirectorTests` 10/10).
- **Live Play Mode Visual Verification:** Verified Game View output across Lobby (warm chandelier atmosphere, hidden debug overlays), Corridor Calm vs High Dread `92` + `Lowered` Observer state (tightened vignette, cold desaturated contrast shift, localized dim), Blackout hold/recovery, Attic lantern lighting, and `F5` debug overlay rendering with zero shader/runtime script errors.

---

## 4. Phase Scope Sign-off

Phase 4 Lighting and Camera Horror implementation and verification are complete cleanly without initiating Phase 5 systems.
