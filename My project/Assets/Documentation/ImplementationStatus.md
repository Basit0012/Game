# Implementation Status: staircase triggers moved to the elevator

Branch `feat/production-vertical-slice`. The staircase is now scenery. Its meshes, materials, lights and colliders are unchanged. All forward progress goes through the existing lobby elevator: one call button, one interior ride button, and no new buttons.

## 1. What the stair area used to do

The hotel has no trigger colliders near the stairs. The "stair triggers" were position checks in code, plus one plaque.

| # | Old stair-area trigger | Where | What it did |
|---|---|---|---|
| 1 | Go On walking line | `LoopManager.EvaluatePlayerMovementThresholds`: `z >= goOnThresholdZ` (61.8) after the observation checkpoint | Submitted **Go On**, then **teleported the player to the lobby start** (-11.5 z) |
| 2 | Go Back walking line | the same method: `z <= goBackThresholdZ` (1.2) | Submitted **Go Back**, then teleported the player to the lobby start |
| 3 | `DecisionPlaque_GoOn` | brass plaque at the stair foot (1.62, 1.42, 61.96) | Interact → `SubmitDecision(GoOn, true)` → lobby teleport |
| 4 | Stair-climb start | `FinaleStaircase.Update`: `z >= 62.18 && y < 1.6` once the attic was unlocked | `FinaleManager.NotifyStaircaseStarted` plus the Observer following up the steps |
| 5 | Attic entry | `FinaleStaircase.Update`: `y >= 3.35 && z >= 71.2` | `FinaleManager.NotifyPlayerEnteredAttic` → finale stage AtticEntered |
| 6 | Attic door on unlock | `FinaleStaircase.UnlockAttic` / `FinaleManager.UnlockAtticSequence` | Opened the stair-top attic door |

**Cause of the repeated spawning:** every decision called `BeginLoop(..., repositionPlayer: true)`. That covered triggers 1–3, the debug keys, and the failure path. Each call ran `ResetPlayerToLobbyStart`, so the player was put back at the same spawn point after every loop.

## 2. Where each function lives now

| Old trigger | New elevator implementation |
|---|---|
| 1 Go On line | **`ElevatorLoopTransit`** (new, `Scripts/Interaction/ElevatorLoopTransit.cs`, on the elevator's `CallButtonPanel`). It listens to `InteractableElevator.OnStateChanged`. At 85% of a ride, with the player in the cabin and the hallway walked, it calls `LoopManager.SubmitDecision(GoOn, repositionPlayer: false)`. The next loop forms while the passing shaft hides the lobby, and the gate opens on the "next floor". The walking line is off (`LoopManager.useWalkingDecisionLines = false`). The observation checkpoint (walking 18–48 m into the corridor) is still tracked. |
| 2 Go Back line | Off. Go Back is now only the **`DecisionPlaque_GoBack`** plaque at the corridor start. It now submits with `repositionPlayer: false`, so the player stays where they are. Prompt: "Go Back (Something has changed)". |
| 3 `DecisionPlaque_GoOn` | **Removed** from the scene. `Phase5AnomalySetupEditor` no longer rebuilds it and deletes it from older scenes. |
| Early ride | If the player rides before walking the hallway, the elevator works but nothing is decided. A toast says "The brass counter doesn't move. You haven't walked the hallway yet." (outcome `NotObserved`). |
| Failed decision | The hotel resets to Loop 1 **around the player** (no teleport). Because the ride is in the cabin, the Observer appears through `LoopManager.SetFailureObserverAnchor` at a fixed lobby spot (-2.4, 0.05, -1.0) facing the gate, not 9 m "ahead" inside a wall. |
| 4 Stair-climb start | Off (`FinaleStaircase.stairClimbEnabled = false`). The stair geometry and `TotalSteps` are untouched. The Observer stair-follow beat is dropped. The Observer's attic approach still starts after the portrait and ledger (`TryBeginObserverApproach`), as before. |
| 5 Attic entry | **`ElevatorLoopTransit`**, attic route. Once Loop 8 is cleared (`FinaleStage.AtticUnlocked`), the interior prompt reads "Press for the Attic". The ride fades to black and places the player at **one defined attic arrival point (0, 3.65, 71.6)**, then calls the new `FinaleManager.ArriveInAtticByElevator()` → `NotifyPlayerEnteredAttic`. That closes the attic door and saves as before. |
| 6 Attic door | Stays shut when the attic unlocks (it is the stair-side door, and the stairs lead nowhere). The physical stair barrier is still removed on unlock, so the stairs remain walkable scenery. |

**Text changes:**
- Default objective: "…go back to the plaque. If nothing has, go on: take the lift up."
- Attic objective: "The lift is waiting. Ride it up to the attic."
- Loop 8 toast and narration now name the lift.
- The interior prompt shows the destination ("Press for Floor N" / "Press for the Attic").

## 3. Rules the flow now keeps

- **Each journey has one defined arrival:** the cabin floor for loops, the attic arrival point for the finale.
- **One outcome per ride:** a `_journeyHandled` latch per ride, on top of the existing 0.65 s decision cooldown.
- **No teleports** on Go On, Go Back or failure. The position is set only on:
  - **New Game / Continue / pause-menu restart:** a checkpoint restore, which deliberately starts at the lobby;
  - **the attic arrival:** the one journey with a different destination.
- **One player and one transit:** `ElevatorLoopTransit` auto-installs once per scene through `EnsureForScene` and is `DisallowMultipleComponent`.
- **Save:** reaching a loop by elevator writes the checkpoint through the existing `BeginLoop` path, so Continue restores the loop. The attic arrival saves through `NotifyPlayerEnteredAttic`, unchanged.
- **Horror:** chapter- and location-driven as before. `HorrorDirectorRuntime` still blocks random scares during an elevator ride and in the stair zone.

## 4. Tests

New: `Tests/PlayMode/ElevatorLoopFlowTests.cs`

| Test | Checks |
|---|---|
| L01 | No decision plaque or trigger in the stair area. Walking to the stairs and back neither decides nor teleports. |
| L02 | Riding before walking the hallway: no decision, the player stays in the cabin. |
| L03 | Three consecutive journeys: exactly one handled journey and one decision per ride. Correct rides advance, rides with an anomaly fail in place. The player ends each ride in the cabin, never at the lobby start. One player. |
| L04 | The Go Back plaque keeps the player where they stand. |
| L05 | Loop 8 cleared by elevator. The attic door stays shut and the stairs don't start the finale. The next ride delivers the player to the attic arrival point, and the stage becomes AtticEntered. |
| L06 | Loop reached by elevator → checkpoint → scene reload → Continue restores it. One player, one session, one transit. The elevator keeps working afterwards. |

Updated: `FinaleGameplayTests.F01` now asserts that the stair climb is off and the stair door stays shut after unlock.

Result (2026-12-09): full PlayMode suite **138 / 138 passed** (132 earlier tests + 6 new), zero compile errors.

## 5. Follow-up: fairness after playtest (Loop 2 felt impossible)

The playtest log showed the elevator working correctly. Loop 2 had an anomaly twice (wrong painting, then a blood mark), and riding up counted as "nothing changed", so the counter reset. The game never said what was missed.

- **What you missed:** after a wrong decision, once the failure's story line, a toast names the change and the rule. Example: "You missed it: the painting of the woman with the lamp had been swapped. If anything has changed, use the Go Back plaque by the corridor entrance." A wrong Go Back says that nothing had changed. Text comes from `LoopManager.BuildMissHint` / `DescribeAnomaly`.
- **ANOM_04 (elevator gate stands open)** is no longer rolled at random (`AnomalyManager.IsRetiredFromRandomSelection`). The player always steps out of an open gate now, so it could not be spotted. It can still be forced for tests and debugging.
- Test `ElevatorLoopFlowTests.L07`. Full PlayMode suite: **139 / 139 passed**.

## 6. Opening cinematic: directed intro with Gemini narration

New Game now plays a directed cinematic of about 110 seconds in `Hotel_MarrowPoint`, then hands control to the player without a cut. It replaces the old subtitle prologue: black screen, Hinglish pages and a title card.

### What was removed

- `Scripts/Cinematics/OpeningStory.cs` and `Resources/Story/OpeningStory.asset`, the page data of the subtitle prologue. Their text named Imogen and told the night of the phone call, and the new intro must reveal neither.
- The page overlay ("Story Intro Overlay"), the advance-a-page input and the lori page logic in `CinematicIntroDirector`.
- Subtitle and toast systems used elsewhere are untouched: `StoryHud`, `PlayerInteraction.ShowToast` and `FinaleUI`.
- The old and new intros cannot both run, because only one director exists and the old data type no longer does.

### How it works

| Piece | File |
|---|---|
| Director: shots, cues, layers, fades, letterbox, title, skip, hand-off | `Scripts/Cinematics/CinematicIntroDirector.cs` (same component, rewritten; keeps `IsAnyIntroPlaying`, `SuppressPauseUntilRealtime`, `Play`, `Skip`, `OnIntroCompleted`) |
| Data: shots, timed cues, mix | `Scripts/Cinematics/OpeningCinematicProfile.cs` → `Resources/Story/OpeningCinematic.asset` |
| Authoring: builds the asset and times every shot to the real length of its voice line | `Editor/OpeningCinematicBuilder.cs` (menu **Endless Hallway > Cinematics > Rebuild Opening Cinematic**) |
| Voiceover import rules | `Editor/IntroVoiceoverImportPostprocessor.cs` |
| Voiceover generator and script | `Tools/IntroVoiceover/generate_voiceover.py`, `Tools/IntroVoiceover/lines.json` |

- **Engine choice:** Cinemachine is not installed. Timeline 1.8.10 is, but the intro is code-driven so cues and the hand-off are deterministic and testable. There is no second camera.
- **Camera:** the director flies the player's own `Main Camera` (child of `Player/CameraPivot`) in world space, in `LateUpdate`. It uses smootherstep moves, slow Perlin drift and FOV pushes. It never adds a camera or an `AudioListener`.
- **Hand-off:** at Play the player is stood at `LoopManager.LoopStartPosition/Rotation`, (0, 0.05, -11.5), facing +z, with look reset.
  - The final shot ends on the camera's own home pose: eye (0, 1.67, -11.5), rotation identity, FOV 62. Drift fades to zero as it lands.
  - The camera's local pose is then restored, which is the same pose.
  - The disabled `FirstPersonController`, `PlayerInteraction` and `CameraHorrorController` are re-enabled, and `LoopManager.StartNewGame` runs as before. Its lobby reset is a no-op, because the player is already there.
  - The letterbox opens during the last 2.5 s.
  - Daniel's first-person body has no head (the head only casts shadows), so the body is shadow-only during the intro. It returns when the camera is within the last 3% of the landing.
- **Skip:** Escape (or the gamepad Start button) skips. The camera lands on the same pose, lights and the Observer are restored, and the intro's beds fade over 0.8 s. The pause menu ignores that press (`SuppressPauseUntilRealtime`).
- **Continue** still bypasses the intro. Pause menu **New Game (Replay Intro)** replays it from shot 1.
- **Reused systems:** `LightingController.GetZoneLights` + `LightFlickerController.TriggerFlicker` (flickers), `LightingController.TriggerLocalizedDarkness` (the Observer's lights), `ObserverAI.BeginAtticFinale` / `PrepareAtticFinale` and the new `EndScriptedAppearance` (glimpse, vanish, back to Dormant), `AudioManager.PlayPositionalClip` (3D one-shots), `HorrorAudioController.DuckAmbienceBed` (ducks the gameplay beds under each line), and `SettingsManager` mixer groups.
- **Exterior:** `MarrowPoint_Exterior.fbx` was in the project but not in the scene. It is now placed under `Cinematic_MarrowPointExterior`, rotated 180° to face the camera anchors. Its embedded materials are remapped to the existing `MAT_Opening_*`, `MAT_BrushedBrass` and `MAT_DarkWoodTrim` materials, so the main menu backdrop shows the building as well.
- **Rain:** a world-space stretched-particle curtain that follows the camera in the exterior shots. It uses `MAT_Intro_Rain` and a generated streak texture.

### Shot list

| # | Shot | Narration |
|---|---|---|
| 1 | Exterior: Marrow Point in the rain (12.1 s) | VO_01 "Marrow Point. The rain has not stopped... since nineteen seventy-four." |
| 2 | Exterior: the lit window (7.0 s) | none; rain, thunder, a door creak |
| 3 | Lobby: eleven pins (12.5 s) | VO_02 "Eleven names went up on the lobby board..." |
| 4 | Lobby: the clocks (9.6 s) | VO_03 "The clocks still keep time here..." |
| 5 | Lobby: the reception telephone (13.1 s) | VO_04 "Fifty years later, Daniel Reyes has come back..." |
| 6 | Corridor: humming in the walls (18.0 s) | VO_05 "Somewhere in the walls... someone is still humming." then VO_06 "The hallway will repeat itself. Eight times..." |
| 7 | Lobby: go back, or go on (9.7 s) | VO_07 "If anything has changed... go back. If nothing has... go on." |
| 8 | Corridor: something that walks like you (13.0 s) | VO_08 "And if something walks the way you walk... turn around..." |
| 9 | Title (5.0 s, held on black) | none; one sub-bass knock |
| 10 | Hand-off: the lobby start (10.0 s) | VO_09 "Welcome back, Mr. Reyes." |

The Observer is only ever seen far down the corridor, in fog and flickering light. He is gone when the lights come back. His face is never shown.

### Sound

- **Voice:** one narrator, Gemini `gemini-3.8-flash-tts`, prebuilt voice **Algenib**. It was auditioned against Charon, Orus, Alnilam, Gacrux and Iapetus and picked as the lowest (median F0 ~85 Hz). The style prompt asks for a deep, slow, restrained delivery.
  - Nine WAVs in `Assets/Audio/Intro/Voiceover/`, checked for format (24 kHz mono 16-bit) and length.
  - Normalised to -20 dBFS speech RMS with a -1 dBFS ceiling.
  - Imported as mono Vorbis, decompressed on load.
  - Played head-locked on the **Voice** mixer group.
- **Layers (Ambience group):** rain (open, then low-passed indoors), deep wind, dark room tone, the haunted slow orchestra, a 3D pendulum clock, the ghostly humming in the corridor wall (3D), and a terror drone under the Observer.
  - All of them duck 8 dB under narration. The gameplay beds duck through the existing AmbienceBed parameter.
- **One-shots:** distant and mid thunder with a lightning flash on the exterior key light, the door creak into the lobby, floor creaks, electric buzz and static at the flickering lamps, the Observer's breath (3D, quiet), a soft metallic sweep at the vanish, and a single sub-bass knock under the title.
  - No jump-scare stingers.
- **Silence:** the lit-window shot has no words. The score drops out before the corridor, and the drone dies with the Observer.
- **Hand-off:** the gameplay ambience (AudioManager beds) runs underneath the whole time. The intro's own beds fade over 4 s after control returns.
- **Licences:** every clip is from `Assets/HorrorAssets/Audio` (Mixkit) or `Art/DownloadedAssets/08_Audio` (CC0). The generated narration is recorded in `HorrorAssets/Documentation/AssetSources.md`. Nothing new was downloaded.

### Tests (`OpeningCinematicTests`)

- **Updated:** O01–O06 now check the new profile and that the first shot is the exterior.
- **New:**
  - O07: no old subtitle pages; the overlay holds only the title and skip hint; the first shot is outside.
  - O08: nine voice clips exist, are mono and play on the Voice group.
  - O09: runs the whole cinematic (at 24x).
    - One listener and one camera on every frame.
    - Every line plays.
    - The last cinematic frame equals the gameplay pose (< 2 cm, < 1°, < 0.5° FOV) at the lobby start eye point.
    - The camera is back on the rig, with no teleport.
    - The player can walk at once, the loop is 1 and the Observer is Dormant.
  - O10: Continue skips the intro.
  - O11: the intro is replayable after a skip and after finishing.
  - O12: skipping during the Observer glimpse leaves him Dormant and lands on the player camera.

Result: PlayMode suite 147/147 passed (includes `LiftTelephoneTests` L01–L02). No compile errors. The console shows only pre-existing shadow-atlas warnings and Unity AI "NoSubscription" messages.

A real-time Play Mode pass through the main menu's New Game:
- framing checked shot by shot;
- all 9 lines played;
- control returned at (0, 0.05, -11.5) with the camera at local zero, FOV 62, one camera and one listener.

### Also in this change (playtest fixes)

- **Ventilation drone removed:** `AudioManager` no longer starts the game-wide engine/computer hum. The channel stays for routing.
- **Looping music removed from gameplay:** the hotel bed played `ambient_horror_0`, a 22 s horror-music loop. It now plays `RoomTone_Dark_Loop_01`, a non-musical room tone, in the scene, `AudioHorrorConfig_Default`, `AudioSetupEditor` and `MarrowPointHotelBuilder`. `ambient_horror.wav` is out of the lobby zone pool.
- **Grandfather clock face:** the model's `_glass` slot rendered as an opaque copy of the wood texture and hid the dial. It is remapped to a transparent `MAT_GrandfatherClock_Glass`.
- **Reception desk:**
  - The old intro's brass flashlight and standing photo frame hung off the desk edge, so they are disabled.
  - The case notebook and the loose sheet stay.
- **Title card:** the title shot holds full black (`Shot.holdBlack`), so the scene no longer flashes before the hand-off.
- **Lift telephone:**
  - `LiftTelephone` is on the cabin's emergency telephone. A left click or Interact plays `Resources/Audio/Lift_Telephone_Voice.wav` from the start, in 3D, on the Voice bus, ducking the beds.
  - The clip was extracted from the user-supplied `voice.mp4`, then made mono and normalised to -3 dBFS peak.
  - Click-to-use is opt-in via `IClickInteractable`.
  - The interaction ray now skips the player's own colliders. It used to hit the player's capsule when looking down.
- **Blurry UI in the editor:** this was the Game view's "Low Resolution Aspect Ratios" option on a 175% display. It rendered at 901×453 and stretched 1.75×. It is turned off, and the Game view now renders at native size. This is an editor-only setting; builds were never affected.
