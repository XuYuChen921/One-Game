using BNG;
using UnityEngine;

namespace OneGamePrototype {

    public class OGBNGDamageBridge : Damageable {
        public OGHealth targetHealth;
        public bool logHits = true;

        void Awake() {
            ResolveTarget();
            SyncHealth();
        }

        void OnEnable() {
            ResolveTarget();
            SyncHealth();
        }

        public override void DealDamage(float damageAmount) {
            DealDamage(damageAmount, transform.position, transform.forward, true, null, gameObject);
        }

        public override void DealDamage(float damageAmount, Vector3? hitPosition = null, Vector3? hitNormal = null, bool reactToHit = true, GameObject sender = null, GameObject receiver = null) {
            ResolveTarget();
            if (targetHealth == null) {
                base.DealDamage(damageAmount, hitPosition, hitNormal, reactToHit, sender, receiver);
                return;
            }

            if (targetHealth.currentHealth <= 0f) {
                Health = 0f;
                return;
            }

            targetHealth.ApplyDamage(damageAmount);
            Health = targetHealth.currentHealth;
            onDamaged?.Invoke(damageAmount);

            if (logHits) {
                OGGameState.Require().Log("BNG 命中：" + targetHealth.name + " -" + Mathf.RoundToInt(damageAmount));
            }

            if (targetHealth.currentHealth <= 0f) {
                onDestroyed?.Invoke();
            }
        }

        void ResolveTarget() {
            if (targetHealth == null) {
                targetHealth = GetComponentInParent<OGHealth>();
            }
        }

        void SyncHealth() {
            if (targetHealth != null) {
                Health = targetHealth.currentHealth > 0f ? targetHealth.currentHealth : targetHealth.maxHealth;
                DestroyOnDeath = false;
                Respawn = false;
                SelfDestruct = false;
            }
        }
    }
}
