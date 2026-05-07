using System;

namespace OneGamePrototype {

    [Serializable]
    public class OGItemStackDefinition {
        public string itemId;
        public int count = 1;

        public OGItemStackDefinition() {
        }

        public OGItemStackDefinition(string itemId, int count) {
            this.itemId = itemId;
            this.count = count;
        }
    }
}
