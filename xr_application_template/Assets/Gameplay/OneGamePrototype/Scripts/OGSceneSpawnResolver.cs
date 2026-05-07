using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGSceneSpawnResolver : MonoBehaviour {
            [SerializeField] float minimumPlayerSpawnY = 1f;
            [SerializeField] float fallResetY = -5f;

            void Awake() {
                EnsureBngEmulatorAnchors();
            }

            IEnumerator Start() {
                yield return null;
                yield return new WaitForSeconds(0.1f);
                ResolveSpawn();
                StartCoroutine(FallGuardLoop());
            }

            IEnumerator FallGuardLoop() {
                var wait = new WaitForSeconds(0.5f);
                while (true) {
                    yield return wait;
                    if (IsPlayerBelowResetHeight()) {
                        ResolveSpawn();
                    }
                }
            }

            public void ResolveSpawn() {
                var target = FindTargetSpawnPoint();
                if (target == null) {
                    return;
                }

                Vector3 safePosition = GetSafePlayerPosition(target.transform.position);

                var player = FindObjectOfType<BNGPlayerController>();
                if (player != null) {
                    ConfigurePlayerController(player);
                    MovePlayer(player, safePosition, target.transform.rotation);
                    OGGameState.Require().MarkSpawnResolved();
                    return;
                }

                if (Camera.main != null) {
                    Camera.main.transform.position = safePosition + Vector3.up * 1.6f;
                    Camera.main.transform.rotation = target.transform.rotation;
                }

                OGGameState.Require().MarkSpawnResolved();
            }

            OGSpawnPoint FindTargetSpawnPoint() {
                var state = OGGameState.Require();
                string activeScene = SceneManager.GetActiveScene().name;
                string wanted = ResolveWantedSpawnId(state, activeScene);
                OGSpawnPoint target = null;

                foreach (var point in FindObjectsOfType<OGSpawnPoint>()) {
                    if (point == null) {
                        continue;
                    }

                    if (point.spawnId == wanted) {
                        target = point;
                        break;
                    }

                    if (target == null) {
                        target = point;
                    }
                }

                return target;
            }

            string ResolveWantedSpawnId(OGGameState state, string activeScene) {
                string pendingSpawnId = string.IsNullOrEmpty(state.data.pendingSpawnId) ? "PlayerStart" : state.data.pendingSpawnId;
                string pendingScene = state.data.pendingSpawnSceneName;

                if (pendingSpawnId == "PlayerStart") {
                    return "PlayerStart";
                }

                if (!string.IsNullOrEmpty(pendingScene) && pendingScene == activeScene) {
                    return pendingSpawnId;
                }

                return "PlayerStart";
            }

            Vector3 GetSafePlayerPosition(Vector3 position) {
                if (position.y < minimumPlayerSpawnY) {
                    position.y = minimumPlayerSpawnY;
                }

                return position;
            }

            void ConfigurePlayerController(BNGPlayerController player) {
                player.MinElevation = fallResetY;
                var groundedLayers = player.GroundedLayers;
                groundedLayers.value |= 1;
                player.GroundedLayers = groundedLayers;
            }

            void MovePlayer(BNGPlayerController player, Vector3 position, Quaternion rotation) {
                var characterController = player.GetComponent<CharacterController>();
                if (characterController != null) {
                    characterController.enabled = false;
                }

                player.transform.position = position;
                player.transform.rotation = rotation;

                if (characterController != null) {
                    characterController.enabled = true;
                }
            }

            bool IsPlayerBelowResetHeight() {
                var player = FindObjectOfType<BNGPlayerController>();
                if (player != null && player.transform.position.y < fallResetY) {
                    return true;
                }

                return Camera.main != null && Camera.main.transform.position.y < fallResetY;
            }

            void EnsureBngEmulatorAnchors() {
                if (FindObjectOfType<VREmulator>(true) == null) {
                    return;
                }

                var player = FindObjectOfType<BNGPlayerController>(true);
                Transform parent = player != null ? player.transform : transform;

                if (GameObject.Find("CameraRig") == null && GameObject.Find("OVRCameraRig") == null) {
                    EnsureAnchor("CameraRig", Camera.main != null ? Camera.main.transform : parent);
                }

                EnsureAnchor("LeftHandAnchor", parent);
                EnsureAnchor("RightHandAnchor", parent);
                EnsureAnchor("LeftControllerAnchor", parent);
                EnsureAnchor("RightControllerAnchor", parent);
            }

            static void EnsureAnchor(string anchorName, Transform parent) {
                if (GameObject.Find(anchorName) != null) {
                    return;
                }

                var anchor = new GameObject(anchorName);
                if (parent != null) {
                    anchor.transform.SetParent(parent, false);
                }

                anchor.transform.localPosition = Vector3.zero;
                anchor.transform.localRotation = Quaternion.identity;
            }
        }

}
