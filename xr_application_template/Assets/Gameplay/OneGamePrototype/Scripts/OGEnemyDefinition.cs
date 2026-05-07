using UnityEngine;

namespace OneGamePrototype {

    [CreateAssetMenu(menuName = "OneGame/Data/Enemy Definition", fileName = "OG_EnemyDefinition")]
    public class OGEnemyDefinition : ScriptableObject {
        public string enemyId;
        public string displayName;
        public string category = "野外";
        public float maxHealth = 40f;
        public float moveSpeed = 1.4f;
        public float aggroRange = 10f;
        public float attackRange = 1.5f;
        public float attackDamage = 8f;
        public float attackCooldown = 1.5f;
        public float tutorialAttackDamage = 1f;
    }
}
