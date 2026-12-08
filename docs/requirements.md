# Oregon Garden VR – Requirements

## Problem Statement
The Oregon Garden VR project aims to provide an immersive virtual experience of Oregon garden environments. Using Unity and 3D reconstruction techniques such as Gaussian Splatting, users will be able to explore digitally reconstructed vegetation and garden spaces.

## Functional Requirements

### FR1: Virtual Garden Environment
The system displays a 3D garden environment in Unity.

Acceptance Criteria:
- A garden scene opens in Unity and in a built player without errors.
- The scene displays all garden assets placed in it.

### FR2: VR Navigation
The user can move through the garden scene while wearing the headset.

Acceptance Criteria:
- Using the controller thumbstick (or teleport button), the user can move to any open path in the scene.
- Movement does not pass through walls, trees, or the ground.
- Starting from the spawn point, the user can reach the far end of the scene in under 60 seconds.

### FR3: Display Reconstructed Vegetation
The system shows realistic, reconstructed vegetation.

Acceptance Criteria:
- At least one Gaussian Splatting vegetation asset appears in the scene at the correct scale.

### FR4: Vegetation Identification
The user can select a plant and learn what it is.

Acceptance Criteria:
- Selecting a supported plant shows its name and a short description.
- Clicking a model triggers its click handler (verified in CI by the test `ModelClickListener_LogsMessage`).

## Non-Functional Requirements
- **NFR1 Performance:** the garden scene holds at least 72 fps on a Meta Quest 3 during a fixed 60-second walk, measured with OVR Metrics Tool.
- **NFR2 Splat budget:** the whole scene stays at or below 400,000 Gaussians (about 80,000 per plant in a five-plant scene).
- **NFR3 Reproducible setup:** a new teammate reaches a running project from a clean clone using only README.md.
- **NFR4 Comfort:** navigation does not cause motion sickness in test users (no test user reports discomfort in a 5-minute session).
- **NFR5 Target device:** the experience runs as a standalone app on a Meta Quest (no PC tether).

## Constraints
These are limits the team did not choose:

- **Partner and site:** the project must represent the Oregon Garden, as specified by our partner, Dr. Raffaele De Amicis.
- **Hardware:** development and testing are limited to the VR headsets the partner or OSU can lend the team; the team cannot buy hardware.
- **Budget:** there is no software budget, so reconstruction and splatting tools must be free or free for students.
- **Schedule:** a working walking skeleton is due by Fall Week 10, and the project ends with the academic year.
- **Confidentiality:** captured garden photos, video, and 3D assets, as well as partner meeting content, may not be uploaded to AI tools or shared publicly without partner approval.
- **Site access:** capture is limited to the times and areas the Oregon Garden permits.
- **Team hardware:** most of the team uses Apple Silicon Macs with no NVIDIA GPU, which rules out CUDA-only reconstruction tools, and Meta Quest Link (PC VR) is not available on macOS.
- **Scope set by the project brief:** the team uses existing Gaussian splatting tools; developing a new splatting algorithm is out of scope.
- **Tool licensing:** Scaniverse output is licensed for personal, non-commercial use; commercial use by the partner would require Niantic's Business Terms or a different tool.

## Success Metrics
- A user outside the team can launch the garden environment on the intended headset.
- The scene displays at least one reconstructed garden element.
- The core interactions (navigation, plant selection) work in a test scene.

## Non-Goals
- Recreating every garden in Oregon.
- Supporting every available VR headset.
- Real-time reconstruction of entire gardens.

## Decisions Since Repo Checkpoint 1
- **Target headset:** standalone Meta Quest (see docs/design.md §5.2); partner agreement pending (docs/risks.md P1).
- **Reconstruction tool:** Scaniverse capture, decimated with splat-transform, imported with the Unity Gaussian Splatting package (docs/rfc-capture-reconstruction-tool.md; accepted, pending verification).

## Open Questions
- What per-plant Gaussian count keeps enough visual detail while holding 72 fps with several plants? (RFC verification checks 4 and 6)
- Teleport or smooth locomotion?
- Which area of the garden will be reconstructed first?
- Does the partner plan any commercial use of the garden (affects the Scaniverse license)?
