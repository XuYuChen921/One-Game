using BNG;
using UnityEngine;

namespace OneGamePrototype {

    public enum OGCreatureHabitKind {
        PassiveAnimal,
        Rabbit,
        Bird,
        Deer,
        Boar,
        Wolf,
        Spider,
        MineBeast
    }

    [DisallowMultipleComponent]
    public class OGCreatureHabitAgent : MonoBehaviour {
        public OGCreatureHabitKind habitKind = OGCreatureHabitKind.PassiveAnimal;
        public string preferredBaitType = "vegetable";
        public float moveSpeed = 1.1f;
        public float startleRange = 4f;
        public float baitSenseRange = 7f;
        public float fireAvoidRange = 8f;
        public float wanderRadius = 1.2f;
        public bool nonCombatAnimal = true;

        Vector3 homePosition;
        float seed;

        void Start() {
            homePosition = transform.position;
            seed = Random.Range(0f, 1000f);
            ApplyDefaults();
        }

        void Update() {
            if (!nonCombatAnimal) {
                return;
            }

            Transform player = FindPlayer();
            if (player != null && Vector3.Distance(transform.position, player.position) <= startleRange) {
                MoveAwayFrom(player.position, moveSpeed * 1.8f);
                return;
            }

            var bait = FindBestBait();
            if (bait != null) {
                MoveToward(bait.transform.position, moveSpeed);
                return;
            }

            Wander();
        }

        public float AggroRangeMultiplier() {
            var sensor = OGPlayerEnvironmentSensor.Current;
            if (sensor == null || !sensor.nearFire) {
                return 1f;
            }

            if (habitKind == OGCreatureHabitKind.Spider) {
                return 0.25f;
            }

            if (habitKind == OGCreatureHabitKind.Wolf) {
                return 0.45f;
            }

            return 1f;
        }

        public bool ShouldAvoidPlayer(Transform player) {
            if (player == null) {
                return false;
            }

            var sensor = OGPlayerEnvironmentSensor.Current;
            if (sensor == null || !sensor.nearFire) {
                return false;
            }

            if (habitKind != OGCreatureHabitKind.Spider && habitKind != OGCreatureHabitKind.Wolf) {
                return false;
            }

            return Vector3.Distance(transform.position, player.position) <= fireAvoidRange;
        }

        public void AvoidPlayer(Transform player, float speedMultiplier) {
            if (player == null) {
                return;
            }

            MoveAwayFrom(player.position, moveSpeed * Mathf.Max(1f, speedMultiplier));
        }

        void ApplyDefaults() {
            switch (habitKind) {
                case OGCreatureHabitKind.Rabbit:
                    preferredBaitType = "vegetable";
                    startleRange = 4.5f;
                    baitSenseRange = 8f;
                    moveSpeed = 1.4f;
                    nonCombatAnimal = true;
                    break;
                case OGCreatureHabitKind.Bird:
                    preferredBaitType = "seed";
                    startleRange = 6f;
                    baitSenseRange = 6f;
                    moveSpeed = 1.7f;
                    nonCombatAnimal = true;
                    break;
                case OGCreatureHabitKind.Deer:
                    preferredBaitType = "grain";
                    startleRange = 7f;
                    baitSenseRange = 9f;
                    moveSpeed = 1.5f;
                    nonCombatAnimal = true;
                    break;
                case OGCreatureHabitKind.Boar:
                    preferredBaitType = "grain";
                    startleRange = 3f;
                    baitSenseRange = 8f;
                    moveSpeed = 1.2f;
                    nonCombatAnimal = true;
                    break;
                case OGCreatureHabitKind.Wolf:
                    fireAvoidRange = 8f;
                    nonCombatAnimal = false;
                    break;
                case OGCreatureHabitKind.Spider:
                    fireAvoidRange = 10f;
                    nonCombatAnimal = false;
                    break;
                case OGCreatureHabitKind.MineBeast:
                    nonCombatAnimal = false;
                    break;
            }
        }

        OGBaitSource FindBestBait() {
            OGBaitSource best = null;
            float bestDistance = float.MaxValue;
            var baits = FindObjectsOfType<OGBaitSource>();
            for (int i = 0; i < baits.Length; i++) {
                var bait = baits[i];
                if (bait == null || !bait.isActiveAndEnabled || !bait.Matches(preferredBaitType)) {
                    continue;
                }

                float distance = Vector3.Distance(transform.position, bait.transform.position);
                if (distance <= Mathf.Min(baitSenseRange, bait.attractionRange) && distance < bestDistance) {
                    best = bait;
                    bestDistance = distance;
                }
            }

            return best;
        }

        void Wander() {
            Vector3 offset = new Vector3(Mathf.Sin(Time.time * 0.45f + seed), 0f, Mathf.Cos(Time.time * 0.37f + seed)) * wanderRadius;
            MoveToward(homePosition + offset, moveSpeed * 0.45f);
        }

        void MoveToward(Vector3 target, float speed) {
            Vector3 direction = target - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.02f) {
                return;
            }

            transform.position += direction.normalized * speed * Time.deltaTime;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction.normalized), Time.deltaTime * 5f);
        }

        void MoveAwayFrom(Vector3 threat, float speed) {
            Vector3 direction = transform.position - threat;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.02f) {
                direction = transform.forward;
            }

            transform.position += direction.normalized * speed * Time.deltaTime;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction.normalized), Time.deltaTime * 5f);
        }

        Transform FindPlayer() {
            var player = FindObjectOfType<BNGPlayerController>();
            if (player != null) {
                return player.transform;
            }

            return Camera.main != null ? Camera.main.transform : null;
        }
    }
}
