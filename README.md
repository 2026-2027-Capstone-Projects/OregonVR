# Oregon Garden VR

A virtual reality experience of the Oregon Garden, built in Unity. Real vegetation is captured with photos and video, reconstructed into 3D with Gaussian Splatting, and placed into a walkable virtual garden.

Capstone Project 40, Oregon State University. Partner: Dr. Raffaele De Amicis.

## Quickstart (from a clean clone)

**Current state:** the repository contains a Unity starter scene (`GetStarted_Scene`), two prototypes (`Assets/SwathiPrototype/`: desktop garden with plant identification and a day/night cycle; `Assets/ShreyaPrototype/`: VR forest scene with plant information panels and a quiz station), and six automated tests. No Gaussian splat asset is in a scene yet, and nothing has been tested on a headset (see [docs/design.md §5.2](docs/design.md)).

### Prerequisites

- [Unity Hub](https://unity.com/download)
- Unity Editor **6000.6.6f1** (Unity Hub → Installs → Install Editor → Archive, if it is not listed)
- Git (Unity uses it to download the Gaussian Splatting package from GitHub)
- An internet connection for the first import (Unity downloads the XR, glTFast and Gaussian Splatting packages)

### Steps

1. Clone the repository:
   ```bash
   git clone https://github.com/2026-2027-Capstone-Projects/OregonVR.git
   ```
2. Open Unity Hub → **Add** → **Add project from disk** → select the `OregonVR` folder.
3. Open the project with Unity **6000.6.6f1**. The first import takes several minutes while packages download. (A one-time "URP Global Settings Asset has been created" warning is normal.)
4. In the Project window, open `Assets/Scenes/GetStarted_Scene.unity` and press **Play**. The scene runs with no red errors in the Console.
5. Run the tests: **Window → General → Test Runner → EditMode → Run All**. All six tests pass (`TestCI`, `DayNightCycleTests`, `TreeInteractionTests`).

On macOS, Unity's menus (Window, Assets, …) are in the menu bar at the top of the screen, not inside the editor window.

### Troubleshooting

- *"Project was made with a different version of Unity"* — install 6000.6.6f1 exactly; other versions may upgrade the project.
- *Test Runner shows "No tests to show"* — click the editor window, press Cmd/Ctrl + R to refresh, and wait for compilation to finish.
- *Package Manager error for `org.nesnausk.gaussian-splatting`* — Git is not installed or not on your PATH; install Git and reopen the project.

## Continuous Integration

GitHub Actions (`.github/workflows/blank.yml`) runs the Unity EditMode tests on every pull request to `main`, then builds an Android APK for the Meta Quest (downloadable from the run's **Artifacts**). A pull request cannot merge unless the **Unity Edit Mode Tests** check passes and a teammate approves it. The APK does not yet start in VR mode (OpenXR is not enabled for Android yet; see docs/design.md §5.2).

## Repository Layout

| Path | Contents |
|---|---|
| `Assets/Scenes/` | Unity scenes |
| `Assets/Scripts/` | Runtime C# scripts (`OregonVR.Runtime` assembly) |
| `Assets/Tests/EditMode/` | Automated tests (`OregonVR.EditModeTests` assembly) |
| `Assets/SwathiPrototype/` | Desktop garden prototype: scripts and scene (`OregonVR.SwathiPrototype` assembly) |
| `Assets/ShreyaPrototype/` | VR forest prototype: `OregonForest` scene, `PlantInfo`, `PlantInfoPanel`, `QuizStation`, `TreeInteraction` |
| `Assets/Models/` | 3D models and reconstructed assets |
| `docs/` | Requirements, design, risk register, capture RFC, splat measurements |

## Asset Workflow

Chosen in [docs/rfc-capture-reconstruction-tool.md](docs/rfc-capture-reconstruction-tool.md) (accepted, pending verification on a headset):

1. Capture and train the plant on a phone with **Scaniverse**, and export it as PLY.
2. Archive the full-density PLY in the team Drive. Never commit it (200–370 MB each).
3. Decimate it to about 80,000 Gaussians with **splat-transform**.
4. Import the decimated PLY with the Unity Gaussian Splatting package into `Assets/Models/`, then position and scale it in the scene.
5. Check frame rate on the Quest (target 72 fps; docs/requirements.md NFR1).

## Documentation

- [Requirements](docs/requirements.md)
- [Technical design](docs/design.md)
- [Risk register and safety-net plan](docs/risks.md)
- [Contributing guide](CONTRIBUTING.md)
- [AI tool instructions](AGENTS.md)

## Team

Swathi Pappoppula · Shreya Suresh · Bryden Takayama

## Prototype: Swathi's garden test scene (`Assets/SwathiPrototype/`)

A terrain-based garden test with a click-to-select tree script and a day/night cycle. Not yet tested on a VR headset. To see it fully, import these first (not committed: store licenses and file size):

- **Easy Peasy First Person Controller** (Unity Asset Store, free)
- **Terrain Demo Scene (URP)** (Unity Asset Store, free)
- Tree models `jacaranda_tree_1k.fbx` and `tree_small_02_1k.fbx` (over GitHub's file size limit; kept in the team Drive), placed in `Assets/SwathiPrototype/`

Without them the scene opens, but with pink materials and missing-script warnings.

## Prototype: Shreya's VR forest scene (`Assets/ShreyaPrototype/`)

`Scenes/OregonForest.unity` has an XR rig, plants you select with a controller ray (`TreeInteraction` / `PlantInfo` show a floating `PlantInfoPanel`), and a `QuizStation`. Selection is wired in the Inspector: each plant's **XR Simple Interactable → Select Entered** calls `TreeInteraction.Select()`, and the quiz station's calls `QuizStation.Toggle()`. Not yet tested on a headset.

The scene uses prefabs that are not committed, so from a clean clone it opens with missing objects. Import these first:

- **XR Interaction Toolkit → Starter Assets** and **XR Interaction Simulator** samples (Window → Package Manager → XR Interaction Toolkit → Samples), for the XR Origin rig and the simulator
- The `pine_forest` model (kept in the team Drive)

Without a headset, the XR Interaction Simulator lets you move and select with keyboard and mouse in Play mode.
