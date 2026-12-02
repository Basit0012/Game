# Main Menu UI Redesign and Interaction Fix Report - The Endless Hallway

## 1. Root Causes Found During Inspection

1. **Legacy IMGUI Only (`OnGUI`), No uGUI Canvas or `EventSystem` (`EVENTSYSTEMS=0`)**:
   - `MainMenuController.cs` rendered a left-aligned `OnGUI()` box with raw `GUILayout.Button` controls and `LegacyRuntime.ttf` styling, with no Unity `Canvas`, `CanvasScaler`, `GraphicRaycaster`, `CanvasGroup`, or selectable `Button` transitions.
   - `Hotel_MarrowPoint.unity` contained no `EventSystem` or `InputSystemUIInputModule` (`EVENTSYSTEMS=0`).
2. **Startup Cursor-Lock and Movement-Lock Race**:
   - `FirstPersonController.Start()` unconditionally executed `LockCursor(true)` at default script execution order `0`, locking and hiding the pointer (`CursorLockMode.Locked`, `Cursor.visible = false`) after `MainMenuController.Start()`.
   - `FinaleManager.Initialize()` during startup unconditionally ran `playerController?.SetMovementLocked(false)` and `playerInteraction?.SetInteractionEnabled(true)`, unlocking movement and interaction while the Main Menu was active.

## 2. Main Menu Redesign

- **Layout and Responsive Scaling (`MainMenuCanvas`)**:
  - Added an active-managed uGUI `Canvas` (`ScreenSpaceOverlay`, `sortingOrder = 40`, above `PlayerHUD` at `0` and below `CinematicIntroDirector`'s overlay at `50`) with `GraphicRaycaster` (`blockingObjects = None`, `ignoreReversedGraphics = true`), `CanvasGroup`, and `CanvasScaler` (`ScaleWithScreenSize`, `1920x1080`, `MatchWidthOrHeight = 0.5`).
  - Centered `MenuPanel` (`anchorMin/Max = (0.5, 0.5)`, `pivot = (0.5, 0.5)`, `anchoredPosition = (0, 0)`, `sizeDelta = (660, 476)`) framed by a subtle perimeter `MenuVignette` (`raycastTarget = false`) so the 1974 Marrow Point exterior, streetlamp, wet puddles, and fourth-floor `4B` window remain visible around the card.
- **Typography and Restraint (`Assets/_Project/Fonts/`)**:
  - Imported SIL OFL 1.1 static fonts into `Assets/_Project/Fonts/`:
    - Display title font: `Marcellus-Regular.ttf` (`THE ENDLESS HALLWAY`, ivory `#EFE8D6`)
    - Editorial serif subtitle font: `CrimsonText-Regular.ttf` (`Marrow Point Residences | October 1974`, muted brass-ivory `#BFA986`)
    - Clean UI buttons and captions: `Lato-SemiBold.ttf` (`NEW GAME`, `ENTER LOBBY`, `QUIT`, eyebrow label) and `Lato-Regular.ttf` (`Escape skips the opening sequence`)
- **Buttons and Tactile Feedback (`MenuButtonVisual.cs`)**:
  - Implemented dark charcoal fills (`#151312`), thin aged-brass borders (`UI_MenuBrassBorder.png`, 9-sliced), crisp ivory labels, smooth `unscaledDeltaTime` hover brightness + side brass ticks, darker recessed pressed state with `-1.5px` label settle, and explicit vertical navigation across all three buttons.
  - Wired a dedicated 2D UI `AudioSource` (`MainMenu_UIAudio`) reusing existing `Assets/_Project/Art/DownloadedAssets/08_Audio/Elevator/Kenney_Interface_Sounds/Audio/` assets (`tick_002.ogg` on hover, `click_003.ogg` on click).

## 3. Interaction and Cursor Fixes

- **Single `EventSystem` + `InputSystemUIInputModule`**:
  - Added a single `EventSystem` under `--- SYSTEMS ---/EventSystem` wired to `Assets/InputSystem_Actions.inputactions` (`UI/Point`, `UI/Click`, `UI/RightClick`, `UI/MiddleClick`, `UI/ScrollWheel`, `UI/Navigate`, `UI/Submit`, `UI/Cancel`), preventing duplicate `EventSystem` creation.
- **Zero Raycast Blocking**:
  - Non-interactive backdrop, borders, dividers, ticks, and text elements have `raycastTarget = false`; only the 3 button fill plates are raycast targets.
  - When the menu closes (`StartNewGame` or `ContinueOrEnterLobby`), `MainMenuCanvasGroup` sets `alpha = 0`, `interactable = false`, `blocksRaycasts = false`, and disables `MainMenuCanvas` cleanly.
- **Startup Execution & Cursor Guarantees**:
  - Applied `[DefaultExecutionOrder(-20)]` on `MainMenuController`, guarded `FirstPersonController.Start()` (`if (!ExternalPauseActive && !MovementLocked) LockCursor(true);`), and guarded `FinaleManager.Initialize()` (`if (!MainMenuController.IsAnyMenuOpen && !CinematicIntroDirector.IsAnyIntroPlaying)`).
  - Enforced `Cursor.lockState = CursorLockMode.None` and `Cursor.visible = true` while `MainMenuController` is open, and restored `Cursor.lockState = CursorLockMode.Locked` and `Cursor.visible = false` when gameplay begins.

## 4. Files Changed

- [MainMenuController.cs](file:///D:/Unity-Game/Game-CA/My%20project/Assets/_Project/Scripts/Cinematics/MainMenuController.cs)
- [MenuButtonVisual.cs](file:///D:/Unity-Game/Game-CA/My%20project/Assets/_Project/Scripts/Cinematics/MenuButtonVisual.cs)
- [FirstPersonController.cs](file:///D:/Unity-Game/Game-CA/My%20project/Assets/_Project/Scripts/Player/FirstPersonController.cs)
- [FinaleManager.cs](file:///D:/Unity-Game/Game-CA/My%20project/Assets/_Project/Scripts/Finale/FinaleManager.cs)
- [MainMenuSetupHelper.cs](file:///D:/Unity-Game/Game-CA/My%20project/Assets/_Project/Editor/MainMenuSetupHelper.cs)
- [OpeningCinematicSetupEditor.cs](file:///D:/Unity-Game/Game-CA/My%20project/Assets/_Project/Editor/OpeningCinematicSetupEditor.cs)
- [EndlessHallway.Editor.asmdef](file:///D:/Unity-Game/Game-CA/My%20project/Assets/_Project/Editor/EndlessHallway.Editor.asmdef)
- [OpeningCinematicTests.cs](file:///D:/Unity-Game/Game-CA/My%20project/Assets/_Project/Tests/PlayMode/OpeningCinematicTests.cs)
- [Hotel_MarrowPoint.unity](file:///D:/Unity-Game/Game-CA/My%20project/Assets/_Project/Scenes/Hotel_MarrowPoint.unity)
- Fonts & Sprites: `Assets/_Project/Fonts/` (`Marcellus-Regular.ttf`, `CrimsonText-Regular.ttf`, `Lato-SemiBold.ttf`, `Lato-Regular.ttf`, `OFL.txt` licenses) and `Assets/_Project/Art/Cinematics/Opening/UI/` (`UI_MenuVignette.png`, `UI_MenuPanelPlate.png`, `UI_MenuBrassBorder.png`)

## 5. Verification Results

- **Compile & Scene Check**: `0` compiler errors, `0` console errors, `0` console warnings after final script edits and scene save (`CANVASES=2`: `MainMenuCanvas` `sort=40` + `PlayerHUD` `sort=0`; `EVENTSYSTEMS=1` with `InputSystemUIInputModule` enabled).
- **Visual & Resolution Verification (Unity Game View)**:
  - Verified centered card framing, typography clarity, button borders, and hover transitions at `1920x1080`, `1600x900`, and `1280x720`.
  - Verified live Play Mode startup locks player movement (`fpcLocked=True`) and keeps pointer unlocked/visible (`CursorLockMode.None`, `Cursor.visible = true`), while triggering `ENTER LOBBY` locks cursor (`CursorLockMode.Locked`), hides cursor, unlocks movement (`fpcLocked=False`), restores HUD crosshair, and places player in Loop 1.
- **Full PlayMode Regression Suite (`HotelPlayModeTests`)**:
  - **`78 / 78` tests passed** in `56.67s` (`0` failed, `0` skipped, `0` inconclusive), including `OpeningCinematicTests` (`O01..O06`) verifying actual `InputSystem` Mouse pointer movement, `GraphicRaycaster` unobstructed hit on centered button plates, hover/pressed state transitions, `NEW GAME` click launching `CinematicIntroDirector`, `ENTER LOBBY` click launching Loop 1 directly, and `Escape` skip restoring full player controls.
