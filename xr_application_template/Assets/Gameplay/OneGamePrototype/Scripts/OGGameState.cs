using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGGameState : MonoBehaviour {
            public static OGGameState Current { get; private set; }

            public OGSaveData data = new OGSaveData();

            public int mainBackpackCapacity = 16;
            public int closeBackpackCapacity = 4;
            public UnityEvent<string> onLog;
            public float tutorialMinimumHealth = 35f;
            float lastTutorialSafetyLogTime = -999f;

            void Awake() {
                Current = this;
                data = OGPrototypeSaveService.Load();
                EnsureStarterItems();
            }

            void OnApplicationQuit() {
                Save();
            }

            public static OGGameState Require() {
                if (Current != null) {
                    return Current;
                }

                var state = FindObjectOfType<OGGameState>();
                if (state != null) {
                    Current = state;
                    return state;
                }

                var go = new GameObject("OG_Runtime");
                return go.AddComponent<OGGameState>();
            }

            public void Save() {
                OGPrototypeSaveService.Save(data);
            }

            public bool AddItem(string itemId, int count) {
                return AddItem(itemId, "", count, 0);
            }

            public void Log(string message) {
                Debug.Log("[OneGamePrototype] " + message);
                onLog?.Invoke(message);
                var hud = FindObjectOfType<OGPrototypeHUD>(true);
                if (hud != null) {
                    hud.ShowMessage(message);
                }
            }

            public bool AddItem(string itemId, string displayName, int count, int maxStack = 20) {
                if (string.IsNullOrEmpty(itemId) || count <= 0) {
                    return false;
                }

                if (string.IsNullOrEmpty(displayName)) {
                    displayName = OGTextCatalog.ItemName(itemId);
                }

                if (maxStack <= 0) {
                    maxStack = OGDefinitionCatalog.ItemMaxStack(itemId, 20);
                }

                maxStack = Mathf.Max(1, maxStack);
                int capacity = mainBackpackCapacity + closeBackpackCapacity;
                foreach (var item in data.inventory) {
                    if (item.itemId == itemId && item.count < item.maxStack) {
                        int canAdd = Mathf.Min(count, item.maxStack - item.count);
                        item.count += canAdd;
                        count -= canAdd;
                        if (count <= 0) {
                            Log("获得：" + displayName);
                            Save();
                            return true;
                        }
                    }
                }

                while (count > 0) {
                    if (data.inventory.Count >= capacity) {
                        Log("背包已满");
                        return false;
                    }

                    int add = Mathf.Min(count, maxStack);
                    data.inventory.Add(new OGInventoryItem(itemId, displayName, add, maxStack));
                    count -= add;
                }

                Log("获得：" + displayName);
                Save();
                return true;
            }

            public bool HasItem(string itemId, int count = 1) {
                int total = 0;
                foreach (var item in data.inventory) {
                    if (item.itemId == itemId) {
                        total += item.count;
                    }
                }

                return total >= count;
            }

            public bool RemoveItem(string itemId, int count = 1) {
                for (int i = data.inventory.Count - 1; i >= 0 && count > 0; i--) {
                    var item = data.inventory[i];
                    if (item.itemId != itemId) {
                        continue;
                    }

                    int remove = Mathf.Min(count, item.count);
                    item.count -= remove;
                    count -= remove;
                    if (item.count <= 0) {
                        data.inventory.RemoveAt(i);
                    }
                }

                bool removed = count <= 0;
                if (removed) {
                    Save();
                }

                return removed;
            }

            public void AddGold(int amount) {
                data.gold += amount;
                Log("金币：" + data.gold);
                Save();
            }

            public bool SpendGold(int amount) {
                if (data.gold < amount) {
                    Log("金币不足");
                    return false;
                }

                data.gold -= amount;
                Save();
                return true;
            }

            public void DamagePlayer(float amount) {
                if (IsTutorialScene()) {
                    float before = data.health;
                    data.health = Mathf.Max(tutorialMinimumHealth, data.health - amount);
                    if (before > tutorialMinimumHealth && data.health <= tutorialMinimumHealth && Time.time - lastTutorialSafetyLogTime > 4f) {
                        lastTutorialSafetyLogTime = Time.time;
                        Log("守护者残影稳定了你的身体。这里是安全训练，不会真正死亡。");
                    }

                    return;
                }

                data.health = Mathf.Max(0f, data.health - amount);
                Save();
                if (data.health <= 0f) {
                    data.health = 100f;
                    data.stamina = 80f;
                    data.hunger = Mathf.Max(20f, data.hunger);
                    data.thirst = Mathf.Max(20f, data.thirst);
                    QueueDeathNotice("你失去意识，回到了灵魂绑定的家园。");
                    Log("你失去意识，回到了灵魂绑定的家园。");
                    SetPendingSpawn("PlayerStart", "OG_01_HomeMeadow");
                    Save();
                    SceneManager.LoadScene("OG_01_HomeMeadow");
                }
            }

            public bool IsTutorialScene() {
                return SceneManager.GetActiveScene().name == "OG_00_TutorialTraining";
            }

            public void RestoreVitals(float health, float stamina, float hunger, float thirst, float spirit) {
                data.health = Mathf.Clamp(data.health + health, 0f, 100f);
                data.stamina = Mathf.Clamp(data.stamina + stamina, 0f, 100f);
                data.hunger = Mathf.Clamp(data.hunger + hunger, 0f, 100f);
                data.thirst = Mathf.Clamp(data.thirst + thirst, 0f, 100f);
                data.spirit = Mathf.Clamp(data.spirit + spirit, 0f, 100f);
                Save();
            }

            public void StartQuest(string questId) {
                var quest = GetQuest(questId);
                quest.started = true;
                Log("任务开始：" + OGTextCatalog.QuestName(questId));
                Save();
            }

            public void CompleteQuest(string questId) {
                var quest = GetQuest(questId);
                quest.started = true;
                quest.completed = true;
                Log("任务完成：" + OGTextCatalog.QuestName(questId));
                Save();
            }

            public bool IsQuestCompleted(string questId) {
                return GetQuest(questId).completed;
            }

            public void UnlockFlag(string flag) {
                if (!data.flags.Contains(flag)) {
                    data.flags.Add(flag);
                    Log("记录解锁：" + OGTextCatalog.QuestName(flag));
                    Save();
                }
            }

            public void SetPendingSpawn(string spawnId, string sceneName = "") {
                data.pendingSpawnId = string.IsNullOrEmpty(spawnId) ? "PlayerStart" : spawnId;
                data.pendingSpawnSceneName = string.IsNullOrEmpty(sceneName) ? "" : sceneName;
                Save();
            }

            public void MarkSpawnResolved() {
                string activeScene = SceneManager.GetActiveScene().name;
                bool changed = data.currentScene != activeScene
                    || data.pendingSpawnId != "PlayerStart"
                    || !string.IsNullOrEmpty(data.pendingSpawnSceneName);

                data.currentScene = activeScene;
                data.pendingSpawnId = "PlayerStart";
                data.pendingSpawnSceneName = "";

                if (changed) {
                    Save();
                }
            }

            public void QueueDeathNotice(string message) {
                data.deathNoticePending = true;
                data.deathNotice = string.IsNullOrEmpty(message) ? "你失去意识，回到了灵魂绑定的家园。" : message;
                Save();
            }

            public void MarkDeathNoticeShown() {
                if (!data.deathNoticePending && string.IsNullOrEmpty(data.deathNotice)) {
                    return;
                }

                data.deathNoticePending = false;
                data.deathNotice = "";
                Save();
            }

            OGQuestState GetQuest(string questId) {
                var quest = data.quests.Find(q => q.questId == questId);
                if (quest == null) {
                    quest = new OGQuestState { questId = questId };
                    data.quests.Add(quest);
                }

                return quest;
            }

            void EnsureStarterItems() {
                if (data.inventory.Count > 0) {
                    return;
                }

                if (AddStarterItemsFromDatabase()) {
                    return;
                }

                AddItem("food_berry", "浆果食物", 6, 10);
                AddItem("water_flask", "水壶", 3, 5);
                AddItem("contract_stone", "契约石", 2, 5);
                AddItem("wood", "木材", 4, 20);
                AddItem("stone", "石头", 4, 20);
                AddItem("herb", "草药", 3, 20);
                AddItem("arrow_basic", "基础箭矢", 20, 20);
                AddItem("bullet_basic", "基础子弹", 12, 20);
            }

            bool AddStarterItemsFromDatabase() {
                var database = OGDefinitionCatalog.Database;
                if (database == null || database.starterItems == null || database.starterItems.Count == 0) {
                    return false;
                }

                bool addedAny = false;
                for (int i = 0; i < database.starterItems.Count; i++) {
                    var item = database.starterItems[i];
                    if (item == null || string.IsNullOrEmpty(item.itemId) || item.count <= 0) {
                        continue;
                    }

                    AddItem(item.itemId, item.count);
                    addedAny = true;
                }

                return addedAny;
            }
        }

}
