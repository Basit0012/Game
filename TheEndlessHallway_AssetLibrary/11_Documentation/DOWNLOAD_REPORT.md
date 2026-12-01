# The Endless Hallway - Download Report

- **Total Files in External Library:** 1778 (5.08 GB)
- **Total Files Integrated into Unity (`Assets/_Project/Art/DownloadedAssets/`):** 1606 (3.07 GB)
- **Zero-Byte / Corrupt Archives:** 0 (all ZIP/RAR archives verified before extraction).

## Successes
- **Modular Elevator & Lobby 3D Props (50 FBX models):** Located on itch.io (after Sketchfab returned 0 results), downloaded 1.5 GB archive, verified all 50 FBX files (`bad file: None`).
- **Poly Haven CC0 Models:** 64 of 65 downloaded cleanly at 2K FBX + textures (`Sofa_03` returned HTTP 404 on Poly Haven API).
- **Poly Haven CC0 Textures & HDRIs:** 14 of 14 texture sets + 5 of 5 HDRIs downloaded cleanly.
- **ambientCG CC0 PBR Materials:** 18 of 18 2K-PNG material archives downloaded and extracted cleanly.
- **Sketchfab CC0/CC-BY Models:** 22 models downloaded cleanly via authenticated Chrome session (`creative.basitx`), all nested `.zip`/`.rar` archives extracted.
- **Kenney CC0 Packs:** 5 of 5 packs downloaded and extracted cleanly via `curl`.
- **OpenGameArt CC0 Audio:** 14 packs downloaded cleanly.

## Failures / Skipped Items
- `Sofa_03` (Poly Haven): HTTP 404 Not Found (replaced by `Sofa_01`, `ArmChair_01`, `mid_century_lounge_chair`).
- `Fantozzi's Footsteps` & `Door Open, Door Close Set` (OpenGameArt): Page HTML did not contain direct `.ogg`/`.wav` file links matching the scraper pattern (covered by `Kenney_RPG_Audio`, `OGA_Wood_Stone_Steps`, `OGA_Old_Elevator_Door`).
- `Freesound.org` & `Mixamo.com`: Require user authentication (see `MISSING_ASSETS.md`).
