# Verification

Record project-specific checks here.

| Check | Command | When To Run | Last Result |
| --- | --- | --- | --- |
| Repository/package discovery | `Get-ChildItem` and targeted `Select-String` over `Packages`, `ProjectSettings`, and text SDK metadata | Before implementation | Unity project detected; not a Git repository; PICO is embedded under `Packages/PICO Unity Integration SDK_3.1.0_20250109`; Quest packages are manifest pins |
| Official version discovery | Query PICO release metadata and Unity package registry | Before implementation | PICO 3.4.0, Oculus XR Plugin 4.5.4, OpenXR Plugin 1.17.0, Meta OpenXR 1.0.4 selected for Unity 2022.3 compatibility |
| JSON parse | Parse `Packages/manifest.json`, `Packages/packages-lock.json`, and active PICO `package.json` | After package edits | Passed: manifest/lock parse; PICO package parse shows `com.unity.xr.picoxr` 3.4.0 |
| Active PICO package check | Count embedded package directories with `package.json` name `com.unity.xr.picoxr` | After PICO update | Passed: only `Packages/PICO Unity Integration SDK_3.4.0_20260227` is active |
| Unity batchmode import | Run discovered Unity editor with `-batchmode -quit -projectPath .` | Final verification when possible | Passed: Unity 2022.3.48f1 batchmode exited with return code 0; 0 compiler errors; 218 compiler warnings |

Evidence rules:

- Prefer commands that already exist in the repo.
- For UI changes, capture browser or screenshot evidence when practical.
- If a command fails, record whether the failure is caused by the current change or pre-existing state.
