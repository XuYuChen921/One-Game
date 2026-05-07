using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGDropTable : MonoBehaviour {
            public string itemId = "monster_material";
            public string itemName = "怪物材料";
            public int minCount = 1;
            public int maxCount = 2;
            public Material dropMaterial;

            public void SpawnDrops() {
                int count = UnityEngine.Random.Range(minCount, maxCount + 1);
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "OG_Drop_" + itemId;
                go.transform.position = transform.position + Vector3.up * 0.5f;
                go.transform.localScale = Vector3.one * 0.35f;
                if (dropMaterial != null) {
                    go.GetComponent<Renderer>().sharedMaterial = dropMaterial;
                }

                var pickup = go.AddComponent<OGPickupItem>();
                pickup.displayName = itemName;
                pickup.itemId = itemId;
                pickup.itemName = itemName;
                pickup.count = count;
                pickup.autoInteractOnEnter = false;
                AddTrigger(go, pickup);
            }

            static void AddTrigger(GameObject target, OGInteractable interactable) {
                var trigger = new GameObject("OG_InteractionTrigger");
                trigger.transform.SetParent(target.transform, false);
                OGModelColliderUtility.NormalizeInteractionTriggerCollider(trigger, target, 1f);
                var body = trigger.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;
                var proxy = trigger.AddComponent<OGInteractionTrigger>();
                proxy.target = interactable;
            }
        }

}
