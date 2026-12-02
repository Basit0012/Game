# PHASE 6: ATTIC AND FINALE
## The Endless Hallway: Implementation and Verification Report

**Project:** The Endless Hallway (`D:\Unity-Game\Game-CA\My project`)  
**Engine / Pipeline:** Unity 6 (`6000.3.10f1`) with Universal Render Pipeline (URP)  
**Primary Scene:** `Assets/_Project/Scenes/Hotel_MarrowPoint.unity`

---

## 1. Architecture Overview

Phase 6 implements the climax, Observer identity confrontation, dual endings, persistent save record, apartment epilogue (`4B -> 4C`), and clean Loop 1 return on top of the existing hotel systems (`LoopManager`, `NoticeboardPinSystem`, `ObserverAI`, `TensionDirector`, `AudioManager`, `LightingController`, `CameraHorrorController`, `FirstPersonController`, and `PlayerInteraction`):

- **`FinaleTypes.cs`:** Defines `FinaleStage` (`Locked`, `AtticUnlocked`, `StaircaseClimbing`, `AtticEntered`, `PortraitExamined`, `LedgerRead`, `ObserverApproach`, `FaceRevealed`, `EndingChoice`, `Acceptance`, `Erosion`, `Epilogue`, `Complete`), `FinaleEnding` (`None`, `Acceptance`, `Erosion`), `FinaleInteractionKind`, and serializable `FinaleSaveData`.
- **`FinaleSaveSystem.cs`:** Writes and loads `marrow_point_finale.json` under `Application.persistentDataPath` using atomic temp-file write + replace, safe fallback to clean defaults on corrupt JSON, and clean deletion including temp/backup files.
- **`FinaleManager.cs`:** Coordinates the entire finale state machine without duplicating existing managers:
  - Seals `AtticBarrier` and `AtticDoor` while `CurrentStage == FinaleStage.Locked` (`LoopState != AtticReady`).
  - Subscribes to `LoopManager.OnFinalLoopReadyForAttic` and `LoopManager.OnNewGameStarted`.
  - Unlocks the 16-step staircase only when Loop 8 clears into `AtticReady`.
  - Tracks portrait examination, ledger discovery, optional lantern pickup, single controlled face reveal (`"Dan."`), and manual ending choice (`Acceptance` vs `Erosion`).
  - Saves ending records via `FinaleSaveSystem` and triggers `EpilogueController`.
- **`FinaleStaircase.cs` & `AtticDoor.cs`:** Tracks player step progress across `Step_01..Step_16` (`TotalSteps = 16`), drives the audible Observer cadence behind the player (`observerStepIntervalSeconds`), closes `AtticDoor` cleanly once the player clears the doorway (`atticEntryZ = 71.2f`), and halts further stair ticks once `ObserverApproach` begins.
- **`WetPortraitEffect.cs`, `FinaleLantern.cs`, `FinaleLedgerBridge.cs`, `AtticFireEffect.cs`, `FinaleInteractable.cs`, `FinaleUI.cs`:**
  - `WetPortraitEffect`: Animates `Finale_Drip_01..08` running streaks downward and updates portrait wetness via `MaterialPropertyBlock`.
  - `FinaleLantern`: Transfers `Lantern_01_2k` from table to `Finale_HandLantern` on the player.
  - `FinaleLedgerBridge`: Extends the existing `AtticLedger_Inspect` `InspectableProp` to record ledger discovery (`Daniel Reyes` / `Room 4B`) and, once `EndingChoice` opens, switch its prompt to `"Burn the ledger"`.
  - `AtticFireEffect`: Activates the fireplace flame quads (`FlameQuad_A`, `FlameQuad_B`) and warm flickering `FireLight` during `Acceptance`.
  - `FinaleUI`: Uses two non-overlapping legacy UI bands (`Finale_Center` anchored at `(0.5, 0.72)` and `Finale_Narration` anchored at `(0.5, 0.25)`) plus `Finale_Fade` blackout overlay.
- **`ObserverFinaleController.cs` & `ObserverAI.cs`:** Uses the single existing scene `ObserverAI` via `BeginAtticFinale`, `SetAtticFinaleWalkAnimation`, `SetAtticFinaleColliderEnabled`, `SetAtticFinaleFaceReveal`, and `ReleaseAtticFinaleControl`. Stages stair climbing, attic approach (`Approach`), gaze-checked pause (`FaceOff`), single `"Dan."` reveal (`MAT_Finale_DanielSkin`), and ending pose (`Resting` near the fireplace on `Acceptance`, motionless dark watcher on `Erosion`).
- **`EpilogueController.cs`:** Runs in `Epilogue_ApartmentHallway` (`z = 200` workspace area in `Hotel_MarrowPoint.unity`), spawns at apartment hallway outside `4B`, swaps the plaque to `MAT_Finale_Plaque_4C` at `plaqueTriggerLocalZ = 4.1f` with light flicker and audio impact, unlocks `EpilogueEndDoor`, and returns the player cleanly to `Loop 1` in the hotel lobby.
- **`Phase6FinaleSetupEditor.cs`:** Idempotent editor builder wiring materials, audio clips, HUD elements, staircase markers, attic props, `Epilogue_ApartmentHallway`, and `Hotel_MarrowPoint.unity` component references.

---

## 2. Final Sequence Flow, Choices, and Epilogue Behavior

1. **Attic Entry Gate:** While `LoopManager.IsAtticSequenceReady` is false, `AtticBarrier` blocks access and `AtticDoor` stays shut. Clearing Loop 8 fires `OnFinalLoopReadyForAttic`, unsealing the staircase and opening `AtticDoor`.
2. **16-Step Staircase Ascent:** Crossing `startTriggerZ = 62.18f` starts `StaircaseClimbing`. The Observer appears behind the player at step 1 and climbs step-by-step with spatial step audio while the player ascends to `atticEntryZ = 71.2f`.
3. **Attic Discoveries:** Inside `Attic_ClimaxRoom`, `AtticDoor` shuts behind the player. The player may pick up the table lantern (`FinaleLantern`), examine `DanielPortrait_Canvas` (`WetPortraitEffect`), and inspect `AtticLedger_Inspect` (`Marrow Point Ledger`, naming Daniel Reyes in Room 4B).
4. **Observer Approach and Single Reveal:** Once both portrait and ledger are discovered, `AtticDoor` opens again and `ObserverFinaleController` walks the Observer into `Approach` -> `FaceOff` (`stopDistanceMeters = 2.15f`). After the pause and look check (`faceRevealPauseSeconds = 2.6f` or `faceRevealMaxWaitSeconds = 7.0f`), `ObserverAI.SetAtticFinaleFaceReveal(true)` executes once, displaying `"Dan."` (`FinaleStage.FaceRevealed`) and opening `FinaleStage.EndingChoice`.
5. **Two Explicit Endings (Manual Player Choice Required):**
   - **Ending A (`Acceptance` - Burn the Ledger):** Interacting with `Marrow Point Ledger` (`Burn the ledger`) commits `FinaleEnding.Acceptance`, extinguishes table/hand tension into fireplace glow (`AtticFireEffect`), allows the Observer to move to `Finale_AtticRestPoint`, records `acceptanceSeen = true` in JSON, and transitions to `EpilogueController`.
   - **Ending B (`Erosion` - Leave Him):** Interacting with `Finale_LeaveHimPlaque` (`Leave him`) commits `FinaleEnding.Erosion`, preserves the ledger in the attic, activates the 12th pin (`CorkPin_12_Extra`) via `NoticeboardPinSystem`, drops attic illumination via `LightingController`, records `erosionSeen = true`, and transitions to `EpilogueController`.
6. **Apartment Epilogue and Loop 1 Return:** Inside `Epilogue_ApartmentHallway`, approaching past `plaqueTriggerLocalZ = 4.1f` transforms door plaque `4B` into `4C` and unlocks `EpilogueEndDoor`. Opening the end door fades through black and calls `CompleteEpilogueAndRestartLoop()`, hiding the epilogue, closing the attic, starting Loop 1 in the lobby (`LoopManager.StartNewGame(true)`), and preserving `FinaleSaveData` history.

---

## 3. Defects Found and Fixed During Verification

1. **Stair Tick Pulling Observer Back During Attic Approach:** When portrait and ledger discoveries were completed faster than the 16-step stair cadence, `FinaleStaircase.TickObserverStep()` kept invoking `ObserverFinaleController.PlaceOnStairStep()`, resetting `Mode` from `Approach` back to `StairClimb`. Guarded `ObserverFinaleController.PlaceOnStairStep()` (`_mode == FinaleObserverMode.StairClimb`) and `FinaleStaircase.TickObserverStep()` (halt once `ObserverApproach` or `Mode != StairClimb` is reached).
2. **HUD Text Overlap (`Finale_Center` vs `Finale_Narration`):** `Finale_Narration` previously used pixel offset `y = 150` from bottom with height `150`, colliding with `Finale_Center` (`"ATTIC"`) and `PromptText` at typical Game View heights (`471px`). Switched both to normalized anchors (`0.72` for `Finale_Center`, `0.25` for `Finale_Narration`), separating center titles, crosshair (`0.50`), `[E]` prompts (`0.42`), narration (`0.25`), and inspection toasts (`0.14`).
3. **Attic Door Closing Through Player Camera on Entry:** `atticEntryZ = 69.32f` closed the `3.5m` hinged attic door (`z = 69.2..72.7`) while the player stood immediately inside the threshold (`z = 69.6`). Increased `atticEntryZ` to `71.2f` in `FinaleStaircase` and `Phase6FinaleSetupEditor` so the player clears the door swing arc before it closes.
4. **Compiler Warnings (`CS0414`) & Cleanup:** Removed unused `FinaleManager._initialized` and `FinaleManager.observerApproachSceneSeconds` (plus stale `SetField` line in `Phase6FinaleSetupEditor.cs`), used `EpilogueController._canReturn` inside `CanReturnToLoopOne`, and wired `WetPortraitEffect.dripSpeed` into `WetPortraitEffect.Update()`. Removed temporary capture/audit scripts (`Phase6SceneAudit.cs`, `Phase6VisualCaptureTests.cs`).

---

## 4. Verification Results

- **Permanent PlayMode Automated Suite (`HotelPlayModeTests` - Run After Final Edits & Cleanup):**
  - `FinaleGameplayTests.cs`: **6 / 6 passed** (`F01..F06`, including attic gating before `AtticReady`, 16-step staircase tracking, portrait & ledger staging, single `"Dan."` reveal guard, stair interruption prevention, `Acceptance` vs `Erosion` ledger/fire/pin/Observer outcomes, Loop 8 unlock, and `New Game` reset).
  - `EndingPersistenceTests.cs`: **4 / 4 passed** (`P01..P04`, JSON save round-trip, corrupt JSON recovery, delete cleanup, and `FinaleManager` persistence to disk).
  - `EpilogueTests.cs`: **2 / 2 passed** (`E01..E02`, `4B` to `4C` swap on approach and end-door return to Lobby `Loop 1`).
  - Existing Regression Suites: `HotelEnvironmentSmokeTests` (**2 / 2**), `TensionDirectorTests` (**10 / 10**), `ObserverAITests` (**13 / 13**), `AudioHorrorTests` (**7 / 7**), `LightingHorrorTests` (**12 / 12**), `AnomalyGameplayTests` (**7 / 7**), `NoticeboardPinTests` (**4 / 4**), `LoopProgressionTests` (**4 / 4**).
  - **Combined Total: 71 / 71 PlayMode tests passed (`0` failed, `0` skipped, `0` inconclusive, `50.11s`), `0` compiler errors, `0` compiler warnings.**
- **Game View Visual Inspection:**
  - Verified 19 captured Game View frames across the complete `Acceptance` and `Erosion` playthroughs (Lobby baseline, unlocked 16-step stairs with `"ATTIC"`, attic interior, wet portrait with `[E]` prompt, ledger inspection, `"Dan."` Observer face reveal, `"CHOOSE"` beat, `"ACCEPTANCE"` fireplace burn, `"EROSION"` blackout, `4B` to `4C` epilogue plaque transition, and clean Lobby `Loop 1` return) with separated HUD layers and readable lighting.

---

## 5. Known Scope Boundary

- Work stops cleanly at the completion of Phase 6 (`Attic & Finale`). Subsequent menu polish, packaging, or post-Phase 6 tasks were intentionally not started.
