
# Oregon Garden VR - Technical Design

## 1. System Overview

Oregon Garden VR is a virtual reality application that lets users explore digital representations of real vegetation from the Oregon Garden. Plants are captured with a phone, reconstructed as Gaussian splats, and placed in a Unity scene that users walk through on a standalone Meta Quest, selecting plants to learn what they are.

The project is in its prototype stage. The repository holds a Unity 6 project with two separate prototypes, automated tests, and a CI pipeline that tests every pull request and builds an Android APK:

- **Desktop garden prototype** (`Assets/SwathiPrototype/`): terrain scene, click-to-identify trees with a species-found counter, and a day/night cycle. Mouse and keyboard; not VR.
- **VR forest prototype** (`Assets/ShreyaPrototype/`): a scene with an XR rig, plant selection by controller ray showing a floating plant-information panel, and a plant quiz station.

Neither prototype has been run on a headset, the two are not yet combined into one scene, and no Gaussian splat asset is in a scene yet.

## 2. System Architecture

```mermaid
flowchart TD
    A["Phone capture (Scaniverse)"] --> B["Full-density PLY (archived in team Drive)"]
    B --> C["splat-transform decimation (~80k Gaussians/plant)"]
    C --> D["Unity Gaussian Splatting package"]
    D --> E["Garden scene (Unity 6, URP)"]
    M["Conventional 3D models / terrain"] --> E
    E --> F["XR rig: locomotion + controller ray"]
    F --> G["Plant selection (TreeInteraction / PlantInfo)"]
    G --> H["PlantInfoPanel (world-space card)"]
    E --> Q["QuizStation"]
    E --> I["CI: EditMode tests + Android APK build"]
    I --> J["GitHub Release (APK) → Meta Quest"]
```

Steps A–C are done by hand and are not in the repository. D–H exist in the prototypes. I runs on every pull request. J has started: the v0.1.0 pre-release (Dec 8, 2026) carries the CI APK, but it is not VR-enabled yet and has not been installed on a headset.

### Component Responsibilities

| Component | Responsibility | Where | Status |
|-----------|----------------|-------|--------|
| Capture and reconstruction | Phone capture, PLY export, decimation | Outside the repo (Scaniverse, splat-transform); see docs/rfc-capture-reconstruction-tool.md | Two plants captured; decimation not yet done |
| Splat rendering | Render Gaussian splats in Unity | `org.nesnausk.gaussian-splatting` package | Package installed (#8); no splat in a scene yet |
| Garden scenes | Terrain, lighting, day/night | `Assets/SwathiPrototype/`, `Assets/ShreyaPrototype/Scenes/OregonForest.unity` | Two separate prototypes, not combined |
| VR controls | Head tracking, locomotion, controller ray | XR Interaction Toolkit 3.6.1, OpenXR 1.18 (`Packages/manifest.json`); XR Origin in `OregonForest.unity` | Packages installed; OpenXR not yet enabled for Android (see §5.2) |
| Plant selection | Detect which plant the user selected | `TreeInteraction` (desktop, `OregonVR.SwathiPrototype`), `TreeInteraction` and `PlantInfo` (VR, `Assets/ShreyaPrototype/Scripts/`), `ModelClickListener` | Prototyped |
| Plant information | Show name, Latin name, description, found counter | `PlantInfoPanel` (VR, world space); `OnGUI` card (desktop) | Prototyped |
| Quiz | Multiple-choice plant quiz | `QuizStation` | Prototyped |
| Testing and CI | Tests on every PR, Android APK build | `Assets/Tests/EditMode/`, `.github/workflows/blank.yml` | Implemented |

## 3. Technology Stack

| Component | Technology |
|-----------|------------|
| Game engine | Unity 6000.6.6f1, Universal Render Pipeline |
| Language | C# |
| Input | Input System package only (Player Settings → Active Input Handling) |
| Capture and reconstruction | Scaniverse (phone) → PLY → splat-transform decimation (RFC, accepted pending verification) |
| Splat rendering | Unity Gaussian Splatting package (aras-p), from GitHub |
| VR | XR Interaction Toolkit 3.6.1, XR Management 4.7.0, OpenXR 1.18.0 |
| Model import | glTFast 6.21.0 |
| Testing | Unity Test Framework (NUnit), EditMode |
| CI | GitHub Actions with GameCI (`unity-test-runner`, `unity-builder`) |
| Target device | Standalone Meta Quest (Android, ARM64, IL2CPP) |
| Distribution | GitHub Releases (v0.1.0 pre-release, Dec 8, 2026) |

## 4. Interfaces and Data

### 4.1 Reconstruction pipeline (offline)

Each plant is captured and trained on a phone with Scaniverse and exported as PLY. Raw captures are 630,000–660,000 Gaussians and 200–370 MB (docs/splat-captures.md), above the ~400,000-Gaussian whole-scene budget for Quest 3, so each plant is decimated to about 80,000 Gaussians with splat-transform before it is imported. The full-density PLY is archived in the team Drive and is the source of truth: if the budget changes, plants are re-decimated from it rather than re-captured. Large PLYs are never committed (see docs/risks.md R6).

**Contract:** a plant asset entering the repository is a decimated PLY of at most ~80,000 Gaussians and under 50 MB, imported through the Gaussian Splatting package.

### 4.2 Plant selection and information (in Unity)

The VR prototype's interfaces are Unity events wired in the Inspector:

| Caller | Calls | Effect |
|--------|-------|--------|
| XR Simple Interactable → *Select Entered* | `TreeInteraction.Select()` | Marks the species found (first time only), shows or hides its card on the `PlantInfoPanel` |
| XR Simple Interactable → *Select Entered* | `QuizStation.Toggle()` | Opens or closes the quiz panel |
| Any input (mouse now, controller later) | `PlantInfo.Select()` | Shows the plant's name and description on the `PlantInfoPanel` |
| Escape key (Input System) | `TreeInteraction.Close()` | Closes the open card |

`PlantInfoPanel` is a scene singleton (`PlantInfoPanel.Instance`; `GetOrCreate()` builds one if the scene has none) with `Show(PlantInfo)`, `ShowCard(bounds, title, description, status, counter)` and `Hide()`. The card floats above the plant, below eye level, on the viewer's side.

The desktop prototype's `OregonVR.SwathiPrototype.TreeInteraction` exposes `OpenCard()`, `CloseCard()`, `ToggleCard()`, `IsCardOpen`, `LastSelectionWasNew` and `DiscoveredCount`, so tests and a future VR selector can drive it without a mouse. Its `DayNightCycle` exposes `Toggle()`, `SetDay()`, `SetNight()`, `GoTo(t)` and `IsDay`.

Note: both prototypes contain a class named `TreeInteraction`. The desktop one is in the `OregonVR.SwathiPrototype` namespace and assembly; the VR one is in the global namespace in `Assembly-CSharp`. They must be reconciled when the prototypes are combined.

### 4.3 Data model

Plant data lives on components in the scene, edited in the Inspector. There is no external data file or database yet.

| Data | Fields | Where |
|------|--------|-------|
| Plant (VR, desktop) | `plantId` (unique per species; two trees of one species share it), `commonName`, `latinName`, `treeDescription` | `TreeInteraction` components |
| Plant (simple) | `plantName`, `description` | `PlantInfo` component |
| Quiz question | `plant`, `question`, `answers[4]`, `correctIndex`, `explanation` | `QuizStation.questions` list |
| Field-guide progress | set of discovered `plantId`s; total = distinct `plantId`s in the scene | Static fields in `TreeInteraction`, reset each time Play starts; not saved between sessions |

## 5. Testing and Deployment

### 5.1 Automated testing and CI

Tests run in EditMode (the test assembly `OregonVR.EditModeTests` is Editor-only) and live in `Assets/Tests/EditMode/`:

- `TestCI.BasicPlayModeTest`: Unity can create a GameObject.
- `TestCI.ModelClickListener_LogsMessage`: `HandleClick()` logs `"User click"`.
- `DayNightCycleTests.IsDay_TrueAtNoon_FalseAtMidnight`, `DayNightCycleTests.Toggle_SwitchesBetweenDayAndNight`: the day/night switch.
- `TreeInteractionTests.OpenCard_CountsEachSpeciesOnce`, `TreeInteractionTests.ToggleCard_OpensThenCloses_AndOnlyOneCardIsOpen`: desktop plant selection and the species-found counter.

The desktop prototype scripts are in their own assembly (`OregonVR.SwathiPrototype`) so the tests can reference them. The VR prototype scripts (`Assets/ShreyaPrototype/`) are in `Assembly-CSharp` and have no tests yet.

The CI workflow (`.github/workflows/blank.yml`) runs on every pull request to `main` and every push to `main`:

1. **Unity Edit Mode Tests** runs all tests (GameCI CLI pinned to v0.1.77). This is the required check in branch protection.
2. **Unity Android Build** then builds an APK and uploads it as the `OregonVR-Android-APK` artifact. The build job does not cache `Library` (restored Android-built caches caused Unity to be killed at startup; docs/risks.md R18). If a build fails, CI logs memory state, resets the workspace and retries once.

PR #2 (`test/ci-red`) deliberately broke `HandleClick()`, and CI failed as expected.

### 5.2 Deployment

**Target (changed since Repo Checkpoint 1):** a standalone Meta Quest. Most of the team uses Apple Silicon Macs, and Meta Quest Link (PC VR) is not available on macOS, so a Windows PC-VR build is not usable (docs/rfc-capture-reconstruction-tool.md). The app ships as an Android APK attached to a GitHub Release and is sideloaded onto the Quest by testers outside the team. Partner agreement on this target is pending (docs/risks.md P1).

**Walking skeleton:** one garden scene containing one decimated Gaussian splat plant (≤80,000 Gaussians), viewable and navigable on the Quest, installed from a GitHub Release.

**Current state (Dec 8, 2026):** not yet deployed. Tracked in issue #6 (owner: Bryden Takayama, due Jan 15, 2027).

- CI builds an Android APK from every commit. The v0.1.0 pre-release (Dec 8, 2026, built from commit `93d2a7d`) attaches that APK, but it has never been installed on a headset.
- The XR packages are installed, but OpenXR is not yet enabled as the Android XR loader (no `Assets/XR/` settings), and the APK's build scene is `GetStarted_Scene`, which has no XR rig. The current APK would therefore open as a flat 2D app on a Quest.
- The Gaussian Splatting package is installed but no decimated splat is in a scene yet. The package comes from GitHub and is pinned to one commit in `Packages/packages-lock.json` (docs/risks.md R17).
- `OregonForest.unity` uses prefabs that are not committed (XR Origin rig, XR Interaction Simulator, `pine_forest`); see README.md.

**Release and rollback:** each release is a tagged GitHub Release built from `main`, with the CI APK attached. If a release is broken, testers reinstall the previous release's APK, and the fix lands on `main` through a reverted or corrected pull request. `main` is never force-pushed.

## 6. Architectural Decisions

### 6.1 Splats, meshes, or both

| Approach | Advantages | Limitations |
|----------|------------|-------------|
| Gaussian splatting | Realistic reconstruction of captured plants | Tight Quest budget; splats have no mesh to collide with or select |
| Conventional 3D models | Easy selection, collision, and customization | Extra modeling work; less realistic |
| Hybrid | Realistic plants on conventional terrain | Two asset types to combine |

**Decision so far:** hybrid. Terrain and scenery are conventional assets; plants are decimated splats. Selection does not depend on the splat itself: controller selection hits a collider on the plant (`PlantInfo` adds a fitted box collider automatically if there is none), and the VR `TreeInteraction` places its card using that collider's box when the plant has no mesh renderer, as a splat would.

### 6.2 Decisions deferred on purpose

- **Locomotion (teleport or smooth):** deferred until a headset is available to test comfort (requirements.md NFR4).
- **One combined scene:** the two prototypes stay separate until the walking skeleton is on a headset; combining them also means resolving the two `TreeInteraction` classes.
- **Plant data storage:** plant data stays on scene components until the list of plants is known; moving it to ScriptableObjects or a data file is deferred until then.
- **Per-plant splat count:** fixed at ~80,000 until RFC checks 4 and 6 run on a headset.

## 7. Open Technical Questions

- What per-plant Gaussian count keeps enough visual detail while holding 72 fps with several plants? (RFC checks 4 and 6)
- Does the aras-p Gaussian Splatting renderer run on Quest's mobile GPU at all, or is a VR-specific fork needed? (RFC check 2)
- Which garden area is reconstructed first?
- Should field-guide progress persist between sessions?
