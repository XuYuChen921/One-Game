using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGResourceNode : OGInteractable {
            public string resourceId = "wood";
            public string resourceName = "木材";
            public string requiredToolIds = "";
            public string requiredToolName = "";
            public int hitsRequired = 2;
            public int amountPerHarvest = 1;
            public int maxStack = 20;
            public float respawnSeconds = 20f;
            public float minToolHitVelocity = 0.12f;
            public float toolHitCooldown = 0.28f;
            public Material dropMaterial;
            public bool depleted;
            int hits;
            float lastToolHitTime = -999f;
            float lastWrongToolLogTime = -999f;
            Renderer[] renderers;
            Color[] originalColors;

            void Start() {
                ConfigurePrompt();
                EnsureResourceHitboxes();

                var tintableRenderers = new List<Renderer>();
                var colors = new List<Color>();
                foreach (var renderer in GetComponentsInChildren<Renderer>()) {
                    if (!CanTint(renderer)) {
                        continue;
                    }

                    tintableRenderers.Add(renderer);
                    colors.Add(ReadColor(renderer.sharedMaterial));
                }

                renderers = tintableRenderers.ToArray();
                originalColors = colors.ToArray();
            }

            public override void Interact(GameObject actor) {
                OGGameState.Require().Log(displayName + " 需要" + ToolNameForMessage() + "，不能远程点击采集。");
            }

            void OnCollisionEnter(Collision collision) {
                HandleToolCollision(collision);
            }

            public void HandleToolCollision(Collision collision) {
                if (collision == null) {
                    return;
                }

                var weapon = collision.gameObject.GetComponentInParent<OGWeapon>();
                float force = weapon != null ? weapon.EstimateHitForce(collision) : collision.relativeVelocity.magnitude;
                if (force < minToolHitVelocity) {
                    return;
                }

                TryToolHit(weapon, force);
            }

            public bool TryToolHit(OGWeapon weapon, float force) {
                if (depleted || weapon == null) {
                    return false;
                }

                if (!IsRequiredTool(weapon.weaponId)) {
                    if (Time.time - lastWrongToolLogTime >= 1.2f) {
                        lastWrongToolLogTime = Time.time;
                        OGGameState.Require().Log(displayName + " 需要" + ToolNameForMessage() + "。");
                    }

                    return false;
                }

                if (Time.time - lastToolHitTime < toolHitCooldown) {
                    return false;
                }

                lastToolHitTime = Time.time;
                Harvest(1);
                weapon.durability = Mathf.Max(0f, weapon.durability - Mathf.Max(0.25f, force * 0.12f));
                return true;
            }

            public void Harvest(int hitCount) {
                if (depleted) {
                    return;
                }

                hits += hitCount;
                OGGameState.Require().Log(displayName + " 采集进度 " + hits + "/" + hitsRequired);
                if (hits < hitsRequired) {
                    return;
                }

                SpawnResourceDrop();
                depleted = true;
                SetTint(Color.black);
                Invoke(nameof(Respawn), respawnSeconds);
            }

            void Respawn() {
                depleted = false;
                hits = 0;
                if (renderers == null || originalColors == null) {
                    return;
                }

                for (int i = 0; i < renderers.Length && i < originalColors.Length; i++) {
                    ApplyColor(renderers[i], originalColors[i]);
                }
            }

            void SpawnResourceDrop() {
                var drop = GameObject.CreatePrimitive(DropPrimitive());
                drop.name = "OG_Drop_" + DropDisplayName();
                drop.transform.position = transform.position + Vector3.up * 0.65f + UnityEngine.Random.insideUnitSphere * 0.25f;
                drop.transform.localScale = DropScale();

                var renderer = drop.GetComponent<Renderer>();
                if (renderer != null) {
                    renderer.sharedMaterial = dropMaterial != null ? dropMaterial : FindSourceMaterial();
                }

                var pickup = drop.AddComponent<OGPickupItem>();
                pickup.displayName = DropDisplayName();
                pickup.itemId = resourceId;
                pickup.itemName = DropDisplayName();
                pickup.count = Mathf.Max(1, amountPerHarvest);
                pickup.maxStack = Mathf.Max(1, maxStack);
                pickup.autoInteractOnEnter = false;
                pickup.makeGrabbable = true;

                AddDropInteractionTrigger(drop, pickup);

                var body = drop.GetComponent<Rigidbody>();
                if (body != null) {
                    body.AddForce((Vector3.up + UnityEngine.Random.insideUnitSphere * 0.35f) * 1.5f, ForceMode.Impulse);
                }

                OGGameState.Require().Log(displayName + " 掉落：" + DropDisplayName());
            }

            void EnsureResourceHitboxes() {
                foreach (var collider in GetComponentsInChildren<Collider>(true)) {
                    if (collider == null || collider.isTrigger) {
                        continue;
                    }

                    var hitbox = collider.GetComponent<OGResourceHitbox>();
                    if (hitbox == null) {
                        hitbox = collider.gameObject.AddComponent<OGResourceHitbox>();
                    }

                    hitbox.owner = this;
                }
            }

            void ConfigurePrompt() {
                prompt = "用" + ToolNameForMessage() + "采集，掉落后再收集";
            }

            bool IsRequiredTool(string weaponId) {
                if (string.IsNullOrEmpty(weaponId)) {
                    return false;
                }

                string normalized = weaponId.Trim().ToLowerInvariant();
                foreach (var id in ToolIds()) {
                    if (normalized == id) {
                        return true;
                    }
                }

                return false;
            }

            IEnumerable<string> ToolIds() {
                string ids = requiredToolIds;
                if (string.IsNullOrWhiteSpace(ids)) {
                    ids = DefaultToolIds();
                }

                foreach (var part in ids.Split(',')) {
                    string id = part.Trim().ToLowerInvariant();
                    if (!string.IsNullOrEmpty(id)) {
                        yield return id;
                    }
                }
            }

            string DefaultToolIds() {
                if (resourceId == "wood") {
                    return "axe";
                }

                if (resourceId == "stone" || resourceId == "ore_blackstone") {
                    return "hammer,pickaxe,pick";
                }

                return "axe,hammer,pickaxe,pick";
            }

            string ToolNameForMessage() {
                if (!string.IsNullOrWhiteSpace(requiredToolName)) {
                    return requiredToolName;
                }

                if (resourceId == "wood") {
                    return "斧头砍伐";
                }

                if (resourceId == "stone") {
                    return "锤子或镐凿石";
                }

                if (resourceId == "ore_blackstone") {
                    return "锤子或镐采矿";
                }

                return "对应工具";
            }

            string DropDisplayName() {
                if (resourceId == "wood") {
                    return "木块";
                }

                if (resourceId == "stone") {
                    return "石块";
                }

                if (resourceId == "ore_blackstone") {
                    return "黑石矿块";
                }

                return string.IsNullOrEmpty(resourceName) ? "材料块" : resourceName;
            }

            PrimitiveType DropPrimitive() {
                return resourceId == "wood" ? PrimitiveType.Cube : PrimitiveType.Sphere;
            }

            Vector3 DropScale() {
                if (resourceId == "wood") {
                    return new Vector3(0.45f, 0.22f, 0.25f);
                }

                return Vector3.one * 0.34f;
            }

            Material FindSourceMaterial() {
                foreach (var renderer in GetComponentsInChildren<Renderer>(true)) {
                    if (renderer != null && renderer.sharedMaterial != null && CanTint(renderer)) {
                        return renderer.sharedMaterial;
                    }
                }

                return null;
            }

            static void AddDropInteractionTrigger(GameObject target, OGInteractable interactable) {
                var trigger = new GameObject("OG_InteractionTrigger");
                trigger.transform.SetParent(target.transform, false);
                trigger.transform.localPosition = Vector3.zero;
                OGModelColliderUtility.NormalizeInteractionTriggerCollider(trigger, target, 0.9f);
                var body = trigger.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;
                var proxy = trigger.AddComponent<OGInteractionTrigger>();
                proxy.target = interactable;
            }

            void SetTint(Color color) {
                if (renderers == null) {
                    return;
                }

                foreach (var r in renderers) {
                    ApplyColor(r, color);
                }
            }

            static bool CanTint(Renderer renderer) {
                if (renderer == null || renderer.sharedMaterial == null) {
                    return false;
                }

                if (renderer.GetComponent<TextMeshPro>() != null || renderer.GetComponent<TMP_SubMesh>() != null) {
                    return false;
                }

                return HasColorProperty(renderer.sharedMaterial);
            }

            static bool HasColorProperty(Material material) {
                return material != null && (material.HasProperty("_Color") || material.HasProperty("_BaseColor"));
            }

            static Color ReadColor(Material material) {
                if (material == null) {
                    return Color.white;
                }

                if (material.HasProperty("_Color")) {
                    return material.GetColor("_Color");
                }

                return material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.white;
            }

            static void ApplyColor(Renderer renderer, Color color) {
                if (renderer == null || renderer.material == null) {
                    return;
                }

                if (renderer.material.HasProperty("_Color")) {
                    renderer.material.SetColor("_Color", color);
                }
                else if (renderer.material.HasProperty("_BaseColor")) {
                    renderer.material.SetColor("_BaseColor", color);
                }
            }
        }

    public class OGResourceHitbox : MonoBehaviour {
            public OGResourceNode owner;

            void OnCollisionEnter(Collision collision) {
                if (owner != null) {
                    owner.HandleToolCollision(collision);
                }
            }
        }

}
