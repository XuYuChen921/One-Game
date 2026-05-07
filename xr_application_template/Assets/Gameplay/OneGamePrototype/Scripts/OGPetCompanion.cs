using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGPetCompanion : MonoBehaviour {
            public string petName = "宠物";
            public float followDistance = 2f;
            public float moveSpeed = 2f;
            public float attackRange = 1.3f;
            public float attackDamage = 6f;
            public float attackCooldown = 2f;
            float lastAttack;

            void Update() {
                Transform player = FindPlayer();
                if (player == null) {
                    return;
                }

                Transform enemy = FindNearestEnemy();
                if (enemy != null && Vector3.Distance(transform.position, enemy.position) < 8f) {
                    MoveToward(enemy.position, attackRange);
                    if (Vector3.Distance(transform.position, enemy.position) <= attackRange && Time.time - lastAttack > attackCooldown) {
                        lastAttack = Time.time;
                        var health = enemy.GetComponent<OGHealth>();
                        if (health != null) {
                            health.ApplyDamage(attackDamage);
                        }
                    }

                    return;
                }

                MoveToward(player.position, followDistance);
            }

            void MoveToward(Vector3 target, float stopDistance) {
                Vector3 direction = target - transform.position;
                direction.y = 0f;
                if (direction.magnitude <= stopDistance) {
                    return;
                }

                transform.position += direction.normalized * moveSpeed * Time.deltaTime;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 5f);
            }

            Transform FindNearestEnemy() {
                OGEnemyAI[] enemies = FindObjectsOfType<OGEnemyAI>();
                Transform best = null;
                float bestDistance = float.MaxValue;
                foreach (var enemy in enemies) {
                    var health = enemy.GetComponent<OGHealth>();
                    if (health != null && health.currentHealth <= 0f) {
                        continue;
                    }

                    float distance = Vector3.Distance(transform.position, enemy.transform.position);
                    if (distance < bestDistance) {
                        best = enemy.transform;
                        bestDistance = distance;
                    }
                }

                return best;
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
