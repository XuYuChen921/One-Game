# OneGame 1.0 Greybox Route Report

Generated at: 2026-05-08 00:22:50

## Build Settings

- OK: all route scenes are present in Build Settings.

## Global Portal Target Check

- OK: OG_00_TutorialTraining portal `OG_Tutorial_Portal_前往家园` lands at `OG_01_HomeMeadow/FromTutorial`, 4.40m from reverse portal `OG_Home_Portal_返回教学场`, facing scene content.
- OK: OG_01_HomeMeadow portal `OG_Home_Portal_前往新手村` lands at `OG_02_NewbieVillage/FromHome`, 4.40m from reverse portal `OG_Village_Portal_返回家园`, facing scene content.
- OK: OG_01_HomeMeadow portal `OG_Home_Portal_返回教学场` lands at `OG_00_TutorialTraining/FromHome`, 4.40m from reverse portal `OG_Tutorial_Portal_前往家园`, facing scene content.
- OK: OG_02_NewbieVillage portal `OG_Village_Portal_返回家园` lands at `OG_01_HomeMeadow/FromVillage`, 4.40m from reverse portal `OG_Home_Portal_前往新手村`, facing scene content.
- OK: OG_02_NewbieVillage portal `OG_Village_Portal_前往晨风森林` lands at `OG_03_DawnwindForest/FromVillage`, 4.40m from reverse portal `OG_Forest_Portal_返回新手村`, facing scene content.
- OK: OG_02_NewbieVillage portal `OG_Village_Portal_前往黑石矿道` lands at `OG_04_BlackstoneMine/FromVillage`, 4.40m from reverse portal `OG_Mine_Portal_返回新手村`, facing scene content.
- OK: OG_03_DawnwindForest portal `OG_DungeonEntrance_废弃守护者哨站` lands at `OG_Dungeon_GuardianOutpost/FromForest`, 5.00m from reverse portal `OG_GuardianOutpost_Portal_出口`, facing scene content.
- OK: OG_03_DawnwindForest portal `OG_DungeonEntrance_森林狼穴` lands at `OG_Dungeon_WolfDen/FromForest`, 5.00m from reverse portal `OG_WolfDen_Portal_出口`, facing scene content.
- OK: OG_03_DawnwindForest portal `OG_DungeonEntrance_毒蛛洞` lands at `OG_Dungeon_SpiderCave/FromForest`, 5.00m from reverse portal `OG_SpiderCave_Portal_出口`, facing scene content.
- OK: OG_03_DawnwindForest portal `OG_Forest_Portal_返回新手村` lands at `OG_02_NewbieVillage/FromForest`, 4.40m from reverse portal `OG_Village_Portal_前往晨风森林`, facing scene content.
- OK: OG_04_BlackstoneMine portal `OG_DungeonEntrance_黑石深层` lands at `OG_Dungeon_BlackstoneDeep/FromMine`, 5.00m from reverse portal `OG_BlackstoneDeep_Portal_出口`, facing scene content.
- OK: OG_04_BlackstoneMine portal `OG_Mine_Portal_返回新手村` lands at `OG_02_NewbieVillage/FromMine`, 4.40m from reverse portal `OG_Village_Portal_前往黑石矿道`, facing scene content.
- OK: OG_Dungeon_SpiderCave portal `OG_SpiderCave_Portal_出口` lands at `OG_03_DawnwindForest/FromSpiderCave`, 4.40m from reverse portal `OG_DungeonEntrance_毒蛛洞`, facing scene content.
- OK: OG_Dungeon_WolfDen portal `OG_WolfDen_Portal_出口` lands at `OG_03_DawnwindForest/FromWolfDen`, 4.40m from reverse portal `OG_DungeonEntrance_森林狼穴`, facing scene content.
- OK: OG_Dungeon_GuardianOutpost portal `OG_GuardianOutpost_Portal_出口` lands at `OG_03_DawnwindForest/FromGuardianOutpost`, 4.40m from reverse portal `OG_DungeonEntrance_废弃守护者哨站`, facing scene content.
- OK: OG_Dungeon_BlackstoneDeep portal `OG_BlackstoneDeep_Portal_出口` lands at `OG_04_BlackstoneMine/FromBlackstoneDeep`, 4.40m from reverse portal `OG_DungeonEntrance_黑石深层`, facing scene content.
- OK: all portal target scenes, spawn points, and arrival offsets are valid.

## First Hour Route

- OK: 教学场进入家园 via `OG_Tutorial_Portal_前往家园`.
- OK: 家园进入新手村 via `OG_Home_Portal_前往新手村`.
- OK: 新手村进入晨风森林 via `OG_Village_Portal_前往晨风森林`.
- OK: 晨风森林进入毒蛛洞 via `OG_DungeonEntrance_毒蛛洞`.
- OK: 毒蛛洞返回晨风森林 via `OG_SpiderCave_Portal_出口`.

- OK: route complete.

## Second Chapter Entry Route

- OK: 晨风森林返回新手村 via `OG_Forest_Portal_返回新手村`.
- OK: 新手村进入黑石矿道 via `OG_Village_Portal_前往黑石矿道`.
- OK: 黑石矿道进入黑石深层 via `OG_DungeonEntrance_黑石深层`.
- OK: 黑石深层返回黑石矿道 via `OG_BlackstoneDeep_Portal_出口`.

- OK: route complete.

## Scene Portal Summary

### OG_00_TutorialTraining

- Spawn points: PlayerStart, FromHome
- Portals: 1
  - `OG_Tutorial_Portal_前往家园` -> `OG_01_HomeMeadow` / `FromTutorial`

### OG_01_HomeMeadow

- Spawn points: PlayerStart, FromTutorial, FromVillage
- Portals: 2
  - `OG_Home_Portal_前往新手村` -> `OG_02_NewbieVillage` / `FromHome`
  - `OG_Home_Portal_返回教学场` -> `OG_00_TutorialTraining` / `FromHome`

### OG_02_NewbieVillage

- Spawn points: FromForest, FromHome, FromMine, PlayerStart
- Portals: 3
  - `OG_Village_Portal_返回家园` -> `OG_01_HomeMeadow` / `FromVillage`
  - `OG_Village_Portal_前往晨风森林` -> `OG_03_DawnwindForest` / `FromVillage`
  - `OG_Village_Portal_前往黑石矿道` -> `OG_04_BlackstoneMine` / `FromVillage`

### OG_03_DawnwindForest

- Spawn points: FromGuardianOutpost, FromVillage, FromWolfDen, PlayerStart, FromSpiderCave
- Portals: 4
  - `OG_DungeonEntrance_废弃守护者哨站` -> `OG_Dungeon_GuardianOutpost` / `FromForest`
  - `OG_DungeonEntrance_森林狼穴` -> `OG_Dungeon_WolfDen` / `FromForest`
  - `OG_DungeonEntrance_毒蛛洞` -> `OG_Dungeon_SpiderCave` / `FromForest`
  - `OG_Forest_Portal_返回新手村` -> `OG_02_NewbieVillage` / `FromForest`

### OG_04_BlackstoneMine

- Spawn points: PlayerStart, FromVillage, FromBlackstoneDeep
- Portals: 2
  - `OG_DungeonEntrance_黑石深层` -> `OG_Dungeon_BlackstoneDeep` / `FromMine`
  - `OG_Mine_Portal_返回新手村` -> `OG_02_NewbieVillage` / `FromMine`

### OG_Dungeon_SpiderCave

- Spawn points: PlayerStart, FromForest
- Portals: 1
  - `OG_SpiderCave_Portal_出口` -> `OG_03_DawnwindForest` / `FromSpiderCave`

### OG_Dungeon_WolfDen

- Spawn points: PlayerStart, FromForest
- Portals: 1
  - `OG_WolfDen_Portal_出口` -> `OG_03_DawnwindForest` / `FromWolfDen`

### OG_Dungeon_GuardianOutpost

- Spawn points: FromForest, PlayerStart
- Portals: 1
  - `OG_GuardianOutpost_Portal_出口` -> `OG_03_DawnwindForest` / `FromGuardianOutpost`

### OG_Dungeon_BlackstoneDeep

- Spawn points: PlayerStart, FromMine
- Portals: 1
  - `OG_BlackstoneDeep_Portal_出口` -> `OG_04_BlackstoneMine` / `FromBlackstoneDeep`

## Summary

- Errors: 0
- Warnings: 0
- Routes checked: 2
- Route steps checked: 9
- Scenes checked: 9

