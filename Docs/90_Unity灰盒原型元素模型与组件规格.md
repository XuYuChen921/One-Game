# 90 Unity 灰盒原型元素模型与组件规格

文档状态：V0.4 已确认  
更新时间：2026-05-07  
所属项目：OneGame

## 1. 文档用途

本文档定义 1.0 灰盒原型中每类游戏元素的基础模型、尺寸、颜色、组件和脚本挂载规则。

灰盒原型目标不是最终美术，而是让 Unity 中的基础体先跑通核心玩法闭环，方便后续 TA 替换正式模型和材质。

## 2. 基础规则

- 可见游戏元素优先使用 Unity 内置 `Cube`、`Sphere`、`Capsule`、`Cylinder`、`Plane`。
- 玩家、手部、抓取、传送和底层 VR 交互允许复用 BNG Framework。
- 所有生成对象命名格式为 `OG_[Scene]_[Type]_[Index]`。
- 所有交互对象需要有 Collider。
- 可抓取物需要 `Rigidbody` 和 `BNG.Grabbable`。
- 可被攻击对象需要 `OGHealth`。
- 可采集对象需要 `OGResourceNode`。
- 可拾取对象需要 `OGPickupItem`。
- 传送门必须使用进入触发区自动传送，不允许远距离、隔墙或点击式传送。
- 玩家 Rig 需要生成器写入 BNG `SmoothLocomotion` 调试速度，并由 `OGPlayerMovementTuner` 在运行时兜底修正。
- 每个场景需要运行时 HUD，显示基础状态、交互日志和 NPC 对话。
- 每个重要对象需要 `OGPrototypeLabel` 标牌，方便在灰盒中识别。

## 3. 颜色规范

| 类型 | 颜色 | 用途 |
|---|---|---|
| 草地 | 绿色 | 家园、森林地面 |
| 木材 | 棕色 | 小屋、树干、柜台、委托板 |
| 石头 | 灰色 | 石头、矿道、岩壁 |
| 矿石 | 深灰 + 蓝色 | 黑石矿、可采矿点 |
| NPC | 按职业色 | 区分功能 |
| 怪物 | 红 / 紫 / 黑 | 敌对对象 |
| 宠物 | 青绿色 | 可驯服或已驯服对象 |
| 传送门 | 蓝 / 紫 | 场景切换 |
| 神秘书本 | 金白 | 核心 UI 道具 |
| 背包格子 | 半透明蓝 | 背包空间 |
| 任务 / 委托 | 黄色 | 可接任务提示 |
| 危险 | 红色 | 敌人、Boss、裂纹事件 |
| 环境规则 | 青蓝 / 淡黄 / 半透明绿 | 树荫、水源、火光、毒雾等生态触发区 |

## 4. 元素模型表

| 元素 | 基础模型 | 建议尺寸 | 颜色 | 脚本和组件 |
|---|---|---|---|---|
| 地面 | Plane | 60x60 到 120x120 | 草绿 / 灰 / 深灰 | Collider |
| 小屋主体 | Cube | 6,3,5 | 浅棕 | BoxCollider |
| 屋顶 | Cube | 6.5,0.4,5.5 | 深棕 | BoxCollider |
| 门 | Cube | 1.2,2,0.15 | 深棕 | `OGDoorInteractable` |
| NPC | Capsule + Sphere | 0.7,1.8,0.7 | 按职业色 | `OGNpcActor`, `OGDialogue`, `OGQuestGiver` |
| 怪物 | Capsule / Sphere | 1.2,0.8,1.8 | 红 / 紫 / 黑 | `OGEnemyAI`, `OGHealth`, `OGDropTable` |
| 教学训练假人 | Capsule / Sphere | 1.2,0.8,1.8 | 红 + 安全标签 | `OGEnemyAI` 安全训练模式、`OGHealth`, `OGDropTable` |
| 宠物 | Capsule | 0.7,0.5,1 | 青绿 | `OGPetTameable`, `OGPetCompanion` |
| 树 | Cylinder + Sphere | 0.4,3,0.4 + 2 | 棕 + 绿 | `OGResourceNode` |
| 石头 | Sphere | 1.2,0.8,1 | 灰 | `OGResourceNode` |
| 矿石 | Cube / Sphere | 1,1,1 | 深灰 + 蓝光 | `OGResourceNode` |
| 草药 | Cylinder + Sphere | 0.2,0.4,0.2 | 亮绿 | `OGPickupItem` |
| 河流 | Cube | 20,0.05,3 | 半透明蓝 | Trigger |
| 树荫触发区 | Cube / Cylinder Trigger | 按树冠覆盖范围 | 半透明绿 | Trigger；生态样板阶段用于降低口渴速度 |
| 火源 | Cylinder + Sphere | 0.6,0.4,0.6 + 0.8 | 橙 / 黄 | Collider；生态样板阶段用于夜晚安全和生物距离规则 |
| 诱饵点 | Sphere / Cube | 0.35 | 黄绿 | `OGPickupItem` 或 Trigger；生态样板阶段用于动物靠近测试 |
| 可调查线索 | Cube / Sphere | 0.3 到 0.8 | 黄色 / 金白 | `OGMapMarker` 或 `OGInteractable`；用于蛛网、毛发、爪痕、残片 |
| 传送门 | Cylinder + Sphere | 3,0.2,3 + 2.4 | 蓝 / 紫 | `OGScenePortal`，进入触发区自动传送 |
| 神秘书本 | Cube | 0.35,0.08,0.5 | 金白 | `OGMysticBook`, `BNG.Grabbable` |
| 背包 | Cube + 16 小 Cube | 0.7,0.5,0.3 | 棕 + 半透明蓝 | `OGBackpack`, `BNG.Grabbable` |
| 储物箱 | Cube | 1.2,0.7,0.7 | 棕 | `OGStorageChest` |
| 工作台 | Cube | 2,0.8,1 | 木色 | `OGCraftingStation` |
| 熔炉 | Cube + Cylinder | 1.5,1.4,1.5 | 深灰 + 橙 | `OGForgeStation` |
| 炼药炉 | Sphere + Cylinder | 1.2 | 紫 / 铜 | `OGAlchemyStation` |
| 农田 | Cube | 2,0.05,2 | 深土色 | `OGFarmPlot` |
| 武器 | Cube / Cylinder | 按类型 | 铁灰 / 木色 | `OGWeapon`, `BNG.Grabbable`, 根碰撞体, `GrabbableChild`, `OGWeaponHitbox` |
| 弓箭 | Cylinder + Cube | 1.2 | 木色 | `OGRangedWeapon`, `BNG.Grabbable`, 根碰撞体, `GrabbableChild` |
| 法杖 | Cylinder + Sphere | 1.3 | 紫 / 金 | `OGSpellCaster`, `BNG.Grabbable`, 根碰撞体, `GrabbableChild` |
| 枪械 | Cube + Cylinder | 0.8 | 深灰 | `OGGunWeapon`, `BNG.Grabbable`, 根碰撞体, `GrabbableChild` |
| 护盾 | Cube | 0.8,1,0.12 | 蓝灰 | `OGShield`, `BNG.Grabbable` |
| 委托板 | Cube | 3,2,0.2 | 深木色 | `OGCommissionBoard` |
| 商店柜台 | Cube | 3,1,1 | 棕 | `OGVendor` |
| 掉落物 | Sphere / Cube | 0.35 | 按类型 | `OGPickupItem` |
| 路标 | Cylinder + Cube | 0.2,2,0.2 | 木色 + 白牌 | `OGMapMarker` |
| 副本门 | Cube + Sphere | 4,3,0.4 | 暗紫 | `OGDungeonEntrance` |

## 5. 脚本职责

| 脚本 | 职责 |
|---|---|
| `OGGameState` | 玩家状态、金币、任务、背包、称号和场景进度 |
| `OGPlayerMovementTuner` | 灰盒运行时玩家移动速度兜底修正 |
| `OGPrototypeHUD` | 世界空间 HUD，显示状态、日志和 NPC 对话 |
| `OGPrototypeSaveService` | 单机 JSON 存档 |
| `OGScenePortal` | 场景传送，玩家身体进入触发区后自动传送 |
| `OGInteractable` | 统一交互基类 |
| `OGNpcActor` | NPC 对话和任务入口，并把当前台词推送到 HUD 对话面板 |
| `OGVendor` | 基础买卖、补给和修理 |
| `OGCommissionBoard` | 委托接取、完成和奖励 |
| `OGBackpack` | 主背包和贴身背包入口 |
| `OGPickupItem` | 可拾取物品 |
| `OGResourceNode` | 采集资源点 |
| `OGCraftingStation` | 工作台、熔炉、炼药炉、修理台 |
| `OGPlayerVitals` | 生命、体力、饥饿、口渴、精神力 |
| `OGWeapon` | 近战武器、耐久、挥击碰撞命中和扳机近战脉冲 |
| `OGWeaponHitbox` | 武器子碰撞体命中转发，保证组合武器能攻击 |
| `OGRangedWeapon` | 弓箭类远程武器 |
| `OGGunWeapon` | 枪械类武器 |
| `OGSpellCaster` | 法杖和法术投射物 |
| `OGShield` | 护盾格挡占位 |
| `OGHealth` | 血量和死亡 |
| `OGEnemyAI` | 简单巡逻、追击、攻击和掉落 |
| `OGPetTameable` | 低血量 + 道具驯服 |
| `OGPetCompanion` | 宠物跟随和自动攻击 |
| `OGDungeonController` | 副本房间推进和奖励箱 |
| `OGPrototypeLabel` | 灰盒标牌 |

## 5.1 生态样板建议新增脚本

以下脚本为后续生态互动样板建议新增，当前文档只定义方向，不表示现有工程已经实现。

| 建议脚本 | 职责 |
|---|---|
| `OGEnvironmentVolume` | 定义树荫、水源、火光、毒雾、高温等空间效果 |
| `OGPlayerEnvironmentSensor` | 检测玩家当前处于哪些环境影响中，并影响口渴、精神力或伤害 |
| `OGCreatureSenses` | 处理动物和怪物对距离、声音、火光、诱饵的基础感知 |
| `OGCreatureHabitAgent` | 根据动物或怪物习性执行逃跑、靠近、巡逻、反击、进食 |
| `OGNpcMemory` | 记录 NPC 对玩家关键行为的轻量记忆 |
| `OGRelationState` | 管理 NPC 好感、信任和评价标签 |
| `OGInterestPoint` | 统一表示可调查、可修理、可破坏、可放置、可触发目标 |
| `OGAreaActivationGroup` | 控制区域内对象分批激活和休眠，降低 VR 性能压力 |

## 6. 第一版边界

第一版灰盒实现：

- 单机核心闭环。
- BNG 抓取和基础 VR 交互。
- 世界空间 HUD、基础日志和 NPC 对话显示。
- 场景传送。
- 基础任务、采集、制作、战斗、宠物、交易假人、冒险团假面板。
- 晨风森林生态互动最小样板，包括树荫、水源、火光、动物习性和可调查线索的灰盒验证。

第一版不实现：

- 真多人联网。
- 最终美术。
- 完整经济平衡。
- 完整排行榜。
- 完整语音。
- 完整高级 UI。
- 沙漠、灰岩、冰原正式内容。
