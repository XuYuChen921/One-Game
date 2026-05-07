# 91 Unity 灰盒原型场景清单与生成器规格

文档状态：V0.5 已确认  
更新时间：2026-05-07  
所属项目：OneGame

## 1. 文档用途

本文档定义 1.0 灰盒原型生成器的场景清单、生成目录、菜单入口、对象数量和验收标准。

生成器落点工程：

- `/Users/ares/Desktop/OneGame/xr_application_template`

Unity 版本：

- `2022.3.62f2c1`

XR 基线：

- `Assets/Gameplay/Scene/Pico/Pico_VRIF.unity`

## 2. 生成目录

在 Unity 工程中新增：

- `Assets/Gameplay/OneGamePrototype/Scripts`
- `Assets/Gameplay/OneGamePrototype/Editor`
- `Assets/Gameplay/OneGamePrototype/Materials`
- `Assets/Gameplay/OneGamePrototype/Prefabs`
- `Assets/Gameplay/OneGamePrototype/Scenes`
- `Assets/Gameplay/OneGamePrototype/Data`

生成器不修改 BNG Framework 原始目录。

## 3. Editor 菜单

新增 Unity 菜单：

- `OneGame/Prototype/Generate 1.0 Greybox`
- `OneGame/Prototype/Rebuild Current Prototype Scene`
- `OneGame/Prototype/Clear Generated Greybox`
- `OneGame/Prototype/Generate Layout Report`

## 4. 场景清单

| 场景 | 文件名 | 作用 |
|---|---|---|
| 初始教学 | `OG_00_TutorialTraining.unity` | 移动、抓取、武器、采集、传送教学；安全训练区，不允许训练假人真正杀死玩家 |
| 初始家园 | `OG_01_HomeMeadow.unity` | 小屋、背包、储物、农田、采集、工作台、安全生态教学 |
| 新手村 | `OG_02_NewbieVillage.unity` | NPC、商店、工会、委托板、交易假人 |
| 晨风森林 | `OG_03_DawnwindForest.unity` | 野外探索、采集、动物、怪物、副本入口、生态互动样板 |
| 黑石矿道 | `OG_04_BlackstoneMine.unity` | 挖矿、矿兽、裂纹事件、第二章入口、声音和危险样板 |
| 毒蛛洞 | `OG_Dungeon_SpiderCave.unity` | 第一批副本 1 |
| 森林狼穴 | `OG_Dungeon_WolfDen.unity` | 第一批副本 2 |
| 废弃哨站 | `OG_Dungeon_GuardianOutpost.unity` | 第一章结尾副本 |
| 黑石深层 | `OG_Dungeon_BlackstoneDeep.unity` | 第二章入口副本 |

## 5. 坐标规则

- 每个场景玩家出生点固定为 `(0, 1, -8)`，避免 BNG 的 `CharacterController` 初始胶囊体半截低于地面。
- 主传送门一般放在 `(0, 0, 22)`。
- 场景中心保留 8 米半径安全交互区。
- 重复物按 `Grid` 或 `Line` 规则生成。
- 所有生成物命名格式为 `OG_[Scene]_[Type]_[Index]`。
- 每个地面 Plane 下方生成一个不可见的 `*_SafetyCollider` 厚碰撞盒，顶部与地面齐平，用于防止 XR Rig 或物理道具穿过地面。
- 每个场景的 BNG `SmoothLocomotion` 使用灰盒调试速度：行走 `2.2`，疾跑 `3.0`，横移 `1.8`，疾跑横移 `2.4`。

## 6. 对象数量目标

| 场景 | 逻辑元素 | 基础体子模型 | 重点内容 |
|---|---:|---:|---|
| 教学场 | 54 | 110 左右 | 武器架、道具、资源测试、安全训练假人、传送门 |
| 家园 | 68 | 135 左右 | 小屋、储物箱、背包、农田、树木、石头、河流、小动物、安全生态教学 |
| 新手村 | 82 | 180 左右 | 铁匠铺、药铺、杂货店、工会、摊位、NPC、委托板 |
| 晨风森林 | 105 | 190 左右 | 林口、采集区、狼道、蛛网区、营地、3 个副本入口、树荫、水源、火光、动物习性线索 |
| 黑石矿道 | 90 | 170 左右 | 矿洞、矿石、支架、裂纹、矿兽、深层入口、采矿声吸引和裂纹危险提示 |
| 毒蛛洞 | 55 | 110 左右 | 3 房间、蛛网、毒蛛、Boss、奖励箱 |
| 森林狼穴 | 46 | 90 左右 | 3 房间、狼群、Boss、奖励箱 |
| 废弃哨站 | 60 | 130 左右 | 符文门、残影台、守护者机关、Boss |
| 黑石深层 | 66 | 150 左右 | 5 房间、矿脉核心、机关 Boss、锚点残片 |

实际生成器允许略低于目标数量，但必须覆盖每个场景的关键交互。

## 7. 生成内容

执行 `OneGame/Prototype/Generate 1.0 Greybox` 后应生成：

- 灰盒材质库。
- 基础体预制件。
- 9 个灰盒场景。
- 每个场景的玩家出生点。
- 每个场景的不可见安全地板碰撞层。
- 每个场景的传送门。
- 每个场景的 `OGPlayerMovementTuner`，用于运行时兜底修正玩家移动速度。
- 每个场景的 `OGPrototypeHUD`，用于显示生命、体力、饥饿、口渴、精神力、金币、系统日志和 NPC 对话。
- NPC、怪物、资源点、交互物、标牌。
- 晨风森林生态样板对象，包括树荫触发区、水源触发区、火源、诱饵点、动物习性观察点和可调查线索。
- Build Settings 场景列表。
- 布局报告 `Assets/Gameplay/OneGamePrototype/Data/OG_GreyboxLayoutReport.md`。

## 8. 可跑通闭环

第一版灰盒必须能跑通：

- 教学场选择初始武器和道具。
- 教学场训练假人使用安全训练模式，低伤害、低追击、不可致死。
- 玩家身体进入传送门触发区后自动传送，不允许远距离点击、隔墙点击或用手部碰撞误触发。
- 确认传送到家园。
- 家园吃喝、背包、储物、采集、制作。
- 新手村接任务、买卖、委托板、交易假人。
- 晨风森林采集、战斗、副本入口。
- 晨风森林能验证树荫降低口渴、水源补给、火光影响夜晚风险、至少 2 类动物习性和狼 / 毒蛛差异化提示。
- 三个第一批副本的房间推进和奖励箱。
- 黑石矿道采矿、战斗、裂纹事件。
- 黑石矿道能验证采矿声吸引矿兽、裂纹危险提示和矿灯 / 火光对路线判断的帮助。
- 黑石深层击败机关 Boss，获得锚点残片记录。
- 捕捉基础宠物并让宠物跟随和自动攻击。
- 冒险团假面板模拟创建冒险团和接团内委托。

## 9. 验收标准

编辑器验收：

- 菜单存在。
- 9 个场景能生成。
- 重复执行不会叠加旧对象。
- Build Settings 自动包含生成场景。
- 生成对象无 Missing Script。
- 玩家出生点高度不低于 `y=0.95`。
- 每个场景至少存在 1 个 `*_SafetyCollider`。
- BNG 玩家本体高度不低于 `y=0.95`，`MinElevation` 不高于 `-4.5`。
- 每个场景存在 `OGPlayerMovementTuner`。
- 每个场景存在 `OGPrototypeHUD`。
- BNG `SmoothLocomotion` 行走速度不低于 `2.0`，疾跑不低于 `2.8`，横移不低于 `1.5`。
- 每个 `OGScenePortal` 必须开启进入范围自动传送。
- 每个 `OGWeapon` 必须具备 `BNG.Grabbable`、根碰撞体、子碰撞体抓取配置和 `OGWeaponHitbox`。

玩法验收：

- Pico_VRIF 玩家能进入教学场。
- 按 Play 后玩家不会从出生点掉到地面以下。
- 可抓取武器、背包和神秘书本。
- 可用挥击碰撞或扳机近战脉冲攻击训练假人和怪物。
- 可走进传送门范围后自动切换场景。
- 可与 NPC、委托板、商店、储物箱交互。
- 可看到基础 HUD、交互日志和 NPC 对话面板。
- 可采集、制作、战斗、拾取。
- 可完成从家园到新手村再到晨风森林的第一小时流程。
- 可在晨风森林通过环境规则改变口渴、危险或路线选择。

TA 验收：

- 每个元素的颜色和形体能看懂用途。
- 每个对象命名清楚。
- 重要对象有文字标牌。
- 后续可以直接替换基础体为正式美术资源。
