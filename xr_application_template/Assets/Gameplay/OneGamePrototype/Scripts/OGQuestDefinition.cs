using System.Collections.Generic;
using UnityEngine;

namespace OneGamePrototype {

    [CreateAssetMenu(menuName = "OneGame/Data/Quest Definition", fileName = "OG_QuestDefinition")]
    public class OGQuestDefinition : ScriptableObject {
        public string questId;
        public string displayName;
        public string category = "主线";
        [TextArea] public string summary;
        public bool repeatable;
        public List<string> prerequisiteQuestIds = new List<string>();
    }
}
