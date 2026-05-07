using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OneGamePrototype {

    public static class OGUIRaycastPassThrough {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install() {
            ApplyToLoadedScene();
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        static void HandleSceneLoaded(Scene scene, LoadSceneMode mode) {
            ApplyToLoadedScene();
        }

        public static void ApplyToLoadedScene() {
            foreach (var graphic in Object.FindObjectsOfType<Graphic>(true)) {
                if (graphic == null || HasInteractiveOwner(graphic.transform)) {
                    continue;
                }

                graphic.raycastTarget = false;
            }

            foreach (var raycaster in Object.FindObjectsOfType<GraphicRaycaster>(true)) {
                if (raycaster == null || CanvasHasInteractiveUI(raycaster.transform)) {
                    continue;
                }

                raycaster.enabled = false;
            }
        }

        static bool CanvasHasInteractiveUI(Transform root) {
            if (root == null) {
                return false;
            }

            foreach (var selectable in root.GetComponentsInChildren<Selectable>(true)) {
                if (selectable != null && selectable.enabled) {
                    return true;
                }
            }

            return false;
        }

        static bool HasInteractiveOwner(Transform target) {
            if (target == null) {
                return false;
            }

            var selectable = target.GetComponentInParent<Selectable>(true);
            return selectable != null && selectable.enabled;
        }
    }
}
