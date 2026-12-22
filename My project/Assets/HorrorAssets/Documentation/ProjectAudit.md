# Horror Layer: Project Audit

This audit was done before any horror-layer code was written. It records what already exists,
what the horror layer reuses, and the conflicts it has to respect. All paths are under
`Assets/_Project/` unless noted.

## Where things live

| Location | What |
|---|---|
| `D:\Unity-Game\Game-CA\My project` | The game. The only project Unity runs. |
| `Assets/HorrorAssets/` | Horror-layer content: audio, profiles, events and this documentation. |
| `D:\Unity-Game\My project\Downloaded Assets\HorrorAssets\` | Archive of each original download and its licence text. Nothing in the game references it. |

## Canon (unchanged)

`Documentation/StoryBible.md` is the canon:
- **Who:** Daniel Reyes returns to Marrow Point fifty years after he ran from Imogen's call.
- **Structure:** eight loops, then the attic.
- **The Observer:** his guilt, which breaks when looked at.
- **Endings:** Acceptance and Erosion.

The "memories" pillar uses only Imogen's existing material: the lori (her humming), the lobby phone
ringing three times, the wet walls of 4B, and her case notebook. There is no sister, and no new
dialogue or revelations.

## Existing systems

| Area | Files | Reused for |
|---|---|---|
| Scare director | `Scripts/Director/TensionDirector.cs`, `ScareEvent.cs`, `TensionDirectorConfig.cs`, `IDirectorIntegrations.cs` (bridges for audio, lighting, Observer, anomaly, loop), `TensionDirectorDebugOverlay.cs`; events in `ScriptableObjects/Director/Events/` (8 assets) | The horror director. It already has dread, loop gating, cooldowns, max occurrences, major-scare spacing, silence drop and an overlay. Extended, not duplicated. |
| Observer | `Scripts/Observer/ObserverAI.cs` (states Dormant, Watching, Lowered, Stalking, Chase, Vanish; `AppearAt`, `TriggerVanish`, `RequestDisappearance`, `TriggerObserverAppearance`), `ObserverVisionDetector`, `ObserverTeleportValidator`, `ObserverConfig`; finale control in `Scripts/Finale/ObserverFinaleController.cs` | Watcher presentations and its audio identity |
| Audio | `Scripts/Audio/AudioManager.cs` (`PlayPositionalClip`, `PlayPsychologicalCue`, Observer footsteps/breath/vanish, silence drop, room zones), `AudioHorrorConfig`, `RoomAmbienceZone` | Clip playback, zones, silence drops |
| Mixer and settings | `Resources/Audio/EndlessHallwayMixer.mixer` (Master > Ambience, Effects, Voice), `Scripts/Settings/SettingsManager.cs` (routes sources by name every 0.5 s and owns the volume sliders) | New groups go under these. Ducking must not fight the sliders. |
| Lighting | `Scripts/Lighting/LightingController.cs`, `LightFlickerController.cs` (`TriggerFlicker`, `RestoreImmediate`) | Haunting flickers and blackouts |
| Camera | `Scripts/Lighting/CameraHorrorController.cs` (`TriggerImpact`, `SetExternalShake`, fold pulse, dread post-processing) | Framing for jumpscares |
| Torch | `Scripts/Player/PlayerFlashlight.cs` (`SetOn`, `Toggle`, `Stutter`, `Recharge`) | Reveals and scripted flicker |
| Player | `Scripts/Player/FirstPersonController.cs`, `PlayerInteraction.cs` (raycast `IInteractable`) | Not modified |
| Doors | `Scripts/Interaction/InteractableDoor.cs` (`SetOpenState`) | Door hauntings |
| Elevator | `InteractableElevator.cs` (call/ride state machine, `OnStateChanged`, `JourneyProgress01`), `ElevatorButton.cs`, `ElevatorMotionEffects.cs` (shaft, dial needle, rumble) | Elevator events, without changing the button logic |
| Loop | `Scripts/Anomalies/LoopManager.cs` (decision zones at z <= 1.2 and z >= 61.8, `OnLoopStarted`), `AnomalyManager` with 20 anomalies, `SceneSnapshotRestorer` | Chapter = loop number. Hauntings stay out of anomaly territory. |
| Story | `Scripts/Story/ChapterCatalog.cs` (`Resources/Story/Chapters.asset`), `StoryHud.cs`, `CaseNotebook.cs` (`notebook_page_N` flags), `NotebookView.cs` | Chapter profiles, notebook-driven memories |
| Save | `Scripts/Progression/GameSession.cs` (story flags, checkpoint save), `SaveService.cs` | Scare history as story flags |
| Finale | `Scripts/Finale/FinaleManager.cs`, `FinaleStaircase.cs` (position checks, not triggers), `EpilogueController.cs`, `WetPortraitEffect.cs` | The ending is unchanged. Chapter 8 audio fades toward Acceptance. |

## Conflicts and rules

1. **Hauntings are transient.** The core rule is that each loop changes one thing, and if
   something differs the player goes back. So a haunting either:
   - is sound only; or
   - happens and reverts while the player can still see it; or
   - reverts before the player could compare it.

   Hauntings never use an object an active anomaly owns this loop.
2. **Anomaly look-alikes:**
   - ANOM_08 DistantFigure: a corridor figure. Haunting silhouettes always vanish; this anomaly stays put.
   - ANOM_04 ElevatorOpen: the elevator is never left open while idle by a haunting.
   - ANOM_09 MovingChair, ANOM_10 MissingFurniture: furniture hauntings revert.
   - ANOM_06 OpenRoomDoor: door hauntings always close again.
   - ANOM_18 Blackout: haunting light failures are local and brief.
3. **Existing PropMove and FoldHallway scares** dispatch into the anomaly bridge. They are
   audited in M2 and made transient where needed.
4. **Staircase:** no trigger colliders, no new colliders or event connections, and no visual change.
   No haunting runs at z > 61.8 (the go-on decision zone and the stairs).
5. **Imogen's notebook** never moves (Story Bible). Chapter 4 uses a different prop.
6. **The torch** stays reliable. `Stutter` is used only in scripted events.
7. **The elevator** keeps one controller and both buttons. Horror events listen to its state and
   never block a press beyond the existing busy rules.

## Tests at the start of this work

122 PlayMode tests, all passing (commit `d45c9a1`).
