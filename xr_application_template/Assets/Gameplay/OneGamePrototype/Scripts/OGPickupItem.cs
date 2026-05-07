using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGPickupItem : OGInteractable {
            public string itemId = "material";
            public string itemName = "材料";
            public int count = 1;
            public int maxStack = 20;
            public float durability = 100f;
            public string quality = "普通";
            public bool destroyOnPickup = true;
            public bool makeGrabbable = true;
            Grabbable grabbable;

            void Awake() {
                if (makeGrabbable) {
                    EnsureGrabbable();
                }
            }

            public override void Interact(GameObject actor) {
                TryAddToInventory();
            }

            public bool TryAddToInventory() {
                if (grabbable == null) {
                    grabbable = GetComponent<Grabbable>();
                }

                if (grabbable != null && grabbable.BeingHeld) {
                    grabbable.DropItem(false, true);
                }

                if (OGGameState.Require().AddItem(itemId, itemName, count, maxStack)) {
                    if (destroyOnPickup) {
                        gameObject.SetActive(false);
                    }

                    return true;
                }

                return false;
            }

            public bool IsBeingHeld() {
                if (grabbable == null) {
                    grabbable = GetComponent<Grabbable>();
                }

                return grabbable != null && grabbable.BeingHeld;
            }

            void EnsureGrabbable() {
                if (GetComponent<Collider>() == null) {
                    OGModelColliderUtility.NormalizeExistingSolidColliders(gameObject);
                }
                else {
                    OGModelColliderUtility.NormalizeExistingSolidColliders(gameObject);
                }

                var body = GetComponent<Rigidbody>();
                if (body == null) {
                    body = gameObject.AddComponent<Rigidbody>();
                }

                body.mass = 0.25f;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

                grabbable = GetComponent<Grabbable>();
                if (grabbable == null) {
                    grabbable = gameObject.AddComponent<Grabbable>();
                }

                grabbable.GrabMechanic = GrabType.Precise;
                grabbable.GrabPhysics = GrabPhysics.Velocity;
                grabbable.GrabButton = GrabButton.Grip;
                grabbable.Grabtype = HoldType.HoldDown;
                grabbable.RemoteGrabbable = true;
                grabbable.RemoteGrabDistance = 3f;
            }
        }

}
