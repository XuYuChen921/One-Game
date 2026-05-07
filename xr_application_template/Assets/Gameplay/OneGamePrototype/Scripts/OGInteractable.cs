using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGInteractable : MonoBehaviour {
            public string interactableId;
            public string displayName = "可交互物";
            [TextArea] public string prompt = "交互";
            public bool autoInteractOnEnter;
            public float interactionCooldown = 0.4f;

            protected bool playerNearby;
            protected int playerFocusCount;
            protected float lastInteractTime = -999f;

            public virtual void NotifyPlayerFocus(Collider other, bool entered) {
                if (!LooksLikePlayer(other)) {
                    return;
                }

                if (entered) {
                    playerFocusCount++;
                }
                else {
                    playerFocusCount = Mathf.Max(0, playerFocusCount - 1);
                }

                playerNearby = playerFocusCount > 0;
                NotifyHUDFocus(playerNearby);
                if (entered && autoInteractOnEnter) {
                    TryInteract(other.gameObject);
                }
            }

            protected virtual void OnDisable() {
                NotifyHUDFocus(false);
                playerNearby = false;
                playerFocusCount = 0;
            }

            protected virtual void Update() {
                if (!playerNearby) {
                    return;
                }

                if (InputRequested()) {
                    TryInteract(null);
                }
            }

            public bool TryInteract(GameObject actor) {
                if (Time.time - lastInteractTime < interactionCooldown) {
                    return false;
                }

                lastInteractTime = Time.time;
                Interact(actor);
                return true;
            }

            public virtual void Interact(GameObject actor) {
                OGGameState.Require().Log(displayName + "：" + prompt);
            }

            protected bool InputRequested() {
                if (Input.GetKeyDown(KeyCode.E)) {
                    return true;
                }

                var input = InputBridge.Instance;
                return input != null && (input.RightTriggerDown || input.LeftTriggerDown);
            }

            protected bool LooksLikePlayer(Collider other) {
                if (other == null) {
                    return false;
                }

                if (other.GetComponentInParent<BNGPlayerController>() != null) {
                    return true;
                }

                if (other.GetComponentInParent<Grabber>() != null) {
                    return true;
                }

                return other.CompareTag("Player") || other.name.IndexOf("Hand", StringComparison.OrdinalIgnoreCase) >= 0;
            }

            protected void NotifyHUDFocus(bool focused) {
                var hud = FindObjectOfType<OGPrototypeHUD>(true);
                if (hud != null) {
                    hud.SetInteractionFocus(this, focused);
                }
            }
        }

}
