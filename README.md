# The Endless Hallway

A first-person psychological horror game made in Unity 6 and C#. You walk the same hotel corridor eight times. Each time, the building may have changed one thing.

[![The Observer charging down the hotel corridor](docs/the-endless-hallway.gif)](docs/the-endless-hallway-gameplay.mp4)

**[Watch the 55-second gameplay video](docs/the-endless-hallway-gameplay.mp4)**. A script plays this run, and the Observer's scares are triggered on cue so they fit in a short clip.

## How it plays

Daniel Reyes returns to Marrow Point Residences, fifty years after the night he ran from it. In each loop, you walk the corridor and look for a change:

- **Something changed?** Go back, using the plaque at the corridor entrance.
- **Nothing changed?** Go on, by riding the elevator up.

A wrong choice sends you back to Loop 1, and the game tells you what you missed. Clear all eight loops to reach the attic and one of two endings.

You're also being followed. The Observer vanishes when you look straight at it.

![Marrow Point Residences in the rain](docs/screenshots/exterior.png)

| | |
|---|---|
| ![First-person view of the lobby with the flashlight](docs/screenshots/lobby.png) | ![Elevator and noticeboard](docs/screenshots/elevator.png) |
| ![The Observer in the corridor](docs/screenshots/observer.png) | ![The attic, with the lantern and the ledger](docs/screenshots/attic.png) |

![Main menu](docs/screenshots/main-menu.png)

## Controls

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Move | WASD or arrow keys | Left stick |
| Look | Mouse | Right stick |
| Sprint | Left Shift | Left stick press |
| Crouch | C | East button |
| Jump | Space | South button |
| Interact | E | North button |
| Flashlight | F | Left shoulder |
| Pause, or skip the intro | Esc | Start (skips the intro) |

## Main systems

All game code is in [`My project/Assets/_Project/Scripts`](My%20project/Assets/_Project/Scripts).

| System | What it does | Folder |
|---|---|---|
| Loops and anomalies | Runs the eight loops and picks each change from ScriptableObject definitions. Every change is fully undone before the next loop. | `Anomalies` |
| Observer AI | A six-state machine: dormant, watching, lowered, stalking, chase and vanish. It uses camera-frustum and raycast checks to know whether you can see it. | `Observer` |
| Tension director | Tracks a dread level and schedules scares by weight, cooldown and context. Scares are blocked during story moments and elevator rides. | `Director`, `Horror` |
| Saving | Versioned JSON checkpoints with a backup file, so a damaged save can be recovered. | `Progression` |
| Player | First-person movement with a visible body, flashlight and footsteps that vary by surface. | `Player` |
| Interaction | Doors, elevator, telephone and items you can inspect, built on shared interfaces. | `Interaction` |
| Story and finale | Chapter cards, a case notebook, the attic sequence, two endings and an epilogue. | `Story`, `Finale` |
| Intro | A cinematic of about 110 seconds, driven by code, that ends exactly on the player's camera. | `Cinematics` |

## Run it

There is no downloadable build yet, so you need the Unity Editor.

1. Install **Unity 6000.3.10f1** through Unity Hub.
2. Clone the working branch. The repository is large (over 3 GB with full history), so a shallow clone is faster:

   ```
   git clone --depth 1 -b feat/production-vertical-slice https://github.com/Basit0012/Game.git
   ```

3. In Unity Hub, add the `My project` folder inside the clone.
4. Open `Assets/_Project/Scenes/Hotel_MarrowPoint.unity` and press Play.

## Tests

The project has 147 automated PlayMode tests covering the loops, Observer, scares, saving, elevator, menus, intro and endings. The last full run, on 22 December 2026, passed 147 of 147.

To run them, open **Window > General > Test Runner**, choose **PlayMode** and select **Run All**.

## Built with

- Unity 6, Universal Render Pipeline, C#
- Input System, AI Navigation, Unity Test Framework
- Blender for the hotel exterior, corridor, doors, elevator and props

## Status

In development. The full story, from the opening to both endings, is implemented. Next steps are a downloadable build and in-game credits.

## Credits

Made by [Md Abdul Basit](https://github.com/Basit0012) as a solo project, with AI coding assistance from Claude Code. The intro narration is AI-generated with Gemini text-to-speech.

The game uses third-party models, textures, animations and sounds:

- Old Wall Telephone (20th-century) by Webster3D, CC BY 4.0
- Modular Corridor by CMiskowicz, CC BY 4.0
- Victorian Curtain by GameDevMoot, CC BY 4.0
- Corridor Hotel by helyxsilveira, CC BY 4.0
- CC0 assets from Poly Haven, ambientCG, Kenney and OpenGameArt contributors
- Sound effects from Mixkit, and character animations from Adobe Mixamo

Some sources are still being confirmed. The full record is in [AssetSources.md](My%20project/Assets/HorrorAssets/Documentation/AssetSources.md). Third-party assets stay under their own licences.

## More games by me

- [Magma Ridge](https://github.com/Basit0012/Magma-Ridge-Off-Road-Simulator): off-road driving with four-wheel-drive physics
- [Relic Dash](https://github.com/Basit0012/Game-Navmesh): collect relics while avoiding a NavMesh enemy

## Contact

I am open to Unity internships and junior roles, remote or on-site: [LinkedIn](https://www.linkedin.com/in/md-abdul-basit18/) · [Email](mailto:basitworks144@gmail.com)
