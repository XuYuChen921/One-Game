using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using OneGamePrototype;
using UnityEditor;
using UnityEngine;

namespace OneGamePrototype.EditorTools {

    public static class OGDefinitionDatabaseGenerator {
        const string RootPath = "Assets/Gameplay/OneGamePrototype";
        const string DataPath = RootPath + "/Data";
        const string DefinitionsPath = DataPath + "/Definitions";
        const string ItemsPath = DefinitionsPath + "/Items";
        const string QuestsPath = DefinitionsPath + "/Quests";
        const string RecipesPath = DefinitionsPath + "/Recipes";
        const string ResourcesPath = DefinitionsPath + "/Resources";
        const string WeaponsPath = DefinitionsPath + "/Weapons";
        const string EnemiesPath = DefinitionsPath + "/Enemies";
        const string RuntimeResourcesPath = RootPath + "/Resources";
        const string RuntimeDatabaseFolderPath = RuntimeResourcesPath + "/OneGame";
        const string DatabaseAssetPath = RuntimeDatabaseFolderPath + "/OG_DefinitionDatabase.asset";
        const string ReportPath = DataPath + "/OG_DefinitionDatabaseReport.md";

        [MenuItem("OneGame/Prototype/Data/Generate Default Definition Database")]
        public static void GenerateDefaultDefinitionDatabaseMenu() {
            GenerateDefaultDefinitionDatabaseBatch();
        }

        public static void GenerateDefaultDefinitionDatabaseBatch() {
            Directory.CreateDirectory(DataPath);
            EnsureFolder(DefinitionsPath);
            EnsureFolder(ItemsPath);
            EnsureFolder(QuestsPath);
            EnsureFolder(RecipesPath);
            EnsureFolder(ResourcesPath);
            EnsureFolder(WeaponsPath);
            EnsureFolder(EnemiesPath);
            EnsureFolder(RuntimeResourcesPath);
            EnsureFolder(RuntimeDatabaseFolderPath);

            var database = LoadOrCreate<OGDefinitionDatabase>(DatabaseAssetPath);
            database.items = BuildItems();
            database.quests = BuildQuests();
            database.recipes = BuildRecipes();
            database.resourceNodes = BuildResourceNodes();
            database.weapons = BuildWeapons();
            database.enemies = BuildEnemies();
            database.starterItems = BuildStarterItems();

            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            WriteReport(database);
            Debug.Log("OneGame definition database generated. See " + ReportPath);
        }

        static List<OGItemDefinition> BuildItems() {
            var result = new List<OGItemDefinition>();
            var seeds = new ItemSeed[] {
                new ItemSeed("food_berry", "浆果食物", "食物", 10),
                new ItemSeed("water_flask", "水壶", "补给", 5),
                new ItemSeed("contract_stone", "契约石", "任务", 5),
                new ItemSeed("wood", "木材", "材料", 20),
                new ItemSeed("stone", "石头", "材料", 20),
                new ItemSeed("herb", "草药", "材料", 20),
                new ItemSeed("arrow_basic", "基础箭矢", "弹药", 20),
                new ItemSeed("bullet_basic", "基础子弹", "弹药", 20),
                new ItemSeed("potion_minor", "小型药剂", "消耗品", 5),
                new ItemSeed("ore_blackstone", "黑石矿", "矿物", 20),
                new ItemSeed("ingot_blackstone", "黑石锭", "材料", 20),
                new ItemSeed("spider_silk", "蛛丝", "材料", 20),
                new ItemSeed("wolf_fang", "狼牙", "材料", 20),
                new ItemSeed("monster_material", "怪物材料", "材料", 20),
                new ItemSeed("anchor_fragment_record", "锚点残片记录", "线索", 1),
                new ItemSeed("simple_tool", "简易工具", "工具", 1),
                new ItemSeed("farm_blueprint", "基础农田图纸", "图纸", 1),
                new ItemSeed("pen_blueprint", "基础畜栏图纸", "图纸", 1),
                new ItemSeed("seed_turnip", "萝卜种子", "种子", 20),
                new ItemSeed("seed_wheat", "小麦种子", "种子", 20),
                new ItemSeed("feed_basic", "基础饲料包", "宠物", 10),
                new ItemSeed("bandage_basic", "粗制绷带", "消耗品", 10),
                new ItemSeed("torch_basic", "火把", "工具", 1),
                new ItemSeed("map_forest_edge", "林口地图", "地图", 1),
                new ItemSeed("antidote_basic", "初级解毒药", "消耗品", 5),
                new ItemSeed("coal_small", "煤炭小包", "材料", 20),
                new ItemSeed("sword", "新手长剑", "武器", 1),
                new ItemSeed("axe", "生活斧", "工具", 1),
                new ItemSeed("hammer", "铁头短锤", "武器", 1),
                new ItemSeed("pickaxe", "采矿镐", "工具", 1),
                new ItemSeed("pick", "采矿镐", "工具", 1),
                new ItemSeed("hoe", "农用锄", "工具", 1),
                new ItemSeed("sickle", "采集镰刀", "工具", 1),
                new ItemSeed("fishing_rod", "简易鱼竿", "工具", 1),
                new ItemSeed("repair_hammer", "修理锤", "工具", 1),
                new ItemSeed("spear", "木柄长矛", "武器", 1),
                new ItemSeed("knife", "猎人短刀", "武器", 1),
                new ItemSeed("bow", "练习木弓", "武器", 1),
                new ItemSeed("shield", "旧木盾", "防具", 1),
                new ItemSeed("gun", "老旧短枪", "武器", 1),
                new ItemSeed("staff", "学徒法杖", "武器", 1)
            };

            for (int i = 0; i < seeds.Length; i++) {
                var seed = seeds[i];
                var item = LoadOrCreate<OGItemDefinition>(ItemsPath + "/OG_Item_" + SafeFileName(seed.Id) + ".asset");
                item.itemId = seed.Id;
                item.displayName = seed.Name;
                item.category = seed.Category;
                item.maxStack = seed.MaxStack;
                item.defaultDurability = 100f;
                EditorUtility.SetDirty(item);
                result.Add(item);
            }

            return result;
        }

        static List<OGQuestDefinition> BuildQuests() {
            var result = new List<OGQuestDefinition>();
            var seeds = new QuestSeed[] {
                new QuestSeed("tutorial_start", "初始教学", "教学"),
                new QuestSeed("village_register", "开拓者登记", "主线"),
                new QuestSeed("forest_entry", "晨风森林入口调查", "主线"),
                new QuestSeed("mine_entry", "黑石矿道入口调查", "主线"),
                new QuestSeed("trade_dummy", "交易假人测试", "测试"),
                new QuestSeed("daily_gathering", "日常采集委托", "委托", true),
                new QuestSeed("crack_event", "裂纹稳定委托", "事件", true),
                new QuestSeed("adventure_group_create", "冒险团模拟登记", "冒险团"),
                new QuestSeed("pet_first_companion", "第一只伙伴宠物", "宠物"),
                new QuestSeed("tutorial_movement", "基础移动教学", "教学"),
                new QuestSeed("tutorial_backpack", "背包教学", "教学"),
                new QuestSeed("tutorial_survival", "生存状态教学", "教学"),
                new QuestSeed("tutorial_tool", "工具试用", "教学"),
                new QuestSeed("tutorial_weapon", "武器试用", "教学"),
                new QuestSeed("tutorial_sim_battle", "模拟入侵战", "教学"),
                new QuestSeed("tutorial_world_image", "世界观影像", "教学"),
                new QuestSeed("home_anchor", "确认家园锚点", "家园"),
                new QuestSeed("home_first_day", "我的第一天", "家园"),
                new QuestSeed("home_storage", "第一次存储", "家园"),
                new QuestSeed("home_light_build", "轻建设整理", "家园"),
                new QuestSeed("commission_register", "开拓者登记", "委托"),
                new QuestSeed("commission_durability", "耐久检查", "委托"),
                new QuestSeed("commission_first_trade", "第一次交易", "委托"),
                new QuestSeed("commission_farm_prepare", "农田准备", "委托"),
                new QuestSeed("commission_pen_repair", "畜栏修补", "委托"),
                new QuestSeed("commission_wood_supply", "村庄木材补给", "委托", true),
                new QuestSeed("commission_stone_supply", "石材收集", "委托", true),
                new QuestSeed("commission_herb_supply", "药铺需要草药", "委托", true),
                new QuestSeed("commission_forest_scout", "调查森林入口", "委托"),
                new QuestSeed("commission_spider_web", "清理林口蛛网", "委托")
            };

            for (int i = 0; i < seeds.Length; i++) {
                var seed = seeds[i];
                var quest = LoadOrCreate<OGQuestDefinition>(QuestsPath + "/OG_Quest_" + SafeFileName(seed.Id) + ".asset");
                quest.questId = seed.Id;
                quest.displayName = seed.Name;
                quest.category = seed.Category;
                quest.repeatable = seed.Repeatable;
                EditorUtility.SetDirty(quest);
                result.Add(quest);
            }

            return result;
        }

        static List<OGRecipeDefinition> BuildRecipes() {
            var result = new List<OGRecipeDefinition>();
            result.Add(BuildRecipe("workbench_simple_tool", "制作简易工具", "工作台", "simple_tool", 1, 1,
                new OGItemStackDefinition("wood", 2),
                new OGItemStackDefinition("stone", 1)));
            result.Add(BuildRecipe("forge_blackstone_ingot", "熔炼黑石锭", "熔炉", "ingot_blackstone", 1, 20,
                new OGItemStackDefinition("ore_blackstone", 2),
                new OGItemStackDefinition("wood", 1)));
            result.Add(BuildRecipe("alchemy_minor_potion", "调制小型药剂", "炼药炉", "potion_minor", 1, 5,
                new OGItemStackDefinition("herb", 2),
                new OGItemStackDefinition("water_flask", 1)));
            return result;
        }

        static OGRecipeDefinition BuildRecipe(string id, string displayName, string stationType, string outputItemId, int outputCount, int outputMaxStack, params OGItemStackDefinition[] requiredItems) {
            var recipe = LoadOrCreate<OGRecipeDefinition>(RecipesPath + "/OG_Recipe_" + SafeFileName(id) + ".asset");
            recipe.recipeId = id;
            recipe.displayName = displayName;
            recipe.stationType = stationType;
            recipe.outputItemId = outputItemId;
            recipe.outputCount = outputCount;
            recipe.outputMaxStackOverride = outputMaxStack;
            recipe.requiredItems = new List<OGItemStackDefinition>(requiredItems);
            EditorUtility.SetDirty(recipe);
            return recipe;
        }

        static List<OGResourceNodeDefinition> BuildResourceNodes() {
            var result = new List<OGResourceNodeDefinition>();
            result.Add(BuildResourceNode("tree_wood", "树木", "wood", "axe", 2, 1, 20f));
            result.Add(BuildResourceNode("stone_ore", "石块", "stone", "pickaxe,pick", 2, 1, 20f));
            result.Add(BuildResourceNode("herb_patch", "草药丛", "herb", "sickle", 1, 1, 18f));
            result.Add(BuildResourceNode("blackstone_ore", "黑石矿脉", "ore_blackstone", "pickaxe,pick", 3, 1, 28f));
            return result;
        }

        static OGResourceNodeDefinition BuildResourceNode(string id, string displayName, string outputItemId, string requiredToolIds, int hitsRequired, int amountPerHarvest, float respawnSeconds) {
            var node = LoadOrCreate<OGResourceNodeDefinition>(ResourcesPath + "/OG_ResourceNode_" + SafeFileName(id) + ".asset");
            node.resourceNodeId = id;
            node.displayName = displayName;
            node.outputItemId = outputItemId;
            node.requiredToolIds = requiredToolIds;
            node.hitsRequired = hitsRequired;
            node.amountPerHarvest = amountPerHarvest;
            node.respawnSeconds = respawnSeconds;
            EditorUtility.SetDirty(node);
            return node;
        }

        static List<OGWeaponDefinition> BuildWeapons() {
            var result = new List<OGWeaponDefinition>();
            var seeds = new WeaponSeed[] {
                new WeaponSeed("sword", "新手长剑", "近战", 12f, 100f, 1f, 0.15f, 0.75f, 1.6f, 70f, 0.45f),
                new WeaponSeed("axe", "生活斧", "工具", 9f, 100f, 1.2f, 0.14f, 0.75f, 1.45f, 65f, 0.55f),
                new WeaponSeed("hammer", "铁头短锤", "近战", 14f, 120f, 1.4f, 0.14f, 0.8f, 1.45f, 65f, 0.65f),
                new WeaponSeed("pickaxe", "采矿镐", "工具", 8f, 110f, 1.1f, 0.13f, 0.72f, 1.45f, 65f, 0.55f),
                new WeaponSeed("spear", "木柄长矛", "近战", 15f, 95f, 1f, 0.14f, 0.65f, 2.05f, 55f, 0.55f),
                new WeaponSeed("knife", "猎人短刀", "近战", 8f, 80f, 0.7f, 0.12f, 0.55f, 1.05f, 85f, 0.32f),
                new WeaponSeed("bow", "练习木弓", "远程", 10f, 90f, 0.8f, 0.1f, 0.7f, 1.5f, 70f, 0.6f),
                new WeaponSeed("staff", "学徒法杖", "法术", 18f, 100f, 1f, 0.1f, 0.8f, 1.7f, 75f, 0.8f),
                new WeaponSeed("gun", "老旧短枪", "远程", 22f, 90f, 1f, 0.1f, 0.7f, 1.4f, 70f, 0.75f),
                new WeaponSeed("bng_weapon", "BNG 通用武器", "BNG", 25f, 100f, 1f, 0.15f, 0.8f, 1.7f, 70f, 0.45f)
            };

            for (int i = 0; i < seeds.Length; i++) {
                var seed = seeds[i];
                var weapon = LoadOrCreate<OGWeaponDefinition>(WeaponsPath + "/OG_Weapon_" + SafeFileName(seed.Id) + ".asset");
                weapon.weaponId = seed.Id;
                weapon.displayName = seed.Name;
                weapon.category = seed.Category;
                weapon.damage = seed.Damage;
                weapon.durability = seed.Durability;
                weapon.durabilityLoss = seed.DurabilityLoss;
                weapon.minHitVelocity = seed.MinHitVelocity;
                weapon.manualAttackRadius = seed.ManualAttackRadius;
                weapon.manualAttackDistance = seed.ManualAttackDistance;
                weapon.manualAttackAngle = seed.ManualAttackAngle;
                weapon.manualAttackCooldown = seed.ManualAttackCooldown;
                EditorUtility.SetDirty(weapon);
                result.Add(weapon);
            }

            return result;
        }

        static List<OGEnemyDefinition> BuildEnemies() {
            var result = new List<OGEnemyDefinition>();
            var seeds = new EnemySeed[] {
                new EnemySeed("enemy_basic", "基础敌人", "野外", 40f, 1.4f, 10f, 1.5f, 8f, 1.5f, 1f),
                new EnemySeed("enemy_spider", "林口蛛怪", "森林", 32f, 1.7f, 9f, 1.3f, 6f, 1.2f, 1f),
                new EnemySeed("enemy_wolf", "荒野狼", "森林", 46f, 2.1f, 12f, 1.4f, 9f, 1.35f, 1f),
                new EnemySeed("enemy_guardian", "守护者残影", "遗迹", 80f, 1.25f, 11f, 1.8f, 12f, 1.8f, 1f),
                new EnemySeed("enemy_blackstone", "黑石裂纹怪", "矿道", 64f, 1.35f, 10f, 1.6f, 11f, 1.65f, 1f)
            };

            for (int i = 0; i < seeds.Length; i++) {
                var seed = seeds[i];
                var enemy = LoadOrCreate<OGEnemyDefinition>(EnemiesPath + "/OG_Enemy_" + SafeFileName(seed.Id) + ".asset");
                enemy.enemyId = seed.Id;
                enemy.displayName = seed.Name;
                enemy.category = seed.Category;
                enemy.maxHealth = seed.MaxHealth;
                enemy.moveSpeed = seed.MoveSpeed;
                enemy.aggroRange = seed.AggroRange;
                enemy.attackRange = seed.AttackRange;
                enemy.attackDamage = seed.AttackDamage;
                enemy.attackCooldown = seed.AttackCooldown;
                enemy.tutorialAttackDamage = seed.TutorialAttackDamage;
                EditorUtility.SetDirty(enemy);
                result.Add(enemy);
            }

            return result;
        }

        static List<OGItemStackDefinition> BuildStarterItems() {
            return new List<OGItemStackDefinition> {
                new OGItemStackDefinition("food_berry", 6),
                new OGItemStackDefinition("water_flask", 3),
                new OGItemStackDefinition("contract_stone", 2),
                new OGItemStackDefinition("wood", 4),
                new OGItemStackDefinition("stone", 4),
                new OGItemStackDefinition("herb", 3),
                new OGItemStackDefinition("arrow_basic", 20),
                new OGItemStackDefinition("bullet_basic", 12)
            };
        }

        static T LoadOrCreate<T>(string assetPath) where T : ScriptableObject {
            var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset != null) {
                return asset;
            }

            if (AssetDatabase.LoadMainAssetAtPath(assetPath) != null) {
                AssetDatabase.DeleteAsset(assetPath);
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, assetPath);
            return asset;
        }

        static void EnsureFolder(string path) {
            path = path.Replace("\\", "/");
            if (AssetDatabase.IsValidFolder(path)) {
                return;
            }

            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string name = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, name);
        }

        static string SafeFileName(string value) {
            if (string.IsNullOrEmpty(value)) {
                return "unnamed";
            }

            foreach (char invalid in Path.GetInvalidFileNameChars()) {
                value = value.Replace(invalid, '_');
            }

            return value;
        }

        static void WriteReport(OGDefinitionDatabase database) {
            var report = new StringBuilder();
            report.AppendLine("# OneGame Definition Database Report");
            report.AppendLine();
            report.AppendLine("Generated at: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            report.AppendLine();
            report.AppendLine("- Database asset: `" + DatabaseAssetPath + "`");
            report.AppendLine("- Resource load path: `" + OGDefinitionCatalog.DatabaseResourcePath + "`");
            report.AppendLine("- Items: " + Count(database.items));
            report.AppendLine("- Quests: " + Count(database.quests));
            report.AppendLine("- Recipes: " + Count(database.recipes));
            report.AppendLine("- Resource nodes: " + Count(database.resourceNodes));
            report.AppendLine("- Weapons: " + Count(database.weapons));
            report.AppendLine("- Enemies: " + Count(database.enemies));
            report.AppendLine("- Starter items: " + Count(database.starterItems));
            File.WriteAllText(ReportPath, report.ToString());
        }

        static int Count<T>(List<T> list) {
            return list == null ? 0 : list.Count;
        }

        struct ItemSeed {
            public readonly string Id;
            public readonly string Name;
            public readonly string Category;
            public readonly int MaxStack;

            public ItemSeed(string id, string name, string category, int maxStack) {
                Id = id;
                Name = name;
                Category = category;
                MaxStack = maxStack;
            }
        }

        struct QuestSeed {
            public readonly string Id;
            public readonly string Name;
            public readonly string Category;
            public readonly bool Repeatable;

            public QuestSeed(string id, string name, string category, bool repeatable = false) {
                Id = id;
                Name = name;
                Category = category;
                Repeatable = repeatable;
            }
        }

        struct WeaponSeed {
            public readonly string Id;
            public readonly string Name;
            public readonly string Category;
            public readonly float Damage;
            public readonly float Durability;
            public readonly float DurabilityLoss;
            public readonly float MinHitVelocity;
            public readonly float ManualAttackRadius;
            public readonly float ManualAttackDistance;
            public readonly float ManualAttackAngle;
            public readonly float ManualAttackCooldown;

            public WeaponSeed(string id, string name, string category, float damage, float durability, float durabilityLoss, float minHitVelocity, float manualAttackRadius, float manualAttackDistance, float manualAttackAngle, float manualAttackCooldown) {
                Id = id;
                Name = name;
                Category = category;
                Damage = damage;
                Durability = durability;
                DurabilityLoss = durabilityLoss;
                MinHitVelocity = minHitVelocity;
                ManualAttackRadius = manualAttackRadius;
                ManualAttackDistance = manualAttackDistance;
                ManualAttackAngle = manualAttackAngle;
                ManualAttackCooldown = manualAttackCooldown;
            }
        }

        struct EnemySeed {
            public readonly string Id;
            public readonly string Name;
            public readonly string Category;
            public readonly float MaxHealth;
            public readonly float MoveSpeed;
            public readonly float AggroRange;
            public readonly float AttackRange;
            public readonly float AttackDamage;
            public readonly float AttackCooldown;
            public readonly float TutorialAttackDamage;

            public EnemySeed(string id, string name, string category, float maxHealth, float moveSpeed, float aggroRange, float attackRange, float attackDamage, float attackCooldown, float tutorialAttackDamage) {
                Id = id;
                Name = name;
                Category = category;
                MaxHealth = maxHealth;
                MoveSpeed = moveSpeed;
                AggroRange = aggroRange;
                AttackRange = attackRange;
                AttackDamage = attackDamage;
                AttackCooldown = attackCooldown;
                TutorialAttackDamage = tutorialAttackDamage;
            }
        }
    }
}
