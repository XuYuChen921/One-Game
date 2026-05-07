using BNG;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OneGamePrototype {

    [DisallowMultipleComponent]
    public class OGPrototypeHUD : MonoBehaviour {
        public float followDistance = 1.95f;
        public Vector3 localOffset = new Vector3(0f, -0.18f, 0f);
        public float worldScale = 0.00125f;
        public float messageSeconds = 4f;
        public float dialogueSeconds = 8f;

        Canvas canvas;
        RectTransform canvasRect;
        TextMeshProUGUI statusText;
        TextMeshProUGUI commandText;
        TextMeshProUGUI messageText;
        TextMeshProUGUI dialogueTitleText;
        TextMeshProUGUI dialogueBodyText;
        TextMeshProUGUI interactionTitleText;
        TextMeshProUGUI interactionBodyText;
        TextMeshProUGUI backpackText;
        TextMeshProUGUI questText;
        TextMeshProUGUI teleportTitleText;
        TextMeshProUGUI teleportBodyText;
        TextMeshProUGUI combatText;
        TextMeshProUGUI deathText;
        CanvasGroup messageGroup;
        CanvasGroup dialogueGroup;
        CanvasGroup interactionGroup;
        CanvasGroup backpackGroup;
        CanvasGroup questGroup;
        CanvasGroup teleportGroup;
        CanvasGroup combatGroup;
        CanvasGroup deathGroup;
        OGInteractable focusedInteractable;
        OGScenePortal pendingPortal;
        float messageUntil = -999f;
        float dialogueUntil = -999f;
        float teleportOpenedAt = -999f;
        bool backpackVisible;
        bool questVisible = true;
        bool deathVisible;
        bool deathNoticeChecked;

        void Awake() {
            EnsureCanvas();
        }

        void Start() {
            EnsureCanvas();
        }

        void Update() {
            EnsureCanvas();
            UpdateToggles();
            UpdateTeleportConfirmationInput();
            UpdateDeathInput();
        }

        void LateUpdate() {
            EnsureCanvas();
            FollowCamera();
            TryShowQueuedDeathNotice();
            UpdateStatus();
            UpdateInteractionPanel();
            UpdateBackpackPanel();
            UpdateQuestPanel();
            UpdateCombatPanel();
            UpdateVisibility();
        }

        public void ShowMessage(string message) {
            EnsureCanvas();
            messageText.text = message;
            messageUntil = Time.time + messageSeconds;
            SetVisible(messageGroup, true);
        }

        public void ShowDialogue(string speaker, string line) {
            EnsureCanvas();
            dialogueTitleText.text = speaker;
            dialogueBodyText.text = line;
            dialogueUntil = Time.time + dialogueSeconds;
            SetVisible(dialogueGroup, true);
        }

        public void SetInteractionFocus(OGInteractable interactable, bool focused) {
            EnsureCanvas();
            if (focused) {
                focusedInteractable = interactable;
                return;
            }

            if (focusedInteractable == interactable) {
                focusedInteractable = null;
            }
        }

        public void ShowTeleportConfirmation(OGScenePortal portal) {
            EnsureCanvas();
            if (portal == null) {
                return;
            }

            pendingPortal = portal;
            teleportOpenedAt = Time.time;
            teleportTitleText.text = "传送确认";
            teleportBodyText.text = "目标：" + SceneDisplayName(portal.targetSceneName)
                + "\n落点：" + SpawnDisplayName(portal.targetSpawnId)
                + "\n再次按 E / 扳机确认，按 Q / Esc 取消。";
            SetVisible(teleportGroup, true);
        }

        public bool IsTeleportConfirmationOpenFor(OGScenePortal portal) {
            return pendingPortal != null && pendingPortal == portal && teleportGroup != null && teleportGroup.alpha > 0.5f;
        }

        public void ShowDeathPanel(string message) {
            EnsureCanvas();
            deathVisible = true;
            deathText.text = message + "\n\n你将从家园灵魂锚点重新开始。按 E / 扳机关闭。";
            SetVisible(deathGroup, true);
        }

        void EnsureCanvas() {
            if (canvas != null) {
                return;
            }

            var canvasGo = new GameObject("OG_PrototypeHUD_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 60;

            canvasRect = canvasGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1180f, 720f);
            canvasRect.localScale = Vector3.one * worldScale;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 14f;
            scaler.referencePixelsPerUnit = 100f;

            var root = CreatePanel(canvasRect, "HUDRoot", new Vector2(1180f, 720f), Vector2.zero, new Color(0f, 0f, 0f, 0f));

            var statusPanel = CreatePanel(root, "StatusPanel", new Vector2(1060f, 64f), new Vector2(0f, 305f), new Color(0.03f, 0.04f, 0.05f, 0.78f));
            statusText = CreateText(statusPanel, "StatusText", "", 25, TextAlignmentOptions.Center, new Color(0.92f, 0.97f, 1f, 1f));

            var commandPanel = CreatePanel(root, "CommandPanel", new Vector2(1060f, 42f), new Vector2(0f, 252f), new Color(0.02f, 0.025f, 0.03f, 0.56f));
            commandText = CreateText(commandPanel, "CommandText", "B/I 背包    J 任务    E/扳机 交互    F 攻击    Q/Esc 取消", 20, TextAlignmentOptions.Center, new Color(0.72f, 0.84f, 0.92f, 1f));

            var messagePanel = CreatePanel(root, "MessagePanel", new Vector2(860f, 86f), new Vector2(0f, 170f), new Color(0.05f, 0.06f, 0.07f, 0.82f));
            messageGroup = messagePanel.gameObject.AddComponent<CanvasGroup>();
            messageText = CreateText(messagePanel, "MessageText", "", 28, TextAlignmentOptions.Center, Color.white);
            SetVisible(messageGroup, false);

            var interactionPanel = CreatePanel(root, "InteractionPanel", new Vector2(420f, 120f), new Vector2(-340f, 58f), new Color(0.06f, 0.07f, 0.08f, 0.84f));
            interactionGroup = interactionPanel.gameObject.AddComponent<CanvasGroup>();
            interactionTitleText = CreateText(interactionPanel, "InteractionTitle", "", 24, TextAlignmentOptions.Left, new Color(1f, 0.9f, 0.58f, 1f));
            interactionTitleText.rectTransform.anchoredPosition = new Vector2(0f, 28f);
            interactionTitleText.rectTransform.sizeDelta = new Vector2(360f, 34f);
            interactionBodyText = CreateText(interactionPanel, "InteractionBody", "", 20, TextAlignmentOptions.Left, Color.white);
            interactionBodyText.rectTransform.anchoredPosition = new Vector2(0f, -24f);
            interactionBodyText.rectTransform.sizeDelta = new Vector2(360f, 58f);
            SetVisible(interactionGroup, false);

            var combatPanel = CreatePanel(root, "CombatPanel", new Vector2(380f, 118f), new Vector2(360f, 60f), new Color(0.07f, 0.04f, 0.04f, 0.78f));
            combatGroup = combatPanel.gameObject.AddComponent<CanvasGroup>();
            combatText = CreateText(combatPanel, "CombatText", "", 20, TextAlignmentOptions.Left, new Color(1f, 0.86f, 0.78f, 1f));
            combatText.rectTransform.sizeDelta = new Vector2(320f, 88f);
            SetVisible(combatGroup, true);

            var backpackPanel = CreatePanel(root, "BackpackPanel", new Vector2(520f, 360f), new Vector2(-300f, -142f), new Color(0.035f, 0.045f, 0.055f, 0.88f));
            backpackGroup = backpackPanel.gameObject.AddComponent<CanvasGroup>();
            backpackText = CreateText(backpackPanel, "BackpackText", "", 20, TextAlignmentOptions.TopLeft, Color.white);
            backpackText.rectTransform.sizeDelta = new Vector2(460f, 310f);
            SetVisible(backpackGroup, false);

            var questPanel = CreatePanel(root, "QuestPanel", new Vector2(520f, 360f), new Vector2(300f, -142f), new Color(0.045f, 0.04f, 0.03f, 0.86f));
            questGroup = questPanel.gameObject.AddComponent<CanvasGroup>();
            questText = CreateText(questPanel, "QuestText", "", 20, TextAlignmentOptions.TopLeft, new Color(1f, 0.94f, 0.78f, 1f));
            questText.rectTransform.sizeDelta = new Vector2(460f, 310f);
            SetVisible(questGroup, questVisible);

            var dialoguePanel = CreatePanel(root, "DialoguePanel", new Vector2(900f, 160f), new Vector2(0f, -260f), new Color(0.05f, 0.04f, 0.03f, 0.9f));
            dialogueGroup = dialoguePanel.gameObject.AddComponent<CanvasGroup>();
            dialogueTitleText = CreateText(dialoguePanel, "DialogueTitle", "", 26, TextAlignmentOptions.Left, new Color(1f, 0.88f, 0.55f, 1f));
            dialogueTitleText.rectTransform.anchoredPosition = new Vector2(0f, 42f);
            dialogueTitleText.rectTransform.sizeDelta = new Vector2(820f, 36f);
            dialogueBodyText = CreateText(dialoguePanel, "DialogueBody", "", 26, TextAlignmentOptions.Left, Color.white);
            dialogueBodyText.rectTransform.anchoredPosition = new Vector2(0f, -30f);
            dialogueBodyText.rectTransform.sizeDelta = new Vector2(820f, 86f);
            SetVisible(dialogueGroup, false);

            var teleportPanel = CreatePanel(root, "TeleportConfirmPanel", new Vector2(560f, 230f), Vector2.zero, new Color(0.02f, 0.05f, 0.08f, 0.94f));
            teleportGroup = teleportPanel.gameObject.AddComponent<CanvasGroup>();
            teleportTitleText = CreateText(teleportPanel, "TeleportTitle", "", 30, TextAlignmentOptions.Center, new Color(0.58f, 0.88f, 1f, 1f));
            teleportTitleText.rectTransform.anchoredPosition = new Vector2(0f, 72f);
            teleportTitleText.rectTransform.sizeDelta = new Vector2(500f, 42f);
            teleportBodyText = CreateText(teleportPanel, "TeleportBody", "", 23, TextAlignmentOptions.Center, Color.white);
            teleportBodyText.rectTransform.anchoredPosition = new Vector2(0f, -22f);
            teleportBodyText.rectTransform.sizeDelta = new Vector2(500f, 126f);
            SetVisible(teleportGroup, false);

            var deathPanel = CreatePanel(root, "DeathPanel", new Vector2(650f, 260f), new Vector2(0f, 20f), new Color(0.09f, 0.02f, 0.02f, 0.96f));
            deathGroup = deathPanel.gameObject.AddComponent<CanvasGroup>();
            deathText = CreateText(deathPanel, "DeathText", "", 26, TextAlignmentOptions.Center, new Color(1f, 0.82f, 0.78f, 1f));
            deathText.rectTransform.sizeDelta = new Vector2(560f, 190f);
            SetVisible(deathGroup, false);
            DisableGraphicRaycasts(canvasGo);
        }

        RectTransform CreatePanel(Transform parent, string name, Vector2 size, Vector2 anchoredPosition, Color color) {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        TextMeshProUGUI CreateText(Transform parent, string name, string text, int fontSize, TextAlignmentOptions alignment, Color color) {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(780f, 70f);
            rect.anchoredPosition = Vector2.zero;

            var label = go.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = color;
            label.raycastTarget = false;
            label.enableWordWrapping = true;
            label.overflowMode = TextOverflowModes.Ellipsis;
            if (OGTMPFontProvider.FontAsset != null) {
                label.font = OGTMPFontProvider.FontAsset;
            }

            return label;
        }

        void FollowCamera() {
            var camera = Camera.main;
            if (camera == null || canvasRect == null) {
                return;
            }

            Transform cameraTransform = camera.transform;
            canvasRect.position = cameraTransform.position + cameraTransform.forward * followDistance + cameraTransform.TransformVector(localOffset);
            canvasRect.rotation = Quaternion.LookRotation(canvasRect.position - cameraTransform.position, Vector3.up);
            canvasRect.localScale = Vector3.one * worldScale;
        }

        void UpdateToggles() {
            if (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.I)) {
                backpackVisible = !backpackVisible;
                SetVisible(backpackGroup, backpackVisible);
            }

            if (Input.GetKeyDown(KeyCode.J)) {
                questVisible = !questVisible;
                SetVisible(questGroup, questVisible);
            }
        }

        void UpdateStatus() {
            var state = OGGameState.Current;
            if (state == null || statusText == null) {
                return;
            }

            statusText.text = "生命 " + Mathf.RoundToInt(state.data.health)
                + "  体力 " + Mathf.RoundToInt(state.data.stamina)
                + "  饥饿 " + Mathf.RoundToInt(state.data.hunger)
                + "  口渴 " + Mathf.RoundToInt(state.data.thirst)
                + "  精神 " + Mathf.RoundToInt(state.data.spirit)
                + "  金币 " + state.data.gold;
        }

        void UpdateInteractionPanel() {
            if (focusedInteractable == null || !focusedInteractable.gameObject.activeInHierarchy) {
                SetVisible(interactionGroup, false);
                return;
            }

            interactionTitleText.text = focusedInteractable.displayName;
            interactionBodyText.text = focusedInteractable is OGResourceNode
                ? focusedInteractable.prompt
                : focusedInteractable.prompt + "\n按 E / 扳机";
            SetVisible(interactionGroup, true);
        }

        void UpdateBackpackPanel() {
            if (!backpackVisible || backpackText == null) {
                return;
            }

            var state = OGGameState.Current;
            if (state == null) {
                backpackText.text = "背包\n无数据";
                return;
            }

            int capacity = state.mainBackpackCapacity + state.closeBackpackCapacity;
            string body = "背包  " + state.data.inventory.Count + "/" + capacity + "\n\n";
            for (int i = 0; i < capacity; i++) {
                if (i < state.data.inventory.Count) {
                    var item = state.data.inventory[i];
                    body += (i + 1).ToString("00") + "  " + item.displayName + " x" + item.count + "\n";
                }
                else {
                    body += (i + 1).ToString("00") + "  --\n";
                }
            }

            backpackText.text = body;
        }

        void UpdateQuestPanel() {
            if (!questVisible || questText == null) {
                return;
            }

            var state = OGGameState.Current;
            string body = "任务 / 委托\n" + GoalFor(SceneManager.GetActiveScene().name) + "\n\n";
            if (state == null || state.data.quests.Count == 0) {
                questText.text = body + "暂无已接委托。\n靠近 NPC、委托板或目标点可记录任务。";
                return;
            }

            int shown = 0;
            foreach (var quest in state.data.quests) {
                if (quest == null || string.IsNullOrEmpty(quest.questId)) {
                    continue;
                }

                body += (quest.completed ? "[完成] " : "[进行] ") + OGTextCatalog.QuestName(quest.questId) + "\n";
                shown++;
                if (shown >= 8) {
                    break;
                }
            }

            questText.text = body;
        }

        void UpdateCombatPanel() {
            if (combatText == null) {
                return;
            }

            var heldWeapon = FindHeldWeapon();
            if (heldWeapon == null) {
                combatText.text = "战斗\n当前武器：未持有\nF / 扳机：攻击\n靠近武器按握持键拿起";
                return;
            }

            string ammoLine = "";
            var ranged = heldWeapon.GetComponent<OGRangedWeapon>();
            if (ranged != null) {
                ammoLine = "\n弹药：" + OGTextCatalog.ItemName(ranged.ammoItemId) + " x" + CountItem(ranged.ammoItemId);
            }

            combatText.text = "战斗\n当前武器：" + heldWeapon.DisplayNameForHUD()
                + "\n伤害：" + Mathf.RoundToInt(heldWeapon.damage)
                + "  耐久：" + Mathf.RoundToInt(heldWeapon.durability)
                + ammoLine;
        }

        OGWeapon FindHeldWeapon() {
            foreach (var weapon in FindObjectsOfType<OGWeapon>()) {
                if (weapon != null && weapon.IsHeldByPlayer()) {
                    return weapon;
                }
            }

            return null;
        }

        int CountItem(string itemId) {
            var state = OGGameState.Current;
            if (state == null || string.IsNullOrEmpty(itemId)) {
                return 0;
            }

            int count = 0;
            foreach (var item in state.data.inventory) {
                if (item.itemId == itemId) {
                    count += item.count;
                }
            }

            return count;
        }

        void UpdateTeleportConfirmationInput() {
            if (pendingPortal == null || teleportGroup == null || teleportGroup.alpha <= 0.5f) {
                return;
            }

            if (Time.time - teleportOpenedAt < 0.18f) {
                return;
            }

            if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Escape)) {
                ClearTeleportConfirmation();
                return;
            }

            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || TriggerDown()) {
                var portal = pendingPortal;
                ClearTeleportConfirmation();
                portal.ConfirmTeleportFromHUD();
            }
        }

        void UpdateDeathInput() {
            if (!deathVisible || deathGroup == null || deathGroup.alpha <= 0.5f) {
                return;
            }

            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape) || TriggerDown()) {
                deathVisible = false;
                SetVisible(deathGroup, false);
            }
        }

        bool TriggerDown() {
            var input = InputBridge.Instance;
            return input != null && (input.RightTriggerDown || input.LeftTriggerDown);
        }

        void ClearTeleportConfirmation() {
            pendingPortal = null;
            SetVisible(teleportGroup, false);
        }

        void TryShowQueuedDeathNotice() {
            if (deathNoticeChecked) {
                return;
            }

            deathNoticeChecked = true;
            var state = OGGameState.Current;
            if (state == null || !state.data.deathNoticePending) {
                return;
            }

            ShowDeathPanel(string.IsNullOrEmpty(state.data.deathNotice) ? "你失去意识，回到了灵魂绑定的家园。" : state.data.deathNotice);
            state.MarkDeathNoticeShown();
        }

        void UpdateVisibility() {
            if (messageGroup != null) {
                SetVisible(messageGroup, Time.time <= messageUntil);
            }

            if (dialogueGroup != null) {
                SetVisible(dialogueGroup, Time.time <= dialogueUntil);
            }

            if (backpackGroup != null) {
                SetVisible(backpackGroup, backpackVisible);
            }

            if (questGroup != null) {
                SetVisible(questGroup, questVisible);
            }
        }

        void SetVisible(CanvasGroup group, bool visible) {
            if (group == null) {
                return;
            }

            group.alpha = visible ? 1f : 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        static void DisableGraphicRaycasts(GameObject root) {
            if (root == null) {
                return;
            }

            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true)) {
                if (graphic != null) {
                    graphic.raycastTarget = false;
                }
            }

            foreach (var raycaster in root.GetComponentsInChildren<GraphicRaycaster>(true)) {
                if (raycaster != null) {
                    raycaster.enabled = false;
                }
            }
        }

        static string SceneDisplayName(string sceneName) {
            switch (sceneName) {
                case "OG_00_TutorialTraining": return "初始教学场";
                case "OG_01_HomeMeadow": return "初始家园";
                case "OG_02_NewbieVillage": return "新手村";
                case "OG_03_DawnwindForest": return "晨风森林";
                case "OG_04_BlackstoneMine": return "黑石矿道";
                case "OG_Dungeon_SpiderCave": return "毒蛛洞";
                case "OG_Dungeon_WolfDen": return "森林狼穴";
                case "OG_Dungeon_GuardianOutpost": return "废弃守护者哨站";
                case "OG_Dungeon_BlackstoneDeep": return "黑石深层";
                default: return string.IsNullOrEmpty(sceneName) ? "未知场景" : sceneName;
            }
        }

        static string SpawnDisplayName(string spawnId) {
            switch (spawnId) {
                case "FromHome": return "来自家园的到达点";
                case "FromTutorial": return "来自教学场的到达点";
                case "FromVillage": return "来自新手村的到达点";
                case "FromForest": return "来自晨风森林的到达点";
                case "FromMine": return "来自黑石矿道的到达点";
                case "FromSpiderCave": return "来自毒蛛洞的到达点";
                case "FromWolfDen": return "来自森林狼穴的到达点";
                case "FromGuardianOutpost": return "来自守护者哨站的到达点";
                case "FromBlackstoneDeep": return "来自黑石深层的到达点";
                default: return "玩家起点";
            }
        }

        static string GoalFor(string sceneName) {
            switch (sceneName) {
                case "OG_00_TutorialTraining": return "移动、背包、生存、工具、武器、模拟战、初始选择，然后去家园。";
                case "OG_01_HomeMeadow": return "确认锚点，吃喝，采集木石草药，打开储物箱，使用工作台。";
                case "OG_02_NewbieVillage": return "登记、交易、查看新手委托，然后去森林或矿道。";
                case "OG_03_DawnwindForest": return "采集草药，清理蛛网，战斗或驯服幼狼，测试三个副本入口。";
                case "OG_04_BlackstoneMine": return "采矿，稳定裂纹事件，击败矿兽，进入黑石深层。";
                case "OG_Dungeon_SpiderCave": return "推进三间房，击败毒蛛 Boss，领取奖励后返回森林。";
                case "OG_Dungeon_WolfDen": return "推进三间房，击败狼穴 Boss，领取奖励后返回森林。";
                case "OG_Dungeon_GuardianOutpost": return "推进四间房，查看残影台和裂纹，击败守护者构装体。";
                case "OG_Dungeon_BlackstoneDeep": return "推进五间房，采集深层矿脉，击败机关 Boss，拾取锚点残片。";
                default: return "按场景标牌完成当前核心交互。";
            }
        }
    }
}
