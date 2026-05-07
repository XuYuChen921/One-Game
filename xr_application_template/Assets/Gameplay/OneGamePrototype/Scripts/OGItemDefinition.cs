using UnityEngine;

namespace OneGamePrototype {

    [CreateAssetMenu(menuName = "OneGame/Data/Item Definition", fileName = "OG_ItemDefinition")]
    public class OGItemDefinition : ScriptableObject {
        public string itemId;
        public string displayName;
        public string category = "材料";
        public int maxStack = 20;
        public float defaultDurability = 100f;
    }
}
