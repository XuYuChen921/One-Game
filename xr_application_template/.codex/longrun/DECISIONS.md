# Decisions

Record durable decisions that future Codex runs should not rediscover.

| Date | Decision | Reason | Consequence |
| --- | --- | --- | --- |
| 2026-04-29 | Keep Unity editor at `2022.3.48f1c1` and only update SDK/package versions compatible with that editor. | The objective is SDK update, not an editor migration. | Meta OpenXR 2.x is not selected because available 2.x packages require Unity 6000. |
| 2026-04-29 | Treat `com.unity.xr.oculus`, `com.unity.xr.openxr`, and `com.unity.xr.meta-openxr` as the Quest/Meta SDK surface present in this project. | No separate Meta/Oculus SDK embedded package is present; these are the active Quest-related package pins. | Update Oculus XR and OpenXR; keep Meta OpenXR on latest Unity 2022.3-compatible 1.x version. |
| 2026-04-29 | Back up the existing PICO embedded package before replacing it. | The workspace is not a Git repository. | Old SDK files remain recoverable under `.codex/longrun/backups`. |
