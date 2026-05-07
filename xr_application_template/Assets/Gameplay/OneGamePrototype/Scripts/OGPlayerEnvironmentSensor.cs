using System.Collections.Generic;
using BNG;
using UnityEngine;

namespace OneGamePrototype {

    [DisallowMultipleComponent]
    public class OGPlayerEnvironmentSensor : MonoBehaviour {
        public static OGPlayerEnvironmentSensor Current { get; private set; }

        public float scanInterval = 0.25f;
        public float thirstDrainMultiplier = 1f;
        public float thirstRestorePerSecond;
        public float healthDamagePerSecond;
        public float spiritDeltaPerSecond;
        public bool inShade;
        public bool nearWater;
        public bool nearFire;
        public bool inPoison;
        public bool inHeat;

        readonly List<OGEnvironmentVolume> activeVolumes = new List<OGEnvironmentVolume>();
        float nextScanTime;
        string lastSummary = "";
        float nextLogTime;

        void Awake() {
            Current = this;
        }

        void OnDestroy() {
            if (Current == this) {
                Current = null;
            }
        }

        void Update() {
            if (Time.time >= nextScanTime) {
                nextScanTime = Time.time + Mathf.Max(0.05f, scanInterval);
                Scan();
            }
        }

        public static OGPlayerEnvironmentSensor Require() {
            if (Current != null) {
                return Current;
            }

            var existing = FindObjectOfType<OGPlayerEnvironmentSensor>();
            if (existing != null) {
                Current = existing;
                return existing;
            }

            var runtime = OGGameState.Require().gameObject;
            return runtime.AddComponent<OGPlayerEnvironmentSensor>();
        }

        public string Summary() {
            if (activeVolumes.Count == 0) {
                return "";
            }

            var labels = new List<string>();
            for (int i = 0; i < activeVolumes.Count; i++) {
                var volume = activeVolumes[i];
                if (volume != null) {
                    labels.Add(volume.StatusLabel());
                }
            }

            return string.Join(" / ", labels.ToArray());
        }

        public void ApplyContinuousEffects(OGGameState state, float deltaTime) {
            if (state == null) {
                return;
            }

            if (thirstRestorePerSecond > 0f) {
                state.data.thirst = Mathf.Clamp(state.data.thirst + thirstRestorePerSecond * deltaTime, 0f, 100f);
            }

            if (!Mathf.Approximately(spiritDeltaPerSecond, 0f)) {
                state.data.spirit = Mathf.Clamp(state.data.spirit + spiritDeltaPerSecond * deltaTime, 0f, 100f);
            }

            if (healthDamagePerSecond > 0f) {
                state.DamagePlayer(healthDamagePerSecond * deltaTime);
            }
        }

        void Scan() {
            Vector3 sample = SamplePosition();
            activeVolumes.Clear();
            thirstDrainMultiplier = 1f;
            thirstRestorePerSecond = 0f;
            healthDamagePerSecond = 0f;
            spiritDeltaPerSecond = 0f;
            inShade = false;
            nearWater = false;
            nearFire = false;
            inPoison = false;
            inHeat = false;

            var volumes = FindObjectsOfType<OGEnvironmentVolume>();
            for (int i = 0; i < volumes.Length; i++) {
                var volume = volumes[i];
                if (volume == null || !volume.isActiveAndEnabled || !volume.Contains(sample)) {
                    continue;
                }

                activeVolumes.Add(volume);
                thirstDrainMultiplier *= Mathf.Max(0f, volume.thirstDrainMultiplier);
                thirstRestorePerSecond += Mathf.Max(0f, volume.thirstRestorePerSecond);
                healthDamagePerSecond += Mathf.Max(0f, volume.healthDamagePerSecond);
                spiritDeltaPerSecond += volume.spiritDeltaPerSecond;

                inShade |= volume.effectType == OGEnvironmentEffectType.Shade;
                nearWater |= volume.effectType == OGEnvironmentEffectType.WaterSource;
                nearFire |= volume.effectType == OGEnvironmentEffectType.FireLight;
                inPoison |= volume.effectType == OGEnvironmentEffectType.PoisonMist;
                inHeat |= volume.effectType == OGEnvironmentEffectType.Heat;
            }

            string summary = Summary();
            if (summary != lastSummary && Time.time >= nextLogTime) {
                nextLogTime = Time.time + 3f;
                lastSummary = summary;
                if (!string.IsNullOrEmpty(summary)) {
                    OGGameState.Require().Log("环境：" + summary);
                }
            }
        }

        Vector3 SamplePosition() {
            if (Camera.main != null) {
                return Camera.main.transform.position;
            }

            var player = FindObjectOfType<BNGPlayerController>();
            return player != null ? player.transform.position : transform.position;
        }
    }
}
