using UnityEngine;

namespace OneGamePrototype {

    public enum OGEnvironmentEffectType {
        Shade,
        WaterSource,
        FireLight,
        PoisonMist,
        Heat
    }

    [DisallowMultipleComponent]
    public class OGEnvironmentVolume : MonoBehaviour {
        public OGEnvironmentEffectType effectType = OGEnvironmentEffectType.Shade;
        public string displayName = "环境区域";
        public float thirstDrainMultiplier = 1f;
        public float thirstRestorePerSecond;
        public float healthDamagePerSecond;
        public float spiritDeltaPerSecond;

        Collider[] cachedColliders;

        void Awake() {
            ApplyDefaults();
            CacheColliders();
        }

        void OnValidate() {
            ApplyDefaults();
        }

        public void Configure(OGEnvironmentEffectType type, string name) {
            effectType = type;
            displayName = name;
            thirstDrainMultiplier = 1f;
            thirstRestorePerSecond = 0f;
            healthDamagePerSecond = 0f;
            spiritDeltaPerSecond = 0f;
            ApplyDefaults();
            CacheColliders();
        }

        public bool Contains(Vector3 worldPosition) {
            CacheColliders();
            if (cachedColliders == null || cachedColliders.Length == 0) {
                return false;
            }

            for (int i = 0; i < cachedColliders.Length; i++) {
                var volumeCollider = cachedColliders[i];
                if (volumeCollider != null && volumeCollider.enabled && volumeCollider.bounds.Contains(worldPosition)) {
                    return true;
                }
            }

            return false;
        }

        public string StatusLabel() {
            switch (effectType) {
                case OGEnvironmentEffectType.Shade:
                    return "树荫：口渴下降变慢";
                case OGEnvironmentEffectType.WaterSource:
                    return "水源：缓慢补水";
                case OGEnvironmentEffectType.FireLight:
                    return "火光：夜晚更安全";
                case OGEnvironmentEffectType.PoisonMist:
                    return "毒雾：持续受损";
                case OGEnvironmentEffectType.Heat:
                    return "高温：口渴加快";
                default:
                    return displayName;
            }
        }

        void ApplyDefaults() {
            switch (effectType) {
                case OGEnvironmentEffectType.Shade:
                    if (string.IsNullOrEmpty(displayName) || displayName == "环境区域") {
                        displayName = "树荫";
                    }
                    if (Mathf.Approximately(thirstDrainMultiplier, 1f)) {
                        thirstDrainMultiplier = 0.45f;
                    }
                    break;
                case OGEnvironmentEffectType.WaterSource:
                    if (string.IsNullOrEmpty(displayName) || displayName == "环境区域") {
                        displayName = "水源";
                    }
                    if (thirstRestorePerSecond <= 0f) {
                        thirstRestorePerSecond = 1.8f;
                    }
                    break;
                case OGEnvironmentEffectType.FireLight:
                    if (string.IsNullOrEmpty(displayName) || displayName == "环境区域") {
                        displayName = "火光";
                    }
                    if (spiritDeltaPerSecond <= 0f) {
                        spiritDeltaPerSecond = 0.25f;
                    }
                    break;
                case OGEnvironmentEffectType.PoisonMist:
                    if (string.IsNullOrEmpty(displayName) || displayName == "环境区域") {
                        displayName = "毒雾";
                    }
                    if (healthDamagePerSecond <= 0f) {
                        healthDamagePerSecond = 1.5f;
                    }
                    break;
                case OGEnvironmentEffectType.Heat:
                    if (string.IsNullOrEmpty(displayName) || displayName == "环境区域") {
                        displayName = "高温";
                    }
                    if (Mathf.Approximately(thirstDrainMultiplier, 1f)) {
                        thirstDrainMultiplier = 1.6f;
                    }
                    break;
            }
        }

        void CacheColliders() {
            if (cachedColliders != null && cachedColliders.Length > 0) {
                return;
            }

            cachedColliders = GetComponentsInChildren<Collider>(true);
        }
    }
}
