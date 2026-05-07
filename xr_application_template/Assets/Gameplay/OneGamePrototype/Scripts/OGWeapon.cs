using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGWeapon : MonoBehaviour {
            public string weaponId = "weapon";
            public float damage = 12f;
            public float minHitVelocity = 0.15f;
            public float durability = 100f;
            public float durabilityLoss = 1f;
            public float sameTargetHitCooldown = 0.25f;
            public float manualAttackRadius = 0.75f;
            public float manualAttackDistance = 1.6f;
            public float manualAttackAngle = 70f;
            public float manualAttackCooldown = 0.45f;
            public float fallbackGrabDistance = 0.85f;
            public string pickupMessage = "已拿起武器：";

            protected Grabbable grabbable;
            Rigidbody body;
            Grabber fallbackGrabber;
            Transform originalParent;
            bool originalKinematic;
            bool originalUseGravity;
            Vector3 lastMotionPosition;
            float lastMotionSampleTime;
            float measuredMotionSpeed;
            float lastManualAttackTime = -999f;
            bool wasHeld;
            readonly Dictionary<int, float> lastHitTimes = new Dictionary<int, float>();

            protected virtual void Awake() {
                ApplyDefinition();
                grabbable = GetComponent<Grabbable>();
                body = GetComponent<Rigidbody>();
                ResetMotionSample();
                EnsureHitboxes();
            }

            public void ApplyDefinition() {
                var definition = OGDefinitionCatalog.FindWeapon(weaponId);
                if (definition == null) {
                    return;
                }

                if (!string.IsNullOrEmpty(definition.displayName)) {
                    pickupMessage = "已拿起武器：";
                }

                damage = definition.damage;
                durability = definition.durability;
                durabilityLoss = definition.durabilityLoss;
                minHitVelocity = definition.minHitVelocity;
                manualAttackRadius = definition.manualAttackRadius;
                manualAttackDistance = definition.manualAttackDistance;
                manualAttackAngle = definition.manualAttackAngle;
                manualAttackCooldown = definition.manualAttackCooldown;
            }

            protected virtual void Update() {
                UpdateMotionSample();
                UpdateFallbackGrab();
                UpdateHeldState();

                if (IsHeld() && AttackInputDown() && Time.time - lastManualAttackTime >= manualAttackCooldown) {
                    lastManualAttackTime = Time.time;
                    ManualAttack();
                }
            }

            void OnCollisionEnter(Collision collision) {
                HandleCollision(collision);
            }

            public void HandleCollision(Collision collision) {
                if (collision == null) {
                    return;
                }

                float hitForce = EstimateHitForce(collision);
                if (TryHitResource(collision.collider != null ? collision.collider.gameObject : null, hitForce)) {
                    return;
                }

                if (hitForce < minHitVelocity) {
                    return;
                }

                DealDamage(collision.collider.gameObject, hitForce);
            }

            public float EstimateHitForce(Collision collision) {
                float force = collision != null ? collision.relativeVelocity.magnitude : 0f;
                if (body == null) {
                    body = GetComponent<Rigidbody>();
                }

                if (body != null) {
                    force = Mathf.Max(force, body.velocity.magnitude);
                    force = Mathf.Max(force, body.angularVelocity.magnitude * 0.08f);
                }

                force = Mathf.Max(force, measuredMotionSpeed);
                if (IsHeld()) {
                    force = Mathf.Max(force, minHitVelocity);
                }

                return force;
            }

            protected bool DealDamage(GameObject target, float hitForce = 1f) {
                if (durability <= 0f || target == null) {
                    return false;
                }

                if (target.transform == transform || target.transform.IsChildOf(transform)) {
                    return false;
                }

                var health = target.GetComponentInParent<OGHealth>();
                if (health != null) {
                    int id = health.GetInstanceID();
                    if (lastHitTimes.TryGetValue(id, out float lastTime) && Time.time - lastTime < sameTargetHitCooldown) {
                        return false;
                    }

                    lastHitTimes[id] = Time.time;
                    health.ApplyDamage(damage);
                    durability = Mathf.Max(0f, durability - durabilityLoss);
                    OGGameState.Require().Log("命中：" + health.name + " -" + Mathf.RoundToInt(damage));
                    return true;
                }

                var damageable = target.GetComponentInParent<Damageable>();
                if (damageable != null) {
                    damageable.DealDamage(damage);
                    durability = Mathf.Max(0f, durability - durabilityLoss);
                    return true;
                }

                return false;
            }

            protected void UpdateHeldState() {
                bool held = IsHeld();
                if (held == wasHeld) {
                    return;
                }

                wasHeld = held;
                OGGameState.Require().Log((held ? pickupMessage : "已放下武器：") + DisplayWeaponName());
            }

            void UpdateFallbackGrab() {
                if (grabbable != null && grabbable.BeingHeld) {
                    if (fallbackGrabber != null) {
                        EndFallbackGrab();
                    }

                    return;
                }

                if (fallbackGrabber != null) {
                    if (FallbackReleaseRequested(fallbackGrabber)) {
                        EndFallbackGrab();
                    }
                    else {
                        transform.position = fallbackGrabber.transform.position + fallbackGrabber.transform.forward * 0.12f;
                        transform.rotation = fallbackGrabber.transform.rotation;
                    }

                    return;
                }

                var grabber = FindFallbackGrabber();
                if (grabber != null) {
                    BeginFallbackGrab(grabber);
                }
            }

            Grabber FindFallbackGrabber() {
                var input = InputBridge.Instance;
                if (input == null) {
                    return null;
                }

                var grabbers = FindObjectsOfType<Grabber>();
                Grabber best = null;
                float bestDistance = fallbackGrabDistance;
                foreach (var grabber in grabbers) {
                    if (grabber == null || !FallbackGrabRequested(grabber)) {
                        continue;
                    }

                    float distance = Vector3.Distance(transform.position, grabber.transform.position);
                    if (distance <= bestDistance) {
                        bestDistance = distance;
                        best = grabber;
                    }
                }

                return best;
            }

            bool FallbackGrabRequested(Grabber grabber) {
                var input = InputBridge.Instance;
                if (input == null || grabber == null) {
                    return false;
                }

                if (grabber.HandSide == ControllerHand.Left) {
                    return input.LeftGripDown || input.LeftTriggerDown || input.LeftGrip > 0.8f;
                }

                if (grabber.HandSide == ControllerHand.Right) {
                    return input.RightGripDown || input.RightTriggerDown || input.RightGrip > 0.8f;
                }

                return false;
            }

            bool FallbackReleaseRequested(Grabber grabber) {
                var input = InputBridge.Instance;
                if (input == null || grabber == null) {
                    return true;
                }

                if (grabber.HandSide == ControllerHand.Left) {
                    return input.LeftGrip < 0.35f && input.LeftTrigger < 0.35f;
                }

                if (grabber.HandSide == ControllerHand.Right) {
                    return input.RightGrip < 0.35f && input.RightTrigger < 0.35f;
                }

                return true;
            }

            void BeginFallbackGrab(Grabber grabber) {
                fallbackGrabber = grabber;
                originalParent = transform.parent;
                if (body == null) {
                    body = GetComponent<Rigidbody>();
                }

                if (body != null) {
                    originalKinematic = body.isKinematic;
                    originalUseGravity = body.useGravity;
                    body.isKinematic = true;
                    body.useGravity = false;
                    body.velocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }

                transform.SetParent(grabber.transform, true);
                transform.position = grabber.transform.position + grabber.transform.forward * 0.12f;
                transform.rotation = grabber.transform.rotation;
            }

            void EndFallbackGrab() {
                transform.SetParent(originalParent, true);
                if (body != null) {
                    body.isKinematic = originalKinematic;
                    body.useGravity = originalUseGravity;
                }

                fallbackGrabber = null;
            }

            void ManualAttack() {
                Transform origin = GetAttackOrigin();
                Vector3 forward = origin != null ? origin.forward : transform.forward;
                Vector3 center = (origin != null ? origin.position : transform.position) + forward * (manualAttackDistance * 0.55f);
                var hits = Physics.OverlapSphere(center, manualAttackRadius, ~0, QueryTriggerInteraction.Ignore);
                OGHealth bestHealth = null;
                GameObject bestTarget = null;
                float bestScore = float.MaxValue;

                foreach (var hit in hits) {
                    if (hit == null || hit.transform == transform || hit.transform.IsChildOf(transform)) {
                        continue;
                    }

                    Vector3 toTarget = hit.bounds.center - (origin != null ? origin.position : transform.position);
                    if (toTarget.sqrMagnitude > manualAttackDistance * manualAttackDistance) {
                        continue;
                    }

                    if (Vector3.Angle(forward, toTarget.normalized) > manualAttackAngle) {
                        continue;
                    }

                    var health = hit.GetComponentInParent<OGHealth>();
                    if (health == null || health.currentHealth <= 0f) {
                        continue;
                    }

                    float score = toTarget.sqrMagnitude;
                    if (score < bestScore) {
                        bestScore = score;
                        bestHealth = health;
                        bestTarget = hit.gameObject;
                    }
                }

                if (bestHealth != null && DealDamage(bestTarget, 1f)) {
                    return;
                }

                if (TryManualResourceHit(origin, forward)) {
                    return;
                }

                OGGameState.Require().Log("攻击未命中。");
            }

            bool TryManualResourceHit(Transform origin, Vector3 forward) {
                Vector3 originPosition = origin != null ? origin.position : transform.position;
                Vector3 center = originPosition + forward * (manualAttackDistance * 0.55f);
                var hits = Physics.OverlapSphere(center, manualAttackRadius, ~0, QueryTriggerInteraction.Ignore);
                OGResourceNode bestResource = null;
                float bestScore = float.MaxValue;

                foreach (var hit in hits) {
                    if (hit == null || hit.transform == transform || hit.transform.IsChildOf(transform)) {
                        continue;
                    }

                    var resource = hit.GetComponentInParent<OGResourceNode>();
                    if (resource == null) {
                        var hitbox = hit.GetComponent<OGResourceHitbox>();
                        resource = hitbox != null ? hitbox.owner : null;
                    }

                    if (resource == null) {
                        continue;
                    }

                    Vector3 toTarget = hit.bounds.center - originPosition;
                    if (toTarget.sqrMagnitude > manualAttackDistance * manualAttackDistance) {
                        continue;
                    }

                    if (Vector3.Angle(forward, toTarget.normalized) > manualAttackAngle) {
                        continue;
                    }

                    float score = toTarget.sqrMagnitude;
                    if (score < bestScore) {
                        bestScore = score;
                        bestResource = resource;
                    }
                }

                return bestResource != null && bestResource.TryToolHit(this, Mathf.Max(1f, measuredMotionSpeed));
            }

            bool TryHitResource(GameObject target, float hitForce) {
                if (target == null) {
                    return false;
                }

                var resource = target.GetComponentInParent<OGResourceNode>();
                if (resource == null) {
                    var hitbox = target.GetComponent<OGResourceHitbox>();
                    resource = hitbox != null ? hitbox.owner : null;
                }

                return resource != null && resource.TryToolHit(this, hitForce);
            }

            protected bool IsHeld() {
                if (grabbable == null) {
                    grabbable = GetComponent<Grabbable>();
                }

                return fallbackGrabber != null || (grabbable != null && grabbable.BeingHeld);
            }

            public bool IsHeldByPlayer() {
                return IsHeld();
            }

            public string DisplayNameForHUD() {
                return DisplayWeaponName();
            }

            protected virtual bool AttackInputDown() {
                if (Input.GetKeyDown(KeyCode.F)) {
                    return true;
                }

                var input = InputBridge.Instance;
                if (fallbackGrabber != null && input != null) {
                    if (fallbackGrabber.HandSide == ControllerHand.Left) {
                        return input.LeftTriggerDown || Input.GetMouseButtonDown(0);
                    }

                    if (fallbackGrabber.HandSide == ControllerHand.Right) {
                        return input.RightTriggerDown || Input.GetMouseButtonDown(0);
                    }
                }

                if (input == null || grabbable == null || grabbable.HeldByGrabbers == null) {
                    return false;
                }

                foreach (var grabber in grabbable.HeldByGrabbers) {
                    if (grabber == null) {
                        continue;
                    }

                    if (grabber.HandSide == ControllerHand.Left && input.LeftTriggerDown) {
                        return true;
                    }

                    if (grabber.HandSide == ControllerHand.Right && input.RightTriggerDown) {
                        return true;
                    }
                }

                return false;
            }

            protected Transform GetAttackOrigin() {
                var grabber = GetPrimaryGrabber();
                if (grabber != null) {
                    return grabber.transform;
                }

                return transform;
            }

            protected Grabber GetPrimaryGrabber() {
                if (fallbackGrabber != null) {
                    return fallbackGrabber;
                }

                if (grabbable == null) {
                    grabbable = GetComponent<Grabbable>();
                }

                if (grabbable == null || grabbable.HeldByGrabbers == null || grabbable.HeldByGrabbers.Count == 0) {
                    return null;
                }

                return grabbable.HeldByGrabbers[0];
            }

            void ResetMotionSample() {
                lastMotionPosition = transform.position;
                lastMotionSampleTime = Time.time;
                measuredMotionSpeed = 0f;
            }

            void UpdateMotionSample() {
                float now = Time.time;
                float delta = now - lastMotionSampleTime;
                if (delta > 0.0001f) {
                    float instantSpeed = Vector3.Distance(transform.position, lastMotionPosition) / delta;
                    measuredMotionSpeed = Mathf.Lerp(measuredMotionSpeed, instantSpeed, 0.65f);
                }

                lastMotionPosition = transform.position;
                lastMotionSampleTime = now;
            }

            string DisplayWeaponName() {
                return string.IsNullOrEmpty(weaponId) ? name : OGTextCatalog.ItemName(weaponId);
            }

            void EnsureHitboxes() {
                foreach (var collider in GetComponentsInChildren<Collider>(true)) {
                    if (collider == null || collider.isTrigger) {
                        continue;
                    }

                    var hitbox = collider.GetComponent<OGWeaponHitbox>();
                    if (hitbox == null) {
                        hitbox = collider.gameObject.AddComponent<OGWeaponHitbox>();
                    }

                    hitbox.owner = this;
                }
            }
        }

}
