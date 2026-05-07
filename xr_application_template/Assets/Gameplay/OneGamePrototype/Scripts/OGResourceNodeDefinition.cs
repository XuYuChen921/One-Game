using UnityEngine;

namespace OneGamePrototype {

    [CreateAssetMenu(menuName = "OneGame/Data/Resource Node Definition", fileName = "OG_ResourceNodeDefinition")]
    public class OGResourceNodeDefinition : ScriptableObject {
        public string resourceNodeId;
        public string displayName;
        public string outputItemId;
        public string requiredToolIds;
        public int hitsRequired = 2;
        public int amountPerHarvest = 1;
        public float respawnSeconds = 20f;
    }
}
