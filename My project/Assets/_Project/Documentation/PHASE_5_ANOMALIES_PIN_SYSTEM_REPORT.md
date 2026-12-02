# PHASE 5: 20 ANOMALIES AND PIN SYSTEM
## The Endless Hallway: Implementation and Verification Report

**Project:** The Endless Hallway (`D:\Unity-Game\Game-CA\My project`)  
**Engine / Pipeline:** Unity 6 (`6000.3.10f1`) with Universal Render Pipeline (URP)  
**Primary Scene:** `Assets/_Project/Scenes/Hotel_MarrowPoint.unity`

---

## 1. Architecture Overview

Phase 5 connects the hotel environment, `TensionDirector`, `ObserverAI`, `AudioManager`, `LightingController`, `CameraHorrorController`, `PlayerInteraction`, and `FirstPersonController` into a complete 8-loop anomaly gameplay loop under `Assets/_Project/Scripts/Anomalies/`:

- **`AnomalyTypes.cs`:** Canonical `AnomalyId` (`None` + all 20 anomaly IDs), `AnomalyDifficulty`, `LoopDecision` (`GoOn`, `GoBack`), `LoopState`, `FailureConsequenceTier`, `IAnomalyHandler`, and `AnomalyExecutionContext`.
- **`AnomalyDefinition.cs`:** ScriptableObject configuration asset containing ID, unique code, dev display name, documentation notes, difficulty, min/max loops (`1..8`), spawn weight, loop cooldowns, narrative flags, failure tier, and incompatible anomaly exclusions.
- **`SceneSnapshotRestorer.cs`:** Centralized deterministic snapshot registry capturing transform hierarchy (`localPosition`, `localRotation`, `localScale`, `activeSelf`), `Renderer.sharedMaterials`, `InteractableDoor` / `InteractableElevator` states, `InspectableProp` text, and dynamically spawned temporary objects so repeated loops never cause cumulative drift.
- **`NoticeboardPinSystem.cs`:** Tracks the 4 lobby notice quads (`CorkNote_1..4`), all 11 baseline pins (`CorkPin_01..11`) separated from hierarchy queries via `OriginalPinCount = 11`, the 12th narrative pin (`CorkPin_12_Extra`), Reception Incident Report (`Claim 4471-M` / `Second subject: I. Hale`), and the vintage elevator `BrassCounterPlate` (`Brass_Plate_Loop_1..8`).
- **`AnomalyBehaviourBase.cs`, `CorridorAndPropAnomalyHandlers.cs`, `NarrativeAndSystemAnomalyHandlers.cs`:** Concrete reversible handlers implementing all 20 anomalies.
- **`AnomalyManager.cs`:** Implements `IAnomalyDirectorBridge`, manages all 20 `AnomalyDefinition` assets and handlers, enforces `>= 30%` genuine no-anomaly outcomes, prevents back-to-back repeats and incompatible combinations, ticks active anomalies, and runs full restoration.
- **`LoopManager.cs` & `LoopDecisionInteractable.cs`:** Implements `ILoopContextProvider` and `IGameDirectorBridge`, manages the 8-loop progression (`1..8` -> `AtticReady`), handles both continuous corridor walking thresholds (protected against large teleport jumps) and diegetic `[E]` decision plaques (`DecisionPlaque_GoBack`, `DecisionPlaque_GoOn`), prevents duplicate submissions during transitions/cooldowns, and applies escalating failure consequences.
- **`AnomalyDebugOverlay.cs`:** Development-only overlay toggled by `F6` (hidden by default, non-conflicting with `F3`, `F4`, `F5`).
- **`Phase5AnomalySetupEditor.cs`:** Editor utility generating all 20 `AnomalyDefinition` assets, brass counter loop materials `1..8`, plaque/report/blood/arachnid materials using existing project assets, removing static batching on swappable story props, placing decision plaques, and wiring `Hotel_MarrowPoint.unity`.

---

## 2. All 20 Implemented Anomalies

| Code | AnomalyId | Dev Name | Min Loop | Cooldown | Behavior & Reversibility |
|---|---|---|---|---|---|
| `ANOM_01` | `Anomaly01_PaintingEyes` | Painting Eyes | 1 | 2 | Adds temporary eye sclera/pupil overlays flush on `WomanWithLamp_Canvas` tracking the player camera; destroyed cleanly on reset. |
| `ANOM_02` | `Anomaly02_PaintingDisappearance` | Painting Disappearance | 1 | 2 | Hides `WomanWithLamp_Canvas` while keeping `fancy_picture_frame_01_2k` mounted; restored by snapshot. |
| `ANOM_03` | `Anomaly03_WrongPainting` | Wrong Painting | 2 | 2 | Swaps `WomanWithLamp_Canvas` material to `MAT_Story_DanielPortrait`; material restored on reset. |
| `ANOM_04` | `Anomaly04_ElevatorOpen` | Elevator Open | 1 | 2 | Opens `VintageSovietElevator` gates via `InteractableElevator.SetOpenState(true, true)` keeping collision & interaction; restored on reset. |
| `ANOM_05` | `Anomaly05_ElevatorLight` | Elevator Light | 1 | 2 | Pulses `CallButtonGlow` and cabin button indicators via `MaterialPropertyBlock`; cleared cleanly on reset. |
| `ANOM_06` | `Anomaly06_OpenRoomDoor` | Open Room Door | 1 | 2 | Opens `Door_212` cleanly via `InteractableDoor.SetOpenState(true, true)` while keeping interaction intact; closed on reset. |
| `ANOM_07` | `Anomaly07_WrongRoomNumber` | Wrong Room Number | 1 | 2 | Swaps `Plaque_214` visually to `MAT_Plaque_241` while keeping Room 214 unchanged internally; restored on reset. |
| `ANOM_08` | `Anomaly08_DistantFigure` | Distant Figure | 3 | 3 | Uses existing `ObserverAI` (`Watching` at corridor far end `(0, 0.08, 56.5)`) without duplicating Observers; vanishes on reset. |
| `ANOM_09` | `Anomaly09_MovingChair` | Moving Chair | 1 | 2 | Relocates `mid_century_lounge_chair_2k` upright into the corridor entry facing South; restored by transform snapshot. |
| `ANOM_10` | `Anomaly10_MissingFurniture` | Missing Furniture | 1 | 2 | Hides corridor `ClassicConsole_01_2k` and tabletop candleholders/books; restored cleanly on reset. |
| `ANOM_11` | `Anomaly11_WrongWallpaper` | Wrong Wallpaper | 2 | 2 | Swaps selected `CorridorSegment_Door_14` walls to `MAT_MoldWallpaper`; restored on reset. |
| `ANOM_12` | `Anomaly12_BloodMark` | Blood Mark | 2 | 2 | Places a temporary dried dark mark decal (`MAT_Anomaly_BloodMark`) along East corridor wall; destroyed on reset. |
| `ANOM_13` | `Anomaly13_NoticeboardChange` | Noticeboard Change | 2 | 2 | Replaces `CorkNote_4` on the repaired corkboard cleanly using `MAT_Story_Notice_CorridorMemo_Anomalous`; restored on reset. |
| `ANOM_14` | `Anomaly14_MissingPin` | Missing Pin | 1 | 2 | Hides `CorkPin_11` via `NoticeboardPinSystem` (`ActivePinCount = 10`); restored back to 11 pins on reset. |
| `ANOM_15` | `Anomaly15_ExtraPin` | Extra Pin | 3 | 3 | Activates single 12th red push pin (`CorkPin_12_Extra`) without duplicating pins; restored to 11 pins on reset. |
| `ANOM_16` | `Anomaly16_Wheelchair` | Wheelchair | 2 | 2 | Relocates `wheelchair_01_2k` to `(0.95, 0, 19.5)` facing South with floor grounding and clear corridor path; restored on reset. |
| `ANOM_17` | `Anomaly17_RollingCan` | Rolling Can | 2 | 2 | Tips `can_rusted_2k` and performs bounded floor-clamped rolling with metallic roll audio; restored upright on reset. |
| `ANOM_18` | `Anomaly18_Blackout` | Blackout | 3 | 4 | Triggers `AudioManager.DropToSilence` and `LightingController.TriggerBlackout` on corridor entry; lighting restored on reset. |
| `ANOM_19` | `Anomaly19_Arachnid` | Arachnid | 3 | 3 | Spawns a dark articulated chitin silhouette that scurries cleanly up corridor wall/ceiling with subtle rustle cue; destroyed on reset. |
| `ANOM_20` | `Anomaly20_IncidentReportRewrite` | Incident Report Rewrite | 3 | 3 | Updates `IncidentReport_Claim4471M` visual sheet and `InspectableProp` text to include `Second subject: I. Hale`; restored on reset. |

---

## 3. Spawn Distribution, No-Anomaly Rate & Decision Logic

- **No-Anomaly Floor:** `AnomalyManager.ConfiguredNoAnomalyProbability` enforces `>= 0.30f` (default `0.35f` scaling gently from `0.42f` in Loops 1-2 down to `0.35f` in Loop 8). `StartNewGame()` starts Loop 1 cleanly (`AnomalyId.None`) so players learn the normal hotel baseline first before Loops 2-8 roll anomalies.
- **Exclusions & Cooldowns:** Per-anomaly cooldowns (`2..4` loops), 4-slot recent history filtering, and mutual exclusions prevent conflicting spawns (`PaintingEyes` / `PaintingDisappearance` / `WrongPainting`, `ElevatorOpen` / `ElevatorLight`, `NoticeboardChange` / `MissingPin` / `ExtraPin`, `DistantFigure` / `Blackout`), plus active failure-locked 12-pin states suppress conflicting pin rolls.
- **Decisions (`GO BACK` / `GO ON`):** Players submit decisions either by walking past the mid-corridor observation checkpoint (`z in [18, 48]`) to the North exit threshold (`z >= 61.8` = `GO ON`) or returning South (`z <= 1.2` = `GO BACK`), OR directly via `[E]` on `DecisionPlaque_GoBack` / `DecisionPlaque_GoOn`. Transition and 0.65s cooldown guards prevent accidental double-submissions, and >4.5m single-frame teleport jumps reset movement checkpoints safely.

---

## 4. Loop Progression, Failure Consequences & Reset

- **8-Loop Progression:** Completing Loops 1 through 8 updates the elevator `BrassCounterPlate` material (`1..8`) and transitions into `LoopState.AtticReady` (`IsAtticSequenceReady == true`) upon clearing Loop 8, ready for Phase 6 without starting Phase 6 endings prematurely.
- **Escalating Failure Narrative:**
  - Early failure: Brass plate resets to 1 + corridor lights die (`Blackout`) + behind-player breathing.
  - Mid failure: Brass plate resets to 1 + four-finger bruise + 12th narrative pin activates + breathing / `ObserverAI` presence.
  - Severe escalation: Silence drop + lights die + hallway fold camera pulse + `ObserverAI` full chase + 12 pins + Incident Report adds `Second subject: I. Hale`.

---

## 5. Automated & Manual Verification Results

- **PlayMode Automated Test Suites (`Assets/_Project/Tests/PlayMode/`):**
  - `AnomalyGameplayTests.cs`: **7 / 7 passed** (`A01..A07`, including verifying all 20 anomalies activate and restore cleanly, >=30% no-anomaly probability over 100 rolls, cooldowns, exclusions, zero transform drift across repeated loops, Observer singleton integrity, Blackout recovery, and scene reload cleanup + hidden `F6` overlay).
  - `NoticeboardPinTests.cs`: **4 / 4 passed** (`P01..P04`, 11 original pins, missing pin removal/restore, non-duplicating extra pin 12 -> 11, document & Incident Report rewrite restore).
  - `LoopProgressionTests.cs`: **4 / 4 passed** (`L01..L04`, `GO BACK` / `GO ON` accuracy, double-submit protection, escalating failure consequences, full 1..8 loop progression to `AtticReady`).
  - Existing regression suites: `HotelEnvironmentSmokeTests` (**2 / 2**), `TensionDirectorTests` (**10 / 10**), `ObserverAITests` (**13 / 13**), `AudioHorrorTests` (**7 / 7**), `LightingHorrorTests` (**12 / 12**).
  - **Combined Total: 59 / 59 PlayMode tests passed (`0` failed, `0` skipped, 36.48s), `0` Console errors/warnings.**
- **Live Play Mode Inspection (`Hotel_MarrowPoint.unity`):**
  - Entered live Play Mode and visually inspected Lobby/Noticeboard (clean 4 notes + 11 pins + distinct 12th red `CorkPin_12_Extra` placement with zero z-fighting), Corridor simultaneous anomaly visuals (`Wheelchair`, `Painting Eyes` overlay tracking camera, wall `Arachnid`), Room `241` plaque / `BloodMark` / `BrassCounterPlate` updates, and `F6` debug overlay rendering cleanly on toggle and remaining hidden by default.
- **Known Scope Boundary / Limitations:**
  - Attic climax mechanics (`Burning Ledger`, `Acceptance` / `Erosion` endings, and apartment `4B`/`4C` epilogue) remain scoped strictly to Phase 6 and were intentionally left out of Phase 5 (`LoopState.AtticReady` signals handoff cleanliness).
