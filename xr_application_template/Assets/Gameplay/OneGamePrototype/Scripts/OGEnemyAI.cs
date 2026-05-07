using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGEnemyAI : MonoBehaviour {
            public string enemyId = "enemy_basic";
            public float moveSpeed = 1.4f;
            public float aggroRange = 10f;
            public float attackRange = 1.5f;
            public float attackDamage = 8f;
            public float attackCooldown = 1.5f;
            public bool tutorialTrainingMode;
            public float tutorialAttackDamage = 1f;
            float lastAttack;
            Vector3 startPosition;
            OGHealth health;
            OGCreatureHabitAgent habit;

            void Start() {
                ApplyDefinition();
                startPosition = transform.position;
                health = GetComponent<OGHealth>();
                habit = GetComponent<OGCreatureHabitAgent>();
            }

            public void ApplyDefinition() {
                var definition = OGDefinitionCatalog.FindEnemy(enemyId);
                if (definition == null) {
                    return;
                }

                moveSpeed = definition.moveSpeed;
                aggroRange = definition.aggroRange;
                attackRange = definition.attackRange;
                attackDamage = definition.attackDamage;
                attackCooldown = definition.attackCooldown;
                tutorialAttackDamage = definition.tutorialAttackDamage;

                var targetHealth = GetComponent<OGHealth>();
                if (targetHealth != null) {
                    targetHealth.maxHealth = definition.maxHealth;
                    targetHealth.currentHealth = definition.maxHealth;
                }
            }

            void Update() {
                if (health != null && health.currentHealth <= 0f) {
                    return;
                }

                Transform target = FindPlayer();
                if (target == null) {
                    Patrol();
                    return;
                }

                float distance = Vector3.Distance(transform.position, target.position);
                if (habit != null && habit.ShouldAvoidPlayer(target)) {
                    habit.AvoidPlayer(target, 1.4f);
                    return;
                }

                float effectiveAggroRange = aggroRange * (habit != null ? habit.AggroRangeMultiplier() : 1f);
                if (distance > effectiveAggroRange) {
                    Patrol();
                    return;
                }

                Vector3 direction = target.position - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.01f) {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 5f);
                }

                if (distance > attackRange) {
                    transform.position += direction.normalized * moveSpeed * Time.deltaTime;
                }
                else if (Time.time - lastAttack > attackCooldown) {
                    lastAttack = Time.time;
                    OGGameState.Require().DamagePlayer(tutorialTrainingMode ? tutorialAttackDamage : attackDamage);
                }
            }

            void Patrol() {
                Vector3 offset = new Vector3(Mathf.Sin(Time.time * 0.5f), 0f, Mathf.Cos(Time.time * 0.5f)) * 0.5f;
                transform.position = Vector3.Lerp(transform.position, startPosition + offset, Time.deltaTime);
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
