using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    [Serializable]
        public class OGSaveData {
            public float health = 100f;
            public float stamina = 100f;
            public float hunger = 100f;
            public float thirst = 100f;
            public float spirit = 100f;
            public int gold = 80;
            public string currentScene;
            public string pendingSpawnId = "PlayerStart";
            public string pendingSpawnSceneName = "";
            public bool deathNoticePending;
            public string deathNotice = "";
            public List<OGInventoryItem> inventory = new List<OGInventoryItem>();
            public List<OGBodySlotSaveItem> bodySlots = new List<OGBodySlotSaveItem>();
            public List<OGQuestState> quests = new List<OGQuestState>();
            public List<string> flags = new List<string>();
            public List<string> titles = new List<string>();
        }

    [Serializable]
        public class OGBodySlotSaveItem {
            public string slotId;
            public string itemKind;
            public string itemId;
            public string displayName;
            public int count = 1;
            public int maxStack = 1;
            public float durability = 100f;
            public float damage;
            public string ammoItemId = "";
            public string quality = "普通";
        }

}
