# Unity 6 URP Integration Report

- **Unity Target Path:** `D:\Unity-Game\Game-CA\My project\Assets\_Project\Art\DownloadedAssets`
- **Total Verified Assets Integrated:** 1,612 files (3.10 GB)
- **Models Integrated:** 79 FBX models
- **Textures & HDRIs Integrated:** 934 files (OpenGL `+Y` normal maps only; `NormalDX` excluded)
- **Audio Integrated:** 596 files
- **URP Shaders Integrated:** 3 `.shader` files

## Integrated Breakdown by Category
| Unity Folder | Files | Size (MB) |
|---|---:|---:|
| `01_Environment` | 136 | 388.48 |
| `03_Furniture` | 249 | 709.53 |
| `04_Story_Props` | 253 | 504.39 |
| `05_Characters` | 14 | 17.11 |
| `07_Textures` | 163 | 1258.02 |
| `08_Audio` | 596 | 255.29 |
| `09_VFX` | 201 | 39.62 |

## Excluded From Unity Integration (Held Safely in External Library)
- `02_Elevator/Modular_Elevator_50_Models_FBX/` (50 FBXs): Held out until `spajx123c` confirms commercial license.
- `02_Elevator/GLB/old_ussr_elevator_entrance.glb` and all `.glb` files: Unverified license on some GLBs, and `com.unity.cloud.gltfast` is not installed.
- `06_Animations/` (22 Mixamo FBXs), `05_Characters/Additional_Characters/` (`PSX_Snatcher`, `X_Bot`), `08_Audio/Additional_Audio/`, `10_Additional_Assets/`: Marked `UNVERIFIED` pending explicit license verification.
- Non-Unity source formats (`.blend`, `.mtlx`, `.tres`, `.usdc`, `.rar`, `.zip`, `NormalDX`, `.unitypackage`).
