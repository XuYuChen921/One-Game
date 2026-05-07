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
        public class OGInventoryItem {
            public string itemId;
            public string displayName;
            public int count;
            public int maxStack = 20;
            public float durability = 100f;
            public string quality = "普通";

            public OGInventoryItem() {
            }

            public OGInventoryItem(string id, string name, int amount, int stack = 20) {
                itemId = id;
                displayName = name;
                count = amount;
                maxStack = stack;
            }
        }

}
