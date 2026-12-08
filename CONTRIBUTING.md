# Contributing Guide

How to set up, check, branch, review, and land changes to OregonVR. Treat teammates respectfully, give constructive feedback, raise blockers early, and protect confidential project information (see AGENTS.md for what may never be shared with AI tools). Report conduct concerns to the Project Manager or the instructor.

## 1. Development Setup

Requirements: Unity Hub, Unity Editor **6000.6.6f1** (exactly this version), Git, and an internet connection for the first import.

```bash
git clone https://github.com/2026-2027-Capstone-Projects/OregonVR.git
```

Then follow the [README.md quickstart](README.md#quickstart-from-a-clean-clone): add the folder in Unity Hub, open it with 6000.6.6f1, and wait for the first import (Unity downloads the XR, glTFast and Gaussian Splatting packages). The prototype scenes need some assets that are not committed; README.md lists them per prototype.

Project settings that matter when writing code:

- **Input:** the project uses the Input System package only. The legacy `Input` class throws at runtime; use `UnityEngine.InputSystem` (`Mouse.current`, `Keyboard.current`, or XR Interaction Toolkit events).
- **Assemblies:** runtime code in `Assets/Scripts/` is `OregonVR.Runtime`; the desktop prototype is `OregonVR.SwathiPrototype`; tests are `OregonVR.EditModeTests`. Code that tests must reference has to be in an assembly with an `.asmdef`.
- **Build target:** Android (Meta Quest). CI builds the APK on every pull request.

## 2. Local Checks

Run these before opening or updating a pull request. CI runs the same tests and they must pass before merging.

**Tests, in the editor:** Window → General → Test Runner → **EditMode** → **Run All**. All tests pass.

**Tests, from the command line** (close the project in the Unity editor first; Unity refuses to open a project twice):

macOS:

```bash
"/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs/test-results.xml -logFile -
```

Windows (PowerShell):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor\Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Logs\test-results.xml -logFile -
```

Exit code 0 means every test passed; the results are in `Logs/test-results.xml` (ignored by Git).

**Before committing:**

```bash
git status
```

Check that every added, moved, or renamed asset has its `.meta` file, and that nothing from `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `build/`, or IDE folders is staged (`.gitignore` covers these). Files over 50 MB, including raw splat PLYs, never go in Git; they live in the team Drive.

There is no linter or formatter in the project yet. Follow the conventions in AGENTS.md (PascalCase public members, camelCase private fields, one MonoBehaviour per file named after the class).

## 3. Branches and Commits

- `main` is the default branch and is protected: nobody pushes to it directly, and nobody force-pushes it.
- Create one branch per task from an up-to-date `main`, named by type: `feature/<topic>`, `fix/<topic>`, `docs/<topic>`, `ci/<topic>`, `test/<topic>`.
- Push work in progress to your branch at least daily, and open a draft pull request early so CI runs on it.
- To bring in new `main`, use **Update branch** on the pull request or `git merge origin/main`. Do not rebase a branch someone else is also working on.
- Commit messages use a type prefix and say what changed and why:

  ```text
  fix: read tree clicks through the Input System

  Active Input Handling is Input System only, so the legacy Input
  class threw every frame and plants could not be selected.
  ```

  Types: `feat`, `fix`, `docs`, `test`, `ci`, `chore`. Reference the issue (`#6`) when there is one.

## 4. Pull Requests and Review

- Every change reaches `main` through a pull request. Branch protection requires **one approving review from a teammate other than the author** and a passing **Unity Edit Mode Tests** check, and the branch must be up to date with `main`.
- `.github/CODEOWNERS` requests review from the Quality Owner (Bryden Takayama) on changes to `ProjectSettings/`, `Packages/`, and `.github/workflows/`, the paths that are expensive to undo. These changes should wait for his review.
- The pull request description says what changed, why, how it was tested, and how to roll it back.
- Reviewers check correctness, tests, documentation, and security, and leave at least one specific comment or requested change when there is something to improve. Aim to review within two business days.
- Merge with **Squash and merge**, so each pull request is one commit on `main` with a message that says what changed and why.
- CI (`.github/workflows/blank.yml`) runs the tests, then builds the Android APK and uploads it as the `OregonVR-Android-APK` artifact. If a check fails, open **Checks → Details** on the pull request and read the first failing step. If the Android build was killed with exit 137 and retried, see docs/risks.md R18.

## 5. Definition of Done

A change is done when:

1. It meets the acceptance criteria of its task or requirement (docs/requirements.md).
2. New or changed behavior has a test, or the pull request explains why it cannot be tested in EditMode.
3. All tests pass locally and in CI.
4. A teammate other than the author has approved it.
5. README.md, docs/design.md, docs/requirements.md, or docs/risks.md are updated if the change affects setup, behavior, design, or risk.
6. No secrets, large binaries, or build output are committed.

How each item is enforced today:

| Check | Enforcement | Owner | Status |
|---|---|---|---|
| Tests pass | Required CI check **Unity Edit Mode Tests** in branch protection | Swathi Pappoppula | In place |
| Android build | **Unity Android Build** CI job (not a required check) | Bryden Takayama | In place |
| Review | Branch protection: 1 approval; CODEOWNERS on settings, packages, CI | Shreya Suresh | In place (code-owner review requested, not yet required) |
| Documentation | Reviewer checks item 5 | Bryden Takayama | Manual |
| Linting / formatting | None yet | Swathi Pappoppula | Not in place |
| Secrets | GitHub secret scanning (enabled Dec 7, 2026) alerts on committed secrets; `.gitignore` excludes Unity license files and `.env`. Push protection is not enabled yet | Shreya Suresh | In place (alerts only) |

## 6. Where Other Work Lives

| Work | Where |
|---|---|
| Code, tests, CI, and the living docs (requirements, design, risks, README, CONTRIBUTING, AGENTS.md) | This repository, through pull requests |
| Tasks and bugs | GitHub Issues in this repository, each with an owner |
| Raw captures and full-density PLYs, large models (e.g. `pine_forest`, tree FBXs) | Team Google Drive |
| Team charter, sprint notes, retrospectives, Definition of Shipped | The team's shared folder |
| Partner deliverables and project documents | The partner's handoff document |

**Contribution norm:** every student owns at least one piece of accepted work per sprint: a merged pull request, a closed issue with its outcome, or a reviewed document. Code counts only when it reaches `main` through a pull request under the student's own GitHub account. Each sprint note records the student's owned work with links, whose work they reviewed and one change they requested, and who chaired which decision. Formatting-only changes and bulk renames do not count.

## 7. Getting Help

- Project questions: the team's Microsoft Teams channel.
- GitHub, CI, or repository access: the repository maintainer, Swathi Pappoppula.
- Exposed secrets or security concerns: tell the AI Coordinator, Swathi Pappoppula, immediately, then rotate the secret.
- Blockers that the team cannot resolve: the Project Manager, Shreya Suresh, then the instructor.

| Role | Person |
|---|---|
| Repository maintainer | Swathi Pappoppula |
| Project Manager | Shreya Suresh |
| AI Coordinator | Swathi Pappoppula |
| Quality Owner | Bryden Takayama |
