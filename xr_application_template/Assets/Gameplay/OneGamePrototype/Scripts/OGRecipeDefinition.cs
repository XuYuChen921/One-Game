using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace OneGamePrototype {

    [CreateAssetMenu(menuName = "OneGame/Data/Recipe Definition", fileName = "OG_RecipeDefinition")]
    public class OGRecipeDefinition : ScriptableObject {
        public string recipeId;
        public string displayName;
        public string stationType = "工作台";
        public List<OGItemStackDefinition> requiredItems = new List<OGItemStackDefinition>();
        public string outputItemId;
        public int outputCount = 1;
        public int outputMaxStackOverride;

        public string RequirementSummary() {
            if (requiredItems == null || requiredItems.Count == 0) {
                return "无材料";
            }

            var builder = new StringBuilder();
            for (int i = 0; i < requiredItems.Count; i++) {
                var item = requiredItems[i];
                if (item == null || string.IsNullOrEmpty(item.itemId) || item.count <= 0) {
                    continue;
                }

                if (builder.Length > 0) {
                    builder.Append("、");
                }

                builder.Append(OGTextCatalog.ItemName(item.itemId));
                builder.Append(" x");
                builder.Append(item.count);
            }

            return builder.Length == 0 ? "无材料" : builder.ToString();
        }
    }
}
