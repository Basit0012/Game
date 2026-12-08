# The Endless Hallway — Project Audit & Production Architecture

Status: **Phase 1 (audit) complete. Phase 2 (architecture) proposed. Nothing in this plan is built yet unless marked "exists".**
Date: 2026-12-08 · Branch: `feat/milestone-2-hotel-environment` · Unity 6000.3.10f1 · URP

---

## 1. What the game already is

The project is not a prototype corridor. It is a mostly complete **Exit 8–style anomaly loop game with a P.T.-style finale**:

- **Setting:** Marrow Point Residences, 1974. A lobby, a 60 m corridor (rooms 210/212/214/216), a Soviet-era elevator, a sixteen-step staircase, an attic, and an apartment-hallway epilogue. All of it is in one scene: `Hotel_MarrowPoint.unity`.
- **Story (exists, `STORY_PROLOGUE.md` plus the `OpeningStory` asset):** Daniel Reyes left his wife, investigator Imogen Hale, behind in room 4B during a storm in 1974. He returns fifty years later. The Observer is his own guilt. Aurelio Marrow's ledger holds the names of people who never left.
- **Core loop (exists):** walk the corridor and judge whether *something is different*. GO BACK if it is, GO ON if it isn't. Clearing 8 correct loops unlocks the attic. A wrong decision resets the brass counter to 1 and escalates the consequences (bruise, 12th pin, "Second subject: I. Hale").
- **Finale (exists):** stairs with the Observer climbing behind you, a wet portrait, the ledger, the face reveal ("Dan."), and two endings: **Acceptance** (burn the ledger) and **Erosion** (leave him). Then the epilogue (4B → 4C) and back to Loop 1.

This identity already matches what the prompt asks for: one familiar hallway that becomes unfamiliar, observation as the mechanic, the Observer as guilt, and an ending built on acceptance. **The right move is to finish and deepen this game, not replace it.**

---

## 2. Audit — the real state of each system

Basis: 86/86 PlayMode tests passing and visual checks in this session.

| Area | State | Notes |
|---|---|---|
| First-person controller | **Working** | Sprint, crouch, jump, bob, landing dip, look smoothing. Full body and hand-held flashlight added this milestone. |
| Interaction (`IInteractable`, doors, elevator, inspect) | **Working** | One consistent interface. |
| Loop + anomalies (8 loops, 20 anomalies, snapshot restore) | **Working** | Data-driven `AnomalyDefinition` SOs. At least 30% of loops are genuinely "nothing is different". Cooldowns and exclusions are in place. |
| Tension Director (dread 0–100, `ScareEvent` SOs) | **Working** | Schedules scares with the Director's permission. |
| Observer AI (Dormant/Watching/Lowered/Stalking/Chase/Vanish) | **Working** | Vanishes when looked at. Attic finale control. |
| Audio (layers, silence drops, zones, footsteps) | **Working** | **No `AudioMixer`**, so volume settings have nothing to drive. |
| Lighting/camera horror (flicker, blackout, dread FOV/volume) | **Working** | |
| Finale + endings + epilogue | **Working** | Saves only the *ending record* (`marrow_point_finale.json`). |
| Opening prologue (text pages, lullaby, skip) | **Working** | |
| Main menu (uGUI) | **Partial** | "Continue" does **not** load anything: it drops you into Loop 1. |
| Pause menu | **Partial** | IMGUI (`OnGUI`) buttons that don't match the menu's look. No settings, checkpoint or chapter restart. |
| Save / continue / checkpoints | **Missing** | Loop progress is lost when you quit. No checkpoint restore. |
| Settings (volume, sensitivity, graphics, resolution, fullscreen) | **Missing** | `FirstPersonController.LookSensitivity` already exists to hook into. |
| Subtitles for voice lines / whispers | **Missing** | Story lines are partly Hindi/Urdu. Subtitles are needed for clarity and accessibility. |
| Credits + asset licence record (`CREDITS.md`) | **Missing** | The plan document already lists this as a release requirement. |
| Chapter / objective presentation | **Missing** | Loops have no titles and no subtle objective line. |
| Build settings | **Broken** | `Assets/Scenes/SampleScene.unity` is build scene 0, so a player build would open an empty template scene. |
| Animations for the body | **Partial** | No dedicated idle, run, jump or land clips (procedural stand-ins). |

**Duplicated / redundant:** no duplicate controllers, cameras or input listeners were found. There are 16 editor "setup" builders, one per phase. They are idempotent and the scene was built from them, so they can be kept as tools. They shouldn't be consolidated now because that would risk the scene.

**Remove / fix:**
- Remove `SampleScene` from the build list.
- Replace the IMGUI pause menu with uGUI.
- Make "Continue" real.

---

## 3. Architecture — existing systems mapped onto the layers

```
GAME EXPERIENCE   MainMenuController* · PauseMenu (uGUI, NEW) · SettingsMenu (NEW) · Credits (NEW)
PROGRESSION       GameSession (NEW, thin) ── LoopManager (= chapters) · FinaleManager
                  SaveService (NEW; absorbs FinaleSaveSystem) · checkpoints = loop starts + finale stages
GAMEPLAY          FirstPersonController · FirstPersonBody · PlayerFlashlight · PlayerInteraction
                  InteractableDoor/Elevator · InspectableProp · LoopDecisionInteractable
HORROR            AnomalyManager (+20 AnomalyDefinition SOs) · ObserverAI · TensionDirector
                  LightingController · CameraHorrorController · AudioManager (+AudioMixer, NEW)
PRESENTATION      CinematicIntroDirector/OpeningStory · FinaleUI · EpilogueController
                  ChapterCard + ObjectiveLine + Subtitles (NEW, one small HUD script)
FOUNDATION        Input System project-wide actions · ScriptableObject configs · PlayMode tests
```
`*` = exists but needs changes.

### Design decisions

- **Chapters = loops, not new levels.** The 8 loops plus the attic and the epilogue *are* the chapter structure. Each loop gets a title card, such as "LOOP 3 — THE FIRST VOICE". The story content assigned to a loop is deterministic, so story beats never depend on the random anomaly roll. Random anomalies stay random, but only fill the remaining loops.
- **Checkpoint = start of the current loop** (plus "finale entered" and "ending choice"). This matches the game's own rules: restarting a loop is what the hallway does. The save holds:
  - loop number and failure tier;
  - discovered clues and story flags;
  - the finale stage;
  - endings seen.

  The save never holds transient anomaly or animation state. Anomalies are re-rolled or re-applied deterministically from the loop's definition when it loads.
- **`SaveService`:** versioned JSON with an atomic write (pattern copied from the already-tested `FinaleSaveSystem`), corruption fallback and a migration hook. It writes one file: `endless_hallway_save.json`.
- **`GameSession`:** a thin coordinator, not a new "GameManager god class". It owns New Game, Continue, Restart Checkpoint and Restart Chapter, and calls the existing `LoopManager.BeginLoop`, `FinaleManager` and `CinematicIntroDirector` APIs.
- **No new managers that duplicate existing ones.** No Mission/Interaction/Observer/Audio manager is added because they already exist under other names.
- **Not adding:**
  - a sanity meter (the Tension Director already models dread);
  - combat;
  - collectibles beyond story clues;
  - flashlight battery gameplay (the original plan freezes it for v1.1; it stays switched off).

### Environment purposes

| Space | Purpose | Verdict |
|---|---|---|
| Lobby + noticeboard + reception | Baseline "normal"; holds the rules and the clue surfaces (pins, incident report) | Keep: core |
| Corridor (210–216), elevator | The hallway: where you observe and decide | Keep: core |
| Rooms 210–216 | Hosts for anomalies and clues | Keep, but give each room one story object (see §5) |
| Staircase + attic | The climax, where you confront the ledger and the Observer | Keep: already story-critical |
| Epilogue apartment (4B → 4C) | The return to calm, then the cycle restarts | Keep |
| `SampleScene` | None | Remove from build |

---

## 4. Vertical slice (Phase 3 target)

The slice is playable end to end and covers:

1. Main menu → **New Game** → prologue.
2. Loop 1 with a title card and a subtle objective line.
3. One deterministic story anomaly with a clue that is saved when discovered.
4. One Observer encounter.
5. Checkpoint at the start of the loop.
6. Quit to menu → **Continue** restores the right loop with the clue still discovered.
7. Pause → Restart Checkpoint.
8. uGUI settings (volume through an AudioMixer, mouse sensitivity, fullscreen/resolution, subtitles on/off).

Each step gets a PlayMode test and a manual play check.

### Slice progress

| Step | Status |
|---|---|
| 5. Loop-start checkpoint | **Done.** `Scripts/Progression/` — `SaveService` (versioned JSON, temp-file write, `.bak` fallback, migration hook) and `GameSession` (auto-installed next to `LoopManager`). Saves on every loop start and on the attic unlock; ignores the automatic Loop 1 behind the menu. Tests: `SaveCheckpointTests` S01–S03, S06. |
| 6. Continue | **Done** for loop, failure scars and attic state. The menu's second button reads CONTINUE when a save exists, ENTER LOBBY otherwise. Clue flags are stored (`storyFlags`) but nothing sets them yet; that comes with step 3. Tests: S04, S07. |
| 7. Restart Checkpoint | **Done** in the current IMGUI pause menu. Test: S05. |
| Build settings | **Fixed.** Only `Hotel_MarrowPoint` is in the build. |
| 8. Settings | **Done.** `Resources/Audio/EndlessHallwayMixer.mixer` (Master → Ambience, Effects, Voice; exposed `AmbienceVolume`, `EffectsVolume`, `VoiceVolume`), built by *Endless Hallway > Setup Audio Mixer*. `Scripts/Settings/SettingsManager` persists `settings.json` and applies master (AudioListener), bus volumes, mouse sensitivity, invert Y, head bob, window mode and resolution (build only), subtitles flag. `Scripts/UI/SettingsMenuView` is the shared screen. Pause menu is now uGUI (Resume, Restart Checkpoint, Settings, Quit to Main Menu, Quit Game). Main menu has a SETTINGS button. Tests: `SettingsMenuTests` T01–T07. Voice has a bus but no slider until voice lines exist; the subtitles flag is stored but nothing displays subtitles yet. |
| 2. Title card and objective | **Done.** `Scripts/UI/StoryHud` (auto-installed beside `LoopManager`): chapter card on each loop start (Chapter I says AGAIN after a mistake), the attic as Chapter IX, a top-left objective line that follows loops and finale stages, and a subtitle line. Text lives in `Resources/Story/Chapters.asset` (`ChapterCatalog`, editable in the Inspector; *Endless Hallway > Create Chapter Catalog*). Tests: `StoryHudTests` H01–H06. |
| Subtitles | **Done** as a display. Daniel's arrival lines are narration and always show; `SubtitleKind.Speech` lines obey the Subtitles setting. There are no recorded voice lines yet, so nothing uses Speech in play. |
| 3. Saved story clue | **Done.** Imogen's case notebook: the open binder already on the lobby reception desk (`__EvidUpgrade_Binder`) gets `Scripts/Story/CaseNotebook` and a collider (*Endless Hallway > Setup Case Notebook*). It looks the same in every loop, so it is never an anomaly; in loop N it opens on page N. Reading saves `notebook_page_N` at once; Continue keeps the pages, New Game clears them. NOTES in the pause menu rereads found pages (`Scripts/UI/NotebookView`). Canon in `Documentation/StoryBible.md`. Tests: `CaseNotebookTests` N01–N06. |
| 1, 4 | Partly covered by the work above; a full manual playthrough of the slice is still to do. |

## 5. Milestone order after the slice

1. **Story pass:** a deterministic story beat per loop (title, one clue, one audio line with subtitle). The clue text is written into `StoryBible.md`.
2. **Presentation:**
   - credits screen and `CREDITS.md` licence record;
   - pause menu brought into the main menu's look;
   - lighting progression per loop (warm → cold → emergency → calm in the epilogue).
3. **Body animations:** idle, run, jump and land clips. This needs your permission to download a CC0 library.
4. **Release QA:** build settings fixed, full playthrough of both endings, a Continue test after closing the game, and a Windows build.

---

## 6. Decisions that need the owner

1. **Story canon.** The newer master prompt defines a different backstory: an unnamed protagonist, a younger sister, an apartment fire, and 8 chapters with a single ending. That **conflicts** with the existing, implemented canon: Daniel/Imogen, Marrow Point, the ledger, and two endings, which are already built into the scene, anomalies, finale and tests. Adopting the sister/fire story means rewriting the prologue, the clue text, the finale meaning and the endings.
2. **Git.** The current branch has a large amount of uncommitted work (set dressing, re-bake, full body, flashlight). It should be committed before production work starts, and each milestone should then be committed on its own branch.
