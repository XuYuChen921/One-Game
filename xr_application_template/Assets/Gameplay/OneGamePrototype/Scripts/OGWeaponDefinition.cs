using UnityEngine;

namespace OneGamePrototype {

    [CreateAssetMenu(menuName = "OneGame/Data/Weapon Definition", fileName = "OG_WeaponDefinition")]
    public class OGWeaponDefinition : ScriptableObject {
        public string weaponId;
        public string displayName;
        public string category = "近战";
        public float damage = 12f;
        public float durability = 100f;
        public float durabilityLoss = 1f;
        public float minHitVelocity = 0.15f;
        public float manualAttackRadius = 0.75f;
        public float manualAttackDistance = 1.6f;
        public float manualAttackAngle = 70f;
        public float manualAttackCooldown = 0.45f;
    }
}
