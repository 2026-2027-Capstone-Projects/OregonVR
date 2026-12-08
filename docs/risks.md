# Risk Register

This is the project's **only** risk register. It covers business, technical, and team risks for Oregon Garden VR, plus every external prerequisite the project is waiting on. The Project Manager (Shreya Suresh) reviews and updates it at the end of every sprint.

**Last updated:** Dec 8, 2026 (Repo Checkpoint 2): R19 and R20 added; R15 and R17 updated after the VR prototype (#8) merged; P2 and P4 dates recorded. Earlier on Dec 7: R11 mitigated (CI builds the Android APK), R18 rewritten for the Android build, `.github/CODEOWNERS` added. **Changes since Checkpoint 1:** R1, R2, R4, R6 updated with measured data and the Quest target; R11–R20 added; prerequisites updated with real dates (P3 done; P6 added); Safety Net rewritten to describe only what is in place today.

## 1. Ranking

Risks are ranked by likelihood × impact on the walking skeleton and the end-of-year delivery:

- **High** – could delay development significantly, block a core feature, or threaten a milestone.
- **Medium** – could cause noticeable delay or force an implementation change.
- **Low** – limited impact; can be handled without major changes.

Within each level, risks are listed in priority order (most urgent first).

## 2. Risks (ranked, highest first)

| ID | Rank | Category | Risk | Owner | Mitigation | Status |
|---|---|---|---|---|---|---|
| R15 | High | Technical | The walking skeleton missed its Fall Week 10 deployment: Gaussian Splatting integration in Unity (decimation to the Quest budget, package setup) took longer than planned. CI now builds an Android APK on every commit, but no build has been installed or tested on a headset, and no splat plant is in a scene yet. | Bryden Takayama | Decimate one plant to ≤80k Gaussians first; use the XR Interaction Simulator until a headset is picked up (P2). Tracked in issue #6, due Jan 15, 2027. | Open |
| R19 | High | Technical | The APK is not a VR app yet: the XR packages are installed, but OpenXR is not enabled as the Android XR loader and the build scene (`GetStarted_Scene`) has no XR rig, so the APK would open as a flat 2D window on a Quest. | Bryden Takayama | Enable OpenXR for Android with the Meta Quest feature group, and make a scene with an XR Origin the first build scene, before the first release (issue #6). | Open |
| R1 | High | Technical | Gaussian Splatting assets may not render at a stable VR frame rate. Measured: our first two captures are 630,000 and 660,000 Gaussians (docs/splat-captures.md), above the ~400,000 whole-scene budget reported for Quest 3. | Swathi Pappoppula | Decimate each plant to ~80,000 Gaussians with splat-transform, archive full-density PLYs to re-decimate (RFC); measure with OVR Metrics Tool (RFC check 6). | Open |
| R18 | High | Technical | The Android build job is intermittently killed (exit 137) during Unity's first assembly load, before any project code compiles (4 of 10 attempts on Dec 7, 2026, including two in a row on `main`), so `main` can show a red build for a reason unrelated to the change. The kernel logged no out-of-memory event. The kills follow restoring a Library cache saved by an earlier Android build: 4 of 5 such builds were killed, and none of 7 builds that started without one. The test job has also failed in setup when GameCI got HTTP 403 from the GitHub API. | Bryden Takayama | The build job no longer caches `Library` (every build is a clean import, a few minutes slower). If a build still fails, CI logs memory state, resets the workspace and retries once; a real compile error still fails both attempts. Tests stay a required check. The GameCI CLI is pinned (`cliVersion: v0.1.77`) so the test job no longer calls the GitHub API to find the latest release. | Open |
| R2 | High | External | The team does not have confirmed access to a standalone Meta Quest for development and testing. | Shreya Suresh | Request a headset through the partner (P2); use Unity's XR Device Simulator until one is available. | Open |
| R4 | High | Business | The production target (standalone Meta Quest APK via GitHub Releases, docs/design.md §5.2) has not been confirmed by the partner. | Shreya Suresh | Get written agreement from Dr. De Amicis (P1). | Open |
| R11 | High | Technical | CI built a Windows player, but the target device is a standalone Quest (Android), so CI did not verify the build that will ship. | Bryden Takayama | CI now builds an Android APK on every pull request and uploads it as the `OregonVR-Android-APK` artifact (PR #13, Dec 7, 2026). | Mitigated |
| R12 | High | Technical | RFC verification checks 1–6 (due Dec 2, 2026) have not run on a headset, so the capture pipeline is unproven. | Swathi Pappoppula | Run the checks once a headset is available (P2); keep the RFC at "pending verification" until then. | Open |
| R3 | High | Technical | Unity, the XR packages, and the Gaussian Splatting package may be incompatible with each other. | Bryden Takayama | Pin Unity 6000.6.6f1 and package versions; trial new packages on a feature branch with CI before merging. | Open |
| R17 | Medium | Technical | The Gaussian Splatting package is pulled from GitHub without a pinned version (in `Packages/manifest.json` since #8), and `Packages/packages-lock.json` was not updated, so an upstream change could break the build without any change on our side. | Shreya Suresh | Commit the regenerated `packages-lock.json`, which records the exact commit, or pin the package URL to a commit hash in `manifest.json`. | Open |
| R20 | Medium | Technical | `Assets/ShreyaPrototype/Scenes/OregonForest.unity` uses prefabs that are not in the repository (XR Origin rig, XR Interaction Simulator, `pine_forest`), so from a clean clone the scene opens with missing objects. | Shreya Suresh | Commit the XR Interaction Toolkit samples the scene uses, and keep large models in the team Drive with import steps in README.md. | Open |
| R16 | Medium | Team | Unity work was built in separate local projects instead of pushed branches, so it was not reviewed or tested in CI until Dec 6. | Swathi Pappoppula | Push work in progress to a feature branch at least daily and open a draft PR (CONTRIBUTING.md). | Open |
| R14 | Medium | Team | Before Dec 7, 2026, branch protection on `main` was not enforced (no team member had admin access), so several commits reached `main` without a pull request. | Swathi Pappoppula | Admin access granted; branch protection enabled on `main` (PR + 1 approval + passing tests, no bypass). | Mitigated |
| R13 | Medium | Business | Scaniverse output is licensed for personal, non-commercial use; commercial use by the partner would need Niantic's Business Terms or a different tool. | Shreya Suresh | Ask the partner about intended use; 3D Splat App is the fallback tool (RFC). | Open |
| R5 | Medium | Technical | CI depends on a Unity license account; if its credentials expire or change, CI stops running tests. | Bryden Takayama | Dedicated CI Unity account (P5); document how to refresh the license secret. | Open |
| R6 | Medium | Technical | Large reconstructed assets may bloat the repository and slow load times (raw PLYs are 200–370 MB each). | Bryden Takayama | Raw PLYs are archived in the team Drive, not Git; only decimated assets under 50 MB are committed. | Mitigated |
| R8 | Medium | Business | Requirements may change after partner review, requiring rework. | Shreya Suresh | Review requirements with the partner each sprint; record changes in docs/requirements.md. | Open |
| R9 | Medium | Team | AI tools could not be used on project code or garden data until the partner approved. | Swathi Pappoppula | Approved by the partner (P4); follow the rules in AGENTS.md. | Mitigated |
| R7 | Low | External | Garden access or recording permissions may limit image and video capture. | Shreya Suresh | Permission obtained (P3); schedule capture on calm days within permitted times. | Mitigated |
| R10 | Low | Technical | Documentation may fall behind the code, making the project hard to hand off. | Swathi Pappoppula | Every PR that changes behavior updates the relevant doc; docs reviewed at each checkpoint. | Open |

## 3. External Prerequisites

| ID | Prerequisite | Needed from | Requested by | Date requested | Status |
|---|---|---|---|---|---|
| P1 | Agreement on the production target (Quest APK via GitHub Releases) | Dr. Raffaele De Amicis (partner) | Shreya Suresh | Not yet requested | To request at next partner meeting, by Dec 11, 2026 |
| P2 | Access to a Meta Quest for development and testing | Dr. Raffaele De Amicis / OSU lab | Shreya Suresh | Nov 12, 2026 | Not yet picked up; no on-device testing yet |
| P3 | Permission to photograph and record vegetation at the Oregon Garden | Oregon Garden staff | Shreya Suresh | Before Nov 5, 2026 | Done (captures taken Nov 5, 2026) |
| P4 | Approval to use the team's Claude account on project code | Dr. Raffaele De Amicis (partner) | Swathi Pappoppula | Early Nov 2026 (exact date not recorded) | Approved (date not recorded) |
| P5 | Unity license account for running Unity in GitHub Actions | Unity (free Personal license) | Bryden Takayama | Nov 2, 2026 | Done |
| P6 | Branch protection on `main` (repository admin access) | Course instructors (org owners) | Swathi Pappoppula | Dec 6, 2026 | Granted; protection enabled Dec 7, 2026 |

## 4. Safety Net (as of Dec 7, 2026)

**Review gates.** Every change reaches `main` through a pull request with one approving review from a teammate and a passing *Unity Edit Mode Tests* check, enforced by branch protection on `main` since Dec 7, 2026. `.github/CODEOWNERS` automatically requests the Quality Owner (Bryden Takayama) on changes to `ProjectSettings/`, `Packages/`, and `.github/workflows/`, the paths that are expensive to undo. (Making that review mandatory needs "Require review from Code Owners" turned on in branch protection; it is not on yet.) Owner: Swathi Pappoppula.

**Where changes are exercised before users see them.** CI runs the tests and builds the Android APK on every pull request; the APK is downloadable from each run's artifacts. The build is occasionally killed at startup and retried (R18). Per-person prototypes live in separate `Assets/<Name>Prototype/` folders so they can be tried without changing the main scene. No headset is available yet, so on-device testing has not started (P2). Owner: Bryden Takayama.

**Rollback.** A bad change on `main` is undone with `git revert` through a new pull request; `main` is never force-pushed. Releases will be tagged GitHub Releases so testers can reinstall the previous build; no release exists yet (issue #6). Owner: Bryden Takayama.
