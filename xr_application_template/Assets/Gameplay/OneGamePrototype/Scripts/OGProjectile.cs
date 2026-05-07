using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGProjectile : MonoBehaviour {
            public float damage = 10f;
            public float lifeSeconds = 5f;

            void Start() {
                Destroy(gameObject, lifeSeconds);
            }

            void OnCollisionEnter(Collision collision) {
                var health = collision.gameObject.GetComponentInParent<OGHealth>();
                if (health != null) {
                    health.ApplyDamage(damage);
                }

                Destroy(gameObject);
            }
        }

}
