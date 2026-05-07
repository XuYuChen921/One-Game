using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OneGamePrototype.EditorTools {

    public static class OGUIPrototypeGenerator {
        const string RootPath = "Assets/Gameplay/OneGamePrototype";
        const string UIArtPath = RootPath + "/UIArt";
        const string UIPrefabsPath = RootPath + "/UI/Prefabs";
        const string UIScenesPath = RootPath + "/UI/Scenes";
        const string DataPath = RootPath + "/Data";
        const string PreviewScenePath = UIScenesPath + "/OG_UIArtPreview.unity";
        const string ReportPath = DataPath + "/OG_UIPrototypeReport.md";

        static readonly Color Gold = new Color32(235, 218, 152, 255);
        static readonly Color White = new Color32(244, 241, 225, 255);
        static readonly Color Muted = new Color32(151, 154, 145, 255);
        static readonly Color Dark = new Color32(18, 21, 22, 255);
        static readonly Color Clear = new Color(0f, 0f, 0f, 0f);

        [MenuItem("OneGame/UI Art/Generate UI Preview and P0 Prefabs")]
        public static void GeneratePreviewAndPrefabsMenu() {
            GeneratePreviewAndPrefabs();
        }

        [MenuItem("OneGame/UI Art/Generate P0 UI Prefabs")]
        public static void GenerateP0PrefabsMenu() {
            EnsureFolders();
            OGTMPFontAssetUtility.GetOrCreateFontAsset();
            GenerateP0Prefabs();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("OneGame P0 UI prefabs generated.");
        }

        [MenuItem("OneGame/UI Art/Generate UI Art Preview Scene")]
        public static void GeneratePreviewSceneMenu() {
            EnsureFolders();
            OGTMPFontAssetUtility.GetOrCreateFontAsset();
            GeneratePreviewScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("OneGame UI art preview scene generated.");
        }

        public static void GeneratePreviewAndPrefabs() {
            EnsureFolders();
            OGTMPFontAssetUtility.GetOrCreateFontAsset();
            OGUIArtImporter.ReimportUIArtSprites();
            GenerateP0Prefabs();
            GeneratePreviewScene();
            GenerateReport();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("OneGame UI preview scene and P0 prefabs generated.");
        }

        public static void GeneratePreviewAndPrefabsBatch() {
            GeneratePreviewAndPrefabs();
        }

        public static void ValidateUIPrototypeBatch() {
            var result = ValidateUIPrototype();
            if (result.ErrorCount > 0) {
                throw new Exception("OneGame UI prototype validation failed with " + result.ErrorCount + " errors. See " + ReportPath);
            }
        }

        [MenuItem("OneGame/UI Art/Validate UI Preview and P0 Prefabs")]
        public static void ValidateUIPrototypeMenu() {
            ValidateUIPrototype();
        }

        static void EnsureFolders() {
            EnsureFolder(RootPath, "UI");
            EnsureFolder(RootPath + "/UI", "Prefabs");
            EnsureFolder(RootPath + "/UI", "Scenes");
            EnsureFolder(RootPath, "Data");
        }

        static void EnsureFolder(string parent, string child) {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path)) {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        static void GenerateP0Prefabs() {
            SavePrefab(CreateWorldPanelBase(), UIPrefabsPath + "/OG_UI_WorldPanelBase.prefab");
            SavePrefab(CreateButtonPrefab("OG_UI_Button", "确认", SpriteAt("Generated/Core/ui_button_primary.png")), UIPrefabsPath + "/OG_UI_Button.prefab");
            SavePrefab(CreateIconButtonPrefab(), UIPrefabsPath + "/OG_UI_IconButton.prefab");
            SavePrefab(CreateTabButtonPrefab(), UIPrefabsPath + "/OG_UI_TabButton.prefab");
            SavePrefab(CreateItemSlotPrefab(), UIPrefabsPath + "/OG_UI_ItemSlot.prefab");
            SavePrefab(CreateStatusBarPrefab(), UIPrefabsPath + "/OG_UI_StatusBar.prefab");
            SavePrefab(CreateQuestCardPrefab(), UIPrefabsPath + "/OG_UI_QuestCard.prefab");
            SavePrefab(CreateConfirmDialogPrefab(), UIPrefabsPath + "/OG_UI_ConfirmDialog.prefab");
        }

        static GameObject CreateWorldPanelBase() {
            var root = CreateCanvasRoot("OG_UI_WorldPanelBase", new Vector2(900f, 600f));
            var panel = CreateImage("Panel", root.transform, SpriteAt("Generated/Core/ui_panel_dark_large.png"), new Vector2(900f, 600f));
            AddLabel(panel.transform, "世界面板基础件", 32, new Vector2(0f, 230f), Gold);
            AddLabel(panel.transform, "世界空间界面基础面板", 22, new Vector2(0f, 185f), Muted);
            return root;
        }

        static GameObject CreateButtonPrefab(string name, string label, Sprite sprite) {
            var root = CreateUIRoot(name, new Vector2(320f, 96f));
            var image = root.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            var button = root.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.95f, 0.72f, 1f);
            colors.pressedColor = new Color(0.82f, 0.78f, 0.58f, 1f);
            colors.disabledColor = new Color(0.34f, 0.34f, 0.34f, 0.65f);
            button.colors = colors;
            AddLabel(root.transform, label, 28, Vector2.zero, White);
            return root;
        }

        static GameObject CreateIconButtonPrefab() {
            var root = CreateButtonPrefab("OG_UI_IconButton", "", SpriteAt("Generated/Core/ui_button_secondary.png"));
            var icon = CreateImage("Icon", root.transform, SpriteAt("Generated/Icons/ui_icon_book.png"), new Vector2(54f, 54f));
            icon.rectTransform.anchoredPosition = new Vector2(-84f, 0f);
            AddLabel(root.transform, "打开", 24, new Vector2(36f, 0f), White);
            return root;
        }

        static GameObject CreateTabButtonPrefab() {
            var root = CreateButtonPrefab("OG_UI_TabButton", "", SpriteAt("Generated/Core/ui_tab_active.png"));
            SetSize(root, new Vector2(220f, 96f));
            var icon = CreateImage("Icon", root.transform, SpriteAt("Generated/Icons/ui_icon_quest.png"), new Vector2(42f, 42f));
            icon.rectTransform.anchoredPosition = new Vector2(-58f, 0f);
            AddLabel(root.transform, "任务", 22, new Vector2(34f, 0f), Dark);
            return root;
        }

        static GameObject CreateItemSlotPrefab() {
            var root = CreateUIRoot("OG_UI_ItemSlot", new Vector2(128f, 128f));
            var bg = root.AddComponent<Image>();
            bg.sprite = SpriteAt("Generated/Core/ui_inventory_slot_empty.png");
            bg.color = Color.white;
            var itemIcon = CreateImage("ItemIcon", root.transform, SpriteAt("Generated/Icons/ui_icon_ore.png"), new Vector2(72f, 72f));
            itemIcon.rectTransform.anchoredPosition = new Vector2(0f, 6f);
            var badge = CreateImage("StateBadge", root.transform, SpriteAt("Generated/P0Icons/ui_p0_dungeon_first_clear_badge.png"), new Vector2(34f, 34f));
            badge.rectTransform.anchorMin = new Vector2(1f, 0f);
            badge.rectTransform.anchorMax = new Vector2(1f, 0f);
            badge.rectTransform.anchoredPosition = new Vector2(-20f, 22f);
            return root;
        }

        static GameObject CreateStatusBarPrefab() {
            var root = CreateUIRoot("OG_UI_StatusBar", new Vector2(512f, 72f));
            var bg = root.AddComponent<Image>();
            bg.sprite = SpriteAt("Generated/Core/ui_bar_health.png");
            bg.color = Color.white;
            var fill = CreateImage("FillOverlay", root.transform, null, new Vector2(330f, 20f));
            fill.color = new Color32(210, 68, 68, 180);
            fill.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            fill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            fill.rectTransform.anchoredPosition = new Vector2(185f, 0f);
            AddLabel(root.transform, "生命 72 / 100", 22, new Vector2(0f, 0f), White);
            return root;
        }

        static GameObject CreateQuestCardPrefab() {
            var root = CreateUIRoot("OG_UI_QuestCard", new Vector2(640f, 180f));
            var bg = root.AddComponent<Image>();
            bg.sprite = SpriteAt("Generated/P0/ui_p0_task_card_active.png");
            bg.color = Color.white;
            var icon = CreateImage("QuestIcon", root.transform, SpriteAt("Generated/Icons/ui_icon_commission.png"), new Vector2(72f, 72f));
            icon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(82f, 22f);
            AddLabel(root.transform, "收集晨风草药", 26, new Vector2(70f, 38f), White);
            AddLabel(root.transform, "目标 0 / 6    奖励 35 金币", 20, new Vector2(82f, -14f), Muted);
            return root;
        }

        static GameObject CreateConfirmDialogPrefab() {
            var root = CreateUIRoot("OG_UI_ConfirmDialog", new Vector2(640f, 420f));
            var bg = root.AddComponent<Image>();
            bg.sprite = SpriteAt("Generated/Core/ui_panel_modal.png");
            bg.color = Color.white;
            AddLabel(root.transform, "确认操作", 32, new Vector2(0f, 130f), Gold);
            AddLabel(root.transform, "该操作会消耗材料或金币。", 22, new Vector2(0f, 58f), White);
            var ok = CreateButtonPrefab("ConfirmButton", "确认", SpriteAt("Generated/Core/ui_button_primary.png"));
            ok.transform.SetParent(root.transform, false);
            SetSize(ok, new Vector2(220f, 76f));
            ok.GetComponent<RectTransform>().anchoredPosition = new Vector2(-130f, -132f);
            var cancel = CreateButtonPrefab("CancelButton", "取消", SpriteAt("Generated/Core/ui_button_secondary.png"));
            cancel.transform.SetParent(root.transform, false);
            SetSize(cancel, new Vector2(220f, 76f));
            cancel.GetComponent<RectTransform>().anchoredPosition = new Vector2(130f, -132f);
            return root;
        }

        static void SavePrefab(GameObject go, string path) {
            PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
        }

        static void GeneratePreviewScene() {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var scene = SceneManager.GetActiveScene();

            var cameraGo = new GameObject("OG_UIArtPreview_Camera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.transform.position = new Vector3(0f, 1.65f, -8f);
            camera.transform.rotation = Quaternion.identity;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(18, 20, 22, 255);
            camera.fieldOfView = 58f;

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightGo.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

            CreatePreviewWall("核心组件", CollectSprites("Generated/Core"), new Vector3(-7.5f, 2.0f, 3f), 6, 150f, 110f);
            CreatePreviewWall("基础图标", CollectSprites("Generated/Icons"), new Vector3(-2.5f, 2.0f, 3f), 8, 110f, 105f);
            CreatePreviewWall("首批业务界面", CollectSprites("Generated/P0"), new Vector3(3f, 2.0f, 3f), 5, 190f, 122f);
            CreatePreviewWall("首批功能图标", CollectSprites("Generated/P0Icons"), new Vector3(8.5f, 2.0f, 3f), 8, 110f, 105f);
            CreatePreviewWall("完整效果图", CollectSprites("Generated/Mockups", "Generated/P0Mockups"), new Vector3(0f, -2.2f, 3.2f), 6, 220f, 170f);
            CreatePrefabShowcase(new Vector3(0f, 4.7f, 3f));

            EditorSceneManager.SaveScene(scene, PreviewScenePath);
        }

        static void CreatePreviewWall(string title, List<Sprite> sprites, Vector3 position, int columns, float cellWidth, float cellHeight) {
            var canvas = CreateWorldCanvas("OG_UIArtPreview_" + SafeName(title), new Vector2(columns * cellWidth + 80f, 1500f), position);
            AddLabel(canvas.transform, title, 40, new Vector2(0f, 690f), Gold);
            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(canvas.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0.5f, 1f);
            contentRect.anchorMax = new Vector2(0.5f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.sizeDelta = new Vector2(columns * cellWidth, 1320f);
            contentRect.anchoredPosition = new Vector2(0f, -110f);

            for (int i = 0; i < sprites.Count; i++) {
                int col = i % columns;
                int row = i / columns;
                float x = (col - (columns - 1) * 0.5f) * cellWidth;
                float y = -row * cellHeight;
                var tile = CreateImage("Tile_" + SafeName(sprites[i].name), content.transform, SpriteAt("Generated/Core/ui_panel_modal.png"), new Vector2(cellWidth - 12f, cellHeight - 10f));
                tile.rectTransform.anchorMin = new Vector2(0.5f, 1f);
                tile.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                tile.rectTransform.pivot = new Vector2(0.5f, 1f);
                tile.rectTransform.anchoredPosition = new Vector2(x, y);
                tile.color = new Color(1f, 1f, 1f, 0.72f);

                var img = CreateImage("Sprite", tile.transform, sprites[i], new Vector2(cellWidth - 48f, cellHeight - 48f));
                img.preserveAspect = true;
                img.rectTransform.anchoredPosition = new Vector2(0f, -6f);
                AddLabel(tile.transform, SpriteDisplayName(sprites[i].name), 13, new Vector2(0f, -cellHeight * 0.38f), White);
            }
        }

        static void CreatePrefabShowcase(Vector3 position) {
            var canvas = CreateWorldCanvas("OG_UIArtPreview_P0PrefabShowcase", new Vector2(2200f, 520f), position);
            AddLabel(canvas.transform, "首批界面组件", 38, new Vector2(0f, 205f), Gold);
            string[] prefabNames = {
                "OG_UI_Button",
                "OG_UI_IconButton",
                "OG_UI_TabButton",
                "OG_UI_ItemSlot",
                "OG_UI_StatusBar",
                "OG_UI_QuestCard",
                "OG_UI_ConfirmDialog"
            };

            for (int i = 0; i < prefabNames.Length; i++) {
                string path = UIPrefabsPath + "/" + prefabNames[i] + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) {
                    continue;
                }

                var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
                instance.name = "Preview_" + prefabNames[i];
                instance.transform.SetParent(canvas.transform, false);
                var rect = instance.GetComponent<RectTransform>();
                if (rect != null) {
                    rect.anchoredPosition = new Vector2(-920f + i * 305f, -30f);
                    rect.localScale = Vector3.one * (prefabNames[i].Contains("Confirm") ? 0.45f : 0.75f);
                }
            }
        }

        static GameObject CreateCanvasRoot(string name, Vector2 size) {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 10f;
            SetSize(root, size);
            return root;
        }

        static GameObject CreateWorldCanvas(string name, Vector2 size, Vector3 position) {
            var root = CreateCanvasRoot(name, size);
            root.transform.position = position;
            root.transform.localScale = Vector3.one * 0.0025f;
            return root;
        }

        static GameObject CreateUIRoot(string name, Vector2 size) {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            SetSize(go, size);
            return go;
        }

        static Image CreateImage(string name, Transform parent, Sprite sprite, Vector2 size) {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            SetSize(go, size);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = sprite == null ? Clear : Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        static TextMeshProUGUI AddLabel(Transform parent, string text, int fontSize, Vector2 position, Color color) {
            var go = new GameObject("Label_" + SafeName(text), typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(520f, Mathf.Max(46f, fontSize * 1.7f));
            rect.anchoredPosition = position;
            var label = go.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.font = OGTMPFontAssetUtility.GetOrCreateFontAsset();
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        static void SetSize(GameObject go, Vector2 size) {
            var rect = go.GetComponent<RectTransform>();
            if (rect != null) {
                rect.sizeDelta = size;
            }
        }

        static Sprite SpriteAt(string relativePath) {
            string path = UIArtPath + "/" + relativePath;
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static List<Sprite> CollectSprites(params string[] relativeFolders) {
            var sprites = new List<Sprite>();
            foreach (string folder in relativeFolders) {
                string fullFolder = UIArtPath + "/" + folder;
                string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { fullFolder });
                Array.Sort(guids, StringComparer.Ordinal);
                foreach (string guid in guids) {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (sprite != null) {
                        sprites.Add(sprite);
                    }
                }
            }

            return sprites;
        }

        static string SafeName(string value) {
            var builder = new StringBuilder(value.Length);
            foreach (char c in value) {
                if (char.IsLetterOrDigit(c)) {
                    builder.Append(c);
                }
                else {
                    builder.Append('_');
                }
            }

            return builder.ToString();
        }

        static string SpriteDisplayName(string value) {
            if (value.StartsWith("ui_p0_", StringComparison.Ordinal)) {
                value = value.Substring(6);
            }
            else if (value.StartsWith("ui_", StringComparison.Ordinal)) {
                value = value.Substring(3);
            }

            string[] rawTokens = value.Split('_');
            var builder = new StringBuilder();
            foreach (string rawToken in rawTokens) {
                string token = rawToken.Trim().ToLowerInvariant();
                string translated = TranslateSpriteToken(token);
                if (!string.IsNullOrEmpty(translated) && builder.ToString().IndexOf(translated, StringComparison.Ordinal) < 0) {
                    builder.Append(translated);
                }
            }

            return builder.Length > 0 ? builder.ToString() : "界面资源";
        }

        static string TranslateSpriteToken(string token) {
            switch (token) {
                case "p0": return "首批";
                case "mockup": return "效果图";
                case "panel": return "面板";
                case "book": return "书本";
                case "page": return "书页";
                case "dark": return "深色";
                case "large": return "大型";
                case "modal": return "弹窗";
                case "tooltip": return "提示";
                case "button": return "按钮";
                case "primary": return "主";
                case "secondary": return "次";
                case "danger": return "危险";
                case "disabled": return "禁用";
                case "tab": return "标签";
                case "active": return "激活";
                case "inactive": return "未激活";
                case "inventory": return "背包";
                case "slot": return "格";
                case "empty": return "空";
                case "hover": return "悬停";
                case "locked": return "锁定";
                case "quest": return "任务";
                case "rarity": return "品质";
                case "common": return "普通";
                case "uncommon": return "优秀";
                case "rare": return "稀有";
                case "epic": return "史诗";
                case "bar": return "状态条";
                case "health": return "生命";
                case "stamina": return "体力";
                case "hunger": return "饥饿";
                case "thirst": return "口渴";
                case "mind": return "精神";
                case "icon": return "";
                case "coin": return "金币";
                case "wood": return "木材";
                case "stone": return "石头";
                case "ore": return "矿石";
                case "herb": return "草药";
                case "food": return "食物";
                case "potion": return "药剂";
                case "sword": return "剑";
                case "shield": return "盾";
                case "staff": return "法杖";
                case "bow": return "弓";
                case "gun": return "枪械";
                case "hammer": return "锤";
                case "pickaxe": return "镐";
                case "commission": return "委托";
                case "trade": return "交易";
                case "guild": return "工会";
                case "home": return "家园";
                case "portal": return "传送";
                case "dungeon": return "副本";
                case "settings": return "设置";
                case "voice": return "语音";
                case "warning": return "警告";
                case "lock": return "锁";
                case "check": return "确认";
                case "close": return "关闭";
                case "pet": return "宠物";
                case "farm": return "农田";
                case "fishing": return "钓鱼";
                case "map": return "地图";
                case "clue": return "线索";
                case "event": return "事件";
                case "warehouse": return "仓库";
                case "status": return "状态";
                case "warnings": return "警告";
                case "npc": return "角色";
                case "dialogue": return "对话";
                case "item": return "物品";
                case "detail": return "详情";
                case "task": return "任务";
                case "shop": return "商店";
                case "crafting": return "制作";
                case "forge": return "锻造";
                case "taming": return "驯服";
                case "entry": return "入场";
                case "death": return "死亡";
                case "fail": return "失败";
                case "building": return "建造";
                case "water": return "水";
                case "berry": return "浆果";
                case "meat": return "肉";
                case "bread": return "面包";
                case "plank": return "木板";
                case "leather": return "皮革";
                case "cloth": return "布料";
                case "ingot": return "锭";
                case "powder": return "火药";
                case "arrow": return "箭矢";
                case "bullet": return "子弹";
                case "axe": return "斧";
                case "rod": return "鱼竿";
                case "hoe": return "锄头";
                case "sickle": return "镰刀";
                case "alchemy": return "炼药";
                case "furnace": return "炉";
                case "repair": return "修理";
                case "contract": return "契约";
                case "cage": return "笼具";
                case "fireball": return "火球";
                case "heal": return "治疗";
                case "barrier": return "护盾";
                case "light": return "照明";
                case "trap": return "陷阱";
                case "throwable": return "投掷";
                case "durability": return "耐久";
                case "ammo": return "弹药";
                case "poison": return "中毒";
                case "bleed": return "流血";
                case "low": return "低";
                case "injured": return "重伤";
                case "safe": return "安全";
                case "zone": return "区域";
                case "night": return "夜晚";
                case "main": return "主线";
                case "side": return "支线";
                case "daily": return "日常";
                case "team": return "队伍";
                case "quality": return "品质";
                case "success": return "成功";
                case "rate": return "率";
                case "material": return "材料";
                case "recipe": return "配方";
                case "sort": return "排序";
                case "filter": return "筛选";
                case "search": return "搜索";
                case "save": return "保存";
                case "first": return "首通";
                case "clear": return "通关";
                case "badge": return "标记";
                case "loyalty": return "忠诚";
                case "feed": return "喂养";
                default: return "";
            }
        }

        static ValidationResult ValidateUIPrototype() {
            Directory.CreateDirectory(DataPath);
            var result = new ValidationResult();
            var report = new StringBuilder();
            report.AppendLine("# OneGame UI Prototype Validation Report");
            report.AppendLine();
            report.AppendLine("Generated at: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            report.AppendLine();

            string[] prefabNames = {
                "OG_UI_WorldPanelBase",
                "OG_UI_Button",
                "OG_UI_IconButton",
                "OG_UI_TabButton",
                "OG_UI_ItemSlot",
                "OG_UI_StatusBar",
                "OG_UI_QuestCard",
                "OG_UI_ConfirmDialog"
            };

            report.AppendLine("## Prefabs");
            report.AppendLine();
            var fontAsset = OGTMPFontAssetUtility.GetOrCreateFontAsset();
            foreach (string prefabName in prefabNames) {
                string path = UIPrefabsPath + "/" + prefabName + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) {
                    AddError(result, report, "Missing prefab `" + path + "`.");
                    continue;
                }

                int imageCount = prefab.GetComponentsInChildren<Image>(true).Length;
                int legacyTextCount = prefab.GetComponentsInChildren<Text>(true).Length;
                var tmpTexts = prefab.GetComponentsInChildren<TMP_Text>(true);
                if (imageCount <= 0) {
                    AddError(result, report, "Prefab `" + prefabName + "` has no Image components.");
                }

                if (legacyTextCount > 0) {
                    AddError(result, report, "Prefab `" + prefabName + "` still has legacy Unity UI Text components: " + legacyTextCount + ".");
                }

                foreach (var tmpText in tmpTexts) {
                    if (tmpText.font != fontAsset) {
                        AddError(result, report, "Prefab `" + prefabName + "` TMP text `" + tmpText.name + "` does not use OneGame Chinese TMP font asset.");
                    }
                }

                report.AppendLine("- OK: `" + prefabName + "` image components: " + imageCount);
                report.AppendLine("- OK: `" + prefabName + "` TMP text components: " + tmpTexts.Length);
            }

            report.AppendLine();
            report.AppendLine("## Preview Scene");
            report.AppendLine();
            if (!File.Exists(PreviewScenePath)) {
                AddError(result, report, "Missing preview scene `" + PreviewScenePath + "`.");
            }
            else {
                var scene = EditorSceneManager.OpenScene(PreviewScenePath, OpenSceneMode.Single);
                int canvasCount = 0;
                int imageCount = 0;
                int legacyTextCount = 0;
                int tmpTextCount = 0;
                foreach (var go in scene.GetRootGameObjects()) {
                    canvasCount += go.GetComponentsInChildren<Canvas>(true).Length;
                    imageCount += go.GetComponentsInChildren<Image>(true).Length;
                    legacyTextCount += go.GetComponentsInChildren<Text>(true).Length;
                    var tmpTexts = go.GetComponentsInChildren<TMP_Text>(true);
                    tmpTextCount += tmpTexts.Length;
                    foreach (var tmpText in tmpTexts) {
                        if (tmpText.font != fontAsset) {
                            AddError(result, report, "Preview scene TMP text `" + tmpText.name + "` does not use OneGame Chinese TMP font asset.");
                        }
                    }
                }

                if (canvasCount < 5) {
                    AddError(result, report, "Preview scene canvas count too low. Expected at least 5, got " + canvasCount + ".");
                }

                if (imageCount < 180) {
                    AddError(result, report, "Preview scene image count too low. Expected at least 180, got " + imageCount + ".");
                }

                if (legacyTextCount > 0) {
                    AddError(result, report, "Preview scene still has legacy Unity UI Text components: " + legacyTextCount + ".");
                }

                if (tmpTextCount < 180) {
                    AddError(result, report, "Preview scene TMP text count too low. Expected at least 180, got " + tmpTextCount + ".");
                }

                report.AppendLine("- Canvases: " + canvasCount);
                report.AppendLine("- Images: " + imageCount);
                report.AppendLine("- TMP Texts: " + tmpTextCount);
                report.AppendLine("- Legacy UI Texts: " + legacyTextCount);
            }

            report.AppendLine();
            report.AppendLine("## Summary");
            report.AppendLine();
            report.AppendLine("- Errors: " + result.ErrorCount);
            report.AppendLine("- Warnings: " + result.WarningCount);

            File.WriteAllText(ReportPath, report.ToString());
            AssetDatabase.Refresh();

            if (result.ErrorCount > 0) {
                Debug.LogError("OneGame UI prototype validation failed. Errors: " + result.ErrorCount);
            }
            else {
                Debug.Log("OneGame UI prototype validation passed. Warnings: " + result.WarningCount);
            }

            return result;
        }

        static void GenerateReport() {
            ValidateUIPrototype();
        }

        static void AddError(ValidationResult result, StringBuilder report, string message) {
            result.ErrorCount++;
            report.AppendLine("- ERROR: " + message);
        }

        class ValidationResult {
            public int ErrorCount;
            public int WarningCount;
        }
    }
}
