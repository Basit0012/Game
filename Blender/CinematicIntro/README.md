# The Endless Hallway — standalone cinematic intro

This folder contains an integration-ready Unity component for a 70–80 second opening. It is kept separate from the main Unity project so it can be reviewed and integrated later. It does not edit, remove, or replace any main-project files.

## Package contents

- `Assets/EndlessHallway/CinematicIntro/CinematicIntroDirector.cs` — camera movement, timed audio cues, narration playback, restrained corridor-light flicker, black fades, title reveal, Escape skip, and cleanup.
- `PHASE_6_CINEMATIC_INTRO_REPORT.md` — implementation notes, integration checklist, and verification limits.

The controller depends only on Unity, the Input System, and Unity UI. It intentionally does not compile against the game's manager classes. Hook `On Finished` to the existing game-start flow when integrating.

## Beat sheet (90-second ceiling)

| Time | Image / camera | Sound and narration |
|---|---|---|
| 0–2.5 s | Full black | Wind bed begins under a low building rumble. |
| 2.5–15 s | Exterior wide to entrance detail | Slow forward track. Reveal the physical “Marrow Point Residences” sign and “1974” in the environment. |
| 15–30 s | Lobby track, ending on the vintage elevator | Fluorescent buzz, relay clicks, elevator motor and one distant metal groan. Hold on the doors. |
| 30–50 s | Evidence close-ups, then Imogen entering frame | Begin the narration here. Use the clipboard / incident-report props and a Daniel Reyes photograph already in the project. Paper and cloth sounds stay quiet under the voice. |
| 50–70 s | Long corridor push | Show room numbers. Flicker existing corridor fixtures after the camera is committed to the move. If available, show the Observer briefly at the far end, backlit and face hidden. Thin the ambience toward silence. |
| 70–78 s | Full black, then title | One distant elevator impact, a short silence, restrained “THE ENDLESS HALLWAY” title. |
| 78–80 s | Fade to the playable lobby view | Restore camera, gameplay behaviours, lights, and audio source. |

## Integration

1. Copy the `Assets/EndlessHallway/CinematicIntro` folder into the Unity project's `Assets` directory. Unity will import the script and its `.meta` file.
2. Open `Hotel_MarrowPoint`. Add `CinematicIntroDirector` to a scene object that persists through the intro, or to the player root.
3. Assign the existing player camera. Create four empty camera anchors in the scene and place them for the exterior, lobby/elevator, evidence, and corridor shots. The director glides from its starting camera pose through the anchors in order.
4. For the exterior beat, provide an exterior view/entrance anchor. If the current scene has no exterior facade, author that environment separately before integrating; the controller does not invent a replacement building.
5. Add the existing player input/movement and interaction behaviours to `Gameplay Behaviours To Disable`. The component remembers which were enabled and restores those exact states on finish or skip.
6. Assign one cinematic `AudioSource`, then add the existing ambience, elevator, paper, footsteps, and metallic clips to `Audio Cues` in ascending timestamp order. Assign a recorded narration clip to `Narration`; narration starts at 30 seconds. The source is stopped on skip/finish.
7. Add the existing corridor fluorescent lights to the corridor shot's flicker list. Their saved intensities are restored after the sequence.
8. Connect `On Finished` to the existing game-start action only if the project's startup settings have been changed so gameplay does not already start during the intro. Otherwise leave it empty and let the existing first-loop startup continue behind the locked player.
9. Start from the game's normal new-game entry point. The sequence starts automatically; Escape skips it. Reloading the scene creates a fresh director and replays it.

## Inspector timing

Default shot durations are 15 seconds each and the title enters at 70 seconds. Set the shot durations to fit the anchors and keep the title entry at 70 seconds. Cue timestamps are absolute seconds from `Play()`. Use the existing `AudioManager` and audio assets for normal gameplay; this component only plays the explicitly assigned intro cues and narration.
