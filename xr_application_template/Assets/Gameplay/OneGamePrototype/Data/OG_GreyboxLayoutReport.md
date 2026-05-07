# OneGame 1.0 Greybox Layout Report

Generated scenes:

- `OG_00_TutorialTraining.unity` - 初始教学场
- `OG_01_HomeMeadow.unity` - 初始家园
- `OG_02_NewbieVillage.unity` - 新手村
- `OG_03_DawnwindForest.unity` - 晨风森林
- `OG_04_BlackstoneMine.unity` - 黑石矿道
- `OG_Dungeon_SpiderCave.unity` - 毒蛛洞
- `OG_Dungeon_WolfDen.unity` - 森林狼穴
- `OG_Dungeon_GuardianOutpost.unity` - 废弃守护者哨站
- `OG_Dungeon_BlackstoneDeep.unity` - 黑石深层

Main rules:

- `PlayerStart` is scene-authored per map: tutorial starts at training entry, home starts near the soul anchor, field scenes start at their narrative entry side.
- `OG_SceneRoot` owns all generated greybox objects.
- Objects use Unity primitive shapes plus OneGame prototype scripts.
- BNG is reused for XR Rig and grabbable support.
- First version is single-player; multiplayer is simulated by NPC panels.
- Every generated ground owns an invisible `_SafetyCollider` cube below the visual plane.
- Scene travel uses the newbie village as the public hub, while the home meadow stays a private soul-anchor space.
- Arrival spawn points are placed beside the correct reverse portal, kept outside confirm distance, and rotated toward current scene content.
- `PlayerStart` is reserved for first entry, death/fallback recovery, and editor smoke testing; normal cross-scene travel targets named `From...` spawns.
- Ecology volumes now drive shade, water, fire safety, heat, and poison mist effects through `OGEnvironmentVolume` plus `OGPlayerEnvironmentSensor`.
- Animals and monsters use `OGCreatureHabitAgent`: small animals react to bait and player distance, while wolves/spiders reduce aggression near fire.
