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

    public class OGPrototypeLabel : MonoBehaviour {
            public string label;
            public Vector3 localOffset = new Vector3(0f, 1.4f, 0f);
            public TMP_FontAsset fontAsset;
            public float fontSize = 1.2f;
            [SerializeField] TextMeshPro textMesh;

            void Awake() {
                EnsureText();
            }

            void LateUpdate() {
                if (textMesh == null) {
                    return;
                }

                UpdateTextTransform();
            }

            public void EnsureText() {
                if (textMesh != null) {
                    ApplyTextStyle();
                    ReparentTextToLabelRoot();
                    UpdateTextTransform();
                    return;
                }

                textMesh = GetComponentInChildren<TextMeshPro>(true);
                foreach (var legacyText in GetComponentsInChildren<TextMesh>(true)) {
                    if (Application.isPlaying) {
                        Destroy(legacyText);
                    }
                    else {
                        DestroyImmediate(legacyText);
                    }
                }

                if (textMesh == null) {
                    var go = new GameObject("OG_Label_" + gameObject.name);
                    go.transform.SetParent(GetOrCreateLabelRoot(), true);
                    textMesh = go.AddComponent<TextMeshPro>();
                }

                ApplyTextStyle();
                ReparentTextToLabelRoot();
                UpdateTextTransform();
            }

            void ApplyTextStyle() {
                if (textMesh == null) {
                    return;
                }

                if (fontAsset == null) {
                    fontAsset = OGTMPFontProvider.FontAsset;
                }

                if (fontAsset != null) {
                    textMesh.font = fontAsset;
                }

                textMesh.text = string.IsNullOrEmpty(label) ? gameObject.name : label;
                textMesh.alignment = TextAlignmentOptions.Center;
                textMesh.fontSize = Mathf.Max(0.4f, fontSize);
                textMesh.color = Color.white;
                textMesh.raycastTarget = false;
                textMesh.enableWordWrapping = true;
                textMesh.overflowMode = TextOverflowModes.Overflow;
                textMesh.rectTransform.sizeDelta = CalculateTextBoxSize(textMesh.text);
            }

            void ReparentTextToLabelRoot() {
                if (textMesh == null) {
                    return;
                }

                Transform labelRoot = GetOrCreateLabelRoot();
                if (textMesh.transform.parent != labelRoot) {
                    textMesh.transform.SetParent(labelRoot, true);
                }
            }

            void UpdateTextTransform() {
                if (textMesh == null) {
                    return;
                }

                Vector3 worldPosition = transform.position + transform.rotation * localOffset;
                Camera mainCamera = Camera.main;
                if (mainCamera != null) {
                    Vector3 toCamera = mainCamera.transform.position - worldPosition;
                    if (toCamera.sqrMagnitude > 0.0001f) {
                        worldPosition += toCamera.normalized * 0.08f;
                        textMesh.transform.rotation = Quaternion.LookRotation(worldPosition - mainCamera.transform.position, Vector3.up);
                    }
                }

                textMesh.transform.position = worldPosition;
                textMesh.transform.localScale = Vector3.one;
            }

            Transform GetOrCreateLabelRoot() {
                Transform sceneRoot = null;
                var generatedRoot = FindObjectOfType<OGGeneratedSceneRoot>();
                if (generatedRoot != null) {
                    sceneRoot = generatedRoot.transform;
                }

                Transform existingRoot = sceneRoot != null ? sceneRoot.Find("OG_WorldLabels") : null;
                if (existingRoot != null) {
                    return existingRoot;
                }

                var existing = GameObject.Find("OG_WorldLabels");
                if (existing != null) {
                    return existing.transform;
                }

                var root = new GameObject("OG_WorldLabels");
                if (sceneRoot != null) {
                    root.transform.SetParent(sceneRoot, false);
                }

                return root.transform;
            }

            static Vector2 CalculateTextBoxSize(string text) {
                int length = string.IsNullOrEmpty(text) ? 4 : text.Length;
                float width = Mathf.Clamp(length * 0.55f, 6f, 18f);
                float height = Mathf.Clamp(Mathf.Ceil(length / 12f) * 1.2f, 1.8f, 4.8f);
                return new Vector2(width, height);
            }
        }

}
