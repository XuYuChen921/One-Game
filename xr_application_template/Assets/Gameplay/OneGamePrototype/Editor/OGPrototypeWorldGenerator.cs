using System.Collections.Generic;
using System.IO;
using BNG;
using OneGamePrototype;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OneGamePrototype.EditorTools {

    public static class OGPrototypeWorldGenerator {
        const string RootPath = "Assets/Gameplay/OneGamePrototype";
        const string ScriptsPath = RootPath + "/Scripts";
        const string EditorPath = RootPath + "/Editor";
        const string MaterialsPath = RootPath + "/Materials";
        const string PrefabsPath = RootPath + "/Prefabs";
        const string ScenesPath = RootPath + "/Scenes";
        const string DataPath = RootPath + "/Data";
        const string XRRigPrefabPath = "Assets/BNG Framework/Prefabs/Player/XR Rig Advanced.prefab";
        const string EventSystemPrefabPath = "Assets/BNG Framework/Prefabs/EventSystem.prefab";
        const float PlayerSpawnHeight = 1f;
        const float PlayerFallResetY = -5f;
        const float PrototypeMovementSpeed = 2.2f;
        const float PrototypeSprintSpeed = 3f;
        const float PrototypeStrafeSpeed = 1.8f;
        const float PrototypeStrafeSprintSpeed = 2.4f;
        const float PrototypeAirControlSpeed = 1f;
        const float PortalArrivalBackstep = 4.4f;
        const float DungeonExitArrivalSideOffset = 5f;

        static readonly Vector3 TutorialFocus = new Vector3(0f, 0f, 8f);
        static readonly Vector3 HomeFocus = new Vector3(-7f, 0f, -3f);
        static readonly Vector3 VillageFocus = new Vector3(0f, 0f, 8f);
        static readonly Vector3 ForestDepthFocus = new Vector3(0f, 0f, 18f);
        static readonly Vector3 ForestSafeFocus = new Vector3(0f, 0f, 6f);
        static readonly Vector3 MineDepthFocus = new Vector3(0f, 0f, 18f);
        static readonly Vector3 MineSafeFocus = new Vector3(-3f, 0f, 2f);

        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        static readonly SceneSpec[] SceneSpecs = {
            new SceneSpec("Tutorial", "OG_00_TutorialTraining", "初始教学场"),
            new SceneSpec("Home", "OG_01_HomeMeadow", "初始家园"),
            new SceneSpec("Village", "OG_02_NewbieVillage", "新手村"),
            new SceneSpec("Forest", "OG_03_DawnwindForest", "晨风森林"),
            new SceneSpec("Mine", "OG_04_BlackstoneMine", "黑石矿道"),
            new SceneSpec("SpiderCave", "OG_Dungeon_SpiderCave", "毒蛛洞"),
            new SceneSpec("WolfDen", "OG_Dungeon_WolfDen", "森林狼穴"),
            new SceneSpec("GuardianOutpost", "OG_Dungeon_GuardianOutpost", "废弃守护者哨站"),
            new SceneSpec("BlackstoneDeep", "OG_Dungeon_BlackstoneDeep", "黑石深层")
        };

        [MenuItem("OneGame/Prototype/Generate 1.0 Greybox")]
        public static void GenerateGreybox() {
            EnsureFolders();
            LoadOrCreateMaterials();
            OGTMPFontAssetUtility.GetOrCreateFontAsset();
            GenerateBasePrefabs();

            foreach (var spec in SceneSpecs) {
                BuildScene(spec);
            }

            AddScenesToBuildSettings();
            GenerateLayoutReport();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("OneGame 1.0 greybox generated.");
        }

        [MenuItem("OneGame/Prototype/Rebuild Current Prototype Scene")]
        public static void RebuildCurrentPrototypeScene() {
            EnsureFolders();
            LoadOrCreateMaterials();
            OGTMPFontAssetUtility.GetOrCreateFontAsset();

            string activeName = SceneManager.GetActiveScene().name;
            foreach (var spec in SceneSpecs) {
                if (spec.SceneName == activeName) {
                    BuildScene(spec);
                    AddScenesToBuildSettings();
                    GenerateLayoutReport();
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                    Debug.Log("Rebuilt current prototype scene: " + activeName);
                    return;
                }
            }

            Debug.LogWarning("Active scene is not a OneGame prototype scene: " + activeName);
        }

        [MenuItem("OneGame/Prototype/Clear Generated Greybox")]
        public static void ClearGeneratedGreybox() {
            var roots = Object.FindObjectsOfType<OGGeneratedSceneRoot>();
            foreach (var root in roots) {
                Object.DestroyImmediate(root.gameObject);
            }

            var runtime = GameObject.Find("OG_Runtime");
            if (runtime != null) {
                Object.DestroyImmediate(runtime);
            }

            Debug.Log("Cleared generated greybox roots from active scene.");
        }

        [MenuItem("OneGame/Prototype/Generate Layout Report")]
        public static void GenerateLayoutReport() {
            EnsureFolders();
            var report = new System.Text.StringBuilder();
            report.AppendLine("# OneGame 1.0 Greybox Layout Report");
            report.AppendLine();
            report.AppendLine("Generated scenes:");
            report.AppendLine();
            foreach (var spec in SceneSpecs) {
                report.AppendLine("- `" + spec.SceneName + ".unity` - " + spec.DisplayName);
            }

            report.AppendLine();
            report.AppendLine("Main rules:");
            report.AppendLine();
            report.AppendLine("- `PlayerStart` is scene-authored per map: tutorial starts at training entry, home starts near the soul anchor, field scenes start at their narrative entry side.");
            report.AppendLine("- `OG_SceneRoot` owns all generated greybox objects.");
            report.AppendLine("- Objects use Unity primitive shapes plus OneGame prototype scripts.");
            report.AppendLine("- BNG is reused for XR Rig and grabbable support.");
            report.AppendLine("- First version is single-player; multiplayer is simulated by NPC panels.");
            report.AppendLine("- Every generated ground owns an invisible `_SafetyCollider` cube below the visual plane.");
            report.AppendLine("- Scene travel uses the newbie village as the public hub, while the home meadow stays a private soul-anchor space.");
            report.AppendLine("- Arrival spawn points are placed beside the correct reverse portal, kept outside confirm distance, and rotated toward current scene content.");
            report.AppendLine("- `PlayerStart` is reserved for first entry, death/fallback recovery, and editor smoke testing; normal cross-scene travel targets named `From...` spawns.");
            report.AppendLine("- Ecology volumes now drive shade, water, fire safety, heat, and poison mist effects through `OGEnvironmentVolume` plus `OGPlayerEnvironmentSensor`.");
            report.AppendLine("- Animals and monsters use `OGCreatureHabitAgent`: small animals react to bait and player distance, while wolves/spiders reduce aggression near fire.");

            File.WriteAllText(Path.Combine(DataPath, "OG_GreyboxLayoutReport.md"), report.ToString());
            AssetDatabase.Refresh();
        }

        static void BuildScene(SceneSpec spec) {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var scene = SceneManager.GetActiveScene();
            CreateCommonSceneObjects(spec);

            switch (spec.Key) {
                case "Tutorial":
                    BuildTutorial(spec);
                    break;
                case "Home":
                    BuildHome(spec);
                    break;
                case "Village":
                    BuildVillage(spec);
                    break;
                case "Forest":
                    BuildForest(spec);
                    break;
                case "Mine":
                    BuildMine(spec);
                    break;
                case "SpiderCave":
                    BuildDungeon(spec, "毒蛛洞", 3, "毒蛛", Materials["EnemyPurple"], "OG_03_DawnwindForest", "FromSpiderCave", "FromForest");
                    break;
                case "WolfDen":
                    BuildDungeon(spec, "森林狼穴", 3, "森林狼", Materials["EnemyRed"], "OG_03_DawnwindForest", "FromWolfDen", "FromForest");
                    break;
                case "GuardianOutpost":
                    BuildGuardianOutpost(spec);
                    break;
                case "BlackstoneDeep":
                    BuildBlackstoneDeep(spec);
                    break;
            }

            string scenePath = ScenesPath + "/" + spec.SceneName + ".unity";
            EditorSceneManager.SaveScene(scene, scenePath);
        }

        static void CreateCommonSceneObjects(SceneSpec spec) {
            var root = new GameObject("OG_SceneRoot");
            root.AddComponent<OGGeneratedSceneRoot>();

            var runtime = new GameObject("OG_Runtime");
            runtime.AddComponent<OGGameState>();
            runtime.AddComponent<OGPlayerVitals>();
            runtime.AddComponent<OGPlayerEnvironmentSensor>();
            runtime.AddComponent<OGSceneSpawnResolver>();
            ConfigureMovementTuner(runtime.AddComponent<OGPlayerMovementTuner>());
            runtime.AddComponent<OGKeyboardVRInputMapper>();
            runtime.AddComponent<OGPrototypeFlowGuide>();
            runtime.AddComponent<OGPrototypeHUD>();
            var bodySlotInstaller = runtime.AddComponent<OGPlayerBodySlotInstaller>();

            var playerStart = AddSpawnPoint(root.transform, spec.Key, "PlayerStart", PlayerStartPositionFor(spec.Key), PlayerStartRotationFor(spec.Key));

            InstantiatePlayerRig(playerStart.transform.position, playerStart.transform.rotation);
            bodySlotInstaller.EnsureEditorPreviewSlots();
            InstantiateEventSystem();

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            var ambient = new GameObject("OG_AmbientNote");
            ambient.transform.SetParent(root.transform);
            AddLabel(ambient, spec.DisplayName, new Vector3(0f, 3f, -4f), 0.2f);
        }

        static void BuildTutorial(SceneSpec spec) {
            var root = GetRoot();
            CreateGround(root, "OG_Tutorial_Ground", new Vector2(60f, 60f), Materials["Grass"]);
            CreateWallRing(root, "Tutorial", 30f, Materials["Stone"]);

            AddNPC(root, "Tutorial", 0, "守护者残影", new Vector3(-3f, 0f, -2f), Materials["NpcGuardian"],
                new[] { "欢迎，开拓者。先试试工具，然后穿过传送门。", "神秘书本会记录你学会的事，但它不会替你生活。" },
                "tutorial_start", "", 0, 20, "food_berry", "浆果食物");

            AddMysticBook(root, new Vector3(-1.5f, 1f, -3f));
            AddBackpack(root, new Vector3(1.5f, 1f, -3f));
            AddProgressMarker(root, "教学目标：移动", new Vector3(0f, 0.05f, -1f), "tutorial_movement", "tutorial_movement", "走到这里记录基础移动。", Materials["PortalBlue"], "移动教学：行走 / 转向 / 靠近目标点");
            AddProgressMarker(root, "教学目标：背包", new Vector3(2.5f, 0.05f, -3f), "tutorial_backpack", "tutorial_backpack", "背包教学已记录。", Materials["TransparentBlue"], "背包教学：抓取背包并查看 16 格空间");
            AddProgressMarker(root, "教学目标：生存状态", new Vector3(-2.5f, 0.05f, -3f), "tutorial_survival", "tutorial_survival", "生存状态教学已记录。", Materials["MysticGold"], "生存教学：查看生命 / 体力 / 饥饿 / 口渴");

            OGBNGTutorialWeaponInstaller.InstallIntoOpenTutorialScene(root);
            AddProgressMarker(root, "教学目标：武器试用", new Vector3(0f, 0.05f, 3.2f), "tutorial_weapon", "tutorial_weapon", "武器试用已记录。", Materials["EnemyRed"], "武器试用：拿起任意武器并攻击训练假人");

            AddResourceLine(root, "Tutorial_Tree", ResourceKind.Tree, new Vector3(-10f, 0f, 7f), 4, 3f);
            AddResourceLine(root, "Tutorial_Rock", ResourceKind.Rock, new Vector3(4f, 0f, 7f), 4, 3f);
            AddPickupLine(root, "Tutorial_Herb", "herb", "草药", Materials["Herb"], new Vector3(-5f, 0f, 12f), 6, 1.5f);
            AddProgressMarker(root, "教学目标：工具试用", new Vector3(-2f, 0.05f, 9f), "tutorial_tool", "tutorial_tool", "工具试用已记录。", Materials["QuestYellow"], "工具试用：采集木材 / 石头 / 草药任意一种");
            for (int i = 0; i < 4; i++) {
                var trainingDummy = AddEnemy(root, "Tutorial", "训练假人（安全）", new Vector3(-6f + i * 4f, 0f, 16f), Materials["EnemyRed"], 30f, false);
                var ai = trainingDummy.GetComponent<OGEnemyAI>();
                ai.tutorialTrainingMode = true;
                ai.tutorialAttackDamage = 1f;
                ai.attackDamage = 1f;
                ai.attackCooldown = 4f;
                ai.aggroRange = 5f;
                ai.moveSpeed = 0.6f;
            }
            AddProgressMarker(root, "教学目标：模拟入侵战", new Vector3(0f, 0.05f, 18.5f), "tutorial_sim_battle", "tutorial_sim_battle", "模拟战斗已记录。这里不会真正杀死玩家。", Materials["EnemyPurple"], "模拟战：低伤害训练幻影，只测试受击和反击");
            AddProgressMarker(root, "世界观影像墙", new Vector3(9f, 0.05f, 10f), "tutorial_world_image", "tutorial_world_image", "影像记录：开拓者仍可选择自己的道路。", Materials["NpcGuardian"], "影像：世界基础情况 / 守护者残影 / 灵魂锚点");
            AddStarterChoiceArea(root);

            AddDoor(root, "教学门", new Vector3(6f, 1f, -5f));
            AddProgressMarker(root, "传送前确认", new Vector3(0f, 0.05f, 19.8f), "tutorial_portal_confirm", "", "提示：初始选择确认后，会进入个人家园。", Materials["MysticGold"], "传送前确认：武器和道具选择后再进入家园");
            Vector3 homeMemoryPortal = new Vector3(0f, 0f, 22f);
            AddSpawnPoint(root, "Tutorial", "FromHome", ArrivalPoint(homeMemoryPortal, TutorialFocus), LookAtFlat(homeMemoryPortal, TutorialFocus));
            AddPortal(root, "Tutorial", "前往家园", homeMemoryPortal, "OG_01_HomeMeadow", "FromTutorial");
        }

        static void BuildHome(SceneSpec spec) {
            var root = GetRoot();
            CreateGround(root, "OG_Home_Ground", new Vector2(70f, 70f), Materials["Grass"]);
            AddHouse(root, new Vector3(-8f, 0f, -1f));
            AddMysticBook(root, new Vector3(-9f, 1f, -4f));
            AddBackpack(root, new Vector3(-7f, 1f, -4f));
            AddStorageChest(root, new Vector3(-5f, 0.5f, -4f));
            AddCraftingStations(root, new Vector3(3f, 0f, -2f));
            AddProgressMarker(root, "家园锚点", new Vector3(-8f, 0.05f, -5.5f), "home_anchor", "home_anchor", "灵魂锚点已绑定：这里是你的家。", Materials["MysticGold"], "我的第一天 1：确认家园锚点");
            AddProgressMarker(root, "检查小屋", new Vector3(-8f, 0.05f, 1.8f), "home_house_check", "home_first_day", "小屋、床和门已检查。", Materials["WoodLight"], "我的第一天 2：检查小屋和家门");
            AddProgressMarker(root, "吃喝与状态", new Vector3(-3f, 0.05f, -6f), "home_food_water", "home_first_day", "吃喝与状态检查已记录。", Materials["Herb"], "我的第一天 3：吃一份食物，喝一次水");
            AddProgressMarker(root, "第一次存储", new Vector3(-5f, 0.05f, -5.6f), "home_storage", "home_storage", "第一次存储已记录。", Materials["TransparentBlue"], "我的第一天 5：把任意材料放入储物箱");
            AddProgressMarker(root, "轻建设整理", new Vector3(8f, 0.05f, 4.5f), "home_light_build", "home_light_build", "家园轻整理已记录。", Materials["QuestYellow"], "我的第一天 6：修木架 / 清杂草 / 放置标记木牌");

            AddFarmGrid(root, new Vector3(8f, 0f, -3f), 2, 3);
            AddFutureHomeLot(root, "农田图纸开放区", new Vector3(15f, 0.05f, -3f), Materials["Soil"]);
            AddFutureHomeLot(root, "畜栏图纸开放区", new Vector3(15f, 0.05f, 4f), Materials["Wood"]);
            AddResourceGrid(root, "Home_Tree", ResourceKind.Tree, new Vector3(-20f, 0f, 8f), 3, 3, 4f);
            AddResourceGrid(root, "Home_Rock", ResourceKind.Rock, new Vector3(8f, 0f, 10f), 3, 2, 3.5f);
            AddRiver(root, new Vector3(0f, 0.02f, 17f), new Vector3(26f, 0.05f, 3f));
            AddEnvironmentVolume(root, "Home_Shade", OGEnvironmentEffectType.Shade, new Vector3(-18f, 0.8f, 10f), new Vector3(16f, 1.6f, 12f), Materials["TransparentGreen"], "家园树荫：口渴下降变慢");
            AddEnvironmentVolume(root, "Home_Water", OGEnvironmentEffectType.WaterSource, new Vector3(0f, 0.8f, 17f), new Vector3(28f, 1.6f, 4.5f), Materials["TransparentBlue"], "家园水源：靠近缓慢补水");
            AddBaitPoint(root, "Home_RabbitFeed", new Vector3(-3f, 0.25f, 7f), "vegetable", Materials["QuestYellow"], "蔬菜饲料：吸引兔子");

            AddAnimal(root, "Home", "兔子", OGCreatureHabitKind.Rabbit, new Vector3(-4f, 0f, 8f), Materials["PetTeal"]);
            AddAnimal(root, "Home", "小鸟", OGCreatureHabitKind.Bird, new Vector3(-1.5f, 0f, 8f), Materials["QuestYellow"]);
            AddAnimal(root, "Home", "兔子", OGCreatureHabitKind.Rabbit, new Vector3(1.5f, 0f, 8f), Materials["PetTeal"]);
            AddAnimal(root, "Home", "小鸟", OGCreatureHabitKind.Bird, new Vector3(4f, 0f, 8f), Materials["QuestYellow"]);

            Vector3 villageGate = new Vector3(0f, 0f, 26f);
            Vector3 tutorialMemoryGate = new Vector3(8f, 0f, 24f);
            AddSpawnPoint(root, "Home", "FromVillage", ArrivalPoint(villageGate, HomeFocus), LookAtFlat(villageGate, HomeFocus));
            AddSpawnPoint(root, "Home", "FromTutorial", ArrivalPoint(tutorialMemoryGate, HomeFocus), LookAtFlat(tutorialMemoryGate, HomeFocus));
            AddPortal(root, "Home", "前往新手村", villageGate, "OG_02_NewbieVillage", "FromHome");
            AddPortal(root, "Home", "返回教学场", tutorialMemoryGate, "OG_00_TutorialTraining", "FromHome");
        }

        static void BuildVillage(SceneSpec spec) {
            var root = GetRoot();
            CreateGround(root, "OG_Village_Ground", new Vector2(80f, 80f), Materials["Grass"]);
            CreateRoad(root, new Vector3(0f, 0.03f, 13f), new Vector3(5.5f, 0.05f, 38f));
            CreateRoad(root, new Vector3(13f, 0.035f, 10f), new Vector3(25f, 0.05f, 4f));
            CreateRoad(root, new Vector3(-8f, 0.04f, -3f), new Vector3(4f, 0.05f, 18f));
            CreateVillageBuilding(root, "铁匠铺", new Vector3(-16f, 0f, 4f), Materials["Wood"], Materials["Metal"]);
            CreateVillageBuilding(root, "药铺", new Vector3(-8f, 0f, 8f), Materials["Wood"], Materials["Herb"]);
            CreateVillageBuilding(root, "杂货店", new Vector3(8f, 0f, 8f), Materials["Wood"], Materials["QuestYellow"]);
            CreateVillageBuilding(root, "冒险者工会", new Vector3(16f, 0f, 4f), Materials["Wood"], Materials["PortalBlue"]);
            CreateVillageBuilding(root, "法师工会", new Vector3(-14f, 0f, 17f), Materials["Wood"], Materials["MagicPurple"]);
            CreateVillageBuilding(root, "驯兽师", new Vector3(14f, 0f, 17f), Materials["Wood"], Materials["PetTeal"]);

            AddNPC(root, "Village", 0, "开拓者登记员", new Vector3(0f, 0f, -1f), Materials["NpcCommon"],
                new[] { "在这里登记你的新生活，然后选择自己的方向。", "村里的主路通向森林、矿道、工会和交易点。" },
                "village_register", "", 0, 30, "water_flask", "水壶");
            AddVendor(root, "铁匠商人", new Vector3(-16f, 0f, 1f), "arrow_basic", "基础箭矢", 5, Materials["Metal"]);
            AddVendor(root, "药铺商人", new Vector3(-8f, 0f, 5f), "potion_minor", "小型药剂", 12, Materials["Herb"]);
            AddVendor(root, "杂货商人", new Vector3(8f, 0f, 5f), "food_berry", "浆果食物", 8, Materials["QuestYellow"]);
            AddCommissionBoard(root, new Vector3(0f, 0f, 8f));
            AddNewbieCommissionWall(root, new Vector3(-12f, 0f, 22f));
            AddAdventureGroupPanel(root, new Vector3(5f, 0f, 12f));
            AddTradeDummy(root, new Vector3(-5f, 0f, 12f));

            Vector3 homeRoadGate = new Vector3(-14f, 0f, -10f);
            Vector3 forestRoadGate = new Vector3(0f, 0f, 32f);
            Vector3 mineRoadGate = new Vector3(24f, 0f, 12f);
            AddSpawnPoint(root, "Village", "FromHome", ArrivalPoint(homeRoadGate, VillageFocus), LookAtFlat(homeRoadGate, VillageFocus));
            AddSpawnPoint(root, "Village", "FromForest", ArrivalPoint(forestRoadGate, VillageFocus), LookAtFlat(forestRoadGate, VillageFocus));
            AddSpawnPoint(root, "Village", "FromMine", ArrivalPoint(mineRoadGate, VillageFocus), LookAtFlat(mineRoadGate, VillageFocus));
            AddPortal(root, "Village", "返回家园", homeRoadGate, "OG_01_HomeMeadow", "FromVillage");
            AddPortal(root, "Village", "前往晨风森林", forestRoadGate, "OG_03_DawnwindForest", "FromVillage");
            AddPortal(root, "Village", "前往黑石矿道", mineRoadGate, "OG_04_BlackstoneMine", "FromVillage");
        }

        static void BuildForest(SceneSpec spec) {
            var root = GetRoot();
            CreateGround(root, "OG_Forest_Ground", new Vector2(110f, 110f), Materials["GrassDark"]);
            CreateRoad(root, new Vector3(0f, 0.03f, 5f), new Vector3(4f, 0.05f, 58f));
            AddResourceGrid(root, "Forest_Tree", ResourceKind.Tree, new Vector3(-35f, 0f, -4f), 6, 5, 7f);
            AddResourceGrid(root, "Forest_Rock", ResourceKind.Rock, new Vector3(18f, 0f, 0f), 4, 3, 5f);
            AddPickupLine(root, "Forest_Herb", "herb", "草药", Materials["Herb"], new Vector3(-12f, 0f, 10f), 10, 2f);
            AddEnvironmentVolume(root, "Forest_Shade_West", OGEnvironmentEffectType.Shade, new Vector3(-28f, 0.8f, 6f), new Vector3(24f, 1.6f, 28f), Materials["TransparentGreen"], "林下树荫：口渴下降变慢");
            AddEnvironmentVolume(root, "Forest_Stream", OGEnvironmentEffectType.WaterSource, new Vector3(14f, 0.8f, 4f), new Vector3(22f, 1.6f, 4f), Materials["TransparentBlue"], "林间小溪：靠近缓慢补水");
            AddEnvironmentVolume(root, "Forest_CampFire", OGEnvironmentEffectType.FireLight, new Vector3(-4f, 0.9f, 5.5f), new Vector3(9f, 1.8f, 9f), Materials["TransparentYellow"], "守林营地火光：夜晚更安全");
            AddFireVisual(root, "Forest_CampFire_Visual", new Vector3(-4f, 0f, 5.5f));
            AddBaitPoint(root, "Forest_RabbitFeed", new Vector3(-8f, 0.25f, 9f), "vegetable", Materials["QuestYellow"], "蔬菜饲料：兔子会靠近");
            AddBaitPoint(root, "Forest_BirdSeed", new Vector3(-3f, 0.25f, 11f), "seed", Materials["Herb"], "谷粒：小鸟会靠近");
            AddAnimal(root, "Forest", "兔子", OGCreatureHabitKind.Rabbit, new Vector3(-10f, 0f, 8f), Materials["PetTeal"]);
            AddAnimal(root, "Forest", "兔子", OGCreatureHabitKind.Rabbit, new Vector3(-6f, 0f, 12f), Materials["PetTeal"]);
            AddAnimal(root, "Forest", "小鸟", OGCreatureHabitKind.Bird, new Vector3(-1f, 0f, 12f), Materials["QuestYellow"]);

            AddNPC(root, "Forest", 0, "巡林人", new Vector3(-4f, 0f, 4f), Materials["NpcCommon"],
                new[] { "白天还算安静，夜里就不一样了。记得留一条回去的路。", "树荫能省水，火光能让狼和毒蛛离远一点。", "枯树附近的蛛网不太正常。" },
                "forest_entry", "herb", 3, 35, "arrow_basic", "基础箭矢");

            for (int i = 0; i < 6; i++) {
                ConfigureCreatureHabit(AddEnemy(root, "Forest", "森林狼", new Vector3(12f + i * 2.2f, 0f, 10f + (i % 2) * 4f), Materials["EnemyRed"], 45f, true), OGCreatureHabitKind.Wolf);
            }

            for (int i = 0; i < 5; i++) {
                ConfigureCreatureHabit(AddEnemy(root, "Forest", "毒蛛", new Vector3(-18f + i * 2.5f, 0f, 18f), Materials["EnemyPurple"], 35f, true), OGCreatureHabitKind.Spider);
            }

            ConfigureCreatureHabit(AddPet(root, "Forest", "幼狼", new Vector3(8f, 0f, 5f), true), OGCreatureHabitKind.Wolf);
            AddProgressMarker(root, "调查森林入口", new Vector3(0f, 0.05f, 7f), "forest_entry_recorded", "commission_forest_scout", "林口地图记录完成。", Materials["QuestYellow"], "委托：调查森林入口");
            AddProgressMarker(root, "清理蛛网 1", new Vector3(-14f, 0.05f, 16f), "spider_web_1", "commission_spider_web", "蛛网 1 已清理。", Materials["TransparentPurple"], "委托：清理林口蛛网 1/2");
            AddProgressMarker(root, "清理蛛网 2", new Vector3(-20f, 0.05f, 16f), "spider_web_2", "commission_spider_web", "蛛网 2 已清理。", Materials["TransparentPurple"], "委托：清理林口蛛网 2/2");
            Vector3 villageReturnGate = new Vector3(0f, 0f, -24f);
            Vector3 spiderCaveGate = new Vector3(-22f, 0f, 28f);
            Vector3 wolfDenGate = new Vector3(0f, 0f, 34f);
            Vector3 guardianOutpostGate = new Vector3(22f, 0f, 28f);
            AddDungeonEntrance(root, "毒蛛洞", spiderCaveGate, "OG_Dungeon_SpiderCave");
            AddDungeonEntrance(root, "森林狼穴", wolfDenGate, "OG_Dungeon_WolfDen");
            AddDungeonEntrance(root, "废弃守护者哨站", guardianOutpostGate, "OG_Dungeon_GuardianOutpost");
            AddSpawnPoint(root, "Forest", "FromVillage", ArrivalPoint(villageReturnGate, ForestDepthFocus), LookAtFlat(villageReturnGate, ForestDepthFocus));
            AddSpawnPoint(root, "Forest", "FromSpiderCave", ArrivalPoint(spiderCaveGate, ForestSafeFocus), LookAtFlat(spiderCaveGate, ForestSafeFocus));
            AddSpawnPoint(root, "Forest", "FromWolfDen", ArrivalPoint(wolfDenGate, ForestSafeFocus), LookAtFlat(wolfDenGate, ForestSafeFocus));
            AddSpawnPoint(root, "Forest", "FromGuardianOutpost", ArrivalPoint(guardianOutpostGate, ForestSafeFocus), LookAtFlat(guardianOutpostGate, ForestSafeFocus));
            AddPortal(root, "Forest", "返回新手村", villageReturnGate, "OG_02_NewbieVillage", "FromForest");
        }

        static void BuildMine(SceneSpec spec) {
            var root = GetRoot();
            CreateGround(root, "OG_Mine_Ground", new Vector2(90f, 90f), Materials["MineGround"]);
            CreateWallRing(root, "Mine", 42f, Materials["StoneDark"]);
            CreateRoad(root, new Vector3(0f, 0.03f, 7f), new Vector3(5f, 0.05f, 54f));
            AddNPC(root, "Mine", 0, "矿道管事", new Vector3(-5f, 0f, -1f), Materials["NpcCommon"],
                new[] { "黑石不能急着敲，工具会先撑不住。", "裂纹正在从更深的矿道里扩散出来。" },
                "mine_entry", "ore_blackstone", 3, 45, "ingot_blackstone", "黑石锭");

            AddResourceGrid(root, "Mine_Ore", ResourceKind.Ore, new Vector3(-24f, 0f, 2f), 5, 4, 5f);
            AddResourceGrid(root, "Mine_Rock", ResourceKind.Rock, new Vector3(10f, 0f, 0f), 4, 3, 5f);
            AddMineSupports(root);
            AddEnvironmentVolume(root, "Mine_DeepHeat", OGEnvironmentEffectType.Heat, new Vector3(0f, 0.8f, 16f), new Vector3(12f, 1.6f, 14f), Materials["TransparentYellow"], "矿道热区：口渴加快");
            AddProgressMarker(root, "矿道安全记录", new Vector3(0f, 0.05f, 6f), "mine_safety_recorded", "mine_entry", "矿道入口记录完成。", Materials["QuestYellow"], "矿道目标：采矿 / 裂纹 / 矿兽 / 深层入口");

            for (int i = 0; i < 8; i++) {
                ConfigureCreatureHabit(AddEnemy(root, "Mine", "矿兽", new Vector3(-8f + i * 2.5f, 0f, 18f + (i % 2) * 4f), Materials["EnemyBlack"], 55f, false), OGCreatureHabitKind.MineBeast);
            }

            AddCrackEvent(root, new Vector3(0f, 0.05f, 14f));
            Vector3 villageMineGate = new Vector3(-5f, 0f, -8f);
            Vector3 blackstoneDeepGate = new Vector3(5f, 0f, 24f);
            AddSpawnPoint(root, "Mine", "FromVillage", ArrivalPoint(villageMineGate, MineDepthFocus), LookAtFlat(villageMineGate, MineDepthFocus));
            AddSpawnPoint(root, "Mine", "FromBlackstoneDeep", ArrivalPoint(blackstoneDeepGate, MineSafeFocus), LookAtFlat(blackstoneDeepGate, MineSafeFocus));
            AddPortal(root, "Mine", "返回新手村", villageMineGate, "OG_02_NewbieVillage", "FromMine");
            AddDungeonEntrance(root, "黑石深层", blackstoneDeepGate, "OG_Dungeon_BlackstoneDeep", "FromMine");
        }

        static void BuildDungeon(SceneSpec spec, string displayName, int rooms, string enemyPrefix, Material enemyMaterial, string returnScene, string returnSpawnId, string inboundSpawnId) {
            var root = GetRoot();
            CreateGround(root, "OG_" + spec.Key + "_Ground", new Vector2(42f, rooms * 18f + 20f), Materials["StoneDark"]);
            var controller = root.gameObject.AddComponent<OGDungeonController>();
            controller.dungeonId = displayName;
            controller.completionFlag = "cleared_" + spec.SceneName;

            AddSpawnPoint(root, spec.Key, inboundSpawnId, new Vector3(-5f + DungeonExitArrivalSideOffset, 0f, -4f), Quaternion.identity);
            AddPortal(root, spec.Key, "出口", new Vector3(-5f, 0f, -4f), returnScene, returnSpawnId);

            for (int room = 0; room < rooms; room++) {
                float z = room * 16f + 4f;
                AddRoom(root, spec.Key, room, z, Materials["Stone"]);
                if (enemyPrefix.Contains("毒蛛")) {
                    AddEnvironmentVolume(root, "SpiderMist_" + room, OGEnvironmentEffectType.PoisonMist, new Vector3(0f, 0.8f, z + 2f), new Vector3(12f, 1.6f, 8f), Materials["TransparentPurple"], "毒蛛毒雾：停留会受伤");
                }

                for (int i = 0; i < room + 2; i++) {
                    var enemy = AddEnemy(root, spec.Key, enemyPrefix + " " + (room + 1) + "-" + (i + 1), new Vector3(-4f + i * 4f, 0f, z + 2f), enemyMaterial, room == rooms - 1 && i == room + 1 ? 90f : 35f, room == 0);
                    if (enemyPrefix.Contains("毒蛛")) {
                        ConfigureCreatureHabit(enemy, OGCreatureHabitKind.Spider);
                    }
                    else if (enemyPrefix.Contains("狼")) {
                        ConfigureCreatureHabit(enemy, OGCreatureHabitKind.Wolf);
                    }
                }
            }

            var chest = AddStorageChest(root, new Vector3(0f, 0.5f, rooms * 16f + 6f));
            chest.name = "OG_" + spec.Key + "_RewardChest";
            chest.SetActive(false);
            controller.rewardChest = chest;
        }

        static void BuildGuardianOutpost(SceneSpec spec) {
            BuildDungeon(spec, "废弃守护者哨站", 4, "守护者构装体", Materials["EnemyBlack"], "OG_03_DawnwindForest", "FromGuardianOutpost", "FromForest");
            var root = GetRoot();
            AddMysticBook(root, new Vector3(-7f, 1f, 58f));
            AddCrackEvent(root, new Vector3(0f, 0.1f, 55f));
        }

        static void BuildBlackstoneDeep(SceneSpec spec) {
            BuildDungeon(spec, "黑石深层", 5, "采矿构装体", Materials["EnemyBlack"], "OG_04_BlackstoneMine", "FromBlackstoneDeep", "FromMine");
            var root = GetRoot();
            AddResourceLine(root, "Deep_Ore", ResourceKind.Ore, new Vector3(-8f, 0f, 66f), 6, 3f);
            var anchor = CreatePrimitive(root, PrimitiveType.Sphere, "OG_BlackstoneDeep_AnchorFragment", new Vector3(0f, 1f, 82f), Vector3.one * 1.2f, Materials["PortalBlue"]);
            var pickup = anchor.AddComponent<OGPickupItem>();
            pickup.displayName = "锚点残片记录";
            pickup.itemId = "anchor_fragment_record";
            pickup.itemName = "锚点残片记录";
            pickup.maxStack = 1;
            pickup.autoInteractOnEnter = true;
            MakeGrabbable(anchor);
            AddInteractionTrigger(anchor, pickup, 1.8f);
            AddLabel(anchor, "锚点残片记录", Vector3.up * 2f, 0.12f);
        }

        static void AddProgressMarker(Transform root, string name, Vector3 pos, string flagId, string questId, string message, Material mat, string label) {
            var marker = CreatePrimitive(root, PrimitiveType.Cylinder, "OG_ProgressMarker_" + SafeName(name), pos, new Vector3(1.8f, 0.08f, 1.8f), mat);
            RemoveColliders(marker);
            var script = marker.AddComponent<OGProgressMarker>();
            script.displayName = name;
            script.prompt = "记录白模目标";
            script.flagId = flagId;
            script.questId = questId;
            script.completionMessage = message;
            AddInteractionTrigger(marker, script, 1.4f);
            AddLabel(marker, label, Vector3.up * 0.65f, 0.075f);
        }

        static void AddStarterChoiceArea(Transform root) {
            AddProgressMarker(root, "初始选择区", new Vector3(7f, 0.05f, 6f), "starter_choice_area", "", "初始选择区已开启：选择 2 件武器，3 到 5 种道具。", Materials["QuestYellow"], "初始选择：不锁职业，只决定开局风格");

            string[] weaponIds = { "sword", "axe", "hammer", "spear", "knife", "bow", "shield", "gun", "staff" };
            string[] weaponNames = { "新手长剑", "短柄战斧", "铁头短锤", "木柄长矛", "猎人短刀", "练习木弓", "旧木盾", "老旧短枪", "学徒法杖" };
            for (int i = 0; i < weaponIds.Length; i++) {
                AddStarterChoiceStation(root, weaponIds[i], weaponNames[i], true, new Vector3(4f + (i % 3) * 2.2f, 0.08f, 8f + (i / 3) * 2f), Materials["Metal"]);
            }

            AddStarterChoiceStation(root, "starter_food", "干粮", false, new Vector3(11.5f, 0.08f, 8f), Materials["Herb"], "food_berry", 2);
            AddStarterChoiceStation(root, "starter_water", "水袋补充", false, new Vector3(11.5f, 0.08f, 10f), Materials["TransparentBlue"], "water_flask", 1);
            AddStarterChoiceStation(root, "starter_bandage", "粗制绷带", false, new Vector3(11.5f, 0.08f, 12f), Materials["QuestYellow"], "bandage_basic", 2);
            AddStarterChoiceStation(root, "starter_arrow", "基础木箭", false, new Vector3(14f, 0.08f, 8f), Materials["Wood"], "arrow_basic", 20);
            AddStarterChoiceStation(root, "starter_bullet", "劣质子弹", false, new Vector3(14f, 0.08f, 10f), Materials["Metal"], "bullet_basic", 8);
            AddStarterChoiceStation(root, "starter_tool", "简易工具", false, new Vector3(14f, 0.08f, 12f), Materials["WoodDark"], "simple_tool", 1);
        }

        static void AddStarterChoiceStation(Transform root, string choiceId, string choiceName, bool isWeapon, Vector3 pos, Material mat, string itemId = "", int itemCount = 1) {
            var station = CreatePrimitive(root, PrimitiveType.Cube, "OG_StarterChoice_" + SafeName(choiceName), pos, new Vector3(1.6f, 0.16f, 1.2f), mat);
            RemoveColliders(station);
            var script = station.AddComponent<OGStarterChoiceStation>();
            script.displayName = choiceName;
            script.prompt = isWeapon ? "选择为初始武器" : "选择为初始道具";
            script.choiceId = choiceId;
            script.choiceName = choiceName;
            script.isWeaponChoice = isWeapon;
            script.grantedItemId = string.IsNullOrEmpty(itemId) ? choiceId : itemId;
            script.grantedItemCount = itemCount;
            AddInteractionTrigger(station, script, 1.2f);
            AddLabel(station, (isWeapon ? "武器：" : "道具：") + choiceName, Vector3.up * 0.55f, 0.07f);
        }

        static void AddFutureHomeLot(Transform root, string name, Vector3 pos, Material mat) {
            var lot = CreatePrimitive(root, PrimitiveType.Cube, "OG_Home_FutureLot_" + SafeName(name), pos, new Vector3(4f, 0.08f, 3f), mat);
            RemoveColliders(lot);
            AddLabel(lot, name, Vector3.up * 0.5f, 0.08f);
        }

        static void AddNewbieCommissionWall(Transform root, Vector3 basePos) {
            AddCommissionCard(root, "开拓者登记", "commission_register", "", 0, 20, "water_flask", "水袋补充", basePos + new Vector3(0f, 0f, 0f), Materials["QuestYellow"], "村庄引导：完成新手村登记");
            AddCommissionCard(root, "耐久检查", "commission_durability", "stone", 1, 15, "coal_small", "煤炭小包", basePos + new Vector3(4f, 0f, 0f), Materials["Metal"], "村庄引导：查看任意武器或工具耐久");
            AddCommissionCard(root, "第一次交易", "commission_first_trade", "", 0, 10, "food_berry", "干粮", basePos + new Vector3(8f, 0f, 0f), Materials["NpcTrade"], "村庄引导：完成一次买入或卖出");
            AddCommissionCard(root, "农田准备", "commission_farm_prepare", "wood", 3, 20, "farm_blueprint", "基础农田图纸", basePos + new Vector3(0f, 0f, 3f), Materials["Soil"], "家园准备：提交木材或整理农具");
            AddCommissionCard(root, "畜栏修补", "commission_pen_repair", "wood", 4, 20, "pen_blueprint", "基础畜栏图纸", basePos + new Vector3(4f, 0f, 3f), Materials["Wood"], "家园准备：提交木材或修补围栏");
            AddCommissionCard(root, "村庄木材补给", "commission_wood_supply", "wood", 5, 12, "food_berry", "干粮", basePos + new Vector3(8f, 0f, 3f), Materials["WoodLight"], "每日：提交基础木材 x5");
            AddCommissionCard(root, "石材收集", "commission_stone_supply", "stone", 5, 12, "stone", "基础石材", basePos + new Vector3(0f, 0f, 6f), Materials["Stone"], "每日：提交石材 x5");
            AddCommissionCard(root, "药铺需要草药", "commission_herb_supply", "herb", 3, 12, "potion_minor", "小型治疗药", basePos + new Vector3(4f, 0f, 6f), Materials["Herb"], "每日：提交草药 x3");
            AddCommissionCard(root, "调查森林入口", "commission_forest_scout", "", 0, 20, "map_forest_edge", "林口地图", basePos + new Vector3(8f, 0f, 6f), Materials["PortalBlue"], "出门准备：到达晨风森林入口");
            AddCommissionCard(root, "清理林口蛛网", "commission_spider_web", "spider_silk", 1, 15, "antidote_basic", "初级解毒药", basePos + new Vector3(4f, 0f, 9f), Materials["EnemyPurple"], "出门准备：清理蛛网 x2");
        }

        static void AddCommissionCard(Transform root, string title, string commissionId, string requiredItem, int requiredCount, int rewardGold, string rewardItemId, string rewardItemName, Vector3 pos, Material mat, string label) {
            var card = CreatePrimitive(root, PrimitiveType.Cube, "OG_NewbieCommission_" + SafeName(title), pos + Vector3.up * 1.2f, new Vector3(3.2f, 1.6f, 0.18f), mat);
            RemoveColliders(card);
            var script = card.AddComponent<OGCommissionBoard>();
            script.displayName = title;
            script.commissionId = commissionId;
            script.requiredItemId = requiredItem;
            script.requiredItemCount = requiredCount;
            script.rewardGold = rewardGold;
            script.rewardItemId = rewardItemId;
            script.rewardItemName = rewardItemName;
            AddInteractionTrigger(card, script, 1.8f);
            AddLabel(card, title + "\n" + label, Vector3.up * 1.1f, 0.075f);
        }

        static void AddHouse(Transform root, Vector3 pos) {
            var house = new GameObject("OG_Home_House");
            house.transform.SetParent(root);
            house.transform.position = pos;
            CreateChildPrimitive(house.transform, PrimitiveType.Cube, "Body", new Vector3(0f, 1.5f, 0f), new Vector3(6f, 3f, 5f), Materials["WoodLight"]);
            CreateChildPrimitive(house.transform, PrimitiveType.Cube, "Roof", new Vector3(0f, 3.25f, 0f), new Vector3(6.5f, 0.4f, 5.5f), Materials["WoodDark"]);
            AddDoor(root, "家门", pos + new Vector3(0f, 1f, -2.6f));
            AddLabel(house, "初始小屋", Vector3.up * 4f, 0.16f);
        }

        static GameObject AddStorageChest(Transform root, Vector3 pos) {
            var chest = CreatePrimitive(root, PrimitiveType.Cube, "OG_Storage_Chest", pos, new Vector3(1.2f, 0.7f, 0.7f), Materials["WoodDark"]);
            var storage = chest.AddComponent<OGStorageChest>();
            storage.displayName = "储物箱";
            storage.prompt = "领取基础补给";
            AddInteractionTrigger(chest, storage, 1.4f);
            AddLabel(chest, "储物箱", Vector3.up * 1.1f, 0.1f);
            return chest;
        }

        static void AddMysticBook(Transform root, Vector3 pos) {
            var book = CreatePrimitive(root, PrimitiveType.Cube, "OG_MysticBook", pos, new Vector3(0.35f, 0.08f, 0.5f), Materials["MysticGold"]);
            MakeGrabbable(book);
            var script = book.AddComponent<OGMysticBook>();
            script.displayName = "神秘书本";
            script.prompt = "打开状态与记录";
            var pages = CreateChildPrimitive(book.transform, PrimitiveType.Cube, "Pages", new Vector3(0f, 0.15f, 0f), new Vector3(0.7f, 0.02f, 0.5f), Materials["TransparentBlue"]);
            RemoveColliders(pages);
            script.pageRoot = pages;
            pages.SetActive(false);
            AddInteractionTrigger(book, script, 1.2f);
            AddLabel(book, "神秘书本", Vector3.up * 0.7f, 0.08f);
        }

        static void AddBackpack(Transform root, Vector3 pos) {
            var pack = CreatePrimitive(root, PrimitiveType.Cube, "OG_Backpack", pos, new Vector3(0.7f, 0.5f, 0.3f), Materials["WoodDark"]);
            MakeGrabbable(pack);
            var backpack = pack.AddComponent<OGBackpack>();
            backpack.displayName = "背包";
            backpack.prompt = "打开 16 格空间；放到后背会自动背上";
            var slotRoot = new GameObject("Slots");
            slotRoot.transform.SetParent(pack.transform, false);
            slotRoot.transform.localPosition = new Vector3(0f, 0.45f, 0f);
            SetWorldScale(slotRoot.transform, Vector3.one);
            backpack.slotRoot = slotRoot;
            for (int i = 0; i < 16; i++) {
                int x = i % 4;
                int y = i / 4;
                var slot = CreateChildPrimitive(slotRoot.transform, PrimitiveType.Cube, "Slot_" + (i + 1), new Vector3((x - 1.5f) * 0.18f, 0f, (y - 1.5f) * 0.18f), Vector3.one * 0.13f, Materials["TransparentBlue"]);
                RemoveColliders(slot);
            }

            slotRoot.SetActive(false);
            var deposit = CreateChildPrimitive(pack.transform, PrimitiveType.Cube, "ItemDepositZone", new Vector3(0f, 0.05f, -0.85f), Vector3.one, Materials["TransparentBlue"]);
            SetWorldScale(deposit.transform, new Vector3(0.72f, 0.46f, 0.28f));
            var depositCollider = deposit.GetComponent<Collider>();
            if (depositCollider != null) {
                depositCollider.isTrigger = true;
            }

            var depositZone = deposit.AddComponent<OGBackpackDepositZone>();
            depositZone.backpack = backpack;
            backpack.depositZone = deposit.transform;
            AddInteractionTrigger(pack, backpack, 1.2f);
            AddLabel(pack, "背包 16 格 / 后背佩戴 / 蓝色口袋收物", Vector3.up * 0.9f, 0.08f);
        }

        static void AddCraftingStations(Transform root, Vector3 basePos) {
            var workbench = CreatePrimitive(root, PrimitiveType.Cube, "OG_Workbench", basePos, new Vector3(2f, 0.8f, 1f), Materials["Wood"]);
            var craft = workbench.AddComponent<OGCraftingStation>();
            craft.displayName = "工作台";
            AddInteractionTrigger(workbench, craft, 1.5f);
            AddLabel(workbench, "工作台", Vector3.up * 1.1f, 0.1f);

            var forge = CreatePrimitive(root, PrimitiveType.Cube, "OG_Forge", basePos + new Vector3(3f, 0.3f, 0f), new Vector3(1.5f, 1.4f, 1.5f), Materials["StoneDark"]);
            CreateChildPrimitive(forge.transform, PrimitiveType.Cylinder, "Fire", new Vector3(0f, 0.8f, 0f), new Vector3(0.8f, 0.4f, 0.8f), Materials["FireOrange"]);
            RemoveColliders(forge.transform.Find("Fire") != null ? forge.transform.Find("Fire").gameObject : null);
            var forgeScript = forge.AddComponent<OGForgeStation>();
            forgeScript.displayName = "熔炉";
            forgeScript.stationType = "熔炉";
            forgeScript.requiredItemA = "ore_blackstone";
            forgeScript.requiredCountA = 2;
            forgeScript.requiredItemB = "wood";
            forgeScript.requiredCountB = 1;
            forgeScript.outputItemId = "ingot_blackstone";
            forgeScript.outputItemName = "黑石锭";
            AddInteractionTrigger(forge, forgeScript, 1.7f);
            AddLabel(forge, "熔炉", Vector3.up * 1.6f, 0.1f);

            var alchemy = CreatePrimitive(root, PrimitiveType.Sphere, "OG_AlchemyFurnace", basePos + new Vector3(6f, 0.6f, 0f), Vector3.one * 1.2f, Materials["MagicPurple"]);
            CreateChildPrimitive(alchemy.transform, PrimitiveType.Cylinder, "Base", new Vector3(0f, -0.5f, 0f), new Vector3(1.1f, 0.25f, 1.1f), Materials["Wood"]);
            var alchemyScript = alchemy.AddComponent<OGAlchemyStation>();
            alchemyScript.displayName = "炼药炉";
            alchemyScript.stationType = "炼药炉";
            alchemyScript.requiredItemA = "herb";
            alchemyScript.requiredCountA = 2;
            alchemyScript.requiredItemB = "water_flask";
            alchemyScript.requiredCountB = 1;
            alchemyScript.outputItemId = "potion_minor";
            alchemyScript.outputItemName = "小型药剂";
            AddInteractionTrigger(alchemy, alchemyScript, 1.7f);
            AddLabel(alchemy, "炼药炉", Vector3.up * 1.4f, 0.1f);
        }

        static void AddFarmGrid(Transform root, Vector3 start, int rows, int cols) {
            int index = 0;
            for (int z = 0; z < rows; z++) {
                for (int x = 0; x < cols; x++) {
                    var plot = CreatePrimitive(root, PrimitiveType.Cube, "OG_Home_FarmPlot_" + index, start + new Vector3(x * 2.4f, 0.05f, z * 2.4f), new Vector3(2f, 0.05f, 2f), Materials["Soil"]);
                    var farm = plot.AddComponent<OGFarmPlot>();
                    farm.displayName = "农田";
                    AddInteractionTrigger(plot, farm, 1.2f);
                    AddLabel(plot, "农田", Vector3.up * 0.35f, 0.08f);
                    index++;
                }
            }
        }

        static void AddNPC(Transform root, string scene, int index, string name, Vector3 pos, Material mat, string[] lines, string questId, string requiredItem, int requiredCount, int rewardGold, string rewardItemId, string rewardItemName) {
            var npc = new GameObject("OG_" + scene + "_NPC_" + index + "_" + SafeName(name));
            npc.transform.SetParent(root);
            npc.transform.position = pos;
            CreateChildPrimitive(npc.transform, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 1.2f, 0.7f), mat);
            CreateChildPrimitive(npc.transform, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.85f, 0f), Vector3.one * 0.45f, mat);
            var actor = npc.AddComponent<OGNpcActor>();
            actor.displayName = name;
            actor.prompt = "交谈";
            var dialogue = npc.AddComponent<OGDialogue>();
            dialogue.lines = lines;
            if (!string.IsNullOrEmpty(questId)) {
                var quest = npc.AddComponent<OGQuestGiver>();
                quest.questId = questId;
                quest.requiredItemId = requiredItem;
                quest.requiredItemCount = requiredCount;
                quest.rewardGold = rewardGold;
                quest.rewardItemId = rewardItemId;
                quest.rewardItemName = rewardItemName;

                var memory = npc.AddComponent<OGNpcMemory>();
                memory.npcId = scene.ToLowerInvariant() + "_" + SafeName(name);
                memory.relationName = name;
            }

            AddInteractionTrigger(npc, actor, 1.8f);
            AddLabel(npc, name, Vector3.up * 2.6f, 0.11f);
        }

        static void AddVendor(Transform root, string name, Vector3 pos, string itemId, string itemName, int price, Material mat) {
            var counter = CreatePrimitive(root, PrimitiveType.Cube, "OG_Vendor_" + SafeName(name), pos + Vector3.up * 0.5f, new Vector3(3f, 1f, 1f), Materials["WoodDark"]);
            var vendor = counter.AddComponent<OGVendor>();
            vendor.displayName = name;
            vendor.soldItemId = itemId;
            vendor.soldItemName = itemName;
            vendor.price = price;
            AddInteractionTrigger(counter, vendor, 2f);
            AddLabel(counter, name + "：出售 " + itemName, Vector3.up * 1.3f, 0.09f);

            AddNPC(root, "Village", Random.Range(100, 999), name + "助手", pos + new Vector3(0f, 0f, 1.5f), mat, new[] { "先从简单补给开始，慢慢就能走远。" }, "", "", 0, 0, "", "");
        }

        static void AddCommissionBoard(Transform root, Vector3 pos) {
            var board = CreatePrimitive(root, PrimitiveType.Cube, "OG_Village_CommissionBoard", pos + Vector3.up * 1.5f, new Vector3(3f, 2f, 0.2f), Materials["WoodDark"]);
            var script = board.AddComponent<OGCommissionBoard>();
            script.displayName = "委托板";
            script.requiredItemId = "wood";
            script.requiredItemCount = 3;
            script.rewardGold = 30;
            AddInteractionTrigger(board, script, 2f);
            AddLabel(board, "委托板：交付 3 份木材", Vector3.up * 1.4f, 0.09f);
        }

        static void AddAdventureGroupPanel(Transform root, Vector3 pos) {
            var panel = CreatePrimitive(root, PrimitiveType.Cube, "OG_Village_AdventureGroupPanel", pos + Vector3.up * 1.3f, new Vector3(2.6f, 1.7f, 0.2f), Materials["PortalBlue"]);
            var script = panel.AddComponent<OGCommissionBoard>();
            script.displayName = "冒险团面板";
            script.commissionId = "adventure_group_create";
            script.requiredItemId = "stone";
            script.requiredItemCount = 2;
            script.rewardGold = 20;
            AddInteractionTrigger(panel, script, 1.8f);
            AddLabel(panel, "冒险团模拟面板", Vector3.up * 1.2f, 0.08f);
        }

        static void AddTradeDummy(Transform root, Vector3 pos) {
            AddNPC(root, "Village", 9, "交易假人", pos, Materials["NpcTrade"],
                new[] { "这个假人用于模拟面对面交易。交付 1 份草药可获得 25 金币。" },
                "trade_dummy", "herb", 1, 25, "", "");
        }

        static void AddDoor(Transform root, string name, Vector3 pos) {
            var door = CreatePrimitive(root, PrimitiveType.Cube, "OG_Door_" + SafeName(name), pos, new Vector3(1.2f, 2f, 0.15f), Materials["WoodDark"]);
            var script = door.AddComponent<OGDoorInteractable>();
            script.displayName = name;
            AddInteractionTrigger(door, script, 1.5f);
            AddLabel(door, name, Vector3.up * 1.4f, 0.08f);
        }

        static GameObject AddPet(Transform root, string scene, string name, Vector3 pos, bool tameable) {
            var pet = new GameObject("OG_" + scene + "_Pet_" + SafeName(name));
            pet.transform.SetParent(root);
            pet.transform.position = pos;
            CreateChildPrimitive(pet.transform, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.45f, 0f), new Vector3(0.7f, 0.5f, 1f), Materials["PetTeal"]);
            var health = pet.AddComponent<OGHealth>();
            health.maxHealth = 28f;
            health.currentHealth = 28f;
            if (tameable) {
                var enemy = pet.AddComponent<OGEnemyAI>();
                enemy.attackDamage = 3f;
                var tame = pet.AddComponent<OGPetTameable>();
                tame.displayName = name;
                tame.petName = name;
                AddInteractionTrigger(pet, tame, 1.6f);
            }
            else {
                pet.AddComponent<OGPetCompanion>().enabled = false;
            }

            AddLabel(pet, tameable ? name + "（可驯服）" : name, Vector3.up * 1.3f, 0.08f);
            return pet;
        }

        static GameObject AddAnimal(Transform root, string scene, string name, OGCreatureHabitKind kind, Vector3 pos, Material mat) {
            var animal = new GameObject("OG_" + scene + "_Animal_" + SafeName(name));
            animal.transform.SetParent(root);
            animal.transform.position = pos;

            if (kind == OGCreatureHabitKind.Bird) {
                CreateChildPrimitive(animal.transform, PrimitiveType.Sphere, "Body", new Vector3(0f, 0.65f, 0f), new Vector3(0.55f, 0.38f, 0.42f), mat);
                CreateChildPrimitive(animal.transform, PrimitiveType.Sphere, "Head", new Vector3(0f, 0.82f, 0.34f), Vector3.one * 0.2f, mat);
                CreateChildPrimitive(animal.transform, PrimitiveType.Cube, "Wing_L", new Vector3(-0.34f, 0.64f, 0f), new Vector3(0.12f, 0.04f, 0.52f), mat);
                CreateChildPrimitive(animal.transform, PrimitiveType.Cube, "Wing_R", new Vector3(0.34f, 0.64f, 0f), new Vector3(0.12f, 0.04f, 0.52f), mat);
            }
            else {
                CreateChildPrimitive(animal.transform, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.45f, 0f), new Vector3(0.55f, 0.45f, 0.85f), mat);
                CreateChildPrimitive(animal.transform, PrimitiveType.Sphere, "Head", new Vector3(0f, 0.7f, 0.45f), Vector3.one * 0.28f, mat);
            }

            var health = animal.AddComponent<OGHealth>();
            health.maxHealth = 12f;
            health.currentHealth = 12f;
            var habit = animal.AddComponent<OGCreatureHabitAgent>();
            habit.habitKind = kind;
            habit.nonCombatAnimal = true;
            animal.AddComponent<OGPetCompanion>().enabled = false;
            AddLabel(animal, name + "：会受惊 / 会找食物", Vector3.up * 1.35f, 0.07f);
            return animal;
        }

        static GameObject ConfigureCreatureHabit(GameObject target, OGCreatureHabitKind kind) {
            if (target == null) {
                return null;
            }

            var habit = target.GetComponent<OGCreatureHabitAgent>();
            if (habit == null) {
                habit = target.AddComponent<OGCreatureHabitAgent>();
            }

            habit.habitKind = kind;
            habit.nonCombatAnimal = kind == OGCreatureHabitKind.Rabbit || kind == OGCreatureHabitKind.Bird || kind == OGCreatureHabitKind.Deer || kind == OGCreatureHabitKind.Boar;
            return target;
        }

        static GameObject AddEnemy(Transform root, string scene, string name, Vector3 pos, Material mat, float hp, bool tameable) {
            var enemy = new GameObject("OG_" + scene + "_Enemy_" + SafeName(name));
            enemy.transform.SetParent(root);
            enemy.transform.position = pos;
            var body = CreateChildPrimitive(enemy.transform, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.7f, 0f), new Vector3(1.2f, 0.8f, 1.2f), mat);
            var head = CreateChildPrimitive(enemy.transform, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.35f, 0.45f), Vector3.one * 0.45f, mat);
            var health = enemy.AddComponent<OGHealth>();
            health.maxHealth = hp;
            health.currentHealth = hp;
            AddBNGDamageBridge(body, health, hp);
            AddBNGDamageBridge(head, health, hp);
            enemy.AddComponent<OGEnemyAI>();
            var drops = enemy.AddComponent<OGDropTable>();
            drops.itemId = name.Contains("毒蛛") ? "spider_silk" : name.Contains("狼") ? "wolf_fang" : "monster_material";
            drops.itemName = DropNameFor(name, drops.itemId);
            drops.dropMaterial = Materials["Drop"];
            if (tameable) {
                var tame = enemy.AddComponent<OGPetTameable>();
                tame.displayName = name;
                tame.petName = name;
                AddInteractionTrigger(enemy, tame, 1.8f);
            }

            AddLabel(enemy, name + " 生命 " + hp, Vector3.up * 2f, 0.09f);
            return enemy;
        }

        static void AddBNGDamageBridge(GameObject target, OGHealth health, float hp) {
            if (target == null || health == null) {
                return;
            }

            var bridge = target.GetComponent<OGBNGDamageBridge>();
            if (bridge == null) {
                bridge = target.AddComponent<OGBNGDamageBridge>();
            }

            bridge.targetHealth = health;
            bridge.Health = hp;
            bridge.DestroyOnDeath = false;
            bridge.Respawn = false;
            bridge.SelfDestruct = false;
        }

        static void AddResourceGrid(Transform root, string prefix, ResourceKind kind, Vector3 start, int cols, int rows, float spacing) {
            int index = 0;
            for (int z = 0; z < rows; z++) {
                for (int x = 0; x < cols; x++) {
                    AddResource(root, prefix + "_" + index, kind, start + new Vector3(x * spacing, 0f, z * spacing));
                    index++;
                }
            }
        }

        static void AddResourceLine(Transform root, string prefix, ResourceKind kind, Vector3 start, int count, float spacing) {
            for (int i = 0; i < count; i++) {
                AddResource(root, prefix + "_" + i, kind, start + new Vector3(i * spacing, 0f, 0f));
            }
        }

        static void AddResource(Transform root, string name, ResourceKind kind, Vector3 pos) {
            var node = new GameObject("OG_Resource_" + name);
            node.transform.SetParent(root);
            node.transform.position = pos;
            var resource = node.AddComponent<OGResourceNode>();
            resource.displayName = ResourceName(kind);

            switch (kind) {
                case ResourceKind.Tree:
                    CreateChildPrimitive(node.transform, PrimitiveType.Cylinder, "Trunk", new Vector3(0f, 1.5f, 0f), new Vector3(0.4f, 3f, 0.4f), Materials["Wood"]);
                    var leaves = CreateChildPrimitive(node.transform, PrimitiveType.Sphere, "Leaves", new Vector3(0f, 3.2f, 0f), Vector3.one * 2f, Materials["GrassDark"]);
                    RemoveColliders(leaves);
                    resource.resourceId = "wood";
                    resource.resourceName = "木材";
                    resource.requiredToolIds = "axe";
                    resource.requiredToolName = "斧头砍伐";
                    resource.hitsRequired = 2;
                    break;
                case ResourceKind.Rock:
                    CreateChildPrimitive(node.transform, PrimitiveType.Sphere, "Rock", new Vector3(0f, 0.6f, 0f), new Vector3(1.2f, 0.8f, 1f), Materials["Stone"]);
                    resource.resourceId = "stone";
                    resource.resourceName = "石头";
                    resource.requiredToolIds = "hammer,pickaxe,pick";
                    resource.requiredToolName = "锤子或镐凿石";
                    resource.hitsRequired = 2;
                    break;
                case ResourceKind.Ore:
                    CreateChildPrimitive(node.transform, PrimitiveType.Cube, "OreBlock", new Vector3(0f, 0.5f, 0f), Vector3.one, Materials["Ore"]);
                    var glow = CreateChildPrimitive(node.transform, PrimitiveType.Sphere, "OreGlow", new Vector3(0f, 1.1f, 0f), Vector3.one * 0.45f, Materials["PortalBlue"]);
                    RemoveColliders(glow);
                    resource.resourceId = "ore_blackstone";
                    resource.resourceName = "黑石矿";
                    resource.requiredToolIds = "hammer,pickaxe,pick";
                    resource.requiredToolName = "锤子或镐采矿";
                    resource.hitsRequired = 3;
                    break;
            }

            AddInteractionTrigger(node, resource, 1.8f);
            AddLabel(node, resource.resourceName, Vector3.up * 2f, 0.08f);
        }

        static void AddPickupLine(Transform root, string prefix, string itemId, string itemName, Material mat, Vector3 start, int count, float spacing) {
            for (int i = 0; i < count; i++) {
                var herb = CreatePrimitive(root, PrimitiveType.Sphere, "OG_Pickup_" + prefix + "_" + i, start + new Vector3(i * spacing, 0.25f, 0f), Vector3.one * 0.35f, mat);
                var pickup = herb.AddComponent<OGPickupItem>();
                pickup.displayName = itemName;
                pickup.itemId = itemId;
                pickup.itemName = itemName;
                pickup.count = 1;
                pickup.autoInteractOnEnter = false;
                MakeGrabbable(herb);
                AddInteractionTrigger(herb, pickup, 0.9f);
                AddLabel(herb, itemName, Vector3.up * 0.6f, 0.07f);
            }
        }

        static void AddWeapon(Transform root, string scene, string type, Vector3 pos) {
            var weapon = new GameObject("OG_" + scene + "_Weapon_" + type);
            weapon.transform.SetParent(root);
            weapon.transform.position = pos;
            OGWeapon weaponScript;

            if (type == "Shield") {
                CreateChildPrimitive(weapon.transform, PrimitiveType.Cube, "ShieldPlate", Vector3.zero, new Vector3(0.8f, 1f, 0.12f), Materials["ShieldBlue"]);
                weapon.AddComponent<OGShield>();
                weaponScript = weapon.AddComponent<OGWeapon>();
                weaponScript.damage = 2f;
            }
            else if (type == "Bow") {
                CreateChildPrimitive(weapon.transform, PrimitiveType.Cylinder, "BowBody", Vector3.zero, new Vector3(0.08f, 1.2f, 0.08f), Materials["Wood"]);
                weaponScript = weapon.AddComponent<OGRangedWeapon>();
                weaponScript.damage = 10f;
            }
            else if (type == "Staff") {
                CreateChildPrimitive(weapon.transform, PrimitiveType.Cylinder, "StaffBody", Vector3.zero, new Vector3(0.08f, 1.3f, 0.08f), Materials["Wood"]);
                CreateChildPrimitive(weapon.transform, PrimitiveType.Sphere, "Focus", new Vector3(0f, 0.75f, 0f), Vector3.one * 0.25f, Materials["MagicPurple"]);
                weaponScript = weapon.AddComponent<OGSpellCaster>();
                weaponScript.damage = 18f;
            }
            else if (type == "Gun") {
                CreateChildPrimitive(weapon.transform, PrimitiveType.Cube, "Body", Vector3.zero, new Vector3(0.8f, 0.25f, 0.25f), Materials["Metal"]);
                CreateChildPrimitive(weapon.transform, PrimitiveType.Cylinder, "Barrel", new Vector3(0.55f, 0f, 0f), new Vector3(0.12f, 0.7f, 0.12f), Materials["Metal"]);
                var gun = weapon.AddComponent<OGGunWeapon>();
                gun.damage = 22f;
                gun.ammoItemId = "bullet_basic";
                gun.projectileSpeed = 35f;
                weaponScript = gun;
            }
            else {
                CreateChildPrimitive(weapon.transform, PrimitiveType.Cylinder, "Handle", new Vector3(0f, -0.35f, 0f), new Vector3(0.12f, 0.7f, 0.12f), Materials["Wood"]);
                CreateChildPrimitive(weapon.transform, PrimitiveType.Cube, "Head", new Vector3(0f, 0.25f, 0f), type == "Knife" ? new Vector3(0.15f, 0.6f, 0.08f) : new Vector3(0.25f, 0.9f, 0.1f), Materials["Metal"]);
                weaponScript = weapon.AddComponent<OGWeapon>();
                weaponScript.damage = type == "Axe" ? 15f : type == "Hammer" ? 14f : type == "Knife" ? 8f : 12f;
            }

            weaponScript.weaponId = type.ToLowerInvariant();
            MakeGrabbable(weapon);
            ConfigureWeaponHitboxes(weapon, weaponScript);
            AddLabel(weapon, WeaponDisplayName(type), Vector3.up * 1f, 0.08f);
        }

        static void AddPortal(Transform root, string scene, string name, Vector3 pos, string targetScene, string spawnId) {
            var portal = new GameObject("OG_" + scene + "_Portal_" + SafeName(name));
            portal.transform.SetParent(root);
            portal.transform.position = pos;
            var pad = CreateChildPrimitive(portal.transform, PrimitiveType.Cylinder, "Pad", new Vector3(0f, 0.05f, 0f), new Vector3(3f, 0.1f, 3f), Materials["PortalBlue"]);
            var core = CreateChildPrimitive(portal.transform, PrimitiveType.Sphere, "Core", new Vector3(0f, 1.4f, 0f), Vector3.one * 2.4f, Materials["TransparentPurple"]);
            RemoveColliders(pad);
            RemoveColliders(core);
            var script = portal.AddComponent<OGScenePortal>();
            script.displayName = name;
            script.prompt = "站上传送点后按扳机确认";
            script.targetSceneName = targetScene;
            script.targetSpawnId = spawnId;
            script.autoTeleportOnEnter = false;
            script.confirmDistance = 2.8f;
            script.teleportCooldownSeconds = 1.2f;
            script.enterMessage = "传送中";
            AddInteractionTrigger(portal, script, 2.2f);
            AddLabel(portal, name, Vector3.up * 3f, 0.12f);
        }

        static GameObject AddSpawnPoint(Transform root, string scene, string spawnId, Vector3 pos, Quaternion rotation) {
            var spawn = new GameObject("OG_" + scene + "_Spawn_" + SafeName(spawnId));
            spawn.transform.SetParent(root);
            if (pos.y < PlayerSpawnHeight) {
                pos.y = PlayerSpawnHeight;
            }

            spawn.transform.position = pos;
            spawn.transform.rotation = rotation;
            var spawnPoint = spawn.AddComponent<OGSpawnPoint>();
            spawnPoint.spawnId = spawnId;
            AddLabel(spawn, SpawnLabel(spawnId), Vector3.up * 1.8f, 0.08f);
            return spawn;
        }

        static Vector3 PlayerStartPositionFor(string sceneKey) {
            switch (sceneKey) {
                case "Home":
                    return new Vector3(-8f, 0f, -6.8f);
                case "Forest":
                    return new Vector3(0f, 0f, -14f);
                case "Mine":
                    return new Vector3(-2f, 0f, 0f);
                case "SpiderCave":
                case "WolfDen":
                case "GuardianOutpost":
                case "BlackstoneDeep":
                    return new Vector3(0f, 0f, -1.5f);
                default:
                    return new Vector3(0f, 0f, -8f);
            }
        }

        static Quaternion PlayerStartRotationFor(string sceneKey) {
            Vector3 position = PlayerStartPositionFor(sceneKey);
            switch (sceneKey) {
                case "Home":
                    return LookAtFlat(position, HomeFocus);
                case "Village":
                    return LookAtFlat(position, VillageFocus);
                case "Forest":
                    return LookAtFlat(position, ForestDepthFocus);
                case "Mine":
                    return LookAtFlat(position, MineDepthFocus);
                case "Tutorial":
                    return LookAtFlat(position, TutorialFocus);
                default:
                    return Quaternion.identity;
            }
        }

        static Vector3 ArrivalPoint(Vector3 portalPosition, Vector3 sceneFocus) {
            return portalPosition + FlatDirection(portalPosition, sceneFocus) * PortalArrivalBackstep;
        }

        static Quaternion LookAtFlat(Vector3 from, Vector3 to) {
            Vector3 direction = FlatDirection(from, to);
            if (direction.sqrMagnitude <= 0.0001f) {
                return Quaternion.identity;
            }

            return Quaternion.LookRotation(direction, Vector3.up);
        }

        static Vector3 FlatDirection(Vector3 from, Vector3 to) {
            Vector3 direction = to - from;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.0001f) {
                return Vector3.forward;
            }

            return direction.normalized;
        }

        static void AddDungeonEntrance(Transform root, string name, Vector3 pos, string targetScene, string targetSpawnId = "FromForest") {
            var entrance = new GameObject("OG_DungeonEntrance_" + SafeName(name));
            entrance.transform.SetParent(root);
            entrance.transform.position = pos;
            var frame = CreateChildPrimitive(entrance.transform, PrimitiveType.Cube, "DoorFrame", new Vector3(0f, 1.5f, 0f), new Vector3(4f, 3f, 0.4f), Materials["DungeonPurple"]);
            var seal = CreateChildPrimitive(entrance.transform, PrimitiveType.Sphere, "Seal", new Vector3(0f, 1.6f, -0.3f), Vector3.one * 1.2f, Materials["TransparentPurple"]);
            RemoveColliders(frame);
            RemoveColliders(seal);
            var script = entrance.AddComponent<OGDungeonEntrance>();
            script.displayName = name;
            script.prompt = "站到入口后按扳机确认";
            script.targetSceneName = targetScene;
            script.targetSpawnId = targetSpawnId;
            script.autoTeleportOnEnter = false;
            script.confirmDistance = 3f;
            AddInteractionTrigger(entrance, script, 2.4f);
            AddLabel(entrance, name, Vector3.up * 3.2f, 0.12f);
        }

        static void AddRiver(Transform root, Vector3 pos, Vector3 scale) {
            var river = CreatePrimitive(root, PrimitiveType.Cube, "OG_River", pos, scale, Materials["TransparentBlue"]);
            var collider = river.GetComponent<Collider>();
            collider.isTrigger = true;
            AddLabel(river, "河流 / 饮水点", Vector3.up * 0.5f, 0.08f);
        }

        static GameObject AddEnvironmentVolume(Transform root, string name, OGEnvironmentEffectType effectType, Vector3 pos, Vector3 scale, Material mat, string label) {
            var volume = CreatePrimitive(root, PrimitiveType.Cube, "OG_Environment_" + SafeName(name), pos, scale, mat);
            foreach (var collider in volume.GetComponentsInChildren<Collider>(true)) {
                collider.isTrigger = true;
            }

            var environment = volume.AddComponent<OGEnvironmentVolume>();
            environment.Configure(effectType, label);
            AddLabel(volume, label, Vector3.up * (scale.y * 0.55f + 0.35f), 0.07f);
            return volume;
        }

        static void AddFireVisual(Transform root, string name, Vector3 pos) {
            var fire = new GameObject("OG_" + SafeName(name));
            fire.transform.SetParent(root);
            fire.transform.position = pos;
            var baseRing = CreateChildPrimitive(fire.transform, PrimitiveType.Cylinder, "StoneRing", new Vector3(0f, 0.08f, 0f), new Vector3(1.4f, 0.16f, 1.4f), Materials["Stone"]);
            var flame = CreateChildPrimitive(fire.transform, PrimitiveType.Capsule, "Flame", new Vector3(0f, 0.68f, 0f), new Vector3(0.65f, 0.95f, 0.65f), Materials["FireOrange"]);
            var glow = CreateChildPrimitive(fire.transform, PrimitiveType.Sphere, "WarmGlow", new Vector3(0f, 0.82f, 0f), Vector3.one * 1.6f, Materials["TransparentYellow"]);
            RemoveColliders(baseRing);
            RemoveColliders(flame);
            RemoveColliders(glow);
            AddLabel(fire, "营火", Vector3.up * 1.8f, 0.08f);
        }

        static GameObject AddBaitPoint(Transform root, string name, Vector3 pos, string baitType, Material mat, string label) {
            var bait = CreatePrimitive(root, PrimitiveType.Sphere, "OG_Bait_" + SafeName(name), pos, Vector3.one * 0.35f, mat);
            var source = bait.AddComponent<OGBaitSource>();
            source.baitType = baitType;
            source.attractionRange = 8f;
            var collider = bait.GetComponent<Collider>();
            if (collider != null) {
                collider.isTrigger = true;
            }

            AddLabel(bait, label, Vector3.up * 0.65f, 0.065f);
            return bait;
        }

        static void AddCrackEvent(Transform root, Vector3 pos) {
            var crack = CreatePrimitive(root, PrimitiveType.Cube, "OG_Blackstone_CrackEvent", pos, new Vector3(7f, 0.08f, 1f), Materials["EnemyRed"]);
            var interact = crack.AddComponent<OGCommissionBoard>();
            interact.displayName = "裂纹事件";
            interact.commissionId = "crack_event";
            interact.requiredItemId = "stone";
            interact.requiredItemCount = 2;
            interact.rewardGold = 40;
            AddInteractionTrigger(crack, interact, 2.5f);
            AddLabel(crack, "裂纹事件：交付石头稳定裂纹", Vector3.up * 0.8f, 0.09f);
        }

        static void AddMineSupports(Transform root) {
            for (int i = 0; i < 8; i++) {
                float z = i * 5f - 2f;
                CreateChildSupport(root, new Vector3(-4f, 0f, z));
                CreateChildSupport(root, new Vector3(4f, 0f, z));
            }
        }

        static void CreateChildSupport(Transform root, Vector3 pos) {
            var support = new GameObject("OG_Mine_Support");
            support.transform.SetParent(root);
            support.transform.position = pos;
            CreateChildPrimitive(support.transform, PrimitiveType.Cube, "Post", new Vector3(0f, 1.2f, 0f), new Vector3(0.25f, 2.4f, 0.25f), Materials["WoodDark"]);
            CreateChildPrimitive(support.transform, PrimitiveType.Cube, "Beam", new Vector3(0f, 2.4f, 0f), new Vector3(2f, 0.25f, 0.25f), Materials["WoodDark"]);
        }

        static void AddRoom(Transform root, string scene, int roomIndex, float z, Material wallMat) {
            var room = new GameObject("OG_" + scene + "_Room_" + (roomIndex + 1));
            room.transform.SetParent(root);
            room.transform.position = new Vector3(0f, 0f, z);
            CreateChildPrimitive(room.transform, PrimitiveType.Cube, "Floor", new Vector3(0f, -0.02f, 0f), new Vector3(16f, 0.05f, 12f), Materials["StoneDark"]);
            CreateChildPrimitive(room.transform, PrimitiveType.Cube, "LeftWall", new Vector3(-8f, 1.5f, 0f), new Vector3(0.3f, 3f, 12f), wallMat);
            CreateChildPrimitive(room.transform, PrimitiveType.Cube, "RightWall", new Vector3(8f, 1.5f, 0f), new Vector3(0.3f, 3f, 12f), wallMat);
            CreateChildPrimitive(room.transform, PrimitiveType.Cube, "BackWall", new Vector3(0f, 1.5f, 6f), new Vector3(16f, 3f, 0.3f), wallMat);
            AddLabel(room, "房间 " + (roomIndex + 1), Vector3.up * 3.2f, 0.1f);
        }

        static void CreateVillageBuilding(Transform root, string name, Vector3 pos, Material body, Material roof) {
            var building = new GameObject("OG_Village_Building_" + name);
            building.transform.SetParent(root);
            building.transform.position = pos;
            CreateChildPrimitive(building.transform, PrimitiveType.Cube, "Body", new Vector3(0f, 1.5f, 0f), new Vector3(5f, 3f, 4f), body);
            CreateChildPrimitive(building.transform, PrimitiveType.Cube, "Roof", new Vector3(0f, 3.2f, 0f), new Vector3(5.4f, 0.35f, 4.4f), roof);
            AddLabel(building, name, Vector3.up * 4f, 0.12f);
        }

        static void CreateRoad(Transform root, Vector3 pos, Vector3 scale) {
            var road = CreatePrimitive(root, PrimitiveType.Cube, "OG_Road", pos, scale, Materials["Road"]);
            RemoveColliders(road);
        }

        static void CreateWallRing(Transform root, string scene, float halfSize, Material mat) {
            CreatePrimitive(root, PrimitiveType.Cube, "OG_" + scene + "_Wall_North", new Vector3(0f, 1.5f, halfSize), new Vector3(halfSize * 2f, 3f, 0.4f), mat);
            CreatePrimitive(root, PrimitiveType.Cube, "OG_" + scene + "_Wall_South", new Vector3(0f, 1.5f, -halfSize), new Vector3(halfSize * 2f, 3f, 0.4f), mat);
            CreatePrimitive(root, PrimitiveType.Cube, "OG_" + scene + "_Wall_East", new Vector3(halfSize, 1.5f, 0f), new Vector3(0.4f, 3f, halfSize * 2f), mat);
            CreatePrimitive(root, PrimitiveType.Cube, "OG_" + scene + "_Wall_West", new Vector3(-halfSize, 1.5f, 0f), new Vector3(0.4f, 3f, halfSize * 2f), mat);
        }

        static Transform GetRoot() {
            var root = GameObject.Find("OG_SceneRoot");
            return root != null ? root.transform : new GameObject("OG_SceneRoot").transform;
        }

        static void CreateGround(Transform root, string name, Vector2 size, Material mat) {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = name;
            ground.transform.SetParent(root);
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(size.x / 10f, 1f, size.y / 10f);
            ground.GetComponent<Renderer>().sharedMaterial = mat;
            OGModelColliderUtility.NormalizePrimitiveSolidCollider(ground, PrimitiveType.Plane);

            var safetyCollider = GameObject.CreatePrimitive(PrimitiveType.Cube);
            safetyCollider.name = name + "_SafetyCollider";
            safetyCollider.transform.SetParent(root);
            safetyCollider.transform.position = new Vector3(0f, -0.25f, 0f);
            safetyCollider.transform.localScale = new Vector3(size.x, 0.5f, size.y);
            var renderer = safetyCollider.GetComponent<Renderer>();
            if (renderer != null) {
                renderer.enabled = false;
            }
        }

        static GameObject CreatePrimitive(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat) {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = scale;
            if (mat != null) {
                go.GetComponent<Renderer>().sharedMaterial = mat;
            }

            OGModelColliderUtility.NormalizePrimitiveSolidCollider(go, type);
            return go;
        }

        static GameObject CreateChildPrimitive(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Material mat) {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (mat != null) {
                go.GetComponent<Renderer>().sharedMaterial = mat;
            }

            OGModelColliderUtility.NormalizePrimitiveSolidCollider(go, type);
            return go;
        }

        static void AddInteractionTrigger(GameObject target, OGInteractable interactable, float radius) {
            var trigger = new GameObject("OG_InteractionTrigger");
            trigger.transform.SetParent(target.transform, false);
            trigger.transform.localPosition = Vector3.zero;
            SetWorldScale(trigger.transform, Vector3.one);
            OGModelColliderUtility.NormalizeInteractionTriggerCollider(trigger, target, radius);
            var body = trigger.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var proxy = trigger.AddComponent<OGInteractionTrigger>();
            proxy.target = interactable;
        }

        static void RemoveColliders(GameObject target) {
            if (target == null) {
                return;
            }

            foreach (var collider in target.GetComponents<Collider>()) {
                Object.DestroyImmediate(collider);
            }
        }

        static void SetWorldScale(Transform target, Vector3 worldScale) {
            if (target == null) {
                return;
            }

            Vector3 parentScale = target.parent != null ? target.parent.lossyScale : Vector3.one;
            target.localScale = new Vector3(
                SafeDivide(worldScale.x, parentScale.x),
                SafeDivide(worldScale.y, parentScale.y),
                SafeDivide(worldScale.z, parentScale.z)
            );
        }

        static float SafeDivide(float value, float divisor) {
            return Mathf.Abs(divisor) < 0.0001f ? value : value / divisor;
        }

        static void AddLabel(GameObject target, string label, Vector3 localOffset, float characterSize) {
            var labelComponent = target.GetComponent<OGPrototypeLabel>();
            if (labelComponent == null) {
                labelComponent = target.AddComponent<OGPrototypeLabel>();
            }

            labelComponent.label = label;
            labelComponent.localOffset = localOffset;
            labelComponent.fontAsset = OGTMPFontAssetUtility.GetOrCreateFontAsset();
            labelComponent.fontSize = Mathf.Max(0.4f, characterSize * 10f);
            labelComponent.EnsureText();
        }

        static string WeaponDisplayName(string type) {
            switch (type) {
                case "Sword": return "长剑";
                case "Axe": return "斧头";
                case "Hammer": return "锤子";
                case "Knife": return "短刀";
                case "Shield": return "盾牌";
                case "Bow": return "弓";
                case "Staff": return "法杖";
                case "Gun": return "枪械";
                default: return type;
            }
        }

        static string ResourceName(ResourceKind kind) {
            switch (kind) {
                case ResourceKind.Tree: return "树木";
                case ResourceKind.Rock: return "石头";
                case ResourceKind.Ore: return "矿石";
                default: return kind.ToString();
            }
        }

        static string DropNameFor(string enemyName, string itemId) {
            if (enemyName.Contains("毒蛛")) {
                return "蛛丝";
            }

            if (enemyName.Contains("狼")) {
                return "狼牙";
            }

            return "怪物材料";
        }

        static string SpawnDisplayName(string spawnId) {
            switch (spawnId) {
                case "PlayerStart": return "玩家起点";
                case "FromHome": return "来自家园";
                case "FromTutorial": return "来自教学场";
                case "FromVillage": return "来自新手村";
                case "FromForest": return "来自晨风森林";
                case "FromMine": return "来自黑石矿道";
                case "FromSpiderCave": return "来自毒蛛洞";
                case "FromWolfDen": return "来自森林狼穴";
                case "FromGuardianOutpost": return "来自守护者哨站";
                case "FromBlackstoneDeep": return "来自黑石深层";
                default: return spawnId;
            }
        }

        static string SpawnLabel(string spawnId) {
            if (spawnId == "PlayerStart") {
                return "初始出生点：玩家起点";
            }

            return "到达点：" + SpawnDisplayName(spawnId);
        }

        static void MakeGrabbable(GameObject target) {
            EnsureRootCollider(target);

            if (target.GetComponent<Rigidbody>() == null) {
                var body = target.AddComponent<Rigidbody>();
                body.mass = 1f;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }

            var grab = target.GetComponent<Grabbable>();
            if (grab == null) {
                grab = target.AddComponent<Grabbable>();
            }

            grab.GrabMechanic = GrabType.Precise;
            grab.GrabPhysics = GrabPhysics.Velocity;
            grab.GrabButton = GrabButton.Grip;
            grab.Grabtype = HoldType.HoldDown;
            grab.RemoteGrabbable = true;
            grab.RemoteGrabDistance = 3f;
            grab.MakeChildCollidersGrabbable = true;
            AddGrabbableChildren(target, grab);
        }

        static void EnsureRootCollider(GameObject target) {
            if (target.GetComponent<Collider>() != null) {
                return;
            }

            var collider = target.AddComponent<BoxCollider>();
            var renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) {
                collider.size = Vector3.one * 0.5f;
                collider.center = Vector3.zero;
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) {
                bounds.Encapsulate(renderers[i].bounds);
            }

            collider.center = target.transform.InverseTransformPoint(bounds.center);
            Vector3 localSize = target.transform.InverseTransformVector(bounds.size);
            collider.size = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
        }

        static void AddGrabbableChildren(GameObject target, Grabbable grab) {
            foreach (var collider in target.GetComponentsInChildren<Collider>(true)) {
                if (collider == null || collider.gameObject == target) {
                    continue;
                }

                var child = collider.GetComponent<GrabbableChild>();
                if (child == null) {
                    child = collider.gameObject.AddComponent<GrabbableChild>();
                }

                child.ParentGrabbable = grab;
            }
        }

        static void ConfigureWeaponHitboxes(GameObject weapon, OGWeapon owner) {
            foreach (var collider in weapon.GetComponentsInChildren<Collider>(true)) {
                if (collider == null || collider.isTrigger) {
                    continue;
                }

                var hitbox = collider.GetComponent<OGWeaponHitbox>();
                if (hitbox == null) {
                    hitbox = collider.gameObject.AddComponent<OGWeaponHitbox>();
                }

                hitbox.owner = owner;
            }
        }

        static void InstantiatePlayerRig(Vector3 position, Quaternion rotation) {
            if (position.y < PlayerSpawnHeight) {
                position.y = PlayerSpawnHeight;
            }

            GameObject rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(XRRigPrefabPath);
            if (rigPrefab != null) {
                var rig = PrefabUtility.InstantiatePrefab(rigPrefab) as GameObject;
                rig.name = "XR Rig Advanced";
                rig.transform.position = position;
                rig.transform.rotation = rotation;
                TryTag(rig, "Player");
                ConfigureGeneratedPlayerRig(rig);
                return;
            }

            var fallback = new GameObject("Fallback XR Camera");
            fallback.transform.position = position + Vector3.up * 1.6f;
            fallback.AddComponent<Camera>();
            TryTag(fallback, "Player");
        }

        static void ConfigureGeneratedPlayerRig(GameObject rig) {
            var player = rig.GetComponentInChildren<BNGPlayerController>(true);
            if (player != null) {
                player.MinElevation = PlayerFallResetY;
                var groundedLayers = player.GroundedLayers;
                groundedLayers.value |= 1;
                player.GroundedLayers = groundedLayers;
            }

            var characterController = rig.GetComponentInChildren<CharacterController>(true);
            if (characterController != null && characterController.skinWidth < 0.02f) {
                characterController.skinWidth = 0.03f;
            }

            foreach (var locomotion in rig.GetComponentsInChildren<SmoothLocomotion>(true)) {
                ConfigureLocomotion(locomotion);
            }
        }

        static void ConfigureMovementTuner(OGPlayerMovementTuner tuner) {
            if (tuner == null) {
                return;
            }

            tuner.movementSpeed = PrototypeMovementSpeed;
            tuner.sprintSpeed = PrototypeSprintSpeed;
            tuner.strafeSpeed = PrototypeStrafeSpeed;
            tuner.strafeSprintSpeed = PrototypeStrafeSprintSpeed;
            tuner.airControlSpeed = PrototypeAirControlSpeed;
            tuner.applyOnAwake = true;
            tuner.applyOnStart = true;
        }

        static void ConfigureLocomotion(SmoothLocomotion locomotion) {
            if (locomotion == null) {
                return;
            }

            locomotion.MovementSpeed = PrototypeMovementSpeed;
            locomotion.SprintSpeed = PrototypeSprintSpeed;
            locomotion.StrafeSpeed = PrototypeStrafeSpeed;
            locomotion.StrafeSprintSpeed = PrototypeStrafeSprintSpeed;
            locomotion.AirControlSpeed = PrototypeAirControlSpeed;
        }

        static void InstantiateEventSystem() {
            GameObject eventPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EventSystemPrefabPath);
            if (eventPrefab != null) {
                var eventSystem = PrefabUtility.InstantiatePrefab(eventPrefab) as GameObject;
                eventSystem.name = "EventSystem";
            }
        }

        static void TryTag(GameObject go, string tag) {
            try {
                go.tag = tag;
            }
            catch {
                // Default tags may differ in template projects.
            }
        }

        static void GenerateBasePrefabs() {
            SavePrimitivePrefab(PrimitiveType.Cube, "OG_Prefab_Cube", Materials["PrototypeWhite"]);
            SavePrimitivePrefab(PrimitiveType.Sphere, "OG_Prefab_Sphere", Materials["PrototypeWhite"]);
            SavePrimitivePrefab(PrimitiveType.Capsule, "OG_Prefab_Capsule", Materials["PrototypeWhite"]);
            SavePrimitivePrefab(PrimitiveType.Cylinder, "OG_Prefab_Cylinder", Materials["PrototypeWhite"]);
            SavePrimitivePrefab(PrimitiveType.Plane, "OG_Prefab_Plane", Materials["Grass"]);
        }

        static void SavePrimitivePrefab(PrimitiveType type, string name, Material mat) {
            string path = PrefabsPath + "/" + name + ".prefab";
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (mat != null) {
                go.GetComponent<Renderer>().sharedMaterial = mat;
            }

            OGModelColliderUtility.NormalizePrimitiveSolidCollider(go, type);
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }

        static void EnsureFolders() {
            Directory.CreateDirectory(ScriptsPath);
            Directory.CreateDirectory(EditorPath);
            Directory.CreateDirectory(MaterialsPath);
            Directory.CreateDirectory(PrefabsPath);
            Directory.CreateDirectory(ScenesPath);
            Directory.CreateDirectory(DataPath);
            AssetDatabase.Refresh();
        }

        static void LoadOrCreateMaterials() {
            Materials.Clear();
            AddMaterial("PrototypeWhite", new Color(0.85f, 0.85f, 0.85f, 1f));
            AddMaterial("Grass", new Color(0.25f, 0.62f, 0.25f, 1f));
            AddMaterial("GrassDark", new Color(0.12f, 0.42f, 0.18f, 1f));
            AddMaterial("Wood", new Color(0.46f, 0.28f, 0.12f, 1f));
            AddMaterial("WoodLight", new Color(0.62f, 0.42f, 0.2f, 1f));
            AddMaterial("WoodDark", new Color(0.24f, 0.13f, 0.06f, 1f));
            AddMaterial("Stone", new Color(0.45f, 0.45f, 0.43f, 1f));
            AddMaterial("StoneDark", new Color(0.18f, 0.18f, 0.18f, 1f));
            AddMaterial("MineGround", new Color(0.1f, 0.1f, 0.12f, 1f));
            AddMaterial("Ore", new Color(0.08f, 0.1f, 0.13f, 1f));
            AddMaterial("Metal", new Color(0.35f, 0.38f, 0.4f, 1f));
            AddMaterial("Herb", new Color(0.25f, 0.95f, 0.35f, 1f));
            AddMaterial("Soil", new Color(0.28f, 0.15f, 0.08f, 1f));
            AddMaterial("Road", new Color(0.55f, 0.48f, 0.35f, 1f));
            AddMaterial("FireOrange", new Color(1f, 0.36f, 0.05f, 1f));
            AddMaterial("PortalBlue", new Color(0.05f, 0.45f, 1f, 1f));
            AddMaterial("TransparentBlue", new Color(0.1f, 0.75f, 1f, 0.35f));
            AddMaterial("TransparentPurple", new Color(0.55f, 0.1f, 0.95f, 0.35f));
            AddMaterial("TransparentGreen", new Color(0.1f, 0.85f, 0.32f, 0.28f));
            AddMaterial("TransparentYellow", new Color(1f, 0.85f, 0.1f, 0.28f));
            AddMaterial("MysticGold", new Color(1f, 0.86f, 0.25f, 1f));
            AddMaterial("MagicPurple", new Color(0.55f, 0.18f, 0.95f, 1f));
            AddMaterial("DungeonPurple", new Color(0.22f, 0.09f, 0.35f, 1f));
            AddMaterial("EnemyRed", new Color(0.9f, 0.1f, 0.1f, 1f));
            AddMaterial("EnemyPurple", new Color(0.55f, 0f, 0.7f, 1f));
            AddMaterial("EnemyBlack", new Color(0.05f, 0.05f, 0.05f, 1f));
            AddMaterial("PetTeal", new Color(0.1f, 0.85f, 0.7f, 1f));
            AddMaterial("NpcGuardian", new Color(0.9f, 0.8f, 0.45f, 1f));
            AddMaterial("NpcCommon", new Color(0.3f, 0.55f, 0.85f, 1f));
            AddMaterial("NpcTrade", new Color(0.95f, 0.65f, 0.2f, 1f));
            AddMaterial("QuestYellow", new Color(1f, 0.86f, 0.05f, 1f));
            AddMaterial("ShieldBlue", new Color(0.22f, 0.32f, 0.52f, 1f));
            AddMaterial("Drop", new Color(0.95f, 0.75f, 0.2f, 1f));
        }

        static void AddMaterial(string name, Color color) {
            string path = MaterialsPath + "/OG_Mat_" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) {
                    shader = Shader.Find("Standard");
                }

                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.color = color;
            if (color.a < 0.99f) {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
            }

            EditorUtility.SetDirty(mat);
            Materials[name] = mat;
        }

        static void AddScenesToBuildSettings() {
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (var existing in EditorBuildSettings.scenes) {
                if (!existing.path.StartsWith(ScenesPath)) {
                    scenes.Add(existing);
                }
            }

            foreach (var spec in SceneSpecs) {
                scenes.Add(new EditorBuildSettingsScene(ScenesPath + "/" + spec.SceneName + ".unity", true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static string SafeName(string name) {
            return name.Replace(" ", "").Replace("/", "").Replace("\\", "").Replace(":", "");
        }

        enum ResourceKind {
            Tree,
            Rock,
            Ore
        }

        class SceneSpec {
            public readonly string Key;
            public readonly string SceneName;
            public readonly string DisplayName;

            public SceneSpec(string key, string sceneName, string displayName) {
                Key = key;
                SceneName = sceneName;
                DisplayName = displayName;
            }
        }
    }

}
