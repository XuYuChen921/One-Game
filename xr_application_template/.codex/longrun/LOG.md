# Log

Add concise chronological notes. Prefer evidence and outcomes over narration.

| Time | Event | Evidence |
| --- | --- | --- |
| 2026-04-29 10:40:00 +08:00 | Initialized longrun protocol for SDK update task. | `.codex/longrun/*` and `AGENTS.md` created by init script |
| 2026-04-29 10:44:59 +08:00 | Discovered current package layout and target versions. | Unity `2022.3.48f1c1`; PICO embedded package 3.1.2; Unity registry targets Oculus XR 4.5.4, OpenXR 1.17.0, Meta OpenXR 1.0.4; PICO release tag `release_3.4.0` |
| 2026-04-29 10:46:00 +08:00 | Updated Quest/Meta package pins. | Manifest/lock parse shows Oculus XR 4.5.4, OpenXR 1.17.0, Meta OpenXR 1.0.4 |
| 2026-04-29 10:55:00 +08:00 | Replaced embedded PICO package with 3.4.0. | Old 3.1.2 package moved to `.codex/longrun/backups`; active package is `Packages/PICO Unity Integration SDK_3.4.0_20260227` |
| 2026-04-29 11:01:09 +08:00 | Verified project import/compile with Unity batchmode. | `.codex/longrun/logs/unity-batchmode-20260429-1050.log`; return code 0; 0 `error CS`; 218 `warning CS` |
