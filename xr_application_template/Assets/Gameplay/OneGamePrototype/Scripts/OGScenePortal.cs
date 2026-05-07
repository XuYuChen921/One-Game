using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGScenePortal : OGInteractable {
            public string targetSceneName;
            public string targetSpawnId = "PlayerStart";
            public bool autoTeleportOnEnter = false;
            public float confirmDistance = 2.8f;
            public float teleportCooldownSeconds = 1.2f;
            public string enterMessage = "传送中";

            static float lastTeleportTime = -999f;
            int playerBodyFocusCount;
            Transform playerBodyTransform;

            public override void NotifyPlayerFocus(Collider other, bool entered) {
                if (!LooksLikePlayerBody(other)) {
                    return;
                }

                if (entered) {
                    playerBodyFocusCount++;
                    playerBodyTransform = ResolvePlayerBody(other);
                }
                else {
                    playerBodyFocusCount = Mathf.Max(0, playerBodyFocusCount - 1);
                    if (playerBodyFocusCount == 0) {
                        playerBodyTransform = null;
                    }
                }

                playerNearby = playerBodyFocusCount > 0;
                NotifyHUDFocus(playerNearby);
            }

            protected override void Update() {
                if (!playerNearby || !InputRequested()) {
                    return;
                }

                var hud = FindObjectOfType<OGPrototypeHUD>(true);
                if (hud != null && hud.IsTeleportConfirmationOpenFor(this)) {
                    return;
                }

                Transform body;
                if (PlayerBodyReady(out body)) {
                    TryTeleport(body.gameObject);
                }
            }

            public override void Interact(GameObject actor) {
                Transform body;
                if (!PlayerBodyReady(out body)) {
                    OGGameState.Require().Log(displayName + "：请站到传送点内再确认。");
                    return;
                }

                TryTeleport(body.gameObject);
            }

            protected override void OnDisable() {
                base.OnDisable();
                NotifyHUDFocus(false);
                playerBodyFocusCount = 0;
                playerBodyTransform = null;
            }

            void TryTeleport(GameObject actor) {
                if (string.IsNullOrEmpty(targetSceneName)) {
                    base.Interact(actor);
                    return;
                }

                var hud = FindObjectOfType<OGPrototypeHUD>(true);
                if (hud != null) {
                    hud.ShowTeleportConfirmation(this);
                    return;
                }

                ConfirmTeleportFromHUD();
            }

            public void ConfirmTeleportFromHUD() {
                Transform body;
                if (!PlayerBodyReady(out body)) {
                    OGGameState.Require().Log(displayName + "：请站到传送点内再确认。");
                    return;
                }

                ExecuteTeleport();
            }

            void ExecuteTeleport() {
                if (Time.time - lastTeleportTime < teleportCooldownSeconds) {
                    return;
                }

                lastTeleportTime = Time.time;
                var state = OGGameState.Require();
                state.Log(displayName + "：" + enterMessage);
                state.SetPendingSpawn(targetSpawnId, targetSceneName);
                SceneManager.LoadScene(targetSceneName);
            }

            bool LooksLikePlayerBody(Collider other) {
                if (other == null) {
                    return false;
                }

                if (other.GetComponentInParent<Grabber>() != null || other.name.IndexOf("Hand", StringComparison.OrdinalIgnoreCase) >= 0) {
                    return false;
                }

                return other.GetComponentInParent<CharacterController>() != null
                    || other.GetComponentInParent<BNGPlayerController>() != null
                    || other.CompareTag("Player");
            }

            Transform ResolvePlayerBody(Collider other) {
                var characterController = other.GetComponentInParent<CharacterController>();
                if (characterController != null) {
                    return characterController.transform;
                }

                var playerController = other.GetComponentInParent<BNGPlayerController>();
                if (playerController != null) {
                    return playerController.transform;
                }

                return other.transform;
            }

            bool PlayerBodyReady(out Transform body) {
                body = playerBodyTransform;
                if (body == null || !body.gameObject.activeInHierarchy) {
                    body = FindPlayerBody();
                    playerBodyTransform = body;
                }

                return playerBodyFocusCount > 0
                    && body != null
                    && Vector3.Distance(transform.position, body.position) <= confirmDistance;
            }

            Transform FindPlayerBody() {
                var characterController = FindObjectOfType<CharacterController>();
                if (characterController != null) {
                    return characterController.transform;
                }

                var playerController = FindObjectOfType<BNGPlayerController>();
                if (playerController != null) {
                    return playerController.transform;
                }

                var player = GameObject.FindGameObjectWithTag("Player");
                return player != null ? player.transform : null;
            }
        }

}
