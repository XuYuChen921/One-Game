# Objective

- Task: 更新这个工程里面的 PICO SDK 和 Quest SDK
- Why it matters: This Unity XR template should build against current vendor XR package versions that are compatible with the project's Unity editor version.
- Non-goals:
  - Do not upgrade the Unity editor version beyond `2022.3.48f1c1`.
  - Do not refactor gameplay, BNG Framework code, scenes, or project architecture unless required by SDK compatibility.
  - Do not add unrelated XR providers or new frameworks.
  - Do not perform device deployment, store submission, or credential-dependent validation.
- Done when:
  - PICO embedded package `com.unity.xr.picoxr` is updated from the current 3.1.x package to the latest confirmed PICO Unity Integration SDK release compatible with Unity 2022.3.
  - Quest/Meta-related Unity packages are updated to the latest confirmed Unity 2022.3-compatible package versions.
  - `Packages/manifest.json` and `Packages/packages-lock.json` consistently reflect the selected SDK versions.
  - Any replaced local SDK directory is recoverable from a project-local backup because this workspace is not a Git repository.
  - Static verification confirms there is only one active embedded PICO package and package metadata resolves to the selected versions.
- Required verification:
  - Inspect official package/release sources for target versions.
  - Validate package JSON files parse successfully.
  - Validate manifest and lock files parse successfully and contain the selected versions.
  - If a Unity editor executable is discoverable locally, run a batchmode project import/compile check; otherwise record the missing executable as unverified.
- Human review gates:
  - Stop before changing Unity editor version, deleting project-specific source assets, introducing unrelated dependencies, or making device/store/credential-dependent changes.

Notes:

- Source discovery on 2026-04-29 selected PICO Unity Integration SDK 3.4.0, Oculus XR Plugin 4.5.4, OpenXR Plugin 1.17.0, and Meta OpenXR 1.0.4 for this Unity 2022.3 project.
