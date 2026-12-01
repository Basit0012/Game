# The Endless Hallway - Complete Asset Inventory

## Summary Counts (External Library)
- **Total Files (excluding `11_Documentation`):** 2,116 (6.12 GB)
- **3D Models (excluding `06_Animations`):** 203 (`161` FBX, `17` GLB, `1` GLTF, `0` OBJ, `24` BLEND)
- **Animation FBXs (`06_Animations/`):** 22
- **Textures (`07_Textures/` + model texture maps):** 768
- **Audio Files (`08_Audio/`):** 605
- **VFX Assets (`09_VFX/`):** 203 (`195` particle sprites/files, `5` 2K HDRIs, `3` URP `.shader` files)
- **Elevator Collection (`02_Elevator/`):** 50 FBX models (`001_...` to `050_...`) + `old_ussr_elevator_entrance.glb`

## Category Breakdown (`TheEndlessHallway_AssetLibrary/`)
| Category | Files | Size (MB) | Key Formats |
|---|---:|---:|---|
| `.` | 0 | 0.00 |  |
| `01_Environment` | 140 | 415.35 | .png:48, .jpg:42, .exr:29, .fbx:17, .glb:3 |
| `02_Elevator` | 51 | 1655.89 | .fbx:50, .glb:1 |
| `03_Furniture` | 257 | 845.82 | .exr:83, .jpg:60, .png:60, .fbx:43, .glb:4 |
| `04_Story_Props` | 256 | 524.34 | .png:167, .jpg:32, .exr:31, .fbx:18, .jpeg:5 |
| `05_Characters` | 17 | 25.58 | .jpeg:12, .png:2, .fbx:2, .glb:1 |
| `06_Animations` | 22 | 195.96 | .fbx:22 |
| `07_Textures` | 256 | 1596.34 | .png:176, .blend:19, .mtlx:18, .tres:18, .usdc:18 |
| `08_Audio` | 614 | 257.05 | .ogg:421, .wav:173, .url:8, .mp3:5, .txt:4 |
| `09_VFX` | 204 | 44.89 | .png:193, .hdr:5, .shader:3, .md:1, .txt:1 |
| `10_Additional_Assets` | 299 | 707.33 | .meta:139, .fbx:31, .asset:21, .mat:21, .cs:19 |

## GLB vs FBX Separation
- Every `.glb` asset is stored under a dedicated `GLB/` subfolder inside its category (`01_Environment/GLB/`, `02_Elevator/GLB/`, `03_Furniture/GLB/`, `04_Story_Props/GLB/`, `05_Characters/Additional_Characters/PSX_Snatcher/GLB/`, `10_Additional_Assets/Original_Backrooms/GLB/`, `10_Additional_Assets/GLB/`).
- All `.fbx` models, `06_Animations/`, `07_Textures/`, `08_Audio/`, and `09_VFX/` are separated into their respective folders.
