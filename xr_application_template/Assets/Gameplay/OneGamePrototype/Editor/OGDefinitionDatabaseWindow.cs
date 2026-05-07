using System;
using System.Collections.Generic;
using System.IO;
using OneGamePrototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OneGamePrototype.EditorTools {

    public class OGDefinitionDatabaseWindow : EditorWindow {
        const string RootPath = "Assets/Gameplay/OneGamePrototype";
        const string DataPath = RootPath + "/Data";
        const string DefinitionsPath = DataPath + "/Definitions";
        const string ItemsPath = DefinitionsPath + "/Items";
        const string QuestsPath = DefinitionsPath + "/Quests";
        const string RecipesPath = DefinitionsPath + "/Recipes";
        const string ResourcesPath = DefinitionsPath + "/Resources";
        const string WeaponsPath = DefinitionsPath + "/Weapons";
        const string EnemiesPath = DefinitionsPath + "/Enemies";
        const string DatabasePath = RootPath + "/Resources/OneGame/OG_DefinitionDatabase.asset";

        readonly string[] tabs = {
            "物品",
            "任务",
            "配方",
            "资源点",
            "武器",
            "敌人"
        };

        int tabIndex;
        string filter = "";
        string newId = "";
        string newName = "";
        Vector2 listScroll;
        Vector2 inspectorScroll;
        UnityEngine.Object selectedAsset;
        Editor selectedEditor;

        bool weaponSetDamage;
        bool weaponScaleDamage;
        bool weaponSetDurability;
        bool weaponScaleDurability;
        bool weaponSetCooldown;
        float weaponDamage = 12f;
        float weaponDamageScale = 1f;
        float weaponDurability = 100f;
        float weaponDurabilityScale = 1f;
        float weaponCooldown = 0.45f;

        bool enemySetHealth;
        bool enemyScaleHealth;
        bool enemySetAttackDamage;
        bool enemyScaleAttackDamage;
        bool enemySetMoveSpeed;
        float enemyHealth = 40f;
        float enemyHealthScale = 1f;
        float enemyAttackDamage = 8f;
        float enemyAttackDamageScale = 1f;
        float enemyMoveSpeed = 1.4f;

        [MenuItem("OneGame/Prototype/Data/Open Data Manager")]
        public static void Open() {
            var window = GetWindow<OGDefinitionDatabaseWindow>("OneGame Data");
            window.minSize = new Vector2(920f, 560f);
            window.Show();
        }

        void OnDisable() {
            DestroyCachedEditor();
        }

        void OnGUI() {
            DrawHeader();

            var database = LoadDatabase();
            if (database == null) {
                EditorGUILayout.HelpBox("未找到数据库。先点击“生成默认数据库”。", MessageType.Warning);
                return;
            }

            tabIndex = GUILayout.Toolbar(tabIndex, tabs);
            filter = EditorGUILayout.TextField("筛选", filter);

            EditorGUILayout.BeginHorizontal();
            switch (tabIndex) {
                case 0:
                    DrawAssetTab("物品", ItemsPath, database.items, LoadAssets<OGItemDefinition>(ItemsPath), ConfigureItem, LabelItem, null);
                    break;
                case 1:
                    DrawAssetTab("任务", QuestsPath, database.quests, LoadAssets<OGQuestDefinition>(QuestsPath), ConfigureQuest, LabelQuest, null);
                    break;
                case 2:
                    DrawAssetTab("配方", RecipesPath, database.recipes, LoadAssets<OGRecipeDefinition>(RecipesPath), ConfigureRecipe, LabelRecipe, null);
                    break;
                case 3:
                    DrawAssetTab("资源点", ResourcesPath, database.resourceNodes, LoadAssets<OGResourceNodeDefinition>(ResourcesPath), ConfigureResourceNode, LabelResourceNode, null);
                    break;
                case 4:
                    DrawAssetTab("武器", WeaponsPath, database.weapons, LoadAssets<OGWeaponDefinition>(WeaponsPath), ConfigureWeapon, LabelWeapon, DrawWeaponBatchTools);
                    break;
                case 5:
                    DrawAssetTab("敌人", EnemiesPath, database.enemies, LoadAssets<OGEnemyDefinition>(EnemiesPath), ConfigureEnemy, LabelEnemy, DrawEnemyBatchTools);
                    break;
            }

            EditorGUILayout.EndHorizontal();
        }

        void DrawHeader() {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            if (GUILayout.Button("生成默认数据库", EditorStyles.toolbarButton, GUILayout.Width(110f))) {
                OGDefinitionDatabaseGenerator.GenerateDefaultDefinitionDatabaseBatch();
                selectedAsset = null;
                DestroyCachedEditor();
                GUIUtility.ExitGUI();
            }

            if (GUILayout.Button("保存", EditorStyles.toolbarButton, GUILayout.Width(56f))) {
                SaveAll();
            }

            if (GUILayout.Button("定位数据库", EditorStyles.toolbarButton, GUILayout.Width(82f))) {
                Selection.activeObject = LoadDatabase();
                EditorGUIUtility.PingObject(Selection.activeObject);
            }

            GUILayout.FlexibleSpace();
            EditorGUILayout.LabelField(DatabasePath, EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
        }

        void DrawAssetTab<T>(string title, string folder, List<T> databaseList, T[] allAssets, Action<T, string, string> configure, Func<T, string> label, Action<T[]> drawBatchTools) where T : ScriptableObject {
            var filtered = FilterAssets(allAssets, label);

            EditorGUILayout.BeginVertical(GUILayout.Width(330f));
            EditorGUILayout.LabelField(title + "列表", EditorStyles.boldLabel);

            listScroll = EditorGUILayout.BeginScrollView(listScroll, "box", GUILayout.ExpandHeight(true));
            for (int i = 0; i < filtered.Length; i++) {
                var asset = filtered[i];
                bool selected = selectedAsset == asset;
                if (GUILayout.Toggle(selected, label(asset), "Button")) {
                    SelectAsset(asset);
                }
            }

            EditorGUILayout.EndScrollView();
            DrawCreateBar(title, folder, databaseList, configure);
            DrawDeleteDuplicateBar(folder, databaseList, configure);
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical(GUILayout.Width(260f));
            if (drawBatchTools != null) {
                drawBatchTools(filtered);
            }
            else {
                EditorGUILayout.HelpBox("单个资产可在右侧直接编辑。", MessageType.Info);
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical();
            DrawInspector();
            EditorGUILayout.EndVertical();
        }

        void DrawCreateBar<T>(string title, string folder, List<T> databaseList, Action<T, string, string> configure) where T : ScriptableObject {
            EditorGUILayout.LabelField("新增" + title, EditorStyles.boldLabel);
            newId = EditorGUILayout.TextField("ID", newId);
            newName = EditorGUILayout.TextField("名称", newName);

            EditorGUI.BeginDisabledGroup(string.IsNullOrWhiteSpace(newId));
            if (GUILayout.Button("创建")) {
                EnsureFolder(folder);
                string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/OG_" + typeof(T).Name.Replace("Definition", "") + "_" + SafeFileName(newId) + ".asset");
                var asset = CreateInstance<T>();
                configure(asset, newId.Trim(), string.IsNullOrWhiteSpace(newName) ? newId.Trim() : newName.Trim());
                AssetDatabase.CreateAsset(asset, path);
                AddToDatabase(databaseList, asset);
                SaveAll();
                SelectAsset(asset);
                newId = "";
                newName = "";
                GUIUtility.ExitGUI();
            }

            EditorGUI.EndDisabledGroup();
        }

        void DrawDeleteDuplicateBar<T>(string folder, List<T> databaseList, Action<T, string, string> configure) where T : ScriptableObject {
            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginDisabledGroup(selectedAsset == null || !(selectedAsset is T));
            if (GUILayout.Button("复制选中")) {
                var source = selectedAsset as T;
                string oldPath = AssetDatabase.GetAssetPath(source);
                string newPath = AssetDatabase.GenerateUniqueAssetPath(Path.Combine(folder, source.name + "_Copy.asset").Replace("\\", "/"));
                AssetDatabase.CopyAsset(oldPath, newPath);
                var copy = AssetDatabase.LoadAssetAtPath<T>(newPath);
                MakeDuplicateId(copy);
                AddToDatabase(databaseList, copy);
                SaveAll();
                SelectAsset(copy);
                GUIUtility.ExitGUI();
            }

            if (GUILayout.Button("删除选中")) {
                var asset = selectedAsset as T;
                string path = AssetDatabase.GetAssetPath(asset);
                if (EditorUtility.DisplayDialog("删除数据资产", "确认删除 " + asset.name + "？", "删除", "取消")) {
                    databaseList.Remove(asset);
                    selectedAsset = null;
                    DestroyCachedEditor();
                    AssetDatabase.DeleteAsset(path);
                    SaveAll();
                    GUIUtility.ExitGUI();
                }
            }

            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();
        }

        void DrawInspector() {
            EditorGUILayout.LabelField("详细编辑", EditorStyles.boldLabel);
            if (selectedAsset == null) {
                EditorGUILayout.HelpBox("从左侧选择一个数据资产。", MessageType.Info);
                return;
            }

            if (selectedEditor == null || selectedEditor.target != selectedAsset) {
                DestroyCachedEditor();
                selectedEditor = Editor.CreateEditor(selectedAsset);
            }

            inspectorScroll = EditorGUILayout.BeginScrollView(inspectorScroll, "box");
            EditorGUI.BeginChangeCheck();
            selectedEditor.OnInspectorGUI();
            if (EditorGUI.EndChangeCheck()) {
                EditorUtility.SetDirty(selectedAsset);
                EditorUtility.SetDirty(LoadDatabase());
            }

            EditorGUILayout.EndScrollView();
        }

        void DrawWeaponBatchTools(OGWeaponDefinition[] weapons) {
            EditorGUILayout.LabelField("武器批量调整", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("作用范围：当前筛选结果。清空筛选就是全部武器。", MessageType.Info);
            EditorGUILayout.LabelField("数量", weapons.Length.ToString());

            weaponSetDamage = EditorGUILayout.ToggleLeft("设置伤害", weaponSetDamage);
            if (weaponSetDamage) {
                weaponDamage = EditorGUILayout.FloatField("伤害", weaponDamage);
            }

            weaponScaleDamage = EditorGUILayout.ToggleLeft("伤害倍率", weaponScaleDamage);
            if (weaponScaleDamage) {
                weaponDamageScale = EditorGUILayout.FloatField("倍率", weaponDamageScale);
            }

            weaponSetDurability = EditorGUILayout.ToggleLeft("设置耐久", weaponSetDurability);
            if (weaponSetDurability) {
                weaponDurability = EditorGUILayout.FloatField("耐久", weaponDurability);
            }

            weaponScaleDurability = EditorGUILayout.ToggleLeft("耐久倍率", weaponScaleDurability);
            if (weaponScaleDurability) {
                weaponDurabilityScale = EditorGUILayout.FloatField("倍率", weaponDurabilityScale);
            }

            weaponSetCooldown = EditorGUILayout.ToggleLeft("设置手动攻击冷却", weaponSetCooldown);
            if (weaponSetCooldown) {
                weaponCooldown = EditorGUILayout.FloatField("冷却", weaponCooldown);
            }

            EditorGUI.BeginDisabledGroup(weapons.Length == 0);
            if (GUILayout.Button("应用到筛选武器")) {
                for (int i = 0; i < weapons.Length; i++) {
                    var weapon = weapons[i];
                    Undo.RecordObject(weapon, "Batch Edit Weapons");
                    if (weaponSetDamage) {
                        weapon.damage = Mathf.Max(0f, weaponDamage);
                    }
                    if (weaponScaleDamage) {
                        weapon.damage = Mathf.Max(0f, weapon.damage * weaponDamageScale);
                    }
                    if (weaponSetDurability) {
                        weapon.durability = Mathf.Max(0f, weaponDurability);
                    }
                    if (weaponScaleDurability) {
                        weapon.durability = Mathf.Max(0f, weapon.durability * weaponDurabilityScale);
                    }
                    if (weaponSetCooldown) {
                        weapon.manualAttackCooldown = Mathf.Max(0.01f, weaponCooldown);
                    }
                    EditorUtility.SetDirty(weapon);
                }
                SaveAll();
            }

            if (GUILayout.Button("同步到当前打开场景武器")) {
                ApplyWeaponDefinitionsToOpenScenes(weapons);
            }

            EditorGUI.EndDisabledGroup();
        }

        void DrawEnemyBatchTools(OGEnemyDefinition[] enemies) {
            EditorGUILayout.LabelField("敌人批量调整", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("作用范围：当前筛选结果。清空筛选就是全部敌人。", MessageType.Info);
            EditorGUILayout.LabelField("数量", enemies.Length.ToString());

            enemySetHealth = EditorGUILayout.ToggleLeft("设置生命", enemySetHealth);
            if (enemySetHealth) {
                enemyHealth = EditorGUILayout.FloatField("生命", enemyHealth);
            }

            enemyScaleHealth = EditorGUILayout.ToggleLeft("生命倍率", enemyScaleHealth);
            if (enemyScaleHealth) {
                enemyHealthScale = EditorGUILayout.FloatField("倍率", enemyHealthScale);
            }

            enemySetAttackDamage = EditorGUILayout.ToggleLeft("设置攻击伤害", enemySetAttackDamage);
            if (enemySetAttackDamage) {
                enemyAttackDamage = EditorGUILayout.FloatField("攻击伤害", enemyAttackDamage);
            }

            enemyScaleAttackDamage = EditorGUILayout.ToggleLeft("攻击伤害倍率", enemyScaleAttackDamage);
            if (enemyScaleAttackDamage) {
                enemyAttackDamageScale = EditorGUILayout.FloatField("倍率", enemyAttackDamageScale);
            }

            enemySetMoveSpeed = EditorGUILayout.ToggleLeft("设置移动速度", enemySetMoveSpeed);
            if (enemySetMoveSpeed) {
                enemyMoveSpeed = EditorGUILayout.FloatField("移动速度", enemyMoveSpeed);
            }

            EditorGUI.BeginDisabledGroup(enemies.Length == 0);
            if (GUILayout.Button("应用到筛选敌人")) {
                for (int i = 0; i < enemies.Length; i++) {
                    var enemy = enemies[i];
                    Undo.RecordObject(enemy, "Batch Edit Enemies");
                    if (enemySetHealth) {
                        enemy.maxHealth = Mathf.Max(1f, enemyHealth);
                    }
                    if (enemyScaleHealth) {
                        enemy.maxHealth = Mathf.Max(1f, enemy.maxHealth * enemyHealthScale);
                    }
                    if (enemySetAttackDamage) {
                        enemy.attackDamage = Mathf.Max(0f, enemyAttackDamage);
                    }
                    if (enemyScaleAttackDamage) {
                        enemy.attackDamage = Mathf.Max(0f, enemy.attackDamage * enemyAttackDamageScale);
                    }
                    if (enemySetMoveSpeed) {
                        enemy.moveSpeed = Mathf.Max(0f, enemyMoveSpeed);
                    }
                    EditorUtility.SetDirty(enemy);
                }
                SaveAll();
            }

            if (GUILayout.Button("同步到当前打开场景敌人")) {
                ApplyEnemyDefinitionsToOpenScenes(enemies);
            }

            EditorGUI.EndDisabledGroup();
        }

        void ApplyWeaponDefinitionsToOpenScenes(OGWeaponDefinition[] definitions) {
            var index = new Dictionary<string, OGWeaponDefinition>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < definitions.Length; i++) {
                var definition = definitions[i];
                if (definition != null && !string.IsNullOrEmpty(definition.weaponId)) {
                    index[definition.weaponId] = definition;
                }
            }

            int changed = 0;
            foreach (var weapon in Resources.FindObjectsOfTypeAll<OGWeapon>()) {
                if (!IsEditableSceneObject(weapon) || string.IsNullOrEmpty(weapon.weaponId)) {
                    continue;
                }

                OGWeaponDefinition definition;
                if (!index.TryGetValue(weapon.weaponId, out definition)) {
                    continue;
                }

                Undo.RecordObject(weapon, "Apply Weapon Definition");
                ApplyWeaponDefinition(weapon, definition);
                EditorUtility.SetDirty(weapon);
                EditorSceneManager.MarkSceneDirty(weapon.gameObject.scene);
                changed++;
            }

            foreach (var adapter in Resources.FindObjectsOfTypeAll<OGBNGWeaponAdapter>()) {
                if (!IsEditableSceneObject(adapter) || string.IsNullOrEmpty(adapter.weaponId)) {
                    continue;
                }

                OGWeaponDefinition definition;
                if (!index.TryGetValue(adapter.weaponId, out definition)) {
                    continue;
                }

                Undo.RecordObject(adapter, "Apply BNG Weapon Definition");
                adapter.damage = definition.damage;
                adapter.meleeMinHitVelocity = definition.minHitVelocity;
                adapter.meleeManualAttackRadius = definition.manualAttackRadius;
                adapter.meleeManualAttackDistance = definition.manualAttackDistance;
                EditorUtility.SetDirty(adapter);
                EditorSceneManager.MarkSceneDirty(adapter.gameObject.scene);
                changed++;
            }

            EditorUtility.DisplayDialog("同步完成", "已同步武器组件：" + changed, "确定");
        }

        void ApplyEnemyDefinitionsToOpenScenes(OGEnemyDefinition[] definitions) {
            var index = new Dictionary<string, OGEnemyDefinition>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < definitions.Length; i++) {
                var definition = definitions[i];
                if (definition != null && !string.IsNullOrEmpty(definition.enemyId)) {
                    index[definition.enemyId] = definition;
                }
            }

            int changed = 0;
            foreach (var enemy in Resources.FindObjectsOfTypeAll<OGEnemyAI>()) {
                if (!IsEditableSceneObject(enemy) || string.IsNullOrEmpty(enemy.enemyId)) {
                    continue;
                }

                OGEnemyDefinition definition;
                if (!index.TryGetValue(enemy.enemyId, out definition)) {
                    continue;
                }

                Undo.RecordObject(enemy, "Apply Enemy Definition");
                ApplyEnemyDefinition(enemy, definition);
                EditorUtility.SetDirty(enemy);

                var health = enemy.GetComponent<OGHealth>();
                if (health != null) {
                    Undo.RecordObject(health, "Apply Enemy Health Definition");
                    health.maxHealth = definition.maxHealth;
                    health.currentHealth = definition.maxHealth;
                    EditorUtility.SetDirty(health);
                }

                EditorSceneManager.MarkSceneDirty(enemy.gameObject.scene);
                changed++;
            }

            EditorUtility.DisplayDialog("同步完成", "已同步敌人组件：" + changed, "确定");
        }

        bool IsEditableSceneObject(Component component) {
            return component != null
                && component.gameObject != null
                && component.gameObject.scene.IsValid()
                && component.gameObject.scene.isLoaded
                && !EditorUtility.IsPersistent(component);
        }

        void ApplyWeaponDefinition(OGWeapon weapon, OGWeaponDefinition definition) {
            weapon.damage = definition.damage;
            weapon.durability = definition.durability;
            weapon.durabilityLoss = definition.durabilityLoss;
            weapon.minHitVelocity = definition.minHitVelocity;
            weapon.manualAttackRadius = definition.manualAttackRadius;
            weapon.manualAttackDistance = definition.manualAttackDistance;
            weapon.manualAttackAngle = definition.manualAttackAngle;
            weapon.manualAttackCooldown = definition.manualAttackCooldown;
        }

        void ApplyEnemyDefinition(OGEnemyAI enemy, OGEnemyDefinition definition) {
            enemy.moveSpeed = definition.moveSpeed;
            enemy.aggroRange = definition.aggroRange;
            enemy.attackRange = definition.attackRange;
            enemy.attackDamage = definition.attackDamage;
            enemy.attackCooldown = definition.attackCooldown;
            enemy.tutorialAttackDamage = definition.tutorialAttackDamage;
        }

        T[] FilterAssets<T>(T[] assets, Func<T, string> label) where T : ScriptableObject {
            if (string.IsNullOrWhiteSpace(filter)) {
                return assets;
            }

            string needle = filter.Trim().ToLowerInvariant();
            var result = new List<T>();
            for (int i = 0; i < assets.Length; i++) {
                string text = label(assets[i]);
                if (!string.IsNullOrEmpty(text) && text.ToLowerInvariant().Contains(needle)) {
                    result.Add(assets[i]);
                }
            }

            return result.ToArray();
        }

        T[] LoadAssets<T>(string folder) where T : ScriptableObject {
            EnsureFolder(folder);
            string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder });
            var assets = new List<T>();
            for (int i = 0; i < guids.Length; i++) {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null) {
                    assets.Add(asset);
                }
            }

            assets.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
            return assets.ToArray();
        }

        void SelectAsset(UnityEngine.Object asset) {
            if (selectedAsset == asset) {
                return;
            }

            selectedAsset = asset;
            inspectorScroll = Vector2.zero;
            DestroyCachedEditor();
            Selection.activeObject = asset;
        }

        void DestroyCachedEditor() {
            if (selectedEditor != null) {
                DestroyImmediate(selectedEditor);
                selectedEditor = null;
            }
        }

        OGDefinitionDatabase LoadDatabase() {
            return AssetDatabase.LoadAssetAtPath<OGDefinitionDatabase>(DatabasePath);
        }

        void AddToDatabase<T>(List<T> list, T asset) where T : ScriptableObject {
            if (list == null || asset == null || list.Contains(asset)) {
                return;
            }

            list.Add(asset);
            var database = LoadDatabase();
            if (database != null) {
                EditorUtility.SetDirty(database);
            }
        }

        void SaveAll() {
            var database = LoadDatabase();
            if (database != null) {
                EditorUtility.SetDirty(database);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            OGDefinitionCatalog.ResetCache();
        }

        void MakeDuplicateId<T>(T asset) where T : ScriptableObject {
            if (asset == null) {
                return;
            }

            if (asset is OGItemDefinition) {
                var item = asset as OGItemDefinition;
                item.itemId = item.itemId + "_copy";
                item.displayName = item.displayName + " 副本";
            }
            else if (asset is OGQuestDefinition) {
                var quest = asset as OGQuestDefinition;
                quest.questId = quest.questId + "_copy";
                quest.displayName = quest.displayName + " 副本";
            }
            else if (asset is OGRecipeDefinition) {
                var recipe = asset as OGRecipeDefinition;
                recipe.recipeId = recipe.recipeId + "_copy";
                recipe.displayName = recipe.displayName + " 副本";
            }
            else if (asset is OGResourceNodeDefinition) {
                var node = asset as OGResourceNodeDefinition;
                node.resourceNodeId = node.resourceNodeId + "_copy";
                node.displayName = node.displayName + " 副本";
            }
            else if (asset is OGWeaponDefinition) {
                var weapon = asset as OGWeaponDefinition;
                weapon.weaponId = weapon.weaponId + "_copy";
                weapon.displayName = weapon.displayName + " 副本";
            }
            else if (asset is OGEnemyDefinition) {
                var enemy = asset as OGEnemyDefinition;
                enemy.enemyId = enemy.enemyId + "_copy";
                enemy.displayName = enemy.displayName + " 副本";
            }

            EditorUtility.SetDirty(asset);
        }

        void EnsureFolder(string path) {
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

        string SafeFileName(string value) {
            if (string.IsNullOrWhiteSpace(value)) {
                return "unnamed";
            }

            foreach (char invalid in Path.GetInvalidFileNameChars()) {
                value = value.Replace(invalid, '_');
            }

            return value.Trim();
        }

        void ConfigureItem(OGItemDefinition item, string id, string displayName) {
            item.itemId = id;
            item.displayName = displayName;
            item.category = "材料";
            item.maxStack = 20;
        }

        void ConfigureQuest(OGQuestDefinition quest, string id, string displayName) {
            quest.questId = id;
            quest.displayName = displayName;
            quest.category = "主线";
        }

        void ConfigureRecipe(OGRecipeDefinition recipe, string id, string displayName) {
            recipe.recipeId = id;
            recipe.displayName = displayName;
            recipe.stationType = "工作台";
            recipe.outputCount = 1;
        }

        void ConfigureResourceNode(OGResourceNodeDefinition node, string id, string displayName) {
            node.resourceNodeId = id;
            node.displayName = displayName;
            node.hitsRequired = 2;
            node.amountPerHarvest = 1;
            node.respawnSeconds = 20f;
        }

        void ConfigureWeapon(OGWeaponDefinition weapon, string id, string displayName) {
            weapon.weaponId = id;
            weapon.displayName = displayName;
            weapon.category = "近战";
            weapon.damage = 12f;
            weapon.durability = 100f;
            weapon.durabilityLoss = 1f;
            weapon.minHitVelocity = 0.15f;
            weapon.manualAttackRadius = 0.75f;
            weapon.manualAttackDistance = 1.6f;
            weapon.manualAttackAngle = 70f;
            weapon.manualAttackCooldown = 0.45f;
        }

        void ConfigureEnemy(OGEnemyDefinition enemy, string id, string displayName) {
            enemy.enemyId = id;
            enemy.displayName = displayName;
            enemy.category = "野外";
            enemy.maxHealth = 40f;
            enemy.moveSpeed = 1.4f;
            enemy.aggroRange = 10f;
            enemy.attackRange = 1.5f;
            enemy.attackDamage = 8f;
            enemy.attackCooldown = 1.5f;
            enemy.tutorialAttackDamage = 1f;
        }

        string LabelItem(OGItemDefinition item) {
            return item.itemId + "  " + item.displayName;
        }

        string LabelQuest(OGQuestDefinition quest) {
            return quest.questId + "  " + quest.displayName;
        }

        string LabelRecipe(OGRecipeDefinition recipe) {
            return recipe.recipeId + "  " + recipe.displayName;
        }

        string LabelResourceNode(OGResourceNodeDefinition node) {
            return node.resourceNodeId + "  " + node.displayName;
        }

        string LabelWeapon(OGWeaponDefinition weapon) {
            return weapon.weaponId + "  " + weapon.displayName + "  伤害:" + weapon.damage;
        }

        string LabelEnemy(OGEnemyDefinition enemy) {
            return enemy.enemyId + "  " + enemy.displayName + "  生命:" + enemy.maxHealth + "  攻击:" + enemy.attackDamage;
        }
    }
}
