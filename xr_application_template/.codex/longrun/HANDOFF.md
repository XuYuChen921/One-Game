# Handoff

Use this as the recovery package for the next Codex run.

- Current objective: 更新这个工程里面的 PICO SDK 和 Quest SDK.
- Current milestone: Complete.
- What changed:
  - Initialized longrun protocol under `.codex/longrun` and added `AGENTS.md`.
  - Updated Quest/Meta Unity package pins in `Packages/manifest.json` and `Packages/packages-lock.json`: Oculus XR Plugin 4.5.4, OpenXR Plugin 1.17.0, Meta OpenXR 1.0.4.
  - Replaced active PICO embedded package with `Packages/PICO Unity Integration SDK_3.4.0_20260227`.
  - Backed up previous PICO 3.1.2 package to `.codex/longrun/backups/PICO Unity Integration SDK_3.1.0_20250109__backup_20260429_1048`.
- Verification evidence:
  - JSON parse passed for `Packages/manifest.json`, `Packages/packages-lock.json`, and active PICO `package.json`.
  - Active embedded PICO package count is 1, version 3.4.0.
  - Unity batchmode log `.codex/longrun/logs/unity-batchmode-20260429-1050.log` ended with return code 0 and no compiler errors.
- Known blockers:
  - No Git repository is present, so standard `git diff` review is unavailable.
  - Device-specific PICO/Quest runtime validation was not performed.
- Important decisions:
  - Unity editor version was not changed.
  - Meta OpenXR stayed on 1.0.4 because newer 2.x packages require Unity 6000.
  - Existing PICO package was backed up before replacement.
- Next action: Human review can run PICO/Quest device builds if hardware validation is needed; otherwise the SDK update criteria are complete.

Before ending a longrun turn, update this file so the next run can continue without full rediscovery.
