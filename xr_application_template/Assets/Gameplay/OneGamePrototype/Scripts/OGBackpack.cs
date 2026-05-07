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

    public class OGBackpack : OGInteractable {
            public GameObject slotRoot;
            public Transform depositZone;
            public bool wornOnBack;
            public float backAttachDistance = 0.55f;
            public Vector3 backLocalOffset = new Vector3(0f, -0.22f, -0.48f);
            public Vector3 backLocalEuler = new Vector3(8f, 0f, 0f);

            Grabbable grabbable;
            Rigidbody body;
            bool wasHeld;
            bool storedBodyKinematic;
            bool storedUseGravity;

            void Awake() {
                grabbable = GetComponent<Grabbable>();
                body = GetComponent<Rigidbody>();
            }

            protected override void Update() {
                base.Update();
                UpdateBackWear();
            }

            public override void Interact(GameObject actor) {
                if (slotRoot != null) {
                    slotRoot.SetActive(!slotRoot.activeSelf);
                    RefreshSlots();
                }

                var state = OGGameState.Require();
                state.Log("背包：" + state.data.inventory.Count + "/" + (state.mainBackpackCapacity + state.closeBackpackCapacity) + " 格。放到后背会自动背上，物品丢进蓝色口袋会收入背包。");
            }

            public bool TryStorePickup(OGPickupItem pickup) {
                if (pickup == null || pickup.transform == transform || pickup.transform.IsChildOf(transform)) {
                    return false;
                }

                if (pickup.IsBeingHeld()) {
                    return false;
                }

                bool stored = pickup.TryAddToInventory();
                if (stored) {
                    RefreshSlots();
                    OGGameState.Require().Log("放入背包：" + pickup.itemName);
                }

                return stored;
            }

            void UpdateBackWear() {
                bool held = grabbable != null && grabbable.BeingHeld;
                if (wornOnBack && held) {
                    DetachFromBack();
                }

                if (wasHeld && !held && !wornOnBack) {
                    TryWearOnBack();
                }

                if (wornOnBack) {
                    FollowBackAnchor();
                }

                wasHeld = held;
            }

            void TryWearOnBack() {
                Transform cameraTransform = Camera.main != null ? Camera.main.transform : null;
                if (cameraTransform == null) {
                    return;
                }

                Vector3 backPosition = cameraTransform.TransformPoint(backLocalOffset);
                if (Vector3.Distance(transform.position, backPosition) > backAttachDistance) {
                    return;
                }

                wornOnBack = true;
                if (body == null) {
                    body = GetComponent<Rigidbody>();
                }

                if (body != null) {
                    storedBodyKinematic = body.isKinematic;
                    storedUseGravity = body.useGravity;
                    body.isKinematic = true;
                    body.useGravity = false;
                    body.velocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }

                transform.SetParent(cameraTransform, false);
                transform.localPosition = backLocalOffset;
                transform.localRotation = Quaternion.Euler(backLocalEuler);
                OGGameState.Require().Log("背包已背到后背。");
            }

            void DetachFromBack() {
                wornOnBack = false;
                transform.SetParent(null, true);
                if (body != null) {
                    body.isKinematic = storedBodyKinematic;
                    body.useGravity = storedUseGravity;
                }

                OGGameState.Require().Log("背包已从后背取下。");
            }

            void FollowBackAnchor() {
                Transform cameraTransform = Camera.main != null ? Camera.main.transform : null;
                if (cameraTransform == null) {
                    return;
                }

                if (transform.parent != cameraTransform) {
                    transform.SetParent(cameraTransform, false);
                }

                transform.localPosition = backLocalOffset;
                transform.localRotation = Quaternion.Euler(backLocalEuler);
            }

            void RefreshSlots() {
                if (slotRoot == null) {
                    return;
                }

                var state = OGGameState.Require();
                for (int i = 0; i < slotRoot.transform.childCount; i++) {
                    var slot = slotRoot.transform.GetChild(i);
                    var text = slot.GetComponentInChildren<TextMeshPro>(true);
                    if (text == null) {
                        var textGo = new GameObject("ItemLabel");
                        textGo.transform.SetParent(slot, false);
                        textGo.transform.localPosition = Vector3.up * 0.12f;
                        textGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                        text = textGo.AddComponent<TextMeshPro>();
                        text.fontSize = 0.35f;
                        text.alignment = TextAlignmentOptions.Center;
                        text.color = Color.white;
                        text.rectTransform.sizeDelta = new Vector2(1.4f, 0.4f);
                    }

                    if (i < state.data.inventory.Count) {
                        var item = state.data.inventory[i];
                        text.text = item.displayName + "\n×" + item.count;
                    }
                    else {
                        text.text = "";
                    }
                }
            }
        }

}
