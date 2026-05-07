using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using BNG;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace OneGamePrototype {

    public class OGRangedWeapon : OGWeapon {
            public string ammoItemId = "arrow_basic";
            public GameObject projectilePrefab;
            public Transform muzzle;
            public float projectileSpeed = 18f;

            protected override void Update() {
                UpdateHeldState();

                if (CanFire()) {
                    Fire();
                }
            }

            protected virtual bool CanFire() {
                if (!IsHeld()) {
                    return false;
                }

                return AttackInputDown();
            }

            protected virtual void Fire() {
                var state = OGGameState.Require();
                if (!state.RemoveItem(ammoItemId, 1)) {
                    state.Log("没有弹药：" + OGTextCatalog.ItemName(ammoItemId));
                    return;
                }

                SpawnProjectile();
            }

            protected void SpawnProjectile() {
                Transform origin = muzzle != null ? muzzle : transform;
                GameObject projectile = projectilePrefab != null ? Instantiate(projectilePrefab) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
                projectile.name = "OG_Projectile";
                projectile.transform.position = origin.position + origin.forward * 0.4f;
                projectile.transform.rotation = origin.rotation;
                projectile.transform.localScale = Vector3.one * 0.18f;
                var body = projectile.GetComponent<Rigidbody>();
                if (body == null) {
                    body = projectile.AddComponent<Rigidbody>();
                }

                var ogProjectile = projectile.GetComponent<OGProjectile>();
                if (ogProjectile == null) {
                    ogProjectile = projectile.AddComponent<OGProjectile>();
                }

                ogProjectile.damage = damage;
                body.velocity = origin.forward * projectileSpeed;
            }
        }

}
