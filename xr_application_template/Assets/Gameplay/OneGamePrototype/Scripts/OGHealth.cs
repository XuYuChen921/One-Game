using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGHealth : MonoBehaviour {
            public float maxHealth = 40f;
            public float currentHealth = 40f;
            public bool destroyOnDeath = false;
            public UnityEvent onDeath;

            void Awake() {
                currentHealth = maxHealth;
            }

            public void ApplyDamage(float amount) {
                if (currentHealth <= 0f) {
                    return;
                }

                currentHealth -= amount;
                if (currentHealth <= 0f) {
                    Die();
                }
            }

            public void Heal(float amount) {
                currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            }

            void Die() {
                currentHealth = 0f;
                var drops = GetComponent<OGDropTable>();
                if (drops != null) {
                    drops.SpawnDrops();
                }

                onDeath?.Invoke();
                if (destroyOnDeath) {
                    Destroy(gameObject);
                }
                else {
                    gameObject.SetActive(false);
                }
            }
        }

}
