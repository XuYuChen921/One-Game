using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public enum OGTriggerColliderFitMode {
            Auto,
            SingleBox,
            CompositeBoxes
        }

    public class OGInteractionTrigger : MonoBehaviour {
            public OGInteractable target;
            public OGTriggerColliderFitMode colliderFitMode = OGTriggerColliderFitMode.Auto;
            [Range(1, 5)] public int maxCompositeBoxColliders = 4;
            [Min(0f)] public float colliderFitPadding = 0.06f;
            [Min(1f)] public float singleBoxWasteRatio = 1.35f;

            public void EnsureColliderFitDefaults() {
                if (maxCompositeBoxColliders < 1) {
                    maxCompositeBoxColliders = 4;
                }

                if (colliderFitPadding <= 0f) {
                    colliderFitPadding = 0.06f;
                }

                if (singleBoxWasteRatio < 1f) {
                    singleBoxWasteRatio = 1.35f;
                }
            }

            void OnTriggerEnter(Collider other) {
                if (target != null) {
                    target.NotifyPlayerFocus(other, true);
                }
            }

            void OnTriggerExit(Collider other) {
                if (target != null) {
                    target.NotifyPlayerFocus(other, false);
                }
            }
        }

}
