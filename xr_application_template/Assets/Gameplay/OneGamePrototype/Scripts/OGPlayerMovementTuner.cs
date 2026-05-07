using BNG;
using UnityEngine;

namespace OneGamePrototype {

    [DisallowMultipleComponent]
    public class OGPlayerMovementTuner : MonoBehaviour {
        public float movementSpeed = 2.2f;
        public float sprintSpeed = 3f;
        public float strafeSpeed = 1.8f;
        public float strafeSprintSpeed = 2.4f;
        public float airControlSpeed = 1f;
        public bool applyOnAwake = true;
        public bool applyOnStart = true;

        void Awake() {
            if (applyOnAwake) {
                ApplyToScene();
            }
        }

        void Start() {
            if (applyOnStart) {
                ApplyToScene();
            }
        }

        public void ApplyToScene() {
            foreach (var locomotion in FindObjectsOfType<SmoothLocomotion>(true)) {
                ApplyTo(locomotion);
            }
        }

        public void ApplyTo(SmoothLocomotion locomotion) {
            if (locomotion == null) {
                return;
            }

            locomotion.MovementSpeed = movementSpeed;
            locomotion.SprintSpeed = sprintSpeed;
            locomotion.StrafeSpeed = strafeSpeed;
            locomotion.StrafeSprintSpeed = strafeSprintSpeed;
            locomotion.AirControlSpeed = airControlSpeed;
        }
    }
}
